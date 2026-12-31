using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Chip icons for the garage vehicle rows (2026-11-29, Jesse:
    /// "Add or create chip icons for every single vehicle. If it has
    /// an existing [icon] for another game use that icon if it doesn't
    /// have one create one." + 14:40: also look INSIDE the actual mod
    /// for an icon before concluding a vehicle has none).
    ///
    /// STANDING RULE (Jesse 2026-12-30): every vehicle icon is a
    /// three-quarter (3/4) view of the actual vehicle on the dark
    /// chip — never a flat side/front/top view or white background.
    /// Every newly added vehicle gets a 3/4 icon when it is added.
    ///
    /// Standard: 128x128 PNG, dark #2a2a2e chip, imported as a Sprite
    /// (spriteMode 1) under Assets/_Groundfire/Resources/VehicleIcons/.
    /// Icon sources, in priority order (see chipicons_work/icons/
    /// ICON_SOURCES.json for the per-vehicle record):
    ///   1. EXISTING icon from the vehicle's source game / mod pack /
    ///      inside the mod itself (GoF2 pack icons/, mod folder
    ///      icons/*.png, top-level icon.png).
    ///   2. CREATED render: clean front34 three.js render of the model,
    ///      auto-cropped to the vehicle bounds.
    ///   3. CREATED drawing: PIL top-down silhouette (vehicles with no
    ///      model file — Duster/Bulwark/Mammoth are built in-game from
    ///      primitives) and the generic fallbacks.
    ///
    /// Resolution: a built-in looks up Resources/VehicleIcons/&lt;VehicleId&gt;
    /// and falls back to the generic VehicleDefault chip, so a row is
    /// never chipless. A mod vehicle first looks INSIDE its own mod
    /// folder (icons/*.png, then icon.png), then for a shipped
    /// Resources icon named after the mod id (e.g. Batwing-mod — the
    /// delivered zip carries no icons/ folder, so its GoF2 pack icon
    /// ships in Resources), then the generic ModDefault chip.
    ///
    /// 2026-11-30 (Jesse: icons missing for ALL ships): the .metas
    /// were textureType 0 (Default) — Unity only imports a Sprite
    /// when textureType is 8, so Load&lt;Sprite&gt; returned null for
    /// every icon. Fixed: all VehicleIcons .metas are textureType 8,
    /// and ForResource falls back to Texture2D + Sprite.Create.
    /// Coverage is now all 215 vehicles: 20 garagevehicles staged,
    /// GoF2 39 pending renders + 20 model-less faction-coloured
    /// silhouettes, GoF1 17, Space Commander 26, VoidCarrierV2,
    /// GoF3 79 in-pack icons, 12 submarine renders, 2 bus renders.
    /// </summary>
    public static class VehicleIcons
    {
        private const string ResourceFolder = "VehicleIcons/";

        /// <summary>Chip size in reference pixels. Rows are 110 px tall
        /// with 10 px padding (90 px inner height), so 88 px fits.</summary>
        public const float ChipSize = 88f;

        private static readonly Dictionary<string, Sprite> resourceCache =
            new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> modCache =
            new Dictionary<string, Sprite>();

        public static Sprite ForVehicle(VehicleId id)
        {
            if (DieCastCatalog.IsDieCast(id))
            {
                // 2026-12-24 (Jesse): three-quarter-view icon of
                // the actual vehicle (Resources/DieCastIcons),
                // not the flat livery texture. Livery stays as
                // the fallback so a missing icon never blanks.
                string iconKey = "DieCastIcons/car_"
                    + (DieCastCatalog.Index(id) + 1).ToString("000");
                Sprite dc;
                if (resourceCache.TryGetValue(iconKey, out dc) && dc != null)
                    return dc;
                dc = Resources.Load<Sprite>(iconKey);
                if (dc == null)
                {
                    Texture2D iconTex = Resources.Load<Texture2D>(iconKey);
                    if (iconTex != null)
                    {
                        dc = Sprite.Create(iconTex,
                            new Rect(0, 0, iconTex.width, iconTex.height),
                            new Vector2(0.5f, 0.5f), 100f);
                    }
                }
                if (dc == null)
                {
                    string key = DieCastCatalog.ResourcePath(id);
                    Texture2D tex = Resources.Load<Texture2D>(key);
                    dc = tex != null ? Sprite.Create(tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f), 100f) : null;
                }
                resourceCache[iconKey] = dc;
                if (dc != null) return dc;
            }
            Sprite sprite = ForResource(id.ToString());
            return sprite != null ? sprite : ForResource("VehicleDefault");
        }

        public static Sprite ForMod(ModVehicleDef def)
        {
            if (def == null)
            {
                return ForResource("ModDefault");
            }
            if (modCache.TryGetValue(def.Id, out Sprite cached))
            {
                return cached;
            }
            Sprite sprite = LoadModFolderIcon(def)
                ?? ForResource(def.Id)
                ?? ForResource("ModDefault");
            modCache[def.Id] = sprite;
            return sprite;
        }

        /// <summary>
        /// 2026-11-30 (Jesse: ship icons missing in the hangars):
        /// the staged icons were imported as Default textures
        /// (textureType 0) with spriteMode 1 — Unity only builds a
        /// Sprite sub-asset when textureType is Sprite (8), so
        /// Resources.Load&lt;Sprite&gt; returned null for EVERY icon
        /// and every row showed the dark no-sprite rectangle. The
        /// .metas are now fixed to textureType 8, and this method
        /// ALSO falls back to loading the Texture2D and building the
        /// Sprite at runtime, so a future .meta slip can never blank
        /// the icons again.
        /// </summary>
        private static Sprite ForResource(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }
            if (resourceCache.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }
            Sprite sprite = Resources.Load<Sprite>(ResourceFolder + key);
            if (sprite == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(ResourceFolder + key);
                if (tex != null)
                {
                    sprite = Sprite.Create(tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f), 100f);
                    Debug.LogWarning("[VehicleIcons] " + key
                        + " loaded as Texture2D (import type is not Sprite) — "
                        + "built the sprite at runtime; fix the .meta.");
                }
            }
            resourceCache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// Icon carried inside the mod itself (Jesse 2026-11-29 14:40):
        /// icons/*.png first, then a top-level icon.png in the mod
        /// folder. Loaded at runtime from the device Mods folder.
        /// </summary>
        private static Sprite LoadModFolderIcon(ModVehicleDef def)
        {
            try
            {
                string folder = Path.Combine(ModManager.ModsRoot, def.Id);
                string path = null;
                string iconsDir = Path.Combine(folder, "icons");
                if (Directory.Exists(iconsDir))
                {
                    string[] pngs = Directory.GetFiles(iconsDir, "*.png");
                    if (pngs.Length > 0)
                    {
                        path = pngs[0];
                    }
                }
                if (path == null)
                {
                    string top = Path.Combine(folder, "icon.png");
                    if (File.Exists(top))
                    {
                        path = top;
                    }
                }
                if (path == null)
                {
                    return null;
                }
                Texture2D tex = RuntimeTextureLoader.LoadTexture(path);
                if (tex == null)
                {
                    return null;
                }
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[VehicleIcons] mod-folder icon failed for "
                    + def.Id + ": " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// Adds the 88x88 icon chip as the first child of a garage row
        /// (leftmost, before the text). Shared by GarageUI and
        /// ModBrowserUI so both row styles stay identical.
        /// </summary>
        public static void AddIconChip(Transform parent, Sprite sprite)
        {
            if (parent == null)
            {
                return;
            }
            GameObject iconGO = new GameObject("Icon", typeof(RectTransform));
            iconGO.transform.SetParent(parent, false);
            Image image = iconGO.AddComponent<Image>();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.preserveAspect = true;
            }
            else
            {
                image.color = new Color(0.16f, 0.16f, 0.19f, 1f);
            }
            LayoutElement size = iconGO.AddComponent<LayoutElement>();
            size.minWidth = ChipSize;
            size.minHeight = ChipSize;
            size.flexibleWidth = 0f;
            size.flexibleHeight = 0f;
        }
    }
}
