using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GhostBubble;
using UnityEngine;

public static class ProgressChecks
{
    static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException("Progress regression " + label);
    }

    public static void Run()
    {
#if UNITY_EDITOR
        TestResume();
        TestWaveSave();
        var records=new Profile{endlessScore=101,endlessWave=14,survivalWave=9,survivalScore=77};
        records.modeScores[Profile.Slot(ChallengeMode.TimeAttack,20)]=205;
        records.modeScores[Profile.Slot(ChallengeMode.ClearAll,1)]=301;
        records.modeScores[Profile.Slot(ChallengeMode.ClearAll,20)]=300;
        var recordCopy=ProfileStore.Decode(ProfileStore.Encode(records),"guest");
        Check(recordCopy.OtherRecords().SequenceEqual(new[]{101,205,301,14,9}),"additional local records");
        Check(recordCopy.PersonalRecords().SequenceEqual(new[]{0,0,0,0,77,0}),"leaderboard order unchanged");
        foreach (ChallengeMode mode in Enum.GetValues(typeof(ChallengeMode)))
            Check(ChallengeRun.UsesPressureSlot(mode)==((int)mode>=5 && (int)mode<=7),"save routing "+mode);
#endif
        var legacy = JsonUtility.FromJson<Checkpoint>("{\"level\":13,\"shots\":7,\"score\":3200}");
        Check(legacy.layoutVersion == 0 && legacy.starVersion == 0 && legacy.shots == 7 && legacy.score == 3200, "missing version preserves old attempt");
        Check(legacy.cupCount==0 && legacy.cupSide==0,"legacy cup");
        var orbit=new CampaignCup(90,true);
        for (int i=1;i<=3;i++) orbit.Shot(i,i%2==1?1:-1,0,0);
        legacy.cupSide=orbit.Side;
        legacy.cupCount=orbit.Count;
        var carried=JsonUtility.FromJson<Checkpoint>(JsonUtility.ToJson(legacy));
        orbit=new CampaignCup(90,true,carried.cupCount,carried.cupSide);
        for (int i=4;i<=6;i++) orbit.Shot(i,i%2==1?1:-1,0,0);
        Check(orbit.Earned,"alternation after restore");
        var classic=new CampaignCup(10,false);
        classic.Shot(4,1,0,2);
        Check(!classic.Earned,"late pair");
        classic.Shot(3,1,0,2);
        Check(classic.Earned,"last pair");
        var cups=new Profile {cupMask=CampaignCup.Bit(5)};
        cups.MergeRecords(new Profile {cupMask=CampaignCup.Bit(95)});
        Check(ProfileStore.Decode(ProfileStore.Encode(cups),"guest").cupMask==262145,"cup persistence");
        legacy.layoutVersion = LevelData.CurrentLayoutVersion;
        Check(JsonUtility.FromJson<Checkpoint>(JsonUtility.ToJson(legacy)).layoutVersion == 1, "layout resume");
        // All six complete chapters and the campaign have already paid.
        var history = new Profile { chapters = 63, campaignReward = true };
        history.Import(key => key.EndsWith(".StarsCount") ? 3 : key.StartsWith("Score") ? 16000 : 0);
        history = ProfileStore.Decode(ProfileStore.Encode(history), "guest");
        var economy = new Economy();
        for (int id = 1; id <= 99; id++)
        {
            history.Record(id, 12000, 1, 0, 1, 99, economy, false);
            Check(history.cleared[id-1] && history.stars[id-1] == 3 && history.scores[id-1] == 16000 &&
                history.coins == 0 && history.tokens == 0, $"legacy record {id}");
        }
        var improved = new Profile();
        improved.Import(key => key == "Level.001.StarsCount" ? 2 : 0);
        for (int repeat = 0; repeat < 2; repeat++)
            improved.Record(1, 20000, 3, 0, 1, 99, economy, false);
        Check(improved.coins == economy.starCoins, "only newly earned stars pay once");
        var account = new Profile();
        account.MigrateModes(key=>key=="Practice.v1.Rescue" ? 12 : 0);
        Check(account.modeOpen.SequenceEqual(new[]{12,1,1,1,1}),"legacy unlock");
        var config = new Economy();
        account.FinishMode(ChallengeMode.Rescue,12,900,1,config);
        account.FinishMode(ChallengeMode.Rescue,12,800,3,config);
        account.FinishMode(ChallengeMode.Boss,1,25,0,config);
        account.FinishMode(ChallengeMode.Endless,35,4700,1,config);
        var restored = ProfileStore.Decode(ProfileStore.Encode(account),"guest");
        Check(restored.modeOpen.SequenceEqual(new[]{13,1,1,1,1}) && restored.coins==config.clearCoins &&
            restored.modeStars[11]==3 && restored.modeScores[11]==900 && restored.modeScores[60]==25 &&
            restored.endlessWave==35 && restored.Completed==0 && restored.Stars==0,"mode isolation and idempotence");
        var ladder = new Profile();
        int clearedModes = 0;
        foreach (var kind in new[] { ChallengeMode.Rescue,ChallengeMode.Precision,ChallengeMode.Boss })
        {
            int count = ChallengeRules.Count(kind);
            bool blocked = false;
            try { ladder.FinishMode(kind,2,200,3,config); }
            catch (InvalidOperationException) { blocked = true; }
            Check(blocked, "locked mode stage");
            for (int stage=1;stage<=count;stage++)
            {
                ladder.FinishMode(kind,stage,100,0,config);
                Check(ladder.modeOpen[(int)kind-1]==stage && ladder.coins==clearedModes*config.clearCoins,"loss unlock");
                ladder.FinishMode(kind,stage,300,3,config);
                ladder=ProfileStore.Decode(ProfileStore.Encode(ladder),"guest");
                ladder.FinishMode(kind,stage,200,1,config);
                int index=Profile.Slot(kind,stage);
                clearedModes++;
                Check(ladder.modeOpen[(int)kind-1]==Math.Min(stage+1,count) &&
                    ladder.modeStars[index]==3 && ladder.modeScores[index]==300 &&
                    ladder.coins==clearedModes*config.clearCoins && ladder.Completed==0,"mode replay and progression");
            }
        }
        var oldModes = new Profile { modeOpen = new[]{3,2,1}, modeScores = new int[75], modeStars = new int[75] };
        oldModes.modeStars[74]=2;
        var upgraded=ProfileStore.Decode(ProfileStore.Encode(oldModes),"guest");
        Check(upgraded.modeStars[74]==2 && upgraded.modeOpen.SequenceEqual(new[]{3,2,1,1,1}),"mode migration");
        foreach (var mode in new[]{ChallengeMode.TimeAttack,ChallengeMode.ClearAll})
        {
            int initial=upgraded.coins;
            for (int i=1;i<=20;i++)
            {
                upgraded.FinishMode(mode,i,100,0,config);
                upgraded.FinishMode(mode,i,200,2,config);
                upgraded.FinishMode(mode,i,100,1,config);
                upgraded=ProfileStore.Decode(ProfileStore.Encode(upgraded),"guest");
                Check(upgraded.modeStars[Profile.Slot(mode,i)]==2 && upgraded.coins==initial+i*config.clearCoins,"pressure reward");
            }
        }
        TestEconomy();
        TestMagic();
        TestCloud();
        string path = Path.Combine(Path.GetTempPath(), "GB-S07-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try
        {
            TestStore(path);
            TestSave(path);
            TestRestart(Path.Combine(path,"restart"));
            Debug.Log("PROGRESS_CHECKS passed migration, backup, corruption, resource idempotency, account isolation and simulated campaign");
        }
        finally
        {
            Directory.Delete(path, true);
        }
    }

#if UNITY_EDITOR
    static void TestWaveSave()
    {
        var rules=new ChallengeRules(ChallengeMode.Endless,31);
        var save=new Checkpoint {
            level=rules.Level, mode=(int)ChallengeMode.Endless, stageId=31, seed=42,
            cells=new int[(creatorBall.rows+1)*BoardEngine.Width], primary=3, reserve=2,
            shots=rules.Shots-2, sequence=3, lanterns=3, streak=3, carriedScore=1200,
            stage=new[]{9,0,0,0,0,3,9,0,0,0,0}, previousAid=true,
            pressure=new GameplayPressure(0,false,42){runes=new[]{2}}
        };
        save.cells[0]=1;
        var data=new Profile{waveSession=save,pressureSession=new Checkpoint{mode=7,seed=19}};
        var recovered=ProfileStore.Decode(ProfileStore.Encode(data),"guest");
        Check(recovered.pressureSession.seed==19 && Progress.ValidWave(recovered.waveSession),
            "separate Wave and Survival saves after layout cycle");
        var peak=recovered.waveSession;
        peak.stageId=30;
        peak.level=new ChallengeRules(ChallengeMode.Endless,30).Level;
        peak.streak=0;
        peak.lanterns=1;
        peak.shots--;
        peak.pressure.rows=peak.pressure.drops=2;
        Check(Progress.ValidWave(peak),"wave peak descent resume");
        peak.pressure.drops=0;
        Check(!Progress.ValidWave(peak),"reject inconsistent wave drop");
        rules.Stage.Restore(save.stage);
        rules.RestoreWave(save.streak);
        Check(rules.Goal.Progress==9 && !rules.ChargeWave(true) && rules.EarnedShot,"restore quota, no duplicate reward");
        save.shots++;
        Check(!Progress.ValidWave(save),"reject extra ammo");
        save.shots--;
        save.pressure.assisted=true;
        Check(!Progress.ValidWave(save),"reject double aid");
        save.previousAid=false;
        save.sequence=save.stage[5]=rules.Shots+1;
        save.shots=3;
        Check(Progress.ValidWave(save),"continue on earned last shot");
        save.pressure.runes=new[]{2,2};
        Check(!Progress.ValidWave(save),"reject duplicate treat");
        Debug.Log("WAVE_SAVE_CHECKS separate slots, budget, carry, continue and rune checks passed");
    }

    static void TestResume()
    {
        LevelData.BeginAttempt(12482, 0);
        LevelData.ShotColorIndex(5);
        LevelData.ShotColorIndex(2);
        int expected = LevelData.ShotColorIndex(100000);
        LevelData.BeginAttempt(12482, 2);
        Check(LevelData.ShotDraws == 2 && LevelData.ShotColorIndex(100000) == expected, "resumed random stream");
        foreach (var mode in new[] { ModeGame.Vertical, ModeGame.Rounded })
        {
            var state = new Checkpoint
            {
                level = Enumerable.Range(1, LevelData.CampaignLength).First(n => LevelData.ReadMode(n) == mode),
                cells = new int[(creatorBall.rows + 1) * BoardEngine.Width],
                shots = 2, stage = new StageRules().Save(), primary = 2, reserve = 1
            };
            state.cells[0] = mode == ModeGame.Vertical ? 1 : BoardEngine.Center;
            state.cells[1] = 22;
            Check(Progress.ValidCheckpoint(state), "resumable " + mode);
            state.cells[400] = 3;
            Check(!Progress.ValidCheckpoint(state), "detached save " + mode);
            state.cells[400] = 0;
            state.sequence = 1;
            Check(!Progress.ValidCheckpoint(state), "mismatched counters " + mode);
        }
    }
#endif

    static void TestMagic()
    {
        var config = new Economy();
        var profile = new Profile { energy = 100 };
        var pouch = new SpecialInventory();
        Check(!profile.PrepareSpell(1, config, pouch) && profile.energy == 100, "locked companion");
        profile.albumMask = 63;
        var spells = new HashSet<SpecialKind>();
        for (int ghost = 0; ghost < 6; ghost++)
        {
            Check(profile.PrepareSpell(ghost, config, pouch), "spell grant");
            int saved = pouch.Save();
            pouch = new SpecialInventory();
            pouch.Restore(saved);
            Check(pouch.Selected(0) && spells.Add(pouch[0]), "unique spell in checkpoint");
            pouch.Begin(ghost + 1, false);
            Check(!profile.PrepareSpell(ghost, config, pouch), "flight lock");
            pouch.Resolve(ghost + 1, true, 0, 0, 0, false);
            Check(pouch.LastFirst == Profile.Spell(ghost) && pouch[0] == SpecialKind.None, "cast once");
        }
        Check(profile.energy == 40, "energy spent once");
        pouch.Grant(SpecialKind.Rocket);
        pouch.Grant(SpecialKind.Pumpkin);
        Check(!profile.PrepareSpell(0, config, pouch) && profile.energy == 40, "full pouch");
        profile.energy = 0;
        Check(!profile.PrepareSpell(0, config, new SpecialInventory()), "insufficient energy");
    }

    static void TestStore(string path)
    {
        var disk=new ProfileStore(Path.Combine(path,"orders"),"guest");
        var wallet=disk.Load(()=>new Profile());
        PaymentState Send(PaymentState state) => StoreLedger.Apply(wallet,"guest","test-order",StoreLedger.Coins,state,p=>{ disk.Save(p); return true; });
        Check(Send(PaymentState.Deferred)==PaymentState.Deferred && wallet.coins==0,"deferred");
        Check(Send(PaymentState.Cancelled)==PaymentState.Cancelled && wallet.coins==0,"cancel");
        Check(Send(PaymentState.Failed)==PaymentState.Failed && wallet.coins==0,"failure");
        Check(Send(PaymentState.Confirmed)==PaymentState.Failed,"confirm before grant");
        Check(StoreLedger.Apply(wallet,"guest","test-order",StoreLedger.Coins,PaymentState.Verified,_=>false)==PaymentState.Failed && wallet.coins==0,"failed write");
        Check(Send(PaymentState.Verified)==PaymentState.Granted && wallet.coins==100,"grant");
        disk=new ProfileStore(Path.Combine(path,"orders"),"guest");
        wallet=disk.Load(()=>throw new Exception("lost journal"));
        Check(Send(PaymentState.Verified)==PaymentState.Granted && wallet.coins==100,"redelivery after crash");
        Check(StoreLedger.Apply(wallet,"other","test-order",StoreLedger.Coins,PaymentState.Verified,_=>true)==PaymentState.Failed,"wrong profile");
        Check(Send(PaymentState.Confirmed)==PaymentState.Confirmed && Send(PaymentState.Verified)==PaymentState.Confirmed,"duplicate");
        Check(Send(PaymentState.Refunded)==PaymentState.Refunded && wallet.reviewRefund && Send(PaymentState.Verified)==PaymentState.Refunded,"review refund");
        Check(StoreLedger.Apply(wallet,"guest","ticket",StoreLedger.Ticket,PaymentState.Verified,p=>{disk.Save(p);return true;})==PaymentState.Granted,"ticket");
        var rules=new Economy();
        Check(wallet.SpendRelief(rules) && wallet.coins==100 && wallet.tickets==0,"prefer ticket");
        Check(wallet.SpendRelief(rules) && wallet.coins==70,"debit once");
        wallet.coins=0;
        Check(!wallet.SpendRelief(rules),"insufficient balance");
        Check(StoreLedger.VerifiedVideo(wallet,"other","evt",_=>true)==PaymentState.Failed,"video wrong owner");
        Check(StoreLedger.VerifiedVideo(wallet,"guest","",_=>true)==PaymentState.Failed,"video missing ID");
        Check(StoreLedger.VerifiedVideo(wallet,"guest","evt",_=>false)==PaymentState.Failed && wallet.tickets==0,"video rollback");
        Check(StoreLedger.VerifiedVideo(wallet,"guest","evt",p=>{disk.Save(p);return true;})==PaymentState.Granted,"video ticket");
        Check(StoreLedger.VerifiedVideo(wallet,"guest","evt",_=>throw new Exception("duplicate write"))==PaymentState.Granted &&
            wallet.tickets==1,"video once");
        Check(StoreLedger.VerifiedVideoCoins(wallet,"guest","bonus",15,50,_=>false)==PaymentState.Failed &&
              wallet.coins==0 && StoreLedger.BonusAvailable(wallet,50),"video coin rollback");
        Check(StoreLedger.VerifiedVideoCoins(wallet,"guest","bonus",15,50,p=>{ disk.SaveCritical(p);return true; })==PaymentState.Granted,
              "video bonus persisted");
        var reloaded=disk.Load(()=>new Profile());
        Check(!StoreLedger.BonusAvailable(reloaded,50) && StoreLedger.BonusAvailable(reloaded,51) &&
            StoreLedger.VerifiedVideoCoins(reloaded,"guest","again",15,50,_=>true)==PaymentState.Failed &&
            StoreLedger.VerifiedVideoCoins(reloaded,"guest","bonus",15,50,_=>false)==PaymentState.Granted &&
            StoreLedger.VerifiedVideo(reloaded,"guest","bonus",_=>true)==PaymentState.Failed &&
            reloaded.coins==15 && reloaded.tickets==1,"video bonus dedup and relaunch");
        Debug.Log("VIDEO_CHECKS offline verified callback contract only");
        Debug.Log("LEDGER_CHECKS local deferred cancel failure disk rollback grant restart duplicate account confirmation refund ticket cost");
    }

    static void TestRestart(string path)
    {
        var costs=new Economy();
        var disk=new ProfileStore(path,"guest");
        var p=disk.Load(()=>new Profile());
        disk.Save(p);
        var stale=new ProfileStore(path,"guest");
        var previous=stale.Load(()=>new Profile());
        p.FinishMode(ChallengeMode.Rescue,1,2500,3,costs);
        disk.SaveCritical(p);
        string newest=Directory.GetFiles(path,"*.b").Single();
        File.Move(newest,newest+".hidden");
        var reader=new ProfileStore(path,"guest");
        var restored=reader.Load(()=>new Profile());
        Check(restored.modeOpen[0]==2 && restored.coins==costs.clearCoins,"Rescue unlock lost when newest slot unavailable");
        File.Move(newest+".hidden",newest);
        try { stale.Save(previous); throw new Exception("Stale writer replaced Rescue unlock"); }
        catch (InvalidOperationException) { }
        restored.FinishMode(ChallengeMode.Rescue,1,2000,1,costs);
        Check(restored.coins==costs.clearCoins && restored.modeStars[0]==3,"duplicate award on cold replay");
        restored.FinishMode(ChallengeMode.Rescue,2,3000,2,costs);
        reader.SaveCritical(restored);
        Check(restored.SpendRelief(costs) && !restored.SpendRelief(costs),"relief affordability");
        reader.SaveCritical(restored);
        var cold=new ProfileStore(path,"guest").Load(()=>new Profile());
        Check(cold.coins==0 && cold.modeOpen[0]==3 && cold.modeStars[1]==2,"cold debit and progression");
        foreach (bool ticket in new[]{false,true})
        {
            var ledger=new ProfileStore(Path.Combine(path,ticket ? "ticket" : "coin"),"guest");
            var wallet=ledger.Load(()=>new Profile { coins=30,tickets=ticket?1:0 });
            Check(wallet.ReserveRelief(costs) && !wallet.ReserveRelief(costs),"double reserve");
            ledger.SaveCritical(wallet);
            wallet=ledger.Load(()=>new Profile());
            Check(wallet.RecoverRelief() && !wallet.RecoverRelief() && wallet.coins==30 &&
                  wallet.tickets==(ticket?1:0) && wallet.assistedRuns==0,"recover once");
            ledger.SaveCritical(wallet);
            wallet=ledger.Load(()=>new Profile());
            Check(!wallet.RecoverRelief() && wallet.ReserveRelief(costs),"durable refund");
            ledger.SaveCritical(wallet);
            wallet.pendingRelief=0;
            ledger.SaveCritical(wallet);
            wallet=ledger.Load(()=>new Profile());
            Check(!wallet.RecoverRelief() && wallet.tickets==0 && wallet.coins==(ticket?30:0) &&
                  wallet.assistedRuns==1,"confirmed relief must stay spent");
        }
        Debug.Log("RELIEF_CHECKS coin and ticket interruption, refund once and confirmed restart passed");
        Debug.Log("RESTART_CHECKS Rescue missing generation, stale writer, replay, reward and debit passed");
    }

    static void TestSave(string path)
    {
        var source = new Dictionary<string, int>
        {
            { "Score1", 20010 }, { "Level.001.StarsCount", 2 }, { "Level.002.Completed", 1 }
        };
        var file = new ProfileStore(path, "guest");
        int migrations = 0;
        Profile Legacy()
        {
            migrations++;
            var profile = new Profile { gems = 11, lives = 3, boosts = new[] { 1, 2, 3 } };
            profile.Import(key => source.TryGetValue(key, out int value) ? value : 0);
            return profile;
        }
        var data = file.Load(Legacy);
        Check(data.Completed == 2 && data.Stars == 2 && data.bestScore == 20010, "legacy completion");
        data.session = new Checkpoint { level = 4, shots = 3, score = 1234, cells = new[] { 2, 0, 3 } };
        file.Save(data);
        data.coins = 25;
        file.Save(data);
        var read = new ProfileStore(path, "guest").Load(Legacy);
        Check(read.coins == 25 && read.gems == 11 && read.lives == 3 && read.boosts[2] == 3 && migrations == 1, "migration replay");
        Check(read.session.score == 1234 && read.session.cells[2] == 3, "checkpoint");
        var second = Directory.GetFiles(path, "*.b").Single();
        File.WriteAllText(second, "corrupt");
        File.WriteAllText(second + ".tmp", "interrupted");
        var recovery = new ProfileStore(path, "guest");
        var backup = recovery.Load(Legacy);
        Check(recovery.Recovered && backup.revision == 1 && backup.gems == 11, "intact fallback");
        recovery.Save(backup);
        Check(backup.revision == 2 && migrations == 1, "repair");
        string first = Directory.GetFiles(path, "*.a").Single();
        Directory.CreateDirectory(first + ".tmp");
        try { recovery.Save(backup); throw new Exception("Expected storage failure"); }
        catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException) { }
        Check(backup.revision == 2 && recovery.Load(Legacy).revision == 2, "storage failure");
        File.WriteAllText(first, "broken");
        File.WriteAllText(second, "broken");
        try { recovery.Load(Legacy); throw new Exception("Corrupt slots must not start new migration"); }
        catch (InvalidDataException) { }
        Check(migrations == 1, "corrupt source protected");
        var invalid = ProfileStore.Encode(data);
        invalid[invalid.Length - 1] ^= 1;
        Check(ProfileStore.Decode(invalid, "guest") == null, "checksum");
        try { ProfileStore.Decode(ProfileStore.Encode(data), "B"); throw new Exception("Account mismatch accepted"); }
        catch (InvalidDataException) { }
        data.schema++;
        File.WriteAllBytes(first, ProfileStore.Encode(data));
        try { recovery.Load(Legacy); throw new Exception("Future save accepted"); }
        catch (NotSupportedException) { }
        try { recovery.Save(backup); throw new Exception("Future save overwritten"); }
        catch (InvalidOperationException) { }
    }

    static void TestEconomy()
    {
        var config = new Economy();
        var profile = new Profile();
        const int day = 20700;
        var unlocked = new Profile();
        unlocked.cleared[0] = unlocked.cleared[1] = true;
        var choices = Enumerable.Range(day, 30).Select(d => unlocked.Challenge(d, 100)).Distinct().ToArray();
        Check(choices.Length == 3 && choices.All(n => n >= 1 && n <= 3), "rotating unlocked challenges");
        Check(profile.Claim(day, config) && !profile.Claim(day, config) && !profile.Claim(day - 1, config), "daily rollback");
        Check(profile.Claim(day + 30, config), "missed days allowed");
        Check(!profile.Unlock(1, config), "negative inventory");
        for (int i = 1; i <= Profile.Capacity; i++)
        {
            profile.Record(i, 25000, 3, i % 6, day, Profile.Capacity, config, true);
            int coins = profile.coins, tokens = profile.tokens;
            profile.Record(i, 1, 0, i % 6, day, Profile.Capacity, config, true);
            Check(profile.coins == coins && profile.tokens == tokens && profile.scores[i - 1] == 25000, "replayed reward");
        }
        for (int i = 1; i < 6; i++) Check(profile.Unlock(i, config) && !profile.Unlock(i, config), "ghost unlock");
        Check(profile.campaignReward && profile.chapters == 1023 && profile.Stars == 450, "chapter milestones");
        Check(profile.challengeWins == 1 && profile.weeklyRewards == 1, "repeat quest payout");
        for (int i = 1; i < 60; i++)
            profile.Record(profile.Challenge(day + i, 150), 100, 1, 0, day + i, 150, config, true);
        Check(profile.AchievementCount == 36 && profile.albumMask == 63, "achievement coverage");
        Check(profile.tokens == 150 - 5 * config.unlockTokens && profile.energy == config.energyCap, "balance");
        Debug.Log($"ECONOMY_SIM 150 unique wins, 150 repeated wins, 59 daily wins, 5 unlocks, coins={profile.coins} tokens={profile.tokens}");
    }

    static void TestCloud()
    {
        var provider = new MemoryPlatform { Account = "A" };
        var sync = new ProfileSync(provider);
        var a = new Profile { owner = "A", coins = 30 };
        a.assistedRuns=1;
        a.pendingRelief=-1;
        Check(sync.Push(a).Result==ServiceResult.Conflict && provider.Read("A").Result.Item3.Length==0,
              "in-flight relief must not sync");
        a.pendingRelief=0;
        a.reviewRefund=true;
        Check(sync.Push(a).Result==ServiceResult.Conflict && provider.Read("A").Result.Item3.Length==0,
              "unresolved refund must not sync");
        a.reviewRefund=false;
        Check(sync.Push(a).GetAwaiter().GetResult() == ServiceResult.Success, "first sync");
        provider.Online = false;
        Check(sync.Push(a).GetAwaiter().GetResult() == ServiceResult.Offline, "offline");
        provider.Online = true;
        a.coins = 35;
        Check(sync.Push(a).GetAwaiter().GetResult() == ServiceResult.Conflict && sync.Conflict.coins == 30 && a.coins == 35, "balance conflict");
        Check(provider.Write("A", "", ProfileStore.Encode(a)).Result == ServiceResult.Conflict, "stale revision");
        a.coins = 30;
        a.Challenge(20700, 99);
        Check(sync.Push(a).Result == ServiceResult.Success, "pin daily target");
        var stale = new Profile { owner = "A", coins = 30 };
        var pinned = provider.Read("A").Result;
        Check(sync.Push(stale).Result == ServiceResult.Conflict && sync.Conflict.dailyLevelDay == 20700,
            "stale device dropped daily target");
        stale.dailyLevelDay = 20700;
        stale.dailyLevel = 2;
        Check(sync.Push(stale).Result == ServiceResult.Conflict && provider.Read("A").Result.Item2 == pinned.Item2,
            "same-day target conflict advanced remote revision");
        Check(provider.Write("A", pinned.Item2, new byte[] { 1, 2, 3 }).Result == ServiceResult.Success &&
            sync.Push(a).Result == ServiceResult.Failed && sync.Conflict == null &&
            provider.Read("A").Result.Item3.Length == 3, "corrupt remote overwritten");
        provider.Account = "B";
        Check(sync.Push(a).GetAwaiter().GetResult() == ServiceResult.AccountChanged && sync.Conflict == null, "account switch");
        Check(provider.Read("A").Result.Item3.Length == 0 && provider.Read("B").Result.Item3.Length == 0, "cross-account leak");
        provider.Unlock("B", "win").GetAwaiter().GetResult();
        provider.Unlock("B", "win").GetAwaiter().GetResult();
        provider.Submit("B", "classic", 999).GetAwaiter().GetResult();
        provider.Submit("B", "classic", 1).GetAwaiter().GetResult();
        Check(provider.UnlockCount == 1 && provider.Best("B", "classic") == 999, "idempotent submission");
    }
}
