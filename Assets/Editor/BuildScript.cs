// Groundfire headless Android build script.
// Run from the command line:
//   Unity -batchmode -nographics -projectPath <proj> -executeMethod GroundfireBuild.BuildAndroid -quit -logFile <log>
// Optional arg: -outputPath <path> (default: ~/workspace/your_files/gof2_ground/Groundfire-Android-v1.apk)
// No EditorBuildSettings.asset is needed: the scene list is explicit by path.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class GroundfireBuild
{
    private const string DefaultOutputPath =
        "/home/hatch/workspace/your_files/gof2_ground/Groundfire-Android-v1.apk";

    private static string GetArg(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name) return args[i + 1];
        }
        return null;
    }

    public static void BuildAndroid()
    {
        string outputPath = GetArg("-outputPath") ?? DefaultOutputPath;
        Debug.Log("[GroundfireBuild] Output: " + outputPath);

        // Deterministic player settings for the Android build (mirrors DESIGN.md).
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.jesse.groundfire");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        // GLES3 only for v1 (Vulkan dropped: it doubles the shader variant
        // count and the first-build compile time; GLES3 runs on all target
        // devices. Re-add GraphicsDeviceType.Vulkan here to restore it.)
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.bundleVersionCode = 6;
        PlayerSettings.bundleVersion = "1.2.0";
        PlayerSettings.productName = "Groundfire";

        string[] scenes = { "Assets/_Groundfire/Scenes/MainScene.unity" };
        foreach (string scene in scenes)
        {
            if (!File.Exists(Path.Combine(Application.dataPath, scene.Substring("Assets/".Length))))
                throw new Exception("[GroundfireBuild] Scene missing: " + scene);
        }

        string dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.Development
        };

        Debug.Log("[GroundfireBuild] Starting BuildPipeline.BuildPlayer (Development, IL2CPP, ARM64)...");
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log($"[GroundfireBuild] Result={summary.result} Size={summary.totalSize} bytes Errors={summary.totalErrors} Warnings={summary.totalWarnings} Duration={summary.totalTime}");

        if (summary.result != BuildResult.Succeeded)
            throw new Exception("[GroundfireBuild] BUILD FAILED: " + summary.result);
        Debug.Log("[GroundfireBuild] BUILD SUCCEEDED: " + outputPath);
    }

    // Pre-Export setup for Unity Build Automation (the current DevOps dashboard
    // has no "custom build method" option — the default build always runs).
    // Sets the same player settings as BuildAndroid plus the scene list, then
    // RETURNS: Build Automation runs the default build afterwards. Do NOT call
    // BuildPlayer here — BuildAndroid does a full build itself, and the default
    // build would then run a second time. The project's Build Settings scene
    // list is empty (BuildAndroid carries its own explicit list), so without
    // this the default cloud build would build zero scenes.
    public static void PrepareAndroidBuild()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.jesse.groundfire");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.bundleVersionCode = 6;
        PlayerSettings.bundleVersion = "1.2.0";
        PlayerSettings.productName = "Groundfire";
        // 2026-11-30 (Jesse: "the apk icon didn't change") — the
        // G-emblem icon was never wired in, so cloud build #1
        // shipped Unity's default icon. The 512 icon now lives in
        // the project; set it explicitly so the cloud build carries it.
        Texture2D appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Groundfire/AppIcon/groundfire-icon-512.png");
        if (appIcon == null)
        {
            Debug.LogError("[GroundfireBuild] App icon missing: Assets/_Groundfire/AppIcon/groundfire-icon-512.png");
        }
        else
        {
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new Texture2D[] { appIcon });
        }
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/_Groundfire/Scenes/MainScene.unity", true)
        };
        Debug.Log("[GroundfireBuild] PrepareAndroidBuild: settings + MainScene ready for the default build.");
    }
}
