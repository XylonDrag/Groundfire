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
    ///     mod vehicles by mod id (build #349/#353);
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

        /// <summary>Build #362: anything at all in storage. Used
        /// by KaamoPirateOutposts.StorageAccessGranted so stored
        /// items stay accessible in pirates-present state (and in
        /// pre-#362 saves that predate the ever-owned flag).</summary>
        public static bool HasAnyStoredItems
        {
            get
            {
                return s_equipment.Count > 0 || s_weapons.Count > 0
                    || s_vehicles.Count > 0 || s_commodities.Count > 0
                    || s_modVehicles.Count > 0;
            }
        }

        private static readonly List<string> s_equipment = new List<string>();
        private static readonly List<string> s_weapons = new List<string>();
        private static readonly List<VehicleSaveData> s_vehicles = new List<VehicleSaveData>();
        private static readonly List<CargoEntry> s_commodities = new List<CargoEntry>();
        private static readonly List<string> s_modVehicles = new List<string>();
        private static bool s_saveSubscribed;

        /// <summary>Build #413 (Jesse 2026-12-18): a new game
        /// starts with empty Kaamo storage — the club is pirates
        /// present and not owned, so nothing from a previous game
        /// may sit in its storage (it also kept StorageAccessGranted
        /// true via HasAnyStoredItems). Existing saves untouched.</summary>
        public static void ResetForNewGame()
        {
            EnsureSubscribed();
            s_equipment.Clear();
            s_weapons.Clear();
            s_vehicles.Clear();
            s_commodities.Clear();
            s_modVehicles.Clear();
        }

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
            return FittedEquipmentCount(equipmentId) > 0;
        }

        // Build #353 (Jesse): ownership is a COUNT of copies, so a
        // spare copy can be stored even while another copy is
        // fitted. Fitted copies are counted across every owned
        // built-in AND mod vehicle (the old guard missed mod
        // loadouts entirely).
        public static int FittedEquipmentCount(string equipmentId)
        {
            int count = 0;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    if (gm.OwnedVehicles[i] == null) continue;
                    List<string> fitted = EquipmentLoadoutStore.FittedIds(
                        EquipmentLoadoutStore.KeyFor(gm.OwnedVehicles[i].id));
                    for (int j = 0; j < fitted.Count; j++)
                    {
                        if (fitted[j] == equipmentId) count++;
                    }
                }
            }
            List<string> modIds = ModManager.OwnedModIds;
            if (modIds != null)
            {
                for (int i = 0; i < modIds.Count; i++)
                {
                    List<string> fitted = EquipmentLoadoutStore.FittedIds(
                        EquipmentLoadoutStore.KeyForMod(modIds[i]));
                    for (int j = 0; j < fitted.Count; j++)
                    {
                        if (fitted[j] == equipmentId) count++;
                    }
                }
            }
            return count;
        }

        public static int SpareEquipmentCount(string equipmentId)
        {
            return EquipmentLoadoutStore.OwnedCount(equipmentId)
                - FittedEquipmentCount(equipmentId);
        }

        public static bool IsWeaponFittedAnywhere(string weaponId)
        {
            return FittedWeaponCount(weaponId) > 0;
        }

        // Build #353: fitted weapon copies across every owned
        // built-in and mod vehicle (primary + secondary slot
        // quantities + turret slots).
        public static int FittedWeaponCount(string weaponId)
        {
            int count = 0;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    if (gm.OwnedVehicles[i] == null) continue;
                    count += FittedWeaponCountForKey(
                        WeaponLoadoutStore.KeyFor(gm.OwnedVehicles[i].id), weaponId);
                }
            }
            List<string> modIds = ModManager.OwnedModIds;
            if (modIds != null)
            {
                for (int i = 0; i < modIds.Count; i++)
                {
                    count += FittedWeaponCountForKey(
                        WeaponLoadoutStore.KeyForMod(modIds[i]), weaponId);
                }
            }
            return count;
        }

        private static int FittedWeaponCountForKey(string key, string weaponId)
        {
            return WeaponLoadoutStore.FittedPrimaryCopies(key, weaponId)
                + WeaponLoadoutStore.FittedSecondaryCopies(key, weaponId)
                + WeaponLoadoutStore.FittedTurretCopies(key, weaponId);
        }

        public static int SpareWeaponCount(string weaponId)
        {
            return WeaponLoadoutStore.OwnedCount(weaponId)
                - FittedWeaponCount(weaponId);
        }

        // ---- equipment ----

        public static bool CanStoreEquipment(string equipmentId)
        {
            // Build #353: a spare (unfitted) copy may be stored
            // even if another copy is fitted or already stored —
            // storage holds one list entry per copy.
            return !string.IsNullOrEmpty(equipmentId)
                && SpareEquipmentCount(equipmentId) > 0;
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
            // Build #353: Own() adds one copy entry — always call
            // it, or taking back while another copy is owned would
            // silently lose the stored copy.
            EquipmentLoadoutStore.Own(equipmentId);
            s_equipment.Remove(equipmentId);
            return true;
        }

        // ---- weapons ----

        public static bool CanStoreWeapon(string weaponId)
        {
            return !string.IsNullOrEmpty(weaponId)
                && SpareWeaponCount(weaponId) > 0;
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
            WeaponLoadoutStore.Own(weaponId);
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
            // Build #353: storing merges into an existing stored
            // stack (same as sell-to-storage), it is not refused.
            return economy.GetCargo(commodity) > 0;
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

        /// <summary>Build #353 (Jesse): explicit STORE for a mod
        /// vehicle from the hangar / storage dialog. Same move as
        /// sell-to-storage, free. Caller swaps the current vehicle
        /// first/after when storing the selected mod.</summary>
        public static bool CanStoreModVehicle(string modId)
        {
            return !string.IsNullOrEmpty(modId) && ModManager.IsOwned(modId);
        }

        public static bool StoreModVehicle(string modId)
        {
            return CanStoreModVehicle(modId) && StoreSoldModVehicle(modId);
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