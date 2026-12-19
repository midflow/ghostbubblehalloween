using System;
using System.Linq;
using UnityEngine;

public static class SpecialChecks
{
    static void Check(bool ok, string why)
    {
        if (!ok) throw new InvalidOperationException(why);
    }

    public static void Run()
    {
        CheckPressure();
        var original=new BoardEngine(10);
        var shifted=new BoardEngine(10);
        shifted.SetShifted(true);
        for (int i=0;i<88;i++)
        {
            foreach (int next in original.Neighbors(i))
                Check(shifted.Neighbors(i+11).Contains(next+11),"feed changed adjacency");
            foreach (int next in shifted.Neighbors(i))
                Check(original.Neighbors(i+11).Contains(next+11),"second feed changed adjacency");
        }
        var loose=new System.Collections.Generic.List<int>();
        shifted.Place(0,1);
        shifted.Place(12,2);
        shifted.Detached(false,loose);
        Check(loose.Count==0,"offset roof must support right diagonal");
        shifted.SetShifted(false);
        shifted.Detached(false,loose);
        Check(loose.SequenceEqual(new[]{12}),"loose diagonal in standard layout");
        var waveRule=new ChallengeRules(ChallengeMode.Endless,1);
        Check(!waveRule.ChargeWave(true) && !waveRule.ChargeWave(false) && waveRule.Streak==0,"broken streak");
        Check(!waveRule.ChargeWave(true) && !waveRule.ChargeWave(true) && waveRule.ChargeWave(true) &&
            !waveRule.ChargeWave(true),"single streak reward");
        Check(waveRule.Medal(waveRule.Shots+1,true)==0 && waveRule.Medal(waveRule.Shots+1,false)==0,
            "last earned shot must settle on win and loss");
        var unearned = new ChallengeRules(ChallengeMode.Endless,1);
        bool rejected=false;
        try { unearned.Medal(unearned.Shots+1,false); }
        catch (ArgumentOutOfRangeException) { rejected=true; }
        Check(rejected,"unearned bonus");
        Debug.Log("ROOF_CHECKS alternating adjacency, detached diagonal and Wave streak passed");
        for (int wave=1;wave<=60;wave++)
            Check(new ChallengeRules(ChallengeMode.Endless,wave).LanternTarget==Math.Min(6,4+(wave-1)/8),"wave lantern curve");
        foreach (var mode in new[]{ChallengeMode.Precision,ChallengeMode.Rescue,ChallengeMode.Boss})
            Check(new ChallengeRules(mode,1).LanternTarget==3,"multi-hit challenge");
        Check(new ChallengeRules(ChallengeMode.TimeAttack,1).Seconds==39 &&
              new ChallengeRules(ChallengeMode.TimeAttack,20).Seconds==29,"short attack clock");
        CheckTactics();
        CheckInventory();
        CheckStage();
        CheckChallenges();
        var board = new BoardEngine(11);
        var engine = new SpecialEngine(board);
        for (int i = 0; i < board.Count; i++) board.Place(i, (i * i + i / 11) % 5 + 1);
        int center = 60;
        Check(engine.Targets(center, 0, SpecialKind.Pumpkin).Count == 7, "blast");
        Check(engine.Targets(center, 0, SpecialKind.Pumpkin, SpecialKind.Pumpkin).Count == 37, "double blast");
        Check(engine.Targets(center, 0, SpecialKind.Rocket).Count == 11, "row");
        Check(engine.Targets(center, 0, SpecialKind.Rocket, SpecialKind.Rocket).Count == 31, "axes");
        Check(engine.Targets(center, 0, SpecialKind.Thunder).Count == 4, "thunder");
        Check(engine.Targets(center, 0, SpecialKind.Thunder, SpecialKind.Thunder).Count == 8, "chain");
        Check(engine.Targets(center, 0, SpecialKind.Inferno).Count == 6, "pierce");
        Check(engine.Targets(center, 0, SpecialKind.Rainbow).All(id => board[id] == board[center]), "color");
        board.Remove(61);
        board.Place(61, BoardEngine.Center);
        board.Remove(62);
        board.Place(62, BoardEngine.Stone);
        Check(!engine.Targets(center, 0, SpecialKind.Rocket).Contains(63), "stone stop");
        Check(engine.Targets(center, 0, SpecialKind.Ghost).Contains(63), "phase");
        Check(engine.Targets(center, 0, SpecialKind.Inferno).Contains(62), "break stone");
        int pairs = 0;
        var empty = new SpecialEngine(new BoardEngine(11));
        uint before = board.Fingerprint();
        for (var a = SpecialKind.Pumpkin; a <= SpecialKind.Inferno; a++)
        for (var b = a; b <= SpecialKind.Inferno; b++)
        {
            pairs++;
            var pouch = new SpecialInventory();
            pouch.Restore((int)b | ((int)a << 4));
            pouch.Toggle(0);
            pouch.Toggle(1);
            pouch.Begin(1, false);
            pouch.Resolve(1, true, 15, 15, 4, true);
            Check(pouch.LastFirst == a && pouch.LastSecond == b && pouch.Save() == 0 &&
                  pouch.LastEarned == SpecialKind.None, $"atomic consumption {a}/{b}");
            Check(empty.Targets(center, 0, a, b).Count == 0, "empty");
            for (int d = 0; d < 6; d++)
            {
                var order = engine.Targets(center, d, a, b).ToArray();
                Check(order.Length > 0 && order.Length <= board.Count, $"bounded {a}/{b}");
                Check(!order.Contains(61) && order.Distinct().Count() == order.Length, $"anchor {a}/{b}");
                Check(order.SequenceEqual(engine.Targets(center, d, b, a)), $"symmetry {a}/{b}");
            }
        }
        Check(before == board.Fingerprint() && pairs == 21, "immutable plan");
        Debug.Log("SPECIAL_CHECKS passed 6 singles, 21 pairs, inventory, obstacles, objectives, checkpoint, 4 challenge rules");
    }

