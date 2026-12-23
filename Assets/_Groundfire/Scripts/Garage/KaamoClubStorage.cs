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
        // Build #417 (Jesse): storage at ANY station/garage.
        // The lists below resolve to the CURRENT garage town's
        // storage; the Kaamo Club's own lists are the legacy
        // s_* lists (kaamoStored* save fields, unchanged), every
        // other town gets its own StationLists persisted in
        // SaveData.stationStorage. Stored items stay at the
        // station where they were stored until taken back there.
        private class StationLists
        {
            public readonly List<string> Equipment = new List<string>();
            public readonly List<string> Weapons = new List<string>();
            public readonly List<VehicleSaveData> Vehicles = new List<VehicleSaveData>();
            public readonly List<CargoEntry> Commodities = new List<CargoEntry>();
            public readonly List<string> ModVehicles = new List<string>();
            public bool IsEmpty
            {
                get
                {
                    return Equipment.Count == 0 && Weapons.Count == 0
                        && Vehicles.Count == 0 && Commodities.Count == 0
                        && ModVehicles.Count == 0;
                }
            }
        }

        private static readonly Dictionary<int, StationLists> s_stations =
            new Dictionary<int, StationLists>();
        private static TownId s_lastTown = TownId.KaamoJackpot;

        public static void SetCurrentTown(TownId town)
        {
            s_lastTown = town;
        }

        public static TownId CurrentTown
        {
            get
            {
                return GarageUI.GarageOpen && GarageUI.Instance != null
                    ? GarageUI.Instance.CurrentGarageTown : s_lastTown;
            }
        }

        public static bool AtKaamoClubTown
        {
            get { return CurrentTown == TownId.KaamoJackpot; }
        }

        private static StationLists ListsFor(TownId town)
        {
            StationLists lists;
            if (!s_stations.TryGetValue((int)town, out lists))
            {
                lists = new StationLists();
                s_stations[(int)town] = lists;
            }
            return lists;
        }

        private static List<string> EquipmentList
        {
            get { return AtKaamoClubTown ? s_equipment : ListsFor(CurrentTown).Equipment; }
        }
        private static List<string> WeaponList
        {
            get { return AtKaamoClubTown ? s_weapons : ListsFor(CurrentTown).Weapons; }
        }
        private static List<VehicleSaveData> VehicleList
        {
            get { return AtKaamoClubTown ? s_vehicles : ListsFor(CurrentTown).Vehicles; }
        }
        private static List<CargoEntry> CommodityList
        {
            get { return AtKaamoClubTown ? s_commodities : ListsFor(CurrentTown).Commodities; }
        }
        private static List<string> ModVehicleList
        {
            get { return AtKaamoClubTown ? s_modVehicles : ListsFor(CurrentTown).ModVehicles; }
        }

        public static List<string> StoredEquipment { get { return EquipmentList; } }
        public static List<string> StoredWeapons { get { return WeaponList; } }
        public static List<VehicleSaveData> StoredVehicles { get { return VehicleList; } }

        // v496 (Jesse): owned vehicles are NOT carried
        // everywhere — they list only where docked/stored.
        public static bool IsVehicleStoredAt(VehicleId id, TownId town)
        {
            List<VehicleSaveData> list = town == TownId.KaamoJackpot
                ? s_vehicles : ListsFor(town).Vehicles;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].id == id) return true;
            return false;
        }

        public static bool IsModStoredAt(string modId, TownId town)
        {
            List<string> list = town == TownId.KaamoJackpot
                ? s_modVehicles : ListsFor(town).ModVehicles;
            return list.Contains(modId);
        }
        public static List<CargoEntry> StoredCommodities { get { return CommodityList; } }
        public static List<string> StoredModVehicles { get { return ModVehicleList; } }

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
            s_stations.Clear();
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

        /// <summary>Build #444 (Jesse): write the storage lists
        /// into a SaveData outside a full save — the Equip
        /// Preset load swaps cargo through this station's
        /// storage and GameManager.PersistEquipPresets patches
        /// the slot file with the result.</summary>
        public static void WriteToSave(SaveData data)
        {
            EnsureSubscribed();
            OnBuildSaveData(data);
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
            data.stationStorage = new List<StationStorageSaveData>();
            foreach (KeyValuePair<int, StationLists> pair in s_stations)
            {
                if (pair.Value.IsEmpty) continue;
                data.stationStorage.Add(new StationStorageSaveData
                {
                    town = pair.Key,
                    equipment = new List<string>(pair.Value.Equipment),
                    weapons = new List<string>(pair.Value.Weapons),
                    vehicles = new List<VehicleSaveData>(pair.Value.Vehicles),
                    commodities = new List<CargoEntry>(pair.Value.Commodities),
                    modVehicles = new List<string>(pair.Value.ModVehicles),
                });
            }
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
            s_stations.Clear();
            if (data.stationStorage != null)
            {
                for (int i = 0; i < data.stationStorage.Count; i++)
                {
                    StationStorageSaveData entry = data.stationStorage[i];
                    if (entry == null) continue;
                    StationLists lists = ListsFor((TownId)entry.town);
                    if (entry.equipment != null) lists.Equipment.AddRange(entry.equipment);
                    if (entry.weapons != null) lists.Weapons.AddRange(entry.weapons);
                    if (entry.vehicles != null) lists.Vehicles.AddRange(entry.vehicles);
                    if (entry.commodities != null) lists.Commodities.AddRange(entry.commodities);
                    if (entry.modVehicles != null) lists.ModVehicles.AddRange(entry.modVehicles);
                }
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
                    count += FittedEquipmentCountForKey(
                        EquipmentLoadoutStore.KeyFor(gm.OwnedVehicles[i].id),
                        equipmentId);
                }
            }
            List<string> modIds = ModManager.OwnedModIds;
            if (modIds != null)
            {
                for (int i = 0; i < modIds.Count; i++)
                {
                    count += FittedEquipmentCountForKey(
                        EquipmentLoadoutStore.KeyForMod(modIds[i]),
                        equipmentId);
                }
            }
            return count;
        }

        private static int FittedEquipmentCountForKey(string key,
            string equipmentId)
        {
            // Build #417: fitted in Space, Ground and
            // Underwater sets — one copy fitted in every set
            // counts once per vehicle (the largest single-set
            // count), preserving the spare-copy rule.
            int best = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                List<string> fitted = EquipmentLoadoutStore.FittedIds(
                    key, SlotEnvironments.All[e]);
                int n = 0;
                for (int j = 0; j < fitted.Count; j++)
                {
                    if (fitted[j] == equipmentId) n++;
                }
                if (n > best) best = n;
            }
            return best;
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
            // Build #417: largest single-set count per vehicle
            // (Space / Ground / Underwater), as equipment above.
            int best = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                int n = WeaponLoadoutStore.FittedPrimaryCopies(key, weaponId, env)
                    + WeaponLoadoutStore.FittedSecondaryCopies(key, weaponId, env)
                    + WeaponLoadoutStore.FittedTurretCopies(key, weaponId, env);
                if (n > best) best = n;
            }
            return best;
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
            EquipmentList.Add(equipmentId);
            // Build #471 (Jesse): stored gear leaves the ship
            // — a recovered copy's cargo tonnage frees.
            // Taking it back does not re-add tonnage (it
            // returns to the garage stockpile, like a bought
            // copy).
            EconomyManager.ReleaseLootedCargoCopies(
                false, equipmentId, 1);
            return true;
        }

        public static bool TakeEquipment(string equipmentId)
        {
            if (!EquipmentList.Contains(equipmentId))
            {
                return false;
            }
            // Build #353: Own() adds one copy entry — always call
            // it, or taking back while another copy is owned would
            // silently lose the stored copy.
            EquipmentLoadoutStore.Own(equipmentId);
            EquipmentList.Remove(equipmentId);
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
            WeaponList.Add(weaponId);
            // Build #471 (Jesse): as StoreEquipment.
            EconomyManager.ReleaseLootedCargoCopies(
                true, weaponId, 1);
            return true;
        }

        public static bool TakeWeapon(string weaponId)
        {
            if (!WeaponList.Contains(weaponId))
            {
                return false;
            }
            WeaponLoadoutStore.Own(weaponId);
            WeaponList.Remove(weaponId);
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
                    VehicleList.Add(gm.OwnedVehicles[i]);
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
            for (int i = 0; i < VehicleList.Count; i++)
            {
                if (VehicleList[i].id == vehicleId)
                {
                    for (int j = 0; j < gm.OwnedVehicles.Count; j++)
                    {
                        if (gm.OwnedVehicles[j].id == vehicleId)
                        {
                            return false;
                        }
                    }
                    gm.OwnedVehicles.Add(VehicleList[i]);
                    VehicleList.RemoveAt(i);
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
            for (int i = 0; i < CommodityList.Count; i++)
            {
                if (CommodityList[i].commodity == commodity)
                {
                    CommodityList[i].qty += qty;
                    return true;
                }
            }
            CommodityList.Add(new CargoEntry { commodity = commodity, qty = qty });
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
            for (int i = 0; i < CommodityList.Count; i++)
            {
                if (CommodityList[i].commodity == commodity)
                {
                    int qty = CommodityList[i].qty;
                    if (economy.CargoUsed + qty > economy.CargoCapacity)
                    {
                        return false;
                    }
                    economy.AddCargo(commodity, qty);
                    CommodityList.RemoveAt(i);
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
            for (int i = 0; i < CommodityList.Count; i++)
            {
                if (CommodityList[i].commodity == commodity)
                {
                    CommodityList[i].qty += qty;
                    return true;
                }
            }
            CommodityList.Add(new CargoEntry { commodity = commodity, qty = qty });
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
                    VehicleList.Add(gm.OwnedVehicles[i]);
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
            ModVehicleList.Add(modId);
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
            if (!ModVehicleList.Contains(modId) || ModManager.IsOwned(modId))
            {
                return false;
            }
            ModManager.MarkOwned(modId);
            ModVehicleList.Remove(modId);
            return true;
        }

        public static string ModVehicleDisplayName(string modId)
        {
            ModVehicleDef def = ModManager.FindDef(modId);
            return def != null && !string.IsNullOrEmpty(def.DisplayName)
                ? def.DisplayName : modId;
        }

        // ---- multiple quantities (build #417, Jesse) ----
        // Each moves up to the requested copies and returns how
        // many actually moved (spare/stored/cargo limits apply);
        // the UI reports the remainder, cargo-full included.

        public static int StoredCount(List<string> stored, string id)
        {
            int count = 0;
            if (stored != null)
            {
                for (int i = 0; i < stored.Count; i++)
                {
                    if (stored[i] == id) count++;
                }
            }
            return count;
        }

        public static int StoreEquipmentQuantity(string equipmentId, int qty)
        {
            int moved = 0;
            while (moved < qty && StoreEquipment(equipmentId)) moved++;
            return moved;
        }

        public static int TakeEquipmentQuantity(string equipmentId, int qty)
        {
            int moved = 0;
            while (moved < qty && TakeEquipment(equipmentId)) moved++;
            return moved;
        }

        public static int StoreWeaponQuantity(string weaponId, int qty)
        {
            int moved = 0;
            while (moved < qty && StoreWeapon(weaponId)) moved++;
            return moved;
        }

        public static int TakeWeaponQuantity(string weaponId, int qty)
        {
            int moved = 0;
            while (moved < qty && TakeWeapon(weaponId)) moved++;
            return moved;
        }

        /// <summary>Store up to qty of a carried commodity
        /// (merged into the stored stack). Returns moved.</summary>
        public static int StoreCommodityQuantity(CommodityId commodity, int qty)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || qty <= 0) return 0;
            int moved = System.Math.Min(qty, economy.GetCargo(commodity));
            if (moved <= 0) return 0;
            return StoreSoldCommodity(commodity, moved) ? moved : 0;
        }

        /// <summary>Take up to qty of a stored commodity back,
        /// limited by free cargo room — a partial take moves
        /// what fits and leaves the rest stored (the UI shows
        /// the cargo-full message for the remainder).</summary>
        public static int TakeCommodityQuantity(CommodityId commodity, int qty)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || qty <= 0) return 0;
            for (int i = 0; i < CommodityList.Count; i++)
            {
                if (CommodityList[i].commodity != commodity) continue;
                int room = System.Math.Max(0,
                    economy.CargoCapacity - economy.CargoUsed);
                int moved = System.Math.Min(qty,
                    System.Math.Min(CommodityList[i].qty, room));
                if (moved <= 0) return 0;
                economy.AddCargo(commodity, moved);
                CommodityList[i].qty -= moved;
                if (CommodityList[i].qty <= 0) CommodityList.RemoveAt(i);
                return moved;
            }
            return 0;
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