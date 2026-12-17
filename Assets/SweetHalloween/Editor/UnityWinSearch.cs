using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GhostBubble.Campaign;
using InitScriptName;
using UnityEditor;
using UnityEngine;

// Editor-only closed loop. Predict candidates on a copy, execute one legal input,
// and discard the prediction. Verification never runs the probe or re-plans.
internal static class UnityWinSearch
{
    static readonly string[] Args = Environment.GetCommandLineArgs();
    static readonly bool Verify = Args.Contains("-verifyWins");
    public static bool Enabled => Verify || Args.Contains("-seekWins");
    static string Option(string key,string fallback)
    {
        int index = Array.IndexOf(Args,key);
        return index < 0 ? fallback : Args[index+1];
    }
    public static int[] Levels => Option("-winLevels","33,41,32,38,48,53,37").Split(',').Select(int.Parse).ToArray();
    static readonly int BaseStrategy = int.Parse(Option("-strategy","0"));
    static readonly int Attempts = int.Parse(Option("-searchAttempts","1"));
    static int attempt;
    static int Strategy => BaseStrategy + attempt;
    public static bool SearchAgain { get; private set; }
    static readonly int Seed = int.Parse(Option("-campaignSeed","1729"));
    static readonly bool Variable = Args.Contains("-variableCadence");
    static readonly int[] Pattern = {30,120,60,20,120,60};
    static readonly int Fps = int.Parse(Option("-contactFps","60"));
    static readonly bool Audit = Args.Contains("-auditContacts");
    static readonly int Scale = Args.Contains("-contactFps") ? 1 : 2;
    static int predicted, walls;
    const int Range = 60;
    static Vector2 Aim(GameObject obj,int degrees)
    {
        float a = degrees*Mathf.Deg2Rad;
        return (Vector2)obj.transform.position + 8*new Vector2(Mathf.Sin(a),Mathf.Cos(a));
    }
    static int Color(GameObject obj) => (int)obj.GetComponent<ColorBallScript>().mainColor;

    static (int angle,int swap,int mask) Choose(mainscript game,GameObject loaded,GameObject reserve)
    {
        var paths = ShotProbe.Scan(game,loaded,Enumerable.Range(-Range,2*Range+1).Select(a=>Aim(loaded,a)));
        var source = game.creatorBall.Board.Model;
        var board = new BoardEngine(source.Count/BoardEngine.Width);
        var targets = new HashSet<int>();
        for (int i=0;i<source.Count;i++)
        {
            if (source[i]==0) continue;
            board.Place(i,source[i]);
            if (game.creatorBall.squares[i].GetComponent<Grid>().Busy.GetComponent<ball>().isTarget) targets.Add(i);
        }
        var effects = new SpecialEngine(board);
        var group = new List<int>();
        var drop = new List<int>();
        var slots = game.Specials;
        var random = new System.Random(Strategy*7919 + game.Session.Sequence);
        double best = double.NegativeInfinity;
        (int,int,int) choice = default;
        for (int n=0;n<paths.Count;n++)
        {
            var (cell,banks,hit,_) = paths[n];
            int angle = n-Range;
            // Preserve the geometric aim margin. Late special callbacks are audit data.
            bool Same(int index)
            {
                var path = paths[index];
                return path.cell==cell && path.banks==banks && path.hit==hit;
            }
            int margin = 0;
            while (margin<5 && n>margin && n+margin+1<paths.Count &&
                Same(n-margin-1) && Same(n+margin+1)) margin++;
            int direction = (6+Mathf.RoundToInt(((banks%2==0?angle:-angle)-90)/60f))%6;
            for (int action=0;action<=4;action++)
            {
                int mask = Math.Max(0,action-1);
                int swap = action==1 ? 1 : 0;
                int wall = ChallengeRun.NextWall;
                if (wall!=0 && (Math.Sign(angle)!=wall || (mask==0 ? banks : paths[n].specialBanks)<1))
                    continue;
                if (swap==1 && Color(loaded)==Color(reserve)) continue;
                group.Clear();
                if (mask==0)
                {
                    if (!board.Place(cell,Color(swap==1?reserve:loaded))) continue;
                    board.Match(cell,group);
                }
                else
                {
                    if (hit<0 || ((mask&1)!=0 && slots[0]==0) || ((mask&2)!=0 && slots[1]==0)) continue;
                    group.AddRange(effects.Targets(hit,direction,slots[mask==2?1:0],mask==3?slots[1]:0));
                }
                bool pop = mask!=0 || group.Count>=3;
                double value = 0;
                if (pop)
                {
                    foreach (int i in group) board.Remove(i);
                    board.Detached(false,drop);
                    if (drop.Count==0 && Seen.Contains(board.Fingerprint())) value -= 10;
                    int rescued = group.Count(targets.Contains)+drop.Count(targets.Contains);
                    value += group.Count + drop.Count + 9*rescued;
                    if (ChallengeRun.Tactics!=null && ChallengeRun.Mode is ChallengeMode.Rescue or ChallengeMode.Boss)
                    {
                        foreach (int index in drop)
                            if (CoverRules.Kind(source[index])!=CoverKind.None) value+=15;
                        foreach (int index in group)
                            foreach (int near in source.Neighbors(index))
                                if (CoverRules.Kind(source[near])!=CoverKind.None) value+=4;
                    }
                    if (game.TargetCounter1+rescued>=6) value += 10000;
                    if (mask==0 && (slots[0]==0 || slots[1]==0))
                    {
                        var award = SpecialInventory.Award(group.Count,drop.Count,game.ComboCount+1,banks>0);
                        if (award!=0) value += award==SpecialKind.Rainbow ? 25 : 9;
                    }
                    if (mask!=0) value -= mask==3 ? 7 : 3;
                    foreach (int i in group) if (source[i]!=0) board.Place(i,source[i]);
                }
                else value = (group.Count-1)*1.7;
                if (mask==0) board.Remove(cell);
                // Prefer opening a route to the anchors over clearing a low pocket.
                value -= (mask==0?cell:hit)/BoardEngine.Width*0.35 + banks*0.08 + swap*0.05;
                value += margin*0.11 + (Strategy==0 ? 0 : random.NextDouble()*(1+Strategy%5));
                if (value<=best) continue;
                best = value;
                choice = (angle,swap,mask);
            }
        }
        if (double.IsNegativeInfinity(best)) throw new InvalidOperationException("No legal candidate");
        var chosen = paths[choice.Item1+Range];
        predicted = choice.Item3==0 ? chosen.cell : chosen.hit;
        walls = choice.Item3==0 ? chosen.banks : chosen.specialBanks;
        Debug.Log($"WIN_PLAN level={game.currentLevel} turn={Rows.Count+1} angle={choice.Item1} cell={predicted} value={best:F2}");
        return choice;
    }

