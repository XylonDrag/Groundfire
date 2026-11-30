// One-off repair for the hand-written URP .asset files (2026-11-27).
// The hand-written files were missing k_AssetVersion / m_RendererType, so
// UniversalRenderPipelineAsset.OnAfterDeserialize() treated the asset as
// pre-v5 Custom-renderer and nulled m_RendererDataList[0] on every load
// (and m_MSAA: 1 means Disabled, not 2x; m_MainLightRenderingMode: 0 means
// the main light was disabled; m_ShadowCascades was the legacy field name).
// This recreates both assets through URP's own factory path and copies the
// serialized state onto the EXISTING assets, so their .meta GUIDs (and the
// GraphicsSettings / QualitySettings references to them) are preserved.
// Run: Unity -batchmode -nographics -projectPath <proj>
//        -executeMethod FixURPAssets.Fix -quit -logFile <log>
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class FixURPAssets
{
    private const string UrpPath = "Assets/_Groundfire/URP/GroundfireURPAsset.asset";
    private const string RendererPath = "Assets/_Groundfire/URP/GroundfireRenderer.asset";

    private static void SetInt(SerializedObject so, string name, int value)
    {
        var p = so.FindProperty(name);
        if (p == null) throw new System.Exception("[FixURP] no property " + name);
        p.intValue = value;
    }

    private static void SetBool(SerializedObject so, string name, bool value)
    {
        var p = so.FindProperty(name);
        if (p == null) throw new System.Exception("[FixURP] no property " + name);
        p.boolValue = value;
    }

    private static void SetFloat(SerializedObject so, string name, float value)
    {
        var p = so.FindProperty(name);
        if (p == null) throw new System.Exception("[FixURP] no property " + name);
        p.floatValue = value;
    }

    public static void Fix()
    {
        var existingRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (existingRenderer == null) throw new System.Exception("[FixURP] existing renderer not found");
        var existingUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpPath);
        if (existingUrp == null) throw new System.Exception("[FixURP] existing URP asset not found");

        // 1. Fresh renderer via URP's own creation path.
        var freshRenderer = ScriptableObject.CreateInstance<UniversalRendererData>();
        var defaultPost = AssetDatabase.LoadAssetAtPath<PostProcessData>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        if (defaultPost == null) throw new System.Exception("[FixURP] default PostProcessData not found");
        freshRenderer.postProcessData = defaultPost;
        ResourceReloader.ReloadAllNullIn(freshRenderer, UniversalRenderPipelineAsset.packagePath);
        EditorUtility.CopySerialized(freshRenderer, existingRenderer);
        EditorUtility.SetDirty(existingRenderer);
        Debug.Log("[FixURP] renderer recreated onto existing asset");

        // 2. Fresh URP asset via the official factory, pointing at the existing renderer.
        var freshUrp = UniversalRenderPipelineAsset.Create(existingRenderer);
        var so = new SerializedObject(freshUrp);
        SetBool(so, "m_SupportsHDR", true);
        SetInt(so, "m_MSAA", 2);                       // MsaaQuality: Disabled=1, 2x=2
        SetInt(so, "m_MainLightRenderingMode", 1);      // PerPixel (0 = Disabled)
        SetBool(so, "m_MainLightShadowsSupported", false);
        SetInt(so, "m_MainLightShadowmapResolution", 1024);
        SetInt(so, "m_AdditionalLightsRenderingMode", 1); // PerPixel
        SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
        SetBool(so, "m_AdditionalLightShadowsSupported", false);
        SetInt(so, "m_AdditionalLightsShadowmapResolution", 1024);
        SetFloat(so, "m_ShadowDistance", 50f);
        SetInt(so, "m_ShadowCascadeCount", 1);
        SetBool(so, "m_UseSRPBatcher", true);
        SetBool(so, "m_SupportsDynamicBatching", false);
        SetFloat(so, "m_RenderScale", 1f);
        so.ApplyModifiedProperties();
        EditorUtility.CopySerialized(freshUrp, existingUrp);
        EditorUtility.SetDirty(existingUrp);

        AssetDatabase.SaveAssets();
        Debug.Log("[FixURP] URP asset recreated onto existing asset");
        Debug.Log("[FixURP] DONE");
    }
}
