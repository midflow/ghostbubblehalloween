using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GhostBubble
{
    // Create per signed-in profile. Resource order follows Profile.RefreshAchievements.
    // A successful report can be replayed after restart. Never combine account histories.
    public sealed class PlayPublishing
    {
        readonly IPlatformService platform;
        readonly string owner;
        readonly string[] achievements, boards;
        readonly HashSet<int> reported=new();
        readonly long[] best=new long[6];
        bool sending;

        internal static void ValidateMapping(string[] achievementIds,string[] boardIds)
        {
            if (achievementIds?.Length!=36 || boardIds?.Length!=6 ||
                achievementIds.Concat(boardIds).Any(id=>string.IsNullOrWhiteSpace(id) || id.Trim()!=id) ||
                achievementIds.Concat(boardIds).Distinct().Count()!=42)
                throw new ArgumentException("Expected 36 distinct achievement IDs and six distinct board IDs");
        }

        public PlayPublishing(IPlatformService service,string account,string[] achievementIds,string[] boardIds)
        {
            if (string.IsNullOrWhiteSpace(account) || account=="guest")
                throw new ArgumentException("A bound Play account is required");
            ValidateMapping(achievementIds,boardIds);
            platform=service ?? throw new ArgumentNullException(nameof(service));
            owner=account;
            achievements=(string[])achievementIds.Clone();
            boards=(string[])boardIds.Clone();
        }

        public async Task<ServiceResult> Flush(Profile profile,Func<bool> stillCurrent)
        {
            if (sending) return ServiceResult.Conflict;
            if (profile==null || profile.owner!=owner || stillCurrent==null) return ServiceResult.AccountChanged;
            if (!profile.Valid(owner)) return ServiceResult.Conflict;
            // Refuse to publish a stale snapshot across login, score or unlock callbacks.
            long revision=profile.revision;
            ServiceResult Guard()
            {
                if (!stillCurrent() || profile.owner!=owner) return ServiceResult.AccountChanged;
                return profile.revision!=revision || profile.pendingRelief!=0 || profile.reviewRefund
                    ? ServiceResult.Conflict : ServiceResult.Success;
            }
            sending=true;
            try
            {
                var guard=Guard();
                if (guard!=ServiceResult.Success) return guard;
                var login=await platform.SignIn();
                if (login.result!=ServiceResult.Success) return login.result;
                if (login.account!=owner) return ServiceResult.AccountChanged;
                if ((guard=Guard())!=ServiceResult.Success) return guard;
                long bits=profile.achievements;
                var scores=profile.PersonalRecords();
                for (int i=0;i<achievements.Length;i++)
                {
                    if ((bits & (1L<<i))==0 || reported.Contains(i)) continue;
                    if ((guard=Guard())!=ServiceResult.Success) return guard;
                    var status=await platform.Unlock(owner,achievements[i]);
                    if ((guard=Guard())!=ServiceResult.Success) return guard;
                    if (status!=ServiceResult.Success) return status;
                    reported.Add(i);
                }
                for (int i=0;i<boards.Length;i++)
                {
                    if (scores[i]<=best[i]) continue;
                    if ((guard=Guard())!=ServiceResult.Success) return guard;
                    var status=await platform.Submit(owner,boards[i],scores[i]);
                    if ((guard=Guard())!=ServiceResult.Success) return guard;
                    if (status!=ServiceResult.Success) return status;
                    best[i]=scores[i];
                }
                return ServiceResult.Success;
            }
            catch (Exception) { return ServiceResult.Failed; }
            finally { sending=false; }
        }
    }
}
