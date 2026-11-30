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
