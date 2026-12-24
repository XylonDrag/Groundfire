using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Mine gateway (2026-11-30, Jesse): a mine-shaft entrance in the
    /// CENTRE of the desert area with a gateway that takes the player
    /// to a whole new underground area (2000x2000 m), plus a return
    /// gateway back to the surface.
    ///
    /// ENTRANCE — (40, 0), desert centre, proven clear:
    ///   Nearest road is the eastern loop leg (IronFlats -> Rustport)
    ///   252 m away; the western leg 304 m, the southern leg 545 m.
    ///   Nearest town is Rustport 601 m away (IronFlats 751 m,
    ///   Dusthaven 877 m). The bridge approach (x = 0, z -550..-680)
    ///   is 552 m away; the oil rig (0, -850) 851 m. The Forest /
    ///   Savanna connectors branch at (-300, 0) / (300, 50), 340 m /
    ///   265 m away. All driveways branch 55 m from a town centre,
    ///   hundreds of metres away. The 40 m east offset from (0, 0)
    ///   is deliberate: the sky jump gate's cyan light column stands
    ///   at (0, 0) (JumpGateSystem.BuildLightColumn, radius 3 m) and
    ///   the headframe must not sit inside it.
    ///
    /// LAYOUT (metres, world space):
    ///   Surface entrance ... (40, ground, 0): a framed shaft mouth
    ///                           in the ground (dark pit + stone
    ///                           collar + amber rim lights) with a
    ///                           timber/steel headframe over it — four
    ///                           sloping legs, cross braces, top
    ///                           platform, sheave wheel, amber beacon.
    ///                           The mouth itself is the gateway.
    ///   Underground arrival . (0, -500, 0), yaw 90 deg — the centre
    ///                           junction of the underground tunnel
    ///                           grid (project contract, FIXED), floor
    ///                           y = -500. Arriving faces +X, straight
    ///                           at the return portal so it is found
    ///                           at once.
    ///   Return gateway ...... (14, -500, 0), a jumpgate ring
    ///                           (Jesse, 2026-11-30 — same cyan
    ///                           torus + energy disc as the space
    ///                           gates, at tunnel scale), facing -X
    ///                           (toward the centre). Deliberately
    ///                           14 m EAST of the arrival point with a
    ///                           3.5 m trigger: driving through the
    ///                           centre junction must NOT bounce the
    ///                           player back to the surface — only
    ///                           driving into the gate ring does.
    ///                           2026-12-01 (Jesse): clearly marked
    ///                           — a tall cyan light column through
    ///                           the ring (the sky gate's marker
    ///                           style) + bigger rim beacons, and a
    ///                           DEST / AUTO destination underground
    ///                           ("Mine Exit — Surface", see
    ///                           TargetLockSystem), so the HUD marks
    ///                           it with distance too.
    ///   Surface return ...... (40, ground, -20), yaw 0 deg — 20 m
    ///                           south of the shaft mouth, facing it;
    ///                           clear of the 5 m mouth trigger.
    ///   Underground area .... 2000x2000 m, x/z ±1000, floor -500.
    ///
    /// GATEWAY MECHANICS — the jump-gate transport pattern, reused:
    ///   Trigger volume (sphere + kinematic Rigidbody, same recipe
    ///   as JumpGateTrigger) -> RequestDescend/RequestReturn ->
    ///   5 s cooldown (same value as the jump gates) -> LoadingScreen
    ///   .Run() -> teleport -> HUD toast. Both directions use the
    ///   same pattern and the same cooldown. The return gateway
    ///   is a jumpgate ring (Jesse, 2026-11-30) — the space gates'
    ///   cyan torus + energy disc at tunnel scale — while the
    ///   shaft mouth itself stays amber timber/steel; the two
    ///   systems live 500 m apart vertically and the mine gate
    ///   only ever returns to the surface, so they cannot be
    ///   confused in use.
    ///
    /// DRIVE-ONLY (effectively): the surface trigger is a 5 m sphere
    /// centred 1.5 m above the ground at the shaft mouth. A driving
    /// vehicle rolls straight into it. A flying vehicle at the 14 m
    /// hover never reaches it — it must descend into the mouth
    /// (effectively landing into it) to trigger. Either way the
    /// arrival is always DRIVING: a flying entrant is landed first
    /// (ToggleFly), because the shaft is only 5 m wide. Once inside,
    /// the player can take off again — flying in the mine is allowed
    /// (build #68, 2026-12-03): FollowAir clamps the flyer to the
    /// fly band 2 m clear of the floor and the ceiling slab, and the
    /// tunnel clamp keeps it out of the rock. The return portal
    /// likewise lands a flying leaver first, on the surface arrival.
    ///
    /// GROUNDING — the world worker builds the underground
    /// ground-height in wave 2. Until then, and after:
    ///   * MineGateway.IsUnderground is the single source of truth,
    ///     set only by the two teleports (and the save restore).
    ///   * MineGateway.UndergroundHeightAt(x, z) is THE underground
    ///     ground-height function: flat -500 m now (the centre
    ///     junction floor). Wave 2 replaces its body with the
    ///     tunnel-grid height and every consumer picks it up.
    ///   * VehicleController routes the PLAYER through it in
    ///     FollowGround/FollowAir while IsUnderground; NPCs/raiders
    ///     never go underground and keep surface GroundHeight.At.
    ///   * Both teleports call VehicleController.SnapToGround(), so
    ///     the next FollowGround snaps onto the destination floor
    ///     instead of lerping 500 m through rock.
    ///   * A save made underground is detected on load (saved y <
    ///     -100 m) and restored underground, mirroring
    ///     JumpGateSystem's space-save restore — SpawnPlayerVehicle
    ///     would otherwise snap the vehicle to the surface terrain.
    ///
    /// NO terrain mesh is carved at the surface mouth in wave 1: the
    /// "opening" is a dark pit box sunk into the ground (no collider)
    /// under the headframe, and the trigger does the transport. If
    /// the world worker carves a real hole later, the collar/pit
    /// visuals sit on top of it unchanged.
    ///
    /// Created by GameManager.Start via Ensure(); idempotent — the
    /// GameObject is created once per scene load and survives nothing
    /// (statics are reset by the scene reload).
    /// </summary>
    public class MineGateway : MonoBehaviour
    {
        // --- layout constants (metres, world space) ---
        public static readonly Vector2 SurfaceEntranceXZ = new Vector2(40f, 0f);

        // Project contract (FIXED): underground arrival is the centre
        // junction of the tunnel grid, floor y = -500.
        public static readonly Vector3 UndergroundArrivalPosition = new Vector3(0f, -500f, 0f);
        public const float UndergroundArrivalYaw = 90f;

        // Return portal: 14 m east of the arrival point, facing the
        // centre. The offset is the design (see class doc): the
        // junction itself must stay a through-route.
        public static readonly Vector3 ReturnGatewayPosition = new Vector3(14f, -500f, 0f);
        public const float ReturnGatewayYaw = 270f;

        // Surface return: 20 m south of the shaft mouth, facing it.
        public static readonly Vector2 SurfaceReturnXZ = new Vector2(40f, -20f);
        public const float SurfaceReturnYaw = 0f;

        // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
        // the For() forms below still take a WorldId and offset
        // by it, but they are only ever called with Terran now —
        // there is no Vossk mine to mirror to. The Terran
        // statics above stay the canonical values.
        public static Vector2 SurfaceEntranceXZFor(WorldId world)
        {
            return SurfaceEntranceXZ + new Vector2(WorldData.WorldOffsetFor(world), 0f);
        }

        public static Vector3 UndergroundArrivalPositionFor(WorldId world)
        {
            return UndergroundArrivalPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 ReturnGatewayPositionFor(WorldId world)
        {
            return ReturnGatewayPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector2 SurfaceReturnXZFor(WorldId world)
        {
            return SurfaceReturnXZ + new Vector2(WorldData.WorldOffsetFor(world), 0f);
        }

        public const float UndergroundFloorY = -500f;
        public const float UndergroundHalfExtent = 1000f;

        // Same cooldown as the jump gates.
        public const float JumpCooldownSeconds = 5f;

        // Legacy-save heuristic bounds (build #515): a save made
        // before isUndergroundMine existed is a mine save only
        // when its y sits in the mine's own band — floor -500,
        // ceiling -488 (UndergroundMine), with a small margin
        // for the vehicle origin. The old test (Terran + y <=
        // -100) misread Terran water/deep station docks as mine
        // saves (Water Station pad y -1000, deep stations to
        // -25000): Jesse loaded docked at the Water Station and
        // LEAVE stuck him in the mine, because the docked
        // restore re-parked him on the water pad while
        // IsUnderground stayed true. Depth alone is never
        // enough — the ocean is deeper than the mine.
        private const float UndergroundSaveMinY = -510f;
        private const float UndergroundSaveMaxY = -480f;

        // Trigger sizes. Surface: 5 m sphere at the shaft mouth —
        // the 5x5 m opening. Return: 3.5 m sphere inside the portal
        // frame — only a deliberate drive-through fires it.
        // MineGatewayTrigger.Start reads these (it cannot read the
        // flag in Awake — see its comment).
        public const float SurfaceTriggerRadius = 5f;
        public const float ReturnTriggerRadius = 3.5f;

        public static bool IsUnderground { get; private set; }

        /// <summary>
        /// Underground ground height — THE function the world worker
        /// honours (see class doc). Delegates to UndergroundMine
        /// (the tunnel-grid height, flat -500 on the corridors).
        /// </summary>
        public static float UndergroundHeightAt(float x, float z)
        {
            return UndergroundMine.HeightAt(x, z);
        }

        public static bool IsInsideUndergroundArea(float x, float z)
        {
            return IsInsideUndergroundAreaFor(x, z, WorldId.Terran);
        }

        /// <summary>True when (x, z) is inside the given
        /// world's underground area (build #475: the full
        /// Terran land rect, x -3000..3000, z -700..3000).</summary>
        public static bool IsInsideUndergroundAreaFor(float x, float z, WorldId world)
        {
            float cx = WorldData.WorldOffsetFor(world);
            return x - cx >= UndergroundMine.MinX
                && x - cx <= UndergroundMine.MaxX
                && z >= UndergroundMine.MinZ
                && z <= UndergroundMine.MaxZ;
        }

        private static MineGateway instance;

        private bool jumpInProgress;
        private float jumpCooldownUntil;

        // Own material instances (pulsed in Update — never the shared
        // WorldMaterials cache, same rule as the jump-gate discs).
        // Lists, not singles: one pair per built entrance (Terran
        // only since build #202 — there is no Vossk mine anymore).
        private readonly System.Collections.Generic.List<Material> shaftGlowMats =
            new System.Collections.Generic.List<Material>();
        // 2026-12-07 (build #202 — Jesse: no mine in Vossk): the
        // shaft glow is amber, always — the Vossk green branch is
        // gone with the Vossk mine. Each pulsed material's world,
        // in the same order (Terran only now).
        private readonly System.Collections.Generic.List<WorldId> shaftGlowWorlds =
            new System.Collections.Generic.List<WorldId>();
        private readonly System.Collections.Generic.List<Material> returnDiscMats =
            new System.Collections.Generic.List<Material>();
        private readonly System.Collections.Generic.List<WorldId> returnDiscWorlds =
            new System.Collections.Generic.List<WorldId>();

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("MineGateway");
            instance = go.AddComponent<MineGateway>();
        }

        // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
        // EnsureVossk is deleted with the Vossk mine — the
        // gateway builds Terran only now. VosskWorld no longer
        // calls it.

        private void Awake()
        {
            instance = this;
            BuildSurfaceEntrance(WorldId.Terran);
            BuildReturnGateway(WorldId.Terran);

            if (GameManager.Instance != null)
            {
                GameManager.OnApplySaveData += OnApplySaveData;
                GameManager.OnBuildSaveData += OnBuildSaveData;
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
            GameManager.OnApplySaveData -= OnApplySaveData;
            GameManager.OnBuildSaveData -= OnBuildSaveData;
        }

        private void Update()
        {
            // Pulse the amber glow: the shaft light breathes slowly,
            // the return disc a little faster so the way home reads
            // as the live one. The Terran materials pulse together
            // (Terran only since build #202 — no Vossk mine).
            for (int i = 0; i < shaftGlowMats.Count; i++)
            {
                Material mat = shaftGlowMats[i];
                if (mat != null)
                {
                    float a = 0.30f + 0.12f * Mathf.Sin(Time.time * 1.2f);
                    mat.SetColor("_BaseColor", WorldTheme.ThemeColor(new Color(1.0f, 0.55f, 0.15f, a), shaftGlowWorlds[i]));
                }
            }
            for (int i = 0; i < returnDiscMats.Count; i++)
            {
                // 2026-12-05 (build #152): the shared helper —
                // textured discs pulse near-opaque, plain discs
                // keep the old faint pulse (0.22 / 0.10, identical).
                JumpGateSystem.PulseGateDisc(returnDiscMats[i], returnDiscWorlds[i], Time.time, 0f, 0.22f, 0.10f);
            }
        }

        /// <summary>Called by MineGatewayTrigger at the surface shaft mouth.</summary>
        public void RequestDescend(WorldId world)
        {
            if (jumpInProgress || Time.time < jumpCooldownUntil || IsUnderground)
            {
                return;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            jumpCooldownUntil = Time.time + JumpCooldownSeconds;
            StartCoroutine(JumpRoutine(false, world));
        }

        /// <summary>Called by MineGatewayTrigger at the underground return portal.</summary>
        public void RequestReturn(WorldId world)
        {
            if (jumpInProgress || Time.time < jumpCooldownUntil || !IsUnderground)
            {
                return;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            jumpCooldownUntil = Time.time + JumpCooldownSeconds;
            StartCoroutine(JumpRoutine(true, world));
        }

        private IEnumerator JumpRoutine(bool toSurface, WorldId world)
        {
            jumpInProgress = true;
            if (toSurface)
            {
                yield return StartCoroutine(LoadingScreen.Run(() => TeleportToSurface(world), "Climbing out of the mine…"));
            }
            else
            {
                yield return StartCoroutine(LoadingScreen.Run(() => TeleportUnderground(world), "Descending into the mine…"));
            }
            jumpInProgress = false;
        }

        private void TeleportUnderground(WorldId world)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            // Arrival is always driving: a flying entrant is landed
            // first (ToggleFly is a no-op if already driving). An
            // autopilot trip to a mine station resumes below
            // (TargetLockSystem's resume poll re-engages the tunnel
            // leg); any other autopilot trip ends here — it has no
            // route through rock. The player can take off again
            // once inside (build #68: flying in the mine is
            // allowed — the fly band, not a block, is what keeps
            // the flyer off the ceiling).
            if (vc.IsFlying)
            {
                vc.ToggleFly();
            }
            if (vc.IsAutopilotActive)
            {
                vc.DisengageAutopilot();
            }
            IsUnderground = true;
            vc.transform.position = UndergroundArrivalPositionFor(world);
            vc.transform.rotation = Quaternion.Euler(0f, UndergroundArrivalYaw, 0f);
            vc.SyncHeading();
            // Snap, don't lerp: the next FollowGround puts the
            // vehicle straight onto UndergroundHeightAt (-500 m)
            // instead of easing 500 m down through rock.
            vc.SnapToGround();
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Down the shaft — welcome to the mine", 4f);
            }
        }

        private void TeleportToSurface(WorldId world)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            // 2026-12-03 (build #68 — Jesse: fly in the mines): a
            // flyer coming up through the return portal lands first,
            // so the surface arrival is driving like every other
            // arrival — the surface return point is a ground point,
            // and a vehicle arriving there still flying would sit
            // at hover height over the desert instead of on it.
            if (vc.IsFlying)
            {
                vc.ToggleFly();
            }
            if (vc.IsAutopilotActive)
            {
                vc.DisengageAutopilot();
            }
            Vector2 returnXZ = SurfaceReturnXZFor(world);
            float groundY = TerrainGenerator.SampleHeight(returnXZ.x, returnXZ.y);
            IsUnderground = false;
            vc.transform.position = new Vector3(returnXZ.x, groundY, returnXZ.y);
            vc.transform.rotation = Quaternion.Euler(0f, SurfaceReturnYaw, 0f);
            vc.SyncHeading();
            // Snap onto the surface floor — same reason as the descent.
            vc.SnapToGround();
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Back on the surface — desert air", 4f);
            }
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 22 — Kahdor cross-world):
        /// a Kahdor jump out of the mine to a non-mine destination
        /// (same- or cross-world) leaves the underground state
        /// behind. The gateway funnel normally clears the flag,
        /// but a Kahdor arrival that is not a mine arrival never
        /// runs a funnel — without this, IsUnderground would stay
        /// true while the player drives on the surface (FLY
        /// blocked, DEST showing mine rows). No rendering is tied
        /// to the flag, so clearing it is just the bool.
        /// </summary>
        public static void ClearUnderground()
        {
            IsUnderground = false;
        }

        /// <summary>
        /// 2026-12-02 (Jesse): Kahdor jump — teleport the player
        /// to a mine station (or back to the surface return point)
        /// from anywhere. Same arrival shape as TeleportUnderground
        /// / TeleportToSurface (land first, drop the autopilot, set
        /// the flag, snap to the floor), but at the given pad
        /// instead of the centre junction / surface mouth. The
        /// caller must already have left dive mode (ExitDiveToFly)
        /// — a diving vehicle is not flying, so the land-first
        /// ToggleFly below would never run for it, and FollowDive
        /// would clamp it back to the water on the next frame.
        /// No loading screen and no toast here — the jump is
        /// instant, and KahdorJump toasts the arrival.
        /// </summary>
        public void TeleportPlayer(Vector3 position, float yaw, bool underground)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            // Arrival is always driving: a flying entrant is landed
            // first (this runs before the flag is set below). The
            // player can take off again once inside the mine
            // (build #68: flying in the mine is allowed).
            if (vc.IsFlying)
            {
                vc.ToggleFly();
            }
            if (vc.IsAutopilotActive)
            {
                vc.DisengageAutopilot();
            }
            IsUnderground = underground;
            vc.transform.position = position;
            vc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            vc.SyncHeading();
            // Snap, don't lerp: the next FollowGround puts the
            // vehicle straight onto the floor instead of easing
            // 500 m down through rock (or up through the surface).
            vc.SnapToGround();
        }

        /// <summary>Build #515: record the underground state in
        /// the save itself (see SaveData.isUndergroundMine), so
        /// a load never has to guess mine-vs-ocean from depth.
        /// hasUndergroundMineState marks the state as recorded;
        /// old saves lack both fields and use the strict legacy
        /// heuristic in OnApplySaveData.</summary>
        private void OnBuildSaveData(SaveData data)
        {
            if (data == null)
            {
                return;
            }
            data.isUndergroundMine = IsUnderground;
            data.hasUndergroundMineState = true;
        }

        /// <summary>Build #515: the three Terran mine-station
        /// garages — the only garages that are underground.
        /// GarageUI.CloseGarage uses this on LEAVE: leaving any
        /// other garage (Water Station included) clears a stuck
        /// IsUnderground instead of routing the undock through
        /// mine grounding/clamps.</summary>
        public static bool IsMineStationTown(TownId town)
        {
            return town == TownId.MineCentral
                || town == TownId.MineWestDrift
                || town == TownId.MineEastDrift;
        }

        private void OnApplySaveData(SaveData data)
        {
            // 2026-12-02 (build 16 world layer): same shape as the
            // space restore — the save's world is the source of
            // truth, checked BEFORE the position heuristic. A Vossk
            // mine save (y -500) must never restore into the Terran
            // mine.
            // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
            // a Vossk underground save no longer restores
            // underground — there is no Vossk mine to restore
            // into, so the player stays on the surface where the
            // load spawned them. Falls through to the non-Terran
            // return below.
            if (data == null)
            {
                return;
            }
            // 2026-12-08 (mine-flag cleanup): a load that does
            // not restore underground must clear a flag stuck
            // true in this session — otherwise the player stays
            // "underground" on the surface (and, via gate
            // transit, on other worlds). Every load path runs
            // through ApplySaveData: slot loads, the autosave
            // reload on death, the pause-menu load.
            // Build #515 (Jesse: docked at the Water Station,
            // leaving stuck him in the mine): decide mine-vs-
            // ocean properly. A save that recorded its state
            // (hasUndergroundMineState) is trusted exactly.
            // A legacy save is a mine save only in the mine's
            // own y band, inside the underground area, and not
            // docked at an underwater station — the old depth-
            // only test (y <= -100) read the Water Station pad
            // (y -1000) as the mine, and the docked restore
            // then re-parked the vehicle there with
            // IsUnderground still true. A legacy dock at a mine
            // station is underground whatever the exact y.
            bool dockedMineStation = data.dockedInHangar
                && IsMineStationTown(data.dockedGarageTown);
            bool dockedUnderwaterStation = data.dockedInHangar
                && WorldData.IsUnderwaterStation(data.dockedGarageTown);
            bool undergroundSave;
            if (data.currentWorld != WorldId.Terran || dockedUnderwaterStation)
            {
                undergroundSave = false;
            }
            else if (data.hasUndergroundMineState)
            {
                undergroundSave = data.isUndergroundMine || dockedMineStation;
            }
            else
            {
                undergroundSave = dockedMineStation
                    || (data.playerPosition.y >= UndergroundSaveMinY
                        && data.playerPosition.y <= UndergroundSaveMaxY
                        && IsInsideUndergroundAreaFor(
                            data.playerPosition.x, data.playerPosition.z,
                            WorldId.Terran));
            }
            if (!undergroundSave)
            {
                ClearUnderground();
                return;
            }
            // An underground save: the load spawned the vehicle at
            // SampleHeight on the surface — move it back down to the
            // saved underground spot, one frame after the spawn
            // finishes (same shape as JumpGateSystem's space restore).
            IsUnderground = true;
            StartCoroutine(RestoreUndergroundAfterLoad(data.playerPosition, data.playerRotationY, WorldId.Terran, data.isFlying));
        }

        private IEnumerator RestoreUndergroundAfterLoad(Vector3 savedPos, float savedYaw, WorldId world, bool wasFlying)
        {
            yield return null; // let ApplySaveData's SpawnPlayerVehicle finish
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                yield break;
            }
            Vector3 pos = savedPos;
            if (!IsInsideUndergroundAreaFor(pos.x, pos.z, world))
            {
                pos = UndergroundArrivalPositionFor(world);
            }
            if (wasFlying)
            {
                // 2026-12-03 (build #68 — Jesse: fly in the mines):
                // a save made flying underground restores FLYING, at
                // the saved altitude — clamped into the fly band (and
                // into the tunnels) so a save from a half-step past
                // a band edge can never restore inside the ceiling
                // slab or the rock. RestoreFlying sets the fly state
                // without the takeoff assist, so the vehicle holds
                // its altitude instead of rising to the hover.
                UndergroundMine.ClampToTunnels(ref pos);
                pos.y = Mathf.Clamp(savedPos.y, UndergroundMine.FlyBandMinY, UndergroundMine.FlyBandMaxY);
            }
            else
            {
                pos.y = UndergroundHeightAt(pos.x, pos.z);
                // A fresh spawn is grounded anyway; this is the same
                // guard as TeleportUnderground.
                if (vc.IsFlying)
                {
                    vc.ToggleFly();
                }
            }
            IsUnderground = true;
            vc.transform.position = pos;
            vc.transform.rotation = Quaternion.Euler(0f, savedYaw, 0f);
            vc.SyncHeading();
            vc.SnapToGround();
            if (wasFlying)
            {
                vc.RestoreFlying();
            }
        }

        // --- surface entrance ---

        private void BuildSurfaceEntrance(WorldId world)
        {
            Vector2 entranceXZ = SurfaceEntranceXZFor(world);
            float groundY = TerrainGenerator.SampleHeight(entranceXZ.x, entranceXZ.y);
            Vector3 centre = new Vector3(entranceXZ.x, groundY, entranceXZ.y);

            GameObject root = new GameObject("MineEntrance");
            root.transform.position = centre;

            // Stone collar: 4 boxes around a 5x5 m opening, 0.8 m
            // tall, 1 m thick — the framed mouth in the ground.
            Material stoneMat = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.42f, 0.38f, 0.33f), world), 0f, 0.6f);
            List<Matrix4x4> collar = new List<Matrix4x4>();
            collar.Add(Matrix4x4.TRS(new Vector3(0f, 0.4f, -3f), Quaternion.identity, new Vector3(7f, 0.8f, 1f)));
            collar.Add(Matrix4x4.TRS(new Vector3(0f, 0.4f, 3f), Quaternion.identity, new Vector3(7f, 0.8f, 1f)));
            collar.Add(Matrix4x4.TRS(new Vector3(-3f, 0.4f, 0f), Quaternion.identity, new Vector3(1f, 0.8f, 5f)));
            collar.Add(Matrix4x4.TRS(new Vector3(3f, 0.4f, 0f), Quaternion.identity, new Vector3(1f, 0.8f, 5f)));
            PropMeshUtil.CreateCombined("ShaftCollar", root.transform, PropMeshUtil.Cube,
                collar, stoneMat, false);

            // The pit itself: a near-black box sunk into the ground,
            // top just above the terrain so it reads as a hole. No
            // collider — the vehicle drives into it and the trigger
            // fires. (Wave 2 may carve a real hole; this sits on top
            // of it unchanged.)
            Material pitMat = WorldMaterials.Get(new Color(0.02f, 0.02f, 0.02f), 0f, 0.3f);
            List<Matrix4x4> pit = new List<Matrix4x4>();
            pit.Add(Matrix4x4.TRS(new Vector3(0f, -1.9f, 0f), Quaternion.identity, new Vector3(5f, 4f, 5f)));
            PropMeshUtil.CreateCombined("ShaftPit", root.transform, PropMeshUtil.Cube,
                pit, pitMat, false);

            // Amber glow disc at the bottom of the pit — the lit
            // shaft below. Horizontal, translucent, own material
            // instance (pulsed in Update).
            GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            glow.name = "ShaftGlow";
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, -3.4f, 0f);
            glow.transform.localScale = new Vector3(4.6f, 0.1f, 4.6f);
            UnityEngine.Object.Destroy(glow.GetComponent<Collider>());
            Material shaftGlow = JumpGateSystem.MakeTransparentUnlit(WorldTheme.ThemeColor(new Color(1.0f, 0.55f, 0.15f, 0.35f), world));
            glow.GetComponent<MeshRenderer>().sharedMaterial = shaftGlow;
            shaftGlowMats.Add(shaftGlow);
            shaftGlowWorlds.Add(world);

            // Headframe: four timber legs sloping inward from the
            // collar corners to a top platform 11 m up, cross braces
            // on both faces, a steel top beam, a sheave wheel and an
            // amber beacon on top. No colliders — the mouth must stay
            // drivable and the legs stand outside the 5 m opening.
            Material timberMat = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.45f, 0.32f, 0.18f), world), 0f, 0.6f);
            Material steelMat = WorldMaterials.Get(new Color(0.55f, 0.58f, 0.62f), 0.35f, 0.65f);
            List<Matrix4x4> legs = new List<Matrix4x4>();
            Vector3[] feet = new Vector3[]
            {
                new Vector3(-3.4f, 0f, -2.4f),
                new Vector3(3.4f, 0f, -2.4f),
                new Vector3(-3.4f, 0f, 2.4f),
                new Vector3(3.4f, 0f, 2.4f),
            };
            Vector3[] tops = new Vector3[]
            {
                new Vector3(-1.1f, 11f, -0.8f),
                new Vector3(1.1f, 11f, -0.8f),
                new Vector3(-1.1f, 11f, 0.8f),
                new Vector3(1.1f, 11f, 0.8f),
            };
            for (int i = 0; i < 4; i++)
            {
                legs.Add(PropMeshUtil.BeamMatrix(feet[i], tops[i], 0.7f, 0.7f));
            }
            // Cross braces: X on the north and south faces, one bar
            // across each east/west face at mid height.
            legs.Add(PropMeshUtil.BeamMatrix(new Vector3(-2.9f, 3f, -2.4f), new Vector3(2.9f, 8f, -2.4f), 0.45f, 0.45f));
            legs.Add(PropMeshUtil.BeamMatrix(new Vector3(2.9f, 3f, -2.4f), new Vector3(-2.9f, 8f, -2.4f), 0.45f, 0.45f));
            legs.Add(PropMeshUtil.BeamMatrix(new Vector3(-2.9f, 3f, 2.4f), new Vector3(2.9f, 8f, 2.4f), 0.45f, 0.45f));
            legs.Add(PropMeshUtil.BeamMatrix(new Vector3(2.9f, 3f, 2.4f), new Vector3(-2.9f, 8f, 2.4f), 0.45f, 0.45f));
            legs.Add(PropMeshUtil.BeamMatrix(new Vector3(-3.15f, 5.5f, 0f), new Vector3(3.15f, 5.5f, 0f), 0.4f, 0.4f));
            PropMeshUtil.CreateCombined("HeadframeLegs", root.transform, PropMeshUtil.Cube,
                legs, timberMat, false);

            // Top platform + sheave wheel (steel cylinder, axis
            // along X, so the wheel faces the approach) + beacon.
            List<Matrix4x4> top = new List<Matrix4x4>();
            top.Add(Matrix4x4.TRS(new Vector3(0f, 11.3f, 0f), Quaternion.identity, new Vector3(3.4f, 0.6f, 2.6f)));
            PropMeshUtil.CreateCombined("HeadframeTop", root.transform, PropMeshUtil.Cube,
                top, steelMat, false);
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "SheaveWheel";
            wheel.transform.SetParent(root.transform, false);
            wheel.transform.localPosition = new Vector3(0f, 12.4f, 0f);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(1.4f, 0.5f, 1.4f);
            UnityEngine.Object.Destroy(wheel.GetComponent<Collider>());
            wheel.GetComponent<MeshRenderer>().sharedMaterial = steelMat;

            Material beaconMat = WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(1.0f, 0.55f, 0.15f), world), false);
            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "HeadframeBeacon";
            beacon.transform.SetParent(root.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 13.6f, 0f);
            beacon.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            UnityEngine.Object.Destroy(beacon.GetComponent<Collider>());
            beacon.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;

            // Amber rim lights on the collar corners — the mouth is
            // findable at night.
            List<Matrix4x4> rim = new List<Matrix4x4>();
            rim.Add(Matrix4x4.TRS(new Vector3(-3.4f, 1.0f, -3.4f), Quaternion.identity, new Vector3(0.5f, 0.5f, 0.5f)));
            rim.Add(Matrix4x4.TRS(new Vector3(3.4f, 1.0f, -3.4f), Quaternion.identity, new Vector3(0.5f, 0.5f, 0.5f)));
            rim.Add(Matrix4x4.TRS(new Vector3(-3.4f, 1.0f, 3.4f), Quaternion.identity, new Vector3(0.5f, 0.5f, 0.5f)));
            rim.Add(Matrix4x4.TRS(new Vector3(3.4f, 1.0f, 3.4f), Quaternion.identity, new Vector3(0.5f, 0.5f, 0.5f)));
            PropMeshUtil.CreateCombined("ShaftRimLights", root.transform, PropMeshUtil.Cube,
                rim, beaconMat, false);

            // The gateway trigger: 5 m sphere at the mouth, 1.5 m
            // above the ground — a driving vehicle rolls into it.
            GameObject trigger = new GameObject("MineTrigger");
            trigger.transform.SetParent(root.transform, false);
            trigger.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            MineGatewayTrigger mt = trigger.AddComponent<MineGatewayTrigger>();
            mt.IsReturnGateway = false;
            mt.World = world;
        }

        // --- underground return gateway ---

        private void BuildReturnGateway(WorldId world)
        {
            GameObject root = new GameObject("MineReturnGateway");
            root.transform.position = ReturnGatewayPositionFor(world);
            root.transform.rotation = Quaternion.Euler(0f, ReturnGatewayYaw, 0f);

            // 2026-11-30 (Jesse): the way home — an energy disc
            // + rim beacons + tall light column at tunnel scale,
            // the disc centred 3.2 m up so its foot sits on the
            // -500 m floor and its crown clears the tunnel roof.
            // 2026-12-06 (build #196, Jesse — the black mesh back
            // on every jump gate): the torus ring that frames the
            // disc is restored, exactly as it was before build
            // #154 removed it — same geometry (3.2 m / 0.35 m),
            // same position, same material (the mid-grey silver
            // that reads dark in-game, no reflection probes).
            // The disc is the jump zone; the 3.5 m trigger sphere
            // below fires the return. Silver metallic ring, cyan
            // disc and beacons — the space gates' colours, so it
            // reads as a jumpgate.

            // 2026-11-30 (Jesse): jumpgate ring — the way home.
            // Same build as the space gates (torus ring + energy
            // disc + rim beacons), at tunnel scale: ring radius
            // 3.2 m centred 3.2 m up, so its foot sits on the
            // -500 m floor and its crown clears the tunnel roof.
            // The ring is visual only (no collider); the 3.5 m
            // trigger sphere below fires the return. Black
            // metallic ring (Build #411), cyan disc and beacons — the space
            // gates' colours, so it reads as a jumpgate.
            GameObject ring = new GameObject("ReturnGateRing");
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            MeshFilter ringMf = ring.AddComponent<MeshFilter>();
            ringMf.sharedMesh = JumpGateSystem.BuildTorusMesh(3.2f, 0.35f, 28, 10);
            MeshRenderer ringMr = ring.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = WorldMaterials.Get(new Color(0.02f, 0.02f, 0.025f), 0.35f, 0.65f); // Build #411 (Jesse: grey jump gate mesh to black everywhere) -- ring body black, sign/disc/glow colours kept

            // Cyan energy disc across the opening — the jump zone.
            // Own material instance, pulsed in Update.
            GameObject disc = new GameObject("ReturnDisc");
            disc.transform.SetParent(root.transform, false);
            disc.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            MeshFilter discMf = disc.AddComponent<MeshFilter>();
            discMf.sharedMesh = JumpGateSystem.BuildDiscMesh(2.85f, 32);
            MeshRenderer discMr = disc.AddComponent<MeshRenderer>();
            Material returnDisc = JumpGateSystem.MakeTransparentUnlit(WorldTheme.GateDiscColor(world, 0.25f));
            // 2026-12-05 (build #152 — jumpgate images as gate
            // visuals): the world's image on the mine return disc
            // too, so no gate is left on the old visual. A missing
            // texture leaves the plain coloured disc.
            JumpGateSystem.ApplyGateDiscTexture(returnDisc, world);
            discMr.sharedMaterial = returnDisc;
            returnDiscMats.Add(returnDisc);
            returnDiscWorlds.Add(world);

            // 4 rim beacons (emissive cyan), so the gate is
            // findable in the dark. 2026-12-01 (Jesse): the way
            // home must read from across the mine — these are
            // bigger than the space gates' beacons (0.55 m
            // spheres, not 0.35 m), and the column below carries
            // the long-range cue.
            Material beaconMat = WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(0.2f, 1.6f, 2.0f), world), false);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                float rad = a * Mathf.Deg2Rad;
                Vector3 bp = new Vector3(Mathf.Cos(rad) * 3.2f, 3.2f + Mathf.Sin(rad) * 3.2f, 0f);
                GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                beacon.name = "ReturnBeacon" + i;
                beacon.transform.SetParent(root.transform, false);
                beacon.transform.localPosition = bp;
                beacon.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
                UnityEngine.Object.Destroy(beacon.GetComponent<Collider>());
                beacon.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
            }

            // 2026-12-01 (Jesse): a tall cyan light column
            // through the gate, floor to ceiling — the ground
            // gate's own marker style (JumpGateSystem's light
            // column, tunnel scale: 12 m, the floor-to-ceiling
            // height, radius 1.2 m). The disc + beacons
            // read up close; the column reads down the whole
            // tunnel, and the HUD station label (the DEST list
            // entry) reads from anywhere in the mine. The root
            // sits at the portal (14, -500, 0), so local y 0 is
            // the floor and local y 12 is the ceiling (-488 m).
            // Alpha 0.10, a touch stronger than the sky gate's
            // 0.06 — the mine is dark and the column is small.
            // No collider: the column must never block the drive
            // through the disc.
            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            column.name = "ReturnGateColumn";
            column.transform.SetParent(root.transform, false);
            column.transform.localPosition = new Vector3(0f, 6f, 0f);
            column.transform.localScale = new Vector3(2.4f, 6f, 2.4f);
            UnityEngine.Object.Destroy(column.GetComponent<Collider>());
            column.GetComponent<MeshRenderer>().sharedMaterial =
                JumpGateSystem.MakeTransparentUnlit(WorldTheme.ThemeColor(new Color(0.2f, 0.8f, 1.0f, 0.10f), world));

            // The return trigger: 3.5 m sphere in the middle of the
            // disc, 3.2 m up — only a deliberate drive-through fires.
            GameObject trigger = new GameObject("MineReturnTrigger");
            trigger.transform.SetParent(root.transform, false);
            trigger.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            MineGatewayTrigger mt = trigger.AddComponent<MineGatewayTrigger>();
            mt.IsReturnGateway = true;
            mt.World = world;
        }
    }

    /// <summary>
    /// Trigger for a mine gateway. Same recipe as JumpGateTrigger
    /// (sphere + kinematic Rigidbody; the vehicle has none): fires
    /// when the player's vehicle enters the volume. The surface
    /// trigger is at ground level, so a flyer at hover height never
    /// reaches it — it must descend into the shaft mouth.
    /// </summary>
    public class MineGatewayTrigger : MonoBehaviour
    {
        public bool IsReturnGateway;

        // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
        // which world's gateway this trigger belongs to. Set by
        // the builder right after AddComponent (same timing as
        // IsReturnGateway — Start runs after both are set).
        // Terran only now.
        public WorldId World = WorldId.Terran;

        private MineGateway gateway;

        private void Awake()
        {
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            // Radius is set in Start(): Awake runs during
            // AddComponent, before the builder assigns
            // IsReturnGateway — reading the flag here would always
            // see false and give the return trigger the 5 m mouth
            // radius instead of its 3.5 m.
            col.radius = 5f;
            Rigidbody rb = gameObject.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
            }
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        private void Start()
        {
            // Radius matches the gateway this trigger belongs to:
            // 5 m at the surface mouth, 3.5 m in the return portal.
            SphereCollider col = gameObject.GetComponent<SphereCollider>();
            if (col != null)
            {
                col.radius = IsReturnGateway ? MineGateway.ReturnTriggerRadius : MineGateway.SurfaceTriggerRadius;
            }
            gateway = UnityEngine.Object.FindFirstObjectByType<MineGateway>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (gateway == null || GameManager.Instance == null)
            {
                return;
            }
            VehicleController vc = other.GetComponentInParent<VehicleController>();
            if (vc == null || vc != GameManager.Instance.PlayerVehicle)
            {
                return;
            }
            if (IsReturnGateway)
            {
                gateway.RequestReturn(World);
            }
            else
            {
                gateway.RequestDescend(World);
            }
        }
    }
}
