#if UNITY_ANDROID
using System;
using GhostBubble;
using TMPro;
using UnityEngine;
using UnityEngine.Scripting;

// Never adopt a guest balance on sign-in. A separate private build must provide
// the validated mapping and account profile before any submission can run.
public sealed partial class VillageScreen
{
#if GB_PRODUCTION_COMMERCE
    static bool demoEnabled=true;
#else
    static bool demoEnabled;
#endif

#if !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void UpdatePrivacyAtLaunch()
    {
        // Refresh consent without blocking play or requesting inventory.
#if GB_PRODUCTION_COMMERCE
        try { AdCall("start"); }
#else
        try { AdCall("launchPrivacy"); }
#endif
        catch (Exception) { Debug.LogWarning("Privacy update unavailable"); }
    }
#endif
    static readonly AdPolicy breaks=new();
    bool checking, eligibleResult;
    bool bannerVisible,watching,fetching,preparing;
    string request;
    TMP_Text adState;

    // QA code is copied only into the SDK host. No ad identifier comes from player data.
    static void AdCall(string method,params object[] args)
    {
        using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity=player.GetStatic<AndroidJavaObject>("currentActivity");
        using var ads=new AndroidJavaClass("com.midflow.qa.GuestAds");
        var all=new object[args.Length+1];
        all[0]=activity;
        args.CopyTo(all,1);
        ads.CallStatic(method,all);
    }
    static string AdRead(string method)
    {
        using var ads=new AndroidJavaClass("com.midflow.qa.GuestAds");
        return ads.CallStatic<string>(method);
    }

    partial void DemoAds(ref Action<TMP_Text,Action> video,ref Action banner)
    {
        video=Watch;
#if GB_PRODUCTION_COMMERCE
        banner=null;
    }
#else
        banner=DemoPanel;
    }
    void DemoPanel()
    {
        Modal(L("Test ads","QC thử"));
        backAction=Shop;
        if (demoEnabled)
        {
            ActionButton(dialog,L("Full screen","Toàn màn"),-130,235,246,PreviewBreak,h:94);
            ActionButton(dialog,L("Video","Video"),130,235,246,()=>StartVideo(adState,null,true),h:94);
            Label(dialog,L("Preview only • No saved reward","Xem thử • Không lưu thưởng"),0,149,23,525,Gold);
        }
        else Picture(dialog,"character_boo_happy",0,210,172);
        if (demoEnabled)
            ActionButton(dialog,L("Banner","Banner"),0,57,285,ShowSampleBanner,h:80);
        else
            Label(dialog,L("Optional test ads. Banners load only when requested.",
                "QC thử tự chọn. Banner chỉ tải khi bạn yêu cầu."),0,55,25,520,Cream,150).textWrappingMode=TMPro.TextWrappingModes.Normal;
        adState=Label(dialog,"",0,-40,23,514,Gold);
        bool options=false;
        try { options=AdRead("privacyState")=="required"; }
        catch(Exception) { adState.text=L("Unavailable","Chưa sẵn sàng"); }
        if (options)
            ActionButton(dialog,L("Privacy options","Quyền riêng tư"),0,-118,396,Privacy,h:74);
        ActionButton(dialog,demoEnabled ? L("Turn off","Tắt QC thử") : L("Enable samples","Bật QC thử"),0,-225,492,()=>{
            if (watching || checking) return;
            demoEnabled=!demoEnabled;
            DemoPanel();
            if (demoEnabled && Application.internetReachability==NetworkReachability.NotReachable)
                adState.text=L("Offline","Ngoại tuyến");
            else if (demoEnabled) StartCoroutine(Consent(adState,DemoPanel,false));
        },true);
        ActionButton(dialog,L("Back","Quay lại"),0,-351,399,Shop);
    }

