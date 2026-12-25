using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GhostBubble;
using State=GhostBubble.SealPuzzle.State;

// Batch-only, receives solution candidates from a separate design tool.
// The player never contains a move list or an auto-play entry point.
[InitializeOnLoad]
static class SealParity
{
    const string Key="SealParity";
    static SealParity()
    {
        if(SessionState.GetBool(Key,false)) EditorApplication.update+=WaitForPlay;
    }
    public static void Run()
    {
        if(!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Dedicated batch Editor required");
        double ready=EditorApplication.timeSinceStartup+2;
        void StartPlay()
        {
            if(EditorApplication.isUpdating || EditorApplication.timeSinceStartup<ready) return;
            EditorApplication.update-=StartPlay;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SessionState.SetBool(Key,true);
            EditorApplication.update+=WaitForPlay;
            EditorApplication.EnterPlaymode();
        }
        EditorApplication.update+=StartPlay;
    }
    static void WaitForPlay()
    {
        if(!EditorApplication.isPlaying || !Application.isPlaying) return;
        EditorApplication.update-=WaitForPlay;
        SessionState.EraseBool(Key);
        Audit();
    }
    static void Counterfactual(SealPuzzle b,SealAim physics,string[] a,string[] other,float[] first,float[] second,string dir)
    {
        int fork=Enumerable.Range(0,a.Length).First(k=>a[k]!=other[k]);
        if(fork==0 || fork>b.Budget-3 || a[fork][0]==other[fork][0] || a[fork+1]==other[fork+1])
            throw new Exception("No strategic fork");
        using var log=new StreamWriter(Path.Combine(dir,b.Stage+"-loss.csv"));
        log.WriteLine("turn,route,angle,hit,swap,cast,before,after,remaining");
        var s=b.Start();
        while(!b.End(s))
        {
            int i=s.Turn;
            string word=i==fork?other[i]:a[i];
            float angle=i==fork?second[i]:first[i];
            physics.Set(s);
            int hit=physics.Trace(angle).Hit;
            bool swap=word[1]=='S' && b.CanSwap(s);
            int cast=(word[2]-'0') & s.Magic;
            var next=b.Fire(s,hit,swap,cast);
            log.WriteLine($"{i+1},{(i==fork?"B":"A")},{angle:F3},{hit+1},{swap},{cast},{s.Key},{next.Key},{next.Count}");
            s=next;
        }
        if(s.Count==0 || s.Turn!=b.Budget) throw new Exception("Unexpected recovery");
    }
    static void Controls(SealPuzzle b,SealAim physics,string[] words,float[] angles,string dir,string route)
    {
        using var controls=new StreamWriter(Path.Combine(dir,b.Stage+route+"-controls.csv"));
        controls.WriteLine("stage,seed,policy,trial,win,remaining,first_difference,trace");
        using var timings=new StreamWriter(Path.Combine(dir,b.Stage+route+"-pacing.csv"));
        timings.WriteLine("stage,seed,hz,shots,frames,restoreChecks,end");
        foreach(int seed in new[]{1729,17,97,509,2027,7919})
        {
            foreach(int hz in new[]{30,60,120,0})
            {
                UnityEngine.Random.InitState(seed);
                var session=new SealSession(b);
                int frames=0;
                int[] pattern={30,120,60,20,120,60};
                for(int i=0;i<words.Length;i++)
                {
                    var a=words[i];
                    session.Select(a[1]=='S',a[2]-'0');
                    var restored=SealSession.Restore(b,session.Encode());
                    if(restored==null || restored.State.Key!=session.State.Key) throw new Exception("checkpoint");
                    physics.Set(restored.State);
                    var path=physics.Trace(angles[i]);
                    if(path.Hit!=a[0]-'1') throw new Exception("contact");
                    restored.Shoot(path.Hit);
                    session.Shoot(path.Hit);
                    if(restored.State.Key!=session.State.Key) throw new Exception("restore");
                    float t=0;
                    while(t<1)
                    {
                        int rate=hz==0?pattern[frames%pattern.Length]:hz;
                        t=Mathf.Min(1,t+1550f/(rate*path.Length));
                        frames++;
                        if(frames>20000 || (t==1 && (path.At(t)-path.Stop).magnitude>.002f))
                            throw new Exception("trajectory");
                    }
                }
                if(session.State.Count!=0) throw new Exception("parity");
                timings.WriteLine($"{b.Stage},{seed},{hz},{words.Length},{frames},{words.Length},{session.State.Key}");
            }
            foreach(string policy in new[]{"random","largest","score","noSwap","noSpecial","immediate","full","wrongOrder","minimum"})
            {
                var random=new System.Random(seed);
                for(int trial=0;trial<(policy=="random"?30:1);trial++)
                {
                    var s=b.Start();
                    int first=0;
                    string trace="";
                    while(!b.End(s))
                    {
                        physics.Set(s);
                        int i=s.Turn;
                        int hit=-1,spell=0;
                        bool swap=false;
                        if(policy=="random")
                        {
                            hit=physics.Trace((float)(130*random.NextDouble()-65)).Hit;
                            swap=b.CanSwap(s) && random.Next(2)==1;
                            spell=s.Magic&random.Next(4);
                        }
                        else if((policy=="full" || policy=="minimum" || policy=="wrongOrder") && first==0)
                        {
                            hit=physics.Trace(angles[i]).Hit;
                            swap=words[i][1]=='S';
                            spell=words[i][2]-'0';
                            if(policy=="wrongOrder" && i==0)
                            {
                                int original=hit;
                                hit=Enumerable.Range(-65,131).Select(x=>physics.Trace(x).Hit)
                                    .First(other=>other>=0 && other!=original);
                            }
                        }
                        else
                        {
                            // Choose among physically contactable ends. Every broken link
                            // scores equally, so randomize ties for the score baseline.
                            double best=double.NegativeInfinity;
                            var seen=new System.Collections.Generic.HashSet<int>();
                            for(int degree=-65;degree<=65;degree++)
                            {
                                int target=physics.Trace(degree).Hit;
                                if(target<0 || !seen.Add(target)) continue;
                                for(int t=0;t<=(b.CanSwap(s)&&policy!="noSwap"?1:0);t++)
                                for(int m=0;m<=3;m++)
                                {
                                    if((m&s.Magic)!=m || (policy=="noSpecial" && m>0) ||
                                       (policy=="immediate" && m!=s.Magic)) continue;
                                    bool pop=b.Fire(s,target,t!=0,m).Count<s.Count;
                                    double merit=(pop?100:0)+(policy=="largest"?s.Left(target):0)+
                                        (policy=="score"?0:(m==0?8:0))+random.NextDouble();
                                    if(merit<=best) continue;
                                    best=merit;
                                    hit=target;
                                    swap=t!=0;
                                    spell=m;
                                }
                            }
                        }
                        string word=(hit+1)+(swap?"S":"F")+spell;
                        if(first==0 && word!=words[i]) first=i+1;
                        s=b.Fire(s,hit,swap,spell);
                        trace+=word+" ";
                    }
                    controls.WriteLine($"{b.Stage},{seed},{policy},{trial},{s.Count==0},{s.Count},{first},{trace.Trim()}");
                }
            }
        }
    }

    static void Audit()
    {
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var dir=Environment.GetEnvironmentVariable("SEAL_PROOF");
            int failed=0;
            using(var physics=new SealAim())
            using(var rows=new StreamWriter(Path.Combine(dir,"contacts.csv")))
            {
                rows.WriteLine("stage,turn,move,color,before,after,angle,width,bank,phase,life,route");
                foreach(var b in SealPuzzle.Parse(Resources.Load<TextAsset>("TetSeals").text).Values)
                {
                    var candidates=File.ReadAllLines(Path.Combine(dir,b.Stage+".paths"));
                    int verified=0;
                    float[] primary=null;
                    foreach(var candidate in candidates)
                    {
                        string route=verified==0?"A":"B";
                        var words=candidate.Split(' ');
                        var angles=new float[words.Length];
                        var s=b.Start();
                        bool matched=true;
                        foreach(var token in words)
                        {
                            physics.Set(s);
                            int col=token[0]-'1',start=0,width=0,span=0;
                            bool bank=false;
                            for(int step=-1300;step<=1300;step++)
                            {
                                var cast=physics.Trace(step*.05f);
                                if(cast.Hit!=col) {span=0;continue;}
                                if(span>0 && cast.Bank!=bank) span=0;
                                bank=cast.Bank;
                                if(++span>width) {width=span; start=step-span+1;}
                            }
                            float angle=(start+(width-1)*.5f)*.05f;
                            angles[s.Turn]=angle;
                            var path=physics.Trace(angle);
                            if(width<61 || path.Hit!=col || physics.Trace(angle-1).Hit!=col || physics.Trace(angle+1).Hit!=col)
                            {
                                Debug.LogError($"UNITY_PARITY_FAILED {b.Stage} {token} {s.Turn+1} width {width*.05f}");
                                matched=false;
                                break;
                            }
                            bool swap=token[1]=='S';
                            var after=b.Fire(s,path.Hit,swap,token[2]-'0');
                            rows.WriteLine($"{b.Stage},{s.Turn+1},{token},{(swap?b.Ammo[s.Turn+1]:s.Current)},{s.Key},{after.Key},{angle:F3},{(width-1)*.05f:F2},{path.Bank},{b.Phase(s)},{s.Count},{route}");
                            s=after;
                        }
                        if(matched && s.Count==0)
                        {
                            verified++;
                            Controls(b,physics,words,angles,dir,route);
                            if(route=="A") primary=angles;
                            else Counterfactual(b,physics,candidates[0].Split(' '),words,primary,angles,dir);
                        }
                    }
                    string category=candidates.Length==0?"UNSOLVABLE":
                        verified!=candidates.Length?"UNITY_PARITY_FAILED":
                        verified==2?"DUAL_PROVEN":verified==1?"UNIQUE_PROVEN":"TOO_MANY";
                    // Status is conditional on a complete SealSearch upper bound. Raw
                    // move files alone cannot certify absence of a second path.
                    if(category!=(b.Difficulty.StartsWith("Dual")?"DUAL_PROVEN":"UNIQUE_PROVEN")) failed++;
                    Debug.Log($"SEAL stage={b.Stage} verified={verified} candidateStatus={category}");

                }
            }
            if(failed!=0) {EditorApplication.Exit(1);return;}
            frames=FrameReplay(dir);
            EditorApplication.update+=Advance;
        }
        catch(Exception ex) { Debug.LogException(ex); EditorApplication.Exit(2); }
    }

