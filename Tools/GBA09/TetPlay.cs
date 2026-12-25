#if UNITY_ANDROID && (GB_PRODUCTION_COMMERCE || UNITY_EDITOR || (GB_INTERNAL_PLAY && GB_TEST_CHECKOUT))
using GhostBubble;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;

namespace GhostBubble
{
    // Non-consumable Tết grants use their own account-bound receipt journal.
    public sealed partial class PlayCatalog
    {
#if GB_PRODUCTION_COMMERCE
        internal bool SeasonBound => Paid!=null;
        bool SeasonWalletReview => Paid?.reviewRefund==true;
#else
        internal bool SeasonBound => BoundTest;
        bool SeasonWalletReview => RefundReview;
#endif
        const string TetSku=TetEvent.ProposedSku;
        SeasonReceipts receipts;
        string seasonAccount;
        bool fresh,checkingOwnership;
        int requestEpoch=-1;
        bool suspended;
        internal static bool NegativeEntitlement(bool sameAccount,bool currentFetch,EntitlementStatus status) =>
            sameAccount && currentFetch && status==EntitlementStatus.NotEntitled;

        void CheckMissing(Entitlement result)
        {
            if(!checkingOwnership || result?.Product?.definition?.id!=TetSku) return;
            checkingOwnership=false;
            if(!NegativeEntitlement(SeasonBound,requestEpoch==recoveryEpoch,result.Status)) return;
            // A second successful query now reports no entitlement. Suspend cached access,
            // never alter the wallet or chapter progress. A signed restore reverses this.
            if(receipts.Revoke()) suspended=true;
        }
        CrossPlatformValidator validator;
        [Serializable] sealed class Wrapper { public string Payload; }
        [Serializable] sealed class Signed { public string json; }
        [Serializable] sealed class Buyer { public string obfuscatedAccountId; public int quantity; }

        internal static bool MatchesSeason(string expected,string account,string sku,string token,
            string orderToken,int amount,bool purchased) =>
            !string.IsNullOrWhiteSpace(expected) && expected==account && sku==TetSku &&
            !string.IsNullOrWhiteSpace(token) && token==orderToken && amount==1 && purchased;

        bool ValidReceipt(string raw,string token=null)
        {
            if(!SeasonBound || validator==null) return false;
            try
            {
                var all=validator.Validate(raw);
                if(all.Length!=1 || all[0] is not GooglePlayReceipt google ||
                    google.packageName!=Application.identifier) return false;
                var payload=JsonUtility.FromJson<Wrapper>(raw);
                var signed=JsonUtility.FromJson<Signed>(payload.Payload);
                var buyer=JsonUtility.FromJson<Buyer>(signed.json);
                // Google omits quantity for a single item on some Play clients.
                return MatchesSeason(seasonAccount,buyer.obfuscatedAccountId,google.productID,
                    google.purchaseToken,token??google.purchaseToken,buyer.quantity==0?1:buyer.quantity,
                    google.purchaseState==GooglePurchaseState.Purchased);
            }
            catch(Exception) { return false; }
        }

        partial void BindSeason(string accountKey)
        {
            seasonAccount=accountKey;
            fresh=false;
#if GB_PRODUCTION_COMMERCE
            string license=PlayLicense.PublicKey;
            string journal="play-seasons";
#else
            var file=Resources.Load<TextAsset>("SeasonVerification");
            if(!file) return;
            string license=file.text;
            string journal="test-seasons";
#endif
            try
            {
                validator=new CrossPlatformValidator(Convert.FromBase64String(license),Application.identifier);
                string path=Path.Combine(Application.persistentDataPath,journal,accountKey,TetSku+".receipt");
                receipts=new SeasonReceipts(TetEvent.Library,accountKey,TetSku,path,
                    ()=>SeasonBound && seasonAccount==accountKey,raw=>ValidReceipt(raw));
                store.OnCheckEntitlement+=CheckMissing;
                suspended=receipts.Suspended;
                receipts.Restore();
            }
            catch(Exception) { receipts=null; }
        }

        partial void ResetSeasonFetch()
        {
            fresh=false;
            requestEpoch=-1;
        }
        partial void AddSeasonProducts(List<ProductDefinition> products)
        {
            if(receipts!=null && SeasonBound && TetEvent.Installed)
                products.Add(new ProductDefinition(TetSku,ProductType.NonConsumable));
        }

        static bool SeasonOrder(Order order) =>
            order?.CartOrdered?.Items()?.Any(item=>item?.Product?.definition?.id==TetSku)==true;

        internal string TetPrice()
        {
            if(!catalogLoaded || !SeasonBound || receipts==null) return null;
            var product=store.GetProductById(TetSku);
            return product?.definition?.type==ProductType.NonConsumable ?
                DisplayPrice(product.StoreName,product.availableToPurchase,product.metadata?.localizedPriceString) : null;
        }

