#if UNITY_ANDROID
using System;
using GhostBubble;
using GooglePlayGames;
using TMPro;

// Internal player preview. Authentication does not import a wallet or change saves.
public sealed partial class VillageScreen
{
    bool signingIn;
    string LocalStatus(bool authenticated) => authenticated
        ? L("Signed in • Saved on this device","Đã đăng nhập • Lưu trên máy")
        : L("Guest • Saved on this device","Khách • Lưu trên máy");

    partial void PlayOptions(ref Action<TMP_Text> signIn,ref Func<string,string> price,ref string state)
    {
        price=null;
        signIn=SignInPlayer;
        try { state=LocalStatus(PlayGamesPlatform.Instance.IsAuthenticated()); }
        catch (Exception) { state=LocalStatus(false); }
    }

    async void SignInPlayer(TMP_Text label)
    {
        if (signingIn || !label) return;
        signingIn=true;
        label.text=L("Signing in…","Đang đăng nhập…");
        var result=ServiceResult.Failed;
        try { result=(await new PlayServices().SignInFromButton()).result; }
        catch (Exception) { result=ServiceResult.Failed; }
        finally { signingIn=false; }
        if (!label) return;
        label.text=result switch {
            ServiceResult.Success => LocalStatus(true),
            ServiceResult.NotSignedIn => LocalStatus(false),
            ServiceResult.TimedOut => L("Timed out • Local save unchanged","Hết giờ đăng nhập • Giữ dữ liệu trên máy"),
            _ => L("Sign-in failed • Local save unchanged","Đăng nhập thất bại • Giữ dữ liệu trên máy")
        };
    }
}
#endif
