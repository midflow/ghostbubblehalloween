#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.Purchasing;

namespace GhostBubble
{
    // No PurchaseProduct entry point in QA. Fetch outstanding orders only after
    // an account-bound verifier and a durable fulfillment sink are supplied.
    public sealed class PlayCatalog
    {
        readonly StoreController store=UnityIAPServices.StoreController();
        readonly Dictionary<string,string> confirming=new();
        readonly Func<Order,string,string,bool> verified;
        readonly PlayWallet wallet;
        public string Status {get;private set;}="offline";

        public PlayCatalog(Func<Order,string,string,bool> verifier,
            PlayWallet boundWallet)
        {
            verified=verifier;
            wallet=boundWallet;
            store.OnStoreDisconnected+=_=>{ confirming.Clear(); Status="disconnected"; };
            store.OnProductsFetchFailed+=_=>Status="catalog unavailable";
            store.OnProductsFetched+=_=>{
                Status="catalog";
                if (verified!=null && wallet?.Active==true) store.FetchPurchases();
            };
            store.OnPurchasesFetchFailed+=_=>Status="reconciliation failed";
            store.OnPurchasesFetched+=orders=>{
                if (wallet?.Active!=true || verified==null) { Status="account unavailable"; return; }
                bool review=false;
                foreach (var order in orders.ConfirmedOrders)
                {
                    var key=order.Info?.TransactionID;
                    var items=order.CartOrdered?.Items();
                    if (items==null || items.Count!=1) { review=true; continue; }
                    var sku=items[0]?.Product?.definition?.id;
                    if (wallet.ReconcileConfirmed(key,sku,items[0]?.Quantity??0,
                        ()=>verified(order,key,sku))==PaymentState.Confirmed)
                        confirming.Remove(key);
                    else review=true;
                }
                foreach (var order in orders.PendingOrders) Pending(order);
                if (review) Status="review";
                else if (orders.DeferredOrders.Count>0) Status="deferred";
            };
            store.OnPurchasePending+=Pending;
            store.OnPurchaseDeferred+=_=>Status="deferred";
            store.OnPurchaseFailed+=order=>Status=order.FailureReason is PurchaseFailureReason.UserCancelled
                or PurchaseFailureReason.OrderCancelled ? "cancelled" : "failed";
            store.OnPurchaseConfirmed+=order=>{
                string key=order.Info?.TransactionID;
                if (string.IsNullOrEmpty(key) || !confirming.TryGetValue(key,out var sku)) return;
                confirming.Remove(key);
                if (!wallet.Active) { Status="account changed"; return; }
                if (order is not ConfirmedOrder) { Status="confirmation failed"; return; }
                var items=order.CartOrdered.Items();
                Status=items.Count==1 && items[0].Quantity==1 && items[0].Product.definition.id==sku &&
                    wallet.Write(key,sku,PaymentState.Confirmed)==PaymentState.Confirmed ?
                    "confirmed" : "review";
            };
        }
        public async Task Connect()
        {
            try
            {
                Status="connecting";
                await store.Connect();
                store.FetchProducts(new List<ProductDefinition>{
                    new(StoreLedger.Coins,ProductType.Consumable),new(StoreLedger.Ticket,ProductType.Consumable),
                    new(StoreLedger.CoinsLarge,ProductType.Consumable),new(StoreLedger.Tickets,ProductType.Consumable)});
            }
            catch (Exception) { Status="offline"; }
        }
        public string Price(string sku)
        {
            var product=store.GetProductById(sku);
            return product?.availableToPurchase==true ? product.metadata.localizedPriceString : null;
        }
        void Pending(PendingOrder order)
        {
            Status="pending verification";
            var items=order.CartOrdered.Items();
            string key=order.Info?.TransactionID;
            if (items.Count!=1 || items[0].Quantity!=1 || string.IsNullOrEmpty(key) ||
                confirming.ContainsKey(key) || verified==null || wallet?.Active!=true) return;
            var sku=items[0].Product.definition.id;
            try
            {
                if (!StoreLedger.Known(sku) || !verified(order,key,sku)) return;
                var result=wallet.Write(key,sku,PaymentState.Verified);
                if (result!=PaymentState.Granted || !wallet.Active)
                {
                    Status=result==PaymentState.Confirmed ? "already confirmed" : "review";
                    return;
                }
                confirming.Add(key,sku);
                store.ConfirmPurchase(order);
            }
            catch (Exception) { confirming.Remove(key); Status="retry reconciliation"; }
        }
    }
}
#endif
