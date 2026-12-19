using System;

namespace Groundfire
{
    /// <summary>Build #416 (Jesse, 2026-12-19): hangar items are
    /// labelled by PURPOSE — Space / Underwater / Ground /
    /// All-purpose — and the hangar categories reflect those labels
    /// (purpose chips + category-page entries + section headers in
    /// GarageUI). Descriptive only: no usage restriction is added.
    /// Deep items are underwater; GoF1/GoF2 items are space; the
    /// Groundfire-native anti-collision and lava shields are
    /// all-purpose; faction signatures follow their faction
    /// (Deep/Aquarian/Colonist/Rebel underwater, Dune ground, the
    /// rest space).</summary>
    public enum ItemPurpose
    {
        Space,
        Underwater,
        Ground,
        AllPurpose
    }

    public static class ItemPurposes
    {
        public static readonly ItemPurpose[] All =
        {
            ItemPurpose.Space, ItemPurpose.Underwater,
            ItemPurpose.Ground, ItemPurpose.AllPurpose
        };

        public static string Label(ItemPurpose purpose)
        {
            switch (purpose)
            {
                case ItemPurpose.Underwater: return "Underwater";
                case ItemPurpose.Ground: return "Ground";
                case ItemPurpose.AllPurpose: return "All-purpose";
                default: return "Space";
            }
        }

        public static ItemPurpose ForWeapon(WeaponDef def)
        {
            if (def == null)
            {
                return ItemPurpose.Space;
            }
            return def.Id != null
                && def.Id.StartsWith("deep_", StringComparison.Ordinal)
                ? ItemPurpose.Underwater : ItemPurpose.Space;
        }

        public static ItemPurpose ForEquipment(EquipmentDef def)
        {
            if (def == null)
            {
                return ItemPurpose.Space;
            }
            if (def.Category == EquipmentCategory.AntiCollision
                || def.Category == EquipmentCategory.LavaShield)
            {
                return ItemPurpose.AllPurpose;
            }
            string id = def.Id ?? "";
            if (id.StartsWith("deep_", StringComparison.Ordinal)
                || id == "gf_signature_deep_science"
                || id == "gf_signature_deep_colonists"
                || id == "gf_signature_deep_rebels"
                || id == "gf_signature_aquarians")
            {
                return ItemPurpose.Underwater;
            }
            if (id == "gf_signature_dune")
            {
                return ItemPurpose.Ground;
            }
            return ItemPurpose.Space;
        }

        /// <summary>Row label, e.g. "Space · Missile",
        /// "Underwater · Torpedo", "All-purpose · Lava protection".</summary>
        public static string WeaponLabel(WeaponDef def)
        {
            if (def == null)
            {
                return "Space";
            }
            string name = (def.Name ?? "").ToLowerInvariant();
            string detail;
            if (def.Id == "gof2_198" || def.Id == "gof2_199"
                || def.Id == "gof2_200")
            {
                detail = "Gas-mining turret";
            }
            else if (name.Contains("emp") || name.Contains("ion"))
            {
                detail = "EMP/Ion disable";
            }
            else if (name.Contains("mine"))
            {
                detail = "Mine";
            }
            else if (name.Contains("torpedo"))
            {
                detail = "Torpedo";
            }
            else if (name.Contains("harpoon"))
            {
                detail = "Harpoon";
            }
            else if (def.Role == WeaponRole.Turret)
            {
                detail = "Turret";
            }
            else if (def.Role == WeaponRole.Secondary)
            {
                detail = name.Contains("missile") || name.Contains("rocket")
                    ? "Missile" : "Secondary weapon";
            }
            else
            {
                detail = "Primary gun";
            }
            return Label(ForWeapon(def)) + " · " + detail;
        }

        public static string EquipmentLabel(EquipmentDef def)
        {
            if (def == null)
            {
                return "Space";
            }
            string detail;
            switch (def.Category)
            {
                case EquipmentCategory.Shield: detail = "Shield"; break;
                case EquipmentCategory.Armour: detail = "Armour"; break;
                case EquipmentCategory.Compressor: detail = "Cargo compressor"; break;
                case EquipmentCategory.TractorBeam: detail = "Tractor beam"; break;
                case EquipmentCategory.Booster: detail = "Booster"; break;
                case EquipmentCategory.RepairBot: detail = "Repair bot"; break;
                case EquipmentCategory.Thruster: detail = "Thruster"; break;
                case EquipmentCategory.Scanner: detail = "Scanner"; break;
                case EquipmentCategory.KhadorDrive: detail = "Khador Drive"; break;
                case EquipmentCategory.MiningLaser: detail = "Mining laser"; break;
                case EquipmentCategory.Cabin: detail = "Passenger cabin"; break;
                case EquipmentCategory.Cloak: detail = "Cloak"; break;
                case EquipmentCategory.TimeExtender: detail = "Time extender"; break;
                case EquipmentCategory.EmergencySystem: detail = "Emergency system"; break;
                case EquipmentCategory.WeaponMod: detail = "Weapon mod"; break;
                case EquipmentCategory.Signature: detail = "Faction signature"; break;
                case EquipmentCategory.SpectralFilter: detail = "Plasma filter"; break;
                case EquipmentCategory.GammaShield: detail = "Radiation shield"; break;
                case EquipmentCategory.RepairBeam: detail = "Repair beam"; break;
                case EquipmentCategory.TransfusionBeam: detail = "Drain beam"; break;
                case EquipmentCategory.ShieldInjector: detail = "Shield repair"; break;
                case EquipmentCategory.Engine: detail = "Engine"; break;
                case EquipmentCategory.Harpoon: detail = "Harpoon / fishing"; break;
                case EquipmentCategory.AntiCollision: detail = "Anti-collision"; break;
                case EquipmentCategory.LavaShield: detail = "Lava protection"; break;
                default: detail = "Equipment"; break;
            }
            return Label(ForEquipment(def)) + " · " + detail;
        }
    }
}