        partial void SeasonSnapshot(Orders orders)
        {
            fresh=false;
            if(TetPrice()==null || orders.DeferredOrders.Any(SeasonOrder)) return;
            if(orders.PendingOrders.Any(SeasonOrder) || orders.ConfirmedOrders.Any(SeasonOrder)) return;
            // A missing order can also mean a different Play Store account. Don't erase
            // a signed receipt or offer a second purchase on that evidence alone.
            if(TetEvent.Library.Owns(SeasonWorld.Spring))
            {
                Status="review";
                if(!checkingOwnership)
                {
                    checkingOwnership=true;
                    requestEpoch=recoveryEpoch;
                    try { store.CheckEntitlement(store.GetProductById(TetSku)); }
                    catch(Exception) { checkingOwnership=false; }
                }
                return;
            }
            if(suspended) { Status="review"; return; }
            fresh=TetEvent.Library.Reconcile(seasonAccount,Array.Empty<string>());
        }

        bool VerifiedSeason(Order order)
        {
            var items=order?.CartOrdered?.Items();
            var info=order?.Info;
            return SeasonBound && receipts!=null && items?.Count==1 && items[0]?.Quantity==1 &&
                items[0].Product?.definition?.type==ProductType.NonConsumable &&
                info?.Google?.ObfuscatedAccountId==seasonAccount && !string.IsNullOrEmpty(info.TransactionID) &&
                info.Google.PurchaseToken==info.TransactionID && ValidReceipt(info.Receipt,info.TransactionID);
        }

        partial void RouteSeason(Order order,ref bool handled)
        {
            if(!SeasonOrder(order)) return;
            handled=true;
            fresh=false;
            requestEpoch=-1;
            if(!VerifiedSeason(order) || !receipts.Grant(order.Info.Receipt)) { Status="review"; return; }
            suspended=false;
            string key=order.Info.TransactionID;
            if(order is ConfirmedOrder) { confirming.Remove(key); return; }
            if(order is not PendingOrder pending || confirming.ContainsKey(key)) return;
            confirming.Add(key,TetSku);
            Status="confirming";
            try { store.ConfirmPurchase(pending); }
            catch(Exception) { confirming.Remove(key); Status="confirmation failed"; }
        }

        partial void SeasonConfirmation(Order order,ref bool handled)
        {
            var key=order?.Info?.TransactionID;
            if(!SeasonOrder(order) && (key==null || !confirming.TryGetValue(key,out var sku) || sku!=TetSku)) return;
            handled=true;
            if(key!=null) confirming.Remove(key);
            Status=order is ConfirmedOrder && VerifiedSeason(order) && TetEvent.Library.Owns(SeasonWorld.Spring)
                ? "confirmed" : "confirmation failed";
        }

        internal static bool SeasonCheckoutReady(string status,bool fresh,bool reviewing,
            bool walletUnconfirmed,int confirmations)
        {
            if(!fresh || reviewing || confirmations!=0) return false;
            // The seasonal snapshot has independently ruled out a pending, deferred,
            // confirmed or suspended Tết purchase. The consumable ledger stays on hold.
            if(status=="missing order") return walletUnconfirmed;
            return !walletUnconfirmed &&
                status is ("catalog" or "cancelled" or "failed" or "confirmed" or "already confirmed");
        }

        public SeasonLibrary.Offer? TetOffer()
        {
            if(!SeasonBound ||
                !SeasonCheckoutReady(Status,fresh,SeasonWalletReview,wallet.NeedsConfirmation,confirming.Count) ||
                Application.internetReachability==NetworkReachability.NotReachable) return null;
            // Base listing only. Do not substitute a display-only discount for a Play offer.
            return TetEvent.Library.Quote(TetEvent.World,TetSku,TetPrice(),TetSku,false);
        }

        internal static bool RefreshOffer(SeasonLibrary.Offer? shown,SeasonLibrary.Offer? current) =>
            shown.HasValue!=current.HasValue ||
            (shown.HasValue && !TetEvent.Library.StillAvailable(shown.Value,current));

        public bool OpenTet(SeasonLibrary.Offer shown)
        {
            if(!TetEvent.Library.StillAvailable(shown,TetOffer())) return false;
            fresh=false;
            Status="opening";
            try { store.PurchaseProduct(TetSku); return true; }
            catch(Exception) { Status="failed"; return false; }
        }
    }
}

public sealed partial class VillageScreen
{
#if !GB_PRODUCTION_COMMERCE
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static async void RestoreTetAfterLogin()
    {
        if(Application.isBatchMode || !TetEvent.Installed) return;
        for(int n=0;n<24 && Application.isPlaying;n++)
        {
            await System.Threading.Tasks.Task.Delay(500);
            if(!Application.isPlaying || catalog?.SeasonBound==true) return;
            try
            {
                if(!GooglePlayGames.PlayGamesPlatform.Instance.IsAuthenticated()) continue;
                var user=await new PlayServices().SignIn();
                if(!Application.isPlaying || user.result!=ServiceResult.Success) return;
                catalog??=new PlayCatalog(null,null);
                catalog.BindTest(user.account);
                if(!catalog.Busy) await catalog.Connect();
                return;
            }
            catch(Exception) { return; }
        }
    }

#endif

