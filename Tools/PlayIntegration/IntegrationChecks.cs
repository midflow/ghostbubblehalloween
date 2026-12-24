#if UNITY_EDITOR && UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using GhostBubble;
using UnityEngine;
using Watch=System.Diagnostics.Stopwatch;

public static class IntegrationChecks
{
#if GB_PRODUCTION_COMMERCE
    // Exercise the real Continue fallback in the isolated batch profile only.
    static void PaidFallback(PlayWallet wallet, Profile expected)
    {
        Check(Application.isBatchMode && typeof(PlayCatalog).GetMethod("BindTest")==null,
            "commercial checks require isolated host without sandbox binding");
        var slot=typeof(Progress).GetField("StoreBalance",
            System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        var previous=slot.GetValue(null);
        var local=Progress.Current;
        int coins=local.coins, tickets=local.tickets;
        try
        {
            slot.SetValue(null,new Func<Profile>(()=>wallet.Spendable));
            local.tickets=1;
            Check(ReferenceEquals(Progress.AidWallet,local),"earned ticket first");
            local.coins=local.tickets=0;
            Check(ReferenceEquals(Progress.AidWallet,expected??local),"paid fallback eligibility");
        }
        finally
        {
            slot.SetValue(null,previous);
            local.coins=coins;
            local.tickets=tickets;
        }
    }
#endif
    static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    public static void WalletPresentation()
    {
        Check(PlayCatalog.FormatBalance(70,1,false)=="70 coins • 1 ticket" &&
              PlayCatalog.FormatBalance(1,2,false)=="1 coin • 2 tickets" &&
              PlayCatalog.FormatBalance(500,0,false)=="500 coins • 0 tickets" &&
              PlayCatalog.FormatBalance(70,1,true)=="70 xu • 1 vé","wallet localization");
        Check(!PlayCatalog.ValidQuote(null,null) && !PlayCatalog.ValidQuote(" "," ") &&
              !PlayCatalog.ValidQuote(null,"52.000 đ") && !PlayCatalog.ValidQuote("52.000 đ","53.000 đ") &&
              PlayCatalog.ValidQuote("52.000 đ","52.000 đ"),"price shown must match Play");
        Debug.Log("GB_WALLET_UI localized balances and quote guard passed");
    }

    public static void Run()
    {
        WalletPresentation();
        var walletQuoteProfile=new Profile {coins=30};
        var quote=new AidQuote(walletQuoteProfile,30);
        Check(quote.Matches(walletQuoteProfile,30) && !quote.Matches(walletQuoteProfile,31) &&
              !quote.Matches(new Profile { coins=30 },30),"aid quote identity and cost");
        walletQuoteProfile.tickets=1;
        Check(!quote.Matches(walletQuoteProfile,30),"async ticket must not silently replace coins");
        var ticketQuote=new AidQuote(walletQuoteProfile,30);
        Check(ticketQuote.Matches(walletQuoteProfile,30),"ticket valid");
        walletQuoteProfile.tickets=0;
        Check(!ticketQuote.Matches(walletQuoteProfile,30),"missing ticket cannot substitute coins");
        walletQuoteProfile.pendingRelief=-1;
        Check(!quote.Matches(walletQuoteProfile,30),"pending relief");
        foreach (string phase in new[]{"deferred","review","recovering","confirming","retry reconciliation",
                                       "reconciliation failed","opening","unknown"})
            Check(!PlayCatalog.ExchangeAllowed(phase),"unsafe exchange "+phase);
        Check(PlayCatalog.ExchangeAllowed("confirmed") && PlayCatalog.ExchangeAllowed("catalog"),"settled exchange");
        Debug.Log("GB_AID_CHECK stale currency, wallet identity and unresolved order guards passed");
        Check(PlayLogin.Result(null)==ServiceResult.TimedOut &&
              PlayLogin.Result(GooglePlayGames.BasicApi.SignInStatus.Canceled)==ServiceResult.NotSignedIn &&
              PlayLogin.Result(GooglePlayGames.BasicApi.SignInStatus.InternalError)==ServiceResult.Failed &&
              PlayLogin.Result(GooglePlayGames.BasicApi.SignInStatus.Success)==ServiceResult.Success,
              "Play Games callback failure must not imply offline");
        Debug.Log("GB_LOGIN_CHECKS timeout, incomplete, error and success passed");
        UnityEditor.Purchasing.UnityPurchasingEditor.TargetAndroidStore(UnityEngine.Purchasing.AppStore.GooglePlay);
        Check(File.Exists("Assets/Resources/BillingMode.json"),"missing BillingMode");
        string play=UnityEngine.Purchasing.GooglePlay.Name;
        Check(PlayCatalog.DisplayPrice("FakeStore",true,"$0.01")==null &&
              PlayCatalog.DisplayPrice(null,true,"$0.01")==null &&
              PlayCatalog.DisplayPrice(play,false,"$0.01")==null &&
              PlayCatalog.DisplayPrice(play,true,"  ")==null &&
              PlayCatalog.DisplayPrice(play,true,"12.000 ₫")=="12.000 ₫","Play price provenance");
        Debug.Log("GB_PRICE_CHECKS provider, availability and localized price passed");
        Check(PlayCatalog.Matches("A","A","tok","tok",StoreLedger.Ticket) &&
              !PlayCatalog.Matches("A","B","tok","tok",StoreLedger.Ticket) &&
              !PlayCatalog.Matches("A","A","tok","other",StoreLedger.Ticket) &&
              !PlayCatalog.Matches("A","A","","",StoreLedger.Ticket) &&
              !PlayCatalog.Matches("A","A","tok","tok","unknown"),"sandbox order correlation");
        Debug.Log("GB_TEST_WALLET correlation passed");
        var budget=new AdPolicy();
        for (int i=0;i<8;i++)
            Check(!budget.CountWin(false,false,5,false,0) && !budget.CountWin(true,true,5,false,0) &&
                  !budget.CountWin(true,false,2,false,0) && !budget.CountWin(true,false,5,true,0),"ad exclusions");
        for (int i=1;i<=4;i++) Check(budget.CountWin(true,false,3,false,0)==(i==4),"ad frequency");
        budget.Reserve(0);
        for (int i=0;i<6;i++) Check(!budget.CountWin(true,false,3,false,119),"ad cooldown");
        Check(budget.Eligible(120),"cooldown boundary");
        budget.Reserve(120);
        for (int i=0;i<6;i++) Check(!budget.CountWin(true,false,3,false,500),"ad session limit");
        Debug.Log("GB_AD_POLICY exclusions frequency cooldown session cap passed");
        ProgramChecks.Run();
        string root=Path.Combine(Path.GetTempPath(),"GB-Play-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Reports();
            Orders(root);
            TwoWallets(Path.Combine(root,"two-testers"));
            Reconciliation(Path.Combine(root,"history"));
            Daily(Path.Combine(root,"rollover"));
            Bench(Path.Combine(root,"timing"));
        }
        finally { Directory.Delete(root,true); }
        Debug.Log("PLAY_HOST_CHECKS passed offline only");
    }

    static void Reports()
    {
        var fake=new MemoryPlatform { Account="A",Online=false };
        var p=new Profile { owner="A",achievements=(1L<<36)-1,bestScore=1024,survivalScore=65 };
        p.records[(int)ModeGame.Rounded]=49;
        p.modeScores[Profile.Slot(ChallengeMode.Rescue,30)]=100;
        p.modeScores[Profile.Slot(ChallengeMode.Boss,15)]=50;
        p.modeScores[Profile.Slot(ChallengeMode.Precision,1)]=10;
        var keys=Enumerable.Range(0,36).Select(i=>"test-a"+i).ToArray();
        var boards=Enumerable.Range(0,6).Select(i=>"test-b"+i).ToArray();
        try
        {
            new PlayPublishing(fake,"A",keys,Enumerable.Repeat("same",6).ToArray());
            throw new Exception("duplicate resource");
        }
        catch (ArgumentException) { }
        var sync=new PlayPublishing(fake,"A",keys,boards);
        Check(sync.Flush(p,()=>true).Result==ServiceResult.Offline && fake.UnlockCount==0,"offline");
        fake.Online=true;
        fake.Account="B";
        Check(sync.Flush(p,()=>true).Result==ServiceResult.AccountChanged && fake.UnlockCount==0,"account mismatch");
        fake.Account="A";
        Check(sync.Flush(p,()=>fake.UnlockCount<1).Result==ServiceResult.AccountChanged &&
              fake.UnlockCount==1 && fake.Best("A",boards[0])==0,"cancel in flight");
        Check(sync.Flush(p,()=>true).Result==ServiceResult.Success && fake.UnlockCount==36,"retry reports");
        int[] expected={1024,49,100,50,65,10};
        for (int n=0;n<6;n++)
            Check(fake.Best("A",boards[n])==expected[n] && fake.Best("B",boards[n])==0,"board "+n);
        p.survivalScore=100;
        Check(sync.Flush(p,()=>true).Result==ServiceResult.Success && fake.Best("A",boards[4])==100,"higher score");
        Check(sync.Flush(new Profile(),()=>true).Result==ServiceResult.AccountChanged,"guest");
        p.reviewRefund=true;
        p.survivalScore=200;
        Check(sync.Flush(p,()=>true).Result==ServiceResult.Conflict && fake.Best("A",boards[4])==100,"refund review");
        p.reviewRefund=false;
        int calls=0;
        Check(sync.Flush(p,()=>{ if (++calls==2) p.revision++; return true; }).Result==ServiceResult.Conflict &&
              fake.Best("A",boards[4])==100,"stale revision");
        Check(sync.Flush(p,()=>true).Result==ServiceResult.Success && fake.Best("A",boards[4])==200,"fresh snapshot");
        Debug.Log("REPORT_CHECKS memory only 36 achievements 6 boards offline account switch retry score update");
    }

    static void Orders(string dir)
    {
        Check(PlayCatalog.DisplayState("confirming",false,false,1,true,59)=="confirming" &&
              PlayCatalog.DisplayState("confirming",false,false,1,true,60)=="retry reconciliation" &&
              PlayCatalog.DisplayState("confirmed",true,false,0,false,1)=="review" &&
              PlayCatalog.DisplayState("confirmed",false,true,0,false,1)=="deferred" &&
              PlayCatalog.DisplayState("catalog",false,false,0,true,1)=="retry reconciliation","reconciliation precedence");
        Check(PlayCatalog.AfterFetch(true,0,false)=="missing order" &&
              PlayCatalog.AfterFetch(false,0,false)=="catalog" &&
              PlayCatalog.AfterFetch(true,1,false)!="missing order" &&
              PlayCatalog.AfterFetch(true,0,true)!="missing order" &&
              PlayCatalog.DisplayState("missing order",false,false,0,true,1)=="missing order" &&
              PlayCatalog.DisplayState("reconciliation failed",false,false,0,true,1)=="reconciliation failed",
              "distinguish absent, in-flight and offline orders");
        var empty=new UnityEngine.Purchasing.Orders(Array.Empty<UnityEngine.Purchasing.ConfirmedOrder>(),
            Array.Empty<UnityEngine.Purchasing.PendingOrder>(), Array.Empty<UnityEngine.Purchasing.DeferredOrder>());
        var shop=new ProfileStore(dir,"shop");
        var cash=shop.Load(()=>new Profile {owner="shop"});
        var isolated=new PlayWallet(cash,shop,()=>cash);
        Check(!PlayCatalog.VisitOwned(empty,_=>isolated.Write("late",StoreLedger.Coins,PaymentState.Verified)) &&
              cash.coins==0 && cash.revision==0 && !isolated.NeedsConfirmation,"late notification after refund");
        Debug.Log("GB_LATE_ORDER empty Play inventory did not grant");
        Check(isolated.Write("pack",StoreLedger.Coins,PaymentState.Verified)==PaymentState.Granted &&
              isolated.ReconcileConfirmed("pack",StoreLedger.Coins,1,()=>true)==PaymentState.Confirmed,"purchase before exchange");
        var quote=cash.revision;
        Check(!isolated.ExchangeTicket(0,quote) && !isolated.ExchangeTicket(101,quote) &&
              isolated.ExchangeTicket(50,quote) && !isolated.ExchangeTicket(50,quote),"atomic single exchange");
        var reopened=new ProfileStore(dir,"shop").Load(()=>new Profile{owner="shop"});
        Check(reopened.coins==50 && reopened.tickets==1 && reopened.orders.Length==1,"exchange after restart");
        Debug.Log("GB_COMMERCE recovery, stale quote, grant and exchange persistence passed");
        var disk=new ProfileStore(dir,"A");
        var active=disk.Load(()=>new Profile {owner="A"});
        var bound=active;
        var sink=new PlayWallet(active,disk,()=>active);
        string sku=StoreLedger.Coins;
        Check(sink.Write("test",sku,PaymentState.Verified)==PaymentState.Granted && active.coins==100,"grant");
        Check(sink.Spendable==null && sink.NeedsConfirmation && !sink.ExchangeTicket(50,active.revision),"no spending incomplete grant");
#if GB_PRODUCTION_COMMERCE
        PaidFallback(sink,null);
#endif
        active=new Profile {owner="B"};
        Check(sink.ReconcileConfirmed("test",sku,1,()=>true)==PaymentState.Failed &&
              sink.Write("new",sku,PaymentState.Verified)==PaymentState.Failed && active.coins==0,"stale store");
        active=disk.Load(()=>new Profile {owner="A"});
        Check(!sink.Active && !ReferenceEquals(bound,active),"same account new session");
        sink=new PlayWallet(active,disk,()=>active);
        Check(sink.Write("test",sku,PaymentState.Verified)==PaymentState.Granted && active.coins==100,"resume grant");
        Check(sink.ReconcileConfirmed("unrelated",sku,1,()=>true)==PaymentState.Failed &&
              sink.ReconcileConfirmed("test",sku,1,()=>false)==PaymentState.Failed &&
              sink.NeedsConfirmation && active.coins==100,"unmatched grant remains locked");
        Check(sink.ReconcileConfirmed("test",sku,1,()=>true)==PaymentState.Confirmed,"confirm");
        Check(ReferenceEquals(sink.Spendable,active),"confirmed funds available");
#if GB_PRODUCTION_COMMERCE
        PaidFallback(sink,active);
#endif
        active.pendingRelief=-1;
        Check(sink.Spendable==null,"second reservation blocked");
        active.pendingRelief=0;
        active.reviewRefund=true;
        Check(sink.Spendable==null,"refund must block paid aid");
#if GB_PRODUCTION_COMMERCE
        PaidFallback(sink,null);
        Debug.Log("GB_COMMERCIAL_FALLBACK earned first, held, confirmed and refund passed");
#endif
        active.reviewRefund=false;
        Debug.Log("GB_PAID_AID unconfirmed, confirmed, reserved and review guards passed");
        var packs=new PlayWallet(active,disk,()=>active);
        Check(packs.Write("bulk",StoreLedger.CoinsLarge,PaymentState.Verified)==PaymentState.Granted &&
              packs.Write("five",StoreLedger.Tickets,PaymentState.Verified)==PaymentState.Granted,"bulk packs");
        active=disk.Load(()=>new Profile {owner="A"});
        Check(active.coins==600 && active.tickets==5 &&
              new PlayWallet(active,disk,()=>active).Write("five",StoreLedger.Tickets,PaymentState.Verified)==PaymentState.Granted &&
              active.tickets==5,"duplicate after restart");
        var stale=new PlayWallet(active,disk,()=>active);
        var concurrent=new ProfileStore(dir,"A");
        var newer=concurrent.Load(()=>new Profile {owner="A"});
        concurrent.SaveCritical(newer);
        Check(stale.Write("other",sku,PaymentState.Verified)==PaymentState.Failed &&
              active.coins==600 && active.orders.Length==3,"failed disk grant rollback");
        active=disk.Load(()=>new Profile {owner="A"});
        sink=new PlayWallet(active,disk,()=>active);
        Check(sink.Write("test",sku,PaymentState.Refunded)==PaymentState.Failed &&
              sink.ReconcileRevoked("test",sku,1,(a,k,s)=>a=="A" && k=="test" && s==sku)==PaymentState.Refunded,"review");
        active=disk.Load(()=>new Profile {owner="A"});
        Check(active.reviewRefund && active.coins==600 && active.tickets==5 && active.orders.Length==3,"durable review");
        Debug.Log("ORDER_CHECKS simulated only account switch stale callback relaunch duplicate confirm refund stale disk rollback");
    }

    static void TwoWallets(string path)
    {
        Profile active=null;
        PlayWallet Load(string owner)
        {
            var disk=new ProfileStore(path,owner);
            active=disk.Load(()=>new Profile {owner=owner});
            return new PlayWallet(active,disk,()=>active);
        }
        void Buy(PlayWallet sink,string sku)
        {
            string token="simulated-"+sku;
            Check(sink.Write(token,sku,PaymentState.Verified)==PaymentState.Granted,"first grant");
            Check(sink.ReconcileConfirmed(token,sku,1,()=>true)==PaymentState.Confirmed,"confirm after grant");
        }
        var a=Load("tester-A");
        Buy(a,StoreLedger.Coins);
        Buy(a,StoreLedger.Ticket);
        var b=Load("tester-B");
        Check(!a.Active && active.coins==0 && active.tickets==0,"second account empty");
        Check(a.Write("late",StoreLedger.Coins,PaymentState.Verified)==PaymentState.Failed,"late first account");
        Buy(b,StoreLedger.CoinsLarge);
        Buy(b,StoreLedger.Tickets);
        foreach (bool first in new[]{true,false,true})
        {
            var wallet=Load(first ? "tester-A" : "tester-B");
            var sku=first ? StoreLedger.Coins : StoreLedger.Tickets;
            Check(wallet.Write("simulated-"+sku,sku,PaymentState.Verified)==PaymentState.Confirmed &&
                  active.coins==(first ? 100 : 500) && active.tickets==(first ? 1 : 5) &&
                  active.orders.Length==2,"isolated balances after replay");
        }
        Debug.Log("ORDER_CHECKS simulated two wallets A=100/1 B=500/5 A-B-A restart replay passed");
    }

    static void Reconciliation(string path)
    {
        var disk=new ProfileStore(path,"A");
        Profile Load() => disk.Load(()=>new Profile {owner="A"});
        var p=Load();
        var wallet=new PlayWallet(p,disk,()=>p);
        string sku=StoreLedger.Ticket;
        Check(wallet.ReconcileConfirmed("history",sku,1,()=>true)==PaymentState.Failed &&
              p.tickets==0,"no consumable restoration");
        Check(wallet.Write("history",sku,PaymentState.Verified)==PaymentState.Granted,"durable ticket");
        p=Load();
        wallet=new PlayWallet(p,disk,()=>p);
        Check(wallet.Write("history",sku,PaymentState.Confirmed)==PaymentState.Failed &&
              wallet.NeedsConfirmation,"direct confirmation must not bypass account validation");
        var original=p;
        Check(wallet.ReconcileConfirmed("history",sku,2,()=>true)==PaymentState.Failed &&
              wallet.ReconcileConfirmed("history",StoreLedger.Coins,1,()=>true)==PaymentState.Failed &&
              wallet.ReconcileConfirmed("history",sku,1,()=>false)==PaymentState.Failed &&
              wallet.ReconcileConfirmed("history",sku,1,()=>throw new IOException())==PaymentState.Failed &&
              wallet.ReconcileConfirmed("history",sku,1,()=>{p=new Profile {owner="B"};return true;})==PaymentState.Failed &&
              original.orders.Single().state==PaymentState.Granted,"rejected history");
        p=Load();
        wallet=new PlayWallet(p,disk,()=>p);
        for(int i=0;i<2;i++)
            Check(wallet.ReconcileConfirmed("history",sku,1,()=>true)==PaymentState.Confirmed,"recover missed confirmation");
        p=Load();
        Check(p.tickets==1 && p.orders.Single().state==PaymentState.Confirmed,"one grant after relaunch");
        wallet=new PlayWallet(p,disk,()=>p);
        bool Authority(string account,string token,string item) =>
            account=="A" && item==sku && (token=="history" || token=="early");
        Check(wallet.ReconcileRevoked("unknown",sku,1,Authority)==PaymentState.Failed &&
              wallet.ReconcileRevoked("history",sku,2,Authority)==PaymentState.Failed &&
              wallet.ReconcileRevoked("history",sku,1,(a,k,s)=>throw new IOException())==PaymentState.Failed &&
              wallet.ReconcileRevoked("history",sku,1,(a,k,s)=>{p=new Profile {owner="B"};return true;})==PaymentState.Failed,
              "no unverified or stale revocation");
        p=Load();
        wallet=new PlayWallet(p,disk,()=>p);
        Check(!p.reviewRefund && wallet.ReconcileRevoked("early",sku,1,Authority)==PaymentState.Refunded &&
              wallet.Write("early",sku,PaymentState.Verified)==PaymentState.Refunded && !p.reviewRefund,
              "void before pending delivery");
        Check(wallet.ReconcileRevoked("history",sku,1,Authority)==PaymentState.Refunded,"confirmed void");
        long revision=p.revision;
        Check(wallet.ReconcileRevoked("history",sku,1,Authority)==PaymentState.Refunded && p.revision==revision,
              "replayed void");
        p=Load();
        Check(p.reviewRefund && p.tickets==1 && p.orders.Length==2 && p.orders.All(x=>x.state==PaymentState.Refunded),
              "no duplicate or blind debit after restart");
        wallet=new PlayWallet(p,disk,()=>p);
        Check(wallet.Write("held",sku,PaymentState.Verified)==PaymentState.Failed && p.tickets==1,
            "freeze additional grants while refund is unresolved");
        Debug.Log("GB_CONFIRM_GUARD callback verification and refund hold passed");
        Debug.Log("GB_VOID_CHECK simulated verified void ordering, replay, stale account and restart passed");
        Debug.Log("ORDER_CHECKS simulated confirmed history missing grant duplicate verifier failure quantity SKU account switch restart");
    }

    static void Daily(string path)
    {
        var config=new Economy();
        var disk=new ProfileStore(path,"guest");
        var p=disk.Load(()=>new Profile());
        const int today=20800;
        int level=p.Challenge(today,99);
        Check(p.Claim(today,config),"initial claim");
        p.Record(level,500,1,0,today,99,config,true);
        disk.SaveCritical(p);
        int balance=p.coins;
        p=disk.Load(()=>new Profile());
        Check(!p.Claim(today,config) && !p.Claim(today-1,config) &&
              p.Challenge(today,99)==level,"challenge must not move");
        p.Record(level,500,1,0,today,99,config,true);
        Check(p.coins==balance && p.challengeWins==1,"replayed challenge");
        Check(p.Claim(today+1,config),"new day");
        int next=p.Challenge(today+1,99);
        disk.SaveCritical(p);
        p=disk.Load(()=>new Profile());
        Check(!p.Claim(today+1,config) && p.coins==balance+config.dailyCoins &&
              p.Challenge(today+1,99)==next && next<=2,"rollover restart");
        Debug.Log("DAILY_CHECKS UTC rollover, rollback, claim and challenge replay on disk");
    }

    static void Bench(string path)
    {
        var disk=new ProfileStore(path,"guest");
        var p=disk.Load(()=>new Profile());
        p.session=new Checkpoint { level=1,shots=10,cells=new int[330] };
        for (int i=0;i<330;i++) p.session.cells[i]=i%6;
        disk.SaveCritical(p);
        foreach (var job in new[]{"load","checkpoint","critical"})
        {
            var ms=new double[100];
            var timer=new Watch();
            for (int n=-5;n<ms.Length;n++)
            {
                timer.Restart();
                if (job=="load") p=disk.Load(()=>throw new Exception("lost profile"));
                else if (job=="critical") disk.SaveCritical(p);
                else disk.Save(p);
                timer.Stop();
                if (n>=0) ms[n]=timer.Elapsed.TotalMilliseconds;
            }
            Array.Sort(ms);
            Debug.Log(FormattableString.Invariant($"PROFILE_IO editor job={job} bytes={ProfileStore.Encode(p).Length} n=100 p50_ms={ms[49]:F3} p95_ms={ms[94]:F3} max_ms={ms[99]:F3}"));
        }
    }
}
#endif