#endif
    partial void PrivacyChoices(ref Action<TMP_Text> open)
    {
        open=note=>{
            if (watching || checking || preparing) { note.text=L("Busy • Try later","Đang bận • Thử lại sau"); return; }
            if (Application.internetReachability==NetworkReachability.NotReachable)
            {
                note.text=L("Connect to review choices","Cần kết nối mạng để xem tùy chọn");
                return;
            }
            StartCoroutine(ReviewPrivacy(note));
        };
    }
    System.Collections.IEnumerator ReviewPrivacy(TMP_Text note)
    {
        checking=true;
#if !GB_PRODUCTION_COMMERCE
        demoEnabled=false;
#endif
        note.text=L("Checking privacy…","Đang kiểm tra quyền riêng tư…");
        try
        {
            bool started=true;
            try { AdCall("reviewPrivacy"); } catch (Exception) { started=false; }
            for (int i=0;started && note && i<120;i++)
            {
                yield return new WaitForSecondsRealtime(.25f);
                if (!note) yield break;
                string state;
                try { state=AdRead("reviewState"); } catch (Exception) { break; }
                if (state=="waiting") continue;
                if (state=="closed" || state=="none")
                {
                    note.text=state=="closed" ? L("Privacy form closed","Đã đóng tùy chọn") :
                        L("No privacy form required now","Hiện chưa cần biểu mẫu");
                    yield break;
                }
                break;
            }
            if (note) note.text=L("Choices unavailable • Try later","Chưa xem được • Thử lại sau");
        }
        finally { checking=false; }
    }

#if !GB_PRODUCTION_COMMERCE
    void Privacy()
    {
        if (watching || checking) return;
        HideBanner();
        StartCoroutine(Consent(adState,DemoPanel,true));
    }
#endif
    System.Collections.IEnumerator Consent(TMP_Text status,Action ready,bool privacy)
    {
        if (checking || !status) yield break;
        checking=true;
        status.text=L("Checking privacy…","Đang kiểm tra quyền riêng tư…");
        bool started=true;
        try { AdCall(privacy ? "privacy" : "start"); }
        catch (Exception) { started=false; }
        for (int i=0;started && i<120 && status;i++)
        {
            yield return new WaitForSecondsRealtime(.25f);
            if (!status) break;
            string state;
            try { state=AdRead("sdkState"); } catch(Exception) { break; }
            if (state is "permitted" or "ready") { checking=false; ready(); yield break; }
            if (state=="blocked") break;
        }
        checking=false;
        if (status)
        {
#if !GB_PRODUCTION_COMMERCE
            if (privacy || status==adState) { demoEnabled=false; DemoPanel(); status=adState; }
#endif
            status.text=L("Ads unavailable • Try later","Chưa có QC • Thử lại sau");
        }
    }
#if !GB_PRODUCTION_COMMERCE
    int bannerEpoch;
    void ShowSampleBanner()
    {
        if (!demoEnabled || checking || watching || preparing) return;
        if (Application.internetReachability==NetworkReachability.NotReachable)
        {
            adState.text=L("Offline","Ngoại tuyến");
            return;
        }
        try
        {
            // Android can release the native view while this panel remains open.
            if (bannerVisible && (AdRead("bannerState") is "ready" or "loading" ||
                AdRead("sdkState")=="starting")) return;
            bannerVisible=true;
            AdCall("shop",true);
            StartCoroutine(BannerStatus(adState,++bannerEpoch));
        }
        catch (Exception) { HideBanner(); adState.text=L("Unavailable","Chưa sẵn sàng"); }
    }
    System.Collections.IEnumerator BannerStatus(TMP_Text status,int epoch)
    {
        status.text=L("Loading…","Đang tải…");
        for (int i=0;i<30 && status && bannerVisible;i++)
        {
            yield return new WaitForSecondsRealtime(.5f);
            if (!status || !bannerVisible || epoch!=bannerEpoch) yield break;
            string state;
            try { state=AdRead("bannerState"); } catch (Exception) { break; }
            if (state=="ready") { status.text=L("Banner loaded","Đã tải banner"); yield break; }
            if (state=="failed") break;
        }
        if (bannerVisible) HideBanner();
        if (status && !preparing && !watching) status.text=L("Unavailable","Chưa sẵn sàng");
    }
