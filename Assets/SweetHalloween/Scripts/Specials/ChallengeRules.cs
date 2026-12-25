using System;

public enum ChallengeMode { None, Rescue, Precision, Boss, Endless, TimeAttack, ClearAll, Survival }

public sealed class ChallengeRules
{
    // Stable legacy IDs are routing keys only. Each mode owns its cells and cover positions.
    static readonly System.Collections.Generic.Dictionary<(ChallengeMode,int),string[]> Boards = LoadBoards();
    static System.Collections.Generic.Dictionary<(ChallengeMode,int),string[]> LoadBoards()
    {
        var boards = new System.Collections.Generic.Dictionary<(ChallengeMode,int),string[]>();
        foreach (var line in (UnityEngine.Resources.Load<UnityEngine.TextAsset>("ModeBoards").text+"\n"+
            UnityEngine.Resources.Load<UnityEngine.TextAsset>("PressureStages").text).Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = line.Trim().Split(' ');
            var mode = (ChallengeMode)Enum.Parse(typeof(ChallengeMode), fields[0]);
            int stage = int.Parse(fields[1]);
            if (fields.Length!=5 || stage<1 || stage>Count(mode) ||
                Array.Exists(fields[4].Split('/'), row=>row.Length!=11))
                throw new FormatException("Invalid challenge board " + line);
            boards.Add((mode,stage),fields);
        }
        if (boards.Count!=145) throw new FormatException("Incomplete challenge catalogue");
        return boards;
    }
    public int Streak { get; private set; }
    public bool EarnedShot { get; private set; }
    public bool ChargeWave(bool damage)
    {
        if (Mode!=ChallengeMode.Endless || EarnedShot) return false;
        Streak=damage ? Streak+1 : 0;
        if (Streak<3) return false;
        EarnedShot=true;
        return true;
    }

    public void RestoreWave(int streak)
    {
        if (Mode!=ChallengeMode.Endless || streak is <0 or >3)
            throw new ArgumentOutOfRangeException(nameof(streak));
        Streak=streak;
        EarnedShot=streak==3;
        Goal.Progress=Stage.Removed;
    }

    public readonly string Cells;
    public readonly int Seconds;
    // A lantern is lit by a damaging turn, never by stalling or a large single cascade.
    readonly int eventStage;
    public int LanternTarget => eventStage==3 ? 5 : eventStage==8 ? 6 : Mode switch
    {
        ChallengeMode.Endless => Math.Min(6,4+(Wave-1)/8),
        ChallengeMode.Rescue or ChallengeMode.Precision or ChallengeMode.Boss => 3,
        _ => 0
    };
    public readonly string Runes;
    public static int Template(int row,int column) =>
        Math.Max(0, Boards[(ChallengeMode.Endless,1+row%30)][4][column]-'0');
    public int DropEvery => Mode switch
    {
        // Two onboarding waves. Every fifth is a pressure peak followed by a breather.
        ChallengeMode.Endless when Wave<=2 || Wave%5==1 => 0,
        ChallengeMode.Endless when Wave%5==0 => 1,
        ChallengeMode.Endless => Wave>=8 ? 2 : 3,
        ChallengeMode.Boss => Enraged ? 1 : 2,
        ChallengeMode.Rescue when Wave>=8 => 2,
        ChallengeMode.ClearAll when Wave>=13 => 3,
        _ => 0
    };
    public static int Count(ChallengeMode mode) => mode switch
    {
        ChallengeMode.Boss => 15,
        ChallengeMode.ClearAll or ChallengeMode.TimeAttack => 20,
        ChallengeMode.Survival => 1,
        ChallengeMode.Rescue or ChallengeMode.Precision or ChallengeMode.Endless => 30,
        _ => 0
    };
    public readonly ChallengeMode Mode;
    public readonly int Wave, Level, Shots;
    public readonly StageRules Stage;
    public StageGoal Goal => Stage.Goals[0];

