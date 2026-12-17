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
        xml.Save(file);
    }
}
#endif
