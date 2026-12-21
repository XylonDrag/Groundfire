using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Equip Presets (build #444, Jesse: "Add a section for
    /// Equip Presets where the user can save and load there
    /// favorite ship configurations with weapons, equipment,
    /// and cargo").
    ///
    /// A preset captures the CURRENT vehicle's fitted weapons
    /// and equipment in ALL THREE Space / Ground / Underwater
    /// sets (stock-missile state included) plus the cargo
    /// manifest in the hold. Loading applies it to the current
    /// vehicle — any vehicle, not just the one it was saved
    /// from:
    ///   * weapons / equipment fit only when OWNED (spare
    ///     copies are first pulled from this station's
    ///     storage), this vehicle's slot caps apply, and
    ///     anything skipped is counted in the report — a
    ///     preset never creates an item;
    ///   * cargo swaps through this station's storage: excess
    ///     over the preset manifest is stored here, deficits
    ///     are taken from storage here, and whatever storage
    ///     cannot supply is reported missing — cargo is never
    ///     created or deleted, it only moves between the hold
    ///     and this station's storage.
    /// Presets persist in SaveData.equipPresets (additive);
    /// GameManager moves the store in/out and patches the slot
    /// file on save / load / delete (PersistEquipPresets).
    /// Max 20 presets (Jewel's call).
    /// </summary>
    public static class EquipPresetStore
    {
        public const int MaxPresets = 20;
        public const int MaxNameLength = 40;

        private static readonly List<EquipPresetSave> presets =
            new List<EquipPresetSave>();

        public static List<EquipPresetSave> Presets
        {
            get { return presets; }
        }

        public static EquipPresetSave Find(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            for (int i = 0; i < presets.Count; i++)
            {
                if (presets[i] != null
                    && string.Equals(presets[i].name, name,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return presets[i];
                }
            }
            return null;
        }

        public static void ResetForNewGame()
        {
            presets.Clear();
        }

        public static void LoadFromSave(SaveData data)
        {
            presets.Clear();
            if (data == null || data.equipPresets == null)
            {
                return;
            }
            for (int i = 0; i < data.equipPresets.Count
                && presets.Count < MaxPresets; i++)
            {
                EquipPresetSave preset = data.equipPresets[i];
                if (preset == null
                    || string.IsNullOrEmpty(preset.name))
                {
                    continue;
                }
                presets.Add(ClonePreset(preset));
            }
        }

        public static void WriteToSave(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.equipPresets = new List<EquipPresetSave>();
            for (int i = 0; i < presets.Count; i++)
            {
                data.equipPresets.Add(ClonePreset(presets[i]));
            }
        }

        /// <summary>Save the current vehicle's configuration
        /// under a name. An existing preset of the same name
        /// (any case) is replaced in place; a new name past
        /// MaxPresets is refused with an error.</summary>
        public static bool SaveCurrent(string name,
            string vehicleName, out bool replaced,
            out string error)
        {
            replaced = false;
            error = null;
            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                error = "Give the preset a name first.";
                return false;
            }
            if (name.Length > MaxNameLength)
            {
                name = name.Substring(0, MaxNameLength).Trim();
            }
            EquipPresetSave existing = Find(name);
            if (existing == null && presets.Count >= MaxPresets)
            {
                error = "Equip Presets is full (" + MaxPresets
                    + ") — delete one first.";
                return false;
            }
            string key =
                WeaponLoadoutStore.KeyForCurrentVehicle();
            EquipPresetSave preset = new EquipPresetSave();
            preset.name = name;
            preset.vehicleKey = key;
            preset.vehicleName = vehicleName ?? "";
            preset.weapons =
                WeaponLoadoutStore.CapturePresetLoadout(key);
            preset.equipment =
                EquipmentLoadoutStore.CapturePresetLoadout(key);
            preset.cargo = new List<CargoEntry>();
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null)
            {
                preset.cargo = economy.GetCargoForSave();
                preset.cargo.Sort(delegate (CargoEntry a,
                    CargoEntry b)
                {
                    return ((int)a.commodity).CompareTo(
                        (int)b.commodity);
                });
            }
            if (existing != null)
            {
                presets[presets.IndexOf(existing)] = preset;
                replaced = true;
            }
            else
            {
                presets.Add(preset);
            }
            return true;
        }

        public static bool Delete(string name)
        {
            EquipPresetSave preset = Find(name);
            if (preset == null)
            {
                return false;
            }
            presets.Remove(preset);
            return true;
        }

        /// <summary>Load a preset onto the current vehicle.
        /// Always succeeds as far as it can; the report names
        /// what fitted, what was skipped (unowned / over this
        /// vehicle's caps) and what cargo storage could not
        /// supply. Caller persists + reapplies equipment.</summary>
        public static void Apply(EquipPresetSave preset,
            out string report)
        {
            string key =
                WeaponLoadoutStore.KeyForCurrentVehicle();
            PullStoredGear(preset);
            int weaponSlots;
            int weaponSkipped;
            WeaponLoadoutStore.ApplyPresetLoadout(key,
                preset != null ? preset.weapons : null,
                out weaponSlots, out weaponSkipped);
            int equipmentFitted;
            int equipmentSkipped;
            EquipmentLoadoutStore.ApplyPresetLoadout(key,
                preset != null ? preset.equipment : null,
                out equipmentFitted, out equipmentSkipped);
            int cargoStored;
            int cargoTaken;
            int cargoMissing;
            int cargoDesired;
            SwapCargo(preset, out cargoStored, out cargoTaken,
                out cargoMissing, out cargoDesired);
            report = "Loaded preset '"
                + (preset != null ? preset.name : "?") + "': "
                + weaponSlots + " weapon slots, "
                + equipmentFitted + " equipment, cargo "
                + (cargoDesired - cargoMissing) + "/"
                + cargoDesired + " t";
            if (cargoStored > 0)
            {
                report += " (" + cargoStored
                    + " t excess stored here)";
            }
            if (cargoTaken > 0)
            {
                report += " (" + cargoTaken
                    + " t taken from storage)";
            }
            int skipped = weaponSkipped + equipmentSkipped;
            if (skipped > 0)
            {
                report += ". Skipped " + skipped
                    + " item copies (not owned, or over this "
                    + "vehicle's slots)";
            }
            if (cargoMissing > 0)
            {
                report += ". " + cargoMissing
                    + " t of preset cargo is not in this "
                    + "station's storage";
            }
            report += ".";
        }

        /// <summary>Pull spare copies of the preset's gear out
        /// of this station's storage so they can fit: weapons
        /// up to the largest quantity any set wants, equipment
        /// one copy (one owned copy fits every set).</summary>
        private static void PullStoredGear(
            EquipPresetSave preset)
        {
            if (preset == null)
            {
                return;
            }
            Dictionary<string, int> weaponWant =
                new Dictionary<string, int>();
            if (preset.weapons != null)
            {
                List<List<string>> expanded =
                    new List<List<string>>
                    {
                        preset.weapons.primariesSpace,
                        preset.weapons.primariesGround,
                        preset.weapons.primariesSky,
                        preset.weapons.primariesUnderwater,
                        preset.weapons.secondariesSpace,
                        preset.weapons.secondariesGround,
                        preset.weapons.secondariesSky,
                        preset.weapons.secondariesUnderwater
                    };
                for (int l = 0; l < expanded.Count; l++)
                {
                    CountWant(weaponWant, expanded[l], false);
                }
                CountWant(weaponWant, preset.weapons.turretsSpace,
                    true);
                CountWant(weaponWant,
                    preset.weapons.turretsGround, true);
                CountWant(weaponWant,
                    preset.weapons.turretsSky, true);
                CountWant(weaponWant,
                    preset.weapons.turretsUnderwater, true);
            }
            foreach (KeyValuePair<string, int> pair in weaponWant)
            {
                int owned =
                    WeaponLoadoutStore.OwnedCount(pair.Key);
                if (owned < pair.Value)
                {
                    KaamoClubStorage.TakeWeaponQuantity(pair.Key,
                        pair.Value - owned);
                }
            }
            if (preset.equipment != null)
            {
                HashSet<string> equipmentIds =
                    new HashSet<string>();
                AddIds(equipmentIds, preset.equipment.fittedSpace);
                AddIds(equipmentIds,
                    preset.equipment.fittedGround);
                AddIds(equipmentIds,
                    preset.equipment.fittedSky);
                AddIds(equipmentIds,
                    preset.equipment.fittedUnderwater);
                foreach (string id in equipmentIds)
                {
                    if (EquipmentLoadoutStore.OwnedCount(id) < 1)
                    {
                        KaamoClubStorage.TakeEquipmentQuantity(
                            id, 1);
                    }
                }
            }
        }

        private static void CountWant(
            Dictionary<string, int> want, List<string> ids,
            bool turret)
        {
            if (ids == null)
            {
                return;
            }
            Dictionary<string, int> here =
                new Dictionary<string, int>();
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }
                int n;
                here.TryGetValue(id, out n);
                here[id] = n + 1;
            }
            foreach (KeyValuePair<string, int> pair in here)
            {
                // One owned turret copy fits both slots.
                int need = turret ? 1 : pair.Value;
                int current;
                want.TryGetValue(pair.Key, out current);
                if (need > current)
                {
                    want[pair.Key] = need;
                }
            }
        }

        private static void AddIds(HashSet<string> into,
            List<string> ids)
        {
            if (ids == null)
            {
                return;
            }
            for (int i = 0; i < ids.Count; i++)
            {
                if (!string.IsNullOrEmpty(ids[i]))
                {
                    into.Add(ids[i]);
                }
            }
        }

        /// <summary>Cargo half of a preset load: excess over
        /// the manifest moves into this station's storage,
        /// deficits are taken back out of it. Nothing is
        /// created or deleted; missing = tons storage could
        /// not supply (or that do not fit this hold).</summary>
        private static void SwapCargo(EquipPresetSave preset,
            out int stored, out int taken, out int missing,
            out int desiredTons)
        {
            stored = 0;
            taken = 0;
            missing = 0;
            desiredTons = 0;
            Dictionary<CommodityId, int> desired =
                new Dictionary<CommodityId, int>();
            if (preset != null && preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    CargoEntry entry = preset.cargo[i];
                    if (entry == null || entry.qty <= 0
                        || (int)entry.commodity < 0
                        || (int)entry.commodity
                            >= CommodityData.CommodityCount)
                    {
                        continue;
                    }
                    int n;
                    desired.TryGetValue(entry.commodity, out n);
                    desired[entry.commodity] = n + entry.qty;
                    desiredTons += entry.qty;
                }
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                missing = desiredTons;
                return;
            }
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                int want;
                desired.TryGetValue(commodity, out want);
                int excess = economy.GetCargo(commodity) - want;
                if (excess > 0)
                {
                    stored += KaamoClubStorage
                        .StoreCommodityQuantity(commodity, excess);
                }
            }
            foreach (KeyValuePair<CommodityId, int> pair
                in desired)
            {
                int deficit = pair.Value
                    - economy.GetCargo(pair.Key);
                if (deficit > 0)
                {
                    taken += KaamoClubStorage
                        .TakeCommodityQuantity(pair.Key, deficit);
                }
            }
            foreach (KeyValuePair<CommodityId, int> pair
                in desired)
            {
                int shortBy = pair.Value
                    - economy.GetCargo(pair.Key);
                if (shortBy > 0)
                {
                    missing += shortBy;
                }
            }
        }

        // ---- summary counts for the hangar rows ----

        public static int WeaponSlotCount(EquipPresetSave preset)
        {
            if (preset == null || preset.weapons == null)
            {
                return 0;
            }
            WeaponLoadoutSave w = preset.weapons;
            return DistinctCount(w.primariesSpace)
                + DistinctCount(w.primariesGround)
                + DistinctCount(w.primariesSky)
                + DistinctCount(w.primariesUnderwater)
                + DistinctCount(w.secondariesSpace)
                + DistinctCount(w.secondariesGround)
                + DistinctCount(w.secondariesSky)
                + DistinctCount(w.secondariesUnderwater)
                + NonEmptyCount(w.turretsSpace)
                + NonEmptyCount(w.turretsGround)
                + NonEmptyCount(w.turretsSky)
                + NonEmptyCount(w.turretsUnderwater);
        }

        public static int EquipmentCount(EquipPresetSave preset)
        {
            if (preset == null || preset.equipment == null)
            {
                return 0;
            }
            EquipmentLoadoutSave e = preset.equipment;
            return CountOf(e.fittedSpace)
                + CountOf(e.fittedGround)
                + CountOf(e.fittedSky)
                + CountOf(e.fittedUnderwater);
        }

        public static int CargoTons(EquipPresetSave preset)
        {
            int tons = 0;
            if (preset != null && preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    if (preset.cargo[i] != null
                        && preset.cargo[i].qty > 0)
                    {
                        tons += preset.cargo[i].qty;
                    }
                }
            }
            return tons;
        }

        public static int CargoTypes(EquipPresetSave preset)
        {
            int types = 0;
            if (preset != null && preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    if (preset.cargo[i] != null
                        && preset.cargo[i].qty > 0)
                    {
                        types++;
                    }
                }
            }
            return types;
        }

        private static int CountOf(List<string> ids)
        {
            return ids != null ? ids.Count : 0;
        }

        private static int NonEmptyCount(List<string> ids)
        {
            int n = 0;
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ids[i]))
                    {
                        n++;
                    }
                }
            }
            return n;
        }

        private static int DistinctCount(List<string> ids)
        {
            HashSet<string> seen = new HashSet<string>();
            AddIds(seen, ids);
            return seen.Count;
        }

        private static EquipPresetSave ClonePreset(
            EquipPresetSave preset)
        {
            EquipPresetSave copy = new EquipPresetSave();
            copy.name = preset.name;
            copy.vehicleKey = preset.vehicleKey;
            copy.vehicleName = preset.vehicleName;
            copy.weapons = CloneWeapons(preset.weapons);
            copy.equipment = CloneEquipment(preset.equipment);
            copy.cargo = new List<CargoEntry>();
            if (preset.cargo != null)
            {
                for (int i = 0; i < preset.cargo.Count; i++)
                {
                    CargoEntry entry = preset.cargo[i];
                    if (entry != null)
                    {
                        copy.cargo.Add(new CargoEntry
                        {
                            commodity = entry.commodity,
                            qty = entry.qty
                        });
                    }
                }
            }
            return copy;
        }

        private static List<string> CloneList(List<string> ids)
        {
            return ids != null
                ? new List<string>(ids) : new List<string>();
        }

        private static WeaponLoadoutSave CloneWeapons(
            WeaponLoadoutSave w)
        {
            WeaponLoadoutSave copy = new WeaponLoadoutSave();
            if (w == null)
            {
                return copy;
            }
            copy.vehicleKey = w.vehicleKey;
            copy.primary = w.primary;
            copy.secondary = w.secondary;
            copy.primaries = CloneList(w.primaries);
            copy.secondaries = CloneList(w.secondaries);
            copy.turrets = CloneList(w.turrets);
            copy.defaultSecondary = w.defaultSecondary;
            copy.hasEnvSets = w.hasEnvSets;
            copy.primariesSpace = CloneList(w.primariesSpace);
            copy.primariesGround = CloneList(w.primariesGround);
            copy.primariesUnderwater =
                CloneList(w.primariesUnderwater);
            copy.primariesSky = CloneList(w.primariesSky);
            copy.secondariesSpace = CloneList(w.secondariesSpace);
            copy.secondariesGround =
                CloneList(w.secondariesGround);
            copy.secondariesUnderwater =
                CloneList(w.secondariesUnderwater);
            copy.secondariesSky =
                CloneList(w.secondariesSky);
            copy.turretsSpace = CloneList(w.turretsSpace);
            copy.turretsGround = CloneList(w.turretsGround);
            copy.turretsUnderwater =
                CloneList(w.turretsUnderwater);
            copy.turretsSky = CloneList(w.turretsSky);
            copy.defaultSecondarySpace = w.defaultSecondarySpace;
            copy.defaultSecondaryGround =
                w.defaultSecondaryGround;
            copy.defaultSecondaryUnderwater =
                w.defaultSecondaryUnderwater;
            copy.defaultSecondarySky = w.defaultSecondarySky;
            copy.stockMissilesUnequipped =
                w.stockMissilesUnequipped;
            copy.stockMissilesUnequippedSpace =
                w.stockMissilesUnequippedSpace;
            copy.stockMissilesUnequippedGround =
                w.stockMissilesUnequippedGround;
            copy.stockMissilesUnequippedUnderwater =
                w.stockMissilesUnequippedUnderwater;
            copy.stockMissilesUnequippedSky =
                w.stockMissilesUnequippedSky;
            return copy;
        }

        private static EquipmentLoadoutSave CloneEquipment(
            EquipmentLoadoutSave e)
        {
            EquipmentLoadoutSave copy = new EquipmentLoadoutSave();
            if (e == null)
            {
                return copy;
            }
            copy.vehicleKey = e.vehicleKey;
            copy.fitted = CloneList(e.fitted);
            copy.hasEnvSets = e.hasEnvSets;
            copy.fittedSpace = CloneList(e.fittedSpace);
            copy.fittedGround = CloneList(e.fittedGround);
            copy.fittedUnderwater = CloneList(e.fittedUnderwater);
            copy.fittedSky = CloneList(e.fittedSky);
            return copy;
        }
    }
}
