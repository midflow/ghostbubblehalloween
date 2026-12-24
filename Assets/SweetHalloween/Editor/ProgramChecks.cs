using UnityEngine;

public static class ProgramChecks
{
    static void RestartRails()
    {
        var owner=new GameObject("Restart rail test");
        try
        {
            var art=owner.AddComponent<SpriteRenderer>();
            var left=VillageScreen.EnsureRail(owner.transform,art.transform,"LeftBorder");
            var right=VillageScreen.EnsureRail(owner.transform,art.transform,"RightBorder");
            for (int i=0; i<40; i++)
            {
                if (left==right || left!=VillageScreen.EnsureRail(owner.transform,art.transform,"LeftBorder") ||
                    right!=VillageScreen.EnsureRail(owner.transform,art.transform,"RightBorder") ||
                    owner.transform.childCount!=2 || left.sharedMaterial!=art.sharedMaterial)
                    throw new System.Exception("Restart must retain exactly two wall guides");
            }
            Debug.Log("GB_RAIL_CHECK restarts=40 guides=2");
        }
        finally { Object.DestroyImmediate(owner); }
    }

    public static void Run()
    {
        CoreChecks.Run();
        RestartRails();
        VillageImport.Check();
        foreach (var sample in new[] { (1220,2712,720,720,1601), (1220,2712,900,900,2001),
            (1220,2712,0,1220,2712), (720,1600,900,720,1600), (1600,720,720,1600,720) })
            if (VillageScreen.ProbeSize(sample.Item1,sample.Item2,sample.Item3) !=
                new UnityEngine.Vector2Int(sample.Item4,sample.Item5))
                throw new System.Exception("QA render dimensions");
        FireballCheck.Run();
        SpecialChecks.Run();
        ProgressChecks.Run();
        SeasonChecks.Run();
        SealChecks.Run();
        GhostBubble.Campaign.CampaignAudit.Run();
        UnityEngine.Debug.Log("PROGRAM_CHECKS passed");
    }
}
