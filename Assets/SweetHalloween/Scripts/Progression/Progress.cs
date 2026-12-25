using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GhostBubble
{
    public static class Progress
    {
        static readonly string[] BoostKeys = { "FiveBallsBoost", "ColorBallBoost", "FireBallBoost" };
        static ProfileStore store;
        static Profile profile;
        static bool initialized, pendingResume, available;
        static int lastSequence = -1;
        static readonly Economy config = new();
        public static Profile Current { get { Initialize(); return profile; } }
        public static bool SaveOk { get; private set; } = true;
        public static int Today => (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400);
        public static int DailyLevel => Current.Challenge(Today, LevelData.CampaignLength);
        public static bool DailyReady => Today > Current.claimDay;
        public static int WeeklyTarget => config.weeklyTarget;
        public static int WeeklyWins => (Today + 3) / 7 == Current.week ? Current.weeklyWins : 0;
        public static bool CanResume => !ChallengeRun.Active && Current.session != null && available && !pendingResume;
        static bool Isolated => Application.isBatchMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            initialized = pendingResume = available = false;
            store = null;
            profile = null;
            SaveOk = true;
            lastSequence = -1;
        }

        public static void Initialize()
        {
            if (initialized) return;
            if (ChallengeRun.Active)
            {
                profile ??= new Profile();
                return;
            }
            initialized = true;
            profile = new Profile();
            if (Isolated) return;
            try
            {
                store = new ProfileStore(Application.persistentDataPath, "guest");
                profile = store.Load(() => new Profile());
                if (profile.RecoverRelief()) store.SaveCritical(profile);
                profile.Import(key => PlayerPrefs.GetInt(key));
                profile.MigrateModes(key=>PlayerPrefs.GetInt(key,1));
                // Settings can be saved before the map ever creates the counters.
                // Never re-interpret a persisted zero, even without a deadline.
                if (profile.revision == 0) ReadLegacyCounters();
                else RestoreMissingKeys();
                available = ValidCheckpoint(profile.session);
                if (!available) profile.session = null;
                profile.Challenge(Today, LevelData.CampaignLength);
                TraceProfile(store.Recovered ? "recovered" : "load");
            }
            catch (Exception ex)
            {
                store = null;
                SaveOk = false;
                Debug.LogWarning($"Progress read-only. {ex.Message}");
            }
        }

        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        static void TraceProfile(string action)
        {
            Debug.Log($"GB_PROFILE action={action} revision={profile.revision} rescue={profile.modeOpen[0]} stars={profile.modeStars[0]} coins={profile.coins} tickets={profile.tickets} assisted={profile.assistedRuns} pending={profile.pendingRelief}");
        }

        // Preserve the legacy interface while those scenes still own their counters.
        static void ReadLegacyCounters()
        {
            profile.lives = PlayerPrefs.GetInt("Lifes", 5);
            profile.gems = PlayerPrefs.GetInt("Gems", 5);
            long.TryParse(PlayerPrefs.GetString("NextLifeUtc"), out profile.lifeDeadline);
            for (int i = 0; i < BoostKeys.Length; ++i)
                profile.boosts[i] = Math.Max(0, PlayerPrefs.GetInt(BoostKeys[i]));
        }

        static void RestoreMissingKeys()
        {
            void Missing(string key, int value)
            {
                if (!PlayerPrefs.HasKey(key)) PlayerPrefs.SetInt(key, value);
            }
            Missing("Lauched", 1);
            Missing("Gems", profile.gems);
            Missing("Lifes", profile.lives);
            Missing("Music", profile.music);
            Missing("Sound", profile.sound);
            Missing("Haptic", profile.haptic);
            Missing("ReducedMotion", profile.reduced);
            Missing("Language", profile.language);
            if (!PlayerPrefs.HasKey("NextLifeUtc")) PlayerPrefs.SetString("NextLifeUtc", profile.lifeDeadline.ToString());
            for (int i = 0; i < 3; i++)
                if (profile.boosts[i] > 0) Missing(BoostKeys[i], profile.boosts[i]);
            for (int i = 0; i < Profile.Capacity; i++)
            {
                string prefix = $"Level.{i + 1:000}.";
                if (profile.cleared[i]) Missing(prefix + "Completed", 1);
                if (profile.stars[i] > 0) Missing(prefix + "StarsCount", profile.stars[i]);
                if (profile.scores[i] > 0) Missing("Score" + (i + 1), profile.scores[i]);
            }
        }

        public static bool Save() => !ChallengeRun.Active && WriteProfile(false);
        public static bool RecordMode(ChallengeRules rules,int score,int rating)
        {
            if (!ChallengeRun.Active || !initialized || Isolated || store==null || rules.Mode!=ChallengeRun.Mode ||
                rules.Wave!=ChallengeRun.StageId) return false;
            var snapshot = ProfileStore.Encode(profile);
            try
            {
                if (ChallengeRun.SeasonStage>0)
                {
                    if (rating==0) return true;
                    int award=profile.Tet.Settle(ChallengeRun.SeasonStage,rating,score,TetEvent.Day,TetEvent.Free);
                    profile.coins=checked(profile.coins+award);
                    if (WriteProfile(true,true)) return true;
                    profile=ProfileStore.Decode(snapshot,profile.owner);
                    return false;
                }
                if (ChallengeRun.Expanded) profile.pressureSession=null;
                if (rules.Mode==ChallengeMode.Endless) profile.waveSession=null;
                if (!ChallengeRun.Assisted || ChallengeRun.Survival || ChallengeRun.Pressure.spellAid) profile.modeAttempts++;
                if (ChallengeRun.Assisted && ChallengeRun.Survival) profile.assistedRuns++;
                if (rating>0) profile.modeWins++;
                if (!ChallengeRun.Assisted || rules.Mode is not (ChallengeMode.Endless or ChallengeMode.Survival))
                    profile.FinishMode(rules.Mode,ChallengeRun.Wave,ChallengeRun.Assisted ? 0 : score,rating,config);
                if (WriteProfile(true,true)) return true;
            }
            catch (Exception ex) { Debug.LogWarning("Mode record rejected: "+ex.Message); }
            profile = ProfileStore.Decode(snapshot,profile.owner);
            return false;
        }

        // Adapter boundary for a future verified reward provider. No ad SDK
        // is loaded and no video button is offered without a provider.
        internal static PaymentState CreditVerifiedVideo(string owner,string completionId)
        {
            Initialize();
            if (Isolated || store==null || profile.pendingRelief!=0) return PaymentState.Failed;
            return StoreLedger.VerifiedVideo(profile,owner,completionId,_=>WriteProfile(true,true));
        }

        internal static PaymentState CreditVideoCoins(string owner,string id,int amount,int day)
        {
            Initialize();
            if (Isolated || store==null || ChallengeRun.Active || profile.pendingRelief!=0) return PaymentState.Failed;
            return StoreLedger.VerifiedVideoCoins(profile,owner,id,amount,day,_=>WriteProfile(true,true));
        }

        public static int ContinueCost => config.continueCoins;
        public static bool BuyTicket() => PurchaseOrClaim(p=>{
            if (p.coins<config.continueCoins || p.tickets==int.MaxValue) return false;
            p.coins-=config.continueCoins;
            p.tickets++;
            return true;
        });

        // Call only from the settled challenge flow after validating eligibility.
#if GB_PRODUCTION_COMMERCE
        internal static Func<Profile> StoreBalance;
        internal static Func<Profile,bool> StoreSave;
        static Profile reservedStore;
#endif
        public static Profile AidWallet
        {
            get
            {
                var local=Current;
#if GB_PRODUCTION_COMMERCE
                var paid=StoreBalance?.Invoke();
                // Earned funds always take priority. Never combine two balances.
                if (local.tickets==0 && local.coins<ContinueCost && paid!=null &&
                    !paid.reviewRefund && (paid.tickets>0 || paid.coins>=ContinueCost)) return paid;
#endif
                return local;
            }
        }

        internal static bool ReserveAid(AidQuote quote)
        {
            var source=AidWallet;
            if (!quote.Matches(source,ContinueCost)) return false;
            if (!ChallengeRun.Active || ChallengeRun.Assisted || Isolated || store==null) return false;
#if GB_PRODUCTION_COMMERCE
            if (reservedStore!=null) return false;
            if (source!=profile)
            {
                if (!source.ReserveRelief(config)) return false;
                if (StoreSave(source)) { reservedStore=source; return true; }
                source.RecoverRelief();
                return false;
            }
#endif
            if (!profile.ReserveRelief(config)) return false;
            if (WriteProfile(true,true)) return true;
            profile.RecoverRelief();
            return false;
        }

        internal static void ConfirmRelief()
        {
#if GB_PRODUCTION_COMMERCE
            if (reservedStore!=null)
            {
                var paid=reservedStore;
                int held=paid.pendingRelief;
                paid.pendingRelief=0;
                if (!StoreSave(paid)) { paid.pendingRelief=held; return; }
                reservedStore=null;
                if (ChallengeRun.Mode==ChallengeMode.Endless)
                {
                    profile.waveSession=null;
                    Capture(true,true);
                    if (profile.waveSession==null) { lastSequence=-1; WriteProfile(true,true); }
                }
                return;
            }
#endif
            if (profile.pendingRelief==0) return;
            profile.pendingRelief=0;
            // Never publish a pre-aid Wave save with an already debited balance.
            if (ChallengeRun.Mode==ChallengeMode.Endless)
            {
                profile.waveSession=null;
                Capture(true, true);
                if (profile.waveSession!=null) return;
                lastSequence=-1;
            }
            // A failed acknowledgement leaves the durable reservation refundable.
            // The next successful save in this session also confirms delivery.
            WriteProfile(true,true);
        }

        internal static bool CommitSeal(SealSession run,string owner)
        {
            var b=run.Board;
            if(ChallengeRun.Active || Current.owner!=owner || b.Stage>profile.Tet.Open) return false;
            var snapshot=ProfileStore.Encode(profile);
            try
            {
                profile.Tet.KeepSeal(b.Stage,b.End(run.State)?null:run.Encode());
                bool win=run.State.Count==0;
                if(win)
                {
                    int coins=profile.Tet.Settle(b.Stage,3,100*b.Total,TetEvent.Day,TetEvent.Free);
                    profile.coins=checked(profile.coins+coins);
                }
                if(WriteProfile(true,win)) return true;
            }
            catch(Exception ex) { Debug.LogWarning("Seal save rejected "+ex.GetType().Name); }
            profile=ProfileStore.Decode(snapshot,owner);
            return false;
        }

        public static bool SaveSettings() => WriteProfile(true);

        static bool WriteProfile(bool settingsOnly,bool protect=false)
        {
            Initialize();
            if (Isolated) return true;
            if (store == null) return false;
            try
            {
                if (!settingsOnly) ReadLegacyCounters();
                profile.music = PlayerPrefs.GetInt("Music", 1);
                profile.sound = PlayerPrefs.GetInt("Sound", 1);
                profile.haptic = PlayerPrefs.GetInt("Haptic", 1);
                profile.reduced = PlayerPrefs.GetInt("ReducedMotion");
                profile.language = PlayerPrefs.GetInt("Language");
                if (protect) store.SaveCritical(profile);
                else store.Save(profile);
                TraceProfile("save");
                SaveOk = true;
                return true;
            }
            catch (Exception ex)
            {
                if (SaveOk) Debug.LogWarning($"Progress not saved. {ex.Message}");
                SaveOk = false;
                return false;
            }
        }

        static bool PurchaseOrClaim(Func<Profile, bool> change)
        {
            if (ChallengeRun.Active) return false;
            Initialize();
            if (!Isolated && (store == null || !profile.Valid(profile.owner))) return false;
            var snapshot = ProfileStore.Encode(profile);
            try { if (!change(profile)) return false; }
            catch (OverflowException)
            {
                profile = ProfileStore.Decode(snapshot, profile.owner);
                return false;
            }
            if (WriteProfile(false,true)) return true;
            profile = ProfileStore.Decode(snapshot, profile.owner);
            return false;
        }

        public static int UnlockTokens => config.unlockTokens;
        public static int UnlockCoins => config.unlockCoins;
        public static int Companion
        {
            get
            {
                int id = PlayerPrefs.GetInt("Village.Companion");
                return Owns(id) ? id : 0;
            }
        }
        public static bool Owns(int id) => (uint)id < 6 && (Current.albumMask & (1 << id)) != 0;
        public static bool Select(int id)
        {
            if (!Owns(id)) return false;
            PlayerPrefs.SetInt("Village.Companion", id);
            PlayerPrefs.Save();
            return true;
        }

        public static int MagicCost => config.magicCost;

        public static bool PrepareSpell(int ghost)
        {
            var game = mainscript.Instance;
            if (ChallengeRun.Active || !game || game.Session.Phase != ShotPhase.Ready ||
                game.Specials.Pending || InitScriptName.InitScript.Instance.BoostActivated) return false;
            int slots = game.Specials.Save();
            int energy = Current.energy;
            var previous = Current.session;
            bool hadSession = available;
            if (!Current.PrepareSpell(ghost, config, game.Specials)) return false;

            // Write charge and cost in the same generation. A rejected save cannot grant a free spell.
            Capture(true);
            if (SaveOk && Current.session != previous)
                return true;
            Current.session = previous;
            available = hadSession;
            Current.energy = energy;
            game.Specials.Restore(slots);
            lastSequence = -1;
            return false;
        }

        public static bool ClaimDaily() => PurchaseOrClaim(p => p.Claim(Today, config));
        public static bool Unlock(int ghostIndex) => PurchaseOrClaim(p => p.Unlock(ghostIndex, config));

        public static void Victory(int level, int score, int stars, bool award)
        {
            if (ChallengeRun.Active || Isolated) return;
            var before = ProfileStore.Encode(Current);
            try
            {
                profile.Record(level, score, stars, (int)LevelData.mode, Today, LevelData.CampaignLength, config, award);
                var game=mainscript.Instance;
                if (game && game.currentLevel==level && game.Cup?.Earned==true && game.Session.Phase==ShotPhase.Win)
                    profile.cupMask |= CampaignCup.Bit(level);
            }
            catch (OverflowException)
            {
                profile = ProfileStore.Decode(before, profile.owner);
                profile.session = null;
                SaveOk = available = false;
                Debug.LogWarning("Profile reward overflow. Legacy result remains available.");
                return;
            }
            available = false;
            WriteProfile(false,true);
        }

        public static void ClearSession()
        {
            if (ChallengeRun.Active || Isolated) return;
            available = false;
            if (Current.session == null) return;
            profile.session = null;
            Save();
        }

        public static Checkpoint RunSave => ChallengeRun.Mode==ChallengeMode.Endless ?
            Current.waveSession : Current.pressureSession;

        public static bool ValidWave(Checkpoint save)
        {
            if (save==null || save.mode!=(int)ChallengeMode.Endless || save.stageId<1 ||
                save.stageId==int.MaxValue || save.pressure?.runes==null || !ValidCheckpoint(save)) return false;
            var p=save.pressure;
            var rules=new ChallengeRules(ChallengeMode.Endless,save.stageId);
            int budget=rules.Shots+(save.streak==3 ? 1 : 0)+(p.assisted ? 3 : 0);
            return save.level==rules.Level && p.seed==save.seed && p.rows>=0 && (rules.DropEvery==0 ? p.rows==0 : (long)p.rows*rules.DropEvery+p.misses<=save.sequence) && p.drops==p.rows && p.pending==0 &&
                p.misses>=0 && p.misses<Math.Max(1,rules.DropEvery) &&
                p.nextDrop==0 && p.deadline==0 && !p.shifted && !p.hammer &&
                (!p.assisted || save.sequence>=rules.Shots) && !(p.assisted && p.spellAid) && !(save.previousAid && (p.assisted || p.spellAid)) &&
                save.carriedScore>=0 && save.carriedScore<=int.MaxValue-save.score &&
                save.streak is >=0 and <=3 && save.lanterns>=save.streak &&
                save.lanterns<=Math.Min(save.sequence,rules.LanternTarget) &&
                (save.lanterns<rules.LanternTarget || save.stage[0]<rules.Goal.Amount) &&
                save.shots==budget-save.sequence && p.runes.Length<=(rules.Runes=="Bomb" ? 2 : 1) && ValidRunes(save);
        }

        static bool ValidRunes(Checkpoint save)
        {
            var seen=new System.Collections.Generic.HashSet<int>();
            foreach (int value in save.pressure.runes)
            {
                int cell=value/10;
                if (value<=0 || cell>=save.cells.Length || value%10 is <1 or >4 ||
                    save.cells[cell]==0 || !seen.Add(cell)) return false;
            }
            return true;
        }

        public static bool ValidPressure(Checkpoint save)
        {
            if (save==null || save.mode<5 || save.mode>7 || save.pressure?.runes==null) return false;
            var mode=(ChallengeMode)save.mode;
            if (save.stageId<1 || save.stageId>ChallengeRun.Unlocked(mode) || !ValidCheckpoint(save)) return false;
            var p=save.pressure;
            var rules=new ChallengeRules(mode,save.stageId);
            return rules.Level==save.level && p.seed==save.seed && p.tick>=0 && p.pending>=0 && p.pending<=2 &&
                p.drops>=0 && p.rows>=0 && p.extension is >=0 and <=240 && (p.deadline==rules.Seconds*20+p.extension+(mode==ChallengeMode.TimeAttack && p.assisted ? 200 : 0) ||
                mode==ChallengeMode.TimeAttack && p.deadline==(65-save.stageId)*20+p.extension+(p.assisted ? 200 : 0)) &&
                !p.Expired && save.shots<=rules.Shots+(p.assisted ? 3 : 0) && (mode!=ChallengeMode.Survival ||
                    p.nextDrop>p.tick && p.misses is 0 or 1 && p.drops==p.rows%2 && p.tier is >=0 and <=12 &&
                    p.fraction>=-1e-6 && p.fraction<1 && p.frozen is >=0 and <=80) &&
                ValidRunes(save);
        }

        public static bool ValidCheckpoint(Checkpoint save)
        {
            if (save == null || save.level < 1 || save.level > LevelData.CampaignLength ||
                save.shots < 1 || save.score < 0 || save.cursor < 0 || save.cursor > 100000 ||
                save.targets < 0 || save.targets > BoardEngine.Width || save.targetMask < 0 || save.targetMask >= (1 << BoardEngine.Width) ||
                save.sequence < 0 || save.sequence > 100000 || save.combo < 0 || save.opening < 0 ||
                save.effects < 0 || save.effects > 1023 || (save.effects & 15) > 6 || ((save.effects >> 4) & 15) > 6 ||
                !StageRules.ValidCounters(save.stage) || save.stage[5] != save.sequence ||
                !float.IsFinite(save.pivotY) || save.primary < 1 || save.primary > 5 ||
                save.reserve < 1 || save.reserve > 5 || save.cells?.Length != (creatorBall.rows + 1) * BoardEngine.Width ||
                !float.IsFinite(save.rotation)) return false;
            var model = new BoardEngine(creatorBall.rows + 1);
            if (save.mode==(int)ChallengeMode.Survival && save.pressure?.shifted==true) model.SetShifted(true);
            int centers = 0;
            for (int i = 0; i < model.Count; i++)
            {
                int tile = save.cells[i];
                if (i < BoardEngine.Width && tile == 0 && (save.targetMask & (1 << i)) != 0) return false;
                if (tile == BoardEngine.Center) centers++;
                if (tile != 0 && !model.Place(i, tile)) return false;
            }
            bool rounded = save.mode==0 && LevelData.ReadMode(save.level) == ModeGame.Rounded;
            if (centers != (rounded ? 1 : 0) || (rounded && save.targetMask != 0)) return false;
            var loose = new System.Collections.Generic.List<int>();
            model.Detached(rounded, loose);
            return loose.Count == 0 && Array.Exists(save.cells, tile => tile > 0 && tile != BoardEngine.Center);
        }

        public static bool Resume()
        {
            if (!CanResume || SceneManager.GetActiveScene().name == "game") return false;
            pendingResume = true;
            int level = Current.session.level;
            PlayerPrefs.SetInt("OpenLevel", level);
            InitScriptName.InitScript.openLevel = level;
            SceneManager.LoadScene("game");
            return true;
        }

        public static Checkpoint Enter(int level)
        {
            lastSequence = -1;
            if (ChallengeRun.Active) return ChallengeRun.Resume;
            if (Isolated && !pendingResume)
            {
                Current.session = null;
                available = false;
                return null;
            }
            var saved = Current.session;
            bool resume = pendingResume && saved?.level == level;
            available = pendingResume = false;
            if (resume)
            {
                available = true;
                return saved;
            }
            ClearSession();
            return null;
        }

        // Snapshot only stable shot boundaries. Never resume a half-applied purchase or a flight.
        public static void Capture(bool force = false, bool protect = false)
        {
            // Batch scene tests may explicitly capture in RAM, never touch the personal slots.
            bool pressure = ChallengeRun.SavesRun;
            if (ChallengeRun.Active && (!pressure || ChallengeRun.Finished) || !initialized || (Isolated ? !force : store == null)) return;
            var game = mainscript.Instance;
            if (!force && game != null && lastSequence == game.Session.Sequence &&
                (!pressure || ChallengeRun.Mode==ChallengeMode.Endless || profile.pressureSession?.pressure?.rows==ChallengeRun.Pressure?.rows)) return;
            if (game == null || GamePlay.Instance == null || game.Session.Phase != ShotPhase.Ready ||
                (GamePlay.Instance.GameStatus != GameState.Playing && GamePlay.Instance.GameStatus != GameState.Pause) ||
                game.creatorBall == null || game.creatorBall.Board == null || game.creatorBall.Moving ||
                Grid.waitForAnim || InitScriptName.InitScript.Instance.BoostActivated || LevelData.LimitAmount < 1) return;
            var first = game.boxCatapult.GetComponent<Grid>().Busy;
            var second = game.boxSecond.GetComponent<Grid>().Busy;
            if (first == null || second == null || first == second || !first.GetComponent<ball>().newBall) return;
            var model = game.creatorBall.Board.Model;
            var snapshot = new Checkpoint
            {
                level = game.currentLevel, shots = (int)LevelData.LimitAmount, score = mainscript.Score,
                primary = (int)first.GetComponent<ColorBallScript>().mainColor,
                reserve = (int)second.GetComponent<ColorBallScript>().mainColor,
                targets = game.TargetCounter1, cells = new int[model.Count],
                rotation = LevelData.mode == ModeGame.Rounded && LockLevelRounded.Instance
                    ? LockLevelRounded.Instance.Destination : game.Balls.parent.eulerAngles.z, seed = LevelData.AttemptSeed,
                cupCount = game.Cup?.Count ?? 0, cupSide = game.Cup?.Side ?? 0,
                cursor = LevelData.ShotDraws, opening = game.creatorBall.OpeningIndex,
                sequence = game.Session.Sequence, combo = game.ComboCount, starVersion = LevelData.StarVersion,
                layoutVersion = LevelData.LayoutVersion,
                stage = game.creatorBall.Board.Stage.Save(),
                pivotY = game.Balls.parent.position.y - game.BoardLayoutOffset,
                effects = game.Specials.Save()
            };
            for (int cell = 0; cell < model.Count; cell++)
            {
                snapshot.cells[cell] = model[cell];
                if (cell >= BoardEngine.Width || model[cell] == 0) continue;
                var obj = game.creatorBall.squares[cell].GetComponent<Grid>().Busy;
                if (obj != null && obj.GetComponent<ball>().isTarget) snapshot.targetMask |= 1 << cell;
            }
            if (pressure)
            {
                snapshot.mode = (int)ChallengeRun.Mode;
                snapshot.stageId = ChallengeRun.StageId;
                snapshot.pressure = JsonUtility.FromJson<GameplayPressure>(JsonUtility.ToJson(ChallengeRun.Pressure));
                snapshot.pressure.runes = game.creatorBall.Board.SaveRunes();
                if (ChallengeRun.Mode==ChallengeMode.Endless)
                {
                    snapshot.lanterns=ChallengeRun.Lanterns;
                    snapshot.streak=ChallengeRun.Streak;
                    snapshot.carriedScore=ChallengeRun.CarriedScore;
                    snapshot.previousAid=ChallengeRun.PreviousAid;
                    if (!ValidWave(snapshot)) return;
                    var oldWave=profile.waveSession;
                    profile.waveSession=snapshot;
                    if (WriteProfile(true,protect)) lastSequence=game.Session.Sequence;
                    else profile.waveSession=oldWave;
                    return;
                }
                var previous=profile.pressureSession;
                profile.pressureSession = snapshot;
                if (WriteProfile(true)) lastSequence=game.Session.Sequence;
                else profile.pressureSession=previous;
                return;
            }
            profile.session = snapshot;
            available = true;
            lastSequence = game.Session.Sequence;
            Save();
        }
    }
}
