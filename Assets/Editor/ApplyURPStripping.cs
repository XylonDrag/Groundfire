// One-off: disable URP features the game does not use, to cut the shader
// variant count for the Android build. Each disabled keyword halves the
// variant set of the shaders that use it. Verified against the project:
//  - Additional lights: scene has exactly ONE light (directional sun,
//    m_Type 1); no code creates point/spot lights. Safe to disable.
//  - Terrain holes: TerrainGenerator.cs says "No terrain holes".
//  - Light cookies: no code or asset uses them.
//  - Mixed lighting / lightmaps: runtime-generated world, no baked lightmaps.
// Fog is USED by the scene (RenderSettings m_Fog 1) - left enabled.
// HDR / MSAA / main light are kept (visual identity).
// Run: Unity -batchmode -nographics -projectPath <proj>
//      -executeMethod ApplyURPStripping.Apply -quit -logFile <log>
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class ApplyURPStripping
{
    public static void Apply()
    {
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
            "Assets/_Groundfire/URP/GroundfireURPAsset.asset");
        if (urp == null)
            throw new System.Exception("[ApplyURPStripping] URP asset not found");
        var so = new SerializedObject(urp);
        SetInt(so, "m_AdditionalLightsRenderingMode", 0);
        SetInt(so, "m_SupportsTerrainHoles", 0);
        SetInt(so, "m_SupportsLightCookies", 0);
        SetInt(so, "m_MixedLightingSupported", 0);
        // Keyword prefiltering for features the game definitively does not
        // use (renderer has no RendererFeatures, DefaultVolumeProfile has
        // zero components, no XR/VR): each 0 strips that keyword's variants.
        SetInt(so, "m_PrefilterXRKeywords", 0);
        SetInt(so, "m_PrefilterDebugKeywords", 0);
        SetInt(so, "m_PrefilterSSAODepthNormals", 0);
        SetInt(so, "m_PrefilterSSAOSourceDepthLow", 0);
        SetInt(so, "m_PrefilterSSAOSourceDepthMedium", 0);
        SetInt(so, "m_PrefilterSSAOSourceDepthHigh", 0);
        SetInt(so, "m_PrefilterSSAOInterleaved", 0);
        SetInt(so, "m_PrefilterSSAOBlueNoise", 0);
        SetInt(so, "m_PrefilterSSAOSampleCountLow", 0);
        SetInt(so, "m_PrefilterSSAOSampleCountMedium", 0);
        SetInt(so, "m_PrefilterSSAOSampleCountHigh", 0);
        SetInt(so, "m_PrefilterDBufferMRT1", 0);
        SetInt(so, "m_PrefilterDBufferMRT2", 0);
        SetInt(so, "m_PrefilterDBufferMRT3", 0);
        SetInt(so, "m_PrefilterSoftShadowsQualityLow", 0);
        SetInt(so, "m_PrefilterSoftShadowsQualityMedium", 0);
        SetInt(so, "m_PrefilterSoftShadowsQualityHigh", 0);
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("[ApplyURPStripping] Applied: additionalLights=Disabled, terrainHoles=0, lightCookies=0, mixedLighting=0, prefilter XR/Debug/SSAO/DBuffer/SoftShadowQuality=0");
    }

    private static void SetInt(SerializedObject so, string name, int value)
    {
        var p = so.FindProperty(name);
        if (p == null)
            throw new System.Exception("[ApplyURPStripping] Property not found: " + name);
        p.intValue = value;
        Debug.Log("[ApplyURPStripping] " + name + " = " + value);
    }
}
