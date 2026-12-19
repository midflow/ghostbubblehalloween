using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GhostBubble
{
    public enum PaymentState { Unknown, Deferred, Cancelled, Failed, Verified, Granted, Confirmed, Refunded }
    [Serializable]
    public sealed class StoreEntry
    {
        public string key, sku;
        public int videoCoins, bonusDay;
        public PaymentState state;
    }

    // Only a trusted verification response may supply Verified or Refunded.
    // Acknowledging an already durable grant is safe even after process death.
    public static class StoreLedger
    {
        public const string CoinsLarge="gb.coins.500", Tickets="gb.continue.5";
        public static bool Known(string sku) => sku is Coins or Ticket or CoinsLarge or Tickets;
        public const string Coins="gb.coins.100", Ticket="gb.continue.1";
        // The provider must verify completion before calling this method. A close,
        // skip, impression or network retry is never an entitlement by itself.
        public static PaymentState VerifiedVideo(Profile profile,string owner,string completionId,Func<Profile,bool> persist)
        {
            if (string.IsNullOrWhiteSpace(completionId)) return PaymentState.Failed;
            return Apply(profile,owner,"reward-video:"+completionId,Ticket,PaymentState.Verified,persist);
        }

        public static bool BonusAvailable(Profile profile,int day) =>
            day>0 && !(profile.orders ?? Array.Empty<StoreEntry>()).Any(e=>e.bonusDay>=day);

        // Exchange the single video ticket for the advertised coins in the
        // same journal write. Play purchase events cannot supply these values.
        public static PaymentState VerifiedVideoCoins(Profile profile,string owner,string completionId,
            int coins,int bonusDay,Func<Profile,bool> persist)
        {
            if (profile==null || string.IsNullOrWhiteSpace(completionId) || coins<=0 || bonusDay<0)
                return PaymentState.Failed;
            return Write(profile,owner,"reward-video:"+completionId,Ticket,PaymentState.Verified,persist,coins,bonusDay);
        }

        public static PaymentState Apply(Profile p,string owner,string token,string sku,PaymentState eventState,Func<Profile,bool> persist) =>
            Write(p,owner,token,sku,eventState,persist,0,0);

        static PaymentState Write(Profile p,string owner,string token,string sku,PaymentState eventState,
            Func<Profile,bool> persist,int videoCoins,int bonusDay)
        {
            if (p==null || owner!=p.owner || string.IsNullOrWhiteSpace(token) ||
                !Known(sku) || persist==null) return PaymentState.Failed;
            using var sha=SHA256.Create();
            string key=Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(token)));
            var entries=p.orders ?? Array.Empty<StoreEntry>();
            var prior=Array.Find(entries,e=>e.key==key);
            if (prior!=null && (prior.sku!=sku || prior.videoCoins!=videoCoins || prior.bonusDay!=bonusDay)) return PaymentState.Failed;
            var old=prior?.state ?? PaymentState.Unknown;
            if (old==PaymentState.Refunded || old==eventState) return old;
            bool review=p.reviewRefund;
            var state=eventState;
            int coins=p.coins,tickets=p.tickets;
            if (eventState==PaymentState.Verified)
            {
                if (old is PaymentState.Granted or PaymentState.Confirmed) return old;
                try
                {
                    if (bonusDay>0 && !BonusAvailable(p,bonusDay)) return PaymentState.Failed;
                    if (videoCoins>0) coins=checked(coins+videoCoins);
                    else if (sku is Coins or CoinsLarge) coins=checked(coins+(sku==Coins ? 100 : 500));
                    else tickets=checked(tickets+(sku==Ticket ? 1 : 5));
                }
                catch (OverflowException) { return PaymentState.Failed; }
                state=PaymentState.Granted;
            }
            else if (eventState==PaymentState.Confirmed)
            {
                if (old!=PaymentState.Granted) return PaymentState.Failed;
            }
            else if (eventState==PaymentState.Refunded)
            {
                // Never deduct earned currency for a consumed pack. Flag it for review.
                if (old is PaymentState.Granted or PaymentState.Confirmed) p.reviewRefund=true;
            }
            else if (eventState is not (PaymentState.Deferred or PaymentState.Cancelled or PaymentState.Failed)
                     || old is PaymentState.Granted or PaymentState.Confirmed) return old;
            var next=new StoreEntry { key=key, sku=sku, state=state, videoCoins=videoCoins, bonusDay=bonusDay };
            int previousCoins=p.coins, previousTickets=p.tickets;
            p.orders=entries.Where(e=>e!=prior).Append(next).ToArray();
            p.coins=coins;
            p.tickets=tickets;
            bool saved=false;
            try { saved=persist(p); }
            finally
            {
                if (!saved)
                {
                    p.reviewRefund=review;
                    p.orders=entries;
                    p.coins=previousCoins;
                    p.tickets=previousTickets;
                }
            }
            return saved ? state : PaymentState.Failed;
        }
    }
}