#endif
    partial void HideBanner()
    {
        if (!bannerVisible && !preparing) return;
        preparing=false;
        bannerVisible=false;
        try { AdCall("shop",false); } catch (Exception) { Debug.LogWarning("Guest banner unavailable"); }
    }
    partial void PrepareResultBreak()
    {
        eligibleResult=false;
        if (!demoEnabled || !breaks.CountWin(ChallengeRun.Won && !ChallengeRun.RecordFailed,
            ChallengeRun.Mode==ChallengeMode.Boss,ChallengeRun.StageId,watching || checking || preparing,
            Time.realtimeSinceStartupAsDouble)) return;
        eligibleResult=true;
        try { preparing=true; AdCall("prepare"); }
        catch (Exception) { HideBanner(); }
    }
    partial void ResultBreak()
    {
        double now=Time.realtimeSinceStartupAsDouble;
        if (!demoEnabled || !eligibleResult || !preparing || watching || !breaks.Eligible(now)) return;
        eligibleResult=false;
        try { if (AdRead("breakState")!="ready") { HideBanner(); return; } }
        catch (Exception) { HideBanner(); return; }
        breaks.Reserve(now);
        try { AdCall("atBreak"); } catch (Exception) { Debug.LogWarning("Guest break unavailable"); }
    }
#if !GB_PRODUCTION_COMMERCE
    void PreviewBreak()
    {
        if (watching || preparing || checking) return;
        if (Application.internetReachability==NetworkReachability.NotReachable)
        {
            adState.text=L("Offline","Ngoại tuyến");
            return;
        }
        HideBanner();
        try { preparing=true; AdCall("prepare"); }
        catch (Exception) { HideBanner(); adState.text=L("Unavailable","Chưa sẵn sàng"); return; }
        StartCoroutine(WaitForBreak(adState));
    }

    System.Collections.IEnumerator WaitForBreak(TMP_Text status)
    {
        status.text=L("Loading…","Đang tải…");
        for (int i=0;i<60;i++)
        {
            yield return new WaitForSecondsRealtime(.25f);
            if (!preparing || !status) yield break;
            string state;
            try { state=AdRead("breakState"); } catch (Exception) { break; }
            if (state=="idle") break;
            if (state!="ready") continue;
            try { AdCall("atBreak"); } catch (Exception) { break; }
            preparing=false;
            status.text=L("Preview only","Chỉ xem thử");
            yield break;
        }
        HideBanner();
        if (status) status.text=L("Unavailable","Chưa sẵn sàng");
    }
