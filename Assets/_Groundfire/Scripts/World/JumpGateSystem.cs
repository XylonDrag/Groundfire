using System;
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Jump gate + space environment (2026-11-29, Jesse): "Add a Jump
    /// Gate in the sky that when the user flies into it they will be
    /// transported to an all new space environment looking very much
    /// like Galaxy on Fire 2 with a space station that they can dock
    /// at that acts as a garage and showing the planet beneath it."
    /// And back: "The user can fly back through a jump gate in order
    /// to get back to the planet. To the ground."
    ///
    /// DESIGN — single scene, distant zone (NOT a second scene):
    /// the game is a single-scene build and the player vehicle, HUD,
    /// garage UI and save system all live in MainScene. A second
    /// scene would need all of that duplicated, plus a hand-written
    /// .unity file (fragile without the Editor). The space
    /// environment is therefore a distant zone in the same scene,
    /// 8 km east of the ground world: past the ground camera's far
    /// plane and fog range, so ground terrain can never be seen
    /// from space, and the planet (far edge ~4.8 km out) stays in
    /// view with the space far plane of 6000 m. The same fly
    /// controls drive the ship in space (VehicleController space
    /// mode: ground clamp replaced by a box around the station, no
    /// terrain follow, no landing — the return gate is the way
    /// home). Both jumps are covered by LoadingScreen.Run().
    ///
    /// LAYOUT (metres, world space):
    ///   Ground gate .... (0, 300, 0), ring radius 18 m, tube 3 m,
    ///                     vertical ring, yaw 225 deg (faces the
    ///                     Dusthaven spawn area, the usual approach).
    ///                     Findable by a cyan light column from the
    ///                     ground to the ring (visible from anywhere
    ///                     in the world) + the ring itself.
    ///   Space zone ...... centre (8000, 250, 0); play box
    ///                     X 7000..9000, Z -1000..+1000, Y 60..500.
    ///                     (2026-11-30, Jesse: space area = ground
    ///                     area — 2000x2000 m, the same 4 km² as the
    ///                     2000x2000 ground; same centre, same Y band.)
    ///   Arrival ......... (8000, 260, 280), yaw 180 deg — facing
    ///                     -Z, straight at the station.
    ///   Station ......... (8000, 250, 0); dock pad at (8000, 262, 0).
    ///   Return gate ..... (8250, 250, -180), ring radius 18 m,
    ///                     yaw -54 deg (faces the station).
    ///   Ground return ... (0, 300, -60), yaw 0 deg — flying, 60 m
    ///                     south of the ground gate, facing it; the
    ///                     player descends and lands to drive.
    ///   Planet .......... centre (8000, -2600, 0), radius 2200 m —
    ///                     surface 400 m below the station, plus a
    ///                     haze shell at radius 2260 m.
    ///   Stars ........... shell radius 3500 m around the station.
    ///
    /// SAVE COMPATIBILITY: a Terran space save is detected by
    /// position — the saved player position is in the space zone
    /// (x &gt; 4000). The save's world field (SaveData.currentWorld,
    /// build 16) is checked first: a Vossk save never takes this
    /// restore, so the position heuristic is now the fallback for
    /// Terran saves only (which includes every old save). A loaded
    /// space save spawns the player at the station, flying, in
    /// space mode.
    ///
    /// Created by GameManager.Start via Ensure(); idempotent — the
    /// GameObject is created once per scene load and survives nothing
    /// (statics are reset by the scene reload).
    /// </summary>
    public class JumpGateSystem : MonoBehaviour
    {
        // --- layout constants (metres, world space) ---
        public static readonly Vector3 GroundGatePosition = new Vector3(0f, 300f, 0f);
        public const float GroundGateYaw = 225f;

        public const float SpaceCenterX = 8000f;

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the same
        // positions mirrored at the +20,000 m X offset. The Terran
        // statics above stay the canonical Terran values; every
        // caller that can run in either world takes a WorldId and
        // reads the For() form.
        public static Vector3 GroundGatePositionFor(WorldId world)
        {
            return GroundGatePosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 ReturnGatePositionFor(WorldId world)
        {
            return ReturnGatePosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 StationPositionFor(WorldId world)
        {
            return StationPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 SpaceArrivalPositionFor(WorldId world)
        {
            return SpaceArrivalPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 GroundReturnPositionFor(WorldId world)
        {
            return GroundReturnPosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static float SpaceCenterXFor(WorldId world)
        {
            return SpaceCenterX + WorldData.WorldOffsetFor(world);
        }

        // 2026-12-02 (galaxy map, build 20 — inter-world gate):
        // the gate PAIR, one link, direction by player world.
        // Terran ring (8800, 250, -400) yaw 90° (facing east,
        // into the corridor); Vossk ring the exact mirror
        // (28800, 250, -400) yaw 270° (facing west). Clearances
        // (Terran): return gate (8250, 250, -180) ~592 m, moon
        // centre (8750, 0, 650) ~1051 m, station (8000, 250, 0)
        // ~894 m — all inside the space box. Traffic ships carry
        // NO colliders (SpaceEnvironment), so the ring needs no
        // lane clearance. Arrivals are 40 m from the destination
        // gate, facing it — arriving AT the centre would fire
        // its trigger (sphere r14) and jump the player straight
        // back; 40 m + the 5 s cooldown prevent that (same rule
        // as Kahdor's jumpgate arrival).
        public static readonly Vector3 InterWorldGatePosition = new Vector3(8800f, SpaceCenterY, -400f);
        public const float InterWorldGateYaw = 90f;

        public static Vector3 InterWorldGatePositionFor(WorldId world)
        {
            return InterWorldGatePosition + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static float InterWorldGateYawFor(WorldId world)
        {
            return world == WorldId.Vossk ? 270f : InterWorldGateYaw;
        }

        public static Vector3 InterWorldGateArrivalPositionFor(WorldId world)
        {
            // 40 m short of the gate, on the ring's axis, facing
            // it: gate − 40 * forward(yaw). Terran (8760, 250,
            // -400) yaw 90°; Vossk (28840, 250, -400) yaw 270°.
            float yaw = InterWorldGateYawFor(world);
            Vector3 forward = new Vector3(
                Mathf.Sin(yaw * Mathf.Deg2Rad), 0f,
                Mathf.Cos(yaw * Mathf.Deg2Rad));
            return InterWorldGatePositionFor(world) - forward * 40f;
        }

        public static float InterWorldGateArrivalYawFor(WorldId world)
        {
            return InterWorldGateYawFor(world);
        }
        public const float SpaceCenterY = 250f;
        // 2026-11-30 (Jesse): space area = ground area — 600 -> 1000
        // (play box X 7000..9000, Z ±1000: 2000x2000 m, the same 4 km²
        // as the 2000x2000 ground). Same centre, same Y band 60..500.
        public const float SpaceHalfExtent = 1000f;
        public const float SpaceMinY = 60f;
        public const float SpaceMaxY = 500f;

        public static readonly Vector3 StationPosition = new Vector3(SpaceCenterX, SpaceCenterY, 0f);
        public static readonly Vector3 SpaceArrivalPosition = new Vector3(SpaceCenterX, 260f, 280f);
        public const float SpaceArrivalYaw = 180f;

        public static readonly Vector3 ReturnGatePosition = new Vector3(SpaceCenterX + 250f, SpaceCenterY, -180f);
        public const float ReturnGateYaw = -54f;

        public static readonly Vector3 GroundReturnPosition = new Vector3(0f, 300f, -60f);
        public const float GroundReturnYaw = 0f;

        public const float GateRingRadius = 18f;
        public const float GateTubeRadius = 3f;

        // A save is a space save when the saved position is in the
        // space zone. The ground world spans x -980..+980, so 4000
        // is unambiguous.
        private const float SpaceZoneMinX = 4000f;

        public static bool IsInSpace { get; private set; }

        private static JumpGateSystem instance;

        private bool jumpInProgress;
        private float jumpCooldownUntil;

        // Ground rendering state, captured at jump-out, restored at
        // jump-back (RenderSettings + camera). The day/night cycle
        // is frozen in space and resumed on return.
        private bool savedStateValid;
        private Material savedSkybox;
        private bool savedFog;
        private Color savedFogColor;
        private float savedFogStart;
        private float savedFogEnd;
        private Color savedAmbientSky;
        private Color savedAmbientEquator;
        private Color savedAmbientGround;
        private CameraClearFlags savedClearFlags;
        private Color savedBackgroundColor;
        private float savedFarClipPlane;

        private Material groundGateDiscMat;
        private Material vosskGateDiscMat;

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("JumpGateSystem");
            instance = go.AddComponent<JumpGateSystem>();
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the Vossk
        // ground gate + light column, built lazily by
        // VosskWorld.EnsureBuilt (build 3 wires it behind the first
        // travel). The return gate, station and moon live in
        // SpaceEnvironment.EnsureVossk. Same yaw and geometry as
        // Terran — the Vossk gate faces the Vossk Dusthaven spawn
        // the same way the Terran gate faces Terran Dusthaven.
        private static bool s_vosskBuilt;

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[JumpGateSystem] EnsureVossk called before Ensure — building the Terran system first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            Vector3 vosskGate = GroundGatePositionFor(WorldId.Vossk);
            BuildGate(vosskGate, GroundGateYaw, "JumpGateGroundVossk", false, out instance.vosskGateDiscMat, WorldId.Vossk);
            instance.BuildLightColumn(vosskGate, vosskGate.y, WorldId.Vossk);
            s_vosskBuilt = true;
        }

        private void Awake()
        {
            instance = this;

            // Ground gate: vertical ring at 300 m + cyan column to
            // the ground so it can be found from anywhere.
            BuildGate(GroundGatePosition, GroundGateYaw, "JumpGateGround", false, out groundGateDiscMat);
            BuildLightColumn(GroundGatePosition, GroundGatePosition.y);

            // Space environment (station, planet, stars, traffic,
            // return gate, dock zone) builds itself.
            SpaceEnvironment.Ensure();

            // 2026-11-30 (Jesse): the moon — MoonStation (dockable
            // garage on the landing plain), MoonLander (the parked
            // lander, static scenery) and MoonNpcSpawner (the
            // rover/hauler NPCs on the plain) build themselves the
            // same way; the moon body itself is built by
            // SpaceEnvironment. The old ambient MoonTraffic
            // population is gone — the rovers are NPCs now.
            MoonStation.Ensure();
            MoonLander.Ensure();
            MoonNpcSpawner.Ensure();

            if (GameManager.Instance != null)
            {
                GameManager.OnApplySaveData += OnApplySaveData;
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
            GameManager.OnApplySaveData -= OnApplySaveData;
        }

        private void Update()
        {
            // Pulse the ground gates' discs (own material instances
            // — not the shared WorldMaterials cache, so the pulse
            // touches nothing else; the return gates' discs are
            // pulsed by SpaceEnvironment).
            if (groundGateDiscMat != null)
            {
                float a = 0.20f + 0.12f * Mathf.Sin(Time.time * 1.6f);
                groundGateDiscMat.SetColor("_BaseColor", WorldTheme.GateDiscColor(WorldId.Terran, a));
            }
            if (vosskGateDiscMat != null)
            {
                float a = 0.20f + 0.12f * Mathf.Sin(Time.time * 1.6f);
                vosskGateDiscMat.SetColor("_BaseColor", WorldTheme.GateDiscColor(WorldId.Vossk, a));
            }

            // Safety net: a fresh New Game spawns grounded at
            // PlayerSpawn while the static flag could still be set
            // (statics survive a scene reload within the same run).
            // If the player is grounded inside either world's ground
            // rect, drop back to ground mode. (2026-12-02, build 18:
            // the old Terran-only |x| < 980 test never fired at
            // x ≈ 20000, so a Vossk player landing below the pad
            // would have stayed flagged in-space.)
            if (!IsInSpace)
            {
                return;
            }
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null || vc.IsFlying)
            {
                return;
            }
            Vector3 p = vc.transform.position;
            float centreX = WorldData.WorldOffsetFor(WorldData.WorldForX(p.x));
            if (p.y < 50f
                && Mathf.Abs(p.x - centreX) < WorldData.WorldHalfSize
                && Mathf.Abs(p.z) < WorldData.WorldHalfSize)
            {
                IsInSpace = false;
                RestoreGroundRendering();
            }
        }

        /// <summary>Called by JumpGateTrigger when the player flies into a ring.</summary>
        public void RequestJump(bool toGround, WorldId world)
        {
            if (jumpInProgress || Time.time < jumpCooldownUntil)
            {
                return;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            // Gates are in the air — only a flying player can jump.
            if (!GameManager.Instance.PlayerVehicle.IsFlying)
            {
                return;
            }
            jumpCooldownUntil = Time.time + 5f;
            StartCoroutine(JumpRoutine(toGround, world));
        }

        private IEnumerator JumpRoutine(bool toGround, WorldId world)
        {
            jumpInProgress = true;
            if (toGround)
            {
                yield return StartCoroutine(LoadingScreen.Run(() => TeleportToGround(world), "Jumping home…"));
            }
            else
            {
                yield return StartCoroutine(LoadingScreen.Run(() => TeleportToSpace(world), "Jumping to orbit…"));
            }
            jumpInProgress = false;
        }

        private void TeleportToSpace(WorldId world)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            CaptureGroundRendering();
            IsInSpace = true;
            vc.transform.position = SpaceArrivalPositionFor(world);
            vc.transform.rotation = Quaternion.Euler(0f, SpaceArrivalYaw, 0f);
            vc.SyncHeading();
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): a diving vehicle teleported here would keep
            // FollowDive clamping y to the trench floor. Exit the
            // dive in the same frame as the teleport (see
            // VehicleController.ExitDiveToFly) — no-op unless diving.
            vc.ExitDiveToFly();
            ApplySpaceRendering();
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Welcome to orbit — dock at the station", 4f);
            }
        }

        private void TeleportToGround(WorldId world)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            IsInSpace = false;
            vc.transform.position = GroundReturnPositionFor(world);
            vc.transform.rotation = Quaternion.Euler(0f, GroundReturnYaw, 0f);
            vc.SyncHeading();
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): same dive exit as TeleportToSpace — a dive
            // state must never survive a teleport (no-op unless
            // diving; the gate itself needs flying to fire).
            vc.ExitDiveToFly();
            RestoreGroundRendering();
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Back on the planet — land and drive", 4f);
            }
        }

        /// <summary>Called by JumpGateTrigger when the player flies
        /// through an inter-world gate ring. Direction is read
        /// from the player's CURRENT world, not from the ring
        /// (plan §5a): Terran → Vossk, Vossk → Terran — one link,
        /// bidirectional, the same gate both ways. A player who
        /// flew to the "wrong" ring manually through the corridor
        /// still arrives in the other world. Same guards as
        /// RequestJump (jump in progress, 5 s cooldown, flying)
        /// plus IsInSpace — the rings only exist in space.
        /// The destination world builds lazily first (the Terran
        /// ring exists from startup, so the player can reach it
        /// before ever travelling — same shape as the map trip's
        /// BuildVosskThenTravel).</summary>
        public void RequestInterWorldJump()
        {
            if (jumpInProgress || Time.time < jumpCooldownUntil)
            {
                return;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            if (!GameManager.Instance.PlayerVehicle.IsFlying || !IsInSpace)
            {
                return;
            }
            WorldId destination = GameManager.CurrentWorld == WorldId.Vossk
                ? WorldId.Terran
                : WorldId.Vossk;
            jumpCooldownUntil = Time.time + 5f;
            StartCoroutine(InterWorldJumpRoutine(destination));
        }

        /// <summary>
        /// 2026-12-04 (build 89): a Kahdor gate-row arrival lands
        /// 40 m short of the destination ring facing it — without
        /// this re-arm the ship flies into the r14 trigger with an
        /// expired cooldown and jumps straight back to the origin
        /// world (the v88 bounce after a Kahdor gate jump: the
        /// gate's own arrival re-arms 10 s, but Kahdor's gate-row
        /// arrival never did). Same 10 s as the gate's own arrival
        /// re-arm (covers approaches down to 2.6 m/s).
        /// </summary>
        public static void RearmInterWorldCooldown()
        {
            if (instance != null)
            {
                instance.jumpCooldownUntil = Time.time + 10f;
            }
        }

        // 2026-12-02 (build 24 — the Vossk build hang): the build
        // runs one builder per frame through RunAsync, so the bar
        // moves and the game never sits frozen on one frame; a
        // failed builder stops the build with its name in
        // LastBuildError, and the jump is refused instead of
        // teleporting into a half-built world. jumpInProgress is
        // reset in the finally — the old code left it stuck true
        // forever when the build coroutine died, so the gate
        // never worked again until restart.
        private IEnumerator InterWorldJumpRoutine(WorldId destination)
        {
            jumpInProgress = true;
            try
            {
                if (destination == WorldId.Vossk && !VosskWorld.IsBuilt)
                {
                    Debug.Log("[JumpGateSystem] Inter-world jump requested: building Vossk homeworld");
                    yield return StartCoroutine(LoadingScreen.RunAsync(
                        VosskWorld.EnsureBuiltAsync(), "Building the Vossk homeworld…"));
                    // 2026-12-04 (build 89): the build failure
                    // used to die silently — RunAsync rethrew out
                    // of the yield and this check never ran, so the
                    // player sat in Terran with no toast (the v88
                    // bounce). RunAsync now records the failure in
                    // LoadingScreen.LastError instead of
                    // propagating, and the build records builder +
                    // exception in LastBuildError — either way the
                    // jump is refused with the failure named.
                    string buildError = VosskWorld.LastBuildError ?? LoadingScreen.LastError;
                    if (buildError != null)
                    {
                        // 2026-12-04 (build 84): name the failing
                        // builder in the toast — "Couldn't build
                        // the Vossk homeworld (Terrain)" tells the
                        // next device test exactly which builder
                        // throws on the phone, instead of leaving
                        // the gate dead with no diagnosis. The
                        // toast is 4 s now so the builder name can
                        // actually be read. (Build 89: the toast
                        // now names the exception too — "Terrain:
                        // NullReferenceException: …".)
                        Debug.LogError("[JumpGateSystem] Vossk build failed: " + buildError);
                        VosskTravelLog.RecordBuildFailure("Gate", buildError);
                        ShowJumpRefusedToast("Couldn't build the Vossk homeworld ("
                            + buildError + ")", 8f);
                        yield break;
                    }
                    Debug.Log("[JumpGateSystem] Vossk homeworld built");
                }
                Debug.Log("[JumpGateSystem] Teleporting to " + destination);
                // 2026-12-04 (build 89): Run swallows work
                // exceptions, so a teleport throw used to vanish
                // with the player still in Terran and no
                // diagnosis. Drive it through a checked lambda:
                // on failure, roll the world back (the teleport
                // sets CurrentWorld first) and refuse with the
                // exception named — the player stays safely in
                // the origin world, never half-jumped.
                WorldId origin = GameManager.CurrentWorld;
                System.Exception teleportError = null;
                yield return StartCoroutine(LoadingScreen.Run(() =>
                {
                    try
                    {
                        TeleportInterWorld(destination);
                    }
                    catch (System.Exception e)
                    {
                        teleportError = e;
                    }
                }, "Jumping to the " + GalaxyTravel.DisplayName(destination) + "…"));
                if (teleportError != null)
                {
                    Debug.LogError("[JumpGateSystem] Inter-world teleport failed: "
                        + LoadingScreen.FormatError(teleportError));
                    Debug.LogException(teleportError);
                    if (GameManager.CurrentWorld != origin)
                    {
                        GameManager.CurrentWorld = origin;
                    }
                    VosskTravelLog.RecordTeleportFailure("Gate", destination, teleportError);
                    ShowJumpRefusedToast("Couldn't jump to the "
                        + GalaxyTravel.DisplayName(destination) + " ("
                        + LoadingScreen.FormatError(teleportError) + ")", 8f);
                    yield break;
                }
                VosskTravelLog.RecordArrived("Gate", destination);
            }
            finally
            {
                jumpInProgress = false;
            }
        }

        /// <summary>The refusal toast, guarded: a toast failure
        /// (a torn-down HUD) must never kill the jump routine —
        /// the failure itself is already in the log.</summary>
        private static void ShowJumpRefusedToast(string message, float seconds)
        {
            try
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(message, seconds);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[JumpGateSystem] Refusal toast failed: "
                    + LoadingScreen.FormatError(e));
            }
        }

        private void TeleportInterWorld(WorldId destination)
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                // 2026-12-04 (build #105): a silent return here
                // reported success while the player never moved —
                // the checked lambda in InterWorldJumpRoutine
                // only records a throw. Fail loudly instead, so
                // the routine rolls back and names it.
                throw new System.InvalidOperationException("no player vehicle");
            }
            // Set the world BEFORE the teleport (same-frame
            // ordering, like Kahdor's mode-first rule): the space
            // clamp, the lists and the markers all read
            // CurrentWorld. Space to space — IsInSpace stays true
            // and no rendering swap runs (the space rendering is
            // the same black for both worlds).
            GameManager.CurrentWorld = destination;
            // The ring was the autopilot's final waypoint — the
            // jump IS the arrival. Drop the autopilot (and so the
            // station lock, via SyncStationLock) so it never
            // steers the player back across the corridor to the
            // origin ring. The ground/return jumps keep theirs —
            // their gate leg is designed to survive the jump.
            vc.DisengageAutopilot();
            vc.transform.position = InterWorldGateArrivalPositionFor(destination);
            vc.transform.rotation = Quaternion.Euler(0f, InterWorldGateArrivalYawFor(destination), 0f);
            vc.SyncHeading();
            // 2026-12-04 (build 83 — Jesse: the gate bounces back
            // to Terran): the 5 s cooldown was armed in
            // RequestInterWorldJump BEFORE the async Vossk build,
            // which runs one builder per frame and takes well over
            // 5 s on a phone, so it had already expired on
            // arrival; the ship then flew into the r14 trigger 40 m
            // ahead (facing the ring) and jumped straight back.
            // Re-arm it at arrival so the player cannot re-trigger
            // after arriving. The RequestInterWorldJump
            // arming stays — it guards double-taps during the
            // build. Gate positions and arrival offsets unchanged.
            // 2026-12-04 (build 84): 5 s only covers approaches
            // faster than 5.2 m/s for the 26 m to the trigger
            // (40 m arrival minus the r14 sphere) — a slow
            // approach still re-fired after the cooldown expired.
            // 10 s covers down to 2.6 m/s, a near-hover; a
            // deliberate return through the ring after 10 s still
            // jumps back, as designed (the gate is bidirectional).
            jumpCooldownUntil = Time.time + 10f;
            if (HUD.Instance != null)
            {
                HUD.Instance.ShowMessage("Welcome to the " + GalaxyTravel.DisplayName(destination), 3f);
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): Kahdor jump — the one teleport
        /// funnel for the portal jump. Same shape as
        /// TeleportToSpace / TeleportToGround (rendering swap +
        /// position + rotation + SyncHeading), but at the caller's
        /// pad instead of the gate arrival points. toSpace flips
        /// the space rendering exactly once, and only when the
        /// side actually changes — jumping between two ground
        /// pads, or two space pads, never touches it. The caller
        /// has already set the mode (flying / grounded / diving);
        /// this only moves the vehicle. No loading screen and no
        /// toast here — the jump is instant, and KahdorJump toasts
        /// the arrival.
        /// </summary>
        public static void TeleportPlayer(Vector3 position, float yaw, bool toSpace)
        {
            Ensure();
            if (instance == null)
            {
                return;
            }
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            if (toSpace && !IsInSpace)
            {
                instance.CaptureGroundRendering();
                IsInSpace = true;
                vc.transform.position = position;
                vc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                vc.SyncHeading();
                instance.ApplySpaceRendering();
            }
            else if (!toSpace && IsInSpace)
            {
                IsInSpace = false;
                vc.transform.position = position;
                vc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                vc.SyncHeading();
                instance.RestoreGroundRendering();
            }
            else
            {
                vc.transform.position = position;
                vc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                vc.SyncHeading();
            }
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): same dive exit as TeleportToSpace — a dive
            // state must never survive a teleport (no-op unless
            // diving).
            vc.ExitDiveToFly();
        }

        private void OnApplySaveData(SaveData data)
        {
            // 2026-12-02 (build 16 world layer): the save's world
            // is the source of truth, checked BEFORE the position
            // heuristic. A Vossk save must never take the Terran
            // space restore — a Vossk GROUND save sits at x ~20000,
            // past SpaceZoneMinX, and would otherwise load the
            // player at the Terran station, flying.
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): a
            // Vossk space save restores to the Vossk station. The
            // Vossk station box is x 27000–29000 and the Vossk
            // ocean's east edge is 25000, so anything past 26000
            // is unambiguously Vossk space.
            if (data == null)
            {
                return;
            }
            if (data.currentWorld == WorldId.Vossk && data.playerPosition.x > 26000f)
            {
                IsInSpace = true;
                StartCoroutine(RestoreSpaceAfterLoad(WorldId.Vossk));
                return;
            }
            if (data.currentWorld != WorldId.Terran || data.playerPosition.x <= SpaceZoneMinX)
            {
                return;
            }
            // A space save: the load spawned the vehicle at
            // SampleHeight in the space zone (ground mode, not
            // flying) — move it to the station, flying, in space
            // mode, one frame after the spawn finishes.
            IsInSpace = true;
            StartCoroutine(RestoreSpaceAfterLoad(WorldId.Terran));
        }

        private IEnumerator RestoreSpaceAfterLoad(WorldId world)
        {
            yield return null; // let ApplySaveData's SpawnPlayerVehicle finish
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                yield break;
            }
            CaptureGroundRendering();
            IsInSpace = true;
            vc.transform.position = SpaceArrivalPositionFor(world);
            vc.transform.rotation = Quaternion.Euler(0f, SpaceArrivalYaw, 0f);
            vc.SyncHeading();
            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): exit the dive BEFORE the ToggleFly check
            // below — ToggleFly refuses while diving, so a loaded
            // dive state would otherwise strand the player with
            // neither mode. No-op unless diving.
            vc.ExitDiveToFly();
            if (!vc.IsFlying)
            {
                vc.ToggleFly();
            }
            ApplySpaceRendering();
        }

        // --- rendering swaps ---

        private void CaptureGroundRendering()
        {
            savedSkybox = RenderSettings.skybox;
            savedFog = RenderSettings.fog;
            savedFogColor = RenderSettings.fogColor;
            savedFogStart = RenderSettings.fogStartDistance;
            savedFogEnd = RenderSettings.fogEndDistance;
            savedAmbientSky = RenderSettings.ambientSkyColor;
            savedAmbientEquator = RenderSettings.ambientEquatorColor;
            savedAmbientGround = RenderSettings.ambientGroundColor;
            Camera cam = Camera.main;
            if (cam != null)
            {
                savedClearFlags = cam.clearFlags;
                savedBackgroundColor = cam.backgroundColor;
                savedFarClipPlane = cam.farClipPlane;
            }
            savedStateValid = true;
        }

        private void ApplySpaceRendering()
        {
            // No skybox — the star shell + planet are the sky.
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientSkyColor = new Color(0.05f, 0.06f, 0.12f);
            RenderSettings.ambientEquatorColor = new Color(0.04f, 0.05f, 0.10f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.04f);
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                // Ground terrain is ~7 km away; the planet's far
                // edge is ~4.8 km — 6000 keeps the planet, hides
                // the ground world.
                cam.farClipPlane = 6000f;
            }
            // Freeze the day/night cycle in space — it only knows
            // how to paint the ground sky. It resumes on return.
            DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
            if (cycle != null)
            {
                cycle.enabled = false;
            }
            // 2026-12-02 (build #37, Jesse): the far clip plane
            // (6000 m) never hid the ground world — the ocean
            // reaches x 5000 (2-3 km from any space position) and
            // the terrain x 3300 (3.7-4.7 km). Hide the land-side
            // roots outright while in space.
            SpaceVisibility.SetSpaceMode(true);
        }

        private void RestoreGroundRendering()
        {
            if (savedStateValid)
            {
                RenderSettings.skybox = savedSkybox;
                RenderSettings.fog = savedFog;
                RenderSettings.fogColor = savedFogColor;
                RenderSettings.fogStartDistance = savedFogStart;
                RenderSettings.fogEndDistance = savedFogEnd;
                RenderSettings.ambientSkyColor = savedAmbientSky;
                RenderSettings.ambientEquatorColor = savedAmbientEquator;
                RenderSettings.ambientGroundColor = savedAmbientGround;
                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.clearFlags = savedClearFlags;
                    cam.backgroundColor = savedBackgroundColor;
                    cam.farClipPlane = savedFarClipPlane;
                }
            }
            DayNightCycle cycle = UnityEngine.Object.FindFirstObjectByType<DayNightCycle>();
            if (cycle != null)
            {
                // Re-apply on the next frame anyway (it drives the
                // sky/fog from the time of day), so the restore is
                // mostly for the immediate frame.
                cycle.enabled = true;
            }
            // 2026-12-02 (build #37): back on the ground — restore
            // the land-side roots hidden by ApplySpaceRendering.
            SpaceVisibility.SetSpaceMode(false);
        }

        // --- gate visuals (shared by both gates) ---

        /// <summary>
        /// Builds a vertical jump-gate ring: torus ring (silver, metallic),
        /// translucent energy disc across the opening, 4 emissive
        /// beacons on the rim, and a trigger that fires when the
        /// player flies through. Returns the disc material (own
        /// instance, pulsed in Update).
        /// </summary>
        public static void BuildGate(Vector3 position, float yaw, string name, bool isReturnGate, out Material discMat, WorldId world = WorldId.Terran, bool isInterWorldGate = false)
        {
            GameObject root = new GameObject(name);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Torus ring, major radius 18 m, tube 3 m. Built in the
            // XY plane (axis = local Z) so the ring stands vertical
            // and the player flies through along local Z.
            GameObject ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            MeshFilter mf = ring.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildTorusMesh(GateRingRadius, GateTubeRadius, 28, 10);
            MeshRenderer mr = ring.AddComponent<MeshRenderer>();
            mr.sharedMaterial = WorldMaterials.Get(new Color(0.55f, 0.58f, 0.62f), 0.35f, 0.65f); // 2026-11-29 graphics pass: metallic 0.6 -> 0.35 (no reflection probes — the ring read dark)

            // Energy disc across the opening — the jump zone itself.
            GameObject disc = new GameObject("Disc");
            disc.transform.SetParent(root.transform, false);
            MeshFilter dmf = disc.AddComponent<MeshFilter>();
            dmf.sharedMesh = BuildDiscMesh(GateRingRadius - 1f, 32);
            MeshRenderer dmr = disc.AddComponent<MeshRenderer>();
            discMat = MakeTransparentUnlit(WorldTheme.GateDiscColor(world, 0.25f));
            dmr.sharedMaterial = discMat;

            // 4 rim beacons (emissive cyan, glow:false so they stay
            // full-bright — the day/night cycle never dims them).
            Material beaconMat = WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(0.2f, 1.6f, 2.0f), world), false);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                float rad = a * Mathf.Deg2Rad;
                Vector3 bp = new Vector3(Mathf.Cos(rad) * GateRingRadius, Mathf.Sin(rad) * GateRingRadius, 0f);
                GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                beacon.name = "Beacon" + i;
                beacon.transform.SetParent(root.transform, false);
                beacon.transform.localPosition = bp;
                beacon.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
                UnityEngine.Object.Destroy(beacon.GetComponent<Collider>());
                beacon.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
            }

            // Trigger: a sphere at the ring centre. The player only
            // needs to pass near the middle of the opening.
            GameObject trigger = new GameObject("JumpTrigger");
            trigger.transform.SetParent(root.transform, false);
            JumpGateTrigger jt = trigger.AddComponent<JumpGateTrigger>();
            jt.IsReturnGate = isReturnGate;
            jt.World = world;
            // 2026-12-02 (galaxy map, build 20 — inter-world
            // gate): an inter-world ring jumps to the other
            // world, not to the ground / station side.
            jt.IsInterWorldGate = isInterWorldGate;
        }

        /// <summary>
        /// A tall faint cyan column from the ground to the gate, so
        /// the sky gate can be found from anywhere in the world.
        /// Ground gate only — the return gate is 300 m from the
        /// station and needs no beacon.
        /// </summary>
        private void BuildLightColumn(Vector3 gatePos, float height, WorldId world = WorldId.Terran)
        {
            GameObject col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col.name = "GateBeaconColumn";
            col.transform.position = new Vector3(gatePos.x, height * 0.5f, gatePos.z);
            col.transform.localScale = new Vector3(6f, height * 0.5f, 6f);
            UnityEngine.Object.Destroy(col.GetComponent<Collider>());
            col.GetComponent<MeshRenderer>().sharedMaterial =
                MakeTransparentUnlit(WorldTheme.ThemeColor(new Color(0.2f, 0.8f, 1.0f, 0.06f), world));
        }

        // --- mesh builders ---

        internal static Mesh BuildTorusMesh(float major, float minor, int radialSegments, int tubeSegments)
        {
            int ringCount = radialSegments + 1;
            int tubeCount = tubeSegments + 1;
            Vector3[] verts = new Vector3[ringCount * tubeCount];
            Vector3[] norms = new Vector3[ringCount * tubeCount];
            int[] tris = new int[radialSegments * tubeSegments * 6];
            for (int i = 0; i <= radialSegments; i++)
            {
                float u = (float)i / radialSegments * Mathf.PI * 2f;
                Vector3 centre = new Vector3(Mathf.Cos(u) * major, Mathf.Sin(u) * major, 0f);
                Vector3 radial = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                for (int j = 0; j <= tubeSegments; j++)
                {
                    float v = (float)j / tubeSegments * Mathf.PI * 2f;
                    Vector3 n = radial * Mathf.Cos(v) + new Vector3(0f, 0f, 1f) * Mathf.Sin(v);
                    int idx = i * tubeCount + j;
                    verts[idx] = centre + n * minor;
                    norms[idx] = n;
                }
            }
            int t = 0;
            for (int i = 0; i < radialSegments; i++)
            {
                for (int j = 0; j < tubeSegments; j++)
                {
                    int a = i * tubeCount + j;
                    int b = (i + 1) * tubeCount + j;
                    int c = (i + 1) * tubeCount + j + 1;
                    int d = i * tubeCount + j + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "JumpGateTorus";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            return mesh;
        }

        internal static Mesh BuildDiscMesh(float radius, int segments)
        {
            Vector3[] verts = new Vector3[segments + 1];
            Vector3[] norms = new Vector3[segments + 1];
            int[] tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            norms[0] = Vector3.forward;
            for (int i = 0; i < segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                norms[i + 1] = Vector3.forward;
                int t = i * 3;
                tris[t] = 0;
                tris[t + 1] = i + 1;
                tris[t + 2] = (i + 1) % segments + 1;
            }
            Mesh mesh = new Mesh();
            mesh.name = "JumpGateDisc";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            return mesh;
        }

        /// <summary>
        /// Fresh transparent URP Unlit material (own instance — the
        /// caller may mutate the alpha, so it must NOT come from the
        /// shared WorldMaterials cache). Same recipe as
        /// WorldMaterials.GetTransparentUnlit.
        /// </summary>
        public static Material MakeTransparentUnlit(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return mat;
        }
    }

    /// <summary>
    /// Trigger ring for a jump gate. Fires when the player's flying
    /// vehicle passes through the ring centre (sphere radius 14 m —
    /// the middle two-thirds of the 18 m opening). The vehicle has
    /// no Rigidbody, so the trigger carries its own kinematic one,
    /// same pattern as GarageZone.
    /// </summary>
    public class JumpGateTrigger : MonoBehaviour
    {
        public bool IsReturnGate;

        // 2026-12-02 (galaxy map, build 20 — inter-world gate):
        // this ring is one end of the inter-world link. Its
        // direction comes from the player's current world
        // (RequestInterWorldJump), not from IsReturnGate/World.
        public bool IsInterWorldGate;

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): which
        // world's gate this is. Set by BuildGate at build time; the
        // jump lands the player at that world's arrival point.
        public WorldId World = WorldId.Terran;

        private JumpGateSystem system;

        private void Awake()
        {
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 14f;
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
            system = UnityEngine.Object.FindFirstObjectByType<JumpGateSystem>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (system == null || GameManager.Instance == null)
            {
                return;
            }
            VehicleController vc = other.GetComponentInParent<VehicleController>();
            if (vc == null || vc != GameManager.Instance.PlayerVehicle)
            {
                return;
            }
            if (!vc.IsFlying)
            {
                return;
            }
            if (IsInterWorldGate)
            {
                system.RequestInterWorldJump();
                return;
            }
            system.RequestJump(IsReturnGate, World);
        }
    }
}
