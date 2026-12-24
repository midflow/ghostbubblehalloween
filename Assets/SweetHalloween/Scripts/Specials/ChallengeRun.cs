using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Mode records are independent of the campaign selection, checkpoint and inventory.
public static class ChallengeRun
{
    static ChallengeRules rules;
    static int carriedScore;
    static bool waveAssisted;
    public static int Streak => rules?.Streak ?? 0;
    public static int BonusTurn { get; private set; }
    public static ModeTactics Tactics { get; private set; }
    public static int NextWall => Tactics?.Wall(mainscript.Instance.Session.Sequence+1) ?? 0;
    public static GameplayPressure Pressure { get; private set; }
    public static GhostBubble.Checkpoint Resume { get; private set; }
    public static bool Expanded => UsesPressureSlot(Mode);
    public static bool UsesPressureSlot(ChallengeMode mode) => mode is ChallengeMode.Survival or ChallengeMode.TimeAttack or ChallengeMode.ClearAll;
    public static int SeasonStage { get; private set; }
    public static bool SavesRun => SeasonStage==0 && (Expanded || Mode==ChallengeMode.Endless);
    public static int CarriedScore => carriedScore;
    public static bool PreviousAid => waveAssisted;
    public static bool Survival => Mode==ChallengeMode.Survival;
    public static bool Timed => Mode==ChallengeMode.TimeAttack;
    public static string Failure { get; private set; }
    public static int DropEvery => rules?.DropEvery ?? 0;
    public static bool Descending => Survival || DropEvery>0;
    public static int Lanterns {get; private set;}
    public static int Needed => rules?.LanternTarget ?? 0;
    public static int StageId => rules?.Wave ?? 0;
    public static int Remaining => mainscript.Instance && mainscript.Instance.creatorBall?.Board!=null
        ? mainscript.Instance.creatorBall.Board.Occupied : 0;

    public static void InstallPressure(BoardView board)
    {
        if (!Active) return;
        if (ModeTactics.Enabled(Mode,Wave))
        {
            Tactics = new ModeTactics(Mode,Wave,LevelData.AttemptSeed);
            board.InstallTactics(Tactics);
        }
        Lanterns=0;
        BonusTurn=0;
        Pressure = Resume?.pressure == null ? new GameplayPressure(rules.Seconds, Survival, LevelData.AttemptSeed)
            : JsonUtility.FromJson<GameplayPressure>(JsonUtility.ToJson(Resume.pressure));
        if (Mode==ChallengeMode.Endless && Resume!=null)
        {
            Lanterns=Resume.lanterns;
            rules.RestoreWave(Resume.streak);
            carriedScore=Resume.carriedScore;
            waveAssisted=Resume.previousAid;
        }
        if (Resume==null)
        {
            board.InstallRunes(rules.Runes);
            if (Mode==ChallengeMode.Endless) board.InstallTreat(LevelData.AttemptSeed,Wave);
        }
        else board.RestoreRunes(Pressure.runes);
    }