#endif
    void Watch(TMP_Text status,Action refresh)
    {
        if (Application.internetReachability==NetworkReachability.NotReachable || ChallengeRun.Active || scene!="menu") { StartVideo(status,refresh,false); return; }
        RewardOptions();
    }
    void RewardOptions()
    {
        Modal(L("Video rewards","Quà video"));
        backAction=Shop;
        var note=Label(dialog,L("Choose one reward per video","Chọn một quà cho mỗi video"),0,270,27,548,Gold);
        ActionButton(dialog,L("+1 ticket","+1 vé"),0,146,457,()=>StartVideo(note,Shop,false));
        ActionButton(dialog,"+"+AdPolicy.VideoCoins+L(" coins"," xu"),0,16,457,
            ()=>StartVideo(note,Shop,false,AdPolicy.VideoCoins));
        bool daily=StoreLedger.BonusAvailable(Progress.Current,Progress.Today);
        ActionButton(dialog,daily ? L("Daily +","Mỗi ngày +")+AdPolicy.DailyBonus+L(" coins"," xu") :
            L("Daily bonus claimed","Đã nhận quà ngày"),0,-114,510,
            ()=>StartVideo(note,Shop,false,AdPolicy.DailyBonus,Progress.Today),enabled:daily);
        Label(dialog,L("Tickets work for Continue and special spells.","Vé dùng để chơi tiếp và đổi phép."),0,-222,22,546);
        ActionButton(dialog,L("Back","Quay lại"),0,-344,410,Shop);
    }
    void StartVideo(TMP_Text status,Action refresh,bool preview,int amount=0,int day=0)
    {
        if (watching || checking || preparing || !status) return;
        if (Application.internetReachability==NetworkReachability.NotReachable)
        {
            status.text=L("Offline • No video","Ngoại tuyến • Không có video");
            return;
        }
        HideBanner();
        string sdk;
        try { sdk=AdRead("sdkState"); }
        catch (Exception) { status.text=L("Unavailable","Chưa sẵn sàng"); return; }
        if (sdk is not ("ready" or "permitted"))
        {
            StartCoroutine(Consent(status,()=>StartVideo(status,refresh,preview,amount,day),false));
            return;
        }
        var owner=Progress.Current;
        string id=Guid.NewGuid().ToString("N");

        request=id;
        watching=true;
#if GB_PRODUCTION_COMMERCE
        status.text=L("Loading video…","Đang tải video…");
#else
        status.text=L("Loading test video…","Đang tải video mẫu…");
#endif
        StartCoroutine(LoadVideo(id,owner,status,refresh,preview,amount,day));
    }

    System.Collections.IEnumerator LoadVideo(string id,Profile profile,TMP_Text status,Action refresh,bool preview,int amount,int day)
    {
        // Release unreachable scene resources before the decoder and WebView allocate.
        // Never retarget a request if the modal or profile changed during the sweep.
        VillageArt.ReleaseSceneArt();
        yield return Resources.UnloadUnusedAssets();
        if (request!=id) yield break;
        if (!status || !ReferenceEquals(profile,Progress.Current)) { CancelRequest(); yield break; }
        try { AdCall("video",id); }
        catch (Exception) { CancelRequest(); status.text=L("Video unavailable","Video chưa sẵn sàng"); }
        if (request==id) yield return AwaitVideo(id,profile,status,refresh,preview,amount,day);
    }
    void CancelRequest()
    {
        if (request==null) return;
        try { AdCall("cancel",request); } catch (Exception) { Debug.LogWarning("Guest video unavailable"); }
        request=null;
        watching=false;
    }
    partial void DisconnectServices() { HideBanner(); CancelRequest(); }
    System.Collections.IEnumerator AwaitVideo(string id,Profile profile,TMP_Text status,Action refresh,bool preview,int amount,int day)
    {
        string state="";
        for (int i=0;i<450;i++)
        {
            yield return new WaitForSecondsRealtime(.2f);
            if (request!=id) yield break;
            try { state=AdRead("outcome"); } catch (Exception) { break; }
            if (state.StartsWith(id+":",StringComparison.Ordinal)) break;
        }
        CancelRequest();
        if (!ReferenceEquals(profile,Progress.Current)) yield break;
        PaymentState Grant() => amount==0 ? Progress.CreditVerifiedVideo(profile.owner,id) :
            Progress.CreditVideoCoins(profile.owner,id,amount,day);
        if (!status && !preview && state==id+":earned")
        {
            Grant();
            yield break;
        }
        if (!status) yield break;
        if (state==id+":memory")
        {
            status.text=L("Low memory • Try later","Thiếu bộ nhớ • Thử lại sau");
            yield break;
        }
#if !GB_PRODUCTION_COMMERCE
        if (preview)
        {
            var wallet=new Profile();
            if (state==id+":earned")
            {
                StoreLedger.VerifiedVideo(wallet,wallet.owner,id,_=>true);
                StoreLedger.VerifiedVideo(wallet,wallet.owner,id,_=>true);
            }
            Debug.Log("GB_VIDEO preview=true earned="+(state==id+":earned")+" tickets="+wallet.tickets);
            status.text=wallet.tickets==1 ? L("Preview • 1 test ticket","Xem thử • 1 vé thử") :
                L("Preview • No reward","Xem thử • Không thưởng");
            yield break;
        }
#endif
        if (state!=id+":earned")
        {
            status.text=L("No reward • Video incomplete","Chưa có quà • Video chưa xong");
            yield break;
        }
        // Only a matching earned event can reach the local journal.
        // Do not treat this local check as production verification.
        if (Grant()==PaymentState.Granted)
        {
            Modal(L("Reward saved","Đã lưu phần thưởng"));
            backAction=refresh;
            Picture(dialog,amount==0 ? "score_cup_pumpkin" : "coin_gold",0,180,170);
            Label(dialog,amount==0 ? L("+1 ticket","+1 vé") : "+"+amount+L(" coins"," xu"),0,27,40,520,Gold);
            Label(dialog,L("Coins ","Xu ")+profile.coins+L("   Tickets ","   Vé ")+profile.tickets,0,-62,29,540);
            ActionButton(dialog,ChallengeRun.Active ? L("Review Continue","Xem trợ giúp") : L("Back to shop","Về cửa hàng"),
                0,-217,479,refresh,true);
        }
        else status.text=L("Reward not saved","Chưa lưu được quà");
    }
