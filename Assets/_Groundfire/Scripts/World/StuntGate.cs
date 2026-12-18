// Groundfire — Crash Drive 2 stunt area gate (build #27, 2026-12-02, Jesse).
// A gate pair between the Terran desert (near Dusthaven) and the stunt
// area: drive through the Terran gate to reach the stunt tracks, drive
// through the stunt gate to come home. Same recipe as the mine gateway
// (MineGateway): a visible disc + trigger spheres and the
// teleport behind LoadingScreen.Run — no cooldown (build
// #92 removed it; the arrival stop kills the momentum
// instead, so every pass fires). The stunt area itself is built
// lazily on the first trip (StuntArea.EnsureBuiltAsync) — never at
// startup. NOT a TownId (WorldData.WorldOf classifies towns >= 22 as
// Vossk, so a new TownId would misclassify). 2026-12-05 (build #154,
// Jesse): the black torus ring is gone from every gate in the game,
// and the gates wear the Terran jumpgate image + Terran emblem
// plaque, like the other Terran gates — both gates are the Terran
// link (the stunt area is Terran-only; there is no Vossk stunt
// area or Vossk stunt gate — StuntArea.cs). 2026-12-06 (build
// #196, Jesse): the black torus ring is back on every gate in
// the game, exactly as it was before build #154 removed it.
// The beacons + column stay magenta so the gate never reads as
// a cyan space gate.
// 2026-12-04 (build #90, Jesse): the gate fires on a FLY-through
// too (a second trigger at the ring centre — see BuildGate), and it
// is a DEST / KAHDOR destination ("Stunt Area", listed by
// TargetLockSystem.GetAutopilotDestinations / GetKahdorDestinations
// and engaged by TargetLockSystem.EngageStuntGate, arrived at by
// KahdorJump.TeleportToDestination).
using System.Collections;
using UnityEngine;

namespace Groundfire
{
    public class StuntGate : MonoBehaviour
    {
        // Terran gate: open desert ~210 m NE of Dusthaven (-600,-600),
        // clear of the spawn (-580,-580). Ring faces SW (yaw 225), toward
        // the Dusthaven approach, like the ground gate.
        public static readonly Vector2 TerranGateXZ = new Vector2(-450f, -450f);
        public const float TerranGateYaw = 225f;

        // Stunt return gate: 64 m east of the arrival (plan +1147,+974),
        // facing north (yaw 0, as before) — the old 64 m gap is kept, so
        // the arrival stop still fits between the two and there is no
        // accidental re-trigger (the trigger is 5 m). The nearest prop
        // (a mine_cart_tilt) is 13.9 m away — just outside the ring edge
        // (12 m radius + 1.5 m tube = 13.5 m), tight but clear.
        // Build #407: render-space property (rides the origin).
        public static Vector3 StuntGatePosition
        {
            get { return new Vector3(StuntArea.WorldX(1147f), 0f, StuntArea.WorldZ(974f)); }
        }
        public const float StuntGateYaw = 0f;

        // Arrival in the stunt area (build #103): near CD2 Spawnpoint1
        // (plan +1083,+974), facing WEST (yaw 270) toward the town and
        // the stunts. The old arrival (plan +16,+480) lands inside the
        // west canyon wall in the exact LVL1 copy (terrain 144.1 m there)
        // — see OnApplySaveData for the migration. 64 m west of the
        // return gate (as before), so there is no accidental re-trigger:
        // the arrival point is 64 m from the gate and the trigger is 5 m.
        // Build #407: render-space property (rides the origin).
        public static Vector3 StuntArrivalPosition
        {
            get { return new Vector3(StuntArea.WorldX(1083f), 0f, StuntArea.WorldZ(974f)); }
        }
        public const float StuntArrivalYaw = 270f;

        // The OLD arrival (plan +16,+480) — only for the #103 save
        // migration below: a save within 150 m of it loads on the canyon
        // wall in the exact copy and is moved to the new arrival.
        // Build #407: render-space property (rides the origin).
        public static Vector3 OldStuntArrivalPosition
        {
            get { return new Vector3(StuntArea.WorldX(16f), 0f, StuntArea.WorldZ(480f)); }
        }
        public const float OldArrivalMoveRadius = 150f;

