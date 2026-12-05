using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-05 build 124: runtime URP materials for the real GoF2
    /// station meshes — the Vossk station (Vossk homeworld buildings
    /// + Vossk space station) and the Binon station (Terran space
    /// station; "Phinom" in Jesse's dictation — see BUILD124_NOTES.md
    /// for the identification). Built from the staged station diffuse
    /// textures (Resources/Stations/*_tex0.png).
    ///
    /// Mirrors VehicleBuilder.BuildGof2ShipMaterials (same URP Lit
    /// shader, same _BaseMap / _BaseColor / _Metallic / _Smoothness
    /// pattern, same low-metallic rule — the runtime world has no
    /// reflection probes, so high metallic reads black) and the
    /// additive recipe in VehicleTurretSystem (muzzle flash: One/One,
    /// ZWrite off, _SURFACE_TYPE_TRANSPARENT, transparent queue).
    ///
    /// Three materials per station, sharing one texture:
    ///   Base     — URP Lit, diffuse map, white, metallic 0.3 /
    ///              smoothness 0.6. Do NOT set the texture wrap here:
    ///              Binon's UVs run to u = 1.372, so the texture MUST
    ///              stay on Repeat (the .meta default, wrapU/wrapV 1).
    ///              Setting Clamp would smear its edge texels.
    ///   Emissive — URP Lit, diffuse as _BaseMap AND _EmissionMap,
    ///              white _EmissionColor, _EMISSION keyword, registered
    ///              with WorldMaterials so the day/night cycle scales
    ///              the glow like every other city light.
    ///   Lights   — URP Unlit (fallback Lit), diffuse map, additive
    ///              (Blend One One, ZWrite off, transparent queue):
    ///              the lights_add mesh is a set of thin glowing
    ///              strips, so it reads as light, not solid geometry.
    ///              Not day/night registered — it is already pure
    ///              additive light.
    ///
    /// The normal_specular AEIs were decoded for the record but are
    /// NOT staged or wired: GoF2 ships use no normal map, and the
    /// diffuse is the colour authority Jesse asked for.
    /// </summary>
    internal static class StationMaterials
    {
        // Space-station scale: matches the old code-built spine
        // (140 m long), so the GoF2 station reads the same size
        // against the ships as the station it replaces.
        public const float StationScale = 140f;

        // The GoF2 mesh top sits 2 m inside the dock pad (the pad
        // spans local y 6..12, top surface Y = 262), so the hull
        // meets the pad with no floating gap. SpaceEnvironment
        // computes the mesh Y from mesh.bounds.max.y at runtime:
        //   meshY = StationTopLocalY - bounds.max.y * StationScale
        // (Vossk -68.9, Binon -63.8).
        public const float StationTopLocalY = 8f;

        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        public static Material VosskStationBase { get { return Base("VosskStation"); } }
        public static Material VosskStationEmissive { get { return Emissive("VosskStation"); } }
        public static Material VosskStationLights { get { return Lights("VosskStation"); } }
        public static Material BinonStationBase { get { return Base("BinonStation"); } }
        public static Material BinonStationEmissive { get { return Emissive("BinonStation"); } }
        public static Material BinonStationLights { get { return Lights("BinonStation"); } }

        private static Texture2D LoadStationTexture(string station)
        {
            Texture2D tex;
            if (texCache.TryGetValue(station, out tex))
            {
                return tex;
            }
            tex = Resources.Load<Texture2D>("Stations/" + station + "_tex0");
            if (tex == null)
            {
                Debug.LogWarning("[StationMaterials] Station texture not found at Resources/Stations/" + station + "_tex0.");
            }
            texCache.Add(station, tex);
            return tex;
        }

        private static Shader FindLitShader()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[StationMaterials] No URP shader found; station material skipped.");
            }
            return shader;
        }

        private static Material Base(string station)
        {
            string key = "base," + station;
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                return null;
            }
            Texture2D diffuse = LoadStationTexture(station);
            mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
            }
            mat.SetFloat("_Metallic", 0.3f);
            mat.SetFloat("_Smoothness", 0.6f);
            cache.Add(key, mat);
            return mat;
        }

        private static Material Emissive(string station)
        {
            string key = "emissive," + station;
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = FindLitShader();
            if (shader == null)
            {
                return null;
            }
            Texture2D diffuse = LoadStationTexture(station);
            mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
                mat.SetTexture("_EmissionMap", diffuse);
            }
            mat.SetFloat("_Metallic", 0.3f);
            mat.SetFloat("_Smoothness", 0.6f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.white);
            cache.Add(key, mat);
            WorldMaterials.RegisterGlow(mat, Color.white);
            return mat;
        }

        private static Material Lights(string station)
        {
            string key = "lights," + station;
            Material mat;
            if (cache.TryGetValue(key, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = FindLitShader();
            }
            if (shader == null)
            {
                return null;
            }
            Texture2D diffuse = LoadStationTexture(station);
            mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            cache.Add(key, mat);
            return mat;
        }
    }
}
