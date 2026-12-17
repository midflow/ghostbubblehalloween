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
    static bool demoEnabled;
    static int results;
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
        Label(dialog,L("Sample banner here. A full-screen sample can appear every third return from a mode result. No ads during shots.",
            "Banner mẫu tại đây. QC toàn màn hình có thể hiện mỗi ba lần về từ kết quả chế độ. Không hiện khi bắn."),0,25,26,522,Cream,179).textWrappingMode=TMPro.TextWrappingModes.Normal;
        adState=Label(dialog,"",0,-115,25,514,Gold);
        ActionButton(dialog,demoEnabled ? L("Turn off","Tắt QC thử") : L("Enable samples","Bật QC thử"),0,-212,492,()=>{
            demoEnabled=!demoEnabled;
            results=0;
            DemoPanel();
        },true);
        ActionButton(dialog,L("Back","Quay lại"),0,-351,399,Shop);
        if (!demoEnabled) return;
        if (Application.internetReachability==NetworkReachability.NotReachable)
        {
            adState.text=L("Offline","Ngoại tuyến");
            return;
        }
        try
        {
            bannerVisible=true;
            AdCall("shop",true);
            StartCoroutine(BannerStatus(adState));
        }
        catch (Exception) { adState.text=L("Unavailable","Chưa sẵn sàng"); }
    }
    System.Collections.IEnumerator BannerStatus(TMP_Text status)
    {
        status.text=L("Loading…","Đang tải…");
        for (int i=0;i<30 && status && bannerVisible;i++)
        {
            yield return new WaitForSecondsRealtime(.5f);
            if (!status || !bannerVisible) yield break;
            var state=AdRead("bannerState");
            if (state=="ready") { status.text=L("Test banner","Banner mẫu"); yield break; }
            if (state=="failed") break;
        }
        if (status) status.text=L("Unavailable","Chưa sẵn sàng");
    }
    partial void HideBanner()
    {
        if (!bannerVisible && !preparing) return;
        preparing=false;
        bannerVisible=false;
        try { AdCall("shop",false); } catch (Exception) { Debug.LogWarning("Guest banner unavailable"); }
    }
    partial void PrepareResultBreak()
    {
        if (!demoEnabled || (results+1)%3!=0 || watching) return;
        try { preparing=true; AdCall("prepare"); }
        catch (Exception) { HideBanner(); }
    }
    partial void ResultBreak()
    {
        if (!demoEnabled || ++results%3!=0) return;
        try { AdCall("atBreak"); } catch (Exception) { Debug.LogWarning("Guest break unavailable"); }
    }
    void PreviewBreak()
    {
        if (watching || preparing) return;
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
    void Watch(TMP_Text status,Action refresh) => StartVideo(status,refresh,false);
    void StartVideo(TMP_Text status,Action refresh,bool preview)
    {
        if (watching) return;
        if (Application.internetReachability==NetworkReachability.NotReachable)
        {
            status.text=L("Offline • No video","Ngoại tuyến • Không có video");
            return;
        }
        HideBanner();
        var owner=Progress.Current;
        string id=Guid.NewGuid().ToString("N");
        try { AdCall("video",id); }
        catch (Exception) { status.text=L("Video unavailable","Video chưa sẵn sàng"); return; }
        request=id;
        watching=true;
        status.text=L("Loading test video…","Đang tải video mẫu…");
        StartCoroutine(AwaitVideo(id,owner,status,refresh,preview));
    }
    void CancelRequest()
    {
        if (request==null) return;
        try { AdCall("cancel",request); } catch (Exception) { Debug.LogWarning("Guest video unavailable"); }
        request=null;
        watching=false;
    }
    void OnDestroy() { HideBanner(); CancelRequest(); }
    System.Collections.IEnumerator AwaitVideo(string id,Profile profile,TMP_Text status,Action refresh,bool preview)
    {
        string state="";
        for (int i=0;i<450 && status;i++)
        {
            yield return new WaitForSecondsRealtime(.2f);
            try { state=AdRead("outcome"); } catch (Exception) { break; }
            if (state.StartsWith(id+":",StringComparison.Ordinal)) break;
        }
        CancelRequest();
        if (!status || !ReferenceEquals(profile,Progress.Current)) yield break;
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
        if (state!=id+":earned")
        {
            status.text=L("No reward • Video incomplete","Chưa nhận vé • Video chưa xong");
            yield break;
        }
        // Only the sample SDK's earned callback can reach the QA journal.
        // Do not treat this local check as production verification.
        if (Progress.CreditVerifiedVideo(profile.owner,id)==PaymentState.Granted) refresh();
        else status.text=L("Ticket not saved","Chưa lưu được vé");
    }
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
            if (catalog.Status=="catalog" && catalog.HasPrices) { refresh(); return; }
        }
        catch (Exception) { Debug.LogWarning("Play catalog unavailable"); }
        finally { fetching=false; }
        if (status) status.text=L("Play prices unavailable","Google Play chưa có giá");
    }

    static PlayCatalog catalog;
    static string[] achievements, leaderboards;
    static bool connecting;
    [Preserve]
    internal static void ConfigurePlay(string[] ids,string[] boards,PlayCatalog connected)
    {
        if (ids?.Length!=36 || boards?.Length!=6) throw new ArgumentException("Play mapping");
        achievements=(string[])ids.Clone();
        leaderboards=(string[])boards.Clone();
        catalog=connected;
    }
    partial void PlayOptions(ref Action<TMP_Text> signIn,ref Func<string,string> price,ref string state)
    {
        price=sku=>catalog?.Price(sku);
        if (achievements==null)
        {
            state=L("Guest • Play Games not configured","Khách • Chưa cấu hình Play Games");
            return;
        }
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
            var user=await service.SignIn();
            if (!label) return;
            if (user.result!=ServiceResult.Success)
            {
                label.text=L("Offline • Try again later","Ngoại tuyến • Thử lại sau");
                return;
            }
            var profile=Progress.Current;
            if (profile.owner!=user.account)
            {
                label.text=L("Different profile • Local data kept","Khác hồ sơ • Giữ dữ liệu trên máy");
                return;
            }
            var queue=new PlayPublishing(service,user.account,achievements,leaderboards);
            var status=await queue.Flush(profile,()=>label && ReferenceEquals(profile,Progress.Current));
            if (label) label.text=status==ServiceResult.Success ? L("Synced","Đã đồng bộ") :
                L("Local records retained","Đã giữ kỷ lục trên máy");
        }
        catch (Exception) { if (label) label.text=L("Play unavailable","Play chưa sẵn sàng"); }
        finally { connecting=false; }
    }
}
#endif