    static void CheckTactics()
    {
        Check(!ModeTactics.Enabled(ChallengeMode.Rescue,3) && ModeTactics.Enabled(ChallengeMode.Boss,3),"intro gate");
        int last=0;
        for (int i=0;i<32;i++)
        {
            int seed=ModeTactics.DrawSeed(ChallengeMode.Precision,5);
            Check(seed!=last && seed is 42 or 1729 or 2026,"bounded routes");
            last=seed;
            var p=new ModeTactics(ChallengeMode.Precision,5,seed);
            Check(p.Wall(1)!=0 && p.Wall(2)==0 && p.Wall(3)==-p.Wall(1),"bank cadence");
            Check(p.Settle(1,0,6,true)=="bank","elite rejects illegal finish");
        }
        var training=new ModeTactics(ChallengeMode.Precision,4,42);
        Check(training.Settle(1,0,0,false)==null && training.Settle(4,0,0,false)=="bank","second slip");
        var rescue=new ModeTactics(ChallengeMode.Rescue,5,1729);
        for (int i=1;i<5;i++) Check(rescue.Settle(i,0,0,false)==null,"early fuse");
        Check(rescue.Fuse==1 && rescue.Settle(5,0,1,false)==null && rescue.Fuse==5,"last moment rescue");
        for (int i=6;i<10;i++) rescue.Settle(i,0,1,false);
        Check(rescue.Settle(10,0,1,false)=="fuse","same rescue cannot refill");
        for(int stage=4;stage<=30;stage++)
        foreach(int seed in new[]{1729,42,2026})
        {
            var flame=new ModeTactics(ChallengeMode.Rescue,stage,seed);
            for(int shot=1;shot<flame.MaxFuse;shot++) Check(flame.Settle(shot,0,0,false)==null,"early defeat");
            Check(flame.Fuse==1 && flame.Settle(flame.MaxFuse,0,0,false)=="fuse","flame expiry");
            var lastRescue=new ModeTactics(ChallengeMode.Rescue,stage,seed);
            for(int shot=1;shot<lastRescue.MaxFuse;shot++) lastRescue.Settle(shot,0,0,false);
            Check(lastRescue.Settle(lastRescue.MaxFuse,0,3,true)==null && lastRescue.Fuse==lastRescue.MaxFuse,"final rescue wins");
        }
        Debug.Log("FLAME_CHECKS 27 Rescue stages x 3 seeds expiry and last rescue");
        var knot=new ModeTactics(ChallengeMode.Rescue,15,1729);
        knot.CutSilk();
        knot.CutSilk();
        Check(knot.Settle(1,0,0,false)==null && knot.Fuse==5,"silk cannot bank turns");
        var boss=new ModeTactics(ChallengeMode.Boss,6,1729);
        boss.Settle(1,0,0,false,1,2);
        Check(boss.Countered && boss.Armor==2 && boss.Pulse(false)==3 && boss.Pulse(true)==2,"armor response");
        boss.Settle(2,0,0,false,1,2);
        Check(!boss.Countered,"single counter");
        boss.Settle(3,0,0,false,1,2,true);
        Check(boss.Countered,"pair parry");
    }

