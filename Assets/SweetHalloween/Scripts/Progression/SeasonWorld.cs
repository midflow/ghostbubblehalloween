using System;
using System.Collections.Generic;
using System.Linq;

namespace GhostBubble
{
    // World-wide availability and permanent chapter access are independent of art residency.
    public sealed class SeasonWorld
    {
        public readonly string Id;
        public readonly long Start, End;
        public readonly string[] Chapters;
        public SeasonWorld(string id,long start,long end,params string[] chapters)
        {
            if (string.IsNullOrWhiteSpace(id) || start>=end || chapters.Length==0 ||
                chapters.Any(string.IsNullOrWhiteSpace) || chapters.Distinct().Count()!=chapters.Length)
                throw new ArgumentException("Invalid season");
            Id=id;
            Start=start;
            End=end;
            Chapters=(string[])chapters.Clone();
        }
        public bool Live(long now) => now>=Start && now<End;
        public bool CanPlay(string chapter,long now,SeasonLibrary library) =>
            Chapters.Contains(chapter) && (Live(now) || library.Owns(chapter));
        public int DaysLeft(long now) => Live(now) ? (int)((End-now+86399)/86400) : 0;

        public const string Tet="lunar_new_year", Spring="tet_2027";
        // 23 January through 19 February in Vietnam. Half-open boundary in UTC.
        public static readonly SeasonWorld Vietnam=new(Tet,
            new DateTimeOffset(2027,1,23,0,0,0,TimeSpan.FromHours(7)).ToUnixTimeSeconds(),
            new DateTimeOffset(2027,2,20,0,0,0,TimeSpan.FromHours(7)).ToUnixTimeSeconds(),Spring);
    }

    // Feed only complete, verified, account-scoped snapshots. A failed fetch is not a revocation.
    // Bundles cover a fixed list of chapters, never future expansions by prefix.
    public sealed class SeasonLibrary
    {
        readonly Dictionary<string,string[]> products=new();
        HashSet<string> owned=new();
        string account;
        Func<bool> active;
        bool ready;
        public bool Ready => ready && (active==null || active());
        long generation;
        public readonly struct Offer
        {
            public readonly string Sku,Price;
            internal readonly string account,token;
            internal readonly long version;
            internal Offer(string id,string price,string user,string offerToken,long current)
            {
                Sku=id;
                Price=price;
                account=user;
                token=offerToken;
                version=current;
            }
        }

        // Play supplies both the formatted price and opaque offer handle. The catalog
        // cannot manufacture a discount or offer a bundle with a duplicate chapter.
        public Offer? Quote(SeasonWorld world,string sku,string price,string handle,bool returningOnly)
        {
            if(world==null || string.IsNullOrWhiteSpace(price) || string.IsNullOrWhiteSpace(handle) ||
                !CanOffer(sku) || !products[sku].All(ch=>world.Chapters.Contains(ch)) ||
                (returningOnly && !Returning(world))) return null;
            return new Offer(sku,price,account,handle,generation);
        }

        public bool StillAvailable(Offer displayed,Offer? live)
        {
            if(!live.HasValue || !Ready || displayed.version!=generation ||
                displayed.account!=account || string.IsNullOrEmpty(displayed.Sku)) return false;
            var now=live.Value;
            return now.account==account && now.version==generation && now.Sku==displayed.Sku &&
                now.Price==displayed.Price && now.token==displayed.token && CanOffer(now.Sku);
        }
        public void Register(string sku,params string[] grants)
        {
            if (string.IsNullOrWhiteSpace(sku) || grants.Length==0 || grants.Any(string.IsNullOrWhiteSpace)
                || grants.Distinct().Count()!=grants.Length) throw new ArgumentException("Invalid product");
            products.Add(sku,(string[])grants.Clone());
        }
        public void Switch(string id,Func<bool> bound=null)
        {
            if (account==id && active==bound) return;
            active=bound;
            generation++;
            account=id;
            ready=false;
            owned.Clear();
        }
        public bool Reconcile(string id,IEnumerable<string> validSkus)
        {
            if (string.IsNullOrWhiteSpace(id) || account!=id || validSkus==null || (active!=null && !active())) return false;
            var next=new HashSet<string>();
            foreach(var sku in validSkus)
                if (sku!=null && products.TryGetValue(sku,out var grants)) next.UnionWith(grants);
            generation++;
            owned=next;
            ready=true;
            return true;
        }
        public bool Owns(string chapter) => Ready && owned.Contains(chapter);
        public bool CanOffer(string sku) => Ready && sku!=null && products.TryGetValue(sku,out var list) && !list.Any(Owns);
        public bool Returning(SeasonWorld season) => season.Chapters.Any(Owns);
    }

    [Serializable]
    public sealed class ChapterProgress
    {
        public string chapter;
        public int[] stars, scores;
        public int day=-1,wins,medals,missionMask,collection;
        public bool invited;
        public string[] sealRuns;
        public string SavedSeal(int stage) => sealRuns?.Length==stars.Length ? sealRuns[stage-1] : null;
        public void KeepSeal(int stage,string run)
        {
            if(sealRuns?.Length!=stars.Length) Array.Resize(ref sealRuns,stars.Length);
            sealRuns[stage-1]=run;
        }
        public int Total => stars.Sum();
        public int Open => Math.Min(stars.Length,1+stars.TakeWhile(x=>x>0).Count());
        public ChapterProgress(string id,int count)
        {
            chapter=id;
            stars=new int[count];
            scores=new int[count];
        }
        public bool Valid() => !string.IsNullOrEmpty(chapter) && stars!=null && stars.Length>0 &&
            scores?.Length==stars.Length && stars.All(n=>n>=0 && n<=3) && scores.All(n=>n>=0) &&
            day>=-1 && wins>=0 && medals>=0 && missionMask is >=0 and <8 && collection is >=0 and <4096;
        public void Roll(int today)
        {
            if(today<=day) return;
            day=today;
            wins=medals=missionMask=0;
        }
        public int Settle(int stage,int rating,int points,int today,bool active)
        {
            if(stage<1 || stage>Open || rating<1 || rating>3 || points<0) throw new ArgumentOutOfRangeException();
            int i=stage-1;
            int coins=stars[i]==0 ? 5 : 0;
            stars[i]=Math.Max(stars[i],rating);
            scores[i]=Math.Max(scores[i],points);
            // Four treasures per district. No repeat economic grant on replay.
            if (i%6<4) collection|=1<<(i/6*4+i%6);
            if(!active || today<day) return coins;
            Roll(today);
            wins=Math.Min(2,wins+1);
            medals=Math.Min(4,medals+rating);
            int done=1|(wins>=2 ? 2 : 0)|(medals>=4 ? 4 : 0);
            for(int bit=1;bit<=4;bit*=2)
                if ((done & bit & ~missionMask)!=0) coins+=3;
            missionMask|=done;
            return coins;
        }
    }
}
