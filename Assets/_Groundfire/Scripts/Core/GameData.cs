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
        // Build #417 (Jesse): upgrade-everything levels —
        // acceleration, turn, weapon damage, fire rate and
        // primary/secondary/turret/equipment slot counts.
        // Additive; old saves load 0.
        public int accelLv;
        public int turnLv;
        public int damageLv;
        public int fireRateLv;
        public int primarySlotLv;
        public int secondarySlotLv;
        public int turretSlotLv;
        public int equipmentSlotLv;
        // Build #416 (Jesse): where this vehicle is left docked
        // (TownId + 1; 0 = not docked / with the player). Additive;
        // old saves load 0. The vehicle remains there until the
        // player switches back to it at that station/garage.
        public int dockedTownPlusOne;
    }

    [Serializable]
    public class ModDockedLocation
    {
        public string modId;
        public int townPlusOne;
    }

    /// <summary>Build #417 (Jesse): upgrade levels for a mod
    /// vehicle (built-ins carry theirs on VehicleSaveData).
    /// Additive; old saves have no entries.</summary>
    [Serializable]
    public class ModUpgradeSave
    {
        public string modId;
        public int engineLv;
        public int armorLv;
        public int cargoLv;
        public int accelLv;
        public int turnLv;
        public int damageLv;
        public int fireRateLv;
        public int primarySlotLv;
        public int secondarySlotLv;
        public int turretSlotLv;
        public int equipmentSlotLv;
    }

    [Serializable]
    public class CargoEntry
    {
        public CommodityId commodity;
        public int qty;
    }

    /// <summary>Build #471 (Jesse): one weapon / equipment copy
    /// recovered by the tractor beam, still riding in the cargo
    /// hold at 1 t (v581: 1 t per 1 quantity; the tons
    /// field is kept for save compatibility and is always
    /// written/read as 1, whatever an older save recorded).
    /// The copy itself lives in the
    /// owned store (ownedWeaponIds / ownedEquipmentIds); this
    /// entry is only its cargo weight, released when the copy
    /// is sold, stored at a station, or fitted. Bought and
    /// storage-taken copies never get an entry.</summary>
    [Serializable]
    public class LootedCargoEntry
    {
        public bool isWeapon;
        public string id;
        public int tons;
    }

    /// <summary>Build #417 (Jesse): storage at any station /
    /// garage — one entry per town that has anything stored
    /// (the Kaamo Club keeps its legacy kaamoStored* lists).
    /// Additive; old saves have no entries.</summary>
    [Serializable]
    public class StationStorageSaveData
    {
        public int town;
        public List<string> equipment = new List<string>();
        public List<string> weapons = new List<string>();
        public List<VehicleSaveData> vehicles = new List<VehicleSaveData>();
        public List<CargoEntry> commodities = new List<CargoEntry>();
        public List<string> modVehicles = new List<string>();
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
        // Build #239 (Jesse, 2026-12-07): the per-vehicle DEFAULT
        // secondary id — the fitted secondary the cycle starts at.
        // Null / empty = none set (old saves have none) — the
        // cycle falls back to the first fitted secondary.
        public string defaultSecondary;
        // Build #417 (Jesse): separate Space / Ground /
        // Underwater slot sets. hasEnvSets marks a save written
        // with the per-environment lists below; old saves have
        // it false and their single loadout above migrates into
        // all three sets on load. The legacy fields above carry
        // the active set, so old builds still read something
        // sane. Additive; save version not bumped.
        public bool hasEnvSets;
        public List<string> primariesSpace = new List<string>();
        public List<string> primariesGround = new List<string>();
        public List<string> primariesUnderwater = new List<string>();
        // Build #460: Sky set (additive; absent = empty).
        public List<string> primariesSky = new List<string>();
        public List<string> secondariesSpace = new List<string>();
        public List<string> secondariesGround = new List<string>();
        public List<string> secondariesUnderwater = new List<string>();
        public List<string> secondariesSky = new List<string>();
        public List<string> turretsSpace = new List<string>();
        public List<string> turretsGround = new List<string>();
        public List<string> turretsUnderwater = new List<string>();
        public List<string> turretsSky = new List<string>();
        public string defaultSecondarySpace;
        public string defaultSecondaryGround;
        public string defaultSecondaryUnderwater;
        public string defaultSecondarySky;
        // Build #443 (Jesse): stock missiles unequipped, per
        // environment set (+ the legacy/active-set field).
        // Additive — absent in old saves reads false, i.e.
        // stock missiles equipped exactly as before.
        public bool stockMissilesUnequipped;
        public bool stockMissilesUnequippedSpace;
        public bool stockMissilesUnequippedGround;
        public bool stockMissilesUnequippedUnderwater;
        public bool stockMissilesUnequippedSky;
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
        // Build #417 (Jesse): separate Space / Ground /
        // Underwater equipment sets — see WeaponLoadoutSave.
        // fitted above carries the active set for old readers;
        // old saves (hasEnvSets false) migrate fitted into all
        // three sets on load. Additive, no version bump.
        public bool hasEnvSets;
        public List<string> fittedSpace = new List<string>();
        public List<string> fittedGround = new List<string>();
        public List<string> fittedUnderwater = new List<string>();
        // Build #460: Sky set (additive; absent = empty,
        // sky gear migrates out of fittedGround on load).
        public List<string> fittedSky = new List<string>();
    }

    /// <summary>Build #444 (Jesse): one Equip Preset — a saved
    /// favorite ship configuration: fitted weapons + equipment
    /// in ALL Space/Ground/Underwater sets (the loadout save
    /// shapes above, reused) plus the cargo manifest in the
    /// hold when it was saved. vehicleKey / vehicleName record
    /// the vehicle it was saved from; a preset can load onto
    /// any vehicle (slot caps + ownership then apply).
    /// Additive — old saves have no equipPresets entry.</summary>
    [Serializable]
    public class EquipPresetSave
    {
        public string name;
        public string vehicleKey;
        public string vehicleName;
        public WeaponLoadoutSave weapons = new WeaponLoadoutSave();
        public EquipmentLoadoutSave equipment =
            new EquipmentLoadoutSave();
        public List<CargoEntry> cargo = new List<CargoEntry>();
    }

    /// <summary>
    /// Saved ship paint for one vehicle (2026-12-01, garage repaint).
    /// vehicleKey is a built-in's VehicleId name ("SCVulture") or
    /// "mod:&lt;mod id&gt;" for a mod vehicle. mode 0 is the SC
    /// three-region paint (r0/g0/b0 = main hull, r1/g1/b1 = accent,
    /// r2/g2/b2 = secondary panels — all 0..1); mode 1 is the
    /// hue-shift repaint (hueR/hueG/hueB = target colour, strength
    /// 0..1). A key with no entry means "default paint". Same
    /// List pattern as WeaponLoadoutSave / EquipmentLoadoutSave.
    /// </summary>
    [Serializable]
    public class PaintSave
    {
        public string vehicleKey;
        public int mode;
        public float r0;
        public float g0;
        public float b0;
        public float r1;
        public float g1;
        public float b1;
        public float r2;
        public float g2;
        public float b2;
        public float hueR;
        public float hueG;
        public float hueB;
        public float strength;

        /// <summary>Deep copy (all fields are values / strings). The
        /// paint slots store copies, so tweaking the active paint
        /// never mutates a saved slot, and loading a slot never
        /// aliases it.</summary>
        public PaintSave Clone()
        {
            PaintSave copy = new PaintSave();
            copy.vehicleKey = vehicleKey;
            copy.mode = mode;
            copy.r0 = r0;
            copy.g0 = g0;
            copy.b0 = b0;
            copy.r1 = r1;
            copy.g1 = g1;
            copy.b1 = b1;
            copy.r2 = r2;
            copy.g2 = g2;
            copy.b2 = b2;
            copy.hueR = hueR;
            copy.hueG = hueG;
            copy.hueB = hueB;
            copy.strength = strength;
            return copy;
        }
    }

    /// <summary>
    /// One saved paint slot for one vehicle (2026-12-01, Jesse: 10
    /// paint save slots per ship). slot is 0..9 (shown as 1..10).
    /// paint is a full paint job: SC three-region colours (mode 0)
    /// or target colour + strength (mode 1).
    /// </summary>
    [Serializable]
    public class PaintSlotSave
    {
        public string vehicleKey;
        public int slot;
        public PaintSave paint;
    }

    /// <summary>
    /// One hired lounge wingman (2026-12-08, build #261 — hangar
    /// lounges, Jesse). GoF2 rule: a hired wingman flies with the
    /// player for 10 minutes of active flight time, keeps their
    /// name/race through docking, saving and loading, and leaves
    /// when the time runs out. remainingSeconds counts down only
    /// while flying (the countdown itself is build #262's wingman
    /// system; #261 records the hire and the remaining time).
    /// voiceRace is the LoungeAgents.LoungeVoiceRace int, so the
    /// wingman's greeting voice survives save/load.
    ///
    /// Build #262 SUPERSEDES this for lounge hires: the lounge now
    /// hires through WingmanStore (permanent ownership, no 10-minute
    /// timer — the timer is a GoF2 rule, not adopted), recorded as
    /// WingmanSaveData in SaveData.ownedWingmen. This type stays so
    /// old saves still deserialise.
    /// </summary>
    [Serializable]
    public class LoungeWingmanSave
    {
        public string name;
        public int voiceRace;
        public float remainingSeconds;
    }

    /// <summary>
    /// One owned wingman (2026-12-08, build #262 — wingmen store in
    /// the hangars, Jesse: purchase 3–100 wingmen, any race and/or
    /// ships). Race + ship are the player's picks (design §3);
    /// name is auto-generated per race at purchase (GoF2 wingmen
    /// have names — survivors keep names through save/load); alive
    /// tracks whether the wingman is currently live (false =
    /// destroyed, awaiting respawn for the fee, design §4.6).
    /// Owned by WingmanStore; persisted via the GameManager save
    /// hooks (same pattern as LoungeAgents).
    /// </summary>
    [Serializable]
    public class WingmanSaveData
    {
        public SpeciesId race;
        public VehicleId shipId;
        public string name;
        public bool alive = true;
    }

    /// <summary>
    /// Per-hangar lounge state (2026-12-08, build #261). The agent
    /// roster is deterministic from the TownId (no save needed),
    /// but the offers re-roll: offerSeed changes when the player
    /// docks at a different hangar, and the special-ship offer
    /// (which of the six Kaamo specials is on sale, and its fixed
    /// price) is recorded here so it survives save/load. One entry
    /// per hangar the player has visited the lounge in.
    /// </summary>
    [Serializable]
    public class LoungeHangarSave
    {
        public int town;
        public int offerSeed;
        public int specialShipId;
        public int specialShipPrice;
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
        // Build #407 / v399 (floating-origin relayout):
        // playerPosition is the LOGICAL position (world offset +
        // local) in every save, old and new — old builds read new
        // saves, new builds migrate old saves by subtracting the
        // saved world's logical offset. playerLocalPosition is
        // the same spot relative to currentWorld's centre;
        // hasLocalPosition distinguishes a new save from an old
        // one (JsonUtility leaves both at defaults in old saves).
        // Additive, save version NOT bumped, nothing wiped.
        public Vector3 playerLocalPosition;
        public bool hasLocalPosition;
        public float playerRotationY;
        // 2026-12-03 (build #68 — Jesse: fly in the mines): whether
        // the player was flying when the save was made. Read only by
        // the mine save restore (a save made flying underground
        // restores flying, at the saved altitude clamped to the fly
        // band); every other load path restores grounded, as before.
        // Additive — old saves have no field, JsonUtility leaves it
        // false, so old saves load grounded, as before. Save version
        // is NOT bumped.
        public bool isFlying;
        // 2026-12-07 (build #251 — Jesse: space dock above the land
        // that is already there): whether the player was in space
        // when the save was made. Read first by
        // JumpGateSystem.OnApplySaveData's space restore — after the
        // move the space boxes sit INSIDE the ground x-ranges, so
        // the position heuristic (saved x > 4000 / 26000 / 46000)
        // can no longer tell a space save from a ground save. Set
        // on save by JumpGateSystem's OnBuildSaveData hook, from
        // JumpGateSystem.IsInSpace. Additive — old saves have no
        // field, JsonUtility leaves it false, so old saves load via
        // the position heuristic, as before. Save version is NOT
        // bumped.
        public bool isInSpace;
        // 2026-12-24 (build #515, Jesse: docked at the Water
        // Station, leaving stuck him in the mine): whether the
        // player was in the underground mine when the save was
        // made, plus whether that state was recorded at all.
        // The mine restore used to guess from depth alone
        // (Terran + y <= -100), which misread every Terran
        // water/deep station dock (Water Station pad y -1000)
        // as a mine save: the load set IsUnderground, the
        // docked restore re-parked the vehicle on the water
        // pad, and LEAVE then routed it through mine
        // grounding/clamps. Set on save by MineGateway's
        // OnBuildSaveData hook. Additive — old saves have
        // neither field, so hasUndergroundMineState reads
        // false and the load falls back to the strict legacy
        // heuristic in MineGateway.OnApplySaveData (mine
        // floor band + underground area + not an underwater
        // dock). Save version is NOT bumped.
        public bool isUndergroundMine;
        public bool hasUndergroundMineState;
        // 2026-12-03 (build #71 — Jesse: a save made from within
        // a hangar must load docked at that hangar): whether the
        // player was docked in a hangar when the save was made,
        // and which garage (GarageUI.CurrentGarageTown — the
        // authoritative hangar, since GameManager.CurrentTown
        // never holds a station town). Read only by
        // GameManager.ApplySaveData's docked restore, which parks
        // the vehicle at the saved spot and opens the garage at
        // this town. Additive — old saves have no fields,
        // JsonUtility leaves dockedInHangar false, so old saves
        // load exactly as before. Save version is NOT bumped.
        public bool dockedInHangar;
        public TownId dockedGarageTown;
        public TownId currentTown;
        // 2026-12-02 (Jesse: galaxy map, build 16 world layer):
        // the homeworld this save belongs to (Terran / Vossk).
        // Additive — old saves have no field, JsonUtility leaves
        // it at the default 0 = Terran, so old saves load as
        // Terran. Save version is NOT bumped. This field is the
        // source of truth on load: it replaces the position
        // heuristics (saved x > 4000 = space, saved y <= -100 =
        // mine), which misread a Vossk world — a Vossk ground save
        // at x ~20000 would read as a space save, and a Vossk mine
        // save would restore into the Terran mine. The heuristics
        // stay only as the fallback for saves whose world is
        // Terran (which includes every old save).
        public WorldId currentWorld;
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
        // Build #416 (Jesse): docked locations of owned mod
        // vehicles (additive; old saves load empty).
        public List<ModDockedLocation> modDockedLocations =
            new List<ModDockedLocation>();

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

        // Equip Presets (build #444, Jesse): saved favorite
        // ship configurations — weapons, equipment and cargo
        // manifest per preset (see EquipPresetSave). Old saves
        // have no entry; EquipPresetStore reads that as no
        // presets. Additive, save version not bumped.
        public List<EquipPresetSave> equipPresets =
            new List<EquipPresetSave>();

        // Garage repaint (2026-12-01): the saved paint per vehicle
        // (see PaintSave). Old saves have no entry — JsonUtility
        // leaves the field null, and VehiclePaintStore treats that
        // as "default paint everywhere". Save version is NOT bumped:
        // this field is additive and old saves load.
        public List<PaintSave> vehiclePaints = new List<PaintSave>();

        // Garage repaint slots (2026-12-01, Jesse: 10 paint save
        // slots per ship — see PaintSlotSave). Old saves have no
        // entry; VehiclePaintStore migrates a single saved paint
        // into slot 1 on load. Additive, no version bump.
        public List<PaintSlotSave> vehiclePaintSlots = new List<PaintSlotSave>();

        // Hangar lounges (2026-12-08, build #261, Jesse: lounges in
        // every hangar). Hired wingmen (LoungeWingmanSave) persist
        // through save/load per the GoF2 rule; per-hangar lounge
        // state (LoungeHangarSave) records each visited hangar's
        // offer seed + current special-ship offer. The agent roster
        // itself is deterministic from the TownId and is NOT saved.
        // Additive — old saves have no entries, JsonUtility leaves
        // the fields as the initializers (empty lists), which the
        // lounge reads as "no wingman hired, no hangar visited".
        // Save version is NOT bumped.
        public List<LoungeWingmanSave> loungeWingmen = new List<LoungeWingmanSave>();
        public List<LoungeHangarSave> loungeHangars = new List<LoungeHangarSave>();

        // Wingmen store (2026-12-08, build #262, Jesse: purchase
        // 3–100 wingmen in the hangars, any race and/or ships).
        // One entry per owned wingman (see WingmanSaveData); the
        // roster is per-save, not per-world, and wingmen are NOT
        // vehicles in ownedVehicles. Owned by WingmanStore, which
        // copies its in-memory roster into this field via the
        // GameManager save hooks. Additive — old saves have no
        // entry, JsonUtility leaves the field as the initializer
        // (empty list = no wingmen owned). Save version is NOT
        // bumped.
        public List<WingmanSaveData> ownedWingmen = new List<WingmanSaveData>();

        // Kaamo Club personal station (2026-12-09, build #308,
        // Jesse: five pirate outposts around the Kaamo Club in
        // space; destroying them all plus their pirates awards
        // the Kaamo Club as the player's own station, GoF2-style).
        // kaamoClubOwned: the award flag. kaamoOutpostsDestroyed:
        // indices (0-4) of the outposts already destroyed, so a
        // destroyed outpost never respawns after a load. The four
        // kaamoStored* lists are the Kaamo Club storage (see
        // KaamoClubStorage): equipment / weapon catalogue ids,
        // stored ships (full VehicleSaveData, upgrades kept) and
        // stored commodities. Written and read by KaamoPirateOutposts
        // and KaamoClubStorage via GameManager's save events.
        // Additive — old saves have no entries, JsonUtility leaves
        // the fields as the initializers (not owned, nothing
        // destroyed, nothing stored). Save version is NOT bumped.
        public bool kaamoClubOwned;
        // Build #416: Void Boss defeated / gate built
        // (additive; old saves default false/0).
        public bool voidBossDefeated;
        public bool voidBossGateBuilt;
        public int voidBossGateWorld;
        // Build #362: club has ever been owned (award or hangar
        // toggle). Keeps storage access when toggled back to
        // pirates-present. Additive; old saves load false and an
        // owned club / stored items still grant access.
        public bool kaamoClubEverOwned;
        public List<int> kaamoOutpostsDestroyed = new List<int>();
        public List<string> kaamoStoredEquipment = new List<string>();
        public List<string> kaamoStoredWeapons = new List<string>();
        public List<VehicleSaveData> kaamoStoredVehicles = new List<VehicleSaveData>();
        public List<CargoEntry> kaamoStoredCommodities = new List<CargoEntry>();
        // Build #349: mod ships sold at the owned Kaamo Club move
        // to storage by mod id (take-back is free, like all storage).
        public List<string> kaamoStoredModVehicles = new List<string>();
        // Build #417 (Jesse): per-town station storage for every
        // station/garage except the Kaamo Club (legacy lists
        // above). Additive, save version not bumped.
        public List<StationStorageSaveData> stationStorage =
            new List<StationStorageSaveData>();
        // Build #417 (Jesse): mod vehicle upgrade levels.
        public List<ModUpgradeSave> modUpgrades =
            new List<ModUpgradeSave>();

        // Galaxy Map visited worlds (build #414, Jesse
        // 2026-12-18): (int)WorldId of every world the player
        // has been to in this save, so the Galaxy Map can mark
        // visited planets/systems. Written/read by GameManager.
        // Additive — old saves have no entry, JsonUtility leaves
        // the empty list, and only the save's current world is
        // marked on load. Save version is NOT bumped.
        public List<int> visitedWorlds = new List<int>();

        // Build #471 (Jesse): tractor-recovered weapon /
        // equipment copies occupying cargo at 1 t each
        // (v581; see LootedCargoEntry). Written/read by
        // EconomyManager via the save events. Additive — old
        // saves have no entry and load with none, so gear
        // recovered before #471 stays weightless. Save
        // version is NOT bumped.
        public List<LootedCargoEntry> lootedCargo =
            new List<LootedCargoEntry>();
    }
}