#if !GB_PRODUCTION_COMMERCE
    partial void FetchPrices(TMP_Text status,Action refresh) => RequestPrices(status,refresh);
    async void RequestPrices(TMP_Text status,Action refresh)
    {
        if (fetching) return;
        if (Application.internetReachability==NetworkReachability.NotReachable)
        {
            status.text=L("Offline • Try again later","Ngoại tuyến • Thử lại sau");
            return;
        }
        fetching=true;
        status.text=L("Checking prices…","Đang tra giá…");
        try
        {
            catalog??=new PlayCatalog(null,null);
            var connect=catalog.Connect();
            for (int i=0;i<75 && status && catalog.Status=="connecting";i++)
                await System.Threading.Tasks.Task.Delay(200);
            if (!status) return;
            if (catalog.HasPrices) { refresh(); return; }
        }
        catch (Exception) { Debug.LogWarning("Play catalog unavailable"); }
        finally { fetching=false; }
        if (status) status.text=L("Play prices unavailable","Google Play chưa có giá");
    }
#endif

#if GB_QA05 || (GB_INTERNAL_PLAY && GB_TEST_CHECKOUT) || UNITY_EDITOR
    void PaintOrderStatus(TMP_Text status,string state)
    {
        status.color=state switch
        {
            "confirmed" or "already confirmed"=>Mint,
            "connecting" or "recovering" or "deferred" or "confirming"=>Gold,
            _=>Cream
        };
        status.text=state switch
            {
                "offline" => L("Tap Check Play prices","Bấm Tra giá Google Play"),
                "catalog" => L("Test card only","Chỉ dùng thẻ thử"),
                "confirmed" => L("Test grant confirmed","Đã xác nhận cấp thử"),
                "opening" => L("Check the test card in Play","Kiểm tra thẻ thử trong Play"),
                "reconciliation failed" => L("Orders unavailable • Check again","Chưa tra được đơn • Tra lại"),
                "disconnected" => L("Disconnected • Check prices again","Mất kết nối • Tra lại giá"),
                "deferred" => L("Awaiting payment • Check again","Đang chờ • Tra lại sau"),
                "confirming" => L("Saved • Confirming with Play","Đã lưu • Đang xác nhận"),
                "connecting" or "recovering" => L("Checking orders…","Đang đối soát…"),
                "cancelled" => L("Cancelled • No grant","Đã hủy • Không cấp quà"),
                "already confirmed" => L("Already credited","Đã cấp trước đó"),
                "review" => L("Order needs review • Do not repurchase","Cần kiểm tra đơn • Đừng mua lại"),
                "order unavailable" => L("No grant • Check Play history","Chưa cấp • Xem lịch sử Play"),
                "missing order" => L("Funds held • Check Play order history","Tạm giữ xu/vé • Xem lịch sử Play"),
                "retry reconciliation" or "confirmation failed" => L("Check orders again • Do not repurchase","Tra lại đơn • Đừng mua lại"),
                _ => L("Play unavailable • Check again","Play chưa sẵn sàng • Tra lại")
            };
    }

#endif
#if !GB_PRODUCTION_COMMERCE && ((GB_INTERNAL_PLAY && GB_TEST_CHECKOUT) || UNITY_EDITOR)
#if UNITY_EDITOR
    void OrderPreview(string state)
    {
        Modal("Google Play QA");
        var status=Label(dialog,"",0,226,25,536);
        PaintOrderStatus(status,state);
        Label(dialog,"UI fixture • No transaction",0,-42,26,532,Gold);
        ActionButton(dialog,L("Back","Quay lại"),0,-271,410,Shop);
    }
