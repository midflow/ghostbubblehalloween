using System.Threading.Tasks;

namespace GhostBubble
{
    public enum ServiceResult { Offline, AccountChanged, Conflict, Failed, Success, TimedOut, NotSignedIn }

    // Callers retain their local save on all non-success results. No implicit account selection.
    public interface IPlatformService
    {
        Task<(ServiceResult result, string account)> SignIn();
        Task<(ServiceResult result, string revision, byte[] data)> Read(string account);
        Task<ServiceResult> Write(string account, string expectedRevision, byte[] data);
        Task<ServiceResult> Unlock(string account, string achievement);
        Task<ServiceResult> Submit(string account, string leaderboard, long score);
    }

    // Only a separately verified transaction can be redeemed through a future save ledger.
    public interface IPurchaseService
    {
        Task<(ServiceResult result, string transactionId, string receipt)> Purchase(string productId);
    }

    public sealed class OfflinePlatform : IPlatformService, IPurchaseService
    {
        public Task<(ServiceResult, string)> SignIn() => Task.FromResult((ServiceResult.Offline, ""));
        public Task<(ServiceResult, string, byte[])> Read(string account) =>
            Task.FromResult((ServiceResult.Offline, "", System.Array.Empty<byte>()));
        public Task<ServiceResult> Write(string account, string expectedRevision, byte[] data) =>
            Task.FromResult(ServiceResult.Offline);
        public Task<ServiceResult> Unlock(string account, string achievement) => Task.FromResult(ServiceResult.Offline);
        public Task<ServiceResult> Submit(string account, string leaderboard, long score) => Task.FromResult(ServiceResult.Offline);
        public Task<(ServiceResult, string, string)> Purchase(string productId) =>
            Task.FromResult((ServiceResult.Offline, "", ""));
    }
}
