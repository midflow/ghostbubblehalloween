using System;
using UnityEngine;
using GhostBubble;

public static class TetEvent
{
    public const int Count=18;
    static string[][] stages;
    static System.Collections.Generic.Dictionary<int,SealPuzzle> seals;
    public static SealPuzzle Puzzle(int index)
    {
        seals ??= SealPuzzle.Parse(Resources.Load<TextAsset>("TetSeals").text);
        return seals.TryGetValue(index,out var puzzle)?puzzle:null;
    }
    public static SealSession ResumeSeal(SealPuzzle current,string saved)
    {
        if(current.Revision>1 && saved!=null && saved.StartsWith(current.Id+":1:",StringComparison.Ordinal))
        {
            var previous=SealPuzzle.Parse(Resources.Load<TextAsset>("TetSealsF2").text);
            return SealSession.Restore(previous[current.Stage],saved);
        }
        return SealSession.Restore(current,saved);
    }
    public static string Difficulty(int index) => Puzzle(index)?.Difficulty ?? (index switch {
        1 or 2 or 7=>"Easy",3 or 8 or 13=>"Normal",_=>"Hard"
    });
    public const string ProposedSku="gba_tet_2027";
    public static readonly SeasonLibrary Library=new();
    static TetEvent() { Library.Register(ProposedSku,SeasonWorld.Spring); }
    public static SeasonWorld World => SeasonWorld.Vietnam;
    public static bool Installed => SeasonSkin.Installed(SeasonWorld.Tet);
    public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public static bool Preview
    {
        get {
#if GB_QA05
            return Installed && Application.identifier=="com.midflow.ghostbubble.qa" && !World.Live(Now);
#else
            return false;
#endif
        }
    }
    public static bool Free => World.Live(Now) || Preview;
    public static bool RescuePreview(int index)
    {
#if GB_QA05
        return (index==7 || index==13) && Preview && index>Record.Open;
#else
        return false;
#endif
    }
    public static bool Accessible => Installed && (Preview || World.CanPlay(SeasonWorld.Spring,Now,Library));
    public static int Day => (int)((Now+7*3600)/86400);
    public static ChapterProgress Record => Progress.Current.Tet;
    public static string[] Stage(int index)
    {
        if (index<1 || index>Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (stages==null)
        {
            var rows=Resources.Load<TextAsset>("Tet2027").text.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            if (rows.Length!=Count) throw new FormatException("Tết chapter count");
            var parsed=new string[Count][];
            for(int i=0;i<Count;i++)
            {
                var row=rows[i].Split(' ');
                if (row.Length!=5 || int.Parse(row[2])!=i+1 ||
                    !Enum.TryParse(row[0],out ChallengeMode mode) ||
                    mode is ChallengeMode.Endless or ChallengeMode.Survival ||
                    int.Parse(row[1])<1 || int.Parse(row[1])>ChallengeRules.Count(mode) ||
                    Array.Exists(row[4].Split('/'),s=>s.Length!=11 || Array.Exists(s.ToCharArray(),x=>!".12345".Contains(x))))
                    throw new FormatException("Invalid Tết stage "+(i+1));
                parsed[i]=row;
            }
            stages=parsed;
        }
        return stages[index-1];
    }
}
