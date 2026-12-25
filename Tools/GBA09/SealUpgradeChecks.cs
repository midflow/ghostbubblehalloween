using Progress=GhostBubble.Progress;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using GhostBubble;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Copy into Editor/ on a disposable batch host only. The two generations of replay
// inputs and the throwaway profile directory must live outside Assets.
[InitializeOnLoad]
public static class SealUpgradeChecks
{
    static void Need(bool ok,string reason)
    {
        if(!ok) throw new InvalidDataException(reason);
    }
    static readonly BindingFlags PrivateStatic=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly MethodInfo commit=typeof(Progress).GetMethod("CommitSeal",PrivateStatic);
    static readonly FieldInfo current=typeof(Progress).GetField("profile",PrivateStatic);
    static void Persist(SealSession run,ProfileStore disk)
    {
        Need((bool)commit.Invoke(null,new object[]{run,"guest"}),"commit");
        // Batch isolates writes. Explicitly repeat the durable write and read path.
        disk.SaveCritical(Progress.Current);
        current.SetValue(null,disk.Load(()=>throw new InvalidDataException("missing profile")));
    }

    const string Key="G09.PrivateUpgrade";
    static SealUpgradeChecks()
    {
        if(SessionState.GetBool(Key,false)) EditorApplication.update+=Ready;
    }

    public static void Run()
    {
        Need(Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode,"batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetBool(Key,true);
        EditorApplication.update+=Ready;
        EditorApplication.EnterPlaymode();
    }

    static void Ready()
    {
        if(!EditorApplication.isPlaying || !Application.isPlaying) return;
        EditorApplication.update-=Ready;
        SessionState.EraseBool(Key);
        try { Verify(); EditorApplication.Exit(0); }
        catch(Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
    }

    static void Verify()
    {
        Need(Application.isBatchMode && Application.isPlaying,"play mode only");
        string dir=Environment.GetEnvironmentVariable("G09_UPGRADE");
        Need(!string.IsNullOrEmpty(dir) && Path.IsPathRooted(dir) && Directory.Exists(dir),"setup");
        var previous=SealPuzzle.Parse(Resources.Load<TextAsset>("TetSealsF2").text);
        Progress.Initialize();
        using var aim=new SealAim();
        foreach(string version in new[]{"F2","G"})
        {
            var rows=File.ReadAllLines(Path.Combine(dir,version+".csv")).Skip(1).Select(s=>s.Split(','));
            foreach(var g in rows.GroupBy(r=>r[0]+(r.Length==12?r[11]:"A")))
            {
                int stage=int.Parse(g.First()[0]);
                var newest=TetEvent.Puzzle(stage);
                var puzzle=version=="G"?newest:previous[stage];
                var p=new Profile{owner="guest",coins=137};
                p.stars[12]=2;
                // Complete only prerequisites in an isolated fixture. The stage under
                // test must be won through collision casts, never by calling Settle.
                for(int i=1;i<stage;i++) p.Tet.Settle(i,1,100,TetEvent.Day,false);
                current.SetValue(null,p);
                string name=version+g.Key;
                var disk=new ProfileStore(Directory.CreateDirectory(Path.Combine(dir,name)).FullName,"guest");
                current.SetValue(null,disk.Load(()=>p));
                var failed=new SealSession(puzzle);
                failed.Shoot(-1);
                Persist(failed,disk);
                failed=TetEvent.ResumeSeal(newest,Progress.Current.Tet.SavedSeal(stage));
                Need(failed!=null && failed.Board.Revision==puzzle.Revision && failed.State.Turn==1,"miss restore");
                while(!puzzle.End(failed.State)) failed.Shoot(-1);
                Persist(failed,disk);
                Need(Progress.Current.coins==137 && Progress.Current.Tet.Open==stage &&
                    string.IsNullOrEmpty(Progress.Current.Tet.SavedSeal(stage)),$"loss payout {Progress.Current.coins} {Progress.Current.Tet.Open} {Progress.Current.Tet.SavedSeal(stage)}");
                for(int attempt=0;attempt<2;attempt++)
                {
                    var session=new SealSession(puzzle);
                    foreach(var r in g)
                    {
                        session.Select(r[2][1]=='S',r[2][2]-'0');
                        Persist(session,disk);
                        var snapshot=Progress.Current.Tet.SavedSeal(stage);
                        var resumed=TetEvent.ResumeSeal(newest,snapshot);
                        Need(resumed!=null && resumed.Encode()==session.Encode() && resumed.State.Key==r[4],"restore "+name);
                        aim.Set(resumed.State);
                        var hit=aim.Trace(float.Parse(r[6],CultureInfo.InvariantCulture));
                        Need(hit.Hit==r[2][0]-'1' && hit.Bank==bool.Parse(r[8]),"physics "+name);
                        resumed.Shoot(hit.Hit);
                        Need(resumed.State.Key==r[5],"state "+name);
                        Persist(resumed,disk);
                        session=resumed;
                    }
                    Need(session.State.Count==0 && session.State.Turn==puzzle.Budget,"final turn");
                    var result=Progress.Current;
                    Need(result.coins==142 && result.Tet.Open==Math.Min(18,stage+1) && result.Tet.stars[stage-1]==3 &&
                        string.IsNullOrEmpty(result.Tet.SavedSeal(stage)) && result.stars[12]==2,"wallet, checkpoint or progression "+name);
                }
                Debug.Log($"G09_UPGRADE {name} rev={puzzle.Revision} loss=0 first=5 replay=0 restore=ok");
            }
        }
        Debug.Log("G09_UPGRADE complete");
    }
}
