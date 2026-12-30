// Groundfire — GameManager (DESIGN.md §10). Core singleton every worker uses.
// Owns credits, reputation, owned vehicles, the player vehicle, and save/load.
//
// Cross-worker notes:
// - Save/Load delegate to SaveSystem (W3, static) exactly as §10 specifies.
// - Cargo is gathered on save through EconomyManager (W3, §10 API).
// - Missions/story are saved/restored directly through the §10-adjacent
//   methods W4 provided for this: MissionManager.GetSaveData() /
//   RestoreFromSave(...) and StoryManager.SetStoryStepForLoad(int).
//   (The OnBuildSaveData / OnApplySaveData events remain for anything else;
//   EconomyManager already subscribes to OnApplySaveData for cargo.)
// - MobileControls visibility is set on start per §13.
// - Fuel: restored on load/respawn through VehicleController.SetFuel (W2),
//   which clamps to the 100 capacity. GameManager.Fuel reads the live
//   vehicle, falling back to the saved value while no vehicle exists.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Groundfire
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // DESIGN.md does not state a starting credit amount; 500 is a W1
        // choice (see DEVIATIONS.md). Reputation starts at 10 per §4.
        // 2026-11-29: long, not int — the balance must hold 10,000,000,000
        // (int32 max is 2,147,483,647; 10B overflowed to -1 / 0). Value 500
        // unchanged; only the type moved.
        public const long StartingCredits = 500;
        public const int StartingReputation = 10;
        public const float StartingFuel = 100f;
        // RespawnFuel (50f) was here until 2026-11-29: fuel never
        // runs out now, so a respawn restores a FULL tank
        // (VehicleController.FuelCapacity) instead of half a tank.
        public const int RespawnFee = 100;

        [SerializeField] private long credits = StartingCredits;
        [SerializeField] private int reputation = StartingReputation;

        public long Credits
        {
            get { return credits; }
            private set { credits = Math.Max(0L, value); }
        }

        public int Reputation
        {
            get { return reputation; }
            private set { reputation = Mathf.Clamp(value, 0, 100); }
        }

        public VehicleId CurrentVehicle { get; private set; }
        public List<VehicleSaveData> OwnedVehicles { get; private set; }
        public VehicleController PlayerVehicle { get; private set; }
        public TownId CurrentTown { get; private set; }
        // 2026-12-02 (Jesse: galaxy map, build 16 world layer):
        // the homeworld the player is currently in. Static, same
        // shape as JumpGateSystem.IsInSpace / MineGateway.IsUnderground
        // — read from everywhere without an instance. Default Terran (enum 0).
        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // a full property, not an auto-property: changing worlds
        // applies the new world's theme (sky / fog / ambient /
        // sun + the day/night cycle's keyframe set) in the same
        // assignment, so map travel, the gate jump, respawn and
        // save load all switch the theme the same way. Setting
        // the same world again is a no-op.
        private static WorldId currentWorld = WorldId.Terran;

        // Build #414 (Jesse 2026-12-18): visited worlds for the
        // Galaxy Map — every world this save has been to, marked
        // in the CurrentWorld setter below (every travel funnel
        // assigns CurrentWorld, so gate / Khador / Galaxy Map /
        // approach / load / respawn arrivals all record).
        // Per-save: BuildSaveData writes it, ApplySaveData
        // replaces it, StartNewGame resets it to the start.
        private static readonly HashSet<int> visitedWorldIds =
            new HashSet<int>();

        public static bool HasVisited(WorldId world)
        {
            return visitedWorldIds.Contains((int)world);
        }

        public static WorldId CurrentWorld
        {
            get { return currentWorld; }
            set
            {
                // Mark before the no-op return: arriving where
                // you already are (new-game start, load into the
                // same world) still counts as visited.
                visitedWorldIds.Add((int)value);
                if (currentWorld == value)
                {
                    return;
                }
                currentWorld = value;
                // Build #407 / v399: float the scene origin to the
                // new world before anything reads a position in it
                // (theme, lists, clamps, markers all read
                // CurrentWorld). Every travel funnel assigns
                // CurrentWorld, so this one hook covers gate,
                // Khador, Galaxy Map, load, respawn and new game.
                WorldOrigin.ShiftTo(value);
                WorldTheme.ApplyWorldTheme(value);
            }
        }
        public float PlaytimeSeconds { get; private set; }

        // 2026-12-13 (build #383 / v375): the #382
        // dual-identity flag is REMOVED — Earth is
        // its own WorldId (27) and Terran is Eden Prime only,
        // so YOU ARE HERE is a plain CurrentWorld match. The
        // old PlayerPrefs key is simply never read again; old
        // saves load as Terran/Eden Prime exactly as before
        // (additive enum append, no migration).

        // Fuel of the live vehicle; the saved value while no vehicle exists.
        public float Fuel
        {
            get { return PlayerVehicle != null ? PlayerVehicle.Fuel : savedFuel; }
        }

        // Hook points for W3/W4: fill/apply the SaveData parts GameManager
        // does not own (cargo is read via EconomyManager here; missions and
        // story progress are filled/applied by their owners via these events).
        public static event Action<SaveData> OnBuildSaveData;
        public static event Action<SaveData> OnApplySaveData;

        private float savedFuel = StartingFuel;
        // 2026-12-03 (build #71 — Jesse: a save made from within
        // a hangar must load docked at that hangar): a docked load
        // in progress. ApplySaveData sets these when the save was
        // made docked; the restore coroutine clears them once the
        // garage opens — the garage opens a couple of frames after
        // the spawn, after the space / underground restores settle.
        // BuildSaveData reads them so a save written in that window
        // — the SeedAutosave right after a slot load — still records
        // the dock, and the next autosave load restores docked too.
        // Build #523 (Jesse): crash-save timer — seconds of
        // gameplay since the last crash-save overwrite.
        private float crashSaveTimer;
        private bool restoringDockedHangar;
        private TownId restoringDockedTown;
        private bool started;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureEventSystem();
            // Mods: scan once at startup so the Mods folder exists and
            // any installed mod vehicles are known before first use.
            ModManager.Scan();
            // 2026-12-18 (build #412, Jesse): the starter is the
            // Cloud Cutter, his Spectre flying-car design, owned
            // from the start. New-game default only — loaded
            // saves keep whatever vehicle they own
            // (ApplySaveData untouched).
            CurrentVehicle = VehicleId.CloudCutter;
            CurrentTown = TownId.Dusthaven;
            CurrentWorld = WorldId.Terran;
            OwnedVehicles = new List<VehicleSaveData>();
            OwnedVehicles.Add(new VehicleSaveData { id = VehicleId.CloudCutter, engineLv = 0, armorLv = 0, cargoLv = 0 });
            // 2026-12-25 (Jesse): extra starting vehicle — the 1989 Batmobile,
            // owned free from the start and docked at Dusthaven
            // (the Cloud Cutter stays the current vehicle; switch
            // to it at the Dusthaven hangar).
            OwnedVehicles.Add(new VehicleSaveData { id = VehicleId.Batmobile, engineLv = 0, armorLv = 0, cargoLv = 0, dockedTownPlusOne = (int)TownId.Dusthaven + 1 });
        }

        // UI under the New Input System needs an EventSystem with an
        // InputSystemUIInputModule, or no Button/pointer handler works.
        // The scene carries an "EventSystem" GameObject (W1, MainScene);
        // its two components cannot be referenced from scene YAML without
        // the input-system package script GUIDs, which could not be
        // verified without Unity — so they are attached here in code if
        // missing. This is a no-op when the scene already has them.
        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }
            GameObject go = GameObject.Find("EventSystem");
            if (go == null)
            {
                go = new GameObject("EventSystem");
            }
            if (go.GetComponent<EventSystem>() == null)
            {
                go.AddComponent<EventSystem>();
            }
            if (go.GetComponent<InputSystemUIInputModule>() == null)
            {
                go.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void Start()
        {
            if (started)
            {
                return;
            }
            started = true;
            SpawnPlayerVehicle(WorldData.PlayerSpawn, true);
            // 2026-11-29 jump gate: build the sky gate + space
            // environment (station, planet, return gate). Idempotent;
            // creates its own GameObject when the scene has none.
            JumpGateSystem.Ensure();
            // 2026-12-02 (Jesse): sky ring obstacle course — the
            // 15-ring zigzag at x = 1500, y = 120 (builds its own
            // rings + popup / timer UI; owns its Update poll).
            SkyRingCourse.Ensure();
            // 2026-11-30 mine gateway: desert mine-shaft entrance +
            // underground return gateway. Idempotent; creates its own
            // GameObject when the scene has none.
            MineGateway.Ensure();
            // 2026-12-24 (build #514, Jesse): stunt area and its
            // jump gate removed from the Terran planets - no gate
            // pair is built and the stunt courses are never ensured,
            // so no gate, ring, label, trigger or course exists.
            // StuntGate.Ensure creates only the save-migration hook:
            // a Terran save inside the old stunt area loads back in
            // the Dusthaven desert instead of stranding there.
            StuntGate.Ensure();
            // 2026-12-02 (build #29 — CD2 stunt scoring + controls):
            // the CD2 point system (spins, flips, airtime, drift,
            // gaps, clean landings — combo / multiplier / banking)
            // and the stunt HUD. Idempotent; creates its own
            // GameObject when the scene has none. Scores everywhere
            // the player drives; gaps live in the stunt area.
            StuntScoring.Ensure();
            // 2026-11-30 underground mine world: tunnel grid, rock,
            // lights, railway, minerals. Idempotent; creates its own
            // GameObject when the scene has none.
            UndergroundMine.Ensure();
            // 2026-11-30 mine stations: the three underground garages
            // (Mine Central / West Drift / East Drift) on the tunnel
            // junctions. Idempotent; creates its own GameObject when
            // the scene has none. After the gateway — the stations
            // sit under it and share its contract.
            MineStations.Ensure();
            // W6 integration fix: nobody called this — without it no
            // raiders ever spawn, so bounty missions (story steps 2 and
            // 5 included) can never complete. Idempotent (SpawnInitial
            // ignores repeat calls), so New Game / Load are safe.
            if (RaiderSpawner.Instance != null)
            {
                RaiderSpawner.Instance.SpawnInitial();
            }
            // 2026-11-29 NPCs: neutral traffic (4 ground + 4 air, random
            // garage vehicles) + the police response squad. Ensure
            // creates the spawner GameObject when the scene has none
            // (the scene ships without one); idempotent SpawnInitial
            // ignores repeat calls, so New Game / Load are safe.
            NpcSpawner.Ensure();
            if (NpcSpawner.Instance != null)
            {
                try
                {
                    NpcSpawner.Instance.SpawnInitial();
                }
                catch (Exception e)
                {
                    // 2026-11-29: a spawn failure must never abort
                    // Start — the MobileControls visibility below
                    // still has to run.
                    Debug.LogWarning("[GameManager] NpcSpawner.SpawnInitial failed: " + e.Message);
                }
            }
            // 2026-12-02 (build #46, Jesse — target practice
            // range): three stationary practice NPCs per homeworld
            // (Terran here; Vossk via TargetRange.EnsureVossk in
            // the Vossk build). Idempotent; the range spawns its
            // targets on first Update and respawns each one a few
            // seconds after it is destroyed.
            TargetRange.Ensure();
            // Build #422 (Jesse): random Void incursions on every
            // planet — wormhole, announcement, hostile Void ships
            // attacking the ground. Owns its Update poll.
            VoidIncursion.Ensure();
            if (MobileControls.Instance != null)
            {
                MobileControls.Instance.SetVisible(InputProvider.UsingTouch);
            }
        }

        private void Update()
        {
            PlaytimeSeconds += Time.deltaTime;
            UpdateCrashSaveTimer();
            if (PlayerVehicle == null)
            {
                return;
            }
            // CurrentTown tracks the nearest town while the player is near one;
            // otherwise it keeps the last garage town (set on garage entry).
            TownId nearest = WorldData.NearestTown(PlayerVehicle.transform.position);
            Vector3 townPos = WorldData.TownPos(nearest);
            float dx = PlayerVehicle.transform.position.x - townPos.x;
            float dz = PlayerVehicle.transform.position.z - townPos.z;
            if (dx * dx + dz * dz < 200f * 200f)
            {
                CurrentTown = nearest;
            }
        }

        /// <summary>
        /// Build #523 / v515 (Jesse): every 60 seconds of gameplay
        /// the full current state overwrites the CRASH SAVE slot
        /// (below the autosave on the load screen), so a crash or
        /// lag-kill loses at most a minute. Gameplay only: never
        /// on the main menu (its world is the default backdrop,
        /// not the player's game), never behind the loading
        /// screen, and Time.deltaTime is 0 while paused, so the
        /// pause menu cannot trigger a write either. A destroyed
        /// vehicle is skipped — the crash save keeps the last
        /// living state instead of the wreck. Silent: no toast
        /// every minute. The timer restarts on load/new game, so
        /// the first write is a full minute into the new state.
        /// </summary>
        private void UpdateCrashSaveTimer()
        {
            if (PlayerVehicle == null
                || (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
                || (LoadingScreen.IsCreated && LoadingScreen.Instance.IsShowing))
            {
                return;
            }
            crashSaveTimer += Time.deltaTime;
            if (crashSaveTimer < 60f)
            {
                return;
            }
            crashSaveTimer = 0f;
            VehicleHealth health =
                PlayerVehicle.GetComponent<VehicleHealth>();
            if (health != null && health.Destroyed)
            {
                return;
            }
            try
            {
                SaveSystem.SaveCrashSave(BuildSaveData());
            }
            catch (Exception e)
            {
                // A failed crash save must never break gameplay;
                // the previous crash save stays whole.
                Debug.LogWarning("[GameManager] Crash save failed: "
                    + e.Message);
            }
        }

        public void AddCredits(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            Credits += amount;
            // v6: credits chime (mission rewards, raider kills, sales —
            // every credit gain; AudioManager rate-limits it).
            AudioManager.PlayChime();
        }

        public bool SpendCredits(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }
            if (amount > credits)
            {
                return false;
            }
            Credits -= amount;
            return true;
        }

        // Additive helper for W4 (mission/story rewards). Not in §10.
        public void AddReputation(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            Reputation += amount;
        }

        /// <summary>
        /// Effective stats of the vehicle the player is currently
        /// driving, upgrades baked in: the selected mod vehicle's
        /// stats when a mod is selected, otherwise the built-in
        /// current vehicle's data with its owned upgrades.
        /// Used by the garage (repair/upgrades) and the economy
        /// (cargo capacity) so mod vehicles report real numbers.
        /// </summary>
        public VehicleData EffectiveVehicleData()
        {
            ModVehicleDef modDef = ModManager.SelectedDef;
            if (modDef != null)
            {
                return modDef.ToVehicleData().WithModUpgrades(modDef.Id)
                    .WithEquipment(EquipmentLoadoutStore.KeyForCurrentVehicle());
            }
            return VehicleData.Get(CurrentVehicle).WithUpgrades(OwnedEntryFor(CurrentVehicle))
                .WithEquipment(EquipmentLoadoutStore.KeyForCurrentVehicle());
        }

        public void SetCurrentVehicle(VehicleId vehicleId)
        {
            bool owned = false;
            foreach (VehicleSaveData entry in OwnedVehicles)
            {
                if (entry.id == vehicleId)
                {
                    owned = true;
                    break;
                }
            }
            if (!owned)
            {
                Debug.LogWarning("[GameManager] SetCurrentVehicle: vehicle not owned: " + vehicleId);
                return;
            }
            // 2026-12-02 (Jesse, build #25): auto-equip on vehicle
            // switch — the last vehicle's loadout first, then the
            // highest-tier owned items into the slots left. The old
            // key is read BEFORE the switch: clearing the mod
            // selection changes what "current" means. Same-vehicle
            // re-applies (e.g. paint reset) skip it — that is not
            // a switch. Runs BEFORE the respawn, so the new vehicle
            // is built with the fitted stats.
            string oldKey = EquipmentLoadoutStore.KeyForCurrentVehicle();
            string newKey = EquipmentLoadoutStore.KeyFor(vehicleId);
            // Switching to a built-in clears any mod selection: the
            // player drives exactly one vehicle at a time.
            ModManager.ClearSelection();
            CurrentVehicle = vehicleId;
            EquipmentLoadoutStore.AutoEquipOnSwitch(oldKey, newKey);
            // 2026-12-05 (Jesse, build #127): weapons follow the
            // player the same way equipment does — see
            // WeaponLoadoutStore.AutoEquipOnSwitch.
            WeaponLoadoutStore.AutoEquipOnSwitch(oldKey, newKey);
            Vector3 pos = PlayerVehicle != null ? PlayerVehicle.transform.position : WorldData.PlayerSpawn;
            float yaw = PlayerVehicle != null ? PlayerVehicle.transform.eulerAngles.y : 0f;
            SpawnPlayerVehicle(pos, false, yaw);
            PersistModSelection();
        }

        /// <summary>
        /// Equips a mod vehicle (2026-11-28): the mod must already be
        /// owned (ModManager.MarkOwned). Clears nothing else — the
        /// built-in CurrentVehicle is kept as the fallback if the mod
        /// folder later disappears.
        /// </summary>
        public void SetCurrentModVehicle(string modId)
        {
            ModVehicleDef def = ModManager.FindDef(modId);
            if (def == null)
            {
                Debug.LogWarning("[GameManager] SetCurrentModVehicle: unknown mod: " + modId);
                return;
            }
            if (!ModManager.IsOwned(modId))
            {
                Debug.LogWarning("[GameManager] SetCurrentModVehicle: mod not owned: " + modId);
                return;
            }
            // 2026-12-02 (Jesse, build #25): auto-equip on vehicle
            // switch — see SetCurrentVehicle. The old key is read
            // BEFORE the selection changes; same-mod re-applies
            // (e.g. paint reset) skip it. Runs BEFORE the respawn,
            // so the new vehicle is built with the fitted stats.
            string oldKey = EquipmentLoadoutStore.KeyForCurrentVehicle();
            string newKey = EquipmentLoadoutStore.KeyForMod(modId);
            ModManager.SelectMod(modId);
            EquipmentLoadoutStore.AutoEquipOnSwitch(oldKey, newKey);
            // 2026-12-05 (Jesse, build #127): weapons follow the
            // player the same way equipment does — see
            // WeaponLoadoutStore.AutoEquipOnSwitch.
            WeaponLoadoutStore.AutoEquipOnSwitch(oldKey, newKey);
            Vector3 pos = PlayerVehicle != null ? PlayerVehicle.transform.position : WorldData.PlayerSpawn;
            float yaw = PlayerVehicle != null ? PlayerVehicle.transform.eulerAngles.y : 0f;
            SpawnPlayerVehicle(pos, false, yaw);
            // Persist AFTER the spawn: if the mod failed to build,
            // SpawnPlayerVehicle already ClearSelection()d, so the
            // save records "no mod" instead of a broken selection.
            PersistModSelection();
        }

        /// <summary>
        /// Build #447 (Jesse 2026-12-21): "When making any changes
        /// in the hangar the game is immediately saving over the
        /// current save slot, this should not happen." The four
        /// Persist* helpers below used to patch fields straight
        /// into the ACTIVE SLOT file on every hangar change, so
        /// the manual slot was rewritten before any SAVE press.
        /// They now patch the dedicated AUTOSAVE file instead —
        /// the file CONTINUE loads and every dock already
        /// overwrites — and never touch slots 1-15. Manual SAVE
        /// (hangar slot picker / pause SAVE) is the only way a
        /// hangar change reaches a slot; the change still
        /// survives CONTINUE through the autosave, as before.
        /// Returns null when there is no autosave yet (fresh
        /// profile — the next full save/autosave carries the
        /// live state) or when the autosave on disk was written
        /// from a different slot than this session (the next
        /// dock's full AutosaveGame rewrites it wholesale).
        /// </summary>
        private SaveData PeekAutosaveForHangarPatch()
        {
            int sourceSlot = SaveSystem.AutosaveSourceSlot;
            if (sourceSlot >= 1 && sourceSlot != ActiveSlot)
            {
                return null;
            }
            return SaveSystem.PeekAutosave();
        }

        /// <summary>
        /// Writes just the mod selection/ownership into the
        /// AUTOSAVE file, touching no other field (2026-11-29
        /// bug: a mod equipped on the main menu was lost on
        /// CONTINUE; build #447: autosave, never the slot).
        ///
        /// Root cause: equipping only changed live memory.
        /// CONTINUE loads the autosave — written before the mod
        /// was owned, so selectedModVehicle is empty and
        /// ownedModVehicles is [] — and ApplySaveData's
        /// RestoreFromSave replaces the live selection/ownership
        /// with the save's (stale) values, then
        /// SpawnPlayerVehicle builds the Batmobile. Patching the
        /// two mod fields into the autosave at equip time makes
        /// it agree with the live choice, so CONTINUE restores
        /// it through the existing (correct) load path. A full
        /// SaveGame would clobber progress if called from the
        /// menu (the live state there is stale/default), so only
        /// the mod fields move.
        /// </summary>
        public void PersistModSelection()
        {
            try
            {
                SaveData data = PeekAutosaveForHangarPatch();
                if (data == null)
                {
                    return;
                }
                data.selectedModVehicle = ModManager.SelectedModId;
                data.ownedModVehicles = new List<string>(ModManager.OwnedModIds);
                SaveSystem.SaveAutosave(data);
            }
            catch (Exception e)
            {
                // An equip must never fail because a file write did.
                Debug.LogWarning("[GameManager] Could not persist mod selection: " + e.Message);
            }
        }

        /// <summary>
        /// Writes just the garage-weapon fields (plus the live
        /// credits balance — a buy/sell moves credits at the
        /// same moment, and a stale balance would refund or
        /// double-charge on CONTINUE) into the AUTOSAVE file,
        /// touching no other field — the same pattern as
        /// PersistModSelection (a buy/fit in the garage must
        /// survive CONTINUE without a full SaveGame, which
        /// would clobber progress if called from the menu).
        /// Called by GarageUI after every weapon
        /// buy/fit/unequip/sell. Build #447 (Jesse): autosave
        /// only — never the current save slot.
        /// </summary>
        public void PersistWeapons()
        {
            try
            {
                SaveData data = PeekAutosaveForHangarPatch();
                if (data == null)
                {
                    return;
                }
                WeaponLoadoutStore.WriteToSave(data);
                // Build #471: the looted-cargo ledger moves
                // with the owned list, or a hangar sell / fit
                // would resurrect released tonnage.
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.WriteLootedToSave(data);
                }
                data.credits = Credits;
                SaveSystem.SaveAutosave(data);
            }
            catch (Exception e)
            {
                // A weapon change must never fail because a file
                // write did.
                Debug.LogWarning("[GameManager] Could not persist weapons: " + e.Message);
            }
        }

        /// <summary>
        /// Writes just the garage-equipment fields (plus the
        /// live credits balance, as PersistWeapons) into the
        /// AUTOSAVE file — the PersistWeapons pattern exactly.
        /// Called by GarageUI after every equipment
        /// buy/fit/unequip/sell. Build #447 (Jesse): autosave
        /// only — never the current save slot.
        /// </summary>
        public void PersistEquipment()
        {
            try
            {
                SaveData data = PeekAutosaveForHangarPatch();
                if (data == null)
                {
                    return;
                }
                EquipmentLoadoutStore.WriteToSave(data);
                // Build #471: as PersistWeapons.
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.WriteLootedToSave(data);
                }
                data.credits = Credits;
                SaveSystem.SaveAutosave(data);
            }
            catch (Exception e)
            {
                // An equipment change must never fail because a file
                // write did.
                Debug.LogWarning("[GameManager] Could not persist equipment: " + e.Message);
            }
        }

        /// <summary>
        /// Build #444 (Jesse): writes the Equip Presets into the
        /// AUTOSAVE file — plus the weapon / equipment loadouts,
        /// the cargo hold, this station's storage and the live
        /// credits balance, because a preset LOAD changes all
        /// of them at once (fitted gear, cargo swapped through
        /// storage). Same patch-the-autosave pattern as
        /// PersistWeapons; no other field is touched. Called by
        /// GarageUI after a preset save / load / update /
        /// delete. Build #447 (Jesse): autosave only — never
        /// the current save slot.
        /// </summary>
        public void PersistEquipPresets()
        {
            try
            {
                SaveData data = PeekAutosaveForHangarPatch();
                if (data == null)
                {
                    return;
                }
                EquipPresetStore.WriteToSave(data);
                WeaponLoadoutStore.WriteToSave(data);
                EquipmentLoadoutStore.WriteToSave(data);
                if (EconomyManager.Instance != null)
                {
                    data.cargo =
                        EconomyManager.Instance.GetCargoForSave();
                    // Build #471: ledger with the cargo.
                    EconomyManager.Instance.WriteLootedToSave(data);
                }
                KaamoClubStorage.WriteToSave(data);
                data.credits = Credits;
                SaveSystem.SaveAutosave(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning(
                    "[GameManager] Could not persist equip "
                    + "presets: " + e.Message);
            }
        }

        // Additive helper for W4 MainMenuUI (New Game). Not in §10.
        public void StartNewGame()
        {
            Credits = StartingCredits;
            Reputation = StartingReputation;
            PlaytimeSeconds = 0f;
            savedFuel = StartingFuel;
            // Build #412 (Jesse): new game starts in the Cloud
            // Cutter. Existing saves are never rewritten by
            // this — only StartNewGame/Awake.
            CurrentVehicle = VehicleId.CloudCutter;
            CurrentTown = TownId.Dusthaven;
            CurrentWorld = WorldId.Terran;
            OwnedVehicles = new List<VehicleSaveData>();
            OwnedVehicles.Add(new VehicleSaveData { id = VehicleId.CloudCutter, engineLv = 0, armorLv = 0, cargoLv = 0 });
            // 2026-12-25 (Jesse): extra starting vehicle — the 1989 Batmobile,
            // owned free from the start and docked at Dusthaven
            // (the Cloud Cutter stays the current vehicle; switch
            // to it at the Dusthaven hangar).
            OwnedVehicles.Add(new VehicleSaveData { id = VehicleId.Batmobile, engineLv = 0, armorLv = 0, cargoLv = 0, dockedTownPlusOne = (int)TownId.Dusthaven + 1 });
            // New Game also resets mod ownership/selection (same rule
            // as built-in vehicles above: only the Cloud Cutter is kept).
            ModManager.ClearSelection();
            ModManager.OwnedModIds.Clear();
            ModManager.RestoreDockedLocations(null);
            // Garage weapons: only the starter's default survives
            // (the Cloud Cutter's free Hammerhead D1 turret,
            // re-created on first access — see WeaponLoadoutStore).
            WeaponLoadoutStore.ResetForNewGame();
            // Garage equipment: nothing owned, nothing fitted on a
            // new game (see EquipmentLoadoutStore).
            EquipmentLoadoutStore.ResetForNewGame();
            // Equip Presets (build #444): a new game starts with
            // no saved configurations.
            EquipPresetStore.ResetForNewGame();
            // Garage repaint: no saved paints and no filled slots on
            // a new game (2026-12-01 verification: this call was
            // missing, so a New Game kept the previous game's paints
            // and slots in memory and wrote them into the new save).
            VehiclePaintStore.ResetForNewGame();
            // Wingmen (build #262): no owned wingmen on a new game
            // (same rule — without this, a New Game kept the previous
            // game's roster in memory and wrote it into the new save).
            WingmanStore.ResetForNewGame();
            // Mine flag (mine-flag cleanup, 2026-12-08): a new game
            // spawns at the Terran surface spawn — a flag stuck true
            // in the previous game (mine visit, then New Game) would
            // carry over, same bug class as the 2026-12-01 paint
            // carry-over and the #262 wingman carry-over fixed by
            // the resets above.
            MineGateway.ClearUnderground();
            // Kaamo Club (build #413, Jesse 2026-12-18): a new
            // game starts with the club NOT owned — pirates
            // present, all five outposts standing, storage empty.
            // Without this the previous game's Kaamo statics
            // carried into the new game (and its save).
            KaamoPirateOutposts.ResetForNewGame();
            KaamoClubStorage.ResetForNewGame();
            // Build #471 (Jesse): no looted-cargo tonnage
            // carries into a new game.
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.ResetLootedForNewGame();
            }
            // Build #417 (Jesse): auto turret starts OFF on a
            // new game until the user taps TURRET — a session
            // toggle left on in the previous game must not
            // carry over.
            VehicleTurretSystem.TurretEnabled = false;
            // Build #417 (Jesse): a new game starts neutral
            // with every faction (middle of the bar, 50%).
            // Reset here, not only in StoryManager.PlayIntro,
            // so no new-game path can carry the previous
            // game's standings over; PlayIntro's reset stays
            // and is idempotent. Before SeedAutosave below,
            // so the seeded autosave is neutral too.
            FactionStanding.ResetAll();
            // Build #414: visited worlds reset with the new
            // game — only the Terran start counts (the setter
            // above may have been a no-op from a Terran save,
            // and the previous game's set must not carry over).
            visitedWorldIds.Clear();
            visitedWorldIds.Add((int)WorldId.Terran);
            SpawnPlayerVehicle(WorldData.PlayerSpawn, true);
            // A new game starts at the spawn with no dock yet — seed
            // the autosave here so a death before the first dock
            // still has a return location (see SeedAutosave).
            SeedAutosave();
        }

        public bool SaveGame()
        {
            try
            {
                SaveData data = BuildSaveData();
                return SaveSystem.Save(data);
            }
            catch (Exception e)
            {
                Debug.LogError("[GameManager] Save failed in world "
                    + CurrentWorld + ": " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): save from the hangar slot picker —
        /// Save-As. The picked slot becomes the active slot first,
        /// then SaveGame() writes there, so every later save (pause
        /// SAVE, the next dock's autosave source) follows the new
        /// slot — same rule as LoadGameFromSlot / StartNewGameInSlot.
        /// Writes ONLY that slot: never the autosave file, never
        /// another manual slot. Story completion still calls
        /// AutosaveGame() and is untouched by this.
        /// </summary>
        public bool SaveGameToSlot(int slot)
        {
            // Build #507 (Jesse): write first, and only make
            // the picked slot active once the write is verified
            // — a failed overwrite must not silently move later
            // saves (or the autosave source) to that slot.
            try
            {
                SaveData data = BuildSaveData();
                if (!SaveSystem.SaveToSlot(data, slot))
                {
                    return false;
                }
            }
            catch (Exception e)
            {
                // Includes Kaamo storage/world save subscribers:
                // report failure to the picker instead of the
                // confirm closing with nothing written.
                Debug.LogError("[GameManager] Save to slot " + slot
                    + " failed in world " + CurrentWorld + ": "
                    + e.Message);
                return false;
            }
            SaveSystem.SetActiveSlot(slot);
            return true;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): dock autosave. Writes the full current
        /// state to the dedicated autosave file ONLY — never to slots
        /// 1–15, and never changes the active slot (the player keeps
        /// playing on their own slot). Called by GarageZone when the
        /// player docks at any garage or station. Shows a short toast.
        /// </summary>
        public void AutosaveGame()
        {
            SaveData data = BuildSaveData();
            if (SaveSystem.SaveAutosave(data) && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Autosaved", 2f);
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): writes the current state to the
        /// autosave file WITHOUT the "Autosaved" toast — used when
        /// a game is loaded or started, so there is always a "last
        /// autosave location" for the death path (incl.
        /// self-destruct) to return to, even before the first dock
        /// of the session. The dock autosave (AutosaveGame) still
        /// overwrites it on every later dock.
        /// </summary>
        private void SeedAutosave()
        {
            SaveSystem.SaveAutosave(BuildSaveData());
            // Build #523: a load/new game restarts the crash-save
            // minute, so the crash slot is first overwritten a
            // full 60 seconds into the new state.
            crashSaveTimer = 0f;
        }

        public bool LoadGame()
        {
            if (!SaveSystem.HasSave())
            {
                return false;
            }
            SaveData data = SaveSystem.Load();
            if (data == null)
            {
                return false;
            }
            ApplySaveData(data);
            return true;
        }

        // 2026-11-29 (save slots): the active slot — every save goes
        // to it (SaveSystem.ActiveSlot, persisted in PlayerPrefs).
        public int ActiveSlot
        {
            get { return SaveSystem.ActiveSlot; }
        }

        /// <summary>
        /// Loads a slot and makes it the active slot, so every later
        /// save (story step, pause SAVE) writes to it. Garage entry
        /// does NOT save to the slot any more — it writes the
        /// dedicated autosave file instead (see AutosaveGame).
        /// </summary>
        public bool LoadGameFromSlot(int slot)
        {
            SaveSystem.SetActiveSlot(slot);
            bool loaded = LoadGame();
            if (loaded)
            {
                // Seed the autosave at the loaded position, so a
                // later death (incl. self-destruct) has a "last
                // autosave location" to return to even if the
                // player never docks in this session — e.g. after
                // a reinstall wiped the old autosave file while
                // the slot save was restored from backup.
                SeedAutosave();
            }
            return loaded;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): loads the dock autosave. The active
        /// slot is restored to the slot the autosave was written
        /// from, so later manual saves go back to that slot — the
        /// autosave file itself is never a save target. Returns
        /// false when there is no valid autosave.
        /// </summary>
        public bool LoadGameFromAutosave()
        {
            if (!SaveSystem.HasAutosave())
            {
                return false;
            }
            SaveData data = SaveSystem.PeekAutosave();
            if (data == null)
            {
                return false;
            }
            int sourceSlot = SaveSystem.AutosaveSourceSlot;
            if (sourceSlot >= 1 && sourceSlot <= SaveSystem.SlotCount)
            {
                SaveSystem.SetActiveSlot(sourceSlot);
            }
            ApplySaveData(data);
            crashSaveTimer = 0f;
            return true;
        }

        /// <summary>
        /// Build #523 / v515 (Jesse): loads the crash save (the
        /// 60-second overwrite below the autosave). Same contract
        /// as the autosave load: the active slot is restored to
        /// the slot the crash save was written from, so later
        /// manual saves go back there. False when no valid crash
        /// save exists.
        /// </summary>
        public bool LoadGameFromCrashSave()
        {
            if (!SaveSystem.HasCrashSave())
            {
                return false;
            }
            SaveData data = SaveSystem.PeekCrashSave();
            if (data == null)
            {
                return false;
            }
            int sourceSlot = SaveSystem.CrashSaveSourceSlot;
            if (sourceSlot >= 1 && sourceSlot <= SaveSystem.SlotCount)
            {
                SaveSystem.SetActiveSlot(sourceSlot);
            }
            ApplySaveData(data);
            crashSaveTimer = 0f;
            return true;
        }

        /// <summary>
        /// Starts a fresh game in the given slot and makes it active.
        /// The caller (MainMenuUI) resets missions/story and saves
        /// immediately, so the slot shows occupied right away.
        /// </summary>
        public void StartNewGameInSlot(int slot)
        {
            SaveSystem.SetActiveSlot(slot);
            StartNewGame();
        }

        public SaveData BuildSaveData()
        {
            SaveData data = new SaveData();
            data.version = 1;
            data.credits = credits;
            data.reputation = reputation;
            data.fuel = Fuel;
            data.ownedVehicles = new List<VehicleSaveData>(OwnedVehicles);
            data.currentVehicle = CurrentVehicle;
            data.currentTown = CurrentTown;
            data.currentWorld = CurrentWorld;
            // Build #414: visited worlds, sorted for a stable
            // save file. The current world is always in the set
            // (the setter marks it), so a save never loads with
            // its own world unvisited.
            data.visitedWorlds = new List<int>(visitedWorldIds);
            data.visitedWorlds.Sort();
            data.playtimeSeconds = PlaytimeSeconds;
            // 2026-11-29 (save slots): stamp the save time so the
            // slot-select screen can show when each slot was saved.
            data.lastSavedUtc = DateTime.UtcNow.ToString("o");
            // Mod selection/ownership (null-safe: ModManager lists are
            // never null, but old code paths may not have scanned yet).
            data.selectedModVehicle = ModManager.SelectedModId;
            data.ownedModVehicles = new List<string>(ModManager.OwnedModIds);
            data.modDockedLocations = ModManager.ExportDockedLocations();
            // Garage weapons: owned ids + per-vehicle fitted loadouts.
            WeaponLoadoutStore.WriteToSave(data);
            // Garage equipment: owned ids + per-vehicle fitted loadouts.
            EquipmentLoadoutStore.WriteToSave(data);
            // Equip Presets (build #444): saved configurations.
            EquipPresetStore.WriteToSave(data);
            // Garage repaint: saved paint per vehicle.
            VehiclePaintStore.WriteToSave(data);
            if (PlayerVehicle != null)
            {
                // Build #407: playerPosition stays the LOGICAL
                // position (render + OriginX) so old builds read
                // new saves and new builds read old saves;
                // playerLocalPosition is the same spot relative to
                // the current world's centre.
                Vector3 renderPos = PlayerVehicle.transform.position;
                data.playerPosition = new Vector3(
                    WorldData.ToLogicalX(renderPos.x), renderPos.y, renderPos.z);
                data.playerLocalPosition = new Vector3(
                    renderPos.x - WorldData.WorldOffsetFor(CurrentWorld),
                    renderPos.y, renderPos.z);
                data.hasLocalPosition = true;
                data.playerRotationY = PlayerVehicle.transform.eulerAngles.y;
                // 2026-12-03 (build #68): flying state, for the mine
                // save restore (a flying underground save restores
                // flying). False for a grounded save and for no
                // vehicle — old saves read false too.
                data.isFlying = PlayerVehicle.IsFlying;
            }
            else
            {
                data.playerLocalPosition = WorldData.PlayerSpawn;
                data.hasLocalPosition = true;
                data.playerPosition = new Vector3(
                    WorldData.PlayerSpawn.x + WorldData.LogicalOffsetFor(CurrentWorld),
                    WorldData.PlayerSpawn.y, WorldData.PlayerSpawn.z);
                data.playerRotationY = 0f;
            }
            // 2026-12-03 (build #71 — Jesse): a save made from
            // within a hangar records that it was docked, and which
            // garage (GarageUI.CurrentGarageTown — the authoritative
            // hangar, since CurrentTown never holds a station town).
            // Read by ApplySaveData's docked restore. Also true
            // while a docked restore is pending (the garage opens a
            // couple of frames after ApplySaveData, so a save written
            // in between — e.g. the SeedAutosave right after a slot
            // load — still records the dock). A save made outside a
            // hangar records nothing, and loads exactly as before.
            bool dockedNow = (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                || restoringDockedHangar;
            if (dockedNow)
            {
                data.dockedInHangar = true;
                data.dockedGarageTown = (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                    ? GarageUI.Instance.CurrentGarageTown
                    : restoringDockedTown;
            }
            if (EconomyManager.Instance != null)
            {
                data.cargo = new List<CargoEntry>();
                foreach (CommodityId commodity in Enum.GetValues(typeof(CommodityId)))
                {
                    int qty = EconomyManager.Instance.GetCargo(commodity);
                    if (qty > 0)
                    {
                        data.cargo.Add(new CargoEntry { commodity = commodity, qty = qty });
                    }
                }
            }
            if (MissionManager.Instance != null)
            {
                data.activeMissions = MissionManager.Instance.GetSaveData();
                data.completedMissionIds = new List<string>(MissionManager.Instance.CompletedMissionIds);
            }
            if (StoryManager.Instance != null)
            {
                data.storyStep = StoryManager.Instance.StoryStep;
            }
            if (OnBuildSaveData != null)
            {
                OnBuildSaveData.Invoke(data);
            }
            return data;
        }

        public void ApplySaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            // Build #417 (Jesse): auto turret starts OFF on a
            // loaded game until the user taps TURRET.
            VehicleTurretSystem.TurretEnabled = false;
            Credits = data.credits;
            Reputation = data.reputation;
            // 2026-11-29 (Jesse): fuel never runs out — an old save's
            // stored fuel value is ignored and fuel is always full.
            // (data.fuel is still saved, format unchanged.)
            savedFuel = VehicleController.FuelCapacity;
            CurrentTown = data.currentTown;
            // Build #414: visited worlds come from THIS save —
            // replace the set before CurrentWorld is assigned
            // below (its setter then marks the saved world).
            // Old saves have no list: empty set, current world
            // marked by the setter, nothing else claimed.
            visitedWorldIds.Clear();
            if (data.visitedWorlds != null)
            {
                foreach (int id in data.visitedWorlds)
                {
                    visitedWorldIds.Add(id);
                }
            }
            // 2026-12-02 (build 16 world layer): restore the saved
            // world BEFORE the OnApplySaveData event fires — the
            // space/mine restores read it to decide whether their
            // position heuristic applies. Old saves have no field
            // and read 0 = Terran, so they load exactly as before.
            CurrentWorld = data.currentWorld;
            // Build #407: the save's playerPosition is LOGICAL
            // (old saves always were; new saves keep it logical
            // for backward compatibility). Convert it to render
            // space in place — the origin just floated to the
            // saved world above — so every downstream reader (the
            // space/mine/stunt restores, the spawn, the docked
            // restore) works in render space unchanged. A new
            // save's playerLocalPosition is the same spot relative
            // to the saved world's centre and wins when present
            // (it is exact even if the logical field was written
            // by an older build mid-corridor).
            if (data.hasLocalPosition)
            {
                data.playerPosition = new Vector3(
                    data.playerLocalPosition.x
                        + WorldData.WorldOffsetFor(data.currentWorld),
                    data.playerLocalPosition.y,
                    data.playerLocalPosition.z);
            }
            else
            {
                data.playerPosition = new Vector3(
                    WorldData.ToRenderX(data.playerPosition.x),
                    data.playerPosition.y, data.playerPosition.z);
            }
            // 2026-12-02 (galaxy map, build 22 — Kahdor cross-world):
            // a Vossk save loaded directly must build the Vossk
            // world BEFORE anything that needs it runs — the
            // OnApplySaveData handlers below restore into the
            // Vossk station / mine, and the spawn samples Vossk
            // terrain. Every load path runs behind
            // LoadingScreen.Run already ("Loading save…" /
            // "Loading autosave…"), so the synchronous build
            // happens under that screen; Terran loads are
            // untouched (EnsureBuilt is a no-op when built).
            if (data.currentWorld == WorldId.Vossk && !VosskWorld.IsBuilt)
            {
                VosskWorld.EnsureBuilt();
            }
            // 2026-12-05 (build #145 — Void homeworld): a Void
            // save loaded directly must build the Void world
            // BEFORE anything that needs it runs — same rule as
            // Vossk above (the builders land in #146-#149; until
            // then VoidWorld is a shell — see VoidWorld.cs).
            // WorldId serializes as an int (SaveData.currentWorld),
            // so a Void save (2) loads with no format change and
            // no switch anywhere excludes Void — this build step
            // was the only load path that named worlds explicitly.
            if (data.currentWorld == WorldId.Void && !VoidWorld.IsBuilt)
            {
                VoidWorld.EnsureBuilt();
            }
            // 2026-12-06 (build #186 — Martian Prime): a Mars
            // save loaded directly must build the Mars world
            // BEFORE anything that needs it runs — same rule as
            // Vossk / Void above. WorldId serializes as an int,
            // so a Mars save (3) loads with no format change.
            if (data.currentWorld == WorldId.Mars && !MarsWorld.IsBuilt)
            {
                MarsWorld.EnsureBuilt();
            }
            // 2026-12-08 (build #257 — three new worlds): a
            // Nivelian / Midorian / Pirate save loaded directly
            // must build that world BEFORE anything that needs it
            // runs — same rule as Vossk / Void / Mars above.
            // WorldId serializes as an int, so a Nivelian (4) /
            // Midorian (5) / Pirate (6) save loads with no format
            // change. (Travel completeness item 8: save in space
            // / at a station in a new world, reload restores the
            // world and position correctly.)
            if (data.currentWorld == WorldId.Nivelian && !NivelianWorld.IsBuilt)
            {
                NivelianWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Midorian && !MidorianWorld.IsBuilt)
            {
                MidorianWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Pirate && !PirateWorld.IsBuilt)
            {
                PirateWorld.EnsureBuilt();
            }
            // 2026-12-08 (build #260 — seven new worlds): an
            // Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones save loaded directly must build
            // that world BEFORE anything that needs it runs —
            // same rule as Nivelian / Midorian / Pirate above.
            // WorldId serializes as an int, so an Octopod (7) /
            // Grey (8) / Bobolian (9) / Ceti (10) / Leonid (11)
            // / Occular (12) / Old Ones (13) save loads with no
            // format change.
            if (data.currentWorld == WorldId.Octopod && !OctopodWorld.IsBuilt)
            {
                OctopodWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Grey && !GreyWorld.IsBuilt)
            {
                GreyWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Bobolian && !BobolianWorld.IsBuilt)
            {
                BobolianWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Ceti && !CetiWorld.IsBuilt)
            {
                CetiWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Leonid && !LeonidWorld.IsBuilt)
            {
                LeonidWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Occular && !OccularWorld.IsBuilt)
            {
                OccularWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.OldOnes && !OldOnesWorld.IsBuilt)
            {
                OldOnesWorld.EnsureBuilt();
            }
            // 2026-12-08 (build #264 — Kaamo World): a Kaamo
            // save loaded directly must build that world BEFORE
            // anything that needs it runs — same rule as Old
            // Ones above. WorldId serializes as an int, so a
            // Kaamo (14) save loads with no format change.
            if (data.currentWorld == WorldId.Kaamo && !KaamoWorld.IsBuilt)
            {
                KaamoWorld.EnsureBuilt();
            }
            // 2026-12-08 (build #266 — Water World): a Water
            // save loaded directly must build that world BEFORE
            // anything that needs it runs — same rule as Kaamo
            // above. WorldId serializes as an int, so a
            // Water (15) save loads with no format change.
            if (data.currentWorld == WorldId.Water && !WaterWorld.IsBuilt)
            {
                WaterWorld.EnsureBuilt();
            }
            // 2026-12-09 (build #307 — four duplicate worlds): a
            // Vossk2 / Nivelian2 / Midorian2 / Pirate2 save loaded
            // directly must build that world BEFORE anything that
            // needs it runs — same rule as Water above.
            // WorldId serializes as an int, so a Vossk2 (16) /
            // Nivelian2 (17) / Midorian2 (18) / Pirate2 (19) save
            // loads with no format change.
            if (data.currentWorld == WorldId.Vossk2 && !Vossk2World.IsBuilt)
            {
                Vossk2World.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Nivelian2 && !Nivelian2World.IsBuilt)
            {
                Nivelian2World.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Midorian2 && !Midorian2World.IsBuilt)
            {
                Midorian2World.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Pirate2 && !Pirate2World.IsBuilt)
            {
                Pirate2World.EnsureBuilt();
            }
            // 2026-12-12 (build #377 — Sol planet worlds): a
            // Mercury / Venus / Jupiter / Saturn / Uranus /
            // Neptune / Pluto save loaded directly must build
            // that world BEFORE anything that needs it runs —
            // same rule as Pirate2 above. WorldId serializes
            // as an int, so a Mercury (20) / Venus (21) /
            // Jupiter (22) / Saturn (23) / Uranus (24) /
            // Neptune (25) / Pluto (26) save loads with no
            // format change.
            if (data.currentWorld == WorldId.Mercury && !MercuryWorld.IsBuilt)
            {
                MercuryWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Venus && !VenusWorld.IsBuilt)
            {
                VenusWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Jupiter && !JupiterWorld.IsBuilt)
            {
                JupiterWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Saturn && !SaturnWorld.IsBuilt)
            {
                SaturnWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Uranus && !UranusWorld.IsBuilt)
            {
                UranusWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Neptune && !NeptuneWorld.IsBuilt)
            {
                NeptuneWorld.EnsureBuilt();
            }
            if (data.currentWorld == WorldId.Pluto && !PlutoWorld.IsBuilt)
            {
                PlutoWorld.EnsureBuilt();
            }
            // 2026-12-13 (build #383): an Earth (27) save
            // loaded directly builds Earth first, same rule.
            if (data.currentWorld == WorldId.Earth && !EarthWorld.IsBuilt)
            {
                EarthWorld.EnsureBuilt();
            }
            // 2026-12-15 (build #390 / v382 — Dune system): a
            // Dune-planet save loaded directly builds that planet
            // first, same rule, generic over all 24.
            if (WorldData.IsGenericPlanetWorld(data.currentWorld) && !DuneWorlds.IsBuilt(data.currentWorld))
            {
                DuneWorlds.EnsureBuilt(data.currentWorld);
            }
            // Jesse standing rule (2026-12-30): slot 15 always
            // owns every vehicle. The slot-15 file is topped up
            // on seed/read (SaveSystem); this covers an older
            // autosave/crash save sourced from slot 15, so it
            // cannot load — or later save back — a fleet that
            // is missing newly added vehicles.
            if (SaveSystem.ActiveSlot == SaveSystem.BundledSaveSlot)
            {
                SaveSystem.TopUpOwnEverythingVehicles(data);
            }
            PlaytimeSeconds = data.playtimeSeconds;
            if (data.ownedVehicles != null && data.ownedVehicles.Count > 0)
            {
                // 2026-11-29 fix1: a save can carry null entries in
                // ownedVehicles (JsonUtility round-trips a null list
                // element verbatim, so one bad save stays bad forever).
                // A null entry used to survive into the live list and
                // NRE GarageUI.OwnedIndex, blanking the whole Vehicles
                // tab. Drop nulls on load so a bad save heals itself
                // here and never re-saves the bad entry.
                OwnedVehicles = new List<VehicleSaveData>();
                foreach (VehicleSaveData entry in data.ownedVehicles)
                {
                    if (entry != null)
                    {
                        OwnedVehicles.Add(entry);
                    }
                }
                if (OwnedVehicles.Count == 0)
                {
                    Debug.LogWarning("[GameManager] Loaded save had no usable vehicles — restoring the Batmobile starter.");
                    OwnedVehicles.Add(new VehicleSaveData { id = VehicleId.Batmobile, engineLv = 0, armorLv = 0, cargoLv = 0 });
                }
            }
            CurrentVehicle = data.currentVehicle;
            // 2026-11-29: the Batmobile is the starter. If the save names
            // a vehicle that is not owned (e.g. a save with no vehicle
            // selected), fall back to the Batmobile when owned, otherwise
            // to the first owned vehicle. An old save that owns the
            // DeLorean keeps it — this only fires when the current
            // vehicle is not owned at all.
            if (OwnedEntryFor(CurrentVehicle) == null)
            {
                if (OwnedEntryFor(VehicleId.Batmobile) != null)
                {
                    CurrentVehicle = VehicleId.Batmobile;
                }
                else if (OwnedVehicles != null && OwnedVehicles.Count > 0 && OwnedVehicles[0] != null)
                {
                    CurrentVehicle = OwnedVehicles[0].id;
                }
            }
            // Mods: scan the folder first (definitions must exist
            // before selection is restored), then restore selection /
            // ownership. Unknown ids are dropped; a null selectedMod
            // (old save) means "no mod selected". If the selected mod
            // is gone, SpawnPlayerVehicle falls back to CurrentVehicle.
            ModManager.Scan();
            ModManager.RestoreFromSave(data.selectedModVehicle, data.ownedModVehicles);
            ModManager.RestoreDockedLocations(data.modDockedLocations);
            // Garage weapons: restore owned ids + fitted loadouts
            // BEFORE the spawn, so the fresh player vehicle builds
            // with the right turrets (the turret system reads the
            // store live; the gun/missiles read it per shot).
            WeaponLoadoutStore.LoadFromSave(data);
            // Garage equipment: restore owned ids + fitted loadouts
            // BEFORE the spawn, so the fresh player vehicle builds
            // with its equipment bonuses (VehicleData.WithEquipment).
            EquipmentLoadoutStore.LoadFromSave(data);
            // Equip Presets (build #444): restore saved
            // configurations (old saves have none).
            EquipPresetStore.LoadFromSave(data);
            // Garage repaint: restore saved paints BEFORE the spawn,
            // so the fresh player vehicle builds with its paint
            // (applied at the end of SpawnPlayerVehicle).
            VehiclePaintStore.LoadFromSave(data);
            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.RestoreFromSave(data.activeMissions, data.completedMissionIds);
            }
            if (StoryManager.Instance != null)
            {
                StoryManager.Instance.SetStoryStepForLoad(data.storyStep);
            }
            if (OnApplySaveData != null)
            {
                OnApplySaveData.Invoke(data);
            }
            SpawnPlayerVehicle(data.playerPosition, false, data.playerRotationY);
            if (PlayerVehicle != null)
            {
                PlayerVehicle.SetFuel(savedFuel);
            }
            // 2026-12-03 (build #71 — Jesse): a save made from
            // within a hangar loads docked at that hangar — the
            // garage opens at the saved town once the vehicle is
            // parked at the saved spot (see
            // RestoreDockedHangarAfterLoad). Every load path runs
            // through here — manual slot load, autosave load
            // (incl. the death reload) — so all of them restore
            // docked. Old saves have dockedInHangar false and skip
            // this entirely, loading exactly as before.
            if (data.dockedInHangar)
            {
                restoringDockedHangar = true;
                restoringDockedTown = data.dockedGarageTown;
                StartCoroutine(RestoreDockedHangarAfterLoad(data));
            }
        }

        /// <summary>
        /// 2026-12-03 (build #71 — Jesse): restores a docked save
        /// docked. Waits for the space / underground restores
        /// (started by OnApplySaveData, one frame after the spawn)
        /// to settle, then parks the vehicle at the exact saved
        /// spot and opens the garage at the saved town — the same
        /// OpenGarage call GarageZone.Dock uses, so the player
        /// comes back exactly as if they had just docked there.
        /// The re-place matters because the spawn grounds the
        /// vehicle via SampleHeight, which drops a sky-disc
        /// (y ~200), rig-deck (y ~6) or water-pad (y ~-1000) save
        /// to the terrain / seabed below, and the space restore
        /// moves a space save to the gate arrival, 280 m from the
        /// pad; ground towns and mine stations are already at the
        /// saved spot, so the re-place is a no-op there. The
        /// vehicle keeps its saved mode: a space-station dock stays
        /// flying (there is no ground in space — the space restore
        /// already ToggleFly'd it), a ground / sky / rig / mine
        /// dock stays grounded. The one exception is a moon dock:
        /// the save was made grounded on the moon plain, but the
        /// space restore loads every space save flying, so the
        /// restore lands it again — ToggleFly's own space rule
        /// refuses anywhere but the moon plain.
        /// </summary>
        private IEnumerator RestoreDockedHangarAfterLoad(SaveData data)
        {
            // Let the space / underground restores settle first
            // (they yield once; this yields twice, so they have
            // definitely finished moving the vehicle).
            yield return null;
            yield return null;
            // This load's pending flag is done — a later load's
            // flag (a different town) is untouched.
            if (restoringDockedTown == data.dockedGarageTown)
            {
                restoringDockedHangar = false;
            }
            VehicleController vc = PlayerVehicle;
            if (vc == null)
            {
                yield break;
            }
            // Park at the exact saved spot (the pad the player
            // saved on).
            vc.transform.position = data.playerPosition;
            vc.transform.rotation = Quaternion.Euler(0f, data.playerRotationY, 0f);
            vc.SyncHeading();
            // 2026-12-03 (build #71): a moon dock — the save was
            // made grounded on the moon plain, but the space
            // restore loads every space save flying. Land it again:
            // ToggleFly's own space rule refuses anywhere but the
            // moon plain, so this is a no-op for a space-station
            // dock (saved flying) and for every other hangar
            // (already grounded).
            if (!data.isFlying && vc.IsFlying)
            {
                vc.ToggleFly();
            }
            // Build #391 (Jesse — load saved game, Earth station
            // dock): the restored ship is PARKED. Retained speed /
            // a remembered 100% fly slider launched it out of the
            // station into black space on LEAVE, and the pre-load
            // target lock died with a LOCK LOST toast over the
            // hangar. Stop the ship and drop any stale lock
            // silently — a loaded save has no lock. Build #392
            // (Jesse): undocking is at 50% speed instead of zero,
            // so set the airborne sliders to 50% here too; the
            // ship stays parked in the hangar and accelerates to
            // half top speed on LEAVE (CloseGarage sets it again).
            // Mode/world/position above are exactly as saved:
            // a space-station dock stays in space, a ground dock
            // stays on the ground.
            vc.StopForDockedRestore();
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetUndockSpeedSliders();
            }
            if (TargetLockSystem.Instance != null)
            {
                TargetLockSystem.Instance.ClearLock();
            }
            if (GarageUI.Instance != null)
            {
                GarageUI.Instance.OpenGarage(data.dockedGarageTown);
            }
        }

        // §7: destroyed -> respawn at the nearest garage, HP full (fresh
        // vehicle), fuel full (2026-11-29: fuel never runs out),
        // fee 100 cr (or all credits if fewer), cargo kept.
        // 2026-11-30 (Jesse): when the player dies, automatically load
        // the dock autosave instead — the player comes back at the last
        // garage/station they docked at, with the vehicle, credits,
        // cargo and story state as of that dock. The nearest-garage
        // respawn is kept as the fallback when there is no autosave
        // yet (never docked) or the autosave fails to load.
        // Only call site: VehicleHealth.ApplyDamage, player vehicle.
        public void RespawnPlayer()
        {
            // Build #416 (Jesse): realistic destruction — the
            // player's vehicle catches fire, secondary explosions
            // go off, then the big final explosion hides it. The
            // reload/respawn waits out the burn + a short linger
            // so the final blast is seen. If a load brought the
            // player back during the beat, the vanish callback
            // and the coroutines below all stand down.
            float burnSeconds = 2.0f;
            if (PlayerVehicle != null)
            {
                Transform wreck = PlayerVehicle.transform;
                burnSeconds = DestructionFX.Play(wreck, true, () =>
                {
                    VehicleHealth h =
                        wreck.GetComponent<VehicleHealth>();
                    if (h != null && h.Destroyed)
                    {
                        Renderer[] rs =
                            wreck.GetComponentsInChildren<Renderer>();
                        for (int i = 0; i < rs.Length; i++)
                        {
                            rs[i].enabled = false;
                        }
                    }
                });
            }
            else
            {
                AudioManager.PlayExplosion();
            }
            if (SaveSystem.HasAutosave())
            {
                // Brief destroyed beat (the wreck sits, input already
                // blocked by VehicleHealth.Destroyed), then the autosave
                // loads behind the loading screen — no prompt, no extra
                // tap. Scaled wait: it pauses with the game if the pause
                // menu opens mid-beat.
                if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage("Vehicle destroyed — loading autosave…", 2f);
                }
                StartCoroutine(
                    ReloadAutosaveAfterBeat(burnSeconds + 0.7f));
                return;
            }
            StartCoroutine(
                RespawnAtNearestGarageAfterBeat(burnSeconds + 0.7f));
        }

        /// <summary>Build #416: the no-autosave fallback waits
        /// out the destruction sequence before respawning (it used
        /// to replace the vehicle the same frame it blew up).
        /// Guard: a load during the beat that brought the player
        /// back cancels the respawn.</summary>
        private IEnumerator RespawnAtNearestGarageAfterBeat(
            float beatSeconds)
        {
            yield return new WaitForSeconds(beatSeconds);
            VehicleHealth health = PlayerVehicle != null
                ? PlayerVehicle.GetComponent<VehicleHealth>()
                : null;
            if (health != null && !health.Destroyed)
            {
                yield break;
            }
            RespawnAtNearestGarage();
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the death reload. Waits out the short
        /// destroyed beat, then loads the dock autosave through the
        /// same path the slot screen uses (LoadGameFromAutosave /
        /// ApplySaveData), so the player respawns at the last dock
        /// with that dock's vehicle, credits, cargo and story state.
        /// Guard: if something else already brought the player back
        /// meanwhile (e.g. a slot loaded from the pause menu during
        /// the beat), the live vehicle is alive again and the reload
        /// is skipped. If the autosave fails to load, falls back to
        /// the nearest-garage respawn so death never soft-locks.
        /// </summary>
        private IEnumerator ReloadAutosaveAfterBeat(
            float beatSeconds = 1.5f)
        {
            yield return new WaitForSeconds(beatSeconds);
            VehicleHealth health = PlayerVehicle != null
                ? PlayerVehicle.GetComponent<VehicleHealth>()
                : null;
            if (health != null && !health.Destroyed)
            {
                // Already back (loaded elsewhere) — nothing to do.
                yield break;
            }
            bool loaded = false;
            yield return LoadingScreen.Run(() => { loaded = LoadGameFromAutosave(); }, "Loading autosave…");
            if (loaded)
            {
                if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage("Loaded autosave.", 2f);
                }
                yield break;
            }
            Debug.LogWarning("[GameManager] Autosave reload on death failed; falling back to nearest-garage respawn.");
            RespawnAtNearestGarage();
        }

        /// <summary>
        /// The pre-autosave death behaviour (§7): respawn at the
        /// nearest garage, HP full, fuel full, fee 100 cr (or all
        /// credits if fewer), cargo kept. Now the fallback when there
        /// is no autosave yet or the autosave fails to load.
        /// </summary>
        private void RespawnAtNearestGarage()
        {
            Vector3 from = PlayerVehicle != null ? PlayerVehicle.transform.position : WorldData.PlayerSpawn;
            TownId nearest = WorldData.NearestTown(from);
            // 2026-11-29: fee is long now (credits is long; Mathf.Min has
            // no (int, long) overload). RespawnFee stays int 100.
            long fee = Math.Min(RespawnFee, credits);
            Credits -= fee;
            CurrentTown = nearest;
            // 2026-12-02 (galaxy map, build 19): dying mid-corridor
            // respawns at the nearest town, which may be in the
            // other world — the world has to follow the town, or a
            // Vossk respawn would save as Terran and reload at the
            // Terran station (the build-16 save/world trap, via
            // the respawn path).
            CurrentWorld = WorldData.WorldOf(nearest);
            // 2026-12-08 (mine-flag cleanup): the respawn always
            // lands on the surface — NearestTown never returns a
            // mine station — so a death underground must clear the
            // flag, or the player respawns "underground" on the
            // surface (the stuck flag #241 worked around in the
            // DEST list only). Same class as the load clear in
            // MineGateway.OnApplySaveData.
            MineGateway.ClearUnderground();
            savedFuel = VehicleController.FuelCapacity;
            SpawnPlayerVehicle(WorldData.TownPos(nearest), false);
            if (PlayerVehicle != null)
            {
                PlayerVehicle.SetFuel(VehicleController.FuelCapacity);
            }
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Vehicle destroyed — respawned at " + nearest + " (-" + fee + " cr)", 4f);
            }
        }

        private void SpawnPlayerVehicle(Vector3 position, bool faceGarage, float yaw = 0f)
        {
            if (PlayerVehicle != null)
            {
                Destroy(PlayerVehicle.gameObject);
                PlayerVehicle = null;
            }
            GameObject go = null;
            ModVehicleDef selectedMod = ModManager.SelectedDef;
            if (selectedMod != null)
            {
                go = VehicleBuilder.BuildModVehicle(selectedMod);
                if (go == null)
                {
                    // Mod mesh failed to load: fall back to the built-in
                    // current vehicle instead of leaving no player.
                    Debug.LogWarning("[GameManager] Mod vehicle '" + selectedMod.Id
                        + "' failed to build; falling back to " + CurrentVehicle + ".");
                    ModManager.ClearSelection();
                }
            }
            if (go == null)
            {
                go = VehicleBuilder.BuildVehicle(CurrentVehicle, false);
                go.name = "PlayerVehicle_" + CurrentVehicle;
            }
            else
            {
                go.name = "PlayerVehicle_Mod_" + selectedMod.Id;
            }
            Vector3 ground = position;
            ground.y = TerrainGenerator.SampleHeight(position.x, position.z);
            go.transform.position = ground;
            Quaternion rotation;
            if (faceGarage)
            {
                Vector3 dir = WorldData.TownPos(TownId.Dusthaven) - ground;
                dir.y = 0f;
                rotation = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;
            }
            else
            {
                rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            go.transform.rotation = rotation;
            PlayerVehicle = go.GetComponent<VehicleController>();
            if (PlayerVehicle == null)
            {
                Debug.LogError("[GameManager] VehicleBuilder did not attach a VehicleController.");
            }
            // Pre-flight fix (P1-3): Awake captured heading from the
            // identity rotation at Instantiate time. Re-sync it now that
            // the real spawn rotation is set, or the player snaps to +Z.
            if (PlayerVehicle != null)
            {
                PlayerVehicle.SyncHeading();
                // W6 integration fix (DESIGN.md §3): the builder only applies
                // BASE data — bought upgrades must be baked in here, or they
                // persist in the save but never change the live vehicle.
                // SetData keeps HP at the same fraction of the new max, so a
                // fresh spawn (fraction 1) starts full at the upgraded max.
                // This also re-arms the vehicle on respawn (fresh components
                // start full) — RespawnPlayer then only has to set fuel 50.
                // v4 fix: this used to sit in the `else` of the null check
                // above, so it never ran on a successful spawn (and would
                // have NPE'd on the null path). Upgrades now apply here.
                // Mod vehicles have no upgrade entries: their base stats
                // were already applied by BuildModVehicle, so skip this
                // (it would overwrite them with the Duster's data).
                if (ModManager.SelectedDef == null)
                {
                    VehicleSaveData owned = OwnedEntryFor(CurrentVehicle);
                    if (owned != null)
                    {
                        PlayerVehicle.SetData(VehicleData.Get(CurrentVehicle).WithUpgrades(owned)
                            .WithEquipment(EquipmentLoadoutStore.KeyForCurrentVehicle()));
                    }
                }
                // 2026-12-01 (Jesse): repaint — re-apply the saved
                // paint for this vehicle (if any) to the fresh build,
                // so a switch / load / respawn keeps the player's
                // colours. NPCs never come through here.
                VehiclePaint.ApplySavedPaintToPlayerVehicle();
                // Build #396/#397 (Jesse): Christmas + Halloween
                // texture decorations — re-apply this vehicle's
                // saved sets on every spawn (load, switch, buy,
                // respawn), after paint so the motifs composite
                // over the saved paint. Texture-only, no added
                // meshes. NPCs never come through here.
                SeasonalDecorations.ApplyToPlayerVehicle();
            }
        }

        private VehicleSaveData OwnedEntryFor(VehicleId vehicleId)
        {
            if (OwnedVehicles == null)
            {
                return null;
            }
            for (int i = 0; i < OwnedVehicles.Count; i++)
            {
                if (OwnedVehicles[i] != null && OwnedVehicles[i].id == vehicleId)
                {
                    return OwnedVehicles[i];
                }
            }
            return null;
        }
    }
}