        // Arrival back in Terran: 40 m short of the Terran gate, facing it
        // (the inter-world gate's rule — arriving AT the centre would fire
        // its trigger and jump straight back; 40 m + the cooldown prevent it).
        public static Vector3 TerranArrivalPosition
        {
            get
            {
                float yaw = TerranGateYaw * Mathf.Deg2Rad;
                Vector3 forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                Vector2 xz = TerranGateXZ - new Vector2(forward.x, forward.z) * 40f;
                return new Vector3(xz.x, TerrainGenerator.SampleHeight(xz.x, xz.y), xz.y);
            }
        }
        public const float TerranArrivalYaw = TerranGateYaw;

        public const float GateRingRadius = 12f;
        public const float GateTubeRadius = 1.5f;

        // 2026-12-05 (build #154): both stunt gates are the Terran
        // link — the desert gate stands in the Terran desert and the
        // return gate stands in the Terran-only stunt area (there is
        // no Vossk stunt area and no Vossk stunt gate — StuntArea.cs).
        // Both gates wear the Terran disc texture + Terran emblem
        // plaque, like the other Terran gates.
        private const WorldId StuntGateWorld = WorldId.Terran;
        public const float TriggerRadius = 5f;
        // 2026-12-04 (build #90, Jesse: fly-through): the ring-centre
        // trigger's radius — the energy disc's radius (ring minus
        // 1 m), so any pass through the disc fires it, driving or
        // flying. Deliberately NOT the full ring radius: at disc
        // radius the sphere's ground-level cross-section (4.6 m at
        // the 2 m foot height) stays inside the foot trigger's 5 m,
        // so the ground behaviour is exactly what it was — the air
        // trigger adds fly-throughs, it never widens the drive catch.
        public const float RingTriggerRadius = GateRingRadius - 1f;

        // 2026-12-04 (build #92, Jesse — the gate intermittency
        // fix): there is NO jump cooldown any more. The old 5 s
        // request-time arming (build #90's finding) is what made
        // the gate "not work sometimes": the teleport never
        // zeroed the vehicle's speed, so the vehicle coasted
        // back into the ring inside the 5 s window and the pass
        // was swallowed silently. The arrival stop below kills
        // the momentum instead, so every pass through the ring
        // fires — and an arrival 40 m / 64 m short of a trigger
        // can never re-fire by accident. jumpInProgress alone
        // serializes jumps (a pass entering both trigger
        // spheres fires the second call as a no-op).

        // 2026-12-04 (build #90, Jesse): the Terran gate as a
        // destination — the DEST / KAHDOR row's position (the
        // ring's foot, on the ground) and the Kahdor arrival:
        // 40 m short of the gate on the Dusthaven (approach) side,
        // facing it (yaw 45, NE) — arriving AT the centre would
        // fire the trigger and jump straight into the stunt area
        // (the inter-world gate row's rule). The gate's own return
        // arrival (TerranArrivalPosition, far side, yaw 225) is
        // unchanged.
        public static Vector3 TerranGateGroundPosition
        {
            get
            {
                return new Vector3(TerranGateXZ.x,
                    TerrainGenerator.SampleHeight(TerranGateXZ.x, TerranGateXZ.y),
                    TerranGateXZ.y);
            }
        }
        public static Vector3 TerranGateApproachPosition
        {
            get
            {
                float yaw = TerranGateYaw * Mathf.Deg2Rad;
                Vector3 forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                Vector2 xz = TerranGateXZ + new Vector2(forward.x, forward.z) * 40f;
                return new Vector3(xz.x, TerrainGenerator.SampleHeight(xz.x, xz.y), xz.y);
            }
        }
        public const float TerranGateApproachYaw = 45f;

