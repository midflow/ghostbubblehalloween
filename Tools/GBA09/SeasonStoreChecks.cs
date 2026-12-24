#if UNITY_EDITOR && UNITY_ANDROID
using System;
using System.IO;
using GhostBubble;
using UnityEngine;
using UnityEngine.Purchasing;

public static class SeasonStoreChecks
{
    static void Require(bool ok,string id)
    {
        if(!ok) throw new InvalidOperationException(id);
    }

    public static void Run()
    {
        Require(!TetEvent.Preview && !TetEvent.RescuePreview(7) && !TetEvent.RescuePreview(13),"no Guest shortcut");
        SeasonLibrary.Offer? sample=default(SeasonLibrary.Offer);
        Require(PlayCatalog.RefreshOffer(null,sample) && PlayCatalog.RefreshOffer(sample,null) &&
            !PlayCatalog.RefreshOffer(null,null),"late or withdrawn Play price");
        Require(PlayCatalog.SeasonCheckoutReady("missing order",true,false,true,0) &&
            !PlayCatalog.SeasonCheckoutReady("missing order",false,false,true,0) &&
            !PlayCatalog.SeasonCheckoutReady("missing order",true,true,true,0) &&
            !PlayCatalog.SeasonCheckoutReady("missing order",true,false,true,1) &&
            !PlayCatalog.SeasonCheckoutReady("review",true,false,true,0) &&
            !PlayCatalog.SeasonCheckoutReady("order unavailable",true,false,false,0) &&
            !PlayCatalog.SeasonCheckoutReady("deferred",true,false,false,0),"separate seasonal offer from consumable hold");
        const string sku=TetEvent.ProposedSku;
        const string chapter=SeasonWorld.Spring;
        Require(!StoreLedger.Known(sku),"must not enter the consumable ledger");
        Require(PlayCatalog.MatchesSeason("a","a",sku,"token","token",1,true) &&
            !PlayCatalog.MatchesSeason("a","b",sku,"token","token",1,true) &&
            !PlayCatalog.MatchesSeason("a","a",StoreLedger.Ticket,"token","token",1,true) &&
            !PlayCatalog.MatchesSeason("a","a",sku,"token","other",1,true) &&
            !PlayCatalog.MatchesSeason("a","a",sku,"token","token",1,false) &&
            !PlayCatalog.MatchesSeason("a","a",sku,"token","token",2,true),"identity");
        Require(PlayCatalog.NegativeEntitlement(true,true,EntitlementStatus.NotEntitled) &&
            !PlayCatalog.NegativeEntitlement(true,true,EntitlementStatus.Unknown) &&
            !PlayCatalog.NegativeEntitlement(false,true,EntitlementStatus.NotEntitled) &&
            !PlayCatalog.NegativeEntitlement(true,false,EntitlementStatus.NotEntitled),"offline is not revoked");
        string root=Path.Combine(Path.GetTempPath(),"GBA09-"+Guid.NewGuid().ToString("N"));
        string file=Path.Combine(root,"simulated.receipt");
        bool same=true;
        SeasonLibrary library=new();
        SeasonReceipts Bind(string f)
        {
            library=new SeasonLibrary();
            library.Register(sku,chapter);
            return new SeasonReceipts(library,"a",sku,f,()=>same,x=>x=="simulated-valid");
        }
        try
        {
            var local=Bind(file);
            Require(!local.Restore() && !local.Grant("invalid") && !library.Owns(chapter),"cold");
            Require(local.Grant("simulated-valid") && local.Grant("simulated-valid") &&
                library.Owns(chapter) && !library.CanOffer(sku),"repeated callback");
            same=false;
            Require(!local.Grant("simulated-valid") && !library.Owns(chapter) && !local.Revoke(),"switch");
            same=true;
            local=Bind(file);
            Require(local.Restore() && library.Owns(chapter),"cold restore");
            Require(local.Revoke() && !library.Owns(chapter) && local.Suspended,"revoked");
            local=Bind(file);
            Require(!local.Restore() && local.Suspended && local.Grant("simulated-valid"),"recovered");
            File.WriteAllText(file,"corrupt");
            Require(!Bind(file).Restore() && !library.Owns(chapter),"corruption");
            Require(!Bind(Path.Combine(file,"invalid")).Grant("simulated-valid") && !library.Owns(chapter),"write failure");
        }
        finally { if(Directory.Exists(root)) Directory.Delete(root,true); }
        Debug.Log("TET_STORE_CHECKS passed offline simulated only");
    }
}
#endif