    partial void SeasonShop(ref Action open) => open=()=>TetShop(false);

    async void TetShop(bool restore,bool priceChanged=false)
    {
        Modal("Tết 2027");
        backAction=TetMap;
        Label(dialog,L("Permanent chapter & theme","Chương và chủ đề vĩnh viễn"),0,303,32,580,Gold);
        Label(dialog,L("All 18 stages • No future chapters","18 màn • Không gồm chương sau"),0,236,26,570);
        Label(dialog,FestivalStatus(),0,174,25,560,Mint);
        var note=Label(dialog,L("Sign in via Restore to see the Play price","Chọn Khôi phục để đăng nhập và xem giá Play"),0,69,26,575,Gold,96);
        note.textWrappingMode=TMPro.TextWrappingModes.Normal;
        ActionButton(dialog,L("Back","Quay lại"),0,-396,420,TetMap,h:104);
        var panel=dialog;
        if(restore)
        {
            note.text=L("Checking purchases…","Đang khôi phục…");
            try
            {
#if GB_PRODUCTION_COMMERCE
                await OpenCatalog(true);
                if(!this || !panel || panel!=dialog) return;
#else
                var login=await new PlayServices().SignInFromButton();
                if(!this || !panel || panel!=dialog) return;
                if(login.result==ServiceResult.Success)
                {
                    catalog??=new PlayCatalog(null,null);
                    catalog.BindTest(login.account);
                    await catalog.Connect();
                }
                else note.text=L("Sign in to Play Games to restore","Đăng nhập Play Games để khôi phục");
#endif
            }
            catch(Exception) { note.text=L("Check account and restart","Kiểm tra tài khoản và mở lại game"); }
        }
        if(!this || !panel || panel!=dialog) return;
        var offer=catalog?.TetOffer();
        ActionButton(dialog,L("Restore • Refresh prices","Khôi phục • Tải lại giá"),0,-251,565,()=>TetShop(true),h:104);
        if(offer.HasValue)
            ActionButton(dialog,L("Buy • ","Mua • ")+offer.Value.Price,0,-92,574,()=>ConfirmTet(offer.Value),true);
        var price=catalog?.TetPrice();
        var last=catalog?.Status;
        bool owned=TetEvent.Library.Owns(SeasonWorld.Spring);
        if(catalog!=null && catalog.SeasonBound)
        {
            note.text=last switch {
                "review" or "confirmation failed" or "retry reconciliation" => L("Check order • Do not repurchase","Cần kiểm tra đơn • Không mua lại"),
                "opening" or "recovering" or "connecting" or "confirming" => L("Checking with Play…","Đang kiểm tra với Play…"),
                "deferred" => L("Waiting for payment","Chờ thanh toán"),
                "cancelled" => L("Cancelled • No new purchase","Đã hủy mua"),
                "failed" or "offline" or "disconnected" or "reconciliation failed" => L("Unavailable • Try restore","Chưa sẵn sàng • Thử khôi phục"),
                _ => owned ? L("Owned • Available year-round","Đã sở hữu • Chơi quanh năm") :
                    offer.HasValue ? L("One-time purchase","Mua một lần") :
                    price!=null ? price+" • "+L("Checkout unavailable","Chưa thể thanh toán") : L("Price unavailable","Chưa có giá")
            };
            if(priceChanged && offer.HasValue)
                note.text=L("Offer changed • Check price again","Ưu đãi đã đổi • Vui lòng xem lại giá");
            while(this && panel && panel==dialog)
            {
                await System.Threading.Tasks.Task.Delay(350);
                if(!this || !panel || panel!=dialog) return;
                if(last!=catalog.Status || owned!=TetEvent.Library.Owns(SeasonWorld.Spring) ||
                    !catalog.SeasonBound || price!=catalog.TetPrice() || PlayCatalog.RefreshOffer(offer,catalog.TetOffer()))
                { TetShop(false); return; }
            }
        }
    }

    void ConfirmTet(SeasonLibrary.Offer offer)
    {
        Modal("Google Play");
        backAction=()=>TetShop(false);
        Label(dialog,L("Tết 2027 • Forever","Tết 2027 • Vĩnh viễn"),0,195,32,560,Gold);
        Label(dialog,offer.Price,0,94,36,550);
#if GB_PRODUCTION_COMMERCE
        Label(dialog,L("One-time Google Play purchase","Mua một lần qua Google Play"),0,-12,24,560);
#else
        Label(dialog,L("QA test card only","Chỉ dùng thẻ thử nghiệm"),0,-12,30,560);
#endif
        ActionButton(dialog,L("Continue","Tiếp tục"),0,-159,500,()=>{
            if(!dialog || catalog==null) return;
            bool opened=catalog.OpenTet(offer);
            TetShop(false,!opened);
        },true);
        ActionButton(dialog,L("Cancel","Hủy"),0,-307,500,backAction);
    }
}
#endif