        // Magenta: distinct from the cyan space gates and the amber mine.
        private static readonly Color GateDiscColor = new Color(1.0f, 0.2f, 0.8f, 0.25f);
        private static readonly Color GateBeaconColor = new Color(1.0f, 0.2f, 0.8f);
        private static readonly Color GateColumnColor = new Color(1.0f, 0.2f, 0.8f, 0.06f);

        public static bool IsInStuntArea { get; private set; }

        // 2026-12-07 (build #213): the stunt return gate's root,
        // kept as a direct reference so StuntArea can hide it on
        // Mars — GameObject.Find cannot find an inactive object,
        // so a Find-based handle would be lost the first time the
        // gate hid and could never show it again.
        public static GameObject ReturnGateRoot { get; private set; }

        private static StuntGate instance;

        private bool jumpInProgress;

        // 2026-12-04 (build #92): the arrival stop — the
        // vehicle the teleports braked to a standstill, and
        // whether the brake is still holding it. Released in
        // Update once Speed has fallen to a standstill (or the
        // autopilot takes over, or the vehicle changes).
        private bool brakingAfterArrival;
        private VehicleController brakeVehicle;

        // 2026-12-04 (build #92): the Terran gate's floating
        // "STUNT AREA" label (billboarded in Update).
        private Transform terranGateLabel;

        private Material terranDiscMat;
        private Material stuntDiscMat;

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("StuntGate");
            instance = go.AddComponent<StuntGate>();
        }

