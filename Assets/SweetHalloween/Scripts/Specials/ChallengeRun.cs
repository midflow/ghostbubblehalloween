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

    static string Key(ChallengeMode mode) => "Practice.v1."+mode;
    public static int Unlocked(ChallengeMode mode) => Mathf.Clamp(PlayerPrefs.GetInt(Key(mode),1),1,ChallengeRules.Count(mode));

    public static void Begin(ChallengeMode mode, int stage = 1)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        End();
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
        if (won && Mode == ChallengeMode.Endless)
        {
            carriedScore = TotalScore;
            mainscript.Score = 0;
            rules = new ChallengeRules(Mode, Wave + 1);
            SceneManager.LoadSceneAsync("game");
            return;
        }
        if (won && !Application.isBatchMode && Wave == Unlocked(Mode) && Wave < ChallengeRules.Count(Mode))
        {
            PlayerPrefs.SetInt(Key(Mode),Wave+1);
            PlayerPrefs.Save();
        }
        Won = won;
        Finished = true;
    }
}
