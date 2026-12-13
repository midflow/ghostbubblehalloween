public static class ProgramChecks
{
    public static void Run()
    {
        CoreChecks.Run();
        VillageImport.Check();
        FireballCheck.Run();
        SpecialChecks.Run();
        ProgressChecks.Run();
        GhostBubble.Campaign.CampaignAudit.Run();
        UnityEngine.Debug.Log("PROGRAM_CHECKS passed");
    }
}
