// Groundfire — save data shapes (DESIGN.md §8, §10). Save version 1.
// Cargo is a List<CargoEntry>, not a Dictionary: Unity JsonUtility cannot
// serialise a Dictionary, and SaveSystem (W3) uses JsonUtility. Same data.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    [Serializable]
    public class VehicleSaveData
    {
        public VehicleId id;
        public int engineLv;
        public int armorLv;
        public int cargoLv;
    }

    [Serializable]
    public class CargoEntry
    {
        public CommodityId commodity;
        public int qty;
    }

    [Serializable]
    public class MissionSaveData
    {
        public string id;
        public MissionType type;
        public int progress;
        public int target;
        public TownId from;
        public TownId to;
        public CommodityId commodity;
        public int qty;
        public int reward;
        public Vector3 targetPos;
        public bool isStory;
        public int storyStep;
    }

    /// <summary>
    /// Fitted weapons for one vehicle (2026-11-29, garage weapons;
    /// lists since 2026-11-30, Jesse: 10 primary / 4 secondary /
    /// 2 turret slots per vehicle). vehicleKey is a built-in's
    /// VehicleId name ("Batmobile") or "mod:&lt;mod id&gt;" for a
    /// mod vehicle. primaries / secondaries are WeaponCatalogue ids
    /// ("gof2_011"), in slot order; empty lists mean the stock gun /
    /// stock missiles. primary / secondary are kept as slot 0 (old
    /// saves carry only these — LoadFromSave migrates them into
    /// slot 0). turrets is always 2 entries (null = empty slot):
    /// slot 1 then slot 2. JsonUtility cannot serialise a
    /// Dictionary, so the save carries a List of these (same
    /// pattern as CargoEntry).
    /// </summary>
    [Serializable]
    public class WeaponLoadoutSave
    {
        public string vehicleKey;
        public string primary;
        public string secondary;
        public List<string> primaries = new List<string>();
        public List<string> secondaries = new List<string>();
        public List<string> turrets = new List<string>();
    }

    /// <summary>
    /// Fitted equipment for one vehicle (2026-11-30, garage equipment).
    /// vehicleKey is a built-in's VehicleId name ("Batmobile") or
    /// "mod:&lt;mod id&gt;" for a mod vehicle. fitted is the list of
    /// EquipmentCatalogue ids ("gof2_050", ...) fitted to this vehicle —
    /// one per EquipmentCategory, except Compressor and Cabin, which stack
    /// (see EquipmentCatalogue). Same pattern as WeaponLoadoutSave.
    /// </summary>
    [Serializable]
    public class EquipmentLoadoutSave
    {
        public string vehicleKey;
        public List<string> fitted = new List<string>();
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        // 2026-11-29: long, not int — a 10,000,000,000-credit balance
        // overflows int32 (max 2,147,483,647) and showed as -1 in the
        // slot row / 0 on the HUD. Old saves store a plain JSON number
        // in int range; JsonUtility deserialises that into long fine,
        // so no version bump and no migration code. Values unchanged.
        public long credits;
        public int reputation;
        public float fuel;
        public List<VehicleSaveData> ownedVehicles = new List<VehicleSaveData>();
        public VehicleId currentVehicle;
        public List<CargoEntry> cargo = new List<CargoEntry>();
        public List<MissionSaveData> activeMissions = new List<MissionSaveData>();
        public List<string> completedMissionIds = new List<string>();
        public int storyStep;
        public Vector3 playerPosition;
        public float playerRotationY;
        public TownId currentTown;
        public float playtimeSeconds;

        // 2026-11-29 (save slots): UTC timestamp of the last save, ISO
        // 8601 ("o" format), stamped by GameManager.BuildSaveData.
        // Additive — old saves load with null, which the slot screen
        // shows as "time unknown". Save version is NOT bumped.
        public string lastSavedUtc;

        // Mod vehicles (2026-11-28): the id (Mods folder name) of the
        // selected mod vehicle, or null/empty for a built-in vehicle,
        // plus the owned mod ids. Old saves have neither field —
        // JsonUtility leaves them null, which means "no mod selected"
        // (see GameManager.ApplySaveData null guards). Save version is
        // NOT bumped: these fields are additive and old saves load.
        public string selectedModVehicle;
        public List<string> ownedModVehicles = new List<string>();

        // Faction standing (2026-11-29): one int per FactionId
        // (-100..+100, 0 = neutral), index = (int)FactionId. Written
        // and read by FactionStanding via GameManager's save events.
        // Old saves have no entry — JsonUtility leaves the field as
        // the initializer (empty list), which FactionStanding reads
        // as "all 0". Save version is NOT bumped.
        public List<int> factionStanding = new List<int>();

        // Garage weapons (2026-11-29): owned catalogue ids
        // ("gof2_011", ...) plus the fitted weapon per vehicle.
        // Old saves have neither field — JsonUtility leaves them
        // null, and WeaponLoadoutStore treats that as "nothing
        // owned, stock everywhere except the Batmobile's default
        // Hammerhead D1 turret". Save version is NOT bumped: these
        // fields are additive and old saves load.
        public List<string> ownedWeaponIds = new List<string>();
        public List<WeaponLoadoutSave> weaponLoadouts = new List<WeaponLoadoutSave>();

        // Garage equipment (2026-11-30): owned catalogue ids
        // ("gof2_050", ...) plus the fitted equipment per vehicle.
        // Old saves have neither field — JsonUtility leaves them
        // null, and EquipmentLoadoutStore treats that as "nothing
        // owned, nothing fitted". Save version is NOT bumped: these
        // fields are additive and old saves load.
        public List<string> ownedEquipmentIds = new List<string>();
        public List<EquipmentLoadoutSave> equipmentLoadouts = new List<EquipmentLoadoutSave>();
    }
}
