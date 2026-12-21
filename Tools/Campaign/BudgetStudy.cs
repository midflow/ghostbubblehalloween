// Standalone analysis of difficult levels. Never changes the canonical audit or runtime content.
using System;
using System.IO;
using System.Linq;
using GhostBubble.Campaign;

internal static class BudgetStudy
{
    public static void Main()
    {
        const string folder = "Builds/BudgetStudy";
        Directory.CreateDirectory(folder);
        using var output = new StreamWriter(Path.Combine(folder, "results.csv"));
        output.WriteLine("id,seed,authored,modelShots,extraShots,strategy,result");
        var levels = File.ReadLines("Builds/CampaignAudit/audit.csv").Skip(1)
            .Select(row => row.Split(',')).Where(f => f[2] == "effective" && f[11] != "MODEL_WIN")
            .Select(f => int.Parse(f[0])).Distinct().OrderBy(x=>x);
        foreach (int id in levels)
        {
            var draft = CampaignAudit.Load(id);
            draft.Link(id, CampaignAudit.Resources + "/LegacyLinks.txt");
            int authored = draft.moves;
            draft.moves = Math.Min(500, authored + 40);
            foreach (int seed in new[] {1729, 42, 2026, 11, 421, 811, 2027, 10007})
            {
                CampaignSolver best = null;
                int chosen = -1;
                for (int strategy = 0; strategy <= 32; strategy++)
                {
                    var trial = new CampaignSolver(draft, seed, true, strategy);
                    while (trial.Step()) { }
                    if (trial.Won && (best == null || trial.Moves < best.Moves))
                    {
                        best = trial;
                        chosen = strategy;
                    }
                }
                if (best == null)
                {
                    output.WriteLine($"{id},{seed},{authored},,,,-");
                    continue;
                }
                var replay = new CampaignSolver(draft, seed);
                replay.Verify(best.Trace);
                if (!replay.Won || replay.Board.Fingerprint() != best.Board.Fingerprint())
                    throw new InvalidDataException("Invalid replay");
                File.WriteAllLines(Path.Combine(folder,$"{id}-{seed}.csv"),best.Trace);
                output.WriteLine($"{id},{seed},{authored},{best.Moves},{Math.Max(0,best.Moves-authored)},{chosen},MODEL_WIN");
            }
            output.Flush();
            Console.WriteLine("Verified budget probes for " + id);
        }
    }
}
