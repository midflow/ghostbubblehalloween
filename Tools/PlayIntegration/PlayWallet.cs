using System;

namespace GhostBubble
{
    // The caller supplies a separate account-bound verifier. No receipt is
    // trusted here. A stale adapter must not follow the active profile.
    public sealed class PlayWallet
    {
        readonly string owner;
        readonly Profile profile;
        readonly ProfileStore store;
        readonly Func<Profile> current;

        public PlayWallet(Profile bound,ProfileStore disk,Func<Profile> active)
        {
            if (bound==null || string.IsNullOrWhiteSpace(bound.owner) || bound.owner=="guest")
                throw new ArgumentException("Cannot bind purchases to a guest");
            profile=bound;
            owner=profile.owner;
            store=disk ?? throw new ArgumentNullException(nameof(disk));
            current=active ?? throw new ArgumentNullException(nameof(active));
        }

        public bool Active => ReferenceEquals(current(),profile) && profile.owner==owner;
        public bool NeedsConfirmation => Array.Exists(profile.orders ?? Array.Empty<StoreEntry>(),
            entry=>entry.state==PaymentState.Granted && entry.videoCoins==0 && entry.bonusDay==0);

        // All routes to paid aid must respect the same hold as ticket exchange.
        public Profile Spendable => Active && !profile.reviewRefund && !NeedsConfirmation &&
            profile.pendingRelief==0 ? profile : null;

        public bool ExchangeTicket(int cost,long quotedRevision)
        {
            if (!Active || cost<=0 || profile.coins<cost || profile.tickets==int.MaxValue ||
                profile.revision!=quotedRevision || profile.pendingRelief!=0 || profile.reviewRefund ||
                NeedsConfirmation) return false;
            profile.coins-=cost;
            profile.tickets++;
            try { store.SaveCritical(profile); return true; }
            catch (Exception)
            {
                profile.coins+=cost;
                profile.tickets--;
                return false;
            }
        }

        // Recovery after the store confirmed but the process died before the
        // callback. Never grant from purchase history, even on a fresh device.
        public PaymentState ReconcileConfirmed(string key,string sku,int quantity,Func<bool> trusted)
        {
            if (quantity!=1 || string.IsNullOrWhiteSpace(key) || trusted==null ||
                !StoreLedger.Known(sku)) return PaymentState.Failed;
            try
            {
                if (!Active || profile.pendingRelief!=0 || !trusted()) return PaymentState.Failed;
                return Commit(key,sku,PaymentState.Confirmed);
            }
            catch (Exception) { return PaymentState.Failed; }
        }

        // The injected authority must check Play for this exact identity, product and token.
        // Never interpret a missing consumable in FetchPurchases as a revocation.
        public PaymentState ReconcileRevoked(string key,string sku,int quantity,
            Func<string,string,string,bool> verifiedVoid)
        {
            if (quantity!=1 || string.IsNullOrWhiteSpace(key) || !StoreLedger.Known(sku) ||
                verifiedVoid==null) return PaymentState.Failed;
            try
            {
                if (!Active || profile.pendingRelief!=0 || !verifiedVoid(owner,key,sku))
                    return PaymentState.Failed;
                // Commit rechecks the active object after the provider returns. A pre-grant
                // void creates a tombstone. Existing grants require review, never a blind debit.
                return Commit(key,sku,PaymentState.Refunded);
            }
            catch (Exception) { return PaymentState.Failed; }
        }

        public PaymentState Write(string key,string sku,PaymentState state) =>
            state is PaymentState.Refunded or PaymentState.Confirmed ? PaymentState.Failed : Commit(key,sku,state);

        PaymentState Commit(string key,string sku,PaymentState state)
        {
            if (!Active || profile.pendingRelief!=0 ||
                (state==PaymentState.Verified && profile.reviewRefund)) return PaymentState.Failed;
            try
            {
                return StoreLedger.Apply(profile,owner,key,sku,state,p=>{
                    if (!Active) return false;
                    store.SaveCritical(p);
                    return true;
                });
            }
            catch (Exception) { return PaymentState.Failed; }
        }
    }
}