    public static bool Objective(bool complete, BoardView board)
    {
        if (!Active) return complete;
        if (Needed>0 && board.Damaged && Lanterns<Needed) Lanterns++;
        if (Tactics!=null)
        {
            var game=mainscript.Instance;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"GB_TACTIC mode={Mode} stage={Wave} turn={game.Session.Sequence} route={Tactics.Variant+1} required={Tactics.Wall(game.Session.Sequence)} wall={game.FirstWall} fuse={Tactics.Fuse} armor={board.Armor}");
#endif
            Failure=Tactics.Settle(game.Session.Sequence,game.FirstWall,Progress,complete,
                board.Stage.Broken,board.Armor,game.Specials.LastSecond!=SpecialKind.None);
            if (Failure!=null) return false;
            if (Mode==ChallengeMode.Boss && Tactics.Armor>0) return false;
        }
        if (Survival) return false;
        if (Expanded) complete=board.Occupied==0;
        bool ready=Lanterns>=Needed && mainscript.Instance.Session.Sequence>=3;
        if (!ready && board.Occupied==0) board.Refill();
        return complete && ready;
    }

    public static void Boundary(mainscript game, bool settled)
    {
        if (!Active || Finished || Pressure==null || game.Session.Phase==ShotPhase.Win) return;
        if (game.Session.Phase is ShotPhase.Shooting or ShotPhase.Attach) return;
        var board = game.creatorBall.Board;
        if (settled)
        {
            if (rules.ChargeWave(board.Damaged))
            {
                BonusTurn=game.Session.Sequence;
                LevelData.LimitAmount++;
                game.Session.Rescue();
            }
            if (Survival)
            {
                bool surge=Pressure.SurvivalShot(board.Fallen, board.Occupied==0);
                if (surge) Pressure.ScheduleFlood();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"GB_SURGE seq={game.Session.Sequence} fallen={board.Fallen} dry={Pressure.misses} feed={surge} occupied={board.Occupied}");
#endif
                LevelData.LimitAmount = rules.Shots;
            }
            else Pressure.Settle(board.Matched==0 && board.Fallen==0 && game.Specials.LastFirst==SpecialKind.None,DropEvery);
        }
        if (game.HoldFeed) return;
        if (Survival) Pressure.ProtectFeed();
        int initialRows=Pressure.rows;
        if (Pressure.Expired) Failure = "time";
        while (Failure==null && Pressure.pending>0)
        {
            Pressure.pending--;
            if (!board.Descend(Pressure, Survival)) Failure = "line";
            Debug.Log($"GB_DROP tick={Pressure.tick} rows={Pressure.rows} tier={Pressure.tier} wave={Wave} hash={board.Model.Fingerprint():X8} occupied={board.Occupied}");
        }
        if (Descending && board.Danger) Failure = "line";
        if (Survival && Pressure.rows>initialRows)
            game.creatorBall.ShowFeed(Pressure.rows-initialRows);
        if (Failure==null && game.Session.Phase==ShotPhase.Lose) Failure = "shots";
        if (Failure==null) return;
        game.Session.Fail();
        if (!settled) Resolve(false);
    }
    public static bool Active => rules != null;
    public static ChallengeMode Mode => rules?.Mode ?? ChallengeMode.None;
    public static int Wave => Survival ? Pressure?.Wave ?? 1 : StageId;
    internal static string Cells => rules.Cells;
    public static int Par => rules.Par;
    public static int ShieldPeriod => Tactics?.Pulse(Enraged) ?? rules.ShieldPeriod;
    public static bool Enraged => rules.Enraged;
    public static int Level => rules.Level;
    public static int TotalScore => carriedScore + mainscript.Score;
    public static bool Assisted => waveAssisted || Pressure?.assisted==true || Pressure?.spellAid==true;
    public static bool CanEquip => SeasonStage==0 && Mode is ChallengeMode.Rescue or ChallengeMode.Boss or ChallengeMode.Endless or ChallengeMode.Precision &&
        !Finished && !Assisted && Pressure!=null && mainscript.Instance &&
        GamePlay.Instance.GameStatus==GameState.Pause && mainscript.Instance.Session.Phase==ShotPhase.Ready &&
        !Grid.waitForAnim && !mainscript.Instance.creatorBall.Moving && !mainscript.Instance.Specials.Pending &&
        (mainscript.Instance.Specials[0]==SpecialKind.None || mainscript.Instance.Specials[1]==SpecialKind.None);

    public static bool Equip(SpecialKind kind,GhostBubble.AidQuote quote)
    {
        if (!CanEquip) return false;
        var pouch=mainscript.Instance.Specials;
        int previous=pouch.Save();
        if (!pouch.Grant(kind)) return false;
        if (!GhostBubble.Progress.ReserveAid(quote))
        {
            pouch.Restore(previous);
            return false;
        }
        Pressure.spellAid=true;
        GhostBubble.Progress.ConfirmRelief();
        return true;
    }
    public static bool CanContinue => SeasonStage==0 && Finished && !Won && !RecordFailed && !Assisted && Pressure!=null &&
        Mode is not (ChallengeMode.Survival or ChallengeMode.Precision) &&
        Failure is "shots" or "time" or "fuse" && (Failure!="fuse" || LevelData.LimitAmount>0);
    public static bool Continue(GhostBubble.AidQuote quote)
    {
        if (!CanContinue || !GhostBubble.Progress.ReserveAid(quote)) return false;
        if (Failure=="fuse") Tactics.Refill();
        else if (Failure=="time") Pressure.deadline+=10*GameplayPressure.Hz;
        else LevelData.LimitAmount+=3;
        Pressure.assisted=true;
        Failure=null;
        Finished=false;
        mainscript.Instance.Session.Rescue();
        GamePlay.Instance.GameStatus=GameState.Playing;
        GhostBubble.Progress.ConfirmRelief();
        return true;
    }
    public static bool Finished { get; private set; }
    public static bool Won { get; private set; }
    public static int Progress => Expanded ? Remaining : Mode == ChallengeMode.Precision && mainscript.Instance
        ? mainscript.Instance.TargetCounter1 : rules?.Goal.Progress ?? 0;
    public static int Target => Expanded ? rules.Goal.Amount : Mode == ChallengeMode.Precision ? 6 : rules?.Goal.Amount ?? 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void End()
    {
        rules = null;
        SeasonStage=0;
#if GB_QA05
        previewRescue=false;
#endif
        Pressure = null;
        Lanterns=0;
        Tactics = null;
        Resume = null;
        Failure = null;
        carriedScore = 0;
        waveAssisted=false;
        Finished = Won = RecordFailed = false;
        PreviousCleared = PreviousTarget = Rating = Award = 0;
        SceneManager.sceneLoaded -= SceneChanged;
    }

    static void SceneChanged(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != "game") End();
    }

