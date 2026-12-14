using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// A QA run owns no campaign level selection, checkpoint, inventory or reward.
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
        Finished = Won = false;
        SceneManager.sceneLoaded -= SceneChanged;
    }

    static void SceneChanged(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != "game") End();
    }

    public static bool RecordFailed { get; private set; }
    public static int Award { get; private set; }
    public static int Unlocked(ChallengeMode mode) => mode==ChallengeMode.Endless ? 1 :
        GhostBubble.Progress.Current.modeOpen[(int)mode-1];

    public static void Begin(ChallengeMode mode, int stage = 1)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!Application.isBatchMode && stage>Unlocked(mode)) throw new InvalidOperationException("Locked stage");
        End();
        RecordFailed = false;
        Award = 0;
        rules = new ChallengeRules(mode, stage);
        SceneManager.sceneLoaded += SceneChanged;
#else
        throw new InvalidOperationException("Challenges require a QA build");
#endif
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
        if (!Application.isBatchMode)
        {
            int coins = GhostBubble.Progress.Current.coins;
            int rating = won ? 1 + (LevelData.LimitAmount >= rules.Shots*.2f ? 1 : 0)
                + (LevelData.LimitAmount >= rules.Shots*.4f ? 1 : 0) : 0;
            if (won && Mode==ChallengeMode.Precision)
                rating = mainscript.Instance.Session.Sequence<=Par ? 3 : mainscript.Instance.Session.Sequence<=Par+2 ? 2 : 1;
            RecordFailed = !GhostBubble.Progress.RecordMode(rules,TotalScore,rating);
            Award = GhostBubble.Progress.Current.coins-coins;
        }
        if (won && Mode == ChallengeMode.Endless)
        {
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
