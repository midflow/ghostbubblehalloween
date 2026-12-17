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
        var provider=xml.CreateElement("provider");
        provider.SetAttribute("name","http://schemas.android.com/apk/res/android","com.google.android.gms.games.provider.PlayGamesInitProvider");
        provider.SetAttribute("node","http://schemas.android.com/tools","remove");
        xml.SelectSingleNode("/manifest/application").AppendChild(provider);
        foreach (string permission in new[]{"com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID","android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
            "android.permission.ACCESS_ADSERVICES_TOPICS"})
        {
            var remove=xml.CreateElement("uses-permission");
            remove.SetAttribute("name","http://schemas.android.com/apk/res/android",permission);
            remove.SetAttribute("node","http://schemas.android.com/tools","remove");
            xml.DocumentElement.AppendChild(remove);
        }
        xml.Save(file);
    }
}
#endif
