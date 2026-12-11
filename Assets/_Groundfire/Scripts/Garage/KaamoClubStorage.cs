using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{

    /// <summary>
    /// Kaamo Club persistent storage (2026-12-09, build #308, Jesse:
    /// once the Kaamo Club is the player's own station, anything
    /// stored there stays there until the player takes it back, just
    /// like Galaxy on Fire 2 — it is never auto-sold or lost).
    ///
    /// GoF2-style station storage, for the Kaamo Club ONLY, and only
    /// once the club has been awarded (KaamoPirateOutposts.IsOwned).
    /// What can be stored:
    ///   * equipment — owned catalogue ids NOT fitted on any owned
    ///     vehicle (a fitted item stays with its vehicle; storing a
    ///     vehicle keeps its loadout, upgrades included);
    ///   * weapons — same rule, owned and unfitted;
    ///   * ships — owned built-in vehicles except the current one
    ///     (full VehicleSaveData, engine/armour/cargo levels kept);
    ///     mod vehicles are NOT storable (their identity is a Mods
    ///     folder name, not a VehicleSaveData);
    ///   * commodities — a whole carried stack at a time.
    /// Taking back restores the item exactly (same id / same levels /
    /// same qty). Taking a commodity back refuses with a message when
    /// the cargo hold has no room for the stack; nothing is ever
    /// partially taken or lost. Taking a ship back refuses when it is
    /// already owned (it cannot be duplicated).
    ///
    /// Persistence: the four lists live in SaveData (additive fields,
    /// GameData.cs) and are written/read here via GameManager's save
    /// events — the FactionStanding pattern, no GameManager edit.
    /// The in-memory lists are the source of truth at runtime; the
    /// save hook copies them into SaveData on save and back on load.
    ///
    /// Ownership is moved by removing the id from the store's
    /// OwnedIds list directly (there is no Unown method). The
    /// stores' Version counter is NOT bumped: only UNFITTED items
    /// are storable, so no fitted loadout changes and the Version
    /// watchers (turret refresh, crush depth) have nothing to
    /// refresh. The garage's own tab list can show a stored item
    /// until the player switches tabs or reopens the garage (it
    /// rebuilds then); fitting it meanwhile refuses, because
    /// IsOwned is already false — data stays consistent.
    /// </summary>
    public static class KaamoClubStorage
    {
        public static List<string> StoredEquipment { get { return s_equipment; } }
        public static List<string> StoredWeapons { get { return s_weapons; } }
        public static List<VehicleSaveData> StoredVehicles { get { return s_vehicles; } }
        public static List<CargoEntry> StoredCommodities { get { return s_commodities; } }
        public static List<string> StoredModVehicles { get { return s_modVehicles; } }

        private static readonly List<string> s_equipment = new List<string>();
        private static readonly List<string> s_weapons = new List<string>();
        private static readonly List<VehicleSaveData> s_vehicles = new List<VehicleSaveData>();
        private static readonly List<CargoEntry> s_commodities = new List<CargoEntry>();
        private static readonly List<string> s_modVehicles = new List<string>();
        private static bool s_saveSubscribed;

        public static void EnsureSubscribed()
        {
            if (s_saveSubscribed)
            {
                return;
            }
            s_saveSubscribed = true;
            GameManager.OnBuildSaveData += OnBuildSaveData;
            GameManager.OnApplySaveData += OnApplySaveData;
        }

        private static void OnBuildSaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.kaamoStoredEquipment = new List<string>(s_equipment);
            data.kaamoStoredWeapons = new List<string>(s_weapons);
            data.kaamoStoredVehicles = new List<VehicleSaveData>(s_vehicles);
            data.kaamoStoredCommodities = new List<CargoEntry>(s_commodities);
            data.kaamoStoredModVehicles = new List<string>(s_modVehicles);
        }

        private static void OnApplySaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            s_equipment.Clear();
            s_weapons.Clear();
            s_vehicles.Clear();
            s_commodities.Clear();
            s_modVehicles.Clear();
            if (data.kaamoStoredEquipment != null)
            {
                s_equipment.AddRange(data.kaamoStoredEquipment);
            }
            if (data.kaamoStoredWeapons != null)
            {
                s_weapons.AddRange(data.kaamoStoredWeapons);
            }
            if (data.kaamoStoredVehicles != null)
            {
                s_vehicles.AddRange(data.kaamoStoredVehicles);
            }
            if (data.kaamoStoredCommodities != null)
            {
                s_commodities.AddRange(data.kaamoStoredCommodities);
            }
            if (data.kaamoStoredModVehicles != null)
            {
                s_modVehicles.AddRange(data.kaamoStoredModVehicles);
            }
        }

        // ---- fitted-anywhere guards (a fitted item stays with its vehicle) ----

        public static bool IsEquipmentFittedAnywhere(string equipmentId)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null)
            {
                return false;
            }
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                if (EquipmentLoadoutStore.IsFitted(gm.OwnedVehicles[i].id.ToString(), equipmentId))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsWeaponFittedAnywhere(string weaponId)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null)
            {
                return false;
            }
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                string key = gm.OwnedVehicles[i].id.ToString();
                List<string> primaries = WeaponLoadoutStore.FittedPrimaries(key);
                if (primaries != null && primaries.Contains(weaponId))
                {
                    return true;
                }
                List<string> secondaries = WeaponLoadoutStore.FittedSecondaries(key);
                if (secondaries != null && secondaries.Contains(weaponId))
                {
                    return true;
                }
                if (WeaponLoadoutStore.FittedTurretCopies(key, weaponId) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        // ---- equipment ----

        public static bool CanStoreEquipment(string equipmentId)
        {
            return !string.IsNullOrEmpty(equipmentId)
                && EquipmentLoadoutStore.IsOwned(equipmentId)
                && !IsEquipmentFittedAnywhere(equipmentId)
                && !s_equipment.Contains(equipmentId);
        }

        public static bool StoreEquipment(string equipmentId)
        {
            if (!CanStoreEquipment(equipmentId))
            {
                return false;
            }
            EquipmentLoadoutStore.OwnedIds.Remove(equipmentId);
            s_equipment.Add(equipmentId);
            return true;
        }

        public static bool TakeEquipment(string equipmentId)
        {
            if (!s_equipment.Contains(equipmentId))
            {
                return false;
            }
            if (!EquipmentLoadoutStore.IsOwned(equipmentId))
            {
                EquipmentLoadoutStore.Own(equipmentId);
            }
            s_equipment.Remove(equipmentId);
            return true;
        }

        // ---- weapons ----

        public static bool CanStoreWeapon(string weaponId)
        {
            return !string.IsNullOrEmpty(weaponId)
                && WeaponLoadoutStore.IsOwned(weaponId)
                && !IsWeaponFittedAnywhere(weaponId)
                && !s_weapons.Contains(weaponId);
        }

        public static bool StoreWeapon(string weaponId)
        {
            if (!CanStoreWeapon(weaponId))
            {
                return false;
            }
            WeaponLoadoutStore.OwnedIds.Remove(weaponId);
            s_weapons.Add(weaponId);
            return true;
        }

        public static bool TakeWeapon(string weaponId)
        {
            if (!s_weapons.Contains(weaponId))
            {
                return false;
            }
            if (!WeaponLoadoutStore.IsOwned(weaponId))
            {
                WeaponLoadoutStore.Own(weaponId);
            }
            s_weapons.Remove(weaponId);
            return true;
        }

        // ---- ships ----

        public static bool CanStoreVehicle(VehicleId vehicleId)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null || gm.CurrentVehicle == vehicleId)
            {
                return false;
            }
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                if (gm.OwnedVehicles[i].id == vehicleId)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool StoreVehicle(VehicleId vehicleId)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null || !CanStoreVehicle(vehicleId))
            {
                return false;
            }
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                if (gm.OwnedVehicles[i].id == vehicleId)
                {
                    s_vehicles.Add(gm.OwnedVehicles[i]);
                    gm.OwnedVehicles.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public static bool TakeVehicle(VehicleId vehicleId)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null)
            {
                return false;
            }
            for (int i = 0; i < s_vehicles.Count; i++)
            {
                if (s_vehicles[i].id == vehicleId)
                {
                    for (int j = 0; j < gm.OwnedVehicles.Count; j++)
                    {
                        if (gm.OwnedVehicles[j].id == vehicleId)
                        {
                            return false;
                        }
                    }
                    gm.OwnedVehicles.Add(s_vehicles[i]);
                    s_vehicles.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        // ---- commodities (whole carried stack at a time) ----

        public static bool CanStoreCommodity(CommodityId commodity)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return false;
            }
            if (economy.GetCargo(commodity) <= 0)
            {
                return false;
            }
            for (int i = 0; i < s_commodities.Count; i++)
            {
                if (s_commodities[i].commodity == commodity)
                {
                    return false;
                }
            }
            return true;
        }

        public static bool StoreCommodity(CommodityId commodity)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || !CanStoreCommodity(commodity))
            {
                return false;
            }
            int qty = economy.GetCargo(commodity);
            if (qty <= 0)
            {
                return false;
            }
            economy.AddCargo(commodity, -qty);
            s_commodities.Add(new CargoEntry { commodity = commodity, qty = qty });
            return true;
        }

        /// <summary>Takes a stored commodity stack back. Refuses when
        /// the cargo hold has no room for the whole stack — nothing is
        /// partially taken. Returns false with no change in that case.</summary>
        public static bool TakeCommodity(CommodityId commodity)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return false;
            }
            for (int i = 0; i < s_commodities.Count; i++)
            {
                if (s_commodities[i].commodity == commodity)
                {
                    int qty = s_commodities[i].qty;
                    if (economy.CargoUsed + qty > economy.CargoCapacity)
                    {
                        return false;
                    }
                    economy.AddCargo(commodity, qty);
                    s_commodities.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        // ---- sold at the owned club (build #349, Jesse) ----
        // Selling at your own station moves the item into storage
        // instead of vanishing, and NO credits change hands either
        // way: the sell pays nothing and taking/buying back from
        // storage is free (the Take* methods above never touch
        // credits — verified build #349). GarageUI routes its
        // SELL actions here only at the owned Kaamo Club.

        /// <summary>Sold commodity qty moves into storage (merged
        /// into any existing stored stack). No credits.</summary>
        public static bool StoreSoldCommodity(CommodityId commodity, int qty)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || qty <= 0 || economy.GetCargo(commodity) < qty)
            {
                return false;
            }
            economy.AddCargo(commodity, -qty);
            for (int i = 0; i < s_commodities.Count; i++)
            {
                if (s_commodities[i].commodity == commodity)
                {
                    s_commodities[i].qty += qty;
                    return true;
                }
            }
            s_commodities.Add(new CargoEntry { commodity = commodity, qty = qty });
            return true;
        }

        /// <summary>Sold built-in ship moves into storage with its
        /// levels. Unlike StoreVehicle this allows the CURRENT
        /// ship (GarageUI switches to another owned ship after).
        /// No credits.</summary>
        public static bool StoreSoldVehicle(VehicleId vehicleId)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.OwnedVehicles == null)
            {
                return false;
            }
            for (int i = 0; i < gm.OwnedVehicles.Count; i++)
            {
                if (gm.OwnedVehicles[i] != null && gm.OwnedVehicles[i].id == vehicleId)
                {
                    s_vehicles.Add(gm.OwnedVehicles[i]);
                    gm.OwnedVehicles.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Sold mod ship moves into storage by mod id.
        /// No credits. Caller clears selection/fallback.</summary>
        public static bool StoreSoldModVehicle(string modId)
        {
            if (string.IsNullOrEmpty(modId) || !ModManager.IsOwned(modId))
            {
                return false;
            }
            ModManager.MarkNotOwned(modId);
            s_modVehicles.Add(modId);
            return true;
        }

        /// <summary>Take a stored mod ship back — free, like every
        /// storage take-back. Refuses when already owned (no
        /// duplication), same rule as built-in ships.</summary>
        public static bool TakeModVehicle(string modId)
        {
            if (!s_modVehicles.Contains(modId) || ModManager.IsOwned(modId))
            {
                return false;
            }
            ModManager.MarkOwned(modId);
            s_modVehicles.Remove(modId);
            return true;
        }

        public static string ModVehicleDisplayName(string modId)
        {
            ModVehicleDef def = ModManager.FindDef(modId);
            return def != null && !string.IsNullOrEmpty(def.DisplayName)
                ? def.DisplayName : modId;
        }

        // ---- display names ----

        public static string EquipmentDisplayName(string equipmentId)
        {
            EquipmentDef def = EquipmentCatalogue.Find(equipmentId);
            return def != null && !string.IsNullOrEmpty(def.Name) ? def.Name : equipmentId;
        }

        public static string WeaponDisplayName(string weaponId)
        {
            WeaponDef def = WeaponCatalogue.Find(weaponId);
            return def != null && !string.IsNullOrEmpty(def.Name) ? def.Name : weaponId;
        }

        public static string VehicleDisplayName(VehicleId vehicleId)
        {
            VehicleData data = VehicleData.Get(vehicleId);
            return data != null && !string.IsNullOrEmpty(data.DisplayName) ? data.DisplayName : vehicleId.ToString();
        }
    }

}