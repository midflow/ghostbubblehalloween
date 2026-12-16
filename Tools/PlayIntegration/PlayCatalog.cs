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
        readonly HashSet<string> confirming=new();
        readonly Func<PendingOrder,string,string,bool> verified;
        readonly Func<string,string,PaymentState,PaymentState> write;
        public string Status {get;private set;}="offline";

        public PlayCatalog(Func<PendingOrder,string,string,bool> verifier,
            Func<string,string,PaymentState,PaymentState> durableWrite)
        {
            verified=verifier;
            write=durableWrite;
            store.OnStoreDisconnected+=_=>Status="disconnected";
            store.OnProductsFetchFailed+=_=>Status="catalog unavailable";
            store.OnProductsFetched+=_=>{
                Status="catalog";
                if (verified!=null && write!=null) store.FetchPurchases();
            };
            store.OnPurchasesFetchFailed+=_=>Status="reconciliation failed";
            store.OnPurchasesFetched+=orders=>{
                foreach (var order in orders.PendingOrders) Pending(order);
                if (orders.DeferredOrders.Count>0) Status="deferred";
            };
            store.OnPurchasePending+=Pending;
            store.OnPurchaseDeferred+=_=>Status="deferred";
            store.OnPurchaseFailed+=order=>Status=order.FailureReason is PurchaseFailureReason.UserCancelled
                or PurchaseFailureReason.OrderCancelled ? "cancelled" : "failed";
            store.OnPurchaseConfirmed+=order=>{
                string key=order.Info?.TransactionID;
                if (string.IsNullOrEmpty(key) || !confirming.Remove(key)) return;
                if (order is not ConfirmedOrder) { Status="confirmation failed"; return; }
                var items=order.CartOrdered.Items();
                Status=items.Count==1 && write(key,items[0].Product.definition.id,PaymentState.Confirmed)==PaymentState.Confirmed ?
                    "confirmed" : "review";
            };
        }
        public async Task Connect()
        {
            try
            {
                await store.Connect();
                store.FetchProducts(new List<ProductDefinition>{
                    new(StoreLedger.Coins,ProductType.Consumable),new(StoreLedger.Ticket,ProductType.Consumable)});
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
                confirming.Contains(key) || verified==null || write==null) return;
            var sku=items[0].Product.definition.id;
            try
            {
                if ((sku!=StoreLedger.Coins && sku!=StoreLedger.Ticket) || !verified(order,key,sku)) return;
                if (write(key,sku,PaymentState.Verified)!=PaymentState.Granted) return;
                confirming.Add(key);
                store.ConfirmPurchase(order);
            }
            catch (Exception) { confirming.Remove(key); Status="retry reconciliation"; }
        }
    }
}
#endif
