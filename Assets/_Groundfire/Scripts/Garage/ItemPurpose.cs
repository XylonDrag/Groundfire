using System;

namespace Groundfire
{
    /// <summary>Build #416 (Jesse, 2026-12-19): hangar items are
    /// labelled by PURPOSE — Space / Underwater / Ground /
    /// All-purpose — and the hangar categories reflect those labels
    /// (purpose chips + category-page entries + section headers in
    /// GarageUI). Build #459 (Jesse, 2026-12-21): purpose is now
    /// ENFORCED — space items equip in the Space slot set only,
    /// ground in Ground, underwater in Underwater, sky in the
    /// Ground set (no separate Sky set exists; planet sky uses
    /// the Ground set), all-purpose anywhere. Weapons and
    /// equipment alike; misplaced fitted items load unequipped.
    /// Build #460 (Jesse): separate Sky slot set — sky items
    /// equip in Sky only, ground in Ground only. New
    /// GroundFire weapons gf_weapon_<env>_NNN follow their
    /// named environment; scatter stays all-purpose.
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
        AllPurpose,
        // Build #451 (Jesse): sky flying gear. Appended so
        // no existing value is renumbered.
        Sky
    }

    public static class ItemPurposes
    {
        public static readonly ItemPurpose[] All =
        {
            ItemPurpose.Space, ItemPurpose.Sky,
            ItemPurpose.Ground, ItemPurpose.Underwater,
            ItemPurpose.AllPurpose
        };

        public static string Label(ItemPurpose purpose)
        {
            switch (purpose)
            {
                case ItemPurpose.Underwater: return "Underwater";
                case ItemPurpose.Ground: return "Ground";
                case ItemPurpose.Sky: return "Sky";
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
            // Build #459: the GroundFire scatter gun names no
            // environment — all-purpose, fits any set
            // (Jewel's call). Deep = underwater; GoF1/GoF2
            // weapons = space.
            if (def.Id != null && def.Id.StartsWith(
                    "gf_scatter_", StringComparison.Ordinal))
            {
                return ItemPurpose.AllPurpose;
            }
            // Build #460: new GroundFire weapons by env.
            string wid = def.Id ?? "";
            if (wid.StartsWith("gf_weapon_sky_",
                    StringComparison.Ordinal))
                return ItemPurpose.Sky;
            if (wid.StartsWith("gf_weapon_ground_",
                    StringComparison.Ordinal))
                return ItemPurpose.Ground;
            if (wid.StartsWith("gf_weapon_underwater_",
                    StringComparison.Ordinal))
                return ItemPurpose.Underwater;
            if (wid.StartsWith("gf_weapon_space_",
                    StringComparison.Ordinal))
                return ItemPurpose.Space;
            return def.Id != null
                && def.Id.StartsWith("deep_", StringComparison.Ordinal)
                ? ItemPurpose.Underwater : ItemPurpose.Space;
        }

        /// <summary>Build #459/#460 (Jesse): the one slot set
        /// a purpose equips in — Sky has its own set now.
        /// False = all-purpose, fits any set.</summary>
        public static bool RequiredEnvironment(
            ItemPurpose purpose, out SlotEnvironment env)
        {
            switch (purpose)
            {
                case ItemPurpose.Space:
                    env = SlotEnvironment.Space; return true;
                case ItemPurpose.Ground:
                    env = SlotEnvironment.Ground; return true;
                case ItemPurpose.Sky:
                    env = SlotEnvironment.Sky; return true;
                case ItemPurpose.Underwater:
                    env = SlotEnvironment.Underwater; return true;
                default:
                    env = SlotEnvironment.Space; return false;
            }
        }

        public static bool FitsEnvironment(ItemPurpose purpose,
            SlotEnvironment env)
        {
            SlotEnvironment required;
            return !RequiredEnvironment(purpose, out required)
                || env == required;
        }

        public static bool WeaponFits(WeaponDef def,
            SlotEnvironment env)
        {
            return def != null
                && FitsEnvironment(ForWeapon(def), env);
        }

        public static bool EquipmentFits(EquipmentDef def,
            SlotEnvironment env)
        {
            return def != null
                && FitsEnvironment(ForEquipment(def), env);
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
            if (id == "gf_signature_dune"
                // Build #451 (Jesse): the new ground equipment
                // is Ground purpose (its own hangar section).
                || id.StartsWith("gf_ground_",
                    StringComparison.Ordinal))
            {
                return ItemPurpose.Ground;
            }
            // Build #451 follow-up: new sky / space /
            // underwater equipment purposes.
            if (id.StartsWith("gf_sky_",
                    StringComparison.Ordinal))
            {
                return ItemPurpose.Sky;
            }
            if (id.StartsWith("gf_underwater_",
                    StringComparison.Ordinal))
            {
                return ItemPurpose.Underwater;
            }
            if (id.StartsWith("gf_space_",
                    StringComparison.Ordinal))
            {
                return ItemPurpose.Space;
            }
            return ItemPurpose.Space;
        }

        /// <summary>Build #473 (Jesse): commodity purpose
        /// for the hangar ALL / SPACE / GROUND / SKY /
        /// UNDERWATER category row, mirroring weapons:
        /// Deep Odyssey goods (ids 96-133, the ocean game)
        /// are Underwater; every other commodity (legacy,
        /// GoF1/GoF2, Space Commander) is Space. No Ground
        /// or Sky commodities exist in the catalogue yet,
        /// so those categories list none — Jewel's call,
        /// flagged. Id ranges match ItemOrigin.ForCommodity.</summary>
        public static ItemPurpose ForCommodity(CommodityId id)
        {
            int v = (int)id;
            // Build #474 (Jesse): sky 145-159, underwater
            // 160-174, ground 175-189, space 190-204.
            if (v >= 145 && v <= 159) return ItemPurpose.Sky;
            if (v >= 160 && v <= 174)
                return ItemPurpose.Underwater;
            if (v >= 175 && v <= 189) return ItemPurpose.Ground;
            // Build #475 (Jesse): spice + mine minerals are
            // Ground commodities.
            if (v >= 205 && v <= 239) return ItemPurpose.Ground;
            // Build #496 (Jesse): shot-fish pieces are
            // Underwater commodities.
            if (v >= 240 && v <= 252)
                return ItemPurpose.Underwater;
            return v >= 96 && v <= 133
                ? ItemPurpose.Underwater
                : ItemPurpose.Space;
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
                case EquipmentCategory.GroundTraction: detail = "Ground traction"; break;
                case EquipmentCategory.GroundSuspension: detail = "Ground suspension"; break;
                case EquipmentCategory.GroundBullBar: detail = "Bull bar"; break;
                case EquipmentCategory.GroundPlating: detail = "Ground armour"; break;
                case EquipmentCategory.GroundShield: detail = "Ground shield"; break;
                case EquipmentCategory.GroundCargoRack: detail = "Cargo rack"; break;
                case EquipmentCategory.GroundNitro: detail = "Nitro boost"; break;
                case EquipmentCategory.GroundScanner: detail = "Ground scanner"; break;
                case EquipmentCategory.GroundRepairRig: detail = "Repair rig"; break;
                case EquipmentCategory.GroundWeaponMount: detail = "Weapon mount"; break;
                case EquipmentCategory.GroundWinch: detail = "Winch"; break;
                case EquipmentCategory.GroundCamo: detail = "Camo cloak"; break;
                case EquipmentCategory.GroundLaunchGear: detail = "Launch gearbox"; break;
                case EquipmentCategory.GroundBrakes: detail = "Trail brakes"; break;
                case EquipmentCategory.GroundLowRange: detail = "Low-range gearing"; break;
                case EquipmentCategory.GroundReverseGear: detail = "Reverse gears"; break;
                case EquipmentCategory.GroundDriftKit: detail = "Drift steering"; break;
                case EquipmentCategory.GroundJumpShocks: detail = "Jump shocks"; break;
                case EquipmentCategory.GroundRamPlate: detail = "Ram plate"; break;
                case EquipmentCategory.GroundBoostReservoir: detail = "Boost reservoir"; break;
                case EquipmentCategory.GroundBoostCooler: detail = "Boost cooler"; break;
                case EquipmentCategory.GroundPowerSteering: detail = "Power steering"; break;
                case EquipmentCategory.GroundDownforce: detail = "Downforce spoiler"; break;
                case EquipmentCategory.GroundAwd: detail = "All-wheel drive"; break;
                case EquipmentCategory.SkyWing: detail = "Sky wings"; break;
                case EquipmentCategory.SkyVanes: detail = "Thruster vanes"; break;
                case EquipmentCategory.SkyPitchServo: detail = "Pitch servos"; break;
                case EquipmentCategory.SkyTurbines: detail = "Sky turbines"; break;
                case EquipmentCategory.SkyBrakeFlaps: detail = "Air brakes"; break;
                case EquipmentCategory.SkyBoost: detail = "Aero boost"; break;
                case EquipmentCategory.SkyBankWings: detail = "Bank wings"; break;
                case EquipmentCategory.SkyShield: detail = "Storm shield"; break;
                case EquipmentCategory.SkyPlating: detail = "Sky armour"; break;
                case EquipmentCategory.SkyScanner: detail = "Sky scanner"; break;
                case EquipmentCategory.SkyRepair: detail = "Repair drones"; break;
                case EquipmentCategory.SkyWeaponMount: detail = "Aerial mount"; break;
                case EquipmentCategory.SkyCamo: detail = "Cloud camo"; break;
                case EquipmentCategory.SkyHarvestVapor:
                case EquipmentCategory.SkyHarvestStorm:
                case EquipmentCategory.SkyHarvestFlora:
                case EquipmentCategory.SkyHarvestGather:
                case EquipmentCategory.SkyHarvestCrystal:
                    detail = "Sky harvester"; break;
                case EquipmentCategory.UnderHarvestReef:
                case EquipmentCategory.UnderHarvestKelp:
                case EquipmentCategory.UnderHarvestDeep:
                case EquipmentCategory.UnderHarvestTrench:
                case EquipmentCategory.UnderHarvestSalvage:
                    detail = "Underwater harvester"; break;
                case EquipmentCategory.GroundHarvestSpice:
                    detail = "Spice harvester"; break;
                case EquipmentCategory.GroundMineGem2:
                case EquipmentCategory.GroundMineStone:
                case EquipmentCategory.GroundMineOre2:
                case EquipmentCategory.GroundMineFossil:
                case EquipmentCategory.GroundMineOre:
                case EquipmentCategory.GroundMineGem:
                case EquipmentCategory.GroundMinePrecious:
                case EquipmentCategory.GroundMineDeep:
                    detail = "Mine equipment"; break;
                case EquipmentCategory.GroundHarvestDesert:
                case EquipmentCategory.GroundHarvestCanyon:
                case EquipmentCategory.GroundHarvestForest:
                case EquipmentCategory.GroundHarvestMountain:
                case EquipmentCategory.GroundHarvestPlains:
                    detail = "Ground harvester"; break;
                case EquipmentCategory.SpaceHarvestIce:
                case EquipmentCategory.SpaceHarvestGas:
                case EquipmentCategory.SpaceHarvestNebula:
                case EquipmentCategory.SpaceHarvestCrystal:
                case EquipmentCategory.SpaceHarvestRegolith:
                    detail = "Space harvester"; break;
                case EquipmentCategory.SpaceDrive: detail = "Ion drive"; break;
                case EquipmentCategory.SpaceRcs: detail = "RCS grid"; break;
                case EquipmentCategory.SpaceAccel: detail = "Accel coils"; break;
                case EquipmentCategory.SpaceBrakes: detail = "Retro brakes"; break;
                case EquipmentCategory.SpaceBoost: detail = "Warp boost"; break;
                case EquipmentCategory.SpacePlating: detail = "Void plating"; break;
                case EquipmentCategory.SpaceShield: detail = "Starshield"; break;
                case EquipmentCategory.SpaceScanner: detail = "Space scanner"; break;
                case EquipmentCategory.SpaceRepair: detail = "Nano repair"; break;
                case EquipmentCategory.SpaceWeaponMount: detail = "Orbital mount"; break;
                case EquipmentCategory.SpaceTractor: detail = "Salvage array"; break;
                case EquipmentCategory.SpaceCamo: detail = "Phase cloak"; break;
                case EquipmentCategory.UnderJet: detail = "Hydro jet"; break;
                case EquipmentCategory.UnderRudder: detail = "Rudder fins"; break;
                case EquipmentCategory.UnderBallast: detail = "Ballast pumps"; break;
                case EquipmentCategory.UnderBrakes: detail = "Reverse thrusters"; break;
                case EquipmentCategory.UnderBoost: detail = "Aqua boost"; break;
                case EquipmentCategory.UnderPlating: detail = "Pressure plating"; break;
                case EquipmentCategory.UnderShield: detail = "Bubble shield"; break;
                case EquipmentCategory.UnderSonar: detail = "Sonar"; break;
                case EquipmentCategory.UnderRepair: detail = "Sealant rig"; break;
                case EquipmentCategory.UnderWeaponMount: detail = "Deep mount"; break;
                case EquipmentCategory.UnderTractor: detail = "Salvage winch"; break;
                case EquipmentCategory.UnderCamo: detail = "Kelp camo"; break;
                case EquipmentCategory.DuneShield: detail = "Dune shield"; break;
                case EquipmentCategory.DunePlating: detail = "Dune armour"; break;
                case EquipmentCategory.DuneBoost: detail = "Dune boost"; break;
                case EquipmentCategory.DuneCamo: detail = "Dune cloak"; break;
                case EquipmentCategory.MineShield: detail = "Mine shield"; break;
                case EquipmentCategory.MinePlating: detail = "Mine armour"; break;
                case EquipmentCategory.MineBoost: detail = "Mine boost"; break;
                case EquipmentCategory.MineCamo: detail = "Mine cloak"; break;
                default: detail = "Equipment"; break;
            }
            return Label(ForEquipment(def)) + " · " + detail;
        }
    }
}
