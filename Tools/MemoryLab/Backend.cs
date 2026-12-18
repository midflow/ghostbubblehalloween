using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System;

// Use only in a disposable control project. Quality settings are unchanged.
internal static class Backend
{
    public static void Compare() => Build(true);
    public static void NativeGles() => Build(false);

    static void Build(bool alternateApi)
    {
        if (!System.IO.File.Exists("Assets/MemoryControl.cs"))
            throw new InvalidOperationException("Missing internal measurement host");
        var target=BuildTarget.Android;
        var original=PlayerSettings.GetGraphicsAPIs(target);
        var auto=PlayerSettings.GetUseDefaultGraphicsAPIs(target);
        var alternate=!alternateApi || original[0]==GraphicsDeviceType.Vulkan ?
            GraphicsDeviceType.OpenGLES3 : GraphicsDeviceType.Vulkan;
        Debug.Log($"GB_API default={string.Join(",",original)} auto={auto} trial={alternate}");
        try
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
            PlayerSettings.SetGraphicsAPIs(target,new[]{alternate});
            CampaignAndroidBuild.BuildQaApk();
        }
        finally
        {
            PlayerSettings.SetGraphicsAPIs(target,original);
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,auto);
            AssetDatabase.SaveAssets();
        }
    }
}