    static readonly HashSet<uint> Seen = new();
    static readonly List<string> Rows = new();
    static string[] expected;
    static (int angle,int swap,int mask)? plan;
    static bool swapped;
    static string pending;
    static int budget;
    public static bool Tick(mainscript game,ref double deadline,ref int errors)
    {
        SearchAgain = false;
        if (Attempts < 1 || Attempts > 3 || (Verify && Attempts != 1))
            throw new ArgumentOutOfRangeException("-searchAttempts");
        // Vertical scroll stops on the first rendered frame crossing the rail.
        // Keep the Editor frame interval independent of the cost of a ray search.
        if (Fps < 15 || Fps > 240) throw new ArgumentOutOfRangeException("-contactFps");
        if (Variable && (!Verify || Scale != 1)) throw new InvalidOperationException("Use fixed inputs and unit time scale");
        Time.captureDeltaTime = 1f/(Variable ? Pattern[Time.frameCount%Pattern.Length] : Fps);
        if (Variable && !game.TryGetComponent<CadenceRecorder>(out _))
            game.gameObject.AddComponent<CadenceRecorder>();
        if (GamePlay.Instance.GameStatus==GameState.PreTutorial)
        {
            UnityEngine.Object.FindFirstObjectByType<PreTutorial>().Stop();
            return false;
        }
        int id = game.currentLevel;
        string folder = Verify ? Option("-winFolder","Tools/Campaign/UnityWins") : $"Builds/WinSearch/{Fps}x{Scale}";
        string path = $"{folder}/{id:D3}-{Seed}.csv";
        string hash = game.creatorBall.Board.Model.Fingerprint().ToString("X8");
        if (pending!=null)
        {
            var phase = game.Session.Phase;
            if (phase is ShotPhase.Shooting or ShotPhase.Attach) return false;
            string row = $"{pending},{game.LastAttachment},{game.ReplayWallContacts},{hash},{game.TargetCounter1},{game.Specials.Save()},{(int)LevelData.LimitAmount},{phase}";
            Debug.Log($"WIN_STEP level={id} turn={Rows.Count+1} {row}");
            if (Audit && (game.LastAttachment!=predicted || game.ReplayWallContacts!=walls))
            {
                Debug.Log($"CONTACT_DRIFT level={id} turn={Rows.Count+1} expected={predicted}/{walls} actual={game.LastAttachment}/{game.ReplayWallContacts}");
                errors++;
            }
            if (Verify && expected[Rows.Count]!=row) throw new InvalidDataException($"Expected {expected[Rows.Count]} got {row}");
            Rows.Add(row);
            if (ChallengeRun.Mode==ChallengeMode.Endless && ChallengeRun.BonusTurn==Rows.Count)
            {
                if (Rows.Count<3 || ChallengeRun.Streak!=3) throw new InvalidDataException("Unearned streak");
                budget++;
            }
            if (game.Session.Sequence!=Rows.Count || LevelData.LimitAmount!=budget-Rows.Count)
                throw new InvalidDataException("Shot budget changed");
            plan = null;
            pending = null;
            swapped = false;
            deadline = EditorApplication.timeSinceStartup+30;
            if (phase==ShotPhase.Ready) return false;
            Debug.Log($"WIN_RUN level={id} seed={Seed} verify={Verify} strategy={Strategy} shots={Rows.Count}/{budget} result={phase}");
            // A different heuristic must start from the untouched level in a new session.
            // Never retry a mismatch, timeout or verification failure.
            SearchAgain = !Verify && phase==ShotPhase.Lose && Rows.Count==budget &&
                errors==0 && attempt+1<Attempts;
            if (SearchAgain) attempt++;
            else if (phase!=ShotPhase.Win || (Verify && Rows.Count!=expected.Length)) errors++;
            else if (!Verify)
            {
                Directory.CreateDirectory(folder);
                File.WriteAllLines(path,Rows);
            }
            if (!SearchAgain) attempt = 0;
            Rows.Clear();
            Seen.Clear();
            Time.captureDeltaTime = 0;
            Time.timeScale = 1;
            return true;
        }
        // A static probe cannot predict a moving Orbit. Wait for the same
        // stopping criterion as LockLevelRounded.Update before sampling.
        if (LevelData.mode==ModeGame.Rounded &&
            (!LockLevelRounded.Instance || !LockLevelRounded.Instance.Settled)) return false;
        var launcher = game.boxCatapult.GetComponent<Grid>();
        var loaded = launcher.Busy;
        var reserve = game.boxSecond.GetComponent<Grid>().Busy;
        if (GamePlay.Instance.GameStatus!=GameState.Playing || game.creatorBall.Moving ||
            Grid.waitForAnim || mainscript.StopControl || !loaded || !loaded.GetComponent<ball>().newBall ||
            !reserve || loaded.GetComponent<Animation>().isPlaying) return false;
        if (plan==null)
        {
            if (Rows.Count==0)
            {
                if (LevelData.AttemptSeed!=Seed || LevelData.mode!=ModeGame.Vertical ||
                    LevelData.LimitAmount!=(id==48?10:25) || game.Specials.Save()!=0)
                    throw new InvalidDataException($"Unexpected opening {id} seed={LevelData.AttemptSeed} shots={LevelData.LimitAmount}");
                if (Audit)
                {
                    // Two scans before the first async unload completes must not share a scene.
                    var aim = Aim(loaded,0);
                    var first = ShotProbe.Predict(game,loaded,aim);
                    if (first != ShotProbe.Predict(game,loaded,aim))
                        throw new InvalidDataException("Unstable consecutive prediction");
                }
                budget = (int)LevelData.LimitAmount;
                if (Verify) expected = File.ReadAllLines(path);
                Time.timeScale = Scale;
                Debug.Log($"CONTACT_CASE level={id} seed={Seed} fps={Fps} scale={Scale} budget={budget}");
            }
            if (Verify)
            {
                var cols = expected[Rows.Count].Split(',');
                plan = (int.Parse(cols[0]),int.Parse(cols[1]),int.Parse(cols[2]));
            }
            else
            {
                Seen.Add(game.creatorBall.Board.Model.Fingerprint());
                plan = Choose(game,loaded,reserve);
            }
        }
        var (angle,swap,mask) = plan.Value;
        if (Math.Abs(angle)>Range || (uint)swap>1 || (uint)mask>3) throw new InvalidDataException("Invalid input");
        if (swap==1 && !swapped)
        {
            GameObject.Find("Swap reserve bubble").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            swapped = loaded!=launcher.Busy;
            return false;
        }
        for (int i=0;i<2;i++)
        {
            bool selected = (mask&(1<<i))!=0;
            if (game.Specials.Selected(i)!=selected) game.ToggleSpecial(i);
            if (game.Specials.Selected(i)!=selected) throw new InvalidDataException("Unavailable slot");
        }
        Debug.Log($"WIN_AIM level={id} turn={Rows.Count+1} origin={(Vector2)loaded.transform.position:F4} rail={game.TopBorder.transform.position.y:F4}");
        pending = $"{angle},{swap},{mask},{Color(loaded)},{hash}";
        Physics2D.SyncTransforms();
        if (Audit)
        {
            if (Verify)
            {
                var probe = ShotProbe.Scan(game,loaded,new[]{Aim(loaded,angle)})[0];
                predicted = mask==0 ? probe.cell : probe.hit;
                walls = mask==0 ? probe.banks : probe.specialBanks;
            }
            Debug.Log($"CONTACT_PLAN level={id} turn={Rows.Count+1} cell={predicted} banks={walls} mask={mask}");
        }
        if (!game.Session.Aim() || !loaded.GetComponent<ball>().TryLaunch(Aim(loaded,angle)))
            throw new InvalidOperationException("Launch failed");
        return false;
    }
}