#endif
    void TestStore()
    {
        Modal("Google Play QA");
        backAction=Shop;
        catalog??=new PlayCatalog(null,null);
        if (!catalog.BoundTest)
        {
            var help=Label(dialog,L("Sign in for an isolated test wallet","Đăng nhập để dùng ví thử riêng"),0,162,26,546);
            ActionButton(dialog,"Google Play Games",0,30,510,()=>ConnectPlay(help));
            ActionButton(dialog,L("Open test wallet","Mở ví thử"),0,-110,500,TestStore);
        }
        else
        {
            var balance=Label(dialog,"",0,300,26,532,Gold);
            var status=Label(dialog,"",0,226,25,536);
            int cost=Progress.ContinueCost;
            long revision=catalog.QuoteRevision;
            var ids=new[]{StoreLedger.Coins,StoreLedger.CoinsLarge,StoreLedger.Ticket,StoreLedger.Tickets};
            var names=new[]{L("100 coins","100 xu"),L("500 coins","500 xu"),L("1 ticket","1 vé"),L("5 tickets","5 vé")};
            var quotes=new string[ids.Length];
            var buyButtons=new UnityEngine.UI.Button[ids.Length];
            for(int i=0;i<ids.Length;i++)
            {
                string sku=ids[i],name=names[i],price=catalog.Price(sku);
                quotes[i]=price;
                buyButtons[i]=ActionButton(dialog,name+" • "+(price??"—"),0,145-i*83,498,
                    ()=>TestWarning(sku,name,price),h:76,enabled:price!=null && catalog.CanOpen(sku));
            }
            var exchange=ActionButton(dialog,cost+L(" coins → 1 test ticket"," xu → 1 vé thử"),0,-188,498,()=>{
                if (!catalog.Exchange(cost,revision))
                {
                    status.text=L("Reopen wallet to refresh","Mở lại ví để cập nhật");
                    return;
                }
                TestStore();
            },h:76,enabled:catalog.CanExchange(cost));
            if (!catalog.HasPrices && !catalog.Busy && !fetching && catalog.ColdStart)
            {
                FetchPrices(status,TestStore);
            }
            var checkPrices=ActionButton(dialog,L("Check Play prices","Tra giá Google Play"),0,-275,498,()=>{
                if (!catalog.Busy && catalog.BoundTest) FetchPrices(status,TestStore);
            },h:84);
            StartCoroutine(TestStatus(balance,status,()=>{
                for(int i=0;i<ids.Length;i++) buyButtons[i].interactable=
                    PlayCatalog.ValidQuote(quotes[i],catalog.Price(ids[i])) && catalog.CanOpen(ids[i]);
                checkPrices.interactable=catalog.BoundTest && !fetching && !catalog.Busy;
                exchange.interactable=catalog.CanExchange(cost);
                revision=catalog.QuoteRevision;
            }));
        }
        ActionButton(dialog,L("Back","Quay lại"),0,-372,420,Shop,h:86);
    }

    System.Collections.IEnumerator TestStatus(TMP_Text balance,TMP_Text status,Action updateButtons)
    {
        var delay=new WaitForSecondsRealtime(.4f);
        while (status && balance)
        {
            updateButtons();
            balance.text="QA • "+catalog.Balance(Vietnamese);
            if (!catalog.BoundTest)
            {
                status.text=L("Profile changed • Restart game","Đổi hồ sơ • Mở lại game");
                yield break;
            }
            if (catalog.RefundReview) status.text=L("Refund under review • Wallet paused","Đang kiểm tra hoàn tiền • Tạm khóa ví");
            else if (!fetching) PaintOrderStatus(status,catalog.Status);
            yield return delay;
        }
    }

    void TestWarning(string sku,string name,string price)
    {
        if (!catalog.CanOpen(sku) || !PlayCatalog.ValidQuote(price,catalog.Price(sku))) { TestStore(); return; }
        Modal("QA test card only");
        backAction=TestStore;
        Label(dialog,name+" • "+price,0,245,30,542,Gold);
        Label(dialog,L("Isolated test wallet. Verify your tester account and Test card in Google Play. Cancel if any real payment method appears.",
            "Ví thử riêng. Kiểm tra tài khoản thử và Thẻ kiểm thử trên Google Play. Hủy nếu thấy phương thức thanh toán thật."),
            0,43,28,510,Cream,290).textWrappingMode=TextWrappingModes.Normal;
        ActionButton(dialog,L("Open Play • Test card","Mở Play • Thẻ thử"),0,-188,510,()=>{
            if (catalog.OpenTest(sku,price)) { TestStore(); return; }
            Modal(L("Checkout stopped","Đã dừng thanh toán"));
            backAction=TestStore;
            Label(dialog,L("Check the current price and order status before trying again.",
                "Kiểm tra giá mới nhất và trạng thái đơn trước khi thử lại."),0,94,29,505,Cream,170)
                .textWrappingMode=TextWrappingModes.Normal;
            ActionButton(dialog,L("Review wallet","Kiểm tra ví"),0,-126,476,TestStore);
        });
        ActionButton(dialog,L("Cancel","Hủy"),0,-322,410,TestStore);
    }
