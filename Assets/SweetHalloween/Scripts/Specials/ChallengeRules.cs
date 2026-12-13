using System;

public enum ChallengeMode { None, Rescue, Precision, Boss, Endless }

public sealed class ChallengeRules
{
    static readonly int[] waves = { 1, 3, 7, 6, 8, 4, 10 };
    public readonly ChallengeMode Mode;
    public readonly int Wave, Level, Shots;
    public readonly StageRules Stage;
    public StageGoal Goal => Stage.Goals[0];

    // Every third shot the boss protects the next exposed front-line cell.
    // Avoid the final two playable colors so there is always a counter-move.
    public static int ShieldTarget(BoardEngine board, int sequence)
    {
        if (sequence <= 0 || sequence % 3 != 0) return -1;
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
        if (wave < 1 || (mode != ChallengeMode.Endless && wave != 1))
            throw new ArgumentOutOfRangeException(nameof(wave));
        Mode = mode;
        Wave = wave;
        Level = 1;
        switch (mode)
        {
            case ChallengeMode.Rescue:
                Shots = 15;
                Stage = new StageRules("12:Web,27:Web,19:Web", "RescueGhosts:3");
                break;
            case ChallengeMode.Precision:
                Shots = 12;
                Stage = new StageRules("", "PrecisionClear:12");
                break;
            case ChallengeMode.Boss:
                Shots = 15;
                Stage = new StageRules("12:Shield,19:Shield,27:Frozen", "DefeatBoss:36");
                break;
            case ChallengeMode.Endless:
                Level = waves[(wave - 1) % waves.Length];
                Shots = Math.Max(8, 15 - (wave - 1) / 2);
                Stage = new StageRules("", "ClearBubbles:" + (12 + Math.Min(20, wave - 1)));
                break;
            default: throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }
}
