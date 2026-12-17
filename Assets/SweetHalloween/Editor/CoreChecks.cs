using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal static class CoreChecks
{
    static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    public static void Run()
    {
        var firstGrid=new BoardEngine(71);
        var secondGrid=new BoardEngine(71);
        firstGrid.SetShifted(true);
        Check(firstGrid.Place(0,1) && secondGrid[0]==0 && !secondGrid.Shifted &&
              firstGrid.Neighbors(0).Contains(12) && !secondGrid.Neighbors(0).Contains(12),"shared topology leaked board state");
        Check(creatorBall.ScrollLimit(-.2f,-3f)==0f && creatorBall.ScrollLimit(0f,-.5f)==0f,
            "rail at stop must not drift");
        Check(creatorBall.ScrollLimit(-.2f,1f)==1f && creatorBall.ScrollLimit(3f,-1f)==1f,
            "upward and short scrolls");
        Check(Mathf.Abs(14.9629f-9.28f*creatorBall.ScrollLimit(14.9629f-6.28f,-9.28f)-6.2769f)<.0001f,
            "41 legacy settled rail");
        Check(Mathf.Abs(15.5429f-12.18f*creatorBall.ScrollLimit(15.5429f-6.28f,-12.18f)-6.1254f)<.0001f,
            "32 legacy settled rail");
        var lanes=new[]{0,0,1,1,2,2,2,3,3,4,4};
        for(int cell=0;cell<781;cell++)
            Check(GameSession.CupLane(cell)==lanes[cell%11],"cup lane order");
        Check(GameSession.DropScore(0,0)==100 && GameSession.DropScore(12,1)==125 &&
              GameSession.DropScore(9,6)==275 && GameSession.DropScore(2,3)==575 &&
              GameSession.DropScore(5,6)==2075 && GameSession.DropScore(16,7)==2075 &&
              GameSession.SpareScore(0)==0 && GameSession.SpareScore(2)==1300,"logical bonuses");
        var group = new List<int>();
        foreach (var hits in new[] { new[]{31,31,30}, new[]{180,180,169,169,169} })
        {
            Check(hits.Aggregate(-1,SpecialEngine.Contact)==hits.Min() &&
                hits.Reverse().Aggregate(-1,SpecialEngine.Contact)==hits.Min() &&
                SpecialEngine.Contact(hits.Min(),-1)==hits.Min(), "same-step special contacts");
        }
        var board = new BoardEngine(70);
        Check(board.Neighbors(0).SequenceEqual(new[] {1, 11}), "corner wrap");
        Check(board.Neighbors(12).OrderBy(x => x).SequenceEqual(new[] {1,2,11,13,23,24}), "odd row");
        for (int i = 0; i < board.Count; i++)
        {
            foreach (int neighbor in board.Neighbors(i))
                Check(board.Neighbors(neighbor).Contains(i), "asymmetric edge");
        }
        Check(!board.Place(-1, 1) && !board.Place(770, 1) && !board.Place(1, 6)
            && !board.Place(0, 99), "invalid data");
        Check(board.Place(0, 1) && !board.Place(0, 2) && board.Place(1, 1), "occupancy");
        board.Match(0, group);
        Check(group.Count == 2, "false positive match");
        board.Place(11, 1);
        board.Match(0, group);
        Check(group.Count == 3 && group.Distinct().Count() == 3 && GameSession.PopScore(group.Count) == 60, "triangle");
        for (int i = 0; i < board.Count; i++) board.Place(i, 1);
        board.Match(400, group);
        Check(group.Distinct().Count() == 770 && group.Count == 770, "large group");

        board = new BoardEngine(3);
        board.Place(0, 2);
        board.Place(11, 20);
        board.Place(22, 12);
        board.Detached(false, group);
        Check(group.Count == 0, "obstacles support links");
        board.Remove(11);
        board.Detached(false, group);
        Check(group.SequenceEqual(new[] {22}), "singleton");
        board.Place(11, 7);
        board.Detached(true, group);
        Check(group.Count == 0 && !board.GhostFree(), "center anchor");
        board.Remove(0);
        board.Remove(22);
        board.Place(22, 20);
        Check(board.GhostFree(), "stone blocks victory");

        foreach (bool won in new[] {true, false})
        {
            var session = new GameSession();
            Check(session.Aim() && session.Launch(1) && !session.Launch(1) && session.Attach() && !session.Attach(), "duplicate shot");
            int order = 0;
            session.Resolve(() => Check(order++ == 0, "match"), () => Check(order++ == 1, "fall"),
                () => { Check(order == 2, "early objective"); return won; }, 0);
            Check(session.Phase == (won ? ShotPhase.Win : ShotPhase.Lose), "last shot");
            session.Rescue();
            Check(session.Aim() != won, "rescue");
        }

        var offline = new GhostBubble.OfflinePlatform();
        Check(offline.SignIn().Result.Item1 == GhostBubble.ServiceResult.Offline &&
            offline.Purchase("test").Result.Item2.Length == 0 &&
            offline.Write("guest", "", new byte[] { 1 }).Result == GhostBubble.ServiceResult.Offline, "offline");
        LevelData.BeginAttempt();
        Check(LevelData.TestSeed.HasValue, "Supply -campaignSeed");
        int first = LevelData.ShotColorIndex(100000);
        LevelData.BeginAttempt();
        for (int n = 0; n < 100; n++) LevelData.BoardColorIndex(5);
        Check(first == LevelData.ShotColorIndex(100000), "random streams coupled");
        for (int level = 1; level <= 99; level++)
        {
            LevelData.LoadDataFromXML(level, 0, 0);
            var budget = LevelData.LimitAmount;
            int firstStar = LevelData.star1;
            Check(LevelData.StarVersion == 0 && (LevelData.star3 == 9000 || LevelData.star3 == 15000), "legacy resume");
            int[] original = (int[])LevelData.map.Clone();
            LevelData.LoadDataFromXML(level, LevelData.CurrentStarVersion, 0);
            Check(original.SequenceEqual(LevelData.map) && LevelData.LayoutVersion == 0, "previous layout");
            LevelData.LoadDataFromXML(level);
            Check(original.SequenceEqual(LevelData.map),"original default");
            LevelData.LoadDataFromXML(level,LevelData.CurrentStarVersion,LevelData.CurrentLayoutVersion);
            bool changed = level is 3 or 4 or 6 or 7 or 8 or 10 or 11 or 14 or 15;
            Check(original.SequenceEqual(LevelData.map) == !changed, $"layout selection {level}");
            if (changed)
            {
                var draft = GhostBubble.Campaign.CampaignAudit.Load(level);
                GhostBubble.Campaign.CampaignAudit.ApplyVillage(level, draft);
                draft.Validate();
                Check(draft.tiles.SequenceEqual(LevelData.map) && draft.colors == LevelData.colors &&
                    draft.star3 == LevelData.star3 && draft.star2 == LevelData.star2, "solver layout");
            }
            Check(LevelData.LimitAmount == budget && LevelData.star1 == firstStar, $"budget or first star {level}");
            int rating = 0;
            foreach (int threshold in new[] { LevelData.star1, LevelData.star2, LevelData.star3 })
            {
                Check(LevelData.Rating(threshold-1) == rating && LevelData.Rating(threshold) == rating+1,
                    $"rating boundary {level}/{threshold}");
                rating++;
            }
            board = new BoardEngine(70);
            for (int i = 0; i < board.Count; i++)
            {
                int tile = LevelData.map[i];
                if (tile == 6) tile = (int)LevelData.colorsDict[LevelData.BoardColorIndex(LevelData.colorsDict.Count)];
                Check(tile == 0 || board.Place(i, tile), $"bad tile {level}/{i}");
            }
            board.Detached(LevelData.mode == ModeGame.Rounded, group);
            Check(group.Count == 0, $"disconnected level {level}");
        }
        Debug.Log("CORE_CHECKS passed hex, match, occupancy, connectivity, score, objectives, session, seed and 99 boards");
    }
}