#endif
    static PlayCatalog catalog;
    static string[] achievements, leaderboards;
    static bool connecting;
    [Preserve]
    internal static void ConfigurePlay(string[] ids,string[] boards,PlayCatalog connected)
    {
        PlayPublishing.ValidateMapping(ids,boards);
        achievements=(string[])ids.Clone();
        leaderboards=(string[])boards.Clone();
        catalog=connected;
    }
    partial void PlayOptions(ref Action<TMP_Text> signIn,ref Func<string,string> price,ref string state)
    {
        price=sku=>catalog?.Price(sku);
#if GB_PRODUCTION_COMMERCE
        state=GooglePlayGames.PlayGamesPlatform.Instance.IsAuthenticated() ?
            L("Signed in • Saved locally","Đã đăng nhập • Lưu trên máy") : L("Guest • Saved locally","Khách • Lưu trên máy");
#elif GB_INTERNAL_PLAY
        state=L("Test sign-in • Saves stay local","Thử đăng nhập • Lưu trên máy");
#else
        if (achievements==null)
        {
            state=L("Guest • Play Games not configured","Khách • Chưa cấu hình Play Games");
            return;
        }
#endif
        signIn=ConnectPlay;
    }

    async void ConnectPlay(TMP_Text label)
    {
        if (connecting || !label) return;
        connecting=true;
        label.text=L("Connecting…","Đang kết nối…");
        try
        {
            var service=new PlayServices();
            var profile=Progress.Current;
            var user=await service.SignInFromButton();
            if (!label) return;
            if (user.result!=ServiceResult.Success)
            {
                label.text=user.result switch
                {
                    ServiceResult.Offline => L("Offline • Try again later","Ngoại tuyến • Thử lại sau"),
                    ServiceResult.TimedOut => L("Sign-in timed out • Retry","Hết thời gian đăng nhập • Thử lại"),
                    ServiceResult.NotSignedIn => L("Not signed in • Check Play Games profile","Chưa đăng nhập • Kiểm tra hồ sơ Play Games"),
                    ServiceResult.AccountChanged => L("Profile changed • Retry","Hồ sơ đã đổi • Thử lại"),
                    _ => L("Play Games error • Retry","Lỗi Play Games • Thử lại")
                };
                return;
            }
#if GB_INTERNAL_PLAY || GB_PRODUCTION_COMMERCE
#if GB_TEST_CHECKOUT
            catalog??=new PlayCatalog(null,null);
            catalog.BindTest(user.account);
#endif
            label.text=L("Signed in • Local save unchanged","Đã đăng nhập • Giữ dữ liệu trên máy");
#else
            if (!ReferenceEquals(profile,Progress.Current) || profile.owner!=user.account)
            {
                label.text=L("Different profile • Local data kept","Khác hồ sơ • Giữ dữ liệu trên máy");
                return;
            }
            var queue=new PlayPublishing(service,user.account,achievements,leaderboards);
            var status=await queue.Flush(profile,()=>label && ReferenceEquals(profile,Progress.Current));
            if (label) label.text=status==ServiceResult.Success ? L("Synced","Đã đồng bộ") :
                L("Local records retained","Đã giữ kỷ lục trên máy");
#endif
        }
        catch (Exception) { if (label) label.text=L("Play unavailable","Play chưa sẵn sàng"); }
        finally { connecting=false; }
    }
}
#endif