    static void CheckChallenges()
    {
#if UNITY_EDITOR
        if (!ChallengeRun.Active)
        {
            int previous = PlayerPrefs.GetInt("OpenLevel", -1);
            try
            {
                foreach (var mode in new[] { ChallengeMode.Rescue, ChallengeMode.Precision, ChallengeMode.Boss, ChallengeMode.Endless })
                {
                    ChallengeRun.Begin(mode);
                    Check(ChallengeRun.Active && ChallengeRun.Mode == mode && !ChallengeRun.Finished &&
                          ChallengeRun.Wave == 1 && ChallengeRun.Target > 0, "challenge launch");
                    Check(GhostBubble.Progress.Enter(ChallengeRun.Level) == null && !GhostBubble.Progress.CanResume,
                          "challenge cannot resume a campaign");
                }
            }
            finally { ChallengeRun.End(); }
            Check(!ChallengeRun.Active && PlayerPrefs.GetInt("OpenLevel", -1) == previous, "campaign selection preserved");
        }
#endif
        var boards = new System.Collections.Generic.HashSet<string>();
        foreach (var mode in new[] { ChallengeMode.Rescue, ChallengeMode.Precision, ChallengeMode.Boss, ChallengeMode.Endless })
        {
            int count = mode == ChallengeMode.Boss ? 15 : 30;
            Check(ChallengeRules.Count(mode) == count, "stage count");
            for (int stage = 1; stage <= count; stage++)
            {
                var rules = new ChallengeRules(mode, stage);
                var cells = rules.Cells.Select(c=>c=='.' ? 0 : c-'0').ToArray();
                Check(LevelData.ReadMode(rules.Level)==ModeGame.Vertical,"vertical route metadata");
                if (mode!=ChallengeMode.Endless)
                {
                    Check(rules.Par>0 && rules.Par+3<=rules.Shots,"par range");
                    Check(rules.Medal(rules.Par,true)==3 && rules.Medal(rules.Par+1,true)==2 &&
                        rules.Medal(rules.Par+2,true)==2 && rules.Medal(rules.Par+3,true)==1 &&
                        rules.Medal(rules.Shots,false)==0,"medal boundaries");
                }
                else Check(rules.Medal(1,true)==0,"no endless medals");
                if (mode is ChallengeMode.Boss or ChallengeMode.Endless)
                    Check(rules.Goal.Amount<=rules.Cells.Replace(".","").Length,"goal exceeds board");
                Check(cells.Length%11==0 && cells.All(v=>v>=0 && v<=5),"mode tiles");
                var model = new BoardEngine(cells.Length/11);
                for (int i=0;i<cells.Length;i++) if (cells[i]>0) model.Place(i,cells[i]);
                var dropped = new System.Collections.Generic.List<int>();
                model.Detached(false,dropped);
                Check(dropped.Count==0,"unanchored mode layout");
                Check(boards.Add(new string(rules.Cells.Select(c=>c=='.' ? '.' : 'x').ToArray())), "duplicate silhouette");
                Check(rules.Stage.Covers.Keys.All(id=>cells[id] is >= 1 and <= 5), "invalid cover");
                Check(cells.Count(v=>v is >= 1 and <= 5) >= 32, "insufficient colors");
            }
        }
        var rescue = new ChallengeRules(ChallengeMode.Rescue, 1);
        Check(rescue.Stage.Covers.Count == 3 && rescue.Goal.Amount == 3, "prisoners");
        rescue.Stage.Break(41);
        rescue.Stage.Remove(42);
        Check(!rescue.Stage.Evaluate(1, 0, 0, true, false, false, false), "roof cannot replace rescue");
        rescue.Stage.Break(43);
        Check(rescue.Stage.Evaluate(2, 0, 0, false, false, false, false), "third rescue");
        var precision = new ChallengeRules(ChallengeMode.Precision, 1);
        Check(precision.Stage.Evaluate(precision.Shots, 0, 0, true, false, false, false), "final precision");
        Check(!precision.Stage.Evaluate(precision.Shots + 1, 0, 0, true, false, false, false), "precision bound");
        var boss = new ChallengeRules(ChallengeMode.Boss, 1);
        var board = new BoardEngine(2);
        board.Place(0, 1);
        board.Place(12, 2);
        Check(ChallengeRules.ShieldTarget(board, 3) == -1, "minimum exposed colors");
        board.Place(13, 1);
        board.Place(14, 7);
        Check(ChallengeRules.ShieldTarget(board, 2) == -1 &&
              ChallengeRules.ShieldTarget(board, 3) == 13, "boss cooldown and anchor");
        for (int n = 0; n < 23; n++) boss.Stage.Remove(1);
        boss.Stage.Break(31);
        Check(!boss.Stage.Evaluate(1, 0, 0, false, false, false, false), "boss survives");
        Check(boss.Stage.Evaluate(2, 0, 0, false, false, false, true), "combo defeats boss");
        for (int wave = 1; wave <= 40; wave++)
        {
            var endless = new ChallengeRules(ChallengeMode.Endless, wave);
            int every=wave<=2 || wave%5==1 ? 0 : wave%5==0 ? 1 : wave>=8 ? 2 : 3;
            Check(endless.DropEvery==every,"wave drop schedule");
            var clock=new GameplayPressure(0,false,42);
            for (int miss=0;miss<6;miss++)
            {
                clock.Settle(false,every);
                clock.Settle(true,every);
                Check(clock.pending==(every==0 ? 0 : (miss+1)/every),"wave counted a hit as a miss");
            }
            Check(endless.Shots is >= 8 and <= 15 && endless.Goal.Amount is >= 12 and <= 32 &&
                  endless.Goal.Progress == 0, "fresh wave with capped difficulty");
            for (int n = 0; n < endless.Goal.Amount; n++) endless.Stage.Remove(1);
            Check(endless.Stage.Evaluate(1, 0, 0, false, false, false, false), "wave cleared");
        }
    }

