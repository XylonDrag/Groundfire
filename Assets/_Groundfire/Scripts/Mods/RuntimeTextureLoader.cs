using System.IO;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Runtime texture/material builder (Groundfire mod system, 2026-11-28).
    /// Loads PNG/JPG bytes with Texture2D.LoadImage and Galaxy on Fire 2
    /// .aei textures with AeiImporter, then builds a URP Lit material
    /// from whatever maps are present. Any map may be missing — missing
    /// maps fall back to scalars and never crash the load.
    ///
    /// URP Lit mapping (same as the built-in DeLorean material):
    ///   Base Map        = diffuse
    ///   Normal Map      = normal map (_BumpMap + _NORMALMAP keyword)
    ///   MetallicGlossMap= composed at runtime: R = metallic,
    ///                     A = 1 - roughness (or ORM: R = B metallic,
    ///                     A = 1 - G roughness)
    ///   Occlusion Map   = ao (or ORM R channel — ORM is only used for
    ///                     occlusion when no dedicated ao map exists)
    ///   _Metallic/_Smoothness scalars are used only when no metallic
    ///   or roughness map exists at all.
    ///
    /// The normal-specular AEI packing (alpha = specular, see
    /// converter_extraction.md §2.7) is data, not transparency: the
    /// alpha channel is never treated as transparency here.
    /// </summary>
    public static class RuntimeTextureLoader
    {
        /// <summary>
        /// Loads one texture from a file path. .png/.jpg go through
        /// Texture2D.LoadImage; .aei goes through AeiImporter. Returns
        /// null (and logs) on any failure — callers must null-check.
        /// </summary>
        public static Texture2D LoadTexture(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext == ".aei")
                {
                    return AeiImporter.LoadAei(bytes);
                }
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    Debug.LogWarning("[RuntimeTextureLoader] LoadImage failed for " + path);
                    Object.Destroy(tex);
                    return null;
                }
                tex.name = Path.GetFileNameWithoutExtension(path);
                return tex;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[RuntimeTextureLoader] Failed to load texture " + path + ": " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// Builds a fresh (never shared/cached) URP Lit material from the
        /// given maps; any argument may be null. <paramref name="shader"/>
        /// must be a URP Lit shader (use VehicleBuilder.FindLitShader());
        /// if it is null the shared fallback lookup is used instead.
        /// Returns null only when no usable shader exists.
        /// </summary>
        public static Material BuildVehicleMaterial(Texture2D diffuse, Texture2D normal,
            Texture2D metallic, Texture2D roughness, Texture2D ao, Texture2D orm,
            Shader shader)
        {
            if (shader == null)
            {
                shader = VehicleBuilder.FindLitShader();
            }
            if (shader == null)
            {
                Debug.LogError("[RuntimeTextureLoader] No usable shader found (URP Lit/Unlit missing).");
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
            }
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }

            Texture2D metallicGloss = ComposeMetallicGloss(metallic, roughness, orm);
            if (metallicGloss != null)
            {
                mat.SetTexture("_MetallicGlossMap", metallicGloss);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat("_Smoothness", 1f);
            }
            else
            {
                // No metallic/roughness data at all: brushed-metal look.
                mat.SetFloat("_Metallic", 0.9f);
                mat.SetFloat("_Smoothness", 0.6f);
            }

            Texture2D occlusion = ao;
            if (occlusion == null && orm != null)
            {
                occlusion = ExtractChannel(orm, 0);
            }
            if (occlusion != null)
            {
                mat.SetTexture("_OcclusionMap", occlusion);
            }
            return mat;
        }

        /// <summary>
        /// Composes a URP MetallicGlossMap (R = metallic, A = smoothness
        /// = 1 - roughness) from a metallic map and a roughness map.
        /// If only an ORM map is given (R = AO, G = roughness,
        /// B = metallic), it is used instead. Returns null when no
        /// metallic/roughness source exists. The result is a fresh
        /// readable Texture2D; the caller owns it (it lives on the
        /// material, so it is freed with the material's GameObject).
        /// </summary>
        public static Texture2D ComposeMetallicGloss(Texture2D metallic,
            Texture2D roughness, Texture2D orm)
        {
            Texture2D metalSrc = metallic;
            Texture2D roughSrc = roughness;
            if (metalSrc == null && roughSrc == null && orm != null)
            {
                // ORM packing (converter_extraction.md §2.7):
                // R = AO, G = roughness, B = metallic.
                metalSrc = ExtractChannel(orm, 2);
                roughSrc = ExtractChannel(orm, 1);
            }
            // 2026-11-29: an unreadable source used to throw inside
            // SampleChannel (GetPixelBilinear) and abort the compose
            // with a console UnityException — the DeLorean metallic map
            // (Resources/DeLorean/metallic) is imported non-readable.
            // Ignore unreadable sources instead: the compose uses
            // whatever readable source remains, or returns null and the
            // caller falls back to scalar _Metallic/_Smoothness, so the
            // DeLorean looks exactly as it does now, minus the error.
            if (metalSrc != null && !metalSrc.isReadable)
            {
                Debug.LogWarning("[RuntimeTextureLoader] Metallic map '"
                    + metalSrc.name + "' is not readable; ignoring it.");
                metalSrc = null;
            }
            if (roughSrc != null && !roughSrc.isReadable)
            {
                Debug.LogWarning("[RuntimeTextureLoader] Roughness map '"
                    + roughSrc.name + "' is not readable; ignoring it.");
                roughSrc = null;
            }
            if (metalSrc == null && roughSrc == null)
            {
                return null;
            }

            int width = metalSrc != null ? metalSrc.width : roughSrc.width;
            int height = metalSrc != null ? metalSrc.height : roughSrc.height;
            Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
            result.name = "MetallicGlossMap";
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = width > 1 ? (float)x / (width - 1) : 0f;
                    float v = height > 1 ? (float)y / (height - 1) : 0f;
                    byte m = metalSrc != null ? SampleChannel(metalSrc, u, v, 0) : (byte)0;
                    byte r = roughSrc != null ? SampleChannel(roughSrc, u, v, 0) : (byte)0;
                    pixels[y * width + x] = new Color32(m, m, m, (byte)(255 - r));
                }
            }
            result.SetPixels32(pixels);
            result.Apply(false, false);
            return result;
        }

        /// <summary>
        /// Extracts one channel (0 = R, 1 = G, 2 = B) of a texture into
        /// a new grayscale texture. Returns null when source is null.
        /// </summary>
        public static Texture2D ExtractChannel(Texture2D source, int channel)
        {
            if (source == null)
            {
                return null;
            }
            channel = Mathf.Clamp(channel, 0, 2);
            Texture2D result = new Texture2D(source.width, source.height,
                TextureFormat.RGBA32, false);
            result.name = source.name + "_ch" + channel;
            Color32[] src = GetPixelsSafe(source);
            if (src == null)
            {
                Object.Destroy(result);
                return null;
            }
            Color32[] pixels = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                byte v = channel == 0 ? src[i].r : (channel == 1 ? src[i].g : src[i].b);
                pixels[i] = new Color32(v, v, v, 255);
            }
            result.SetPixels32(pixels);
            result.Apply(false, false);
            return result;
        }

        private static byte SampleChannel(Texture2D tex, float u, float v, int channel)
        {
            Color c = tex.GetPixelBilinear(u, v);
            float f = channel == 0 ? c.r : (channel == 1 ? c.g : c.b);
            return (byte)Mathf.Clamp(Mathf.RoundToInt(f * 255f), 0, 255);
        }

        private static Color32[] GetPixelsSafe(Texture2D tex)
        {
            try
            {
                return tex.GetPixels32();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[RuntimeTextureLoader] Texture is not readable ("
                    + tex.name + "): " + e.Message);
                return null;
            }
        }
    }
}
