using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Ship repaint (2026-12-01, Jesse: "add the ability to repaint the
    /// ships in the game like space commander does"). Two mechanisms,
    /// both runtime re-bakes — no staged file is ever edited, so the
    /// coordinator's per-ship textures and SpaceCommanderVehicleMaterials
    /// are untouched, and NPCs (separate builds, separate materials)
    /// always keep the default paint.
    ///
    /// SC mask ships (mode 0): the exact Space Commander behaviour.
    /// The ship's look is the shared Fighter_Mask_B mask (3 regions:
    /// G 69.7% main hull, R 14.3% accent stripes, B 15.9% secondary
    /// panels) x three tint colours, baked into a diffuse texture —
    /// the same pipeline as the masked-look batch (~/workspace/sc_masked,
    /// REPORT.md), proven pixel-identical against that batch's own bake
    /// (0 differing pixels of 1,048,576). The baked texture is
    /// vertically flipped, like the staged ones, and unpainted mask
    /// texels (0.05%) default to the main-hull colour, like the batch.
    ///
    /// Every other vehicle (mode 1): a hue-shift / colourise re-bake of
    /// its own diffuse texture. Per pixel, HSV moves toward the chosen
    /// target colour by the strength (hue rotates toward the target,
    /// saturation moves toward the target's, value — the shading and
    /// panel detail — is untouched, except near-black pixels are lifted
    /// just enough for the new paint to show). Build #416 (Jesse):
    /// achromatic targets (black / grey / silver / white, saturation
    /// near 0) also remap value around the target's value — with value
    /// untouched they only desaturated the texture, so a silver ship
    /// stayed silver. Shading detail keeps half its contrast. Proven with rendered
    /// before/after: Betty brown -&gt; blue (full detail kept), Berger
    /// -&gt; red (decals and markings kept), Batmobile near-black -&gt;
    /// dark red. No mask regions are invented for these ships, and no
    /// whole-texture multiply tint is used.
    ///
    /// Solid-colour vehicles (the primitive Duster / Bulwark / Mammoth,
    /// whose body materials have no texture): the body materials'
    /// _BaseColor is set to the target colour. Glow, glass, tires,
    /// thrusters, exhaust flames and gun barrels are never repainted.
    ///
    /// The repaint belongs to the player's owned copy only: it is
    /// applied to the live player vehicle (a fresh cloned material +
    /// a fresh runtime texture per hull renderer — the builder's
    /// shared/cached materials are never modified), and re-applied
    /// from the save on every spawn (load, switch, buy, respawn).
    /// Reset clears the saved paint and respawns the vehicle, which
    /// rebuilds it with the staged default materials.
    /// </summary>
    public static class VehiclePaint
    {
        // The mask is staged as PNG bytes (Resources/SCPaint/
        // Fighter_Mask_B.bytes) so it loads as a TextAsset and decodes
        // into a readable texture — no importer readable flag needed.
        private const string MaskResourcePath = "SCPaint/Fighter_Mask_B";
        private const int BakeSize = 1024;

        // The dark lift: near-black pixels (V below this, scaled by
        // strength and by how grey the pixel is) are lifted just
        // enough for the new paint to read — without it a black
        // texture (Batmobile, 98.7% pure black) could never show paint.
        private const float DarkLift = 0.15f;

        /// <summary>Palette offered in the garage (16 colours).</summary>
        public static readonly Color[] Palette = new Color[]
        {
            new Color(0.09f, 0.09f, 0.09f), // Black
            new Color(1.00f, 1.00f, 1.00f), // White
            new Color(0.75f, 0.75f, 0.75f), // Silver
            new Color(0.21f, 0.21f, 0.21f), // Graphite
            new Color(0.51f, 0.51f, 0.51f), // Grey
            new Color(0.76f, 0.07f, 0.02f), // Crimson (SC red-orange)
            new Color(0.88f, 0.13f, 0.13f), // Red
            new Color(0.91f, 0.50f, 0.19f), // Orange
            new Color(0.94f, 0.85f, 0.47f), // Gold
            new Color(0.97f, 0.91f, 0.38f), // Yellow
            new Color(0.25f, 0.64f, 0.30f), // Green
            new Color(0.13f, 0.72f, 0.66f), // Teal
            new Color(0.12f, 0.35f, 0.88f), // Blue
            new Color(0.23f, 0.16f, 0.54f), // Indigo
            new Color(0.54f, 0.25f, 0.99f), // Violet
            new Color(0.94f, 0.38f, 0.66f), // Pink
        };

        public static readonly string[] PaletteNames = new string[]
        {
            "Black", "White", "Silver", "Graphite", "Grey", "Crimson",
            "Red", "Orange", "Gold", "Yellow", "Green", "Teal",
            "Blue", "Indigo", "Violet", "Pink",
        };

        /// <summary>The SC default palette (Fighter_plate material):
        /// G main hull dark grey, R accent red-orange, B panels grey.</summary>
        public static readonly Color DefaultHull = new Color(53f / 255f, 53f / 255f, 53f / 255f);
        public static readonly Color DefaultAccent = new Color(195f / 255f, 19f / 255f, 5f / 255f);
        public static readonly Color DefaultPanels = new Color(130f / 255f, 130f / 255f, 130f / 255f);

        // GameObject-name keywords that are never hull paint: glow,
        // glass, tires, thrusters, exhaust flames, gun barrels, lights.
        // "beam" / "dive" (2026-12-01 verification): the dive-light
        // beam cones (DiveBeamOuter / DiveBeamInner) are renderers
        // under the vehicle root with a gradient _BaseMap and a faint
        // translucent _BaseColor — painting them would clone the
        // material, hue-shift the gradient and force the base colour
        // opaque white, turning the beams into solid white cones.
        private static readonly string[] SkipNameKeywords = new string[]
        {
            "glow", "underglow", "thruster", "flame", "exhaust",
            "tire", "wheel", "canopy", "windshield", "glass",
            "light", "gunbarrel", "gunbase", "rollbar",
            "beam", "dive", "christmas", "halloween",
        };

        private static Color32[] maskPixels;
        private static int maskWidth;
        private static int maskHeight;
        private static bool maskLoaded;
        private static bool maskFailed;
        private static int maskTexelG = -1;
        private static int maskTexelR = -1;
        private static int maskTexelB = -1;

        // Runtime textures/materials created by the last apply. The
        // player vehicle is destroyed on every respawn (its renderer
        // clones go with it) but runtime textures are separate assets
        // and would leak, so they are tracked here and destroyed on
        // the next apply / spawn.
        private static readonly List<Texture2D> runtimeTextures = new List<Texture2D>();
        private static readonly List<Material> runtimeMaterials = new List<Material>();

        /// <summary>True when the current player vehicle is an SC mask
        /// ship (three-region repaint): one of the 7 unpainted hulls
        /// that still carry the shared masked-bake texture on the
        /// original game UVs (SpaceCommanderVehicleSpecs.
        /// UsesMaskRepaint). The 19 per-ship-painted hulls + 23
        /// variants carry remapped UVs, so the mask would NOT align
        /// on them — they take the hue-shift path instead (2026-12-01
        /// repaint-path fix). Mod vehicles are never SC.</summary>
        public static bool IsSpaceCommanderCurrent()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || ModManager.SelectedDef != null)
            {
                return false;
            }
            return SpaceCommanderVehicleSpecs.UsesMaskRepaint(gm.CurrentVehicle);
        }

        /// <summary>Re-applies the saved paint (if any) to the live
        /// player vehicle. Called at the end of every SpawnPlayerVehicle
        /// (load, switch, buy, respawn) and after a load. No-op when
        /// there is no saved paint for the current vehicle.</summary>
        public static void ApplySavedPaintToPlayerVehicle()
        {
            ReleaseRuntimeAssets();
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return;
            }
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            PaintSave paint = VehiclePaintStore.Get(key);
            if (paint == null)
            {
                return;
            }
            ApplyPaint(gm.PlayerVehicle.gameObject, paint);
        }

        /// <summary>Applies a paint to a vehicle root (the live player
        /// vehicle). Clones each hull material and assigns a fresh
        /// runtime texture — the builder's shared/cached materials and
        /// the staged textures are never modified, so NPCs and parked
        /// display vehicles keep the default paint.</summary>
        public static void ApplyPaint(GameObject vehicleRoot, PaintSave paint)
        {
            ApplyPaint(vehicleRoot, paint, IsSpaceCommanderCurrent());
        }

        /// <summary>Same apply, with the SC-mask question answered
        /// by the caller: the Model Settings preview paints a
        /// DISPLAY build of a model that is not the current player
        /// vehicle, so IsSpaceCommanderCurrent() (which reads the
        /// player vehicle) would answer for the wrong ship. The
        /// hangar path keeps the 2-arg form; the preview passes
        /// SpaceCommanderVehicleSpecs.UsesMaskRepaint(selectedId).
        /// Either way it is the same repaint system — the Space
        /// Commander three-region masked repaint for the 7 unpainted
        /// SC hulls, the runtime texture (hue) repaint for
        /// everything else — never a second painter.</summary>
        public static void ApplyPaint(GameObject vehicleRoot, PaintSave paint, bool isSc)
        {
            if (vehicleRoot == null || paint == null)
            {
                return;
            }
            // Build #397: seasonal texture decorations composite
            // OVER paint. Restore the undecorated materials first
            // so the repaint never bakes motifs into the paint,
            // then re-composite over the fresh paint at the end.
            SeasonalDecorations.BeforeExternalRepaint(vehicleRoot);
            List<Texture2D> newTextures = new List<Texture2D>();
            List<Material> newMaterials = new List<Material>();
            List<Texture2D> oldTextures = new List<Texture2D>(runtimeTextures);
            List<Material> oldMaterials = new List<Material>(runtimeMaterials);
            runtimeTextures.Clear();
            runtimeMaterials.Clear();

            Renderer[] renderers = vehicleRoot.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null || IsSkippedPart(renderer.gameObject.name))
                {
                    continue;
                }
                Material[] shared = renderer.sharedMaterials;
                if (shared == null || shared.Length == 0)
                {
                    continue;
                }
                Material[] replacement = new Material[shared.Length];
                bool changed = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    Material orig = shared[i];
                    if (orig == null)
                    {
                        replacement[i] = null;
                        continue;
                    }
                    Texture2D baseMap = orig.GetTexture("_BaseMap") as Texture2D;
                    Material clone = new Material(orig);
                    newMaterials.Add(clone);
                    if (baseMap != null)
                    {
                        Texture2D baked;
                        if (paint.mode == 0 && isSc)
                        {
                            baked = BakeFromMask(paint);
                        }
                        else if (paint.mode == 0)
                        {
                            // A region paint saved for a ship that is no
                            // longer an SC hull (stale save), or for a
                            // painted SC hull whose UVs were remapped by
                            // the per-ship paint landing (mode-0 paints
                            // saved in build #7, before the remap):
                            // fall back to the hue path with the hull
                            // slot as target, at full strength.
                            baked = HueShiftTexture(baseMap,
                                new Color(paint.r0, paint.g0, paint.b0), 1f);
                        }
                        else
                        {
                            baked = HueShiftTexture(baseMap,
                                new Color(paint.hueR, paint.hueG, paint.hueB),
                                paint.strength);
                        }
                        if (baked != null)
                        {
                            newTextures.Add(baked);
                            clone.SetTexture("_BaseMap", baked);
                            // The clone keeps the original _BaseColor:
                            // white for almost every vehicle material,
                            // black for the GoF3 mount/shadow parts
                            // (ship_mount_shadow, weapon mounts), which
                            // must stay black — forcing white would
                            // light them up. The bake is derived from
                            // the texture alone, so the original
                            // multiplier preserves the material's
                            // brightness relationship.
                        }
                    }
                    else
                    {
                        // Solid-colour body material (primitive vehicles):
                        // the whole body takes the paint colour. The
                        // hue target is the palette colour; a region
                        // paint uses its hull slot. The strength blends
                        // from the material's own base colour toward
                        // the target (2026-12-01 verification: the
                        // strength buttons did nothing on primitives
                        // because the target was applied at full
                        // strength regardless of paint.strength).
                        Color target = paint.mode == 0
                            ? new Color(paint.r0, paint.g0, paint.b0)
                            : new Color(paint.hueR, paint.hueG, paint.hueB);
                        float strength = paint.mode == 0 ? 1f : Mathf.Clamp01(paint.strength);
                        Color baseColor = orig.HasProperty("_BaseColor")
                            ? orig.GetColor("_BaseColor") : Color.white;
                        clone.SetColor("_BaseColor", Color.Lerp(baseColor, target, strength));
                    }
                    replacement[i] = clone;
                    changed = true;
                }
                if (changed)
                {
                    renderer.materials = replacement;
                }
            }
            runtimeTextures.AddRange(newTextures);
            runtimeMaterials.AddRange(newMaterials);
            DestroyAssets(oldTextures, oldMaterials);
            SeasonalDecorations.AfterExternalRepaint(vehicleRoot);
        }

        /// <summary>Reads the current SC region colours of a vehicle
        /// from its staged diffuse texture (one sampled texel per mask
        /// region). Used to initialise the paint tab's three slots to
        /// the ship's real current paint. False when the vehicle has
        /// no staged diffuse or the mask is unavailable.</summary>
        public static bool TryGetCurrentScColors(GameObject vehicleRoot,
            out Color hull, out Color accent, out Color panels)
        {
            hull = DefaultHull;
            accent = DefaultAccent;
            panels = DefaultPanels;
            if (vehicleRoot == null || !EnsureMask())
            {
                return false;
            }
            Renderer[] renderers = vehicleRoot.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null || IsSkippedPart(renderer.gameObject.name))
                {
                    continue;
                }
                Material[] shared = renderer.sharedMaterials;
                if (shared == null)
                {
                    continue;
                }
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null)
                    {
                        continue;
                    }
                    Texture2D baseMap = shared[i].GetTexture("_BaseMap") as Texture2D;
                    if (baseMap == null)
                    {
                        continue;
                    }
                    Color32[] pixels = ReadablePixels(baseMap);
                    if (pixels == null)
                    {
                        return false;
                    }
                    hull = SampleRegionColor(pixels, baseMap.width, baseMap.height, maskTexelG);
                    accent = SampleRegionColor(pixels, baseMap.width, baseMap.height, maskTexelR);
                    panels = SampleRegionColor(pixels, baseMap.width, baseMap.height, maskTexelB);
                    return true;
                }
            }
            return false;
        }

        private static Color SampleRegionColor(Color32[] pixels, int width, int height, int maskTexel)
        {
            if (maskTexel < 0 || pixels == null || pixels.Length == 0)
            {
                return Color.white;
            }
            int mx = maskTexel % maskWidth;
            int my = maskTexel / maskWidth;
            // The staged texture is the vertically flipped bake:
            // mask row my lands at staged row (511 - my).
            int x = Mathf.Clamp(Mathf.RoundToInt((mx + 0.5f) * width / maskWidth), 0, width - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt((maskHeight - 0.5f - my) * height / maskHeight), 0, height - 1);
            Color32 c = pixels[y * width + x];
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f);
        }

        private static bool IsSkippedPart(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            string lower = name.ToLowerInvariant();
            for (int i = 0; i < SkipNameKeywords.Length; i++)
            {
                if (lower.Contains(SkipNameKeywords[i]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Bakes a 1024 diffuse from the mask with the three
        /// slot colours. Null when the mask is unavailable.</summary>
        private static Texture2D BakeFromMask(PaintSave paint)
        {
            if (!EnsureMask())
            {
                return null;
            }
            Color hull = new Color(paint.r0, paint.g0, paint.b0);
            Color accent = new Color(paint.r1, paint.g1, paint.b1);
            Color panels = new Color(paint.r2, paint.g2, paint.b2);
            Texture2D result = new Texture2D(BakeSize, BakeSize, TextureFormat.RGBA32, true);
            result.name = "VehiclePaint_MaskBake";
            Color32[] pixels = new Color32[BakeSize * BakeSize];
            Color32 hull32 = hull;
            Color32 accent32 = accent;
            Color32 panels32 = panels;
            for (int y = 0; y < BakeSize; y++)
            {
                // Vertical flip: staged UVs are v-flipped vs Unity UVs.
                int my = (BakeSize - 1 - y) * maskHeight / BakeSize;
                for (int x = 0; x < BakeSize; x++)
                {
                    int mx = x * maskWidth / BakeSize;
                    Color32 m = maskPixels[my * maskWidth + mx];
                    Color32 c;
                    if (m.g >= 128)
                    {
                        c = hull32;
                    }
                    else if (m.r >= 128)
                    {
                        c = accent32;
                    }
                    else if (m.b >= 128)
                    {
                        c = panels32;
                    }
                    else
                    {
                        // Unpainted mask texels default to main hull,
                        // like the masked-look batch's bake.
                        c = hull32;
                    }
                    c.a = 255;
                    pixels[y * BakeSize + x] = c;
                }
            }
            result.SetPixels32(pixels);
            result.Apply(true, true);
            return result;
        }

        /// <summary>Hue-shift / colourise re-bake of a diffuse texture.
        /// Per pixel, HSV moves toward the target colour by strength:
        /// hue rotates toward the target, saturation moves toward the
        /// target's, value (shading and panel detail) is untouched
        /// except near-black pixels are lifted just enough for the new
        /// paint to show. Achromatic targets (build #416, Jesse)
        /// remap value around the target value instead, so black /
        /// grey / silver / white repaint like every other colour.
        /// Null when the source cannot be read.</summary>
        private static Texture2D HueShiftTexture(Texture2D source, Color target, float strength)
        {
            if (source == null)
            {
                return null;
            }
            strength = Mathf.Clamp01(strength);
            Color32[] src = ReadablePixels(source);
            if (src == null || src.Length != source.width * source.height)
            {
                return null;
            }
            float th, ts, tv;
            Color.RGBToHSV(target, out th, out ts, out tv);
            // Build #416 (Jesse): how achromatic the target is.
            // Palette black/white/silver/graphite/grey have
            // saturation 0 (weight 1); every chromatic palette
            // colour is >= 0.50 (weight 0, unchanged); a custom
            // near-grey blends in between.
            float achromatic = Mathf.Clamp01(1f - ts / 0.30f);
            Texture2D result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true);
            result.name = "VehiclePaint_HueShift";
            Color32[] pixels = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                Color32 c = src[i];
                float r = c.r / 255f;
                float g = c.g / 255f;
                float b = c.b / 255f;
                float h, s, v;
                Color.RGBToHSV(new Color(r, g, b), out h, out s, out v);
                float d = th - h;
                if (d > 0.5f)
                {
                    d -= 1f;
                }
                else if (d < -0.5f)
                {
                    d += 1f;
                }
                float h2 = h + d * strength;
                if (h2 < 0f)
                {
                    h2 += 1f;
                }
                else if (h2 >= 1f)
                {
                    h2 -= 1f;
                }
                float s2 = s + (ts - s) * strength;
                float v2 = v;
                if (achromatic > 0f)
                {
                    // Remap brightness around the target value:
                    // a hull pixel at v 0.60 lands on the target,
                    // brighter/darker detail keeps half its
                    // contrast so panel shading survives at black
                    // and at white alike (floor keeps black from
                    // crushing to a featureless void).
                    float remapped = Mathf.Max(tv * 0.25f,
                        Mathf.Clamp01(tv + (v - 0.60f) * 0.50f));
                    v2 = v + (remapped - v) * achromatic * strength;
                }
                // The dark lift must not wash an achromatic
                // repaint (black especially) back toward grey.
                float lift = DarkLift * strength * (1f - s)
                    * (1f - achromatic);
                if (lift > v2)
                {
                    v2 = lift;
                }
                Color outColor = Color.HSVToRGB(h2, s2, v2);
                pixels[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outColor.r * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outColor.g * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outColor.b * 255f), 0, 255),
                    c.a);
            }
            result.SetPixels32(pixels);
            result.Apply(true, true);
            return result;
        }

        /// <summary>Pixel data for a texture. Readable textures give
        /// their pixels directly; the staged vehicle textures are
        /// imported non-readable, so those go through a
        /// render-texture blit + ReadPixels (the standard way to read
        /// a non-readable texture at runtime). Null when unreadable.
        /// Public for the Model Settings exporter (ModelExporter),
        /// which encodes a model's diffuse / normal to PNG — the
        /// export reads the preview's live materials, so a painted
        /// model's baked texture is what gets written out.</summary>
        public static Color32[] ReadablePixels(Texture2D source)
        {
            if (source == null)
            {
                return null;
            }
            if (source.isReadable)
            {
                try
                {
                    return source.GetPixels32();
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[VehiclePaint] GetPixels32 failed for " + source.name + ": " + e.Message);
                    return null;
                }
            }
            RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;
                Texture2D read = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
                read.Apply(false, false);
                Color32[] pixels = read.GetPixels32();
                Object.Destroy(read);
                return pixels;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[VehiclePaint] RenderTexture readback failed for " + source.name + ": " + e.Message);
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private static bool EnsureMask()
        {
            if (maskLoaded)
            {
                return true;
            }
            if (maskFailed)
            {
                return false;
            }
            TextAsset bytes = Resources.Load<TextAsset>(MaskResourcePath);
            if (bytes == null)
            {
                Debug.LogWarning("[VehiclePaint] Mask not found at Resources/" + MaskResourcePath + ".bytes");
                maskFailed = true;
                return false;
            }
            Texture2D mask = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!mask.LoadImage(bytes.bytes))
            {
                Debug.LogWarning("[VehiclePaint] Mask PNG failed to decode.");
                Object.Destroy(mask);
                maskFailed = true;
                return false;
            }
            maskWidth = mask.width;
            maskHeight = mask.height;
            maskPixels = mask.GetPixels32();
            Object.Destroy(mask);
            if (maskPixels == null || maskPixels.Length != maskWidth * maskHeight)
            {
                maskFailed = true;
                return false;
            }
            for (int i = 0; i < maskPixels.Length; i++)
            {
                Color32 m = maskPixels[i];
                if (maskTexelG < 0 && m.g >= 128)
                {
                    maskTexelG = i;
                }
                if (maskTexelR < 0 && m.r >= 128)
                {
                    maskTexelR = i;
                }
                if (maskTexelB < 0 && m.b >= 128)
                {
                    maskTexelB = i;
                }
                if (maskTexelG >= 0 && maskTexelR >= 0 && maskTexelB >= 0)
                {
                    break;
                }
            }
            maskLoaded = true;
            return true;
        }

        private static void ReleaseRuntimeAssets()
        {
            DestroyAssets(runtimeTextures, runtimeMaterials);
            runtimeTextures.Clear();
            runtimeMaterials.Clear();
        }

        private static void DestroyAssets(List<Texture2D> textures, List<Material> materials)
        {
            for (int i = 0; i < textures.Count; i++)
            {
                if (textures[i] != null)
                {
                    Object.Destroy(textures[i]);
                }
            }
            for (int i = 0; i < materials.Count; i++)
            {
                if (materials[i] != null)
                {
                    Object.Destroy(materials[i]);
                }
            }
        }
    }

    /// <summary>
    /// Saved paints, per vehicle (2026-12-01, ship repaint). Runtime
    /// store only — the serialisable shape is PaintSave in GameData.cs;
    /// GameManager moves the store in/out of SaveData, mirroring
    /// WeaponLoadoutStore / EquipmentLoadoutStore.
    ///
    /// Vehicle key: a built-in's VehicleId name ("SCVulture"), or
    /// "mod:&lt;mod id&gt;" for a mod vehicle. A key with no entry
    /// means "default paint".
    /// </summary>
    public static class VehiclePaintStore
    {
        public static int Version { get; private set; }

        /// <summary>Paint save slots per vehicle (2026-12-01, Jesse:
        /// 10 slots per ship). A slot holds one full paint job; the
        /// active paint is separate (paintsByKey).</summary>
        public const int SlotCount = 10;

        private static readonly Dictionary<string, PaintSave> paintsByKey =
            new Dictionary<string, PaintSave>();

        private static readonly Dictionary<string, PaintSave[]> slotsByKey =
            new Dictionary<string, PaintSave[]>();

        public static string KeyForCurrentVehicle()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                return VehicleId.Batmobile.ToString();
            }
            if (!string.IsNullOrEmpty(ModManager.SelectedModId))
            {
                return "mod:" + ModManager.SelectedModId;
            }
            return gm.CurrentVehicle.ToString();
        }

        public static string KeyFor(VehicleId id)
        {
            return id.ToString();
        }

        public static string KeyForMod(string modId)
        {
            return "mod:" + modId;
        }

        /// <summary>Saved paint for a key, or null (default paint).</summary>
        public static PaintSave Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }
            PaintSave paint;
            if (!paintsByKey.TryGetValue(key, out paint))
            {
                return null;
            }
            return paint;
        }

        /// <summary>The 10 slots for a key, creating the array on
        /// first use. Slots are null until filled.</summary>
        private static PaintSave[] SlotsFor(string key)
        {
            PaintSave[] slots;
            if (!slotsByKey.TryGetValue(key, out slots) || slots == null)
            {
                slots = new PaintSave[SlotCount];
                slotsByKey[key] = slots;
            }
            return slots;
        }

        /// <summary>Paint stored in a slot (0..9), or null when the
        /// slot is empty.</summary>
        public static PaintSave GetSlot(string key, int slot)
        {
            if (string.IsNullOrEmpty(key) || slot < 0 || slot >= SlotCount)
            {
                return null;
            }
            PaintSave[] slots;
            if (!slotsByKey.TryGetValue(key, out slots) || slots == null)
            {
                return null;
            }
            return slots[slot];
        }

        public static bool IsSlotFilled(string key, int slot)
        {
            return GetSlot(key, slot) != null;
        }

        /// <summary>Stores a COPY of the paint in a slot (overwriting
        /// a filled slot is the user's explicit save). Copying matters:
        /// the active paint object is mutated in place by the palette
        /// handlers, and a slot must never change when the active
        /// paint is tweaked afterwards.</summary>
        public static void SetSlot(string key, int slot, PaintSave paint)
        {
            if (string.IsNullOrEmpty(key) || slot < 0 || slot >= SlotCount || paint == null)
            {
                return;
            }
            PaintSave copy = paint.Clone();
            copy.vehicleKey = key;
            SlotsFor(key)[slot] = copy;
            Version++;
        }

        public static void Set(string key, PaintSave paint)
        {
            if (string.IsNullOrEmpty(key) || paint == null)
            {
                return;
            }
            paint.vehicleKey = key;
            paintsByKey[key] = paint;
            Version++;
        }

        /// <summary>Removes a saved paint (reset to default). Returns
        /// true when a paint was stored.</summary>
        public static bool Clear(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }
            if (paintsByKey.Remove(key))
            {
                Version++;
                return true;
            }
            return false;
        }

        public static void ResetForNewGame()
        {
            paintsByKey.Clear();
            slotsByKey.Clear();
            Version++;
        }

        public static void LoadFromSave(SaveData data)
        {
            paintsByKey.Clear();
            slotsByKey.Clear();
            if (data == null)
            {
                Version++;
                return;
            }
            if (data.vehiclePaints != null)
            {
                for (int i = 0; i < data.vehiclePaints.Count; i++)
                {
                    PaintSave saved = data.vehiclePaints[i];
                    if (saved == null || string.IsNullOrEmpty(saved.vehicleKey))
                    {
                        continue;
                    }
                    if (saved.mode != 0 && saved.mode != 1)
                    {
                        continue;
                    }
                    saved.strength = Mathf.Clamp01(saved.strength);
                    paintsByKey[saved.vehicleKey] = saved;
                }
            }
            // Migration (2026-12-01): an old save with a single saved
            // paint per vehicle moves it into slot 1 (index 0) — the
            // paint stays active. Only fills an empty slot 1; a save
            // that already has slots is untouched here.
            foreach (KeyValuePair<string, PaintSave> pair in paintsByKey)
            {
                if (pair.Value == null)
                {
                    continue;
                }
                PaintSave[] slots = SlotsFor(pair.Key);
                if (slots[0] == null)
                {
                    slots[0] = pair.Value.Clone();
                }
            }
            if (data.vehiclePaintSlots != null)
            {
                for (int i = 0; i < data.vehiclePaintSlots.Count; i++)
                {
                    PaintSlotSave slotSave = data.vehiclePaintSlots[i];
                    if (slotSave == null || string.IsNullOrEmpty(slotSave.vehicleKey)
                        || slotSave.paint == null)
                    {
                        continue;
                    }
                    if (slotSave.slot < 0 || slotSave.slot >= SlotCount)
                    {
                        continue;
                    }
                    if (slotSave.paint.mode != 0 && slotSave.paint.mode != 1)
                    {
                        continue;
                    }
                    slotSave.paint.strength = Mathf.Clamp01(slotSave.paint.strength);
                    SlotsFor(slotSave.vehicleKey)[slotSave.slot] = slotSave.paint;
                }
            }
            Version++;
        }

        public static void WriteToSave(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.vehiclePaints = new List<PaintSave>();
            foreach (KeyValuePair<string, PaintSave> pair in paintsByKey)
            {
                if (pair.Value == null)
                {
                    continue;
                }
                PaintSave saved = pair.Value.Clone();
                saved.vehicleKey = pair.Key;
                data.vehiclePaints.Add(saved);
            }
            data.vehiclePaintSlots = new List<PaintSlotSave>();
            foreach (KeyValuePair<string, PaintSave[]> pair in slotsByKey)
            {
                if (pair.Value == null)
                {
                    continue;
                }
                for (int s = 0; s < SlotCount; s++)
                {
                    PaintSave slotPaint = pair.Value[s];
                    if (slotPaint == null)
                    {
                        continue;
                    }
                    PaintSlotSave slotSave = new PaintSlotSave();
                    slotSave.vehicleKey = pair.Key;
                    slotSave.slot = s;
                    slotSave.paint = slotPaint.Clone();
                    data.vehiclePaintSlots.Add(slotSave);
                }
            }
        }
    }
}
