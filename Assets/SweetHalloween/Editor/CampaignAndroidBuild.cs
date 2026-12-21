using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class CampaignAndroidBuild
{
    [MenuItem("Tools/Best Halloween Bubble Shooter/Apply branding")]
    public static void ApplyBranding()
    {
        const string iconPath = "Assets/SweetHalloween/Textures/icons/BestHalloweenBubbleShooter.png";
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
        if (icon == null)
            throw new BuildFailedException("The Best Halloween Bubble Shooter launcher icon is missing.");

        PlayerSettings.productName = "Ghost Bubble Halloween Shooter";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.midflow.ghostbubble");
        PlayerSettings.bundleVersion = "2.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.Android.minifyRelease = true;
        var target = NamedBuildTarget.Android;
        foreach (var kind in new[] { AndroidPlatformIconKind.Legacy, AndroidPlatformIconKind.Round, AndroidPlatformIconKind.Adaptive })
        {
            var slots = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var slot in slots)
                slot.SetTextures(kind == AndroidPlatformIconKind.Adaptive ? new[] { icon, icon } : new[] { icon });
            PlayerSettings.SetPlatformIcons(target, kind, slots);
        }
        AssetDatabase.SaveAssets();
    }

    public static void BuildQaApk()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("Start Unity with -buildTarget Android to build the campaign APK.");

        if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != "com.midflow.ghostbubble")
            throw new BuildFailedException("Unexpected Android identifier for relaunch.");
        var arguments = Environment.GetCommandLineArgs();
        int outputOption = Array.IndexOf(arguments, "-campaignApkOutput");
        if (outputOption < 0 || outputOption + 1 >= arguments.Length)
            throw new BuildFailedException("Pass -campaignApkOutput followed by the APK path.");
        string output = System.IO.Path.GetFullPath(arguments[outputOption + 1]);
        if (!output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new BuildFailedException("Provide a new .apk output path for the campaign build.");

        bool development = Array.IndexOf(arguments,"-localReleaseQA")<0;
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = output,
            target = BuildTarget.Android,
            options = development ? BuildOptions.Development : BuildOptions.None,
            extraScriptingDefines = development ? new[] { "GHOST_BUBBLE_CAMPAIGN_QA" } : Array.Empty<string>()
        };

        bool wasBundle = EditorUserBuildSettings.buildAppBundle;
        bool wasSigned = PlayerSettings.Android.useCustomKeystore;
        // QA builds use the checked-in branding and must not rewrite PlayerSettings.
        var expectedScenes = new[] { "menu", "map", "game" };
        if (!options.scenes.Select(scene => System.IO.Path.GetFileNameWithoutExtension(scene)).SequenceEqual(expectedScenes))
            throw new BuildFailedException("Unexpected campaign scene order.");
        try
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result != BuildResult.Succeeded || summary.totalErrors != 0 || !File.Exists(output))
                throw new BuildFailedException($"Campaign APK build {summary.result} with {summary.totalErrors} errors.");
            Debug.Log($"CAMPAIGN_APK succeeded: {new FileInfo(output).Length} bytes, {summary.totalWarnings} warnings, {output}");
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = wasBundle;
            PlayerSettings.Android.useCustomKeystore = wasSigned;
        }
    }
}
