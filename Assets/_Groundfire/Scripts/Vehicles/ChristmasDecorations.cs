using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Seasonal hangar modifiers — Christmas (build #396 / v388)
    /// and Halloween (build #397 / v389), REDONE texture-only
    /// (2026-12-17, Jesse: "Redo the Christmas and Halloween
    /// modifiers so they change just the texture, not adding
    /// meshes").
    ///
    /// No decoration meshes, no decoration child objects, nothing
    /// added to the silhouette in the hangar or the world. Each
    /// toggle is a procedural motif composited in code onto a copy
    /// of the vehicle's own diffuse texture (the VehiclePaint
    /// re-bake pattern): hull materials are cloned, the clone's
    /// _BaseMap is the painted/default texture with the enabled
    /// motifs drawn over it in a defined stacking order (base
    /// washes/stripes first, then light/web patterns, then icon
    /// motifs), and the original materials are recorded so turning
    /// everything off restores the exact saved paint / default
    /// texture. Solid-colour materials (no _BaseMap) get a
    /// generated sheet in their own base colour with the motifs
    /// over it. Glow, glass, tires, flames, exhaust, beams and
    /// other non-hull parts are skipped, exactly like repaint.
    ///
    /// Motifs are drawn as repeating tile patterns (stripes, dot
    /// strings, webs, faces, silhouettes) so they read at vehicle
    /// scale whatever the hull's UV layout; on atlas UVs a motif
    /// can land rotated or split across an island seam — that is
    /// inherent to texture-only decoration and is the trade Jesse
    /// asked for. NPCs and wingmen are never decorated: only the
    /// player's equipped vehicle, the hangar featured/preview
    /// vehicle and the Model Settings preview call Apply.
    ///
    /// Saved per vehicle in PlayerPrefs, additive keys, missing =
    /// all off, so old saves load unchanged and the v388 Christmas
    /// mask carries over bit-for-bit:
    /// "Groundfire.Christmas.&lt;VehicleId&gt;" /
    /// "Groundfire.Christmas.mod:&lt;folder id&gt;" and the same
    /// shape under "Groundfire.Halloween.". Distinct (hull,
    /// colours) variants are distinct ids/folders, so each keeps
    /// its own set.
    ///
    /// Sleigh bells and spooky sounds are audio only: one
    /// component on the vehicle root (no child object, no mesh)
    /// plays synthesized clips only while the equipped vehicle is
    /// actually moving, never in the garage and never on the main
    /// menu. Composited textures are cached per source texture +
    /// masks with reference counting and destroyed when the last
    /// vehicle using them undecorates or changes set.
    /// </summary>
    [Flags]
    public enum ChristmasDecoration
    {
        None = 0,
        Gingerbread = 1 << 0,
        Lights = 1 << 1,
        Wreath = 1 << 2,
        SantaHat = 1 << 3,
        Reindeer = 1 << 4,
        Snow = 1 << 5,
        CandyCane = 1 << 6,
        Presents = 1 << 7,
        Tree = 1 << 8,
        SleighBells = 1 << 9,
        All = (1 << 10) - 1,
    }

    [Flags]
    public enum HalloweenDecoration
    {
        None = 0,
        JackOLantern = 1 << 0,
        Ghost = 1 << 1,
        Skeleton = 1 << 2,
        SpiderWebs = 1 << 3,
        Bats = 1 << 4,
        Fog = 1 << 5,
        WitchHat = 1 << 6,
        Vampire = 1 << 7,
        Zombie = 1 << 8,
        HauntedLights = 1 << 9,
        Tombstone = 1 << 10,
        SpookySounds = 1 << 11,
        All = (1 << 12) - 1,
    }

    /// <summary>Shared per-vehicle key shape for both seasons.</summary>
    public static class SeasonalKeys
    {
        public static string SuffixFor(VehicleId id)
        {
            return id.ToString();
        }

        public static string SuffixForMod(string modId)
        {
            return "mod:" + modId;
        }

        public static string SuffixForCurrentVehicle()
        {
            if (!string.IsNullOrEmpty(ModManager.SelectedModId))
            {
                return SuffixForMod(ModManager.SelectedModId);
            }
            GameManager gm = GameManager.Instance;
            return SuffixFor(gm != null ? gm.CurrentVehicle : VehicleId.Batmobile);
        }
    }

    public static class ChristmasStore
    {
        private const string KeyPrefix = "Groundfire.Christmas.";

        /// <summary>The ten toggles in UI order.</summary>
        public static readonly ChristmasDecoration[] All =
        {
            ChristmasDecoration.Gingerbread,
            ChristmasDecoration.Lights,
            ChristmasDecoration.Wreath,
            ChristmasDecoration.SantaHat,
            ChristmasDecoration.Reindeer,
            ChristmasDecoration.Snow,
            ChristmasDecoration.CandyCane,
            ChristmasDecoration.Presents,
            ChristmasDecoration.Tree,
            ChristmasDecoration.SleighBells,
        };

        public static string Name(ChristmasDecoration decoration)
        {
            switch (decoration)
            {
                case ChristmasDecoration.Gingerbread: return "Gingerbread trim";
                case ChristmasDecoration.Lights: return "Christmas lights";
                case ChristmasDecoration.Wreath: return "Wreath";
                case ChristmasDecoration.SantaHat: return "Santa hat";
                case ChristmasDecoration.Reindeer: return "Reindeer antlers + red nose";
                case ChristmasDecoration.Snow: return "Snow";
                case ChristmasDecoration.CandyCane: return "Candy-cane paint / stripes";
                case ChristmasDecoration.Presents: return "Presents";
                case ChristmasDecoration.Tree: return "Christmas tree";
                case ChristmasDecoration.SleighBells: return "Sleigh bells";
                default: return decoration.ToString();
            }
        }

        public static string Description(ChristmasDecoration decoration)
        {
            switch (decoration)
            {
                case ChristmasDecoration.Gingerbread:
                    return "Texture: gingerbread-brown wash, white icing scallops, gumdrops";
                case ChristmasDecoration.Lights:
                    return "Texture: strings of coloured bulbs painted across the hull";
                case ChristmasDecoration.Wreath:
                    return "Texture: green wreaths with red berries and bows";
                case ChristmasDecoration.SantaHat:
                    return "Texture: red Santa hats with white brim and pompom";
                case ChristmasDecoration.Reindeer:
                    return "Texture: brown antlers and glowing red noses";
                case ChristmasDecoration.Snow:
                    return "Texture: snow-white caps fading down, snowflakes";
                case ChristmasDecoration.CandyCane:
                    return "Texture: red-and-white candy stripes and candy canes";
                case ChristmasDecoration.Presents:
                    return "Texture: wrapped present boxes with ribbons";
                case ChristmasDecoration.Tree:
                    return "Texture: decorated Christmas trees with gold stars";
                case ChristmasDecoration.SleighBells:
                    return "Gold bell pattern; bells jingle while you fly or drive";
                default: return string.Empty;
            }
        }

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + SeasonalKeys.SuffixFor(id);
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + SeasonalKeys.SuffixForMod(modId);
        }

        public static string KeyForCurrentVehicle()
        {
            return KeyPrefix + SeasonalKeys.SuffixForCurrentVehicle();
        }

        /// <summary>Saved set for a key; missing/garbage = all off.</summary>
        public static ChristmasDecoration Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return ChristmasDecoration.None;
            }
            int mask = PlayerPrefs.GetInt(key, 0);
            return (ChristmasDecoration)(mask & (int)ChristmasDecoration.All);
        }

        public static void Set(string key, ChristmasDecoration value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            int mask = (int)value & (int)ChristmasDecoration.All;
            if (mask == 0)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetInt(key, mask);
            }
            PlayerPrefs.Save();
        }

        /// <summary>Flips one toggle, saves, returns the new set.</summary>
        public static ChristmasDecoration Toggle(string key,
            ChristmasDecoration decoration)
        {
            ChristmasDecoration next = Get(key) ^ decoration;
            Set(key, next);
            return next;
        }
    }

    public static class HalloweenStore
    {
        private const string KeyPrefix = "Groundfire.Halloween.";

        /// <summary>The twelve toggles in UI order.</summary>
        public static readonly HalloweenDecoration[] All =
        {
            HalloweenDecoration.JackOLantern,
            HalloweenDecoration.Ghost,
            HalloweenDecoration.Skeleton,
            HalloweenDecoration.SpiderWebs,
            HalloweenDecoration.Bats,
            HalloweenDecoration.Fog,
            HalloweenDecoration.WitchHat,
            HalloweenDecoration.Vampire,
            HalloweenDecoration.Zombie,
            HalloweenDecoration.HauntedLights,
            HalloweenDecoration.Tombstone,
            HalloweenDecoration.SpookySounds,
        };

        public static string Name(HalloweenDecoration decoration)
        {
            switch (decoration)
            {
                case HalloweenDecoration.JackOLantern: return "Jack-o'-lantern";
                case HalloweenDecoration.Ghost: return "Ghost";
                case HalloweenDecoration.Skeleton: return "Skeleton";
                case HalloweenDecoration.SpiderWebs: return "Spider webs";
                case HalloweenDecoration.Bats: return "Bats";
                case HalloweenDecoration.Fog: return "Fog";
                case HalloweenDecoration.WitchHat: return "Witch hat";
                case HalloweenDecoration.Vampire: return "Vampire";
                case HalloweenDecoration.Zombie: return "Zombie";
                case HalloweenDecoration.HauntedLights: return "Haunted lights";
                case HalloweenDecoration.Tombstone: return "Tombstone";
                case HalloweenDecoration.SpookySounds: return "Spooky sounds";
                default: return decoration.ToString();
            }
        }

        public static string Description(HalloweenDecoration decoration)
        {
            switch (decoration)
            {
                case HalloweenDecoration.JackOLantern:
                    return "Texture: grinning orange pumpkin faces";
                case HalloweenDecoration.Ghost:
                    return "Texture: white ghost silhouettes";
                case HalloweenDecoration.Skeleton:
                    return "Texture: bone-white skulls, ribs and crossed bones";
                case HalloweenDecoration.SpiderWebs:
                    return "Texture: spider webs in the corners, spiders included";
                case HalloweenDecoration.Bats:
                    return "Texture: black bats across pale moons";
                case HalloweenDecoration.Fog:
                    return "Texture: pale fog wash with drifting wisps";
                case HalloweenDecoration.WitchHat:
                    return "Texture: purple witch hats with gold buckles";
                case HalloweenDecoration.Vampire:
                    return "Texture: black-and-red cape chevrons, fangs, blood drops";
                case HalloweenDecoration.Zombie:
                    return "Texture: sickly green wash, stitches and patches";
                case HalloweenDecoration.HauntedLights:
                    return "Texture: purple, orange and green haunted light strings";
                case HalloweenDecoration.Tombstone:
                    return "Texture: grey tombstones with crosses";
                case HalloweenDecoration.SpookySounds:
                    return "Moon-and-stars pattern; spooky sounds while you fly or drive";
                default: return string.Empty;
            }
        }

        public static string KeyFor(VehicleId id)
        {
            return KeyPrefix + SeasonalKeys.SuffixFor(id);
        }

        public static string KeyForMod(string modId)
        {
            return KeyPrefix + SeasonalKeys.SuffixForMod(modId);
        }

        public static string KeyForCurrentVehicle()
        {
            return KeyPrefix + SeasonalKeys.SuffixForCurrentVehicle();
        }

        /// <summary>Saved set for a key; missing/garbage = all off.</summary>
        public static HalloweenDecoration Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return HalloweenDecoration.None;
            }
            int mask = PlayerPrefs.GetInt(key, 0);
            return (HalloweenDecoration)(mask & (int)HalloweenDecoration.All);
        }

        public static void Set(string key, HalloweenDecoration value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            int mask = (int)value & (int)HalloweenDecoration.All;
            if (mask == 0)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetInt(key, mask);
            }
            PlayerPrefs.Save();
        }

        /// <summary>Flips one toggle, saves, returns the new set.</summary>
        public static HalloweenDecoration Toggle(string key,
            HalloweenDecoration decoration)
        {
            HalloweenDecoration next = Get(key) ^ decoration;
            Set(key, next);
            return next;
        }
    }

    /// <summary>
    /// Per-root record of what the texture applier changed, so the
    /// original (painted or default) materials restore exactly.
    /// A component on the vehicle root itself — no child object,
    /// no mesh, nothing in the silhouette.
    /// </summary>
    public class SeasonalTextureState : MonoBehaviour
    {
        public ChristmasDecoration Christmas;
        public HalloweenDecoration Halloween;
        public bool Suspended;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        public readonly List<Material[]> Originals = new List<Material[]>();
        public readonly List<Material> Clones = new List<Material>();
        public readonly List<string> CacheKeys = new List<string>();
    }

    public static class SeasonalDecorations
    {
        // Legacy v388 mesh-set child names: removed on sight so a
        // vehicle built before the texture redo never keeps both.
        private const string LegacyChristmasRoot = "ChristmasDecorations";
        private const string LegacyHalloweenRoot = "HalloweenDecorations";

        private const int MaxTextureSize = 1024;
        private const int SolidSheetSize = 512;
        private const int MaxCacheEntries = 32;

        // Non-hull parts never decorated (the VehiclePaint list).
        private static readonly string[] SkipNameKeywords = new string[]
        {
            "glow", "underglow", "thruster", "flame", "exhaust",
            "tire", "wheel", "canopy", "windshield", "glass",
            "light", "gunbarrel", "gunbase", "rollbar",
            "beam", "dive", "christmas", "halloween",
        };

        private class CacheEntry
        {
            public Texture2D Texture;
            public int Refs;
            public int LastUse;
        }

        private static readonly Dictionary<string, CacheEntry> textureCache =
            new Dictionary<string, CacheEntry>();
        private static int cacheClock;

        /// <summary>Applies both seasons' sets to a vehicle root
        /// as texture only. Restores the recorded originals first,
        /// so toggles never compound and all-off is an exact
        /// restore of the saved paint / default texture.</summary>
        public static void Apply(GameObject vehicleRoot,
            ChristmasDecoration christmas, HalloweenDecoration halloween)
        {
            if (vehicleRoot == null)
            {
                return;
            }
            RemoveLegacyChildren(vehicleRoot);
            christmas &= ChristmasDecoration.All;
            halloween &= HalloweenDecoration.All;

            SeasonalTextureState state =
                vehicleRoot.GetComponent<SeasonalTextureState>();
            if (state != null)
            {
                RestoreOriginals(state);
            }
            if (christmas == ChristmasDecoration.None
                && halloween == HalloweenDecoration.None)
            {
                if (state != null)
                {
                    UnityEngine.Object.Destroy(state);
                }
                SeasonalAudio audio =
                    vehicleRoot.GetComponent<SeasonalAudio>();
                if (audio != null)
                {
                    UnityEngine.Object.Destroy(audio);
                }
                return;
            }
            if (state == null)
            {
                state = vehicleRoot.AddComponent<SeasonalTextureState>();
            }
            state.Christmas = christmas;
            state.Halloween = halloween;
            state.Suspended = false;

            Renderer[] renderers =
                vehicleRoot.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null || renderer is ParticleSystemRenderer
                    || renderer is TrailRenderer || renderer is LineRenderer
                    || IsSkippedPart(renderer.gameObject.name))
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
                    replacement[i] = orig;
                    if (orig == null || !orig.HasProperty("_BaseMap"))
                    {
                        continue;
                    }
                    Color baseColor = orig.HasProperty("_BaseColor")
                        ? orig.GetColor("_BaseColor") : Color.white;
                    if (baseColor.a < 0.99f)
                    {
                        // Translucent part (beam/glow shells):
                        // never bake motifs into it.
                        continue;
                    }
                    Texture2D baseMap = orig.GetTexture("_BaseMap") as Texture2D;
                    string cacheKey;
                    Texture2D composited = Composite(baseMap, baseColor,
                        christmas, halloween, out cacheKey);
                    if (composited == null)
                    {
                        continue;
                    }
                    Material clone = new Material(orig);
                    clone.name = orig.name + " (seasonal texture)";
                    clone.SetTexture("_BaseMap", composited);
                    if (baseMap == null)
                    {
                        // Generated sheet already carries the base
                        // colour; keeping the multiplier would
                        // square it darker.
                        clone.SetColor("_BaseColor", Color.white);
                    }
                    state.Clones.Add(clone);
                    state.CacheKeys.Add(cacheKey);
                    replacement[i] = clone;
                    changed = true;
                }
                if (changed)
                {
                    state.Renderers.Add(renderer);
                    state.Originals.Add(shared);
                    renderer.materials = replacement;
                }
            }

            bool bells = (christmas & ChristmasDecoration.SleighBells) != 0;
            bool spooky = (halloween & HalloweenDecoration.SpookySounds) != 0;
            SeasonalAudio seasonalAudio =
                vehicleRoot.GetComponent<SeasonalAudio>();
            if (bells || spooky)
            {
                if (seasonalAudio == null)
                {
                    seasonalAudio = vehicleRoot.AddComponent<SeasonalAudio>();
                }
                seasonalAudio.Configure(bells, spooky);
            }
            else if (seasonalAudio != null)
            {
                UnityEngine.Object.Destroy(seasonalAudio);
            }
        }

        /// <summary>Applies the saved Christmas + Halloween sets
        /// for a vehicle key suffix (VehicleId name or mod:...).</summary>
        public static void ApplySaved(GameObject vehicleRoot, string suffix)
        {
            Apply(vehicleRoot,
                ChristmasStore.Get("Groundfire.Christmas." + suffix),
                HalloweenStore.Get("Groundfire.Halloween." + suffix));
        }

        /// <summary>Applies the equipped vehicle's saved sets to
        /// the live player vehicle (spawn path, after paint).</summary>
        public static void ApplyToPlayerVehicle()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return;
            }
            ApplySaved(gm.PlayerVehicle.gameObject,
                SeasonalKeys.SuffixForCurrentVehicle());
        }

        public static void Remove(GameObject vehicleRoot)
        {
            Apply(vehicleRoot, ChristmasDecoration.None,
                HalloweenDecoration.None);
        }

        /// <summary>VehiclePaint hook: before an external repaint
        /// re-bakes from the live materials, restore the recorded
        /// originals so paint never bakes the motifs in. Masks are
        /// remembered on the state for AfterExternalRepaint.</summary>
        public static void BeforeExternalRepaint(GameObject vehicleRoot)
        {
            if (vehicleRoot == null)
            {
                return;
            }
            SeasonalTextureState state =
                vehicleRoot.GetComponent<SeasonalTextureState>();
            if (state == null || state.Suspended)
            {
                return;
            }
            RestoreOriginals(state);
            state.Suspended = true;
        }

        /// <summary>VehiclePaint hook: re-composite the remembered
        /// seasonal sets over the fresh paint.</summary>
        public static void AfterExternalRepaint(GameObject vehicleRoot)
        {
            if (vehicleRoot == null)
            {
                return;
            }
            SeasonalTextureState state =
                vehicleRoot.GetComponent<SeasonalTextureState>();
            if (state == null || !state.Suspended)
            {
                return;
            }
            Apply(vehicleRoot, state.Christmas, state.Halloween);
        }

        private static void RestoreOriginals(SeasonalTextureState state)
        {
            for (int i = 0; i < state.Renderers.Count; i++)
            {
                if (state.Renderers[i] != null)
                {
                    state.Renderers[i].materials = state.Originals[i];
                }
            }
            for (int i = 0; i < state.Clones.Count; i++)
            {
                if (state.Clones[i] != null)
                {
                    UnityEngine.Object.Destroy(state.Clones[i]);
                }
            }
            for (int i = 0; i < state.CacheKeys.Count; i++)
            {
                ReleaseCached(state.CacheKeys[i]);
            }
            state.Renderers.Clear();
            state.Originals.Clear();
            state.Clones.Clear();
            state.CacheKeys.Clear();
        }

        private static void RemoveLegacyChildren(GameObject vehicleRoot)
        {
            Transform legacy = vehicleRoot.transform.Find(LegacyChristmasRoot);
            if (legacy != null)
            {
                UnityEngine.Object.DestroyImmediate(legacy.gameObject);
            }
            legacy = vehicleRoot.transform.Find(LegacyHalloweenRoot);
            if (legacy != null)
            {
                UnityEngine.Object.DestroyImmediate(legacy.gameObject);
            }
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

        // ----------------------------------------------------------
        // Compositing + cache. One composited texture per source
        // texture + masks (+ base colour for solid sheets), shared
        // by every renderer/vehicle using it, reference counted.
        // ----------------------------------------------------------
        private static Texture2D Composite(Texture2D baseMap, Color baseColor,
            ChristmasDecoration christmas, HalloweenDecoration halloween,
            out string cacheKey)
        {
            cacheKey = (baseMap != null
                    ? "tex" + baseMap.GetInstanceID()
                    : "solid" + ColorUtility.ToHtmlStringRGBA(baseColor))
                + "|c" + (int)christmas + "|h" + (int)halloween;
            CacheEntry entry;
            if (textureCache.TryGetValue(cacheKey, out entry)
                && entry.Texture != null)
            {
                entry.Refs++;
                entry.LastUse = ++cacheClock;
                return entry.Texture;
            }

            Color32[] pixels;
            int width;
            int height;
            if (baseMap != null)
            {
                Color32[] src = VehiclePaint.ReadablePixels(baseMap);
                if (src == null || src.Length != baseMap.width * baseMap.height)
                {
                    cacheKey = null;
                    return null;
                }
                width = Mathf.Min(baseMap.width, MaxTextureSize);
                height = Mathf.Min(baseMap.height, MaxTextureSize);
                pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                {
                    int sy = y * baseMap.height / height;
                    for (int x = 0; x < width; x++)
                    {
                        int sx = x * baseMap.width / width;
                        pixels[y * width + x] = src[sy * baseMap.width + sx];
                    }
                }
            }
            else
            {
                width = SolidSheetSize;
                height = SolidSheetSize;
                pixels = new Color32[width * height];
                Color32 fill = baseColor;
                fill.a = 255;
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = fill;
                }
            }

            SeasonalMotifs.Draw(pixels, width, height, christmas, halloween);

            Texture2D result = new Texture2D(width, height,
                TextureFormat.RGBA32, true);
            result.name = "SeasonalTexture_c" + (int)christmas
                + "_h" + (int)halloween;
            result.wrapMode = baseMap != null
                ? baseMap.wrapMode : TextureWrapMode.Repeat;
            result.filterMode = FilterMode.Bilinear;
            result.anisoLevel = 4;
            result.SetPixels32(pixels);
            result.Apply(true, true);

            entry = new CacheEntry();
            entry.Texture = result;
            entry.Refs = 1;
            entry.LastUse = ++cacheClock;
            textureCache[cacheKey] = entry;
            TrimCache();
            return result;
        }

        private static void ReleaseCached(string cacheKey)
        {
            if (string.IsNullOrEmpty(cacheKey))
            {
                return;
            }
            CacheEntry entry;
            if (!textureCache.TryGetValue(cacheKey, out entry))
            {
                return;
            }
            entry.Refs--;
            if (entry.Refs <= 0)
            {
                textureCache.Remove(cacheKey);
                if (entry.Texture != null)
                {
                    UnityEngine.Object.Destroy(entry.Texture);
                }
            }
        }

        private static void TrimCache()
        {
            while (textureCache.Count > MaxCacheEntries)
            {
                string oldestKey = null;
                int oldestUse = int.MaxValue;
                foreach (KeyValuePair<string, CacheEntry> pair in textureCache)
                {
                    if (pair.Value.Refs <= 0 && pair.Value.LastUse < oldestUse)
                    {
                        oldestUse = pair.Value.LastUse;
                        oldestKey = pair.Key;
                    }
                }
                if (oldestKey == null)
                {
                    return;
                }
                CacheEntry entry = textureCache[oldestKey];
                textureCache.Remove(oldestKey);
                if (entry.Texture != null)
                {
                    UnityEngine.Object.Destroy(entry.Texture);
                }
            }
        }
    }

    /// <summary>Back-compat wrapper: the v388 call sites now
    /// apply BOTH seasons (Christmas mask + saved Halloween).</summary>
    public static class ChristmasDecorations
    {
        public static void Apply(GameObject vehicleRoot,
            ChristmasDecoration decorations)
        {
            SeasonalTextureState state = vehicleRoot != null
                ? vehicleRoot.GetComponent<SeasonalTextureState>() : null;
            SeasonalDecorations.Apply(vehicleRoot, decorations,
                state != null ? state.Halloween : HalloweenDecoration.None);
        }

        public static void ApplySaved(GameObject vehicleRoot, string key)
        {
            // key is a full Christmas store key; recover the suffix.
            string suffix = key != null
                && key.StartsWith("Groundfire.Christmas.", StringComparison.Ordinal)
                ? key.Substring("Groundfire.Christmas.".Length) : key;
            SeasonalDecorations.ApplySaved(vehicleRoot, suffix);
        }

        public static void ApplyToPlayerVehicle()
        {
            SeasonalDecorations.ApplyToPlayerVehicle();
        }

        public static void Remove(GameObject vehicleRoot)
        {
            SeasonalDecorations.Remove(vehicleRoot);
        }
    }

    /// <summary>
    /// Procedural motif painter. Everything is drawn in normalised
    /// texture space (u,v in 0..1, v up) as repeating patterns, so
    /// the same code decorates a car texture, a ship atlas and a
    /// generated solid sheet. Stacking order is defined: base
    /// washes/stripes, then patterns, then icon motifs — Christmas
    /// before Halloween within each stage.
    /// </summary>
    public static class SeasonalMotifs
    {
        private class Canvas
        {
            public Color32[] P;
            public int W;
            public int H;

            public void Blend(float u, float v, Color color, float alpha)
            {
                int x = Mathf.FloorToInt(u * W);
                int y = Mathf.FloorToInt(v * H);
                if (x < 0 || x >= W || y < 0 || y >= H || alpha <= 0f)
                {
                    return;
                }
                int i = y * W + x;
                Color32 c = P[i];
                float a = Mathf.Clamp01(alpha);
                c.r = (byte)Mathf.Clamp(Mathf.RoundToInt(
                    c.r + (color.r * 255f - c.r) * a), 0, 255);
                c.g = (byte)Mathf.Clamp(Mathf.RoundToInt(
                    c.g + (color.g * 255f - c.g) * a), 0, 255);
                c.b = (byte)Mathf.Clamp(Mathf.RoundToInt(
                    c.b + (color.b * 255f - c.b) * a), 0, 255);
                P[i] = c;
            }

            // Filled rect in u,v (v0 bottom).
            public void Rect(float u0, float v0, float u1, float v1,
                Color color, float alpha)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(u0 * W));
                int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(u1 * W));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(v0 * H));
                int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(v1 * H));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        Blend(x / (float)W, y / (float)H, color, alpha);
                    }
                }
            }

            // Ellipse, radii in u/v units.
            public void Ellipse(float cu, float cv, float ru, float rv,
                Color color, float alpha)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((cu - ru) * W));
                int x1 = Mathf.Min(W - 1, Mathf.CeilToInt((cu + ru) * W));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((cv - rv) * H));
                int y1 = Mathf.Min(H - 1, Mathf.CeilToInt((cv + rv) * H));
                for (int y = y0; y <= y1; y++)
                {
                    float dv = (y / (float)H - cv) / rv;
                    for (int x = x0; x <= x1; x++)
                    {
                        float du = (x / (float)W - cu) / ru;
                        if (du * du + dv * dv <= 1f)
                        {
                            Blend(x / (float)W, y / (float)H, color, alpha);
                        }
                    }
                }
            }

            // Ring (ellipse outline with thickness in u units).
            public void Ring(float cu, float cv, float ru, float rv,
                float thick, Color color, float alpha)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((cu - ru) * W));
                int x1 = Mathf.Min(W - 1, Mathf.CeilToInt((cu + ru) * W));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((cv - rv) * H));
                int y1 = Mathf.Min(H - 1, Mathf.CeilToInt((cv + rv) * H));
                float inner = 1f - thick / Mathf.Max(ru, rv);
                for (int y = y0; y <= y1; y++)
                {
                    float dv = (y / (float)H - cv) / rv;
                    for (int x = x0; x <= x1; x++)
                    {
                        float du = (x / (float)W - cu) / ru;
                        float d = du * du + dv * dv;
                        if (d <= 1f && d >= inner * inner)
                        {
                            Blend(x / (float)W, y / (float)H, color, alpha);
                        }
                    }
                }
            }

            // Thick line segment, width in u units.
            public void Line(float u0, float v0, float u1, float v1,
                float width, Color color, float alpha)
            {
                int steps = Mathf.Max(2, Mathf.CeilToInt(
                    Mathf.Sqrt((u1 - u0) * (u1 - u0) + (v1 - v0) * (v1 - v0))
                    * Mathf.Max(W, H)));
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Ellipse(u0 + (u1 - u0) * t, v0 + (v1 - v0) * t,
                        width * 0.5f, width * 0.5f * W / Mathf.Max(1, H),
                        color, alpha);
                }
            }

            // Filled triangle.
            public void Triangle(float au, float av, float bu, float bv,
                float cu, float cv, Color color, float alpha)
            {
                float u0 = Mathf.Min(au, Mathf.Min(bu, cu));
                float u1 = Mathf.Max(au, Mathf.Max(bu, cu));
                float v0 = Mathf.Min(av, Mathf.Min(bv, cv));
                float v1 = Mathf.Max(av, Mathf.Max(bv, cv));
                int x0 = Mathf.Max(0, Mathf.FloorToInt(u0 * W));
                int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(u1 * W));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(v0 * H));
                int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(v1 * H));
                float denom = (bv - cv) * (au - cu) + (cu - bu) * (av - cv);
                if (Mathf.Abs(denom) < 1e-9f)
                {
                    return;
                }
                for (int y = y0; y <= y1; y++)
                {
                    float v = y / (float)H;
                    for (int x = x0; x <= x1; x++)
                    {
                        float u = x / (float)W;
                        float w0 = ((bv - cv) * (u - cu)
                            + (cu - bu) * (v - cv)) / denom;
                        float w1 = ((cv - av) * (u - cu)
                            + (au - cu) * (v - cv)) / denom;
                        float w2 = 1f - w0 - w1;
                        if (w0 >= 0f && w1 >= 0f && w2 >= 0f)
                        {
                            Blend(u, v, color, alpha);
                        }
                    }
                }
            }

            // Four-point star / sparkle.
            public void Star(float cu, float cv, float r,
                Color color, float alpha)
            {
                Triangle(cu, cv + r, cu - r * 0.28f, cv, cu + r * 0.28f, cv,
                    color, alpha);
                Triangle(cu, cv - r, cu - r * 0.28f, cv, cu + r * 0.28f, cv,
                    color, alpha);
                Triangle(cu - r, cv, cu, cv - r * 0.28f, cu, cv + r * 0.28f,
                    color, alpha);
                Triangle(cu + r, cv, cu, cv - r * 0.28f, cu, cv + r * 0.28f,
                    color, alpha);
            }
        }

        private static Color C(float r, float g, float b)
        {
            return new Color(r, g, b);
        }

        // Deterministic 0..1 hash for scatter placement.
        private static float Hash(int seed)
        {
            float s = Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        public static void Draw(Color32[] pixels, int width, int height,
            ChristmasDecoration christmas, HalloweenDecoration halloween)
        {
            Canvas c = new Canvas { P = pixels, W = width, H = height };

            // Stage 1 — base washes / stripes.
            if ((christmas & ChristmasDecoration.Gingerbread) != 0) Gingerbread(c);
            if ((christmas & ChristmasDecoration.CandyCane) != 0) CandyStripes(c);
            if ((christmas & ChristmasDecoration.Snow) != 0) SnowWash(c);
            if ((halloween & HalloweenDecoration.Fog) != 0) FogWash(c);
            if ((halloween & HalloweenDecoration.Vampire) != 0) VampireWash(c);
            if ((halloween & HalloweenDecoration.Zombie) != 0) ZombieWash(c);

            // Stage 2 — patterns.
            if ((christmas & ChristmasDecoration.Lights) != 0) LightStrings(c, false);
            if ((christmas & ChristmasDecoration.SleighBells) != 0) BellPattern(c);
            if ((halloween & HalloweenDecoration.HauntedLights) != 0) LightStrings(c, true);
            if ((halloween & HalloweenDecoration.SpiderWebs) != 0) SpiderWebs(c);
            if ((halloween & HalloweenDecoration.SpookySounds) != 0) MoonStars(c);

            // Stage 3 — icon motifs, tiled.
            if ((christmas & ChristmasDecoration.Wreath) != 0) Tile(c, 3, 3, Wreath);
            if ((christmas & ChristmasDecoration.SantaHat) != 0) Tile(c, 3, 3, SantaHat);
            if ((christmas & ChristmasDecoration.Reindeer) != 0) Tile(c, 3, 3, Reindeer);
            if ((christmas & ChristmasDecoration.CandyCane) != 0) Tile(c, 4, 4, CandyCaneIcon);
            if ((christmas & ChristmasDecoration.Presents) != 0) Tile(c, 3, 3, Present);
            if ((christmas & ChristmasDecoration.Tree) != 0) Tile(c, 3, 3, Tree);
            if ((halloween & HalloweenDecoration.JackOLantern) != 0) Tile(c, 3, 3, Pumpkin);
            if ((halloween & HalloweenDecoration.Ghost) != 0) Tile(c, 3, 3, Ghost);
            if ((halloween & HalloweenDecoration.Skeleton) != 0) Tile(c, 3, 3, Skeleton);
            if ((halloween & HalloweenDecoration.Bats) != 0) Tile(c, 3, 3, BatMoon);
            if ((halloween & HalloweenDecoration.WitchHat) != 0) Tile(c, 3, 3, WitchHat);
            if ((halloween & HalloweenDecoration.Tombstone) != 0) Tile(c, 3, 3, Tombstone);
        }

        private delegate void Icon(Canvas c, float cu, float cv, float s, int seed);

        // Repeats an icon on a cols x rows grid, alternate rows
        // offset half a tile so seams still carry motifs.
        private static void Tile(Canvas c, int cols, int rows, Icon icon)
        {
            float tw = 1f / cols;
            float th = 1f / rows;
            float s = Mathf.Min(tw, th) * 0.42f;
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    float cu = (col + 0.5f) * tw
                        + (row % 2 == 1 ? tw * 0.25f : -tw * 0.25f);
                    float cv = (row + 0.5f) * th;
                    icon(c, cu, cv, s, row * 31 + col * 7 + cols);
                }
            }
        }

        // ---------------- Stage 1: washes ----------------

        private static void Gingerbread(Canvas c)
        {
            Color brown = C(0.45f, 0.26f, 0.12f);
            Color icing = C(0.98f, 0.96f, 0.90f);
            c.Rect(0f, 0f, 1f, 1f, brown, 0.45f);
            // Icing scallop bands.
            for (int band = 0; band < 4; band++)
            {
                float v = 0.125f + band * 0.25f;
                for (int i = 0; i < 16; i++)
                {
                    c.Ellipse((i + 0.5f) / 16f, v, 1f / 32f, 0.018f,
                        icing, 0.9f);
                }
            }
            // Gumdrops.
            Color[] drops =
            {
                C(0.85f, 0.15f, 0.20f), C(0.20f, 0.70f, 0.30f),
                C(0.95f, 0.75f, 0.20f), C(0.30f, 0.50f, 0.95f),
                C(0.90f, 0.40f, 0.75f),
            };
            for (int i = 0; i < 40; i++)
            {
                c.Ellipse(Hash(i * 3 + 1), Hash(i * 3 + 2), 0.016f, 0.016f,
                    drops[i % drops.Length], 0.95f);
            }
        }

        private static void CandyStripes(Canvas c)
        {
            Color red = C(0.82f, 0.10f, 0.14f);
            Color white = C(0.97f, 0.97f, 0.95f);
            // Diagonal red/white stripes over the whole texture.
            int step = Mathf.Max(2, c.W / 256);
            for (int y = 0; y < c.H; y += step)
            {
                for (int x = 0; x < c.W; x += step)
                {
                    float u = x / (float)c.W;
                    float v = y / (float)c.H;
                    float phase = (u + v) * 6f;
                    bool redBand = Mathf.Floor(phase) % 2f == 0f;
                    c.Rect(u, v, u + step / (float)c.W,
                        v + step / (float)c.H,
                        redBand ? red : white, redBand ? 0.55f : 0.45f);
                }
            }
        }

        private static void SnowWash(Canvas c)
        {
            Color snow = C(0.96f, 0.98f, 1f);
            // White cap fading down from the top of the texture.
            int bands = 24;
            for (int i = 0; i < bands; i++)
            {
                float v0 = 1f - (i + 1) / (float)bands * 0.45f;
                float v1 = 1f - i / (float)bands * 0.45f;
                float alpha = 0.85f * (1f - i / (float)bands);
                c.Rect(0f, v0, 1f, v1, snow, alpha);
            }
            // Snowflakes.
            for (int i = 0; i < 60; i++)
            {
                float u = Hash(i * 5 + 11);
                float v = Hash(i * 5 + 12);
                float r = 0.008f + Hash(i * 5 + 13) * 0.010f;
                c.Star(u, v, r, snow, 0.9f);
                c.Ellipse(u, v, r * 0.3f, r * 0.3f, snow, 0.9f);
            }
        }

        private static void FogWash(Canvas c)
        {
            Color fog = C(0.78f, 0.84f, 0.80f);
            c.Rect(0f, 0f, 1f, 1f, fog, 0.30f);
            // Drifting wisps: soft horizontal bands, denser low.
            for (int i = 0; i < 10; i++)
            {
                float v = Hash(i * 7 + 21) * 0.9f;
                float thick = 0.03f + Hash(i * 7 + 22) * 0.05f;
                float alpha = 0.18f + (1f - v) * 0.30f;
                for (int seg = 0; seg < 8; seg++)
                {
                    float u = seg / 8f + Hash(i * 13 + seg) * 0.04f;
                    c.Ellipse(u, v + Mathf.Sin(seg * 1.3f + i) * 0.015f,
                        0.09f, thick, fog, alpha);
                }
            }
        }

        private static void VampireWash(Canvas c)
        {
            Color black = C(0.08f, 0.05f, 0.10f);
            Color blood = C(0.55f, 0.05f, 0.10f);
            c.Rect(0f, 0f, 1f, 1f, black, 0.35f);
            // Cape-collar chevrons.
            for (int row = 0; row < 3; row++)
            {
                float v = 0.18f + row * 0.32f;
                for (int i = 0; i < 4; i++)
                {
                    float u = (i + 0.5f) / 4f;
                    c.Triangle(u - 0.11f, v + 0.10f, u + 0.11f, v + 0.10f,
                        u, v - 0.08f, blood, 0.75f);
                    // Fangs under each chevron point.
                    c.Triangle(u - 0.045f, v - 0.02f, u - 0.015f, v - 0.02f,
                        u - 0.03f, v - 0.10f, C(0.97f, 0.97f, 0.94f), 0.95f);
                    c.Triangle(u + 0.015f, v - 0.02f, u + 0.045f, v - 0.02f,
                        u + 0.03f, v - 0.10f, C(0.97f, 0.97f, 0.94f), 0.95f);
                }
            }
            // Blood drops.
            for (int i = 0; i < 24; i++)
            {
                float u = Hash(i * 3 + 31);
                float v = Hash(i * 3 + 32);
                c.Ellipse(u, v, 0.010f, 0.016f, blood, 0.9f);
                c.Triangle(u - 0.010f, v + 0.008f, u + 0.010f, v + 0.008f,
                    u, v + 0.035f, blood, 0.9f);
            }
        }

        private static void ZombieWash(Canvas c)
        {
            Color sick = C(0.42f, 0.58f, 0.30f);
            Color dark = C(0.16f, 0.24f, 0.12f);
            c.Rect(0f, 0f, 1f, 1f, sick, 0.40f);
            // Mottled patches.
            for (int i = 0; i < 36; i++)
            {
                c.Ellipse(Hash(i * 3 + 41), Hash(i * 3 + 42),
                    0.04f + Hash(i * 3 + 43) * 0.05f,
                    0.03f + Hash(i * 3 + 44) * 0.04f,
                    i % 2 == 0 ? dark : sick, 0.35f);
            }
            // Stitch lines with cross stitches.
            for (int s = 0; s < 5; s++)
            {
                float v = 0.12f + s * 0.19f;
                float u0 = Hash(s * 9 + 51) * 0.3f;
                float u1 = u0 + 0.45f + Hash(s * 9 + 52) * 0.3f;
                c.Line(u0, v, u1, v + 0.03f, 0.006f, dark, 0.9f);
                for (int i = 0; i < 7; i++)
                {
                    float u = u0 + (u1 - u0) * (i + 0.5f) / 7f;
                    float vv = v + 0.03f * (i + 0.5f) / 7f;
                    c.Line(u - 0.012f, vv - 0.020f, u + 0.012f, vv + 0.020f,
                        0.005f, C(0.10f, 0.10f, 0.10f), 0.9f);
                }
            }
        }

        // ---------------- Stage 2: patterns ----------------

        private static void LightStrings(Canvas c, bool haunted)
        {
            Color[] bulbs = haunted
                ? new[]
                {
                    C(0.62f, 0.25f, 0.95f), C(0.98f, 0.52f, 0.10f),
                    C(0.35f, 0.95f, 0.40f), C(0.95f, 0.85f, 0.25f),
                }
                : new[]
                {
                    C(0.90f, 0.15f, 0.18f), C(0.20f, 0.75f, 0.30f),
                    C(0.98f, 0.80f, 0.20f), C(0.25f, 0.50f, 0.98f),
                    C(0.95f, 0.45f, 0.80f),
                };
            Color wire = C(0.10f, 0.14f, 0.10f);
            // Sagging strings across the texture.
            for (int row = 0; row < 4; row++)
            {
                float baseV = 0.14f + row * 0.24f;
                int count = 14;
                float prevU = 0f;
                float prevV = baseV;
                for (int i = 0; i <= count; i++)
                {
                    float u = i / (float)count;
                    float sag = Mathf.Sin(u * Mathf.PI * 3f) * 0.028f;
                    float v = baseV + sag;
                    if (i > 0)
                    {
                        c.Line(prevU, prevV, u, v, 0.004f, wire, 0.85f);
                    }
                    prevU = u;
                    prevV = v;
                    if (i < count)
                    {
                        float bu = (i + 0.5f) / count;
                        float bv = baseV
                            + Mathf.Sin(bu * Mathf.PI * 3f) * 0.028f - 0.022f;
                        Color bulb = bulbs[(i + row * 2) % bulbs.Length];
                        c.Ellipse(bu, bv, 0.020f, 0.020f, bulb, 0.35f);
                        c.Ellipse(bu, bv, 0.011f, 0.014f, bulb, 0.98f);
                        c.Ellipse(bu - 0.003f, bv + 0.005f, 0.0035f, 0.004f,
                            C(1f, 1f, 1f), 0.9f);
                    }
                }
            }
        }

        private static void BellPattern(Canvas c)
        {
            Color gold = C(0.95f, 0.75f, 0.22f);
            Color darkGold = C(0.62f, 0.42f, 0.10f);
            Color red = C(0.80f, 0.12f, 0.16f);
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 6; col++)
                {
                    float u = (col + 0.5f) / 6f
                        + (row % 2 == 1 ? 1f / 24f : -1f / 24f);
                    float v = 0.13f + row * 0.25f;
                    c.Ellipse(u, v, 0.026f, 0.026f, gold, 0.98f);
                    c.Rect(u - 0.026f, v - 0.008f, u + 0.026f, v - 0.002f,
                        darkGold, 0.95f);
                    c.Ellipse(u, v - 0.016f, 0.006f, 0.006f, darkGold, 0.98f);
                    c.Ellipse(u, v + 0.030f, 0.010f, 0.008f, red, 0.98f);
                    c.Ellipse(u - 0.009f, v + 0.010f, 0.007f, 0.007f,
                        C(1f, 0.95f, 0.75f), 0.9f);
                }
            }
        }

        private static void SpiderWebs(Canvas c)
        {
            Color web = C(0.92f, 0.94f, 0.96f);
            // Webs fanning from corners and edge midpoints.
            float[,] anchors =
            {
                { 0f, 1f }, { 1f, 1f }, { 0f, 0f }, { 1f, 0f },
                { 0.5f, 1f }, { 0.5f, 0f },
            };
            for (int a = 0; a < anchors.GetLength(0); a++)
            {
                float au = anchors[a, 0];
                float av = anchors[a, 1];
                float dirU = au < 0.5f ? 1f : au > 0.5f ? -1f : 0f;
                float dirV = av > 0.5f ? -1f : 1f;
                int spokes = 7;
                float radius = 0.30f;
                for (int s = 0; s < spokes; s++)
                {
                    float t = s / (float)(spokes - 1);
                    float ang = t * Mathf.PI * 0.5f;
                    float eu = au + dirU * Mathf.Cos(ang) * radius
                        + (dirU == 0f ? (t - 0.5f) * radius * 1.4f : 0f);
                    float ev = av + dirV * Mathf.Sin(ang) * radius;
                    c.Line(au, av, eu, ev, 0.0035f, web, 0.85f);
                }
                for (int ring = 1; ring <= 4; ring++)
                {
                    float rr = radius * ring / 4f;
                    float prevU = au + dirU * rr
                        + (dirU == 0f ? -rr * 0.7f : 0f);
                    float prevV = av;
                    for (int s = 1; s < spokes; s++)
                    {
                        float t = s / (float)(spokes - 1);
                        float ang = t * Mathf.PI * 0.5f;
                        float eu = au + dirU * Mathf.Cos(ang) * rr
                            + (dirU == 0f ? (t - 0.5f) * rr * 1.4f : 0f);
                        float ev = av + dirV * Mathf.Sin(ang) * rr;
                        // Sagging arc segment via midpoint pulled in.
                        float mu = (prevU + eu) * 0.5f
                            + (au - (prevU + eu) * 0.5f) * 0.12f;
                        float mv = (prevV + ev) * 0.5f
                            + (av - (prevV + ev) * 0.5f) * 0.12f;
                        c.Line(prevU, prevV, mu, mv, 0.003f, web, 0.8f);
                        c.Line(mu, mv, eu, ev, 0.003f, web, 0.8f);
                        prevU = eu;
                        prevV = ev;
                    }
                }
                // Spider hanging from the web.
                float su = au + dirU * radius * 0.55f;
                float sv = av + dirV * radius * 0.55f;
                c.Line(su, sv - dirV * 0.05f, su, sv, 0.0025f, web, 0.8f);
                c.Ellipse(su, sv, 0.012f, 0.014f, C(0.08f, 0.08f, 0.10f), 0.98f);
                for (int leg = 0; leg < 4; leg++)
                {
                    float ly = sv + (leg - 1.5f) * 0.008f;
                    c.Line(su, ly, su - 0.028f, ly + 0.016f, 0.003f,
                        C(0.08f, 0.08f, 0.10f), 0.95f);
                    c.Line(su, ly, su + 0.028f, ly + 0.016f, 0.003f,
                        C(0.08f, 0.08f, 0.10f), 0.95f);
                }
            }
        }

        private static void MoonStars(Canvas c)
        {
            Color moon = C(0.96f, 0.92f, 0.72f);
            Color night = C(0.10f, 0.10f, 0.28f);
            c.Rect(0f, 0f, 1f, 1f, night, 0.22f);
            for (int i = 0; i < 7; i++)
            {
                float u = 0.10f + Hash(i * 3 + 61) * 0.8f;
                float v = 0.12f + Hash(i * 3 + 62) * 0.76f;
                float r = 0.035f + Hash(i * 3 + 63) * 0.02f;
                c.Ellipse(u, v, r, r, moon, 0.95f);
                c.Ellipse(u + r * 0.45f, v + r * 0.25f, r * 0.85f, r * 0.85f,
                    night, 0.55f);
            }
            for (int i = 0; i < 70; i++)
            {
                c.Star(Hash(i * 3 + 71), Hash(i * 3 + 72),
                    0.006f + Hash(i * 3 + 73) * 0.008f,
                    C(0.98f, 0.96f, 0.85f), 0.9f);
            }
        }

        // ---------------- Stage 3: icons ----------------

        private static void Wreath(Canvas c, float cu, float cv, float s, int seed)
        {
            Color green = C(0.14f, 0.42f, 0.20f);
            Color darkGreen = C(0.08f, 0.30f, 0.14f);
            Color red = C(0.82f, 0.12f, 0.16f);
            c.Ring(cu, cv, s, s, s * 0.42f, green, 0.98f);
            c.Ring(cu, cv, s * 0.82f, s * 0.82f, s * 0.18f, darkGreen, 0.7f);
            for (int i = 0; i < 10; i++)
            {
                float ang = i / 10f * Mathf.PI * 2f + seed;
                float u = cu + Mathf.Cos(ang) * s * 0.80f;
                float v = cv + Mathf.Sin(ang) * s * 0.80f;
                c.Ellipse(u, v, s * 0.11f, s * 0.11f, red, 0.98f);
            }
            // Bow at the bottom.
            float by = cv - s * 0.92f;
            c.Triangle(cu, by, cu - s * 0.42f, by + s * 0.22f,
                cu - s * 0.42f, by - s * 0.22f, red, 0.98f);
            c.Triangle(cu, by, cu + s * 0.42f, by + s * 0.22f,
                cu + s * 0.42f, by - s * 0.22f, red, 0.98f);
            c.Ellipse(cu, by, s * 0.13f, s * 0.13f, C(0.65f, 0.08f, 0.12f), 0.98f);
        }

        private static void SantaHat(Canvas c, float cu, float cv, float s, int seed)
        {
            Color red = C(0.82f, 0.12f, 0.16f);
            Color white = C(0.98f, 0.98f, 0.96f);
            // Floppy cone leaning right, brim, pompom.
            c.Triangle(cu - s * 0.85f, cv - s * 0.45f,
                cu + s * 0.85f, cv - s * 0.45f,
                cu + s * 0.55f, cv + s * 0.85f, red, 0.98f);
            c.Ellipse(cu + s * 0.62f, cv + s * 0.88f, s * 0.24f, s * 0.24f,
                white, 0.98f);
            c.Rect(cu - s * 0.95f, cv - s * 0.72f, cu + s * 0.95f,
                cv - s * 0.38f, white, 0.98f);
            c.Ellipse(cu - s * 0.95f, cv - s * 0.55f, s * 0.17f, s * 0.17f,
                white, 0.98f);
            c.Ellipse(cu + s * 0.95f, cv - s * 0.55f, s * 0.17f, s * 0.17f,
                white, 0.98f);
        }

        private static void Reindeer(Canvas c, float cu, float cv, float s, int seed)
        {
            Color brown = C(0.42f, 0.27f, 0.14f);
            Color face = C(0.62f, 0.44f, 0.28f);
            // Antlers: main beams + tines.
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = cu + side * s * 0.38f;
                float by = cv + s * 0.35f;
                float tx = cu + side * s * 0.85f;
                float ty = cv + s * 1.05f;
                c.Line(bx, by, tx, ty, s * 0.10f, brown, 0.98f);
                for (int tine = 0; tine < 3; tine++)
                {
                    float t = 0.35f + tine * 0.28f;
                    float px = bx + (tx - bx) * t;
                    float py = by + (ty - by) * t;
                    c.Line(px, py, px + side * s * 0.30f, py + s * 0.34f,
                        s * 0.07f, brown, 0.98f);
                }
            }
            // Face + ears + red nose.
            c.Ellipse(cu - s * 0.62f, cv + s * 0.28f, s * 0.26f, s * 0.14f,
                face, 0.98f);
            c.Ellipse(cu + s * 0.62f, cv + s * 0.28f, s * 0.26f, s * 0.14f,
                face, 0.98f);
            c.Ellipse(cu, cv - s * 0.15f, s * 0.52f, s * 0.62f, face, 0.98f);
            c.Ellipse(cu - s * 0.20f, cv + s * 0.08f, s * 0.07f, s * 0.09f,
                C(0.08f, 0.06f, 0.05f), 0.98f);
            c.Ellipse(cu + s * 0.20f, cv + s * 0.08f, s * 0.07f, s * 0.09f,
                C(0.08f, 0.06f, 0.05f), 0.98f);
            c.Ellipse(cu, cv - s * 0.48f, s * 0.30f, s * 0.30f,
                C(0.90f, 0.10f, 0.14f), 0.45f);
            c.Ellipse(cu, cv - s * 0.48f, s * 0.20f, s * 0.20f,
                C(0.92f, 0.12f, 0.16f), 0.98f);
            c.Ellipse(cu - s * 0.06f, cv - s * 0.42f, s * 0.06f, s * 0.06f,
                C(1f, 0.85f, 0.85f), 0.95f);
        }

        private static void CandyCaneIcon(Canvas c, float cu, float cv, float s, int seed)
        {
            Color red = C(0.82f, 0.10f, 0.14f);
            Color white = C(0.98f, 0.98f, 0.96f);
            // Hooked cane: vertical shaft + arc, red bands over white.
            float shaftU = cu - s * 0.25f;
            c.Rect(shaftU - s * 0.16f, cv - s * 0.95f, shaftU + s * 0.16f,
                cv + s * 0.45f, white, 0.98f);
            for (int i = 0; i < 12; i++)
            {
                float ang = Mathf.PI - i / 11f * Mathf.PI;
                float u = cu + s * 0.05f + Mathf.Cos(ang) * s * 0.30f;
                float v = cv + s * 0.45f + Mathf.Sin(ang) * s * 0.42f;
                c.Ellipse(u, v, s * 0.16f, s * 0.16f, white, 0.98f);
            }
            for (int band = 0; band < 4; band++)
            {
                float v = cv - s * 0.85f + band * s * 0.36f;
                c.Triangle(shaftU - s * 0.16f, v, shaftU + s * 0.16f, v + s * 0.14f,
                    shaftU + s * 0.16f, v + s * 0.28f, red, 0.98f);
                c.Triangle(shaftU - s * 0.16f, v, shaftU - s * 0.16f, v + s * 0.14f,
                    shaftU + s * 0.16f, v + s * 0.28f, red, 0.98f);
            }
            for (int i = 0; i < 12; i += 3)
            {
                float ang = Mathf.PI - i / 11f * Mathf.PI;
                float u = cu + s * 0.05f + Mathf.Cos(ang) * s * 0.30f;
                float v = cv + s * 0.45f + Mathf.Sin(ang) * s * 0.42f;
                c.Ellipse(u, v, s * 0.10f, s * 0.10f, red, 0.9f);
            }
        }

        private static void Present(Canvas c, float cu, float cv, float s, int seed)
        {
            Color[] wraps =
            {
                C(0.75f, 0.12f, 0.18f), C(0.14f, 0.45f, 0.28f),
                C(0.18f, 0.32f, 0.75f), C(0.55f, 0.25f, 0.70f),
            };
            Color wrap = wraps[Mathf.Abs(seed) % wraps.Length];
            Color ribbon = C(0.95f, 0.78f, 0.25f);
            c.Rect(cu - s * 0.75f, cv - s * 0.80f, cu + s * 0.75f,
                cv + s * 0.45f, wrap, 0.98f);
            c.Rect(cu - s * 0.85f, cv + s * 0.45f, cu + s * 0.85f,
                cv + s * 0.68f, wrap, 0.98f);
            c.Rect(cu - s * 0.85f, cv + s * 0.45f, cu + s * 0.85f,
                cv + s * 0.52f, C(0f, 0f, 0f), 0.25f);
            c.Rect(cu - s * 0.11f, cv - s * 0.80f, cu + s * 0.11f,
                cv + s * 0.68f, ribbon, 0.98f);
            c.Rect(cu - s * 0.75f, cv - s * 0.28f, cu + s * 0.75f,
                cv - s * 0.08f, ribbon, 0.98f);
            // Bow loops.
            c.Ellipse(cu - s * 0.28f, cv + s * 0.82f, s * 0.26f, s * 0.15f,
                ribbon, 0.98f);
            c.Ellipse(cu + s * 0.28f, cv + s * 0.82f, s * 0.26f, s * 0.15f,
                ribbon, 0.98f);
            c.Ellipse(cu, cv + s * 0.76f, s * 0.12f, s * 0.12f,
                C(0.80f, 0.60f, 0.15f), 0.98f);
        }

        private static void Tree(Canvas c, float cu, float cv, float s, int seed)
        {
            Color green = C(0.12f, 0.42f, 0.20f);
            Color darkGreen = C(0.08f, 0.30f, 0.14f);
            // Trunk + three tiers.
            c.Rect(cu - s * 0.13f, cv - s * 1.0f, cu + s * 0.13f,
                cv - s * 0.62f, C(0.40f, 0.25f, 0.12f), 0.98f);
            c.Triangle(cu - s * 0.90f, cv - s * 0.68f, cu + s * 0.90f,
                cv - s * 0.68f, cu, cv + s * 0.05f, darkGreen, 0.98f);
            c.Triangle(cu - s * 0.68f, cv - s * 0.18f, cu + s * 0.68f,
                cv - s * 0.18f, cu, cv + s * 0.48f, green, 0.98f);
            c.Triangle(cu - s * 0.45f, cv + s * 0.28f, cu + s * 0.45f,
                cv + s * 0.28f, cu, cv + s * 0.88f, green, 0.98f);
            // Ornaments + garland dots.
            Color[] orn =
            {
                C(0.88f, 0.15f, 0.18f), C(0.98f, 0.80f, 0.20f),
                C(0.30f, 0.55f, 0.98f), C(0.95f, 0.50f, 0.80f),
            };
            for (int i = 0; i < 12; i++)
            {
                float t = Hash(seed * 17 + i * 3);
                float v = cv - s * 0.55f + t * s * 1.25f;
                float half = s * (0.85f - (v - (cv - s * 0.68f)) / (s * 1.56f) * 0.75f);
                float u = cu + (Hash(seed * 19 + i * 5) - 0.5f) * 2f * half * 0.8f;
                c.Ellipse(u, v, s * 0.09f, s * 0.09f, orn[i % orn.Length], 0.98f);
            }
            c.Star(cu, cv + s * 1.02f, s * 0.26f, C(0.98f, 0.82f, 0.22f), 0.98f);
        }

        private static void Pumpkin(Canvas c, float cu, float cv, float s, int seed)
        {
            Color orange = C(0.93f, 0.48f, 0.08f);
            Color darkOrange = C(0.78f, 0.34f, 0.05f);
            Color glow = C(0.10f, 0.06f, 0.04f);
            // Ribbed pumpkin body.
            c.Ellipse(cu, cv - s * 0.08f, s * 0.92f, s * 0.78f, orange, 0.98f);
            c.Ellipse(cu - s * 0.45f, cv - s * 0.08f, s * 0.42f, s * 0.74f,
                darkOrange, 0.55f);
            c.Ellipse(cu + s * 0.45f, cv - s * 0.08f, s * 0.42f, s * 0.74f,
                darkOrange, 0.55f);
            c.Ellipse(cu, cv - s * 0.08f, s * 0.38f, s * 0.76f, orange, 0.9f);
            // Stem.
            c.Rect(cu - s * 0.09f, cv + s * 0.62f, cu + s * 0.13f,
                cv + s * 0.95f, C(0.25f, 0.45f, 0.18f), 0.98f);
            // Triangle eyes + nose, jagged grin.
            c.Triangle(cu - s * 0.48f, cv + s * 0.05f, cu - s * 0.18f,
                cv + s * 0.05f, cu - s * 0.33f, cv + s * 0.36f, glow, 0.98f);
            c.Triangle(cu + s * 0.18f, cv + s * 0.05f, cu + s * 0.48f,
                cv + s * 0.05f, cu + s * 0.33f, cv + s * 0.36f, glow, 0.98f);
            c.Triangle(cu - s * 0.10f, cv - s * 0.18f, cu + s * 0.10f,
                cv - s * 0.18f, cu, cv + s * 0.06f, glow, 0.98f);
            float mouthV = cv - s * 0.38f;
            c.Rect(cu - s * 0.55f, mouthV - s * 0.10f, cu + s * 0.55f,
                mouthV + s * 0.10f, glow, 0.98f);
            for (int tooth = 0; tooth < 5; tooth++)
            {
                float u = cu - s * 0.44f + tooth * s * 0.22f;
                bool down = tooth % 2 == 0;
                c.Triangle(u, mouthV + (down ? s * 0.10f : -s * 0.10f),
                    u + s * 0.16f, mouthV + (down ? s * 0.10f : -s * 0.10f),
                    u + s * 0.08f, mouthV + (down ? -s * 0.06f : s * 0.06f),
                    orange, 0.98f);
            }
        }

        private static void Ghost(Canvas c, float cu, float cv, float s, int seed)
        {
            Color white = C(0.96f, 0.97f, 0.99f);
            Color shade = C(0.78f, 0.82f, 0.92f);
            // Dome head + body with wavy hem.
            c.Ellipse(cu, cv + s * 0.35f, s * 0.62f, s * 0.58f, white, 0.96f);
            c.Rect(cu - s * 0.62f, cv - s * 0.55f, cu + s * 0.62f,
                cv + s * 0.38f, white, 0.96f);
            for (int i = 0; i < 4; i++)
            {
                float u = cu - s * 0.47f + i * s * 0.31f;
                c.Triangle(u - s * 0.16f, cv - s * 0.55f,
                    u + s * 0.16f, cv - s * 0.55f, u, cv - s * 0.92f,
                    i % 2 == 0 ? white : shade, 0.96f);
            }
            // Arms.
            c.Ellipse(cu - s * 0.78f, cv + s * 0.05f, s * 0.24f, s * 0.13f,
                white, 0.96f);
            c.Ellipse(cu + s * 0.78f, cv + s * 0.05f, s * 0.24f, s * 0.13f,
                white, 0.96f);
            // Eyes + O mouth.
            Color dark = C(0.10f, 0.10f, 0.16f);
            c.Ellipse(cu - s * 0.22f, cv + s * 0.42f, s * 0.09f, s * 0.14f,
                dark, 0.98f);
            c.Ellipse(cu + s * 0.22f, cv + s * 0.42f, s * 0.09f, s * 0.14f,
                dark, 0.98f);
            c.Ellipse(cu, cv + s * 0.08f, s * 0.11f, s * 0.16f, dark, 0.98f);
        }

        private static void Skeleton(Canvas c, float cu, float cv, float s, int seed)
        {
            Color bone = C(0.93f, 0.90f, 0.80f);
            Color dark = C(0.10f, 0.09f, 0.08f);
            // Skull.
            c.Ellipse(cu, cv + s * 0.48f, s * 0.52f, s * 0.50f, bone, 0.98f);
            c.Rect(cu - s * 0.34f, cv - s * 0.02f, cu + s * 0.34f,
                cv + s * 0.30f, bone, 0.98f);
            c.Ellipse(cu - s * 0.20f, cv + s * 0.52f, s * 0.14f, s * 0.17f,
                dark, 0.98f);
            c.Ellipse(cu + s * 0.20f, cv + s * 0.52f, s * 0.14f, s * 0.17f,
                dark, 0.98f);
            c.Triangle(cu - s * 0.08f, cv + s * 0.24f, cu + s * 0.08f,
                cv + s * 0.24f, cu, cv + s * 0.40f, dark, 0.98f);
            for (int tooth = 0; tooth < 4; tooth++)
            {
                float u = cu - s * 0.24f + tooth * s * 0.16f;
                c.Line(u, cv - s * 0.02f, u, cv + s * 0.16f, s * 0.035f,
                    dark, 0.9f);
            }
            // Ribs under the skull.
            for (int rib = 0; rib < 3; rib++)
            {
                float v = cv - s * (0.22f + rib * 0.22f);
                float half = s * (0.62f - rib * 0.10f);
                c.Line(cu - half, v + s * 0.10f, cu, v - s * 0.06f,
                    s * 0.09f, bone, 0.98f);
                c.Line(cu + half, v + s * 0.10f, cu, v - s * 0.06f,
                    s * 0.09f, bone, 0.98f);
            }
            c.Line(cu, cv - s * 0.05f, cu, cv - s * 0.85f, s * 0.10f,
                bone, 0.98f);
            // Crossed bones at the sides.
            for (int side = -1; side <= 1; side += 2)
            {
                float bx = cu + side * s * 0.82f;
                c.Line(bx - s * 0.18f, cv - s * 0.85f, bx + s * 0.18f,
                    cv - s * 0.45f, s * 0.09f, bone, 0.98f);
                c.Ellipse(bx - s * 0.20f, cv - s * 0.88f, s * 0.10f, s * 0.10f,
                    bone, 0.98f);
                c.Ellipse(bx + s * 0.20f, cv - s * 0.42f, s * 0.10f, s * 0.10f,
                    bone, 0.98f);
            }
        }

        private static void BatMoon(Canvas c, float cu, float cv, float s, int seed)
        {
            Color moon = C(0.95f, 0.90f, 0.68f);
            Color bat = C(0.07f, 0.06f, 0.10f);
            c.Ellipse(cu, cv, s * 0.95f, s * 0.95f, moon, 0.92f);
            c.Ellipse(cu - s * 0.30f, cv + s * 0.35f, s * 0.16f, s * 0.16f,
                C(0.85f, 0.80f, 0.58f), 0.8f);
            c.Ellipse(cu + s * 0.38f, cv - s * 0.30f, s * 0.12f, s * 0.12f,
                C(0.85f, 0.80f, 0.58f), 0.8f);
            // Bat silhouette: body, ears, scalloped wings.
            float by = cv + s * 0.08f;
            for (int side = -1; side <= 1; side += 2)
            {
                c.Triangle(cu, by + s * 0.18f,
                    cu + side * s * 0.95f, by + s * 0.42f,
                    cu + side * s * 0.55f, by - s * 0.18f, bat, 0.98f);
                c.Triangle(cu, by + s * 0.05f,
                    cu + side * s * 0.55f, by - s * 0.18f,
                    cu + side * s * 0.28f, by - s * 0.38f, bat, 0.98f);
            }
            c.Ellipse(cu, by, s * 0.16f, s * 0.26f, bat, 0.98f);
            c.Triangle(cu - s * 0.14f, by + s * 0.22f, cu - s * 0.04f,
                by + s * 0.22f, cu - s * 0.12f, by + s * 0.44f, bat, 0.98f);
            c.Triangle(cu + s * 0.04f, by + s * 0.22f, cu + s * 0.14f,
                by + s * 0.22f, cu + s * 0.12f, by + s * 0.44f, bat, 0.98f);
            c.Ellipse(cu - s * 0.06f, by + s * 0.10f, s * 0.028f, s * 0.028f,
                C(0.95f, 0.25f, 0.20f), 0.98f);
            c.Ellipse(cu + s * 0.06f, by + s * 0.10f, s * 0.028f, s * 0.028f,
                C(0.95f, 0.25f, 0.20f), 0.98f);
            // Two small bats.
            SmallBat(c, cu - s * 0.72f, cv + s * 0.78f, s * 0.30f, bat);
            SmallBat(c, cu + s * 0.78f, cv + s * 0.68f, s * 0.24f, bat);
        }

        private static void SmallBat(Canvas c, float cu, float cv, float s,
            Color bat)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                c.Triangle(cu, cv, cu + side * s, cv + s * 0.35f,
                    cu + side * s * 0.45f, cv - s * 0.30f, bat, 0.95f);
            }
            c.Ellipse(cu, cv, s * 0.16f, s * 0.22f, bat, 0.95f);
        }

        private static void WitchHat(Canvas c, float cu, float cv, float s, int seed)
        {
            Color purple = C(0.30f, 0.16f, 0.48f);
            Color darkPurple = C(0.20f, 0.10f, 0.34f);
            Color band = C(0.92f, 0.48f, 0.10f);
            // Bent cone: two triangles, tip flopping right.
            c.Triangle(cu - s * 0.62f, cv - s * 0.35f,
                cu + s * 0.62f, cv - s * 0.35f,
                cu + s * 0.05f, cv + s * 0.55f, purple, 0.98f);
            c.Triangle(cu - s * 0.05f, cv + s * 0.45f,
                cu + s * 0.22f, cv + s * 0.42f,
                cu + s * 0.72f, cv + s * 0.95f, darkPurple, 0.98f);
            // Band + gold buckle.
            c.Rect(cu - s * 0.58f, cv - s * 0.38f, cu + s * 0.58f,
                cv - s * 0.14f, band, 0.98f);
            c.Rect(cu - s * 0.16f, cv - s * 0.36f, cu + s * 0.16f,
                cv - s * 0.16f, C(0.95f, 0.78f, 0.22f), 0.98f);
            c.Rect(cu - s * 0.08f, cv - s * 0.32f, cu + s * 0.08f,
                cv - s * 0.20f, band, 0.98f);
            // Wide brim.
            c.Ellipse(cu, cv - s * 0.48f, s * 1.0f, s * 0.24f,
                darkPurple, 0.98f);
            c.Star(cu - s * 0.30f, cv + s * 0.18f, s * 0.13f,
                C(0.95f, 0.85f, 0.40f), 0.95f);
            c.Star(cu + s * 0.28f, cv + s * 0.30f, s * 0.10f,
                C(0.95f, 0.85f, 0.40f), 0.95f);
        }

        private static void Tombstone(Canvas c, float cu, float cv, float s, int seed)
        {
            Color stone = C(0.55f, 0.57f, 0.60f);
            Color darkStone = C(0.38f, 0.40f, 0.44f);
            Color ground = C(0.16f, 0.28f, 0.14f);
            // Rounded-top stone.
            c.Ellipse(cu, cv + s * 0.38f, s * 0.58f, s * 0.52f, stone, 0.98f);
            c.Rect(cu - s * 0.58f, cv - s * 0.72f, cu + s * 0.58f,
                cv + s * 0.42f, stone, 0.98f);
            c.Rect(cu + s * 0.38f, cv - s * 0.72f, cu + s * 0.58f,
                cv + s * 0.42f, darkStone, 0.8f);
            // Cross + epitaph lines.
            c.Rect(cu - s * 0.07f, cv + s * 0.28f, cu + s * 0.07f,
                cv + s * 0.78f, darkStone, 0.95f);
            c.Rect(cu - s * 0.24f, cv + s * 0.52f, cu + s * 0.24f,
                cv + s * 0.64f, darkStone, 0.95f);
            for (int line = 0; line < 3; line++)
            {
                float v = cv + s * (0.08f - line * 0.20f);
                c.Rect(cu - s * 0.36f, v, cu + s * 0.36f, v + s * 0.07f,
                    darkStone, 0.85f);
            }
            // Crack.
            c.Line(cu + s * 0.30f, cv + s * 0.55f, cu + s * 0.18f,
                cv + s * 0.15f, s * 0.035f, darkStone, 0.9f);
            c.Line(cu + s * 0.18f, cv + s * 0.15f, cu + s * 0.34f,
                cv - s * 0.25f, s * 0.035f, darkStone, 0.9f);
            // Grass mound + base.
            c.Ellipse(cu, cv - s * 0.80f, s * 0.85f, s * 0.22f, ground, 0.98f);
            c.Rect(cu - s * 0.68f, cv - s * 0.82f, cu + s * 0.68f,
                cv - s * 0.64f, darkStone, 0.98f);
        }
    }

    /// <summary>
    /// Audio for the two sound toggles, on the vehicle root (no
    /// child object, no mesh): sleigh bells jingle and spooky
    /// sounds moan only while the equipped vehicle is actually
    /// moving, never in the garage, never on the main menu, and
    /// silent on preview/display builds (no controller).
    /// </summary>
    public class SeasonalAudio : MonoBehaviour
    {
        private bool bellsEnabled;
        private bool spookyEnabled;
        // Separate sources (build #398): AudioSource.pitch
        // applies to every playing one-shot, so the bells
        // resetting pitch several times a second was bending
        // the spooky moan underneath them.
        private AudioSource bellSource;
        private AudioSource spookySource;
        private float nextJingleTime;
        private float nextSpookyTime;
        private int jingleStep;
        private VehicleController controller;
        private bool controllerSearched;

        private static AudioClip jingleClip;
        private static AudioClip spookyClip;

        public void Configure(bool bells, bool spooky)
        {
            bellsEnabled = bells;
            spookyEnabled = spooky;
            if (bellSource == null)
            {
                bellSource = MakeSource();
            }
            if (spookySource == null)
            {
                spookySource = MakeSource();
            }
        }

        private AudioSource MakeSource()
        {
            AudioSource made = gameObject.AddComponent<AudioSource>();
            made.loop = false;
            made.playOnAwake = false;
            made.spatialBlend = 0f;
            made.volume = 1f;
            return made;
        }

        private void Update()
        {
            if (!bellsEnabled && !spookyEnabled)
            {
                return;
            }
            if (!controllerSearched)
            {
                controllerSearched = true;
                controller = GetComponentInParent<VehicleController>();
            }
            if (controller == null || bellSource == null
                || spookySource == null
                || GarageUI.GarageOpen
                || (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
                || AudioManager.SfxMuted)
            {
                return;
            }
            float speed = Mathf.Abs(controller.Speed);
            if (speed < 2.5f)
            {
                return;
            }
            if (bellsEnabled && Time.time >= nextJingleTime)
            {
                // ~2.2 jingles/sec at a crawl to ~5/sec at speed.
                float interval = Mathf.Clamp(9f / (speed + 6f), 0.20f, 0.45f);
                nextJingleTime = Time.time + interval;
                float volume = Mathf.Clamp(0.10f + speed * 0.004f, 0.10f, 0.30f)
                    * AudioManager.SfxVolume
                    * AudioManager.GetSoundVolume(
                        AudioManager.SoundCategory.Seasonal);
                bellSource.pitch = 0.94f + (jingleStep++ % 4) * 0.045f;
                bellSource.PlayOneShot(JingleClip(), volume);
            }
            if (spookyEnabled && Time.time >= nextSpookyTime)
            {
                // Build #398: was every 7-13 s at volume 0.22
                // and Jesse never heard it. Now first play as
                // soon as moving, then every ~5.5-7.5 s at
                // 0.50, on its own source.
                nextSpookyTime = Time.time + 5.5f
                    + Mathf.Repeat(Time.time * 0.37f, 2f);
                spookySource.pitch = 0.96f
                    + Mathf.Repeat(Time.time * 0.11f, 0.08f);
                spookySource.PlayOneShot(SpookyClip(),
                    0.50f * AudioManager.SfxVolume
                    * AudioManager.GetSoundVolume(
                        AudioManager.SoundCategory.Seasonal));
            }
        }

        /// <summary>Synthesized sleigh-bell jingle: three short
        /// high partials with a fast decay, 0.28 s, built once.</summary>
        private static AudioClip JingleClip()
        {
            if (jingleClip != null)
            {
                return jingleClip;
            }
            int sampleRate = 22050;
            int samples = (int)(sampleRate * 0.28f);
            float[] data = new float[samples];
            float[] freqs = { 5232f, 6592f, 7840f, 10464f };
            float[] gains = { 0.50f, 0.34f, 0.24f, 0.14f };
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Exp(-t * 22f)
                    * (0.65f + 0.35f * Mathf.Exp(-Mathf.Abs(t - 0.07f) * 60f));
                float value = 0f;
                for (int p = 0; p < freqs.Length; p++)
                {
                    value += gains[p] * Mathf.Sin(
                        2f * Mathf.PI * freqs[p] * t + p * 1.3f);
                }
                data[i] = value * envelope * 0.55f;
            }
            jingleClip = AudioClip.Create("GroundfireSleighBells",
                samples, 1, sampleRate, false);
            jingleClip.SetData(data, 0);
            return jingleClip;
        }

        /// <summary>Synthesized spooky sound, 3.0 s (build
        /// #398 redo): a moan gliding 340 -> 215 Hz with 2nd/3rd
        /// harmonics and tremolo — the old 196 -> 131 Hz
        /// fundamental (instantaneous pitch to ~66 Hz from the
        /// phase math) sat under phone-speaker response and
        /// engine/music. Band-passed wind swell and two owl
        /// hoots at 523 Hz on top; fast attack, peak-normalized
        /// to 0.88. Built once and shared.</summary>
        private static AudioClip SpookyClip()
        {
            if (spookyClip != null)
            {
                return spookyClip;
            }
            int sampleRate = 22050;
            float duration = 3.0f;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            float windFast = 0f;
            float windSlow = 0f;
            uint rng = 22222u;
            float peak = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = Mathf.Min(1f, t / 0.25f)
                    * Mathf.Min(1f, (duration - t) / 0.6f);
                envelope = Mathf.Pow(envelope, 0.7f);
                // Moan: 340 -> 215 Hz glide, phase integrated
                // (not 2*pi*f*t), harmonics carry it on small
                // speakers.
                float freq = Mathf.Lerp(340f, 215f, t / duration)
                    * (1f + 0.02f * Mathf.Sin(t * 7f));
                phase += 2f * Mathf.PI * freq / sampleRate;
                float tremolo = 0.75f + 0.25f * Mathf.Sin(t * 11f);
                float moan = (Mathf.Sin(phase) * 0.55f
                    + Mathf.Sin(phase * 2f) * 0.28f
                    + Mathf.Sin(phase * 3f) * 0.14f) * tremolo;
                // Wind: band-passed deterministic noise (fast
                // minus slow smoothing), slow swell.
                rng = rng * 1664525u + 1013904223u;
                float noise = ((rng >> 9) & 0xFFFF) / 32768f - 1f;
                windFast += (noise - windFast) * 0.08f;
                windSlow += (noise - windSlow) * 0.008f;
                float windGain = 0.35f
                    * (0.6f + 0.4f * Mathf.Sin(t * 1.9f));
                float wind = (windFast - windSlow) * 1.6f * windGain;
                // Owl hoots at 0.8 s and 1.45 s, 523 Hz + octave.
                float hoot = 0f;
                float[] hootStarts = { 0.8f, 1.45f };
                for (int h = 0; h < hootStarts.Length; h++)
                {
                    float ht = t - hootStarts[h];
                    if (ht >= 0f && ht < 0.38f)
                    {
                        hoot += (Mathf.Sin(2f * Mathf.PI * 523f * ht)
                                * 0.34f
                            + Mathf.Sin(2f * Mathf.PI * 1046f * ht)
                                * 0.10f)
                            * Mathf.Sin(Mathf.PI * ht / 0.38f);
                    }
                }
                data[i] = (moan + wind + hoot) * envelope;
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            float scale = peak > 0f ? 0.88f / peak : 1f;
            for (int i = 0; i < samples; i++)
            {
                data[i] *= scale;
            }
            spookyClip = AudioClip.Create("GroundfireSpookySounds",
                samples, 1, sampleRate, false);
            spookyClip.SetData(data, 0);
            return spookyClip;
        }
    }
}
