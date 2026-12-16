using System;

// Indexed by mode stage, never by the campaign ID reused to load the scene.
public sealed class ModeTactics
{
    public static bool Enabled(ChallengeMode mode,int stage) => mode switch
    {
        ChallengeMode.Boss => stage>=3,
        ChallengeMode.Rescue or ChallengeMode.Precision => stage>=4,
        _ => false
    };
    static readonly int[] Seeds={1729,42,2026};
    static readonly Random random=new Random();
    static int previous=-1;
    static ChallengeMode previousMode;
    static int previousStage;
    public static int DrawSeed(ChallengeMode mode,int stage)
    {
        int index=previousMode==mode && previousStage==stage ?
            (previous+1+random.Next(2))%3 : random.Next(3);
        previous=index;
        previousMode=mode;
        previousStage=stage;
        return Seeds[index];
    }

    public readonly int Stage,Variant;
    public readonly ChallengeMode Mode;
    public bool Elite => Stage%5==0;
    public int Layers => Mode==ChallengeMode.Rescue ? (Elite ? 3 : Stage>=14 || Variant==2 ? 2 : 1) : 0;
    public int Fuse {get; private set;}
    public int Armor;
    public int Pulse(bool rage) => rage ? 2 : Elite || Variant==2 ? 2 : 3;
    public bool Countered {get; private set;}
    public int Mistakes {get; private set;}
    int prior, broken;
    public ModeTactics(ChallengeMode mode,int stage,int seed)
    {
        Mode=mode;
        Stage=stage;
        Variant=Math.Max(0,Array.IndexOf(Seeds,seed));
        if (mode==ChallengeMode.Rescue) Fuse=MaxFuse;
    }
    // The outer knot buys one turn, but cannot store time beyond a fresh rescue.
    internal void Refill() => Fuse=MaxFuse;
    public void CutSilk() => Fuse=Math.Min(Fuse+1,MaxFuse+1);
    public int MaxFuse => (Elite ? 5 : 7)+(Variant==1 ? 1 : 0);
    public int Wall(int turn)
    {
        if (Mode!=ChallengeMode.Precision) return 0;
        int period=Stage>=16 || Elite ? 2 : 3;
        if ((turn-1)%period!=0) return 0;
        return ((turn/period+Stage+Variant)%2==0) ? -1 : 1;
    }

    public string Settle(int turn,int wall,int progress,bool complete,int breaks=0,int armor=0,bool pair=false)
    {
        if (Mode==ChallengeMode.Precision && Wall(turn)!=0 && Wall(turn)!=wall)
        {
            Mistakes++;
            if (Elite || Mistakes>=2) return "bank";
        }
        if (Mode==ChallengeMode.Rescue)
        {
            Fuse=progress>prior ? MaxFuse : Math.Max(0,Fuse-1);
            prior=progress;
            if (!complete && Fuse==0) return "fuse";
        }
        if (Mode==ChallengeMode.Boss)
        {
            Countered=breaks>broken || pair;
            broken=breaks;
            Armor=armor;
        }
        return null;
    }
}
