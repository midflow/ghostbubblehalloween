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

        public PlayPublishing(IPlatformService service,string account,string[] achievementIds,string[] boardIds)
        {
            if (string.IsNullOrWhiteSpace(account) || account=="guest")
                throw new ArgumentException("A bound Play account is required");
            if (achievementIds?.Length!=36 || boardIds?.Length!=6 ||
                achievementIds.Concat(boardIds).Any(string.IsNullOrWhiteSpace) ||
                achievementIds.Concat(boardIds).Distinct().Count()!=42)
                throw new ArgumentException("Expected 36 distinct achievement IDs and six distinct board IDs");
            platform=service ?? throw new ArgumentNullException(nameof(service));
            owner=account;
            achievements=(string[])achievementIds.Clone();
            boards=(string[])boardIds.Clone();
        }

        public async Task<ServiceResult> Flush(Profile profile,Func<bool> stillCurrent)
        {
            if (sending) return ServiceResult.Conflict;
            if (profile==null || profile.owner!=owner || stillCurrent==null) return ServiceResult.AccountChanged;
            if (!profile.Valid(owner) || profile.pendingRelief!=0) return ServiceResult.Conflict;
            bool Bound() => profile.owner==owner && stillCurrent();
            sending=true;
            try
            {
                if (!Bound()) return ServiceResult.AccountChanged;
                var login=await platform.SignIn();
                if (login.result!=ServiceResult.Success) return login.result;
                if (login.account!=owner || !Bound()) return ServiceResult.AccountChanged;
                long bits=profile.achievements;
                int Maximum(ChallengeMode mode) => Enumerable.Range(1,ChallengeRules.Count(mode))
                    .Max(stage=>profile.modeScores[Profile.Slot(mode,stage)]);
                // Only publish personal records. Assisted mode clears store zero score.
                var scores=new[]{profile.bestScore,profile.records[(int)ModeGame.Rounded],
                    Maximum(ChallengeMode.Rescue),Maximum(ChallengeMode.Boss),
                    profile.survivalScore,Maximum(ChallengeMode.Precision)};
                for (int i=0;i<achievements.Length;i++)
                {
                    if ((bits & (1L<<i))==0 || reported.Contains(i)) continue;
                    if (!Bound()) return ServiceResult.AccountChanged;
                    var status=await platform.Unlock(owner,achievements[i]);
                    if (!Bound()) return ServiceResult.AccountChanged;
                    if (status!=ServiceResult.Success) return status;
                    reported.Add(i);
                }
                for (int i=0;i<boards.Length;i++)
                {
                    if (scores[i]<=best[i]) continue;
                    if (!Bound()) return ServiceResult.AccountChanged;
                    var status=await platform.Submit(owner,boards[i],scores[i]);
                    if (!Bound()) return ServiceResult.AccountChanged;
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