#if GB_QA05
    // A locked shortcut is playable, but cannot grant medals, coins or open the next stage.
    // Latch on entry. Crossing a festival boundary cannot turn practice into a paid clear.
    static bool previewRescue;
    public static bool PreviewStage => Active && (SeasonStage!=0 ? previewRescue :
        Mode is not (ChallengeMode.Endless or ChallengeMode.Survival) && StageId>Unlocked(Mode));
#endif
    public static bool RecordFailed { get; private set; }
    public static int PreviousCleared { get; private set; }
    public static int PreviousTarget { get; private set; }
    public static int Rating { get; private set; }
    public static int Award { get; private set; }
    public static int Unlocked(ChallengeMode mode) => mode is ChallengeMode.Endless or ChallengeMode.Survival ? 1 :
        GhostBubble.Progress.Current.modeOpen[GhostBubble.Profile.ModeKey(mode)];

    public static void Begin(ChallengeMode mode, int stage = 1, GhostBubble.Checkpoint resume = null)
    {
        if (resume!=null && mode==ChallengeMode.Endless &&
            (!GhostBubble.Progress.ValidWave(resume) || resume.stageId!=stage))
            throw new ArgumentException("Invalid Wave Run checkpoint");
        bool resumingWave=mode==ChallengeMode.Endless && resume!=null;
        if (stage < 1 || (!resumingWave && stage > ChallengeRules.Count(mode)))
            throw new ArgumentOutOfRangeException(nameof(stage));
#if UNITY_EDITOR
        bool probe = Application.isBatchMode;
#else
        bool probe = false;
#endif
#if GB_QA05
        probe=Application.identifier=="com.midflow.ghostbubble.qa";
#endif
        if (!probe && !resumingWave && stage>Unlocked(mode)) throw new InvalidOperationException("Locked stage");
        var next = new ChallengeRules(mode, stage);
        End();
        rules = next;
        Resume = resume;
        SceneManager.sceneLoaded += SceneChanged;
    }

    public static bool BeginTet(int index)
    {
        if(TetEvent.Puzzle(index)!=null) return false;
        var row=TetEvent.Stage(index);
        bool practice=TetEvent.RescuePreview(index);
        if (!(Application.isBatchMode && Application.isEditor) &&
            (!TetEvent.Accessible || (index>TetEvent.Record.Open && !practice))) return false;
        var next=new ChallengeRules(Enum.Parse<ChallengeMode>(row[0]),int.Parse(row[1]),row);
        End();
        SeasonStage=index;
#if GB_QA05
        previewRescue=practice;
#endif
        rules=next;
        SceneManager.sceneLoaded+=SceneChanged;
        return true;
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
        if (Mode==ChallengeMode.Endless) waveAssisted=Assisted;
        Rating = Assisted ? (won && Mode!=ChallengeMode.Endless ? 1 : 0) : rules.Medal(mainscript.Instance.Session.Sequence,won);
        if (!Application.isBatchMode
#if GB_QA05
            && !PreviewStage
#endif
            )
        {
            int coins = GhostBubble.Progress.Current.coins;
            RecordFailed = !GhostBubble.Progress.RecordMode(rules,TotalScore,Rating);
            Award = GhostBubble.Progress.Current.coins-coins;
        }
        if (won && Mode == ChallengeMode.Endless)
        {
            PreviousCleared = Progress;
            PreviousTarget = Target;
            Finished=Won=true;
            if (!Application.isBatchMode)
            {
                var ui=UnityEngine.Object.FindFirstObjectByType<VillageScreen>();
                if (ui) { ui.WaveCleared(AdvanceWave); return; }
            }
            AdvanceWave();
            return;
        }
        Debug.Log($"GB_END mode={Mode} stage={Wave} tick={Pressure?.tick} reason={Failure ?? "clear"} score={TotalScore}");
        Won = won;
        Finished = true;
    }

    static void AdvanceWave()
    {
        Finished=Won=false;
        Resume = null;
        carriedScore = TotalScore;
        mainscript.Score = 0;
        rules = new ChallengeRules(Mode, Wave + 1);
        SceneManager.LoadSceneAsync("game");
    }
}
