using System;

public enum ChallengeMode { None, Rescue, Precision, Boss, Endless }

public sealed class ChallengeRules
{
    // QA catalogue. Each row binds the original XML ID to three occupied cells.
    static readonly (int level, int a, int b, int c)[] layouts =
    {
        (1, 12, 19, 27),
        (3, 11, 33, 44),
        (7, 9, 29, 40),
        (6, 12, 36, 48),
        (8, 15, 46, 61),
        (4, 17, 52, 70),
        (10, 19, 61, 90),
        (11, 12, 50, 75),
        (27, 146, 251, 303),
        (91, 19, 81, 113),
        (37, 79, 166, 211),
        (42, 143, 319, 407),
        (48, 46, 134, 195),
        (56, 15, 58, 84),
        (58, 13, 58, 80),
        (60, 13, 51, 72),
        (62, 12, 36, 50),
        (64, 12, 40, 69),
        (66, 10, 49, 71),
        (68, 8, 29, 49),
        (70, 18, 74, 113),
        (72, 19, 71, 104),
        (74, 19, 94, 125),
        (76, 20, 78, 104),
        (78, 16, 60, 86),
        (80, 23, 80, 119),
        (82, 14, 52, 80),
        (84, 15, 84, 107),
        (86, 29, 105, 157),
        (87, 26, 85, 144)
    };
    public static int Count(ChallengeMode mode) => mode switch
    {
        ChallengeMode.Boss => 15,
        ChallengeMode.Rescue or ChallengeMode.Precision or ChallengeMode.Endless => layouts.Length,
        _ => 0
    };
    public readonly ChallengeMode Mode;
    public readonly int Wave, Level, Shots;
    public readonly StageRules Stage;
    public StageGoal Goal => Stage.Goals[0];

    // Par is a medal threshold, never extra ammunition.
    static readonly int[] par = {
        6,5,6,5,7,6,4,5,9,9, 9,11,8,6,8,8,9,7,10,7, 6,9,8,10,7,9,7,8,10,12
    };
    static readonly int[] health = {36,36,38,38,40,40,42,42,44,44,46,46,48,50,52};
    public int Par => Mode==ChallengeMode.Precision ? par[Wave-1] : Shots;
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

    public ChallengeRules(ChallengeMode mode, int wave)
    {
        if (wave < 1 || (mode != ChallengeMode.Endless && wave > Count(mode)))
            throw new ArgumentOutOfRangeException(nameof(wave));
        Mode = mode;
        Wave = wave;
        var layout = layouts[(wave-1)%layouts.Length];
        Level = layout.level;
        switch (mode)
        {
            case ChallengeMode.Rescue:
                Shots = 15;
                Stage = new StageRules($"{layout.a}:Web,{layout.c}:Web,{layout.b}:Web", "RescueGhosts:3");
                break;
            case ChallengeMode.Precision:
                Shots = 12;
                Stage = new StageRules("", "PrecisionClear:12");
                break;
            case ChallengeMode.Boss:
                Shots = 15;
                Stage = new StageRules($"{layout.a}:Shield,{layout.b}:Shield,{layout.c}:Frozen", "DefeatBoss:"+health[wave-1]);
                break;
            case ChallengeMode.Endless:
                Shots = Math.Max(8, 15 - (wave - 1) / 2);
                Stage = new StageRules("", "ClearBubbles:" + (12 + Math.Min(20, wave - 1)));
                break;
            default: throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }
}
