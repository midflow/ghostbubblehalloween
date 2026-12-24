using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using System.Linq;

public static class VisualExport
{
    public static void Run()
    {
        if ((Environment.GetEnvironmentVariable("GB_COMMERCE_QA")!="1" && Environment.GetEnvironmentVariable("GB_QA05")!="1") ||
            !Application.dataPath.EndsWith("/Builds/G04/sdk/Assets")) throw new InvalidOperationException("QA host only");
        AdventureAtlas.ApplySettings();
        var catalog=Resources.Load<TextAsset>("Adventure/catalog").text.Split('\n');
        if(catalog.Length!=311) throw new InvalidDataException("Incomplete runtime catalog");
        foreach (var entry in catalog)
        {
            var path=entry.Split('=')[1];
            if (!Resources.Load<Sprite>(path)) throw new InvalidDataException(path);
        }
        for(int i=1;i<=150;i++)
            if(!Resources.Load<TextAsset>("Levels/"+i)) throw new InvalidDataException("Missing level "+i);
        Debug.Log("ART04 validated 311 sprite bindings and 150 level files");
        var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Official.png");
        if (!icon) throw new InvalidDataException("Launcher");
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});
        foreach(var kind in new[]{UnityEditor.Android.AndroidPlatformIconKind.Legacy, UnityEditor.Android.AndroidPlatformIconKind.Round, UnityEditor.Android.AndroidPlatformIconKind.Adaptive})
        {
            var icons=PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android,kind);
            foreach(var slot in icons)
            {
                if(kind==UnityEditor.Android.AndroidPlatformIconKind.Adaptive)
                {
                    slot.SetTexture(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Foreground.png"),0);
                    slot.SetTexture(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Background.png"),1);
                }
                else slot.SetTexture(icon,0);
            }
            PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android,kind,icons);
        }
        ReleaseExport.Run();
    }
}