    // Par is a medal threshold, never extra ammunition.
    static readonly int[] rescuePar = { 5,5,5,5,6,4,2,3,3,4,6,4,6,5,8,4,6,5,4,7,5,3,3,5,6,4,5,3,6,9 };
    static readonly int[] precisionPar = { 4,4,6,3,4,2,3,3,5,4,4,3,3,3,4,6,2,7,5,9,4,5,3,5,7,6,4,5,5,5 };
    static readonly int[] bossPar = { 5,4,4,3,4,4,4,4,5,6,4,4,5,4,8 };
    static readonly int[] health = { 36,42,46,49,50,54,57,59,61,63,66,69,72,76,81 };
    public int Par => Math.Max(LanternTarget,Mode switch
    {
        ChallengeMode.Rescue => rescuePar[Wave-1],
        ChallengeMode.Precision => precisionPar[Wave-1],
        ChallengeMode.Boss => bossPar[Wave-1],
        ChallengeMode.TimeAttack => 7+Wave/3,
        ChallengeMode.ClearAll => Shots-4,
        _ => Shots
    });

    public int Medal(int used,bool won)
    {
        if (Mode==ChallengeMode.Survival || (!won && used==0)) return 0;
        if (used < 1 || used > Shots + (EarnedShot ? 1 : 0)) throw new ArgumentOutOfRangeException(nameof(used));
        if (!won || Mode==ChallengeMode.Endless) return 0;
        return used<=Par ? 3 : used<=Par+2 ? 2 : 1;
    }

    public bool Enraged => Mode==ChallengeMode.Boss && Goal.Progress*2>=Goal.Amount;
    public int ShieldPeriod => Enraged ? 2 : 3;
    // Shield pulses accelerate below half health.
    // Avoid the final two playable colors so there is always a counter-move.
    public static int ShieldTarget(BoardEngine board, int sequence,int period=3)
    {
        if (sequence <= 0 || sequence % period != 0) return -1;
        int exposed = 0, target = -1;
        for (int id = board.Count - 1; id >= 0; id--)
        {
            if (board[id] is < 1 or > 5) continue;
            if (++exposed == 1) target = id;
            if (exposed == 3) return target;
        }
        return -1;
    }

    public ChallengeRules(ChallengeMode mode,int wave) : this(mode,wave,null) {}
    internal ChallengeRules(ChallengeMode mode,int wave,string[] seasonal)
    {
        if (wave < 1 || (mode != ChallengeMode.Endless && wave > Count(mode)))
            throw new ArgumentOutOfRangeException(nameof(wave));
        Mode = mode;
        Wave = wave;
        var fields = seasonal ?? Boards[(mode==ChallengeMode.Survival ? ChallengeMode.Endless : mode,1+(wave-1)%Count(mode))];
        Level = int.Parse(fields[2]);
        eventStage=seasonal==null ? 0 : Level;
        Cells = fields[4].Replace("/", "");
        var anchors = fields[3].Split(',');
        if (mode is ChallengeMode.Rescue or ChallengeMode.Boss)
        {
            if (anchors.Length!=3) throw new FormatException("Expected three anchors");
            foreach (string value in anchors)
                if (Cells[int.Parse(value)]=='.') throw new FormatException("Empty anchor");
        }
        switch (mode)
        {
            case ChallengeMode.Survival:
                Shots = 15;
                Runes = "Bomb,Line";
                Stage = new StageRules("", "ClearBubbles:12");
                break;
            case ChallengeMode.TimeAttack:
            case ChallengeMode.ClearAll:
                Runes = fields[3];
                Seconds = mode==ChallengeMode.TimeAttack ? 39-wave/2 : 0;
                Shots = Seconds>0 ? 120 : 10+wave/2;
                Stage = new StageRules("", "ClearBubbles:"+Cells.Replace(".", "").Length);
                break;
            case ChallengeMode.Rescue:
                Shots = 15;
                Stage = new StageRules($"{anchors[0]}:Web,{anchors[2]}:Web,{anchors[1]}:Web", "RescueGhosts:3");
                break;
            case ChallengeMode.Precision:
                Shots = 12;
                Stage = new StageRules("", "PrecisionClear:12");
                break;
            case ChallengeMode.Boss:
                Shots = 15;
                Stage = new StageRules($"{anchors[0]}:Shield,{anchors[1]}:Shield,{anchors[2]}:Frozen", "DefeatBoss:"+health[wave-1]);
                break;
            case ChallengeMode.Endless:
                Shots = Math.Max(8, 15 - (wave - 1) / 2);
                if (wave%5==0) Runes="FrozenGate";
                else if (wave>=4 && wave%5==4) Runes="Chain";
                else if (wave>=6 && wave%5==1) Runes="Bomb";
                Stage = new StageRules("", "ClearBubbles:" + (12 + 2 * Math.Min(10, wave - 1)));
                break;
            default: throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }
}