    static System.Collections.IEnumerator frames;
    static int lastFrame;
    static void Advance()
    {
        if(Time.frameCount==lastFrame) return;
        lastFrame=Time.frameCount;
        int result=0;
        try { if(frames.MoveNext()) return; }
        catch(Exception ex) {Debug.LogException(ex);result=2;}
        EditorApplication.update-=Advance;
        Time.captureDeltaTime=0;
        EditorApplication.Exit(result);
    }

    // Independent replay from exported angles. Actual Play Mode frame deltas
    // and disk round trips complement the presentation interpolation checks.
    static System.Collections.IEnumerator FrameReplay(string dir)
    {
        var moves=File.ReadAllLines(Path.Combine(dir,"contacts.csv")).Skip(1).Select(l=>l.Split(',')).ToArray();
        using var physics=new SealAim();
        using var file=new StreamWriter(Path.Combine(dir,"frames.csv"));
        file.WriteLine("stage,seed,cadence,turn,requested,actual,state,route");
        var temp=Directory.CreateDirectory(Path.Combine(dir,"scratch-profile")).FullName;
        int[] pattern={30,120,60,20,120,60};
        foreach(int seed in new[]{1729,17,97,509,2027,7919})
        foreach(int rate in new[]{30,60,120,0})
        {
            UnityEngine.Random.InitState(seed);
            foreach(var group in moves.GroupBy(r=>r[0]+r[11]))
            {
                var b=TetEvent.Puzzle(int.Parse(group.First()[0]));
                var session=new SealSession(b);
                foreach(var row in group)
                {
                    int hz=rate==0?pattern[session.State.Turn%pattern.Length]:rate;
                    Time.captureDeltaTime=1f/hz;
                    yield return null;
                    if(Mathf.Abs(Time.deltaTime-1f/hz)>.0001f)
                        throw new Exception($"Unexpected frame {Time.deltaTime} target {hz}");
                    session.Select(row[2][1]=='S',row[2][2]-'0');
                    if(seed==1729 && rate==60)
                    {
                        var store=new ProfileStore(temp,"guest");
                        var p=store.Load(()=>new Profile{owner="guest"});
                        p.Tet.KeepSeal(b.Stage,session.Encode());
                        store.Save(p);
                        var recovered=new ProfileStore(temp,"guest").Load(()=>throw new Exception("lost checkpoint"));
                        session=SealSession.Restore(b,recovered.Tet.SavedSeal(b.Stage));
                    }
                    if(session.State.Key!=row[4]) throw new Exception("Pre-shot drift");
                    physics.Set(session.State);
                    var cast=physics.Trace(float.Parse(row[6],CultureInfo.InvariantCulture));
                    if(cast.Hit!=row[2][0]-'1' || cast.Bank!=bool.Parse(row[8])) throw new Exception("Aim drift");
                    session.Shoot(cast.Hit);
                    if(session.State.Key!=row[5]) throw new Exception("Post-shot drift");
                    file.WriteLine($"{b.Stage},{seed},{rate},{session.State.Turn},{hz},{Time.deltaTime:R},{session.State.Key},{row[11]}");
                }
            }
        }
        Debug.Log("SEAL_FRAME_REPLAY passed");
    }
}
