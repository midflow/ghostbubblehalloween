#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.Purchasing;

namespace GhostBubble
{
    // Only the isolated internal checkout variant may initiate orders. Require
    // an account-bound verifier and a durable fulfillment sink.
    public sealed class PlayCatalog
    {
        readonly StoreController store=UnityIAPServices.StoreController(GooglePlay.Name);
        readonly Dictionary<string,string> confirming=new();
        Func<Order,string,string,bool> verified;
        PlayWallet wallet;
        bool catalogLoaded;
        string phase="offline";
        double started;
        bool reviewRequired, deferred;
        static double Now => UnityEngine.Time.realtimeSinceStartupAsDouble;
        public static string DisplayState(string state,bool review,bool waiting,int outstanding,bool unconfirmed,double elapsed)
        {
            if (state is "connecting" or "recovering" or "opening" or "confirming")
            {
                if (elapsed>=60) return "retry reconciliation";
                return state;
            }
            if (review) return "review";
            if (waiting) return "deferred";
            if (outstanding>0 || unconfirmed) return "retry reconciliation";
            return state;
        }
        public string Status
        {
            get => DisplayState(phase,reviewRequired,deferred,confirming.Count,wallet?.NeedsConfirmation==true,Now-started);
            private set
            {
                if (value=="review") reviewRequired=true;
                if (value=="deferred") deferred=true;
                phase=value;
                started=Now;
            }
        }

        public PlayCatalog(Func<Order,string,string,bool> verifier,
            PlayWallet boundWallet)
        {
            // Reconcile pending orders once through OnPurchasesFetched.
            store.ProcessPendingOrdersOnPurchasesFetched(false);
            store.OnStoreConnected+=()=>UnityEngine.Debug.Log("GB_STORE connected=GooglePlay");
            verified=verifier;
            wallet=boundWallet;
            store.OnStoreDisconnected+=_=>{ catalogLoaded=false; confirming.Clear(); Status="disconnected"; };
            store.OnProductsFetchFailed+=failure=>{
                catalogLoaded=false; Status="catalog unavailable";
                UnityEngine.Debug.Log("GB_STORE products=unavailable");
                // Never log raw provider messages, receipts or account data.
                if (failure?.FailedFetchProducts==null) return;
                foreach (var definition in failure.FailedFetchProducts)
                    if (definition!=null && StoreLedger.Known(definition.id))
                        UnityEngine.Debug.Log($"GB_STORE unfetched={definition.id} type={definition.type}");
            };
            store.OnProductsFetched+=products=>{
                catalogLoaded=true; Status="catalog";
                UnityEngine.Debug.Log("GB_STORE catalog=true");
                foreach (var sku in new[]{StoreLedger.Coins,StoreLedger.CoinsLarge,StoreLedger.Ticket,StoreLedger.Tickets})
                    UnityEngine.Debug.Log($"GB_STORE sku={sku} priced={Price(sku)!=null}");
                if (verified!=null && wallet?.Active==true) { Status="recovering"; store.FetchPurchases(); }
            };
            store.OnPurchasesFetchFailed+=_=>Status="reconciliation failed";
            store.OnPurchasesFetched+=orders=>{
                if (wallet?.Active!=true || verified==null) { Status="account unavailable"; return; }
                reviewRequired=false;
                deferred=false;
                Status="catalog";
                bool review=false;
                foreach (var order in orders.ConfirmedOrders)
                {
                    var key=order?.Info?.TransactionID;
                    var items=order?.CartOrdered?.Items();
                    if (items==null || items.Count!=1) { review=true; continue; }
                    var sku=items[0]?.Product?.definition?.id;
                    if (wallet.ReconcileConfirmed(key,sku,items[0]?.Quantity??0,
                        ()=>verified(order,key,sku))==PaymentState.Confirmed)
                        confirming.Remove(key);
                    else review=true;
                }
                foreach (var order in orders.PendingOrders) Pending(order);
                reviewRequired|=review;
                deferred|=orders.DeferredOrders.Count>0;
            };
            store.OnPurchasePending+=Pending;
            store.OnPurchaseDeferred+=_=>Status="deferred";
            store.OnPurchaseFailed+=order=>Status=order.FailureReason is PurchaseFailureReason.UserCancelled
                or PurchaseFailureReason.OrderCancelled ? "cancelled" : "failed";
            store.OnPurchaseConfirmed+=order=>{
                string key=order?.Info?.TransactionID;
                if (string.IsNullOrEmpty(key) || !confirming.TryGetValue(key,out var sku)) return;
                confirming.Remove(key);
                if (!wallet.Active) { Status="account changed"; return; }
                if (order is not ConfirmedOrder) { Status="confirmation failed"; return; }
                var items=order?.CartOrdered?.Items();
                Status=items?.Count==1 && items[0]?.Product?.definition?.id==sku &&
                    wallet.ReconcileConfirmed(key,sku,items[0].Quantity,
                        ()=>verified!=null && verified(order,key,sku))==PaymentState.Confirmed ?
                    "confirmed" : "review";
            };
        }
        public async Task Connect()
        {
            try
            {
                UnityEngine.Debug.Log("GB_STORE default="+UnityIAPServices.GetDefaultStore()+" requested="+GooglePlay.Name);
                if (phase is "connecting" or "recovering" or "opening" or "confirming")
                {
                    if (Now-started<60) return;
                }
                // Forget only volatile callbacks. The durable grant blocks new checkout
                // until Play replays a pending order or supplies a confirmed order.
                confirming.Clear();
                catalogLoaded=false; Status="connecting";
                await store.Connect();
                store.FetchProducts(new List<ProductDefinition>{
                    new(StoreLedger.Coins,ProductType.Consumable),new(StoreLedger.Ticket,ProductType.Consumable),
                    new(StoreLedger.CoinsLarge,ProductType.Consumable),new(StoreLedger.Tickets,ProductType.Consumable)});
            }
            catch (Exception) { Status="offline"; }
        }
        public static string DisplayPrice(string provider,bool available,string price)
            => provider==GooglePlay.Name && available && !string.IsNullOrWhiteSpace(price) ? price : null;

