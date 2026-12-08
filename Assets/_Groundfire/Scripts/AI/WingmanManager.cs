// WingmanManager.cs — Groundfire (2026-12-08, build #262 — GoF2-style
// wingmen, Jesse: "purchase 3 to 100 wingmen and choose any race and or
// ships for the wingmen, wingmen will have options like and behave like
// Gof2 and a wingmen button like Gof2").
//
// Owns the LIVE wingman squad. The ROSTER is WingmanStore's job
// (SaveData.ownedWingmen, bought in the hangars, persisted by its save
// hooks); this file only owns live behaviour: spawn on hangar exit in
// Formation, order + gun state, death / respawn for a fee, and re-spawn
// on Khador jump / world change.
//
// Behaviour (design §4, GoF2-faithful, proposals implemented as
// proposals): launch on hangar exit in Formation around the player;
// default order Fire at will with Laser guns on entering a new area;
// follow through Khador jumps and world changes (re-spawn at the
// arrival point — they do not fly the corridor); follow through jump
// gates the same way; Attack my target uses the player's LockedNpc
// (idle until a lock exists); Secure next waypoint uses the player's
// current DEST / autopilot waypoint (idle until one is set); Fire at
// will engages any ship hostile to the player within 20 m; EMP
// paralyzes (no hull damage), Laser does normal damage; lasers + EMP
// only (no secondaries / turrets / equipment); do NOT enter the mine,
// do NOT follow below crush depth or into the Void lava sea (hold
// outside and rejoin on exit); land mode — fly above the player (air
// cover); water mode — hold at the surface above the dive point,
// except a submarine wingman ship dives with the player; wingmen never
// independently start a war the player has not started; a wingman shot
// by the player does not retaliate and does not turn hostile (but costs
// standing as destroying a neutral does — see NpcAI.Die).
//
// The actual steering / firing lives in NpcAI (wingman mode:
// MarkWingman + UpdateWingman); the spawn path lives in NpcSpawner
// (SpawnWingman). This file is the squad state + lifecycle only.
//
// Design: ~/workspace/gof2_ground/build262/BUILD262_NOTES.md.

