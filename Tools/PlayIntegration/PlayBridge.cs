#if UNITY_ANDROID
using System;
using GhostBubble;
using TMPro;
using UnityEngine;
using UnityEngine.Scripting;

// Never adopt a guest balance on sign-in. A separate private build must provide
// the validated mapping and account profile before any submission can run.
public sealed partial class VillageScreen
{
    static PlayCatalog catalog;
    static string[] achievements, leaderboards;
    static bool connecting;
    [Preserve]
    internal static void ConfigurePlay(string[] ids,string[] boards,PlayCatalog connected)
    {
        if (ids?.Length!=36 || boards?.Length!=6) throw new ArgumentException("Play mapping");
        achievements=(string[])ids.Clone();
        leaderboards=(string[])boards.Clone();
        catalog=connected;
    }
    partial void PlayOptions(ref Action<TMP_Text> signIn,ref Func<string,string> price,ref string state)
    {
        price=sku=>catalog?.Price(sku);
        if (achievements==null)
        {
            state=L("Guest • Play Games not configured","Khách • Chưa cấu hình Play Games");
            return;
        }
        signIn=ConnectPlay;
    }

    async void ConnectPlay(TMP_Text label)
    {
        if (connecting || !label) return;
        connecting=true;
        label.text=L("Connecting…","Đang kết nối…");
        try
        {
            var service=new PlayServices();
            var user=await service.SignIn();
            if (!label) return;
            if (user.result!=ServiceResult.Success)
            {
                label.text=L("Offline • Try again later","Ngoại tuyến • Thử lại sau");
                return;
            }
            var profile=Progress.Current;
            if (profile.owner!=user.account)
            {
                label.text=L("Different profile • Local data kept","Khác hồ sơ • Giữ dữ liệu trên máy");
                return;
            }
            var queue=new PlayPublishing(service,user.account,achievements,leaderboards);
            var status=await queue.Flush(profile,()=>label && ReferenceEquals(profile,Progress.Current));
            if (label) label.text=status==ServiceResult.Success ? L("Synced","Đã đồng bộ") :
                L("Local records retained","Đã giữ kỷ lục trên máy");
        }
        catch (Exception) { if (label) label.text=L("Play unavailable","Play chưa sẵn sàng"); }
        finally { connecting=false; }
    }
}
#endif
