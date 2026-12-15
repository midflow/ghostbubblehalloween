using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Mode records are independent of the campaign selection, checkpoint and inventory.
public static class ChallengeRun
{
    static ChallengeRules rules;
    static int carriedScore;
    public static bool Active => rules != null;
    public static ChallengeMode Mode => rules?.Mode ?? ChallengeMode.None;
    public static int Wave => rules?.Wave ?? 0;
    internal static string Cells => rules.Cells;
    public static int Par => rules.Par;
    public static int ShieldPeriod => rules.ShieldPeriod;
    public static bool Enraged => rules.Enraged;
    public static int Level => rules.Level;
    public static int TotalScore => carriedScore + mainscript.Score;
    public static bool Finished { get; private set; }
    public static bool Won { get; private set; }
    public static int Progress => Mode == ChallengeMode.Precision && mainscript.Instance
        ? mainscript.Instance.TargetCounter1 : rules?.Goal.Progress ?? 0;
    public static int Target => Mode == ChallengeMode.Precision ? 6 : rules?.Goal.Amount ?? 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void End()
    {
        rules = null;
        carriedScore = 0;
        Finished = Won = RecordFailed = false;
        PreviousCleared = PreviousTarget = Rating = Award = 0;
        SceneManager.sceneLoaded -= SceneChanged;
    }

    static void SceneChanged(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != "game") End();
    }

    public static bool RecordFailed { get; private set; }
    public static int PreviousCleared { get; private set; }
    public static int PreviousTarget { get; private set; }
    public static int Rating { get; private set; }
    public static int Award { get; private set; }
    public static int Unlocked(ChallengeMode mode) => mode==ChallengeMode.Endless ? 1 :
        GhostBubble.Progress.Current.modeOpen[(int)mode-1];

    public static void Begin(ChallengeMode mode, int stage = 1)
    {
        if (stage < 1 || stage > ChallengeRules.Count(mode))
            throw new ArgumentOutOfRangeException(nameof(stage));
#if UNITY_EDITOR
        bool probe = Application.isBatchMode;
#else
        const bool probe = false;
#endif
        if (!probe && stage>Unlocked(mode)) throw new InvalidOperationException("Locked stage");
        var next = new ChallengeRules(mode, stage);
        End();
        rules = next;
        SceneManager.sceneLoaded += SceneChanged;
    }

    internal static StageRules Open()
    {
        LevelData.LimitAmount = rules.Shots;
        return rules.Stage;
    }

    internal static void Resolve(bool won)
    {
        GamePlay.Instance.GameStatus = GameState.WaitForPopup;
        if (Finished) return;
        Rating = rules.Medal(mainscript.Instance.Session.Sequence,won);
        if (!Application.isBatchMode)
        {
            int coins = GhostBubble.Progress.Current.coins;
            RecordFailed = !GhostBubble.Progress.RecordMode(rules,TotalScore,Rating);
            Award = GhostBubble.Progress.Current.coins-coins;
        }
        if (won && Mode == ChallengeMode.Endless)
        {
            PreviousCleared = Progress;
            PreviousTarget = Target;
            carriedScore = TotalScore;
            mainscript.Score = 0;
            rules = new ChallengeRules(Mode, Wave + 1);
            SceneManager.LoadSceneAsync("game");
            return;
        }
        Won = won;
        Finished = true;
    }
}