    static void CheckPressure()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (var mode in new[]{ChallengeMode.TimeAttack,ChallengeMode.ClearAll})
        for (int stage=1;stage<=20;stage++)
        {
            var rules=new ChallengeRules(mode,stage);
            Check(seen.Add(new string(rules.Cells.Select(c=>c=='.' ? '.' : 'x').ToArray())),"pressure silhouette");
            var model=new BoardEngine(70);
            for (int i=0;i<rules.Cells.Length;i++)
                if (rules.Cells[i]!='.') Check(model.Place(i,rules.Cells[i]-'0'),"pressure cell");
            var loose=new System.Collections.Generic.List<int>();
            model.Detached(false,loose);
            Check(loose.Count==0 && rules.Goal.Amount==rules.Cells.Count(c=>c!='.'),"pressure board");
        }
        foreach (int hz in new[]{30,60,120})
        {
            var clock=new GameplayPressure(45,false,42);
            for (int i=0;i<44*hz;i++) clock.Advance(1d/hz);
            Check(clock.Seconds==1 && !clock.Expired,"last second");
            var shot=new GameSession();
            Check(shot.Aim() && shot.Launch(1),"last shot");
            clock.Advance(1);
            Check(clock.Expired && shot.Attach(),"accepted before timeout");
            shot.Resolve(()=>{},()=>{},()=>true,0);
            shot.Fail();
            Check(shot.Phase==ShotPhase.Win,"clear beats deadline");
            var idle=new GameSession();
            idle.Aim();
            idle.Fail();
            Check(!idle.Launch(10) && idle.Phase==ShotPhase.Lose,"reject late shot");
        }
        for(int choice=0;choice<3;choice++)
        {
            var tool=new GameplayPressure(0,true,42);
            Check(!tool.UseSurvivalAid(choice,2),"early tool");
            Check(!tool.UseSurvivalAid(1,3),"no push without descent");
            tool.rows=tool.drops=1;
            Check(tool.UseSurvivalAid(choice,3) && tool.assisted && !tool.UseSurvivalAid(choice,4),"one tool per run");
            Check(choice==0 ? tool.nextDrop==280 : choice==1 ? tool.rows==0 && tool.drops==0 : tool.hammer,"tool effect");
            Check(JsonUtility.FromJson<GameplayPressure>(JsonUtility.ToJson(tool)).assisted,"unranked resume");
        }
        foreach (int parity in new[]{0,1})
        {
            var clean=new GameplayPressure(0,true,42){rows=parity,drops=parity,misses=1};
            clean.Advance(8.95);
            Check(!clean.SurvivalShot(0,true) && clean.misses==0 && clean.pending==2-parity &&
                clean.UntilDrop==2 && clean.ClearedLast,"sweep refunds dry counter and protects refill");
        }
        var flood=new GameplayPressure(0,true,42);
        Check(!flood.SurvivalShot(0) && flood.misses==1,"warn on dry shot");
        Check(!flood.SurvivalShot(1) && flood.misses==0 && flood.pending==0,"cut cancels flood");
        flood.Advance(9);
        flood.SurvivalShot(0);
        var loaded=JsonUtility.FromJson<GameplayPressure>(JsonUtility.ToJson(flood));
        Check(loaded.SurvivalShot(0) && loaded.pending==3 && loaded.misses==0 &&
            loaded.nextDrop==flood.nextDrop,"pending feed plus restored flood");
        Check(!loaded.SurvivalShot(0) && loaded.pending==3,"one feed per pair");
        loaded.ScheduleFlood();
        Check(loaded.pending==2 && loaded.nextDrop==flood.nextDrop,"timer counted within pair");
        var edge=new GameplayPressure(0,true,33){rows=2};
        edge.Advance(8.95);
        edge.SurvivalShot(0);
        Check(edge.SurvivalShot(0),"dry pair before timer");
        edge.ScheduleFlood();
        Check(edge.tier==1 && edge.pending==2 && edge.UntilDrop==2,"flood grace and escalation");
        var delayed=JsonUtility.FromJson<GameplayPressure>(JsonUtility.ToJson(edge));
        delayed.Advance(.4);
        delayed.ProtectFeed();
        Check(delayed.nextDrop-delayed.tick==40 && delayed.pending==2,"recover after impact hold");
        delayed.pending=0;
        delayed.Advance(1.95);
        delayed.ProtectFeed();
        Check(delayed.pending==0 && delayed.nextDrop-delayed.tick==1,"idle boundary cannot extend grace");
        delayed.Advance(.05);
        Check(delayed.pending==1,"clock resumes after actual insertion");
        var replay=JsonUtility.FromJson<GameplayPressure>(JsonUtility.ToJson(edge));
        replay.Advance(1.95);
        Check(replay.pending==2,"grace survives restore");
        replay.Advance(.05);
        Check(replay.pending==3 && replay.nextDrop==replay.tick+replay.Period,"pressure resumes");
        Debug.Log("SURGE_CHECKS warning, rescue, resume and simultaneous timer passed");
        var a=new GameplayPressure(0,true,1729);
        a.Advance(9.013);
        Check(a.pending==1,"queued feed");
        var b=JsonUtility.FromJson<GameplayPressure>(JsonUtility.ToJson(a));
        for (int i=0;i<70;i++)
        {
            a.Advance(.37); a.Advance(.63);
            b.Advance(1);
            Check(a.tick==b.tick && a.nextDrop==b.nextDrop && a.pending==b.pending,"resume cadence");
            if (a.pending>0)
            {
                a.rows+=a.pending; b.rows+=b.pending;
                a.pending=b.pending=0;
            }
            for (int j=0;j<11;j++) Check(a.Color(i,j,2)==b.Color(i,j,2),"row replay");
        }
        a.Advance(500);
        Check(a.pending>60 && a.Period==60,"survival escalates past 30 waves");
        var timer=new GameplayPressure(45,false,42);
        for (int i=0;i<8;i++) timer.Clock();
        Check(timer.Seconds==57,"clock cap");
        Debug.Log("PRESSURE_CHECKS 40 connected layouts, expiry, last shot, resume, 30/60/120 Hz, feed and cap passed");
    }

    static void CheckInventory()
    {
        Check(SpecialInventory.Award(5, 0, 1, false) == SpecialKind.Pumpkin, "pumpkin");
        Check(SpecialInventory.Award(3, 6, 1, false) == SpecialKind.Rocket, "rocket");
        Check(SpecialInventory.Award(4, 0, 3, false) == SpecialKind.Thunder, "thunder");
        Check(SpecialInventory.Award(8, 0, 3, false) == SpecialKind.Rainbow, "rainbow");
        Check(SpecialInventory.Award(3, 8, 1, true) == SpecialKind.Ghost, "ghost");
        Check(SpecialInventory.Award(3, 12, 3, true) == SpecialKind.Inferno, "inferno");
        var inventory = new SpecialInventory();
        inventory.Begin(1, false);
        inventory.Resolve(1, true, 5, 0, 1, false);
        inventory.Toggle(0);
        int data = inventory.Save();
        inventory.Begin(2, false);
        inventory.Toggle(0);
        inventory.Resolve(2, false, 0, 0, 0, false);
        Check(data == inventory.Save() && inventory.Selected(0), "miss keeps charge");
        inventory.Begin(3, true);
        Check(!inventory.Active && !inventory.Selected(0), "booster isolated");
        inventory.Resolve(3, true, 0, 0, 0, false);
        Check(inventory[0] == SpecialKind.Pumpkin, "booster keeps charge");
        bool rejected = false;
        try { inventory.Resolve(3, true, 8, 0, 0, false); }
        catch (InvalidOperationException) { rejected = true; }
        Check(rejected && inventory[1] == SpecialKind.None, "duplicate shot rejected");
    }

    static void CheckStage()
    {
        int Damage(int id, bool fire = false, int key = 0, bool adjacent = false) =>
            CoverRules.Damage(id, fire, key, adjacent, 42, 3);
        Check(Damage(11) == 21 && Damage(21) == 1 && Damage(11, true) == 1, "wax");
        Check(Damage(20) == 20 && Damage(20, true) == 0, "stone");
        Check(Damage(31) == 1 && Damage(41) == 1, "ice and web");
        var ice = new StageRules("", "RescueGhosts:1");
        ice.Break(31);
        Check(!ice.Evaluate(1, 0, 0, false, false, false, false), "ice grants no prisoner");
        Check(Damage(52, true) == 52 && Damage(52, false, 2) == 2, "lock");
        Check(Damage(61) == 1 && Damage(71) is >= 1 and <= 5 && Damage(71) == Damage(71), "curse and mystery");
        Check(Damage(81, true) == 31 && Damage(91) == 91 && Damage(101) == 101, "shield and barriers");
        Check(Damage(91, adjacent:true) == 1 && Damage(101, adjacent:true) == 1, "adjacent counter");
        var stage = new StageRules("1:Portal,5:Portal", "ClearBubbles:1,CollectColors:1:2,RescueGhosts:1," +
            "CollectStars:1,BreakObstacles:1,ReachScore:10,CreateSpecials:1,ActivateCombos:1,DefeatBoss:14,PrecisionClear:2");
        var board = new BoardEngine(1);
        foreach (int i in new[] {0, 1, 2, 5, 6}) board.Place(i, stage.Portals.ContainsKey(i) ? 91 : 1);
        var engine = new SpecialEngine(board, stage.Portals);
        Check(engine.Targets(0, 0, SpecialKind.Rocket).SequenceEqual(new[] {0, 6}), "portal route");
        stage.Remove(2);
        stage.Break(41);
        Check(!stage.Evaluate(1, 10, 1, false, false, true, false), "all goals required");
        var checkpoint = new StageRules();
        checkpoint.Goals.AddRange(stage.Goals);
        checkpoint.Restore(stage.Save());
        Check(checkpoint.Evaluate(2, 10, 1, true, false, false, true), "checkpoint and last shot");
        Check(!StageRules.ValidCounters(new int[10]), "bad checkpoint");
        bool rejected = false;
        try { checkpoint.Evaluate(2, 10, 1, true, false, false, true); }
        catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "duplicate objective event");
    }
}
