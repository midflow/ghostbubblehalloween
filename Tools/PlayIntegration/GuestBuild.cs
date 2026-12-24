#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

// The launcher has priority over all AAR manifests. Guest QA has no app ID.
public sealed class GuestBuild : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 999;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        var file=Path.Combine(path,"../launcher/src/main/AndroidManifest.xml");
        var xml=new XmlDocument();
        xml.Load(file);
        var project=System.Environment.GetEnvironmentVariable("GB_INTERNAL_PGS_ID");
        const string android="http://schemas.android.com/apk/res/android";
        if (string.IsNullOrEmpty(project))
        {
            var provider=xml.CreateElement("provider");
            provider.SetAttribute("name",android,"com.google.android.gms.games.provider.PlayGamesInitProvider");
            provider.SetAttribute("node","http://schemas.android.com/tools","remove");
            xml.SelectSingleNode("/manifest/application").AppendChild(provider);
        }
        else
        {
            var settings=GooglePlayGames.PlayGamesSettings.LoadInstance();
            if (!settings || settings.AppId!=project || UnityEditor.PlayerSettings.Android.bundleVersionCode!=(System.Environment.GetEnvironmentVariable("GB_INTERNAL_RC")=="1" ? 14 : System.Environment.GetEnvironmentVariable("GB_PRODUCTION_COMMERCE")=="1" ? 12 : System.Environment.GetEnvironmentVariable("GB_PRODUCTION_FREE")=="1" ? 9 : System.Environment.GetEnvironmentVariable("GB_COMMERCE_QA")=="1" ? 8 : System.Environment.GetEnvironmentVariable("GB_PLAYER_PREVIEW")=="1" ? 4 : System.Environment.GetEnvironmentVariable("GB_TEST_CHECKOUT")=="1" ? 3 : 2))
                throw new UnityEditor.Build.BuildFailedException("Internal Play settings mismatch");
            var metadata=xml.CreateElement("meta-data");
            metadata.SetAttribute("name",android,"com.google.android.gms.games.APP_ID");
            // Escape the first digit as in the Android plugin template to preserve a string.
            metadata.SetAttribute("value",android,@"\u003"+project);
            xml.SelectSingleNode("/manifest/application").AppendChild(metadata);
        }
        // Only the monetized production variant may use the advertising ID.
        bool liveAds=!string.IsNullOrEmpty(project) &&
            System.Environment.GetEnvironmentVariable("GB_PRODUCTION_COMMERCE")=="1";
        foreach (string permission in new[]{"com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID","android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
            "android.permission.ACCESS_ADSERVICES_TOPICS"})
        {
            var declaration=xml.CreateElement("uses-permission");
            declaration.SetAttribute("name","http://schemas.android.com/apk/res/android",permission);
            if (!liveAds || permission!="com.google.android.gms.permission.AD_ID")
                declaration.SetAttribute("node","http://schemas.android.com/tools","remove");
            xml.DocumentElement.AppendChild(declaration);
        }
        xml.Save(file);
    }
}
#endif
