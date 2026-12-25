using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// Only installed into a disposable SDK host. The upload export has no QA telemetry.
internal static class ReleaseExport
{
    public static void Run()
    {
        var android = NamedBuildTarget.Android;
        string path = Environment.GetEnvironmentVariable("GB_EXPORT");
        string variant = Environment.GetEnvironmentVariable("GB_VARIANT");
        bool probe = variant == "probe";
        if ((!probe && variant != "upload") || string.IsNullOrEmpty(path) || Directory.Exists(path) ||
            EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android ||
            PlayerSettings.GetApplicationIdentifier(android) != "com.midflow.ghostbubble" ||
            PlayerSettings.bundleVersion != "2.0.0" || PlayerSettings.Android.bundleVersionCode < 1 ||
            PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP ||
            PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64 ||
            !File.Exists("Assets/Editor/GuestBuild.cs") || File.Exists("Assets/MemoryControl.cs"))
            throw new BuildFailedException("Expected isolated relaunch host, explicit variant and fresh output");
        var scenes = EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
        if (!scenes.Select(s=>Path.GetFileNameWithoutExtension(s)).SequenceEqual(new[]{"menu","map","game"}))
            throw new BuildFailedException("Unexpected scenes");
        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.allowDebugging = false;
        EditorUserBuildSettings.buildAppBundle = !probe;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.Android.minifyRelease = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
        PlayerSettings.Android.blitType = AndroidBlitType.Never;
        PlayerSettings.SetIl2CppCodeGeneration(android,Il2CppCodeGeneration.OptimizeSize);
        var project=Environment.GetEnvironmentVariable("GB_INTERNAL_PGS_ID");
        bool internalPlay=!string.IsNullOrEmpty(project);
        bool sandbox=Environment.GetEnvironmentVariable("GB_TEST_CHECKOUT")=="1";
        bool commerce=Environment.GetEnvironmentVariable("GB_COMMERCE_QA")=="1";
        if (commerce && (!sandbox || !File.Exists("Assets/PlayCatalog.cs") || File.Exists("Assets/PlayerBridge.cs")))
            throw new BuildFailedException("Expected isolated checkout host");
        bool preview=Environment.GetEnvironmentVariable("GB_PLAYER_PREVIEW")=="1";
        bool live=Environment.GetEnvironmentVariable("GB_PRODUCTION_COMMERCE")=="1";
        bool production=Environment.GetEnvironmentVariable("GB_PRODUCTION_FREE")=="1";
        bool rc=Environment.GetEnvironmentVariable("GB_INTERNAL_RC")=="1";
        bool season=Environment.GetEnvironmentVariable("GB_INTERNAL_TET")=="1";
        if((season || live)!=File.Exists("Assets/TetPlay.cs") || (season && (!rc ||
            Environment.GetEnvironmentVariable("GB_QA_TET")!="1" ||
            !File.Exists("Assets/Resources/SeasonVerification.txt") ||
            !File.Exists("Assets/SeasonReceipts.cs"))))
            throw new BuildFailedException("Tết checkout requires the dedicated Internal test host");
        if (rc && (live || production || preview || probe || !commerce || !sandbox || !internalPlay ||
            !File.Exists("Assets/Editor/ReleaseArt.cs") || !File.Exists("Assets/PlayBridge.cs") ||
            File.Exists("Assets/Resources/PlayGamesSettings.asset") ||
            new[]{"ProductionShop","ProductionCatalog","PlayLicense","QaGuide","CupProbe","PairProbe"}
                .Any(name=>File.Exists("Assets/"+name+".cs"))))
            throw new BuildFailedException("Expected clean Internal host with isolated test commerce");
        if (live && (production || preview || sandbox || commerce || probe || !internalPlay ||
            !File.Exists("Assets/ProductionCatalog.cs") || !File.Exists("Assets/ProductionShop.cs") ||
            !File.Exists("Assets/PlayLicense.cs") || !File.Exists("Assets/PlayBridge.cs") ||
            File.Exists("Assets/PlayerBridge.cs") || File.Exists("Assets/Editor/IntegrationChecks.cs")))
            throw new BuildFailedException("Expected isolated commercial host");
        if (production && (preview || sandbox || commerce || probe || !internalPlay ||
            !File.Exists("Assets/PlayerBridge.cs") || File.Exists("Assets/PlayBridge.cs") ||
            File.Exists("Assets/PlayCatalog.cs") || File.Exists("Assets/PlayWallet.cs")))
            throw new BuildFailedException("Expected isolated free production host");
        if (preview && (!internalPlay || sandbox || !File.Exists("Assets/PlayerBridge.cs") || File.Exists("Assets/PlayBridge.cs")))
            throw new BuildFailedException("Expected isolated preview host");
        if (sandbox && !internalPlay) throw new BuildFailedException("PGS required");
        if (internalPlay)
        {
            const string asset="Assets/Resources/PlayGamesSettings.asset";
            if (probe || project.Length<6 || project.Length>19 || project[0]=='0' ||
                project.Any(ch=>ch<'0' || ch>'9') || (sandbox && File.Exists(asset) ? PlayerSettings.Android.bundleVersionCode!=2
                    : PlayerSettings.Android.bundleVersionCode!=1 || File.Exists(asset)))
                throw new BuildFailedException("Expected a fresh isolated host and numeric Play Games project");
            if (sandbox && File.Exists(asset))
            {
                if (GooglePlayGames.PlayGamesSettings.LoadInstance().AppId!=project)
                    throw new BuildFailedException("Wrong PGS host");
            }
            else
            {
                Directory.CreateDirectory("Assets/Resources");
                AssetDatabase.Refresh();
                var settings=ScriptableObject.CreateInstance<GooglePlayGames.PlayGamesSettings>();
                settings.AppId=project;
                AssetDatabase.CreateAsset(settings,asset);
                AssetDatabase.SaveAssets();
            }
            PlayerSettings.Android.bundleVersionCode=season ? (Environment.GetEnvironmentVariable("GB_INTERNAL_TET_CODE")=="16" ? 16 : 15) : rc ? 14 : live ? 18 : production ? 9 : commerce ? 8 : preview ? 4 : sandbox ? 3 : 2;
        }
        bool sideBySide=Environment.GetEnvironmentVariable("GB_QA05")=="1";
        if(sideBySide)
        {
            if(!probe || internalPlay || live || production || commerce || preview || sandbox ||
                (!Application.dataPath.EndsWith("/Builds/G04/sdk/Assets") && !File.Exists("Assets/Editor/ReleaseArt.cs")) ||
                !File.Exists("Assets/QaGuide.cs") || File.Exists("Assets/Resources/PlayGamesSettings.asset"))
                throw new BuildFailedException("Side-by-side QA requires a clean unbound guest host");
            PlayerSettings.SetApplicationIdentifier(android,"com.midflow.ghostbubble.qa");
            PlayerSettings.productName="Ghost Bubble QA";
            PlayerSettings.Android.bundleVersionCode=12;
        }
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=scenes, target=BuildTarget.Android, locationPathName=path,
            options=BuildOptions.AcceptExternalModificationsToPlayer,
            extraScriptingDefines=sideBySide ? new[]{"GB_QA05"} : probe ? new[]{"GB_RELEASE_PROBE"} :
                live ? new[]{"GB_PRODUCTION_COMMERCE"} :
                production ? new[]{"GB_PRODUCTION_FREE"} :
                preview ? new[]{"GB_INTERNAL_PLAY","GB_PLAYER_PREVIEW"} :
                sandbox ? new[]{"GB_INTERNAL_PLAY","GB_TEST_CHECKOUT"} :
                internalPlay ? new[]{"GB_INTERNAL_PLAY"} : Array.Empty<string>()
        }).summary;
        if (result.result!=BuildResult.Succeeded || result.totalErrors!=0 ||
            (result.options & (BuildOptions.Development|BuildOptions.AllowDebugging))!=0)
            throw new BuildFailedException("Release export failed");
        Debug.Log($"GB_RELEASE {variant} GLES3 ARM64 IL2CPP {result.options}");
    }
}
