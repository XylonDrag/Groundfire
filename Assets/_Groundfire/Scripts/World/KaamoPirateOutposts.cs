using System;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{

    /// <summary>
    /// Five pirate outposts around the Kaamo Club station in space
    /// (2026-12-09, build #308, Jesse: five pirate outposts, each
    /// about 20 m from the Kaamo Club station in space in different
    /// directions, 5,000 HP each, destructible, each sends out hostile
    /// pirates; destroying all five plus their pirates awards the
    /// Kaamo Club as the player's personal station, GoF2-style with
    /// persistent storage).
    ///
    /// Kaamo space ONLY (Shima System). The outposts are runtime
    /// objects placed around the live station — SpaceEnvironment.cs is
    /// NOT edited (build #307 owns it). Positions are computed from
    /// the staged KaamoClubStation mesh bounds at scale 140, so they
    /// stay 20 m clear of the station's edge even if the mesh changes:
    /// the station is 140 m across (half 70) and its top sits at local
    /// y +8 (StationTopLocalY), so the four horizontal outposts sit
    /// 90 m from the station centre (+X, -X, +Z, -Z) and the fifth
    /// sits 28 m above the station root (+Y, 20 m above the top edge).
    /// All five sit at the station's dock height (local y 0) except
    /// the +Y one. Outpost mesh: the Pirate station mesh at scale 25
    /// (25 m across), Pirate materials; no new model.
    ///
    /// Win condition: all 5 outposts destroyed AND all launched
    /// pirates destroyed. The award is a persistent flag (save hook,
    /// like FactionStanding): the Kaamo Club is the player's, the
    /// radar names it "Kaamo Club (Yours)", and the storage UI opens
    /// at its hangar. Destroyed outposts never respawn after a load
    /// (their indices persist); live pirates are transient — an
    /// outpost whose wing was launched but not fully killed relaunches
    /// its wing on the next approach.
    ///
    /// Locking: the LOCK-button cycle and its HUD line live in
    /// TargetLockSystem.cs (build #307 owns it) — outposts and their
    /// pirates are NOT in that cycle yet (follow-up, recorded in the
    /// notes). Primaries hit outposts by raycast (any collider with a
    /// VehicleHealth), missiles cone-acquire them (VehicleMissileSystem),
    /// the turret scans them as hostile structures (VehicleTurretSystem),
    /// and the primary aim assist bends onto them (VehicleWeapon).
    /// </summary>
    public class KaamoPirateOutposts : MonoBehaviour
    {
        /// <summary>Outpost count, Jesse's number — five.</summary>
        public const int OutpostCount = 5;

        /// <summary>Pirates per outpost wing. Four: a wing, not a
        /// swarm — five outposts make at most 20 pirates, far under
        /// the 200 NPC cap, and the win stays achievable.</summary>
        public const int WingSize = 4;

        /// <summary>Wing launch range: the wing launches when the
        /// player closes to 500 m of an outpost (the on-sight aggro
        /// range, Jesse 2026-11-30) OR on the outpost's first hit,
        /// whichever comes first. Once per outpost, no respawns.</summary>
        public const float WingLaunchRange = 500f;

        /// <summary>2026-12-11 (build #349, Jesse): hostile pirates
        /// that spawn when the player enters Kaamo space while any
        /// outpost is still present. Re-entering tops the entry
        /// wave back up to this many (never stacks duplicates);
        /// once every outpost is destroyed / the club is owned,
        /// no entry wave spawns.</summary>
        public const int EntryWaveSize = 15;

        /// <summary>Clearance from the station's edge to the outpost
        /// centre, Jesse's "about 20 meters". Measured from the
        /// station's bounds-box edge, not its centre.</summary>
        public const float StationClearance = 20f;

        /// <summary>Pirate spawn shell around the launching outpost.</summary>
        public const float PirateSpawnMin = 30f;
        public const float PirateSpawnMax = 60f;

        /// <summary>True once the Kaamo Club has been awarded to the
        /// player. Static so the radar, the storage UI and the save
        /// hooks read it without the manager instance.</summary>
        public static bool IsOwned { get { return s_owned; } }

        /// <summary>Build #362 (Jesse): true once the club has EVER
        /// been owned (award or hangar toggle). Persisted, so
        /// toggling back to pirates-present never loses storage
        /// access or anything stored.</summary>
        public static bool EverOwned { get { return s_everOwned || s_owned; } }

        /// <summary>Build #362: storage access at the Kaamo Club —
        /// granted while owned, and kept forever after the club
        /// has been owned once (or while anything is stored, which
        /// covers pre-#362 saves). Stored items are never wiped or
        /// auto-sold by toggling state.</summary>
        public static bool StorageAccessGranted
        {
            get { return EverOwned || KaamoClubStorage.HasAnyStoredItems; }
        }

        /// <summary>Build #363 (Jesse): pirate outposts still
        /// standing (0 once all five are destroyed).</summary>
        public static int OutpostsRemaining
        {
            get
            {
                int remaining = OutpostCount - s_destroyedIndices.Count;
                return remaining > 0 ? remaining : 0;
            }
        }

        /// <summary>Build #363 (Jesse): the first time in the game
        /// the user cannot dock at the Kaamo station until all
        /// five pirate outposts around it are destroyed. Locked
        /// only while the club has NEVER been owned and at least
        /// one outpost remains: once every outpost is destroyed
        /// docking opens (the ownership award still needs the
        /// pirates cleared, as before), and after first ownership
        /// docking is always allowed — including the
        /// pirates-present toggle state, where the outposts are
        /// back but EverOwned keeps the dock open.</summary>
        public static bool DockingLocked
        {
            get { return !EverOwned && OutpostsRemaining > 0; }
        }

        /// <summary>Build #363: the on-screen refusal shown when a
        /// docking attempt is turned away by DockingLocked.</summary>
        public static string DockLockMessage
        {
            get
            {
                return "KAAMO CLUB — Destroy the pirate outposts to dock ("
                    + OutpostsRemaining + " of " + OutpostCount + " remaining).";
            }
        }

        /// <summary>Live (not destroyed) outposts, for the turret /
        /// missile / aim-assist scans. Empty until Kaamo space loads.</summary>
        public static List<KaamoPirateOutpost> LiveOutposts { get { return s_liveOutposts; } }

        /// <summary>Live pirates launched by the outposts, for the
        /// turret / missile scans. NpcAI (they are real NPCs, built
        /// the Spectre-squad way) — they are NOT in any spawner's
        /// live list, so the LOCK cycle does not see them yet
        /// (TargetLockSystem follow-up).</summary>
        public static List<NpcAI> LivePirates { get { return s_livePirates; } }

        private static bool s_owned;
        private static bool s_everOwned;
        private static readonly HashSet<int> s_destroyedIndices = new HashSet<int>();
        private static readonly List<KaamoPirateOutpost> s_liveOutposts = new List<KaamoPirateOutpost>();
        private static readonly List<NpcAI> s_livePirates = new List<NpcAI>();
        private static readonly List<NpcAI> s_entryPirates = new List<NpcAI>();
        private static KaamoPirateOutposts s_instance;
        private static bool s_saveSubscribed;

        private bool spawned;
        private float stationPollTimer;
        private bool wasInKaamoSpace;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            Ensure();
            EnsureSaveSubscribed();
        }

        public static void Ensure()
        {
            if (s_instance != null)
            {
                return;
            }
            GameObject go = new GameObject("KaamoPirateOutposts");
            s_instance = go.AddComponent<KaamoPirateOutposts>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_instance = this;
            EnsureSaveSubscribed();
        }

        private static void EnsureSaveSubscribed()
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
            data.kaamoClubOwned = s_owned;
            data.kaamoClubEverOwned = s_everOwned || s_owned;
            data.kaamoOutpostsDestroyed = new List<int>(s_destroyedIndices);
        }

        private static void OnApplySaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            // Old saves have no fields: JsonUtility leaves the bool
            // false and the list empty, so old saves load unowned
            // with all five outposts alive, as before.
            s_owned = data.kaamoClubOwned;
            // Build #362: old saves have no ever-owned field —
            // an owned club in an old save counts as ever owned.
            s_everOwned = data.kaamoClubEverOwned || s_owned;
            s_destroyedIndices.Clear();
            if (data.kaamoOutpostsDestroyed != null)
            {
                for (int i = 0; i < data.kaamoOutpostsDestroyed.Count; i++)
                {
                    s_destroyedIndices.Add(data.kaamoOutpostsDestroyed[i]);
                }
            }
            // A load rebuilds the scene state: destroy the old outpost
            // and pirate GameObjects (scene objects, not
            // DontDestroyOnLoad) before clearing the lists, or they
            // would be orphaned — still flying and shooting, but
            // invisible to the scans and the win check. The spawn
            // check below re-creates the alive outposts on the next
            // Kaamo-space visit; an outpost whose wing was launched
            // but not fully killed relaunches it on approach.
            for (int i = 0; i < s_liveOutposts.Count; i++)
            {
                if (s_liveOutposts[i] != null)
                {
                    UnityEngine.Object.Destroy(s_liveOutposts[i].gameObject);
                }
            }
            for (int i = 0; i < s_livePirates.Count; i++)
            {
                if (s_livePirates[i] != null)
                {
                    UnityEngine.Object.Destroy(s_livePirates[i].gameObject);
                }
            }
            // A load rebuilds the scene: any live outposts / pirates
            // from before the load are gone. The spawn check below
            // re-creates the alive ones on the next Kaamo-space visit;
            // destroyed indices never respawn.
            s_liveOutposts.Clear();
            s_livePirates.Clear();
            s_entryPirates.Clear();
            if (s_instance != null)
            {
                s_instance.spawned = false;
                s_instance.wasInKaamoSpace = false;
            }
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return;
            }
            if (GameManager.CurrentWorld != WorldId.Kaamo || !JumpGateSystem.IsInSpace)
            {
                wasInKaamoSpace = false;
                return;
            }
            bool enteredKaamoSpace = !wasInKaamoSpace;
            wasInKaamoSpace = true;

            if (!spawned)
            {
                // The station builds when Kaamo space loads; the player
                // can arrive a frame before it exists. Poll on a timer
                // (GameObject.Find every frame is wasteful).
                stationPollTimer -= Time.deltaTime;
                if (stationPollTimer > 0f)
                {
                    return;
                }
                stationPollTimer = 0.5f;
                if (GameObject.Find("SpaceStationKaamo") == null)
                {
                    return;
                }
                SpawnOutposts();
                if (enteredKaamoSpace)
                {
                    SpawnEntryWave();
                }
                return;
            }

            if (enteredKaamoSpace)
            {
                SpawnEntryWave();
            }

            Vector3 playerPos = gm.PlayerVehicle.transform.position;

            // Wing launch on approach (first hit launches via the
            // outpost's OnHit -> LaunchWing). One wing per outpost.
            for (int i = 0; i < s_liveOutposts.Count; i++)
            {
                KaamoPirateOutpost outpost = s_liveOutposts[i];
                if (outpost == null || outpost.IsDestroyed || outpost.WingLaunched)
                {
                    continue;
                }
                if (Vector3.Distance(outpost.transform.position, playerPos) <= WingLaunchRange)
                {
                    LaunchWing(outpost);
                }
            }

            PruneDeadPirates();
            CheckWin();
        }

        private void SpawnOutposts()
        {
            spawned = true;
            Vector3 station = JumpGateSystem.StationPositionFor(WorldId.Kaamo);

            // Station edge from the staged mesh: KaamoClubStation is
            // 1x1x1 m at scale 1 (bounds +-0.5 x/z, +-1.56 y), so at
            // the standard 140 m station scale it is 140 m across
            // (half 70) and 437.5 m tall, its top sunk to local y +8
            // (StationTopLocalY). Read live so a mesh change moves
            // the outposts with it; fall back to the measured 70/8.
            float halfX = 70f;
            float halfZ = 70f;
            float topY = StationMaterials.StationTopLocalY;
            Mesh kaamoMesh = Resources.Load<Mesh>("Stations/KaamoClubStation");
            if (kaamoMesh != null)
            {
                Bounds b = kaamoMesh.bounds;
                float scale = 140f;
                halfX = (b.max.x - b.min.x) * scale * 0.5f;
                halfZ = (b.max.z - b.min.z) * scale * 0.5f;
            }

            Vector3[] positions = new Vector3[]
            {
                station + new Vector3(halfX + StationClearance, 0f, 0f),
                station + new Vector3(-(halfX + StationClearance), 0f, 0f),
                station + new Vector3(0f, 0f, halfZ + StationClearance),
                station + new Vector3(0f, 0f, -(halfZ + StationClearance)),
                station + new Vector3(0f, topY + StationClearance, 0f),
            };

            for (int i = 0; i < OutpostCount; i++)
            {
                // Destroyed outposts never respawn (persisted indices).
                if (s_destroyedIndices.Contains(i))
                {
                    continue;
                }
                GameObject go = new GameObject("KaamoPirateOutpost_" + i);
                KaamoPirateOutpost outpost = go.AddComponent<KaamoPirateOutpost>();
                outpost.Setup(i, positions[i], this);
                s_liveOutposts.Add(outpost);
            }
        }

        /// <summary>Launches one outpost's wing: WingSize hostile
        /// pirate ships from a shell around the outpost. Once per
        /// outpost; the wing is only marked launched when at least
        /// one pirate actually spawned, so a failed build retries
        /// on the next approach/hit instead of silently eating the
        /// wing (build #349 root-cause fix — see SpawnPirate).</summary>
        public void LaunchWing(KaamoPirateOutpost outpost)
        {
            if (outpost == null || outpost.IsDestroyed || outpost.WingLaunched)
            {
                return;
            }
            int spawned = 0;
            for (int i = 0; i < WingSize; i++)
            {
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                float dist = UnityEngine.Random.Range(PirateSpawnMin, PirateSpawnMax);
                if (SpawnPirate(outpost.transform.position + dir * dist, false) != null)
                {
                    spawned++;
                }
            }
            if (spawned > 0)
            {
                outpost.MarkWingLaunched();
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("PIRATE WING — Hostile pirates inbound!", 3f);
                }
            }
        }

        /// <summary>2026-12-11 (build #349, Jesse): entering Kaamo
        /// space while pirate outposts are present spawns 15
        /// hostile pirates around the club. They ring the station
        /// at 190–260 m (clear of the station and outposts, inside
        /// the space box), at staggered heights, already hostile.
        /// Re-entry tops the wave back up to 15 rather than
        /// stacking a second wave on survivors. No wave once all
        /// outposts are destroyed or the club is owned. The wave
        /// counts toward the award: every pirate must die.</summary>
        private void SpawnEntryWave()
        {
            if (s_owned || s_destroyedIndices.Count >= OutpostCount)
            {
                return;
            }
            PruneDeadPirates();
            int needed = EntryWaveSize - s_entryPirates.Count;
            if (needed <= 0)
            {
                return;
            }
            Vector3 station = JumpGateSystem.StationPositionFor(WorldId.Kaamo);
            int spawned = 0;
            for (int i = 0; i < needed; i++)
            {
                float angle = (s_entryPirates.Count + i) * (Mathf.PI * 2f / EntryWaveSize)
                    + UnityEngine.Random.Range(-0.08f, 0.08f);
                float radius = UnityEngine.Random.Range(190f, 260f);
                Vector3 pos = station + new Vector3(
                    Mathf.Cos(angle) * radius,
                    UnityEngine.Random.Range(-45f, 65f),
                    Mathf.Sin(angle) * radius);
                if (SpawnPirate(pos, true) != null)
                {
                    spawned++;
                }
            }
            if (spawned > 0 && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("PIRATES — Hostile pirates around the Kaamo Club!", 3f);
            }
        }

        /// <summary>Builds one hostile Kaamo quest pirate at a
        /// position (Spectre-squad pattern: build, Setup, dark
        /// glow, pirate faction, space mark, StartHostile) and
        /// tracks it for the win check. Returns null on build
        /// failure.
        ///
        /// Build #349 root-cause fix: this deliberately does NOT
        /// gate on NpcSpawner.MaxActiveNpcs. The old wing code
        /// compared GetAllLiveNpcs().Count (every world's air +
        /// land + water + space + proximity population — Kaamo
        /// alone fields 200 air/land plus space/proximity NPCs)
        /// against the 200 cap, so the count was always over the
        /// cap, every wing broke out of its loop on the first
        /// pirate, and MarkWingLaunched had already run — the
        /// outposts were present but could never generate a
        /// single hostile. Quest pirates are a bounded set
        /// (5 wings x 4 + 15 entry = 35 max) on top of the
        /// ambient population, exactly like the Spectre squad
        /// rides on top of Nivelian traffic.</summary>
        private NpcAI SpawnPirate(Vector3 spawnPosition, bool entryWave)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return null;
            }
            float playerMaxHealth = 3000f;
            VehicleHealth playerHealth = gm.PlayerVehicle.GetComponent<VehicleHealth>();
            if (playerHealth != null && playerHealth.MaxHealth > 0f)
            {
                playerMaxHealth = playerHealth.MaxHealth;
            }
            VehicleId shipId = NpcSpawner.PickPirateShipId();
            GameObject npcObject = null;
            try
            {
                npcObject = VehicleBuilder.BuildVehicle(shipId, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KaamoPirateOutposts] Build failed for pirate vehicle (skipped): " + e.Message);
                return null;
            }
            if (npcObject == null)
            {
                return null;
            }
            npcObject.name = entryWave ? "KaamoEntryPirate" : "KaamoOutpostPirate";
            npcObject.transform.position = spawnPosition;
            npcObject.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            NpcAI npcAI = npcObject.GetComponent<NpcAI>();
            if (npcAI == null)
            {
                npcAI = npcObject.AddComponent<NpcAI>();
            }
            npcAI.Setup(spawnPosition, true, false, shipId,
                NpcAI.HullForNpcVehicle(shipId),
                NpcAI.HostileDamageFraction * playerMaxHealth);
            npcAI.ApplyDarkGlow(WorldId.Kaamo);
            npcAI.SetFaction(FactionId.Pirates);
            npcAI.OwningSpawner = NpcSpawner.InstanceFor(WorldId.Kaamo);
            npcAI.MarkSpaceNpc();
            npcAI.MarkKaamoQuestPirate();
            npcAI.StartHostile();
            s_livePirates.Add(npcAI);
            if (entryWave)
            {
                s_entryPirates.Add(npcAI);
            }
            return npcAI;
        }

        /// <summary>Called by an outpost when its HP reaches 0.
        /// Records the destroyed index (persisted) and drops it from
        /// the live list. The win check runs in Update.</summary>
        public void OnOutpostDestroyed(KaamoPirateOutpost outpost)
        {
            if (outpost == null)
            {
                return;
            }
            s_destroyedIndices.Add(outpost.Index);
            s_liveOutposts.Remove(outpost);
        }

        private void PruneDeadPirates()
        {
            for (int i = s_livePirates.Count - 1; i >= 0; i--)
            {
                NpcAI pirate = s_livePirates[i];
                if (pirate == null || pirate.CurrentState == NpcState.Dead)
                {
                    s_livePirates.RemoveAt(i);
                }
            }
            for (int i = s_entryPirates.Count - 1; i >= 0; i--)
            {
                NpcAI pirate = s_entryPirates[i];
                if (pirate == null || pirate.CurrentState == NpcState.Dead)
                {
                    s_entryPirates.RemoveAt(i);
                }
            }
        }

        private void CheckWin()
        {
            if (s_owned)
            {
                return;
            }
            if (s_destroyedIndices.Count < OutpostCount)
            {
                return;
            }
            if (s_livePirates.Count > 0)
            {
                return;
            }
            // All five outposts destroyed and every launched pirate
            // destroyed: the Kaamo Club is the player's.
            s_owned = true;
            s_everOwned = true;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("The Kaamo Club is yours!", 5f);
            }
            Debug.Log("[KaamoPirateOutposts] All outposts and pirates destroyed — Kaamo Club awarded to the player.");
        }

        /// <summary>Build #362 (Jesse): hangar toggle in the Kaamo
        /// station hangar ONLY — switch the club between OWNED and
        /// PIRATES PRESENT. Toggling to owned clears the outposts
        /// and pirates immediately; toggling to pirates-present
        /// restores all five outposts, their wings and the entry
        /// wave (respawned by Update on the next Kaamo-space
        /// frame, so clearing them re-awards the club as before).
        /// Storage is untouched either way: everything stored
        /// stays stored and stays accessible (StorageAccessGranted
        /// via EverOwned). State persists through the save hooks
        /// above (kaamoClubOwned / kaamoClubEverOwned /
        /// kaamoOutpostsDestroyed).
        ///
        /// Build #413 (Jesse 2026-12-18): the toggle can no longer
        /// claim the club for free — toggling from pirates-present
        /// to OWNED is refused until the user has destroyed the
        /// pirate outposts there (all five). Toggling back to
        /// pirates present stays free, as before.</summary>
        public static void SetClubOwned(bool owned)
        {
            Ensure();
            if (owned && !s_owned && OutpostsRemaining > 0)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "KAAMO CLUB — Destroy the pirate outposts first ("
                        + OutpostsRemaining + " of " + OutpostCount
                        + " remaining) before the club can be yours.", 4f);
                }
                Debug.Log("[KaamoPirateOutposts] Toggle to OWNED refused: "
                    + OutpostsRemaining + " outpost(s) still standing.");
                return;
            }
            if (owned)
            {
                s_owned = true;
                s_everOwned = true;
                s_destroyedIndices.Clear();
                for (int i = 0; i < OutpostCount; i++)
                {
                    s_destroyedIndices.Add(i);
                }
                ClearLiveOutpostsAndPirates();
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Kaamo Club: OWNED — pirates cleared.", 4f);
                }
            }
            else
            {
                s_owned = false;
                s_destroyedIndices.Clear();
                ClearLiveOutpostsAndPirates();
                if (s_instance != null)
                {
                    // Force the spawn check to run again and count
                    // the next Kaamo-space frame as a fresh entry,
                    // so the outposts AND the 15-pirate entry wave
                    // come back exactly as on entering Kaamo space.
                    s_instance.spawned = false;
                    s_instance.wasInKaamoSpace = false;
                    s_instance.stationPollTimer = 0f;
                }
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Kaamo Club: PIRATES PRESENT — your storage stays yours.", 4f);
                }
            }
            Debug.Log("[KaamoPirateOutposts] Hangar toggle -> "
                + (owned ? "OWNED" : "PIRATES PRESENT") + ".");
        }

        /// <summary>Build #413 (Jesse 2026-12-18): a new game
        /// starts with the Kaamo Club NOT owned — pirates present,
        /// all five outposts standing, never-owned (so docking is
        /// locked and storage locked, exactly as a first visit).
        /// Without this, StartNewGame kept the previous game's
        /// statics in memory and wrote them into the new save —
        /// the same carry-over class as the paint/wingman resets.
        /// Existing saves are untouched: loading still restores
        /// whatever that save holds.</summary>
        public static void ResetForNewGame()
        {
            Ensure();
            s_owned = false;
            s_everOwned = false;
            s_destroyedIndices.Clear();
            ClearLiveOutpostsAndPirates();
            if (s_instance != null)
            {
                s_instance.spawned = false;
                s_instance.wasInKaamoSpace = false;
                s_instance.stationPollTimer = 0f;
            }
        }

        private static void ClearLiveOutpostsAndPirates()
        {
            for (int i = 0; i < s_liveOutposts.Count; i++)
            {
                if (s_liveOutposts[i] != null)
                {
                    UnityEngine.Object.Destroy(s_liveOutposts[i].gameObject);
                }
            }
            for (int i = 0; i < s_livePirates.Count; i++)
            {
                if (s_livePirates[i] != null)
                {
                    UnityEngine.Object.Destroy(s_livePirates[i].gameObject);
                }
            }
            s_liveOutposts.Clear();
            s_livePirates.Clear();
            s_entryPirates.Clear();
        }

        /// <summary>Nearest live outpost inside a cone (primary aim
        /// assist, VehicleWeapon): same 15-degree / range gates as
        /// the asteroid assist. Null when none qualifies.</summary>
        public static KaamoPirateOutpost NearestLiveOutpostInArc(Vector3 origin, Vector3 dir, float range, float maxAngleDeg)
        {
            KaamoPirateOutpost best = null;
            float bestAngle = float.MaxValue;
            for (int i = 0; i < s_liveOutposts.Count; i++)
            {
                KaamoPirateOutpost outpost = s_liveOutposts[i];
                if (outpost == null || outpost.IsDestroyed)
                {
                    continue;
                }
                Vector3 toOutpost = outpost.transform.position - origin;
                float dist = toOutpost.magnitude;
                if (dist < 0.001f || dist > range)
                {
                    continue;
                }
                float angle = Vector3.Angle(dir, toOutpost / dist);
                if (angle > maxAngleDeg || angle >= bestAngle)
                {
                    continue;
                }
                best = outpost;
                bestAngle = angle;
            }
            return best;
        }

        /// <summary>Nearest live outpost to a point (missile cone
        /// acquisition, VehicleMissileSystem). Null when none is in
        /// range.</summary>
        public static KaamoPirateOutpost NearestLiveOutpost(Vector3 pos, float maxRange)
        {
            KaamoPirateOutpost best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < s_liveOutposts.Count; i++)
            {
                KaamoPirateOutpost outpost = s_liveOutposts[i];
                if (outpost == null || outpost.IsDestroyed)
                {
                    continue;
                }
                float dist = Vector3.Distance(outpost.transform.position, pos);
                if (dist > maxRange || dist >= bestDist)
                {
                    continue;
                }
                best = outpost;
                bestDist = dist;
            }
            return best;
        }
    }

}