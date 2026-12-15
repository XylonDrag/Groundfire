// One-off: build a ShaderVariantCollection (SVC) with ONLY the variants the
// game actually uses, and move Lit/Unlit/TerrainLit out of Always Included
// Shaders so Unity stops compiling their full variant sets (~147k variants,
// ~12h on this machine). The SVC + PreloadedShaders keeps the shaders in
// the build (Shader.Find still resolves them at runtime) with only the
// listed variants.
//
// Material features actually used (verified from code, 2026-11-27):
//  - Only 3 shaders via Shader.Find: URP/Lit, URP/Unlit, URP/Terrain/Lit
//    (+ Hidden/InternalErrorShader fallback). No other shaders in code.
//  - NO SetTexture calls anywhere: no normal maps, no metallic/gloss maps,
//    no emission maps, no base maps. Only _BaseColor/_Color scalars and
//    _Metallic/_Smoothness scalars.
//  - Transparency: VehicleWeapon tracers use Unlit transparent (additive
//    One/One and alpha SrcAlpha/OneMinusSrcAlpha, _ZWrite 0). Lit is the
//    fallback for Unlit, so Lit needs transparent variants too.
//  - Fog: scene RenderSettings m_Fog 1, linear (m_FogMode 1).
//  - Shadows: OFF (URP asset main + additional shadows 0). No lightmaps
//    (runtime world), no additional lights (one directional sun only),
//    no light cookies, no terrain holes.
// To be safe the SVC OVER-includes: it covers normal/metallic/emission map
// keywords and receive-shadows even though the code does not use them, so a
// missed material still renders. It deliberately excludes main-light shadow,
// additional-light, lightmap and shadowmask keywords (those features are
// disabled in the URP asset, so those variants can never be selected).
// Run: Unity -batchmode -nographics -projectPath <proj>
//      -executeMethod BuildShaderVariantCollection.Build -quit -logFile <log>
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildShaderVariantCollection
{
    public static void Build()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        Shader terrainLit = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (lit == null || unlit == null || terrainLit == null)
            throw new System.Exception("[SVC] A required shader was not found (Lit/Unlit/TerrainLit).");

        var svc = new ShaderVariantCollection();
        // Surface configurations (mutually exclusive groups).
        var surfaceSets = new List<string[]>
        {
            new string[] { },                                          // opaque
            new string[] { "_SURFACE_TYPE_TRANSPARENT" },              // alpha blend
            new string[] { "_SURFACE_TYPE_TRANSPARENT", "_ALPHAPREMULTIPLY_ON" }, // additive/premultiply
            new string[] { "_ALPHATEST_ON" },                          // cutout (not used, safety)
        };
        // Optional single keywords toggled independently.
        var optionalKeywords = new string[]
        {
            "FOG_LINEAR", "_RECEIVE_SHADOWS_OFF",
            "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_EMISSION",
            // Build #392: Terran infill is GPU-instanced
            // (DrawMeshInstanced). Without INSTANCING_ON
            // variants in this collection the instanced
            // draws render nothing on device while their
            // colliders stay live (invisible buildings).
            "INSTANCING_ON",
        };
        // PassType values are the Unity 6 enum (verified by ListPassTypes):
        // URP forward passes are PassType.ScriptableRenderPipeline (13).
        // AUDIT FIX (v2, 2026-11-28): Unlit's forward pass carries NO
        // LightMode tag and maps to PassType.Normal (0), NOT 13 — the v1
        // SVC only probed 13, so Unlit forward variants (incl. the
        // tracers' _SURFACE_TYPE_TRANSPARENT, VehicleWeapon.cs:105) were
        // missing entirely and every Unlit material rendered magenta.
        // Probed and proven in-editor: Unlit pass 0 accepts base /
        // FOG_LINEAR / _SURFACE_TYPE_TRANSPARENT / +FOG / _ALPHATEST_ON;
        // pass 14 (ScriptableRenderPipelineDefaultUnlit) does not exist
        // for any of these shaders; _ALPHAPREMULTIPLY_ON is not a keyword
        // of Unlit at all. The explicit block below adds the Unlit
        // pass-0 variants the game actually uses.
        var passTypes = new PassType[]
        {
            PassType.ScriptableRenderPipeline,
            PassType.ShadowCaster,
            PassType.Meta,
        };
        Shader[] shaders = { lit, unlit, terrainLit };
        int added = 0;
        int combos = 1 << optionalKeywords.Length;
        foreach (Shader shader in shaders)
        {
            foreach (PassType pass in passTypes)
            {
                // Probe: skip this pass type if the shader does not have it.
                bool hasPass = true;
                try
                {
                    svc.Add(new ShaderVariantCollection.ShaderVariant(shader, pass, new string[] { }));
                    added++;
                }
                catch (System.ArgumentException)
                {
                    hasPass = false;
                    Debug.Log("[SVC] " + shader.name + " has no pass type " + pass + " - skipped.");
                }
                if (!hasPass) continue;
                // Only the forward (SRP) pass carries the material keywords
                // (surface/fog/maps). ShadowCaster/Meta reject keywords they
                // do not define, so they get only the base variant above.
                if (pass != PassType.ScriptableRenderPipeline) continue;
                foreach (string[] surface in surfaceSets)
                {
                    for (int mask = 0; mask < combos; mask++)
                    {
                        var keywords = new List<string>(surface);
                        for (int i = 0; i < optionalKeywords.Length; i++)
                            if ((mask & (1 << i)) != 0) keywords.Add(optionalKeywords[i]);
                        try
                        {
                            svc.Add(new ShaderVariantCollection.ShaderVariant(shader, pass, keywords.ToArray()));
                            added++;
                        }
                        catch (System.ArgumentException)
                        {
                            // Keyword combination is not a real variant of
                            // this shader (e.g. a keyword the shader lacks);
                            // skip it - it could never be selected at runtime.
                        }
                    }
                }
            }
        }
        // Unlit forward pass (PassType.Normal = 0): the variants the game
        // actually uses — opaque base (VehicleBuilder/TownBuilder/ObjectiveMarker),
        // transparent surface (VehicleWeapon tracers + muzzle flash, which
        // enables _SURFACE_TYPE_TRANSPARENT at runtime), each with and
        // without FOG_LINEAR (scene fog is linear and on), plus cutout.
        string[][] unlitForwardSets = {
            new string[] { },
            new string[] { "FOG_LINEAR" },
            new string[] { "_SURFACE_TYPE_TRANSPARENT" },
            new string[] { "_SURFACE_TYPE_TRANSPARENT", "FOG_LINEAR" },
            new string[] { "_ALPHATEST_ON" },
            new string[] { "_ALPHATEST_ON", "FOG_LINEAR" },
        };
        foreach (string[] kw in unlitForwardSets)
        {
            try
            {
                svc.Add(new ShaderVariantCollection.ShaderVariant(unlit, PassType.Normal, kw));
                added++;
                Debug.Log("[SVC] Unlit forward variant added: " + string.Join(" ", kw));
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[SVC] Unlit forward variant REJECTED (" + string.Join(" ", kw) + "): " + ex.Message);
            }
        }
        string path = "Assets/_Groundfire/GroundfireVariants.shadervariants";
        AssetDatabase.CreateAsset(svc, path);
        AssetDatabase.SaveAssets();
        Debug.Log("[SVC] Created " + path + " with " + added + " variant entries.");

        // 2026-11-29 cities rework: the sunset sky uses the built-in
        // Procedural skybox (RenderSettings.skybox in WorldTheme). It is
        // NOT one of the 3 URP shaders above, so it gets its own block:
        // probe every PassType (the skybox pass has no LightMode tag, so
        // the SRP probe above would miss it) and add the sun-disk
        // variants for the pass(es) that stick. Fully defensive — a
        // missing skybox shader must never fail the SVC build; the game
        // falls back to a solid sunset background at runtime.
        try
        {
            Shader skybox = Shader.Find("Skybox/Procedural");
            if (skybox == null)
            {
                Debug.LogWarning("[SVC] Skybox/Procedural shader not found; sunset sky will use the solid fallback.");
            }
            else
            {
                string[][] skyboxKeywordSets = {
                    new string[] { },
                    new string[] { "_SUNDISK_NONE" },
                    new string[] { "_SUNDISK_SIMPLE" },
                    new string[] { "_SUNDISK_HIGH_QUALITY" },
                };
                foreach (PassType pass in System.Enum.GetValues(typeof(PassType)))
                {
                    foreach (string[] kw in skyboxKeywordSets)
                    {
                        try
                        {
                            svc.Add(new ShaderVariantCollection.ShaderVariant(skybox, pass, kw));
                            added++;
                            Debug.Log("[SVC] Skybox variant added: pass " + pass + " keywords [" + string.Join(" ", kw) + "]");
                        }
                        catch (System.ArgumentException)
                        {
                            // Not a real variant of this shader; skip.
                        }
                    }
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[SVC] Skybox variants added; total entries now " + added + ".");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[SVC] Skybox variant block failed (sunset sky falls back to solid colour): " + ex.Message);
        }

        // Add the SVC to Preloaded Shaders. Always Included Shaders keeps
        // ONLY the UI shaders (see below) — the URP shaders (Lit/Unlit/
        // TerrainLit) stay out of here; the SVC covers them.
        // FIX (v3, 2026-11-28): do NOT clear Always Included Shaders.
        // v1/v2 emptied it, which stripped the UI shaders (UI/Default,
        // UI/Default Font). They are used by every Canvas Image/Text the
        // game builds at runtime — including the main menu's fullscreen
        // backdrop — are referenced by no asset and are not in the SVC, so
        // the v2 phone test showed a solid magenta screen with no menu text:
        // the backdrop rendered with the missing-shader fallback. These are
        // tiny shaders with almost no variants; keeping them costs nothing.
        Shader uiDefault = Shader.Find("UI/Default");
        Shader uiDefaultFont = Shader.Find("UI/Default Font");
        Shader spritesDefault = Shader.Find("Sprites/Default");
        if (uiDefault == null || uiDefaultFont == null || spritesDefault == null)
            throw new System.Exception("[SVC] A required UI shader was not found (UI/Default, UI/Default Font, Sprites/Default).");
        Object gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        if (gs == null)
            throw new System.Exception("[SVC] GraphicsSettings.asset not found");
        var so = new SerializedObject(gs);
        SerializedProperty preloaded = so.FindProperty("m_PreloadedShaders");
        if (preloaded == null)
            throw new System.Exception("[SVC] m_PreloadedShaders property not found");
        preloaded.arraySize = 1;
        preloaded.GetArrayElementAtIndex(0).objectReferenceValue = svc;
        SerializedProperty always = so.FindProperty("m_AlwaysIncludedShaders");
        if (always == null)
            throw new System.Exception("[SVC] m_AlwaysIncludedShaders property not found");
        always.arraySize = 3;
        always.GetArrayElementAtIndex(0).objectReferenceValue = uiDefault;
        always.GetArrayElementAtIndex(1).objectReferenceValue = uiDefaultFont;
        always.GetArrayElementAtIndex(2).objectReferenceValue = spritesDefault;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        Debug.Log("[SVC] PreloadedShaders set to the SVC; AlwaysIncludedShaders set to UI/Default, UI/Default Font, Sprites/Default.");
    }
}