        private void Awake()
        {
            instance = this;
            BuildGate(TerranGateXZ, TerranGateYaw, "StuntGateTerran", false, out terranDiscMat);
            BuildGate(new Vector2(StuntGatePosition.x, StuntGatePosition.z), StuntGateYaw,
                "StuntGateReturn", true, out stuntDiscMat);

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
            // Pulse the discs slowly, so the gate reads as live.
            // 2026-12-05 (build #154): a textured disc pulses
            // near-opaque through the shared helper — the old
            // faint magenta pulse would wash the picture out. A
            // plain disc (missing texture) keeps the old magenta
            // pulse, so the gate never reads as a space gate.
            float a = 0.20f + 0.08f * Mathf.Sin(Time.time * 1.4f);
            if (terranDiscMat != null)
            {
                if (terranDiscMat.GetTexture("_BaseMap") != null)
                {
                    JumpGateSystem.PulseGateDisc(terranDiscMat, StuntGateWorld, Time.time, 0f);
                }
                else
                {
                    terranDiscMat.SetColor("_BaseColor", new Color(GateDiscColor.r, GateDiscColor.g, GateDiscColor.b, a));
                }
            }
            if (stuntDiscMat != null)
            {
                if (stuntDiscMat.GetTexture("_BaseMap") != null)
                {
                    JumpGateSystem.PulseGateDisc(stuntDiscMat, StuntGateWorld, Time.time, 0f);
                }
                else
                {
                    stuntDiscMat.SetColor("_BaseColor", new Color(GateDiscColor.r, GateDiscColor.g, GateDiscColor.b, a));
                }
            }

            // 2026-12-04 (build #92): billboard the "STUNT
            // AREA" label so it reads from any approach —
            // Y-only, so it never tips over.
            if (terranGateLabel != null && Camera.main != null)
            {
                Vector3 toCam = Camera.main.transform.position - terranGateLabel.position;
                float yaw = Mathf.Atan2(toCam.x, toCam.z) * Mathf.Rad2Deg;
                terranGateLabel.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            // 2026-12-04 (build #92): release the arrival
            // brake once the vehicle has stopped (or the
            // autopilot has taken over — it overwrites the
            // input locals, so the brake is inert under it —
            // or the player vehicle changed / vanished). The
            // brake only exists to kill arrival momentum, never
            // to hold the player: the moment it has done its
            // job it lets go.
            if (brakingAfterArrival)
            {
                VehicleController vc = GameManager.Instance != null
                    ? GameManager.Instance.PlayerVehicle : null;
                bool done = vc == null || vc != brakeVehicle
                    || vc.IsAutopilotActive || vc.Speed <= 0.5f;
                if (done)
                {
                    if (brakeVehicle != null)
                    {
                        brakeVehicle.ClearExternalInput();
                    }
                    brakingAfterArrival = false;
                    brakeVehicle = null;
                }
            }

            // 2026-12-07 (build #242, Jesse — "blue rings still
            // showing on mars"): the stunt-area flag is sticky (set
            // by the Terran gate transit, cleared only by the
            // return gate) and PlayerInStuntArea trusts
            // GameManager.CurrentWorld — but CurrentWorld is only
            // set on jumps/teleports/loads, never during manual
            // corridor flight (#219). A player who gates into the
            // stunt area and then flies to Mars manually keeps
            // flag=true AND CurrentWorld=Terran, so the race rings
            // (and the park) render on Mars land in the rect. In
            // space the worlds are disjoint in X, so position IS
            // the authority there: leaving Terran space clears the
            // flag, and the rings/park can never follow the player
            // to Mars. Gate/Khador jumps already set CurrentWorld,
            // so they need no clear here; this covers only the
            // manual-flight gap. Cleared before ApplyStuntMode so
            // the same frame's mode application sees it.
            if (IsInStuntArea)
            {
                VehicleController vc = GameManager.Instance != null
                    ? GameManager.Instance.PlayerVehicle : null;
                if (vc != null && JumpGateSystem.IsInSpace
                    && WorldData.WorldForX(vc.transform.position.x) != WorldId.Terran)
                {
                    IsInStuntArea = false;
                }
                // 2026-12-07 (build #247, Jesse — "Mars roads
                // floating"): the #242 clear only fires in space.
                // A player who leaves the rect onto Mars land and
                // re-enters it at low altitude never enters space,
                // so the stale flag survives and the Mars rect patch
                // stays hidden — the roads (and the #243 rocks) float
                // above the sunk mesh. Below the arena floor is
                // impossible in a legitimate CD2 run (drive floor
                // FloorY = 10 m, fly floor FloorY + FlyMinAltitude
                // = 12 m), so a player under FloorY - 5 = 5 m in the
                // rect is on Mars, not in a run — clear the flag.
                // Do NOT clear on WorldForX != Terran alone on land:
                // the rect sits at x 60000-61500, which WorldForX
                // maps to Mars, so that would kill a legitimate run.
                // Cleared before ApplyStuntMode so the same frame's
                // mode application sees it.
                else if (vc != null && StuntArea.Contains(vc.transform.position.x, vc.transform.position.z)
                    && vc.transform.position.y < StuntParkLayout.FloorY - 5f)
                {
                    IsInStuntArea = false;
                }
            }

            // 2026-12-07 (build #213): the CD2 area's meshes follow
            // the stunt mode — shown for a stunt-area player, hidden
            // on Mars (bones + rocks stay). Cached inside
            // ApplyStuntMode, so this is a no-op unless the mode
            // changed; polling here covers every transition (gate,
            // Kahdor, save load) with no call-site hunting.
            StuntArea.ApplyStuntMode();
        }

        /// <summary>Called by StuntGateTrigger at the Terran ring.</summary>
        public void RequestEnter()
        {
            if (jumpInProgress || IsInStuntArea)
            {
                return;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            StartCoroutine(JumpRoutine(true));
        }

        /// <summary>Called by StuntGateTrigger at the stunt return ring.</summary>
        public void RequestReturn()
        {
            if (jumpInProgress || !IsInStuntArea)
            {
                return;
            }
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            StartCoroutine(JumpRoutine(false));
        }

        private IEnumerator JumpRoutine(bool toStunt)
        {
            jumpInProgress = true;
            if (toStunt)
            {
                // Build the area first (one step per frame, behind the
                // loading bar); a failed build stops here with the
                // player still in Terran.
                yield return StartCoroutine(StuntArea.EnsureBuiltAsync());
                if (StuntArea.LastBuildError != null)
                {
                    Debug.LogError("[StuntGate] Stunt area build failed at "
                        + StuntArea.LastBuildError + " — jump cancelled.");
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Stunt area failed to build — try again", 4f);
                    }
                    jumpInProgress = false;
                    yield break;
                }
                yield return StartCoroutine(LoadingScreen.Run(() => TeleportToStunt(), "Driving to the stunt area…"));
            }
            else
            {
                yield return StartCoroutine(LoadingScreen.Run(() => TeleportToTerran(), "Driving home…"));
            }
            jumpInProgress = false;
        }

        private void TeleportToStunt()
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            // Arrival is always driving: a flying entrant is landed first.
            if (vc.IsFlying)
            {
                vc.ToggleFly();
            }
            if (vc.IsAutopilotActive)
            {
                vc.DisengageAutopilot();
            }
            IsInStuntArea = true;
            vc.transform.position = StuntArrivalPosition;
            vc.transform.rotation = Quaternion.Euler(0f, StuntArrivalYaw, 0f);
            vc.SyncHeading();
            vc.SnapToGround();
            StopAfterArrival(vc);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Stunt area — drive the tracks, mind the loops", 4f);
            }
        }

        private void TeleportToTerran()
        {
            VehicleController vc = GameManager.Instance != null ? GameManager.Instance.PlayerVehicle : null;
            if (vc == null)
            {
                return;
            }
            if (vc.IsFlying)
            {
                vc.ToggleFly();
            }
            if (vc.IsAutopilotActive)
            {
                vc.DisengageAutopilot();
            }
            IsInStuntArea = false;
            Vector3 arrival = TerranArrivalPosition;
            vc.transform.position = arrival;
            vc.transform.rotation = Quaternion.Euler(0f, TerranArrivalYaw, 0f);
            vc.SyncHeading();
            vc.SnapToGround();
            StopAfterArrival(vc);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Back in the Dustlands", 4f);
            }
        }

        /// <summary>2026-12-04 (build #92, Jesse — the gate
        /// intermittency fix): kill arrival momentum. The
        /// teleports land the player 40 m (Terran) / 64 m
        /// (stunt) short of a gate, facing it — at entry speed
        /// the vehicle would coast straight into the ring and
        /// re-fire the trigger before the player can react
        /// (the old 5 s request-time cooldown used to swallow
        /// that pass, which is what made the gate "not work
        /// sometimes"). The speed is zeroed with the public
        /// external-input brake (the KahdorJump pattern —
        /// VehicleController.Speed has no public setter): full
        /// brake until Speed falls to a standstill, then the
        /// brake releases in Update. At BrakeDecel 40 the
        /// worst case (50 m/s, the fastest top speed) stops
        /// in ~31 m — inside the 40 m arrival gap, so the
        /// vehicle can never reach the ring on momentum alone.
        /// The autopilot overwrites the input locals, so
        /// engaging AUTO during the stop releases it at once.</summary>
        private void StopAfterArrival(VehicleController vc)
        {
            if (vc == null)
            {
                return;
            }
            vc.SetExternalInput(0f, 0f, true);
            brakeVehicle = vc;
            brakingAfterArrival = true;
        }

        // The new arrival with its ground height — the arena floor
        // (FloorY), not the LVL1 terrain (which rises to 162 m in
        // the rect and is hidden while in the area). Used by the
        // #103 save migration, so a moved save lands on the ground
        // even if the restore path never snaps it.
        private static Vector3 NewArrivalPosition()
        {
            return new Vector3(StuntArrivalPosition.x,
                StuntParkLayout.FloorY,
                StuntArrivalPosition.z);
        }

        private void OnApplySaveData(SaveData data)
        {
            // A save in the stunt area restores there: build the area
            // before anything that needs it runs (same shape as the
            // Vossk save restore in GameManager). The load runs behind
            // LoadingScreen.Run already, so the synchronous build happens
            // under that screen; Terran/Vossk loads are untouched.
            if (data == null)
            {
                return;
            }

            // 2026-12-04 (build #87 — CD2 area rescaled x40 -> x1): a save
            // made inside the old x40 area loads at a stale position (up
            // to 60 km across, far outside the new rect) and would strand
            // the player in the void. Remap it through the plan coords
            // (same plan point, new scale) so the player lands at the same
            // spot in the shrunken area, then restore normally. A save
            // already inside the new rect is untouched.
            if (!StuntArea.Contains(data.playerPosition.x, data.playerPosition.z)
                && StuntArea.ContainsOld(data.playerPosition.x, data.playerPosition.z))
            {
                data.playerPosition = StuntArea.RemapOldPosition(data.playerPosition);
            }

            // 2026-12-04 (build #103 — LVL1 exact copy): the #87 rect
            // (x 59300..60820, z -650..600) no longer matches the area
            // (now x 60000..61500, z 0..1500). A save in the #87 rect but
            // outside the new rect is moved to the new arrival (near
            // Spawnpoint1) instead of loading in the void. And a save
            // within 150 m of the OLD arrival (60016, 480) — inside the
            // new rect, but on top of the west canyon wall in the exact
            // copy (terrain 144.1 m there) — is moved to the new arrival
            // too. A save already inside the new rect and clear of the
            // old arrival is untouched (SnapToGround handles a wall-top
            // load anywhere else).
            if (!StuntArea.Contains(data.playerPosition.x, data.playerPosition.z)
                && StuntArea.ContainsPrevRect(data.playerPosition.x, data.playerPosition.z))
            {
                data.playerPosition = NewArrivalPosition();
            }
            else
            {
                float dx = data.playerPosition.x - OldStuntArrivalPosition.x;
                float dz = data.playerPosition.z - OldStuntArrivalPosition.z;
                if (dx * dx + dz * dz <= OldArrivalMoveRadius * OldArrivalMoveRadius)
                {
                    data.playerPosition = NewArrivalPosition();
                }
            }

            if (!StuntArea.Contains(data.playerPosition.x, data.playerPosition.z))
            {
                return;
            }
            // Build #209 (Jesse — "remove all the blue rings from
            // mars"): only a Terran save restores the stunt flag.
            // The CD2 rect (x 60000+) is Mars land now, so a save
            // made on Mars inside the rect is a Mars save, not a
            // stunt-area save — restoring the flag would show the
            // race rings (and course popups) on Mars after the
            // load. SaveData.currentWorld is the source of truth:
            // a CD2 save records Terran (the gate transit never
            // changes CurrentWorld) and old saves default to
            // Terran, so both restore exactly as before. The area
            // itself still builds for any save in the rect (the
            // player is standing in it) — only the flag changes.
            if (data.currentWorld == WorldId.Terran)
            {
                IsInStuntArea = true;
            }
            StuntArea.EnsureBuilt();
        }

        // --- gate construction (JumpGateSystem.BuildGate recipe, ground scale) ---
        // 2026-12-06 (build #196, Jesse — the black mesh back on
        // every jump gate): the black torus ring is restored here
        // too, exactly as it was before build #154 removed it.
        // The gates wear the Terran jumpgate image + Terran emblem
        // plaque, like the other Terran gates — both gates are the
        // Terran link (there is no Vossk stunt area or gate).

        private void BuildGate(Vector2 gateXZ, float yaw, string name, bool isReturn,
            out Material discMat)
        {
            // 2026-12-07 (build #221): the return gate sits on the
            // arena floor (FloorY), not the LVL1 terrain — the
            // terrain is hidden while in the area and rises to 162 m
            // in the rect. The Terran gate is Terran land, unchanged.
            float groundY = isReturn
                ? StuntParkLayout.FloorY
                : TerrainGenerator.SampleHeight(gateXZ.x, gateXZ.y);
            GameObject root = new GameObject(name);
            root.transform.position = new Vector3(gateXZ.x, groundY, gateXZ.y);
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            // 2026-12-07 (build #213): keep the return gate's root
            // (see the property above) — it sits on Mars land and
            // hides with the rest of the CD2 area when the player
            // is on Mars.
            if (isReturn)
            {
                ReturnGateRoot = root;
            }

            // 2026-12-06 (build #196, Jesse — the black mesh back
            // on every jump gate): the torus ring is restored,
            // exactly as it was before build #154 removed it —
            // same geometry (r12/tube 1.5), same position, same
            // material (the mid-grey silver that reads dark
            // in-game, no reflection probes). Visual only, no
            // collider; the disc, plaque, beacons, column,
            // label and triggers below are untouched.

            // Torus ring, r12/tube 1.5, built in the XY plane (axis = local
            // Z) so it stands vertical and the player drives through along
            // local Z. Centre 12 m up, so its foot sits on the ground.
            GameObject ring = new GameObject("Ring");
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, GateRingRadius, 0f);
            MeshFilter mf = ring.AddComponent<MeshFilter>();
            mf.sharedMesh = JumpGateSystem.BuildTorusMesh(GateRingRadius, GateTubeRadius, 28, 10);
            MeshRenderer mr = ring.AddComponent<MeshRenderer>();
            mr.sharedMaterial = WorldMaterials.Get(new Color(0.55f, 0.58f, 0.62f), 0.35f, 0.65f);

            // Magenta energy disc across the opening — the jump zone.
            // 2026-12-05 (build #154): the Terran jumpgate image on
            // the disc too — the same disc texture as the other
            // Terran gates (ApplyGateDiscTexture no-ops when the
            // image is missing, so the plain magenta disc is the
            // fallback, never a broken gate). The disc mesh already
            // carries the #152 centre-square planar UVs, so the
            // picture lands on it exactly as on the space gates.
            GameObject disc = new GameObject("Disc");
            disc.transform.SetParent(root.transform, false);
            disc.transform.localPosition = new Vector3(0f, GateRingRadius, 0f);
            MeshFilter dmf = disc.AddComponent<MeshFilter>();
            dmf.sharedMesh = JumpGateSystem.BuildDiscMesh(GateRingRadius - 1f, 32);
            MeshRenderer dmr = disc.AddComponent<MeshRenderer>();
            discMat = JumpGateSystem.MakeTransparentUnlit(GateDiscColor);
            JumpGateSystem.ApplyGateDiscTexture(discMat, StuntGateWorld);
            dmr.sharedMaterial = discMat;

            // 2026-12-05 (build #154 — stunt gates look like their
            // world's other gates): the Terran emblem plaque above
            // the disc, like the space gates. The plaque straddles
            // the disc's top edge — centre = ring centre + disc
            // radius = 23 m up, so its bottom half overlaps the
            // disc face and its top half clears it — because the
            // floating-sign spot above the disc (disc top + 4 m =
            // 27 m) would collide with the "STUNT AREA" label on
            // the Terran gate. Same 5 x 3 m plaque, front + back.
            // A missing emblem texture means no plaque — never a
            // broken gate.
            JumpGateSystem.BuildEmblemPlaqueAt(root, StuntGateWorld, GateRingRadius + RingTriggerRadius, GateTubeRadius + 0.2f);

            // 4 rim beacons (emissive magenta, glow:false so they stay full-bright).
            Material beaconMat = WorldMaterials.GetEmissive(GateBeaconColor, false);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                float rad = a * Mathf.Deg2Rad;
                Vector3 bp = new Vector3(Mathf.Cos(rad) * GateRingRadius, GateRingRadius + Mathf.Sin(rad) * GateRingRadius, 0f);
                GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                beacon.name = "Beacon" + i;
                beacon.transform.SetParent(root.transform, false);
                beacon.transform.localPosition = bp;
                beacon.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
                UnityEngine.Object.Destroy(beacon.GetComponent<Collider>());
                beacon.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
            }

            // Tall magenta light column through the gate — the gate reads
            // from across the desert (the ground gate's own marker style).
            // No collider: the column must never block the drive through.
            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            column.name = "GateColumn";
            column.transform.SetParent(root.transform, false);
            column.transform.localPosition = new Vector3(0f, 50f, 0f);
            column.transform.localScale = new Vector3(3f, 50f, 3f);
            UnityEngine.Object.Destroy(column.GetComponent<Collider>());
            column.GetComponent<MeshRenderer>().sharedMaterial =
                JumpGateSystem.MakeTransparentUnlit(GateColumnColor);

            // 2026-12-04 (build #92, Jesse): the Terran gate is
            // named "Stunt Area" — a floating label above the
            // gate, so the name reads in the world itself (the
            // return gate, the way home, carries no label).
            // TextMesh (legacy 3D text, Arial — no TextMeshPro
            // in this project), billboarded in Update so it
            // reads from any approach. A child of the gate root,
            // so SpaceVisibility hides it with the gate in
            // space. No collider, and 3 m above the ring top, so
            // it can never block a drive- or fly-through.
            if (!isReturn)
            {
                GameObject labelObj = new GameObject("GateLabel");
                labelObj.transform.SetParent(root.transform, false);
                labelObj.transform.localPosition =
                    new Vector3(0f, GateRingRadius + 15f, 0f);
                TextMesh label = labelObj.AddComponent<TextMesh>();
                label.text = "STUNT AREA";
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                label.fontSize = 48;
                label.characterSize = 0.1f;
                label.anchor = TextAnchor.MiddleCenter;
                label.color = Color.white;
                terranGateLabel = labelObj.transform;
            }

            // The trigger: 5 m sphere at the ring's foot, 2 m up — only a
            // deliberate drive-through fires it.
            // 2026-12-04 (build #90, Jesse: the gate must fire on a
            // FLY-through too): the foot sphere never sees a flyer —
            // the ring centre is 12 m up and the disc spans 1–23 m,
            // so flying through the ring passed ~10 m over it. A
            // second trigger sits at the ring centre, disc radius
            // (11 m): any pass through the disc fires it, driving or
            // flying. The foot trigger is kept unchanged so the
            // ground behaviour is byte-identical to before; a pass
            // that enters both fires RequestEnter/RequestReturn
            // twice, and the second call is a no-op (jumpInProgress
            // is set by the first).
            GameObject trigger = new GameObject("StuntGateTrigger");
            trigger.transform.SetParent(root.transform, false);
            trigger.transform.localPosition = new Vector3(0f, 2f, 0f);
            StuntGateTrigger st = trigger.AddComponent<StuntGateTrigger>();
            st.IsReturnGate = isReturn;
            GameObject airTrigger = new GameObject("StuntGateTriggerAir");
            airTrigger.transform.SetParent(root.transform, false);
            airTrigger.transform.localPosition = new Vector3(0f, GateRingRadius, 0f);
            StuntGateTrigger sat = airTrigger.AddComponent<StuntGateTrigger>();
            sat.IsReturnGate = isReturn;
            sat.Radius = RingTriggerRadius;
        }
    }

    /// <summary>
    /// Trigger for a stunt gate. Same recipe as MineGatewayTrigger
    /// (sphere + kinematic Rigidbody; the vehicle has none): fires when
    /// the player's vehicle enters the volume. No direction or facing
    /// check — any entry fires, from any side, at any angle, driving
    /// or flying (2026-12-04, build #90: the intermittency report
    /// was checked against this — there is no directional gate here).
    /// </summary>
    public class StuntGateTrigger : MonoBehaviour
    {
        public bool IsReturnGate;

        // 2026-12-04 (build #90): the sphere's radius — the foot
        // trigger keeps the drive radius (5 m); the ring-centre
        // trigger uses the disc radius (see RingTriggerRadius).
        public float Radius = StuntGate.TriggerRadius;

        private StuntGate gate;

        private void Awake()
        {
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = Radius;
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
            gate = UnityEngine.Object.FindFirstObjectByType<StuntGate>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (gate == null || GameManager.Instance == null)
            {
                return;
            }
            VehicleController vc = other.GetComponentInParent<VehicleController>();
            if (vc == null || vc != GameManager.Instance.PlayerVehicle)
            {
                return;
            }
            if (IsReturnGate)
            {
                gate.RequestReturn();
            }
            else
            {
                gate.RequestEnter();
            }
        }
    }
}
