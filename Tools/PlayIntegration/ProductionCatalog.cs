#if UNITY_ANDROID && GB_PRODUCTION_COMMERCE
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;

namespace GhostBubble
{
    public sealed partial class PlayCatalog
    {
        // Consumables stay tied to the Play Games profile and local installation.
        // A sandbox journal is never a source of production inventory.
        Profile paid;
        string player;
        public Profile Paid => wallet?.Active==true ? paid : null;
        public bool Busy => Status is "opening" or "confirming" or "recovering" or "connecting";
        public bool CanBuy(string sku) => Paid!=null && !paid.reviewRefund && !wallet.NeedsConfirmation &&
            confirming.Count==0 && paid.pendingRelief==0 &&
            Status is ("catalog" or "cancelled" or "failed" or "confirmed" or "already confirmed") &&
            Price(sku)!=null;

        public void BindPlayer(string account)
        {
            if (!PlayServices.Bound(account)) throw new InvalidOperationException();
            if (player==account) return;
            if (player!=null) throw new InvalidOperationException("Restart after changing accounts");
            using var hash=SHA256.Create();
            string id=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("gb-live-v1/"+account))).Replace("-","");
            var disk=new ProfileStore(Path.Combine(Application.persistentDataPath,"play-purchases"),id);
            var balance=disk.Load(()=>new Profile {owner=id});
            if (balance.RecoverRelief()) disk.SaveCritical(balance);
            var validator=new CrossPlatformValidator(Convert.FromBase64String(PlayLicense.PublicKey),Application.identifier);
            store.GooglePlayStoreExtendedService.SetObfuscatedAccountId(id);
            paid=balance;
            player=account;
            wallet=new PlayWallet(paid,disk,()=>PlayServices.Bound(account) ? paid : null);
            verified=(order,key,sku)=>{
                if (Paid==null || order.Info.Google?.ObfuscatedAccountId!=id ||
                    order.Info.Google.PurchaseToken!=key || string.IsNullOrEmpty(key)) return false;
                var receipts=validator.Validate(order.Info.Receipt);
                if (receipts.Length!=1 || receipts[0] is not GooglePlayReceipt r ||
                    r.productID!=sku || r.purchaseToken!=key || r.packageName!=Application.identifier ||
                    r.purchaseState!=GooglePurchaseState.Purchased) return false;
                var payload=JsonUtility.FromJson<Envelope>(order.Info.Receipt);
                var signed=JsonUtility.FromJson<SignedData>(payload.Payload);
                var purchase=JsonUtility.FromJson<Binding>(signed.json);
                return purchase.obfuscatedAccountId==id && purchase.quantity is 0 or 1;
            };
            BindSeason(id);
            Progress.StoreBalance=()=>wallet.Spendable;
            Progress.StoreSave=p=>{
                if (!ReferenceEquals(Paid,p)) return false;
                try { disk.SaveCritical(p); return true; } catch (Exception) { return false; }
            };
        }

        [Serializable] sealed class Envelope { public string Payload; }
        [Serializable] sealed class SignedData { public string json; }
        [Serializable] sealed class Binding { public string obfuscatedAccountId; public int quantity; }

        public bool CanConvert => Paid!=null && !Busy && !paid.reviewRefund &&
            !wallet.NeedsConfirmation && paid.coins>=Progress.ContinueCost && paid.pendingRelief==0;
        public bool ConvertCoins(long revision) => CanConvert && wallet.ExchangeTicket(Progress.ContinueCost,revision);

        public bool Buy(string sku,string displayed)
        {
            if (!CanBuy(sku) || string.IsNullOrWhiteSpace(displayed) || Price(sku)!=displayed ||
                Application.internetReachability==NetworkReachability.NotReachable) return false;
            Status="opening";
            try { store.PurchaseProduct(sku); return true; }
            catch (Exception) { Status="failed"; return false; }
        }
    }
}
#endif
