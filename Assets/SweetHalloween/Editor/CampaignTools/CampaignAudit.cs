using System;
using System.IO;
using System.Linq;
using System.Text;

namespace GhostBubble.Campaign
{
    internal static class CampaignAudit
    {
        public const string Resources = "Assets/SweetHalloween/Resources";
        public static void ApplyVillage(int id, Draft board)
        {
            if (!VillagePuzzles.Includes(id)) return;
            board.colors = VillagePuzzles.Apply(File.ReadAllText(Resources + "/VillagePuzzles.txt"),
                id, board.tiles, out board.star2, out board.star3);
        }

        public static Draft Load(int id)
        {
            if (id <= 99) return Draft.Parse(File.ReadAllText($"{Resources}/Levels/{id}.txt"));
            var lines = File.ReadAllLines("Tools/Campaign/Candidates.tsv");
            if (lines.Length != 52 || id > 150) throw new InvalidDataException("Expected 51 staged levels.");
            var fields = lines[id - 99].Split('\t');
            if (fields.Length != 12 || int.Parse(fields[0]) != id || fields[1].Length == 0 || fields[2].Length == 0)
                throw new InvalidDataException($"Invalid candidate record {id}.");
            var draft = new Draft
            {
                mode = int.Parse(fields[3]), colors = int.Parse(fields[4]), moves = int.Parse(fields[5]),
                difficulty = fields[6], opening = fields[7], star1 = int.Parse(fields[8]),
                star2 = int.Parse(fields[9]), star3 = int.Parse(fields[10])
            };
            string[] rows = fields[11].Split('/');
            if (rows.Length > 70 || rows.Any(row => row.Length != 11))
                throw new InvalidDataException($"Invalid dimensions for {id}.");
            int index = 0;
            foreach (char c in string.Concat(rows))
                draft.tiles[index++] = c switch
                {
                    '.' => 0, '#' => 20, >= '1' and <= '7' => c - '0', >= 'a' and <= 'e' => c - 'a' + 11,
                    _ => throw new InvalidDataException($"Invalid character {c} for {id}.")
                };
            draft.Validate();
            return draft;
        }

        static void RegressionChecks()
        {
            void ExpectInvalid(Action test)
            {
                try { test(); }
                catch (InvalidDataException) { return; }
                throw new InvalidDataException("Expected rejected input.");
            }

            // Captured row-zero Y minus launcher Y on level 32, before and after shot 1.
            if (Math.Abs(CampaignSolver.VerticalHeight(351, 0) - 23.3485) > .001 ||
                Math.Abs(CampaignSolver.VerticalHeight(351, 1) - 21.4100) > .001)
                throw new InvalidDataException("Portrait projection drift");
            foreach (int id in new[] {100, 104})
            {
                var d = Load(id);
                var sim = new CampaignSolver(d, 42);
                uint before = sim.Board.Fingerprint();
                if (sim.Fire(59, false) || sim.Moves != 0 || sim.Board.Fingerprint() != before)
                    throw new InvalidDataException("Rejected shot mutated the board.");
                if (!sim.Step() || sim.Moves != 1 || sim.Trace.Count != 1)
                    throw new InvalidDataException("Expected one recorded move.");
                ExpectInvalid(() => new CampaignSolver(d, 42).Verify(new[] {sim.Trace[0] + "!"}));
                d.tiles[769] = 1;
                ExpectInvalid(() => d.Validate());
                d.tiles[769] = 0;
                d.star2 = d.star1;
                ExpectInvalid(() => d.Validate());
            }
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/Ghost Bubble/Audit campaign")]
#endif
        public static void Run()
        {
            RegressionChecks();
            string dir = Path.GetFullPath("Builds/CampaignAudit");
            Directory.CreateDirectory(dir);
            using var report = new StreamWriter(Path.Combine(dir, "audit.csv"), false, new UTF8Encoding(false));
            report.WriteLine("level,mode,layout,seed,limit,star1,star2,star3,initialDetached,links,tmxEqualsOriginal,status,moves,banks,swaps,drops,popScore,popStars,firstStatus,strategy");
            int disconnected = 0, total = 0, bridges = 0, wins = 0, runs = 0;
            int stagedWins = 0, stagedRuns = 0;
            var shapes = new System.Collections.Generic.HashSet<string>();
            for (int id = 1; id <= 150; id++)
            {
                var raw = Load(id);
                int detached = raw.Detached();
                if (detached > 0) disconnected++;
                total += detached;
                var linked = Load(id);
                bool staged = id > 99;
                int count = staged ? 0 : linked.Link(id, Resources + "/LegacyLinks.txt");
                bridges += count;
                ApplyVillage(id, linked);
                linked.Validate();
                string shape = string.Concat(linked.tiles.Select(t => t == 0 ? "." : "x"));
                if (!shapes.Add(shape) && staged) throw new InvalidDataException($"Duplicate candidate silhouette {id}.");
                string xml = linked.Export();
                if (Draft.Parse(xml).Export() != xml) throw new InvalidDataException("Roundtrip failed.");
                string tmx = $"{Resources}/Levels/{id}.tmx";
                string archived = File.Exists(tmx) ? Draft.Parse(File.ReadAllText(tmx)).tiles.SequenceEqual(raw.tiles).ToString() : "";
                foreach (int seed in new[] {1729, 42, 2026})
                {
                    if (count > 0) Check(raw, "original", seed);
                    Check(linked, staged ? "candidate" : "effective", seed);
                }

                void Check(Draft d, string kind, int seed)
                {
                    bool effective = kind != "original";
                    var solver = new CampaignSolver(d, seed, effective);
                    while (solver.Step()) { }
                    string first = solver.Status;
                    int strategy = 0;
                    for (int attempt = 1; !solver.Won && attempt <= 32; attempt++)
                    {
                        var candidate = new CampaignSolver(d, seed, effective, attempt);
                        while (candidate.Step()) { }
                        if (candidate.Won || candidate.Score > solver.Score)
                        {
                            strategy = attempt;
                            solver = candidate;
                        }
                    }
                    string replay = Path.Combine(dir, $"{id:D3}-{kind}-{seed}.csv");
                    File.WriteAllLines(replay, solver.Trace);
                    var check = new CampaignSolver(d, seed, effective);
                    check.Verify(File.ReadLines(replay));
                    if (check.Status != solver.Status || check.Board.Fingerprint() != solver.Board.Fingerprint())
                        throw new InvalidDataException("Replay mismatch.");
                    if (staged)
                    {
                        stagedRuns++;
                        if (solver.Won) stagedWins++;
                    }
                    else if (effective)
                    {
                        runs++;
                        if (solver.Won) wins++;
                    }
                    report.WriteLine($"{id},{d.mode},{kind},{seed},{d.moves},{d.star1},{d.star2},{d.star3},{detached},{count},{archived},{solver.Status},{solver.Moves},{solver.Banks},{solver.Swaps},{solver.Drops},{solver.Score},{solver.Stars},{first},{strategy}");
                    report.Flush();
                }
            }
            if (disconnected != 25 || total != 1430 || bridges != 201) throw new InvalidDataException("Unexpected link baseline.");
            string note = $"Campaign solver audit {wins}/{runs} effective model wins. {stagedWins}/{stagedRuns} candidate wins. {disconnected} legacy layouts, {total} disconnected tiles, {bridges} links. Every trace replayed.";
            File.WriteAllText(Path.Combine(dir, "summary.txt"), note);
#if UNITY_EDITOR
            UnityEngine.Debug.Log(note);
#else
            Console.WriteLine(note);
#endif
        }
    }
}