        public bool HasPrices => Price(StoreLedger.Coins)!=null || Price(StoreLedger.CoinsLarge)!=null ||
            Price(StoreLedger.Ticket)!=null || Price(StoreLedger.Tickets)!=null;

        public string Price(string sku)
        {
            if (!catalogLoaded || !StoreLedger.Known(sku)) return null;
            var product=store.GetProductById(sku);
            return product==null ? null : DisplayPrice(product.StoreName,product.availableToPurchase,product.metadata?.localizedPriceString);
        }
#if (GB_INTERNAL_PLAY && GB_TEST_CHECKOUT) || UNITY_EDITOR
        Profile testProfile;
        string player;
        public bool BoundTest => player!=null && wallet?.Active==true;
        public long QuoteRevision => BoundTest ? testProfile.revision : -1;
        public bool RefundReview => BoundTest && testProfile.reviewRefund;
        public static bool ExchangeAllowed(string state) => state is
            "offline" or "catalog" or "confirmed" or "already confirmed" or "cancelled" or "failed" or
            "catalog unavailable" or "disconnected";
        public bool CanExchange(int cost) => BoundTest && ExchangeAllowed(Status) && !testProfile.reviewRefund &&
            !wallet.NeedsConfirmation && cost>0 && testProfile.coins>=cost && testProfile.tickets<int.MaxValue;
        public bool Exchange(int cost,long revision) => CanExchange(cost) && cost==Progress.ContinueCost &&
            wallet.ExchangeTicket(cost,revision);
        public static string FormatBalance(int coins,int tickets,bool vietnamese)
        {
            if (vietnamese) return $"{coins} xu • {tickets} vé";
            string currency=coins==1 ? "coin" : "coins";
            string item=tickets==1 ? "ticket" : "tickets";
            return $"{coins} {currency} • {tickets} {item}";
        }
        public string Balance(bool vietnamese) => BoundTest
            ? FormatBalance(testProfile.coins,testProfile.tickets,vietnamese)
            : vietnamese ? "Đăng nhập Play Games" : "Sign in to Play Games";
        public static bool Matches(string expected,string returned,string token,string key,string sku) =>
            !string.IsNullOrWhiteSpace(expected) && expected==returned &&
            !string.IsNullOrWhiteSpace(token) && token==key && StoreLedger.Known(sku);

        // SDK correlation for a test balance only. Not proof of payment or tester status.
        public void BindTest(string account)
        {
            if (!PlayServices.Bound(account)) return;
            if (player!=null && player!=account) throw new InvalidOperationException("Restart after switching profiles");
            if (player!=null) return;
            using var hash=System.Security.Cryptography.SHA256.Create();
            var id=BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes("gb-test-v3/"+account))).Replace("-","");
            var disk=new ProfileStore(System.IO.Path.Combine(UnityEngine.Application.persistentDataPath,"test-wallet"),id);
            var profile=disk.Load(()=>new Profile {owner=id});
            var sink=new PlayWallet(profile,disk,()=>PlayServices.Bound(account) ? profile : null);
            store.GooglePlayStoreExtendedService.SetObfuscatedAccountId(id);
            player=account;
            wallet=sink;
            testProfile=profile;
            verified=(order,key,sku)=>Matches(id,order.Info.Google?.ObfuscatedAccountId,order.Info.Google?.PurchaseToken,key,sku);
            catalogLoaded=false;
        }
        public bool Busy => Status is "opening" or "confirming" or "recovering" or "connecting";
        public static bool ValidQuote(string shown,string current) =>
            !string.IsNullOrWhiteSpace(shown) && shown==current;
        public bool CanOpen(string sku) => BoundTest && !Busy && !testProfile.reviewRefund && !wallet.NeedsConfirmation && confirming.Count==0 &&
            Status is ("catalog" or "cancelled" or "failed" or "confirmed" or "already confirmed") && Price(sku)!=null;
        public bool OpenTest(string sku,string quoted)
        {
            if (!CanOpen(sku) || !ValidQuote(quoted,Price(sku))) return false;
            Status="opening";
            try { store.PurchaseProduct(sku); return true; }
            catch (Exception) { Status="failed"; return false; }
        }
#endif
        void Pending(PendingOrder order)
        {

            var items=order?.CartOrdered?.Items();
            string key=order?.Info?.TransactionID;
            if (items?.Count!=1 || items[0]?.Quantity!=1 || string.IsNullOrEmpty(key) ||
                verified==null || wallet?.Active!=true) { Status="review"; return; }
            if (confirming.TryGetValue(key,out var inflight))
            {
                if (items[0].Product?.definition?.id!=inflight) Status="review";
                return;
            }
            Status="pending verification";
            var sku=items[0].Product?.definition?.id;
            try
            {
                if (!StoreLedger.Known(sku) || !verified(order,key,sku)) { Status="review"; return; }
                var result=wallet.Write(key,sku,PaymentState.Verified);
                if (result!=PaymentState.Granted || !wallet.Active)
                {
                    Status=result==PaymentState.Confirmed ? "already confirmed" : "review";
                    return;
                }
                Status="confirming";
                confirming.Add(key,sku);
                store.ConfirmPurchase(order);
            }
            catch (Exception) { confirming.Remove(key); Status="retry reconciliation"; }
        }
    }
}
#endif
