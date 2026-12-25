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
            bool Flag(string name) => System.Environment.GetEnvironmentVariable(name)=="1";
            bool tet=Flag("GB_INTERNAL_TET");
            if(tet && (!Flag("GB_INTERNAL_RC") || !Flag("GB_COMMERCE_QA") || !Flag("GB_TEST_CHECKOUT") ||
                Flag("GB_PRODUCTION_COMMERCE") || Flag("GB_PRODUCTION_FREE") || !File.Exists("Assets/TetPlay.cs")))
                throw new UnityEditor.Build.BuildFailedException("Invalid seasonal checkout host");
            int expected=tet ? (System.Environment.GetEnvironmentVariable("GB_INTERNAL_TET_CODE")=="16" ? 16 : 15) : Flag("GB_INTERNAL_RC") ? 14 : Flag("GB_PRODUCTION_COMMERCE") ? 18 :
                Flag("GB_PRODUCTION_FREE") ? 9 : Flag("GB_COMMERCE_QA") ? 8 : Flag("GB_PLAYER_PREVIEW") ? 4 :
                Flag("GB_TEST_CHECKOUT") ? 3 : 2;
            if (!settings || settings.AppId!=project || UnityEditor.PlayerSettings.Android.bundleVersionCode!=expected)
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
