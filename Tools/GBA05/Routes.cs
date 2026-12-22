using System;
using System.IO;
using System.Linq;
using GhostBubble.Campaign;

internal static class Routes
{
    static void Main()
    {
        Directory.CreateDirectory("Builds/G05/routes");
        using var report=new StreamWriter("qa/campaign_150_matrix.csv");
        report.WriteLine("level,chapter,mode,seed,budget,model,moves,remaining,banks,swaps,score,strategy,first,casual,casualMoves");
        for(int id=1;id<=150;id++)
        {
            var board=CampaignAudit.Load(id);
            if(id<=99) board.Link(id,CampaignAudit.Resources+"/LegacyLinks.txt");
            CampaignAudit.ApplyVillage(id,board);
            board.Validate();
            foreach(int seed in new[]{1729,42,2026})
            {
                var first=new CampaignSolver(board,seed);
                while(first.Step()) {}
                var best=first;
                int selected=0;
                for(int i=1;!best.Won && i<=64;i++)
                {
                    var trial=new CampaignSolver(board,seed,true,i);
                    while(trial.Step()) {}
                    if(trial.Won || trial.Score>best.Score) { best=trial; selected=i; }
                }
                var replay=new CampaignSolver(board,seed);
                replay.Verify(best.Trace);
                if(replay.Status!=best.Status || replay.Board.Fingerprint()!=best.Board.Fingerprint())
                    throw new InvalidDataException("Replay mismatch "+id);
                File.WriteAllLines($"Builds/G05/routes/{id}-{seed}.csv",best.Trace);
                // Limited lookahead, occasional aim error. Never change the board or budget.
                var casual=new CampaignSolver(board,seed,true,7);
                var random=new Random(10000*id+seed);
                while(!casual.Won && casual.Moves<board.moves)
                {
                    if(random.Next(4)==0 && casual.Fire(random.Next(-45,46),false)) continue;
                    if(!casual.Step()) break;
                }
                report.WriteLine($"{id},{1+(id-1)/15},{board.mode},{seed},{board.moves},{best.Status},{best.Moves},{board.moves-best.Moves},{best.Banks},{best.Swaps},{best.Score},{selected},{first.Status},{casual.Status},{casual.Moves}");
            }
            report.Flush();
        }
    }
}