using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>The five GoF2 wingman orders (design §1.3). One order
    /// for the whole live squad at once (design §5.2, PROPOSAL).</summary>
    public enum WingmanOrder { FireAtWill, AttackMyTarget, SecureWaypoint }

    /// <summary>Wingman guns (GoF2): Lasers do normal damage, EMP
    /// Blasters paralyze. Only one is active at a time.</summary>
    public enum WingmanGun { Laser, EMP }

    /// <summary>One live wingman: its roster entry (read-only here —
    /// alive/dead flips go through WingmanStore.SetWingmanAlive),
    /// its roster index (its Formation slot), its NpcAI (null while
    /// docked / dead), and whether it is currently alive.</summary>
    public class WingmanRuntime
    {
        public WingmanSaveData data;
        public int rosterIndex;
        public NpcAI ai;
        public bool alive;
    }

    public class WingmanManager : MonoBehaviour
    {
        public static WingmanManager Instance;
        public static WingmanOrder CurrentOrder = WingmanOrder.FireAtWill;
        public static WingmanGun CurrentGun = WingmanGun.Laser;

        /// <summary>Wingmen owned (SaveData.ownedWingmen.Count).</summary>
        public static int OwnedCount { get { return WingmanStore.OwnedCount; } }

        /// <summary>All live wingmen as NpcAI (for the radar — Worker D
        /// integration point; RadarScope plots live wingmen as green
        /// dots). Only runtimes with a live NpcAI are returned.</summary>
        public static List<NpcAI> GetLiveWingmen()
        {
            List<NpcAI> live = new List<NpcAI>();
            List<WingmanRuntime> runtimes = NpcSpawner.activeWingmen;
            for (int i = 0; i < runtimes.Count; i++)
            {
                WingmanRuntime r = runtimes[i];
                if (r != null && r.alive && r.ai != null)
                {
                    live.Add(r.ai);
                }
            }
            return live;
        }

        /// <summary>Wingmen currently live in the world.</summary>
        public static int LiveCount { get { return NpcSpawner.LiveWingmanCount; } }

        public static bool HasWingmen { get { return OwnedCount > 0; } }

        // Formation (design §4.1, PROPOSAL — loose default): a
        // golden-angle ring around the player, so slots never stack
        // even at 100 wingmen — a new ring every 12 wingmen, 6 m
        // wider per ring. Slot radius for rosterIndex i is
        // 18 + 6 * (i / 12) metres.
        private const int FormationRingSize = 12;
        private const float FormationBaseRadius = 18f;
        private const float FormationRadiusPerRing = 6f;
        private const float GoldenAngle = 2.399963f;
        // Hold-outside height (design §4.5): a launch while the
        // player is underground holds the squad on the surface
        // above the player, this far above the terrain.
        private const float SurfaceHoldHeight = 30f;

        private WorldId lastSeenWorld;
        private bool sawWorld;

        // Self-bootstrap (the DiveLights / CrushDepth pattern — no
        // scene edit): the squad state must exist before any save,
        // garage close, or world change touches it.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        public static WingmanManager EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }
            GameObject go = new GameObject("WingmanManager");
            DontDestroyOnLoad(go);
            return go.AddComponent<WingmanManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            // World-change poll: CurrentWorld flips at trip end (the
            // trip state machine owns the flip — GalaxyTravel doc), so
            // a Khador jump, a jump gate, or a manual corridor
            // crossing all land here, and the squad re-spawns at the
            // arrival point. GalaxyTravel.NotifyWorldChanged is the
            // explicit hook for the same event; either path works.
            WorldId world = GameManager.CurrentWorld;
            if (!sawWorld)
            {
                sawWorld = true;
                lastSeenWorld = world;
                return;
            }
            if (world != lastSeenWorld)
            {
                lastSeenWorld = world;
                OnWorldChanged();
            }
        }

        /// <summary>Formation slot for a roster index: golden-angle
        /// ring around the player at heightAbovePlayer. The slot is
        /// player-relative (forward / right), so the Formation turns
        /// with the player. Never underground: a launch while the
        /// player is in the mine holds the slot on the surface above
        /// the player instead (design §4.5).</summary>
        public static Vector3 FormationSlotFor(int rosterIndex, Vector3 playerPos,
            Vector3 playerForward, float heightAbovePlayer)
        {
            Vector3 flatForward = playerForward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, flatForward);
            float angle = rosterIndex * GoldenAngle;
            float radius = FormationBaseRadius
                + FormationRadiusPerRing * (rosterIndex / FormationRingSize);
            Vector3 slot = playerPos
                + flatForward * Mathf.Cos(angle) * radius
                + right * Mathf.Sin(angle) * radius
                + Vector3.up * heightAbovePlayer;
            if (MineGateway.IsUnderground)
            {
                slot.y = TerrainGenerator.SampleHeight(slot.x, slot.z) + SurfaceHoldHeight;
            }
            return slot;
        }

        /// <summary>Spawn on hangar exit, in Formation (GoF2: they
        /// follow on station exit). Idempotent: a live squad is not
        /// re-spawned. New area = default order Fire at will with
        /// Laser guns (GoF2, galaxian2me). Does not launch while the
        /// garage is open (the SetGarageHidden hook calls this on
        /// close) or with no player vehicle yet.</summary>
        public static void LaunchWingmen()
        {
            EnsureInstance();
            if (!HasWingmen)
            {
                return;
            }
            if (LiveCount > 0)
            {
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                return;
            }
            CurrentOrder = WingmanOrder.FireAtWill;
            CurrentGun = WingmanGun.Laser;
            NpcSpawner spawner = NpcSpawner.InstanceFor(GameManager.CurrentWorld)
                ?? NpcSpawner.Instance;
            if (spawner == null)
            {
                return;
            }
            List<WingmanSaveData> roster = WingmanStore.Roster;
            for (int i = 0; i < roster.Count; i++)
            {
                WingmanSaveData data = roster[i];
                if (data == null || !data.alive)
                {
                    continue;
                }
                WingmanRuntime runtime = new WingmanRuntime();
                runtime.data = data;
                runtime.rosterIndex = i;
                runtime.alive = true;
                spawner.SpawnWingman(runtime);
            }
        }

        /// <summary>Despawn on dock, keep the roster (GoF2: survivors
        /// keep names / faction through docking). The roster entries
        /// stay owned and alive; they launch again on the next hangar
        /// exit. Destroying the GameObjects reports no death
        /// (NpcAI.OnDestroy only unregisters health bars), so a dock
        /// never charges a respawn fee.</summary>
        public static void DockWingmen()
        {
            List<WingmanRuntime> live = NpcSpawner.activeWingmen;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                WingmanRuntime runtime = live[i];
                if (runtime != null && runtime.ai != null && runtime.ai.gameObject != null)
                {
                    Destroy(runtime.ai.gameObject);
                }
                if (runtime != null)
                {
                    runtime.ai = null;
                }
            }
            live.Clear();
        }

        /// <summary>Issue an order to ALL live wingmen at once
        /// (design §5.2, PROPOSAL). NpcAI reads CurrentOrder every
        /// frame, so no per-NPC push is needed.</summary>
        public static void IssueOrder(WingmanOrder order)
        {
            EnsureInstance();
            CurrentOrder = order;
        }

        /// <summary>Switch the squad's guns (GoF2: Use EMP blaster /
        /// Use Laser — only one shows at a time). NpcAI reads
        /// CurrentGun when it fires.</summary>
        public static void SetGun(WingmanGun gun)
        {
            EnsureInstance();
            CurrentGun = gun;
        }

        /// <summary>Re-spawn on Khador jump / world change (GoF2:
        /// wingmen follow via the Khador drive): the squad does not
        /// fly the corridor — it despawns in the old world and
        /// re-spawns in Formation at the arrival point, with the
        /// default order and guns (new area, design §4.2).</summary>
        public static void OnWorldChanged()
        {
            if (!HasWingmen)
            {
                return;
            }
            DockWingmen();
            LaunchWingmen();
        }

        /// <summary>Respawn a destroyed wingman for the fee (design
        /// §4.6, SETTLED by Jesse: respawn for a fee; fee + timing by
        /// Jewel's judgment on the short list — 2,500 cr, half the
        /// 5,000 buy price, paid immediately, wingman rejoins right
        /// away). Returns false when the index is bad or the player
        /// cannot afford it; true when the wingman is alive again
        /// (already alive costs nothing). The fee goes through
        /// GameManager.SpendCredits (the garage's own path) and the
        /// roster persists via the next save (WingmanStore save
        /// hooks), same as every other garage purchase — no
        /// immediate SaveGame, GarageUI buys do not do one either.
        /// An out-of-hangar respawn spawns into the live Formation
        /// immediately; docked, it launches with the squad on the
        /// next hangar exit.</summary>
        public static bool RespawnWingman(int rosterIndex)
        {
            EnsureInstance();
            List<WingmanSaveData> roster = WingmanStore.Roster;
            if (rosterIndex < 0 || rosterIndex >= roster.Count)
            {
                return false;
            }
            WingmanSaveData data = roster[rosterIndex];
            if (data == null)
            {
                return false;
            }
            if (data.alive)
            {
                return true;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null)
            {
                return false;
            }
            if (!gm.SpendCredits(WingmanStore.RespawnFee))
            {
                return false;
            }
            WingmanStore.SetWingmanAlive(rosterIndex, true);
            if (GarageUI.Instance == null || !GarageUI.Instance.IsOpen)
            {
                NpcSpawner spawner = NpcSpawner.InstanceFor(GameManager.CurrentWorld)
                    ?? NpcSpawner.Instance;
                if (spawner != null)
                {
                    WingmanRuntime runtime = new WingmanRuntime();
                    runtime.data = data;
                    runtime.rosterIndex = rosterIndex;
                    runtime.alive = true;
                    spawner.SpawnWingman(runtime);
                }
            }
            return true;
        }

        /// <summary>Called by NpcAI.Die for a wingman: mark the
        /// roster entry dead (it stays owned — respawn is for the
        /// fee, not automatic) and drop the runtime from the live
        /// list. No ambient respawn is scheduled (wingmen are not
        /// in the spawner's respawn queue).</summary>
        public static void OnWingmanDestroyed(WingmanRuntime w)
        {
            if (w == null)
            {
                return;
            }
            w.alive = false;
            if (w.data != null)
            {
                WingmanStore.SetWingmanAlive(w.rosterIndex, false);
            }
            w.ai = null;
            NpcSpawner.activeWingmen.Remove(w);
        }
    }
}
