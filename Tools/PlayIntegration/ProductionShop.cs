#if UNITY_ANDROID && GB_PRODUCTION_COMMERCE
using System;
using System.Collections;
using GhostBubble;
using TMPro;
using UnityEngine;

public sealed partial class VillageScreen
{
    static bool binding;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static async void RestorePurchases()
    {
        // Do not prompt a guest on launch. Reconcile after automatic authentication.
        for (int i=0;i<30 && Application.isPlaying && catalog==null;i++)
        {
            await System.Threading.Tasks.Task.Delay(500);
            if (!Application.isPlaying || catalog!=null || binding) return;
            try
            {
                if (!GooglePlayGames.PlayGamesPlatform.Instance.IsAuthenticated()) continue;
                await OpenCatalog(false);
                return;
            }
            catch (Exception) { return; }
        }
    }

    static async System.Threading.Tasks.Task<bool> OpenCatalog(bool prompt)
    {
        if (binding) return false;
        binding=true;
        try
        {
            var games=new PlayServices();
            var login=await (prompt ? games.SignInFromButton() : games.SignIn());
            if (login.result!=ServiceResult.Success) return false;
            catalog??=new PlayCatalog(null,null);
            catalog.BindPlayer(login.account);
            if (!catalog.Busy) await catalog.Connect();
            return catalog.Paid!=null;
        }
        catch (Exception) { return false; }
        finally { binding=false; }
    }

    void ProductionShop(TMP_Text note)
    {
        ActionButton(dialog,L("Video rewards","Quà video"),-146,-251,278,()=>Watch(note,Shop),h:100);
        ActionButton(dialog,"Google Play",146,-251,278,()=>ShowPacks(true),true,100);
        ActionButton(dialog,L("Ticket guide","Cách dùng vé"),-146,-363,278,TicketGuide,h:100);
        ActionButton(dialog,L("Back","Quay lại"),146,-363,278,backAction,h:100);
        if (scene=="menu" && !ChallengeRun.Active) StartCoroutine(ShopBanner(dialog));
    }

    IEnumerator ShopBanner(RectTransform panel)
    {
        yield return null;
        if (!panel || panel!=dialog || watching || checking || preparing) yield break;
        var corners=new Vector3[4];
        panel.GetWorldCorners(corners);
        var screen=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,corners[0]);
        // Allow a full 50dp banner and a gap below the last interactive row.
        float margin=(screen.y-Screen.safeArea.yMin)/Screen.height;
        try
        {
            if (margin<.10f || AdRead("sdkState") is not ("ready" or "permitted")) yield break;
            AdCall("shop",true);
            bannerVisible=true;
        }
        catch (Exception) { bannerVisible=false; }
    }

    string OrderText(string state) => state switch {
        "connecting" or "recovering"=>L("Checking Google Play…","Đang đồng bộ Google Play…"),
        "opening" or "confirming" or "pending verification"=>L("Processing order…","Đang xử lý đơn…"),
        "deferred"=>L("Payment pending • No items yet","Chờ thanh toán • Chưa cấp vật phẩm"),
        "order unavailable"=>L("No grant • Check Play history","Chưa cấp • Xem lịch sử Play"),
        "missing order"=>L("Funds held • Check Play order history","Tạm giữ xu/vé • Xem lịch sử Play"),
        "review" or "retry reconciliation" or "confirmation failed"=>L("Order needs review • Refresh first","Cần đối soát • Hãy tải lại"),
        "cancelled"=>L("Purchase cancelled","Đã hủy mua"),
        "failed"=>L("Payment failed","Thanh toán thất bại"),
        "confirmed" or "already confirmed"=>L("Order saved","Đã lưu đơn hàng"),
        "catalog"=>L("Used after earned funds • Local only","Dùng sau quà chơi • Chỉ lưu trên máy"),
        _=>L("Unavailable • Reconnect or refresh","Chưa sẵn sàng • Kết nối lại")
    };

    void ShowPacks(bool refresh)
    {
        Modal("Google Play");
        backAction=Shop;
        var panel=dialog;
        var balance=Label(panel,"",0,302,29,540,Gold);
        var note=Label(panel,"",0,240,23,550);
        string[] ids={StoreLedger.Coins,StoreLedger.CoinsLarge,StoreLedger.Ticket,StoreLedger.Tickets};
        string[] names={L("100 coins","100 xu"),L("500 coins","500 xu"),L("1 ticket","1 vé"),L("5 tickets","5 vé")};
        var rows=new UnityEngine.UI.Button[4];
        var quotes=new string[4];
        for (int i=0;i<4;i++)
        {
            int row=i;
            int y=163-93*i;
            Picture(panel,i<2?"coin_gold":"score_cup_pumpkin",-226,y,69);
            Label(panel,names[i],-100,y,26,170);
            rows[i]=ActionButton(panel,"…",133,y,263,()=>{
                string quote=quotes[row];
                if (catalog==null || !catalog.Buy(ids[row],quote))
                    note.text=L("Price or account changed • Refresh","Giá hoặc tài khoản đã đổi • Tải lại");
                foreach (var b in rows) b.interactable=false;
            },true,87,enabled:false);
        }
        long revision=-1;
        string exchange=Progress.ContinueCost+L(" coins = 1 ticket"," xu = 1 vé");
        var convert=ActionButton(panel,exchange,0,-207,458,()=>{
            if (catalog!=null && catalog.ConvertCoins(revision)) ShowPacks(false);
            else Alert(L("Balance changed • Refresh","Số dư đã đổi • Tải lại"));
        },h:88,enabled:false);
        Label(panel,L("Changing devices or deleting data can lose purchased items.",
            "Đổi máy hoặc xóa dữ liệu có thể làm mất vật phẩm đã mua."),0,-290,22,550,Cream,66).textWrappingMode=TextWrappingModes.Normal;
        ActionButton(panel,L("Refresh","Tải lại"),-146,-382,276,()=>ShowPacks(true),h:96);
        ActionButton(panel,L("Back","Quay lại"),146,-382,276,Shop,h:96);
        IEnumerator Observe()
        {
            while (panel && panel==dialog)
            {
                var paid=catalog?.Paid;
                revision=paid?.revision??-1;
                convert.interactable=!binding && catalog?.CanConvert==true;
                balance.text=paid==null ? L("Sign in to Play Games","Đăng nhập Play Games") :
                    paid.coins+L(" coins • "," xu • ")+paid.tickets+L(" tickets"," vé");
                note.text=paid?.reviewRefund==true ? L("Refund review • Wallet paused","Kiểm tra hoàn tiền • Tạm khóa ví") :
                    binding ? OrderText("connecting") : paid==null ?
                    L("Refresh to sign in • Restart to switch","Tải lại để đăng nhập • Mở lại để đổi hồ sơ") : OrderText(catalog.Status);
                for (int i=0;i<4;i++)
                {
                    quotes[i]=paid==null ? null : catalog.Price(ids[i]);
                    Caption(rows[i].transform).text=quotes[i]??"—";
                    rows[i].interactable=!binding && paid!=null && catalog.CanBuy(ids[i]);
                }
                yield return new WaitForSecondsRealtime(.35f);
            }
        }
        if (refresh && !binding && catalog?.Busy!=true)
            _=OpenCatalog(true);
        StartCoroutine(Observe());
    }
}
#endif
