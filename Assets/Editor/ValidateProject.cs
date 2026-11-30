// One-off project validation, run headless:
//   Unity -batchmode -nographics -projectPath <proj> -executeMethod GroundfireValidate.Validate -quit -logFile <log>
// Prints the URP asset state, GraphicsSettings pipeline, and key PlayerSettings.
// Throws on any failed check so batchmode exits non-zero.
using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class GroundfireValidate
{
    public static void Validate()
    {
        // 1. URP asset must load as a real RenderPipelineAsset (P0-2 check).
        var urp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(
            "Assets/_Groundfire/URP/GroundfireURPAsset.asset");
        Debug.Log("[Validate] URP asset: " + (urp == null ? "NULL <-- FAIL" : urp.GetType().FullName + " name='" + urp.name + "'"));
        if (urp == null) throw new Exception("[Validate] GroundfireURPAsset failed to load as RenderPipelineAsset");

        var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(
            "Assets/_Groundfire/URP/GroundfireRenderer.asset");
        Debug.Log("[Validate] Renderer data: " + (renderer == null ? "NULL <-- FAIL" : renderer.GetType().FullName + " name='" + renderer.name + "'"));
        if (renderer == null) throw new Exception("[Validate] GroundfireRenderer failed to load as ScriptableRendererData");

        var current = GraphicsSettings.currentRenderPipeline;
        Debug.Log("[Validate] GraphicsSettings.currentRenderPipeline: " + (current == null ? "NULL <-- FAIL" : current.GetType().FullName));
        if (current == null) throw new Exception("[Validate] No current render pipeline");

        // The URP asset's renderer list must resolve to the renderer data.
        // (Force-reimport first: a stale import can leave a null list entry
        // if the renderer file's header changed after the URP asset imported.)
        AssetDatabase.ImportAsset("Assets/_Groundfire/URP/GroundfireURPAsset.asset", ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset("Assets/_Groundfire/URP/GroundfireRenderer.asset", ImportAssetOptions.ForceUpdate);
        var urpAsset = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var list = urpAsset.rendererDataList;
        Debug.Log("[Validate] rendererDataList length=" + list.Length +
                  " [0]=" + (list.Length > 0 && list[0] != null ? list[0].GetType().FullName : "NULL <-- FAIL"));
        if (list.Length == 0 || list[0] == null)
            throw new Exception("[Validate] URP asset renderer list entry is null");

        // 2. Player settings that the build depends on.
        // applicationIdentifier is per-platform: the plain getter returns the
        // ACTIVE build target's id (Standalone here), so query Android directly.
        Debug.Log("[Validate] bundleId(Android)=" +
                  PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
        Debug.Log("[Validate] bundleId(active)=" + PlayerSettings.applicationIdentifier);
        Debug.Log("[Validate] enum ints: OpenGLES3=" + (int)GraphicsDeviceType.OpenGLES3 +
                  " Vulkan=" + (int)GraphicsDeviceType.Vulkan +
                  " Metal=" + (int)GraphicsDeviceType.Metal);
        Debug.Log("[Validate] bundleVersion=" + PlayerSettings.bundleVersion);
        Debug.Log("[Validate] minSdk=" + PlayerSettings.Android.minSdkVersion +
                  " targetSdk=" + PlayerSettings.Android.targetSdkVersion);
        Debug.Log("[Validate] scriptingBackend=" +
                  PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
        Debug.Log("[Validate] targetArchitectures=" + PlayerSettings.Android.targetArchitectures);
        // defaultScreenOrientation + activeInputHandler have no PlayerSettings
        // API in Unity 6; both are verified from ProjectSettings.asset
        // (defaultScreenOrientation: 3 = Landscape Left, activeInputHandler: 1
        // = Input System Package).
        Debug.Log("[Validate] orientation/inputHandler: see ProjectSettings.asset (3 / 1)");
        var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        Debug.Log("[Validate] Android graphics APIs: " + string.Join(",", apis));
        if (apis.Length != 2 || apis[0] != GraphicsDeviceType.OpenGLES3 || apis[1] != GraphicsDeviceType.Vulkan)
            throw new Exception("[Validate] Android graphics APIs must be OpenGLES3 then Vulkan");

        if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != "com.jesse.groundfire")
            throw new Exception("[Validate] bundle id mismatch");
        if (PlayerSettings.Android.minSdkVersion != AndroidSdkVersions.AndroidApiLevel26)
            throw new Exception("[Validate] minSdk mismatch");
        if (PlayerSettings.Android.targetSdkVersion != AndroidSdkVersions.AndroidApiLevel35)
            throw new Exception("[Validate] targetSdk mismatch");
        if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            throw new Exception("[Validate] scripting backend is not IL2CPP");
        if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            throw new Exception("[Validate] target architectures is not ARM64-only");

        Debug.Log("[Validate] ALL CHECKS PASSED");
    }
}
