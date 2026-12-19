// Installed only in the isolated Android integration checkout.
#if UNITY_ANDROID
using System;
using System.Threading.Tasks;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using UnityEngine;

namespace GhostBubble
{
    public static class PlayLogin
    {
        // No callback before the deadline is distinct from a negative SDK result.
        public static ServiceResult Result(SignInStatus? status) => status switch
        {
            null => ServiceResult.TimedOut,
            SignInStatus.Success => ServiceResult.Success,
            SignInStatus.Canceled => ServiceResult.NotSignedIn,
            _ => ServiceResult.Failed
        };
    }

    public sealed class PlayServices : IPlatformService
    {
        static readonly PlayGamesPlatform Games=PlayGamesPlatform.Instance;
        internal static bool Bound(string id) => !string.IsNullOrEmpty(id) && id!="guest" &&
            Games.IsAuthenticated() && Games.GetUserId()==id;

        public Task<(ServiceResult result,string account)> SignIn() => Authenticate(false);
        public Task<(ServiceResult result,string account)> SignInFromButton() => Authenticate(true);
        static async Task<(ServiceResult result,string account)> Authenticate(bool interactive)
        {
            if (Application.internetReachability==NetworkReachability.NotReachable)
                return (ServiceResult.Offline,"");
            try
            {
                var request=new TaskCompletionSource<SignInStatus>();
                if (!Games.IsAuthenticated())
                {
                    if (interactive) Games.ManuallyAuthenticate(status=>request.TrySetResult(status));
                    else Games.Authenticate(status=>request.TrySetResult(status));
                }
                else request.TrySetResult(SignInStatus.Success);
                var finished=await Task.WhenAny(request.Task,Task.Delay(12000));
                var result=PlayLogin.Result(finished==request.Task ? await request.Task : (SignInStatus?)null);
                if (result!=ServiceResult.Success) return (result,"");
                var id=Games.GetUserId();
                return Bound(id) ? (ServiceResult.Success,id) : (ServiceResult.AccountChanged,"");
            }
            catch (Exception) { return (ServiceResult.Failed,""); }
        }

        static async Task<ServiceResult> Send(string account,string key,Action<Action<bool>> submit)
        {
            if (string.IsNullOrWhiteSpace(key)) return ServiceResult.Failed;
            try
            {
                if (!Bound(account)) return ServiceResult.AccountChanged;
                var request=new TaskCompletionSource<bool>();
                submit(ok=>request.TrySetResult(ok));
                if (await Task.WhenAny(request.Task,Task.Delay(12000))!=request.Task) return ServiceResult.Offline;
                if (!Bound(account)) return ServiceResult.AccountChanged;
                return await request.Task ? ServiceResult.Success : ServiceResult.Failed;
            }
            catch (Exception) { return ServiceResult.Failed; }
        }
        public Task<ServiceResult> Unlock(string account,string id) =>
            Send(account,id,done=>Games.ReportProgress(id,100,done));
        public Task<ServiceResult> Submit(string account,string id,long points) =>
            points<0 || ChallengeRun.Assisted ? Task.FromResult(ServiceResult.Failed) :
            Send(account,id,done=>Games.ReportScore(points,id,done));
        // Cloud reads and writes remain disabled until account conflict UI is tested.
        public Task<(ServiceResult,string,byte[])> Read(string account) =>
            Task.FromResult((ServiceResult.Offline,"",Array.Empty<byte>()));
        public Task<ServiceResult> Write(string account,string version,byte[] payload) =>
            Task.FromResult(ServiceResult.Offline);
    }
}
#endif
