using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace GhostBubble
{
#if UNITY_EDITOR || (!GB_PRODUCTION_COMMERCE && !GB_INTERNAL_PLAY)
    // Test double for the SDK boundary. Never authenticates real players.
    public sealed class MemoryPlatform : IPlatformService
    {
        public string Account;
        public bool Online = true;
        readonly Dictionary<string, (int version, byte[] bytes)> slots = new();
        readonly HashSet<(string, string)> achievements = new();
        readonly Dictionary<(string, string), long> scores = new();
        public int UnlockCount => achievements.Count;
        public long Best(string id, string key) => scores.TryGetValue((id, key), out long value) ? value : 0;

        ServiceResult State(string id) => !Online ? ServiceResult.Offline :
            string.IsNullOrEmpty(id) || Account != id ? ServiceResult.AccountChanged : ServiceResult.Success;

        public Task<(ServiceResult, string)> SignIn() =>
            Task.FromResult((State(Account), Online ? Account : ""));

        public Task<(ServiceResult, string, byte[])> Read(string id)
        {
            var status = State(id);
            if (status != ServiceResult.Success || !slots.TryGetValue(id, out var slot))
                return Task.FromResult((status, "", Array.Empty<byte>()));
            return Task.FromResult((status, slot.version.ToString(), (byte[])slot.bytes.Clone()));
        }

        public Task<ServiceResult> Write(string id, string revision, byte[] data)
        {
            var status = State(id);
            if (status != ServiceResult.Success) return Task.FromResult(status);
            bool exists = slots.TryGetValue(id, out var slot);
            if ((exists ? slot.version.ToString() : "") != revision) return Task.FromResult(ServiceResult.Conflict);
            slots[id] = (slot.version + 1, (byte[])data.Clone());
            return Task.FromResult(ServiceResult.Success);
        }

        public Task<ServiceResult> Unlock(string id, string key)
        {
            var status = State(id);
            if (status == ServiceResult.Success) achievements.Add((id, key));
            return Task.FromResult(status);
        }

        public Task<ServiceResult> Submit(string id, string key, long score)
        {
            var status = State(id);
            if (status == ServiceResult.Success) scores[(id, key)] = Math.Max(Best(id, key), score);
            return Task.FromResult(status);
        }
    }

#endif

    // Explicit per-account sync. Ambiguous inventories require a player decision.
    public sealed class ProfileSync
    {
        readonly IPlatformService provider;
        int generation;
        public Profile Conflict { get; private set; }
        public ProfileSync(IPlatformService service) { provider = service; }
        public void Cancel() { generation++; Conflict = null; }

        public async Task<ServiceResult> Push(Profile local)
        {
            Cancel();
            int request = generation;
            if (local==null) return ServiceResult.Failed;
            string id = local.owner;
            if (id == "guest" || !local.Valid(id)) return ServiceResult.AccountChanged;
            if (local.pendingRelief!=0 || local.reviewRefund) return ServiceResult.Conflict;
            try
            {
                var login = await provider.SignIn();
                if (login.result != ServiceResult.Success) return login.result;
                if (request != generation || login.account != id) return ServiceResult.AccountChanged;
                var remote = await provider.Read(id);
                if (request != generation || id != local.owner) return ServiceResult.AccountChanged;
                if (remote.result != ServiceResult.Success) return remote.result;
                var payload = ProfileStore.Encode(local);
                if (remote.data.Length > 0)
                {
                    var other = ProfileStore.Decode(remote.data, id);
                    if (other == null) return ServiceResult.Failed;
                    // A stale device must not replace a pinned daily target, even with equal balances.
                    if (!SameWallet(local, other) || other.dailyLevelDay > local.dailyLevelDay ||
                        (other.dailyLevelDay == local.dailyLevelDay && other.dailyLevel != local.dailyLevel)) { Conflict = other; return ServiceResult.Conflict; }
                    var merged = ProfileStore.Decode(payload, id);
                    for (int i = 0; i < Profile.Capacity; i++)
                    {
                        merged.cleared[i] |= other.cleared[i];
                        merged.scores[i] = Math.Max(local.scores[i], other.scores[i]);
                        merged.stars[i] = Math.Max(local.stars[i], other.stars[i]);
                    }
                    for (int i = 0; i < 6; i++) merged.records[i] = Math.Max(local.records[i], other.records[i]);
                    merged.MergeRecords(other);
                    merged.achievements |= other.achievements;
                    merged.bestScore = Math.Max(other.bestScore, local.bestScore);
                    merged.RefreshAchievements();
                    payload = ProfileStore.Encode(merged);
                }
                var result = await provider.Write(id, remote.revision, payload);
                return request == generation && local.owner == id ? result : ServiceResult.AccountChanged;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is NotSupportedException)
            {
                return ServiceResult.Failed;
            }
        }

        // Reward masks and first clears are chapter-local. Even equal coin balances
        // can correspond to different rewards. Defer divergent histories to conflict UI.
        static bool SameSeasons(Profile a,Profile b)
        {
            var left=a.seasons ?? Array.Empty<ChapterProgress>();
            var right=b.seasons ?? Array.Empty<ChapterProgress>();
            if(left.Length!=right.Length) return false;
            foreach(var x in left)
            {
                var y=Array.Find(right,c=>c.chapter==x.chapter);
                if(y==null || x.collection!=y.collection || x.day!=y.day || x.wins!=y.wins ||
                    x.medals!=y.medals || x.missionMask!=y.missionMask ||
                    !x.stars.SequenceEqual(y.stars) || !x.scores.SequenceEqual(y.scores)) return false;
            }
            return true;
        }

        static bool SameWallet(Profile a, Profile b) =>
            SameSeasons(a,b) &&
            // Different claimed first clears cannot safely be merged by wallet maxima.
            !b.reviewRefund && b.pendingRelief==0 &&
            a.modeStars.Select(v=>v>0).SequenceEqual(b.modeStars.Select(v=>v>0)) &&
            (a.orders?.Length??0)==0 && (b.orders?.Length??0)==0 && a.tickets==b.tickets &&
            a.pressureSession==null && b.pressureSession==null && a.waveSession==null && b.waveSession==null &&
            a.coins == b.coins && a.tokens == b.tokens && a.energy == b.energy && a.albumMask == b.albumMask &&
            a.gems == b.gems && a.lives == b.lives && a.lifeDeadline == b.lifeDeadline &&
            a.claimDay == b.claimDay && a.challengeDay == b.challengeDay && a.chapters == b.chapters &&
            a.campaignReward == b.campaignReward && a.week == b.week && a.weeklyWins == b.weeklyWins &&
            a.weekClears.SequenceEqual(b.weekClears) && a.weeklyRewards == b.weeklyRewards &&
            a.challengeWins == b.challengeWins && a.activityDay == b.activityDay && a.dailyWins == b.dailyWins &&
            a.boosts[0] == b.boosts[0] && a.boosts[1] == b.boosts[1] && a.boosts[2] == b.boosts[2] &&
            a.session == null && b.session == null;
    }
}
