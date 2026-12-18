using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using System;

// Only for disposable Android QA projects. Never switch the working project.
internal static class Backend
{
    public static void Compare() => Build(true);
    public static void NativeGles() => Build(false);

    public static void Guest() => Build(false, true);

    static void Build(bool alternateApi, bool guest = false)
    {
        if (guest)
        {
            if (System.IO.File.Exists("Assets/MemoryControl.cs") ||
                !System.IO.File.Exists("Assets/Editor/GuestBuild.cs") ||
                Array.IndexOf(Environment.GetCommandLineArgs(), "-localReleaseQA") >= 0)
                throw new InvalidOperationException("Expected Development Guest without automation");
        }
        else if (!System.IO.File.Exists("Assets/MemoryControl.cs"))
            throw new InvalidOperationException("Missing internal measurement host");
        var target=BuildTarget.Android;
        var original=PlayerSettings.GetGraphicsAPIs(target);
        var auto=PlayerSettings.GetUseDefaultGraphicsAPIs(target);
        var alternate=!alternateApi || original[0]==GraphicsDeviceType.Vulkan ?
            GraphicsDeviceType.OpenGLES3 : GraphicsDeviceType.Vulkan;
        Debug.Log($"GB_API default={string.Join(",",original)} auto={auto} trial={alternate}");
        var blit = PlayerSettings.Android.blitType;
        var android = NamedBuildTarget.Android;
        var code = PlayerSettings.GetIl2CppCodeGeneration(android);
        var compact = guest || Array.IndexOf(Environment.GetCommandLineArgs(), "-compactNative") >= 0;
        Debug.Log($"GB_BASE blit={blit} code={code} space={PlayerSettings.colorSpace} strip={PlayerSettings.GetManagedStrippingLevel(android)}");
        try
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
            PlayerSettings.SetGraphicsAPIs(target,new[]{alternate});
            if (compact)
            {
                PlayerSettings.Android.blitType = AndroidBlitType.Never;
                PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
            }
            Debug.Log($"GB_PROFILE blit={PlayerSettings.Android.blitType} code={PlayerSettings.GetIl2CppCodeGeneration(android)} guest={guest}");
            CampaignAndroidBuild.BuildQaApk();
        }
        finally
        {
            if (compact)
            {
                PlayerSettings.Android.blitType = blit;
                PlayerSettings.SetIl2CppCodeGeneration(android, code);
            }
            PlayerSettings.SetGraphicsAPIs(target,original);
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,auto);
            AssetDatabase.SaveAssets();
        }
    }
}
