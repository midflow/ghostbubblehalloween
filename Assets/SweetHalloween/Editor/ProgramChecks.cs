public static class ProgramChecks
{
    public static void Run()
    {
        CoreChecks.Run();
        VillageImport.Check();
        foreach (var sample in new[] { (1220,2712,720,720,1601), (1220,2712,900,900,2001),
            (1220,2712,0,1220,2712), (720,1600,900,720,1600), (1600,720,720,1600,720) })
            if (VillageScreen.ProbeSize(sample.Item1,sample.Item2,sample.Item3) !=
                new UnityEngine.Vector2Int(sample.Item4,sample.Item5))
                throw new System.Exception("QA render dimensions");
        FireballCheck.Run();
        SpecialChecks.Run();
        ProgressChecks.Run();
        GhostBubble.Campaign.CampaignAudit.Run();
        UnityEngine.Debug.Log("PROGRAM_CHECKS passed");
    }
}
