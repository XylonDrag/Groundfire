using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Chip icons for the equipment / weapon / commodity rows
    /// (2026-11-30, Jesse: "make sure we have ship icons equipment
    /// icons weapon icons commodity icons").
    ///
    /// Lookup order for every kind, so real art can replace a
    /// placeholder later with no code change:
    ///   1. A shipped Resources icon:
    ///      - weapon:   ItemIcons/weapon_&lt;WeaponDef.Id&gt; (e.g. weapon_gof2_000),
    ///                  then ItemIcons/weapon_role_&lt;Primary|Secondary|Turret&gt;
    ///      - equipment: ItemIcons/equipment_&lt;id&gt;
    ///      - commodity: ItemIcons/commodity_&lt;CommodityId name&gt;
    ///   2. A procedural placeholder chip (type colour + glyph),
    ///      built once at runtime and cached — never null, so a row
    ///      is never chipless.
    ///
    /// No real GoF2 weapon / equipment art exists anywhere in the
    /// workspace (the item-builder work holds names and stats, not
    /// icon textures; the GoF2 packs carry ship icons only), so the
    /// staged art is placeholders: 8 commodity chips and 3 weapon
    /// role chips under Resources/ItemIcons/, drawn in the same
    /// colours/shapes as the runtime fallbacks. Equipment has no
    /// staged art yet — EquipmentCatalogue.cs does not exist at the
    /// time of writing (the equipment agent is building it) — so
    /// equipment rows use the procedural chip until staged
    /// equipment_&lt;id&gt;.png files land.
    ///
    /// Import rule (same lesson as VehicleIcons, 2026-11-30): icon
    /// .metas MUST be textureType 8 (Sprite). textureType 0 with
    /// spriteMode 1 imports a Texture2D only and
    /// Resources.Load&lt;Sprite&gt; returns null. ForResource also
    /// falls back to Texture2D + Sprite.Create, so a .meta slip can
    /// never blank the icons again.
    ///
    /// Wiring (see chipicons_work/ITEM_ICONS_INTEGRATION.md): the
    /// garage UI calls AddIconChip right after AddRow, exactly like
    /// the vehicle rows do — GarageUI.cs is owned by the equipment
    /// agent right now, so the calls are NOT in this file.
    /// </summary>
    public static class ItemIcons
    {
        private const string ResourceFolder = "ItemIcons/";

        /// <summary>Same 88 px chip as the vehicle rows.</summary>
        public const float ChipSize = VehicleIcons.ChipSize;

        private const int PlaceholderSize = 128;

        private static readonly Dictionary<string, Sprite> resourceCache =
            new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> placeholderCache =
            new Dictionary<string, Sprite>();

        private enum Glyph { Diamond, Circle, Square }

        // -- Weapons -------------------------------------------------

        public static Sprite ForWeapon(WeaponDef def)
        {
            if (def == null)
            {
                return Placeholder("weapon_none", WeaponRoleColor(WeaponRole.Primary), Glyph.Diamond);
            }
            return ForWeapon(def.Id, def.Role);
        }

        public static Sprite ForWeapon(string id, WeaponRole role)
        {
            Sprite sprite = null;
            if (!string.IsNullOrEmpty(id))
            {
                sprite = ForResource("weapon_" + id);
            }
            if (sprite == null)
            {
                sprite = ForResource("weapon_role_" + role);
            }
            if (sprite == null)
            {
                sprite = Placeholder("weapon_role_" + role, WeaponRoleColor(role), WeaponGlyph(role));
            }
            return sprite;
        }

        /// <summary>Build #443 (Jesse): the stock missiles'
        /// own creative chip — a missile on an orange orbit
        /// ring (weapon_stock_missiles.png, drawn for this
        /// build). Falls back to the Edo's icon (the stock
        /// missile IS the Edo), then the secondary role chip,
        /// so the row is never chipless.</summary>
        public static Sprite ForStockMissiles()
        {
            Sprite sprite = ForResource("weapon_stock_missiles");
            if (sprite == null)
            {
                sprite = ForWeapon("gof2_036", WeaponRole.Secondary);
            }
            return sprite;
        }

        // -- Equipment ------------------------------------------------

        /// <summary>Equipment icon by catalogue id. The equipment
        /// catalogue is still being built (2026-11-30), so today this
        /// is the procedural chip; dropping a staged
        /// ItemIcons/equipment_&lt;id&gt;.png in picks it up with no
        /// code change.</summary>
        public static Sprite ForEquipment(string id)
        {
            EquipmentDef def = string.IsNullOrEmpty(id)
                ? null : EquipmentCatalogue.Find(id);
            Sprite sprite = null;
            // Build #451 (Jesse): a per-item creative icon
            // wins first — the new ground equipment each has
            // its own equipment_gf_ground_*.png.
            if (!string.IsNullOrEmpty(id))
            {
                sprite = ForResource("equipment_" + id);
            }
            // Build #444 (Jesse): creative ground-equipment
            // functional icons — Ground-purpose equipment
            // without its own icon shows its ground function
            // icon (terrain + category symbol).
            if (sprite == null && def != null
                && ItemPurposes.ForEquipment(def)
                    == ItemPurpose.Ground)
            {
                sprite = ForGroundEquipment(def.Category);
            }
            if (sprite == null && def != null)
            {
                sprite = ForGroundEquipment(def.Category);
            }
            if (sprite == null)
            {
                sprite = Placeholder("equipment", new Color(0.55f, 0.45f, 0.90f), Glyph.Diamond);
            }
            return sprite;
        }

        /// <summary>Build #444 (Jesse): the creative ground
        /// function icon for one equipment category
        /// (equipment_ground_&lt;Category&gt;.png — terrain
        /// horizon under the category's function symbol).
        /// Null only if the file is missing; callers fall
        /// back to the item icon / placeholder.</summary>
        public static Sprite ForGroundEquipment(
            EquipmentCategory category)
        {
            return ForResource("equipment_ground_" + category);
        }

        // -- Commodities ----------------------------------------------

        public static Sprite ForCommodity(CommodityId id)
        {
            Sprite sprite = ForResource("commodity_" + id);
            if (sprite == null)
            {
                sprite = Placeholder("commodity_" + id, CommodityColor(id), Glyph.Circle);
            }
            return sprite;
        }

        /// <summary>Same chip helper as the vehicle rows, so item
        /// rows look identical. Call right after AddRow.</summary>
        public static void AddIconChip(Transform parent, Sprite sprite)
        {
            VehicleIcons.AddIconChip(parent, sprite);
        }

        // -- Colours / glyphs -----------------------------------------

        private static Color WeaponRoleColor(WeaponRole role)
        {
            switch (role)
            {
                case WeaponRole.Primary: return new Color(0.95f, 0.62f, 0.15f);
                case WeaponRole.Secondary: return new Color(0.90f, 0.30f, 0.12f);
                default: return new Color(0.15f, 0.65f, 0.90f);
            }
        }

        private static Glyph WeaponGlyph(WeaponRole role)
        {
            switch (role)
            {
                case WeaponRole.Primary: return Glyph.Diamond;
                case WeaponRole.Secondary: return Glyph.Circle;
                default: return Glyph.Square;
            }
        }

        private static Color CommodityColor(CommodityId id)
        {
            switch (id)
            {
                case CommodityId.Scrap: return new Color(0.60f, 0.62f, 0.66f);
                case CommodityId.FuelCells: return new Color(0.30f, 0.80f, 0.35f);
                case CommodityId.Rations: return new Color(0.85f, 0.70f, 0.40f);
                case CommodityId.MedKits: return new Color(0.90f, 0.25f, 0.25f);
                case CommodityId.MachineParts: return new Color(0.55f, 0.60f, 0.70f);
                case CommodityId.Water: return new Color(0.20f, 0.55f, 0.95f);
                case CommodityId.Electronics: return new Color(0.75f, 0.85f, 0.25f);
                case CommodityId.Luxuries: return new Color(0.95f, 0.80f, 0.30f);
                default:
                    // New commodities (the GoF2 list the equipment
                    // agent is adding): a stable colour from the id
                    // so every new commodity still gets its own chip.
                    int h = (int)id * 1103515245 + 12345;
                    float hue = ((h & 0x7fffffff) % 360) / 360f;
                    return Color.HSVToRGB(hue, 0.65f, 0.90f);
            }
        }

        // -- Loading ---------------------------------------------------

        private static Sprite ForResource(string key)
        {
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
                }
            }
            resourceCache[key] = sprite;
            return sprite;
        }

        /// <summary>Procedural 128x128 placeholder chip: dark
        /// #2a2a2e background (same as the vehicle chips), type
        /// colour glyph in the centre, lighter outline. Built once
        /// per key and cached; no per-frame allocation.</summary>
        private static Sprite Placeholder(string key, Color color, Glyph glyph)
        {
            if (placeholderCache.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }
            int s = PlaceholderSize;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color bg = new Color(42f / 255f, 42f / 255f, 46f / 255f, 1f);
            Color outline = Color.Lerp(color, Color.white, 0.35f);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            float r = s * 0.30f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - c);
                    float dy = Mathf.Abs(y - c);
                    float d;
                    switch (glyph)
                    {
                        case Glyph.Diamond: d = dx + dy; break;
                        case Glyph.Circle: d = Mathf.Sqrt(dx * dx + dy * dy); break;
                        default: d = Mathf.Max(dx, dy); break;
                    }
                    Color p = bg;
                    if (d < r)
                    {
                        p = color;
                    }
                    if (d < r && d > r - 4f)
                    {
                        p = outline;
                    }
                    px[y * s + x] = p;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, s, s),
                new Vector2(0.5f, 0.5f), 100f);
            placeholderCache[key] = sprite;
            return sprite;
        }
    }
}
