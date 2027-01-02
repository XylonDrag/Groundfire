using UnityEngine;
using System.Collections.Generic;

namespace Groundfire
{
    /// <summary>
    /// Transform-based arcade driving controller (DESIGN.md §2).
    /// No Rigidbody, no WheelColliders, no physics dependence.
    /// ALL driving input comes from InputProvider (touch joystick on
    /// Android — the primary path — or the editor-only keyboard path);
    /// this script never reads Input directly. Raiders are driven by
    /// RaiderAI through SetExternalInput (see DEVIATIONS.md).
    /// Speed is signed: positive forward, negative reversing.
    /// </summary>
    /// <summary>
    /// 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
    /// radials): every one-tap special maneuver in the game, driven
    /// by one generic TryStartManeuver(kind) + AdvanceManeuver.
    /// Barrel is the existing 360° spin (TryStartBarrelRoll keeps
    /// its own path — see TryStartManeuver); the other 39 are new.
    /// AIR ROLL A = the roll family, AIR ROLL B = loops / turns /
    /// stalls, GROUND ROLL A = turns and slides, GROUND ROLL B =
    /// balance and specialty, SPACE STUNT A = orbital mechanics,
    /// SPACE STUNT B = zero-G handling, WATER STUNT A = surface
    /// and entry, WATER STUNT B = submerged. Air kinds run only
    /// while flying, ground kinds only while driving, space kinds
    /// only in orbit (DiveToOrbit excepted — atmosphere), water
    /// kinds only in / on / over the water — see
    /// ManeuverModeGateOk for the per-kind guards, and
    /// AdvanceManeuver for each kind's profile (durations in
    /// ManeuverDuration).
    /// </summary>
    public enum SpecialManeuver
    {
        None = 0,
        // AIR ROLL A — roll family (fly-only).
        Barrel,
        Aileron,
        Ruade,
        Corkscrew,
        SnapRoll,
        KnifeEdge,
        Spin,
        Lomcevak,
        // AIR ROLL B — loops, turns and stalls (fly-only).
        Loop,
        CubanEight,
        Hammerhead,
        Immelmann,
        SplitS,
        FallingLeaf,
        Tailslide,
        UTurn,
        // GROUND ROLL A — turns and slides (drive-only).
        Drifting,
        Donuts,
        JTurn,
        RockfordTurn,
        BootlegTurn,
        // GROUND ROLL B — balance and specialty (drive-only).
        TwoWheelSkiing,
        Wheelies,
        FirewallRuns,
        WallOfDeath,
        ControlledRollovers,
        // SPACE STUNT A — orbital mechanics (build #134).
        // Space-only, except DiveToOrbit (atmosphere-only —
        // it ends by flying through the ground gate INTO
        // space). Tethered swings and zero-G vehicle
        // transfers are NOT here: no tether system and no
        // EVA exist in this game (see BUILD134_NOTES.md).
        GravitySlingshot,
        RetrogradeFlipBurn,
        Aerobrake,
        DiveToOrbit,
        // SPACE STUNT B — zero-G handling (build #134,
        // space-only; build #158 adds the U-turn — the
        // smooth, controlled 180° reversal, the deliberate
        // cousin of the Snap Turn whip).
        ZeroGBarrelRoll,
        SnapTurn,
        BoostDrift,
        SpaceUTurn,
        // WATER STUNT A — surface and entry (build #133).
        // Hydroplaning skims the surface; the plunge and the
        // nose dive launch from flight INTO the water.
        // Submerged vehicle escapes, gimbal-flooding rigs and
        // diver-to-sub transfers are NOT here: they are person
        // stunts, not vehicle stunts (see BUILD133_NOTES.md).
        Hydroplane,
        Plunge,
        NoseDive,
        // WATER STUNT B — submerged (build #133).
        BottomDrive,
        Breach,
        BallastBlow,
    }

    [RequireComponent(typeof(VehicleHealth))]
    public class VehicleController : MonoBehaviour
    {
        public const float FuelCapacity = 100f;
        // 2026-11-29 (Jesse): fuel never runs out — there is no fuel
        // consumption at all. The old drain constants
        // (FuelDrainFullThrottle / FuelDrainCruising /
        // EmptyFuelTopSpeed) and the boost/fly drain multipliers are
        // gone; Fuel stays at FuelCapacity and the HUD gauge stays
        // full. Build #436 (Jesse, 2026-12-20): the hangar Refuel
        // section is removed, and SetFuel below pins Fuel to
        // FuelCapacity so no caller can ever lower the tank.
        public const float OffRoadFactor = 0.75f;
        // v5: reverse is as fast as forward (was 0.4). Brake-then-reverse
        // (stick-down brakes while moving, reverses once stopped) is kept.
        public const float ReverseFactor = 1.0f;
        public const float BrakeDecel = 40f;
        // v5: turning is 50% sharper — single point (all vehicles, and
        // raiders too, drive through this Update). Displayed TurnRate
        // values are unchanged; the actual heading rate is x1.5.
        public const float TurnSharpness = 1.5f;
        // 2026-12-11 (build #352 — Jesse): turn at zero speed.
        // Heading normally integrates steer x speedRatio, so at
        // Speed 0 the player could not yaw in space, air, land,
        // or sea. When the player has commanded zero forward
        // speed (slider 0% airborne/diving, centred throttle or
        // slider-capped-to-0 on land, BRAKE in flight), manual
        // steering gets this full top-speed turn authority
        // instead: the vehicle rotates in place at
        // Data.TurnRate x TurnSharpness, while Speed/targetSpeed
        // stay 0 and the movement step adds no forward travel.
        // Pitch was already speed-independent (space stick loop,
        // sky stick/buttons, dive target angle). Autopilot,
        // external-input NPCs/raiders, maneuvers, stalls, hill
        // jumps, and stunt loops keep the old speedRatio rule.
        public const float ZeroSpeedTurnAuthority = 1f;
        // v5: BOOST (hold) — top speed x1.75, accel x1.5. (Fuel drain
        // x3 was here until 2026-11-29: fuel never runs out now, so
        // there is no drain at all — see the FuelCapacity note above.)
        public const float BoostTopSpeedMultiplier = 1.75f;
        public const float BoostAccelMultiplier = 1.5f;
        // 2026-11-29 (Jesse): boost is a CHARGE meter, not unlimited.
        // Holding BOOST drains a full charge in 30 s. 2026-11-29
        // ~10:57 EST (Jesse, "60 second lockout"): HARD 60 s lockout
        // after ANY boost use — the moment BOOST is released, or the
        // 30 s charge runs out, BOOST is unavailable for a full 60 s,
        // then the charge is full again. A 2 s tap costs the same
        // 60 s as a full 30 s burn. Supersedes the proportional-refill
        // version (partial use used to refill proportionally and stay
        // usable while any charge remained).
        public const float BoostDurationSeconds = 30f;
        public const float BoostLockoutSeconds = 60f;
        // v5: FLY (toggle) — hover 14 m above the terrain. Tallest
        // building is 12 m, tallest tree ~11 m, so the 2.4 m collision
        // sphere (centre 1 m above the vehicle, bottom 12.6 m up) clears
        // everything while airborne. (Build #390: building
        // collision is OFF for the player — descending into a
        // building steers around it instead; see
        // UpdateBuildingAvoidance.) (Fuel used to drain x2 while flying —
        // gone 2026-11-29: fuel never runs out.)
        // 2026-11-29 (Jesse): pitch changes the VEHICLE'S ANGLE while
        // flying — push the stick up and the nose points up, pull down
        // and the nose points down. The vehicle visibly tilts and
        // climb/descent follows from the pitch: vertical speed =
        // forward speed x sin(pitch). At cruise (60% of top speed)
        // full pitch climbs ~14 m/s for the Batmobile — about the old
        // 12 m/s adjust rate, so 14→400 m takes ~27 s. Altitude
        // stays clamped 2–400 m above the terrain: at the
        // ceiling/floor the vehicle levels off instead of pushing
        // through. Takeoff still rises to the 14 m hover on its own
        // (takeoff assist) until the player gives pitch input.
        // The old target-altitude mechanism (FlyAltitudeAdjustSpeed)
        // is gone with the level-flight climb.
        // 2026-12-10 (build #334 — Jesse: full vertical flight):
        // manual flight became RATE control, not a 30° target
        // angle — holding the stick pitched the nose continuously
        // (FlyPitchLoopRate at full deflection), so a held pull
        // looped the vehicle vertically 360°, the same way holding
        // the turn yaws it 360° horizontally. Stick centred eased
        // back to the nearest level. Diving and the autopilot kept
        // the old 30° target-angle control (FlyMaxPitchAngle).
        // 2026-12-11 (build #342 — Jesse): the sky / space split.
        // In the SKY the stick is back to its original function —
        // stick position sets a target pitch capped at
        // FlyMaxPitchAngle, centred = level — and the flight-pair
        // buttons are PITCH UP / PITCH DOWN: holding one drives
        // flyPitch at FlyPitchLoopRate through the full 360°
        // vertical turn. SPACE is unaffected: the stick still
        // rate-controls the 360° loop (build #351: at half
        // speed, SpaceFlyPitchLoopRate) and the pair still reads
        // ALT UP / ALT DOWN (straight altitude, below). The mine
        // fly band was not part of the request and keeps the
        // build-#334 stick loop (the pair never shows underground).
        // 2026-12-13 (build #380 — Jesse, pitch hold): centred
        // stick HOLDS flyPitch where he let go in SPACE — no
        // auto-level ease, including at the ceiling/floor
        // (manual only; autopilot, mine and dive unchanged).
        // Build #381 (Jesse): sky reverted — centred stick /
        // released PITCH button eases back to level in the sky
        // again, ceiling/floor flatten included. Space holds.
        // See the pitch block.
        public const float FlyDefaultAltitude = 14f;
        public const float FlyMinAltitude = 2f;
        // Build #392 (Jesse): "Make the ceiling in sky 1000
        // meters. And once the user hits a thousand meters have
        // a display pop up that asks do you want to fly to
        // space yes or no." The ceiling is the ALT readout
        // height — metres above the terrain (above the water
        // surface over the ocean), the same reference FollowAir
        // clamps and the HUD altimeter shows — raised 400 ->
        // 1,000. Every consumer reads this constant (pitch
        // suppression, FollowAir clamp, space-return arrival at
        // top of sky), so the whole sky band follows. The mine
        // fly band and the space Y band (60-500) are separate
        // clamps and unchanged. Prompt state machine:
        // UpdateSkyCeilingPrompt below.
        public const float FlyMaxAltitude = 1000f;
        // Build #468 (Jesse): leaving space for a planet must
        // not ask "fly to space?" — the prompt only fires on
        // a manual climb back up to the top of the sky.
        // Build #541 (Jesse, 2026-12-24): the trigger is ALT
        // 1,000 on the readout (the 1,000 m sky ceiling), NOT
        // 1,000 feet converted to 304.8 m — that fired around
        // ALT 374 on his phone. 999.5 because FollowAir clamps
        // Y to groundY + 1,000 and the float subtraction can
        // read 999.9999, which would never cross a literal
        // 1,000; the readout rounds 999.5 to ALT 1,000. It arms
        // only after the ship has been below the rearm altitude
        // (950 m) in the sky: planet entry at the sky top,
        // descent, and cruising at the ceiling never pop it.
        // Answering NO disarms until below rearm again.
        public const float SkyCeilingPromptAltitude = 999.5f;
        public const float SkyCeilingPromptRearmAltitude = 950f;
        public const float FlyMaxPitchAngle = 30f;
        public const float FlyPitchSlewRate = 90f;
        public const float FlyPitchLoopRate = 90f;
        // 2026-12-11 (build #351 — Jesse): in SPACE the stick
        // still loops the full 360°, just slower — half the
        // old rate (45°/s, a full loop in ~8 s instead of ~4 s)
        // so the up/down increments less drastically. Split
        // from FlyPitchLoopRate so the sky PITCH UP / PITCH
        // DOWN buttons (build #342, "334 is perfect") and the
        // mine band keep looping at 90°/s exactly as before.
        // Centred-stick easing to level still slews at
        // FlyPitchSlewRate, unchanged.
        // Build #387 (Jesse, v378 video ALT 288 held): SUPERSEDED
        // in space — "in space the up and down should work like
        // the left and right". Space pitch now integrates at
        // the yaw rate (Data.TurnRate x TurnSharpness x
        // turnAuthority) and the ship translates along the
        // pitched nose, so altitude changes going up/down.
        // Kept only as a legacy constant; no longer read.
        public const float SpaceFlyPitchLoopRate = 45f;
        // 2026-12-11 (build #337 — Jesse): ALT UP / ALT DOWN
        // buttons — straight vertical climb / descend while flying,
        // independent of pitch (a helicopter collective). Fixed
        // rate, not tied to forward speed. Build #342 narrows the
        // altitude function to SPACE only (the 60-500 m band takes
        // ~22 s at 20 m/s — slow enough to stop on a deck or a
        // station ring); in the sky the same physical pair is
        // PITCH UP / PITCH DOWN and drives flyPitch instead (see
        // the pitch block in Update). FollowAir's existing
        // ceiling / floor clamps still own the limits, so the
        // buttons can never push past them.
        public const float AltitudeButtonSpeed = 20f;
        // 2026-11-29 (Jesse): flight banking — while flying, turning
        // left/right rolls the vehicle into the turn (aircraft-style
        // bank). The bank target is proportional to the actual yaw
        // rate (steer x speedRatio), so the vehicle stays level while
        // hovering or with no turn input and banks hardest at speed;
        // it clamps at FlyMaxBankAngle (reached at full steer with
        // speedRatio 1, e.g. boosting — ~15° at normal cruise).
        // FollowAir / FollowDive ease `roll` toward the target with
        // the same exponential level-out already used there, so the
        // bank eases in and out and returns to level when the turn
        // stops. Sign: steer + = right, and Euler +Z raises the
        // vehicle's right side (same convention as the ground roll
        // in FollowGround), so a right bank is negative — hence the
        // negation below. Player vehicle only (see flyBankTarget).
        public const float FlyMaxBankAngle = 25f;
        public const float FlyTakeoffRiseSpeed = 10f;
        // 2026-11-29 (Jesse): GoF2-style auto-forward while flying —
        // the vehicle cruises at this fraction of top speed with no
        // stick input; holding BRAKE dials it down to
        // FlyBrakeMinFraction (a slow hover-creep, not a stop).
        public const float FlyCruiseFraction = 0.6f;
        public const float FlyBrakeMinFraction = 0.1f;
        // 2026-11-29 (Jesse): DIVE — the ocean is enterable. Driving
        // into water deep enough to submerge switches from
        // ground-follow to free movement through the water column
        // (same stick-pitch controls as flying, 40% top speed).
        // Driving back up the beach exits dive to ground mode. FLY
        // is disabled while submerged; flying into the water
        // converts to dive. Raiders/NPCs share this controller, so
        // they dive too — but they have no pitch input, so they
        // cruise at their entry depth and chase in 2D (recorded,
        // not a bug).
        public const float DiveCruiseFraction = 0.4f;
        public const float DiveBrakeMinFraction = 0.1f;
        // Seabed this far below the surface counts as submerged.
        public const float DiveSubmergeDepth = 2f;
        // Dive floor/ceiling clearances (m): above the seabed/deck,
        // below the surface.
        public const float DiveFloorClearance = 0.5f;
        public const float DiveCeilingClearance = 0.5f;
        // 2026-11-29 (Jesse): exhaust animation — the Batmobile's
        // long trailing flame (GoF2 style). Rest lengths are the
        // visible length from the disc's rear face: blue outer flame
        // 0.27 m, white-hot core 0.195 m (shorter, so the flame reads
        // tapered: white core, blue tip). Shortened 2026-11-29 at
        // Jesse's request ("reduce the exhaust flame length by 70%"):
        // both bases are 0.3x the original 0.9 / 0.65 m. The flame
        // fronts embed 0.02 m into the disc (anchor z -2.73, the
        // Batmobile disc's rear face -2.75) so there is no coplanar
        // z-fight.
        // 2026-12-01 GoF2 look: these consts are the FALLBACK bases
        // only — the per-vehicle base lengths now come from the
        // model's exhaust settings (FlameBaseLength /
        // FlameCoreBaseLength, set by VehicleBuilder; default outer
        // 1.20 m, core 0.72x), so a long GoF2 plume is the norm and
        // the 0.27 m stub is only the unset-vehicle default.
        public const float ThrusterFlameBaseLength = 0.27f;
        public const float ThrusterFlameCoreBaseLength = 0.195f;
        /// <summary>
        /// 2026-11-29 rear-exhaust look (Jesse: every vehicle's
        /// exhaust like the loading-splash turbine flame): the flame
        /// anchor is PER-VEHICLE now — it was a hardcoded const at
        /// the Batmobile disc's rear face (-2.73). VehicleBuilder
        /// sets it to the vehicle's own nozzle rear face + 0.02, so
        /// the flame fronts embed into that vehicle's disc instead
        /// of floating at the Batmobile's z on every other car.
        /// Default is the Batmobile value, so an unset vehicle
        /// behaves exactly as before.
        /// </summary>
        /// <summary>
        /// 2026-12-01 GoF2 look: one flame plume per engine mount,
        /// so the anchors are a LIST now (one per nozzle, set by
        /// VehicleBuilder from the vehicle's engineMounts). The
        /// singular ThrusterFlameAnchorZ below is the first plume,
        /// kept for the single-flame readers. Default is the
        /// Batmobile value, so an unset vehicle behaves as before.
        /// </summary>
        public System.Collections.Generic.List<float> ThrusterFlameAnchorZs { get; set; }

        public float ThrusterFlameAnchorZ
        {
            get
            {
                return ThrusterFlameAnchorZs != null && ThrusterFlameAnchorZs.Count > 0
                    ? ThrusterFlameAnchorZs[0]
                    : -2.73f;
            }
        }

        /// <summary>2026-12-01 GoF2 look: the outer plume's base
        /// length for THIS vehicle, from its exhaust settings
        /// (default 1.20 m); the core is FlameCoreBaseLength. Set by
        /// VehicleBuilder alongside the flame lists.</summary>
        public float FlameBaseLength { get; set; } = ThrusterFlameBaseLength;

        /// <summary>2026-12-01 GoF2 look: the white-hot core's base
        /// length for THIS vehicle (0.72x the outer by default).</summary>
        public float FlameCoreBaseLength { get; set; } = ThrusterFlameCoreBaseLength;

        /// <summary>2026-12-01 GoF2 look: the outer plume's colour
        /// for THIS vehicle, from its exhaust settings (default
        /// yellow — VehicleExhaustStore.DefaultColor; red for
        /// Batwings, blue for the Batmobile). UpdateThrusterGlow
        /// drives the outer flame + disc emission from this
        /// instead of the old hardcoded splash blue.</summary>
        public Color FlameColor { get; set; } = VehicleExhaustStore.DefaultColor;

        public VehicleData Data { get; private set; }

        // Build #398 (Jesse: Enterprise docking): cached root
        // hull collider for HullRadius below. Lazily resolved --
        // the builder adds the collider around the same time as
        // this controller, and a vehicle swap builds a fresh
        // root, so the cache can never point at another hull.
        private BoxCollider hullCollider;

        /// <summary>Build #398 (Jesse: "The enterprise is having
        /// trouble docking it should be able to dock just like
        /// the other vehicles regardless of its size"): world
        /// hull radius -- half the longer horizontal extent of
        /// the root BoxCollider (the spec footprint every
        /// builder sets, mods included), times the root lossy
        /// scale so Model Settings sizing counts. Enterprise:
        /// 75 m (150 m hull). A car: ~3.4 m. City Destroyer:
        /// 3,750 m. GarageZone turns this into the scale-aware
        /// dock reach; nothing else reads it, so flight,
        /// collision (the fixed 2.4 m centre sphere) and stats
        /// are untouched. No collider = 0 (plain zone radius,
        /// the pre-#398 behaviour).</summary>
        public float HullRadius
        {
            get
            {
                if (hullCollider == null)
                {
                    hullCollider = GetComponent<BoxCollider>();
                }
                if (hullCollider == null)
                {
                    return 0f;
                }
                Vector3 scale = transform.lossyScale;
                float halfX = hullCollider.size.x * 0.5f
                    * Mathf.Abs(scale.x);
                float halfZ = hullCollider.size.z * 0.5f
                    * Mathf.Abs(scale.z);
                return Mathf.Max(halfX, halfZ);
            }
        }

        /// <summary>Signed speed in m/s (positive forward).</summary>
        public float Speed { get; private set; }

        /// <summary>Velocity in m/s (move direction x signed speed;
        /// the DIVE/ASCEND vertical rate while diving). 2026-12-01
        /// (Jesse): NPC aim leads the player by this — the scalar
        /// Speed alone has no direction, and the move direction is a
        /// private local, so it is genuinely unreachable otherwise.</summary>
        public Vector3 Velocity { get; private set; }

        public float Fuel { get; private set; }

        /// <summary>v5: true while the FLY toggle is on (player only).</summary>
        public bool IsFlying { get; private set; }

        /// <summary>2026-12-05 (build #141): true while the player
        // vehicle is stalling — lift cut by a FLY-off tap,
        // plunging toward the surface. Read by MobileControls
        // for the DRIVE save.</summary>
        public bool IsStalling
        {
            get { return stallActive; }
        }

        /// <summary>Build #379 / v371 (Jesse): true while a DRIVE
        /// descent runs — DRIVE pressed in fly mode, slowly
        /// descending to the ground before manual driving takes
        /// over. A flavour of the controlled descent (stallActive
        /// owns the vertical), but slower and with manual
        /// throttle/steering kept. Read by MobileControls for
        /// the DRIVE sequence and its cancels.</summary>
        public bool IsDriveDescending
        {
            get { return driveDescentActive; }
        }

        /// <summary>2026-11-29: true while diving (submerged, free
        /// movement through the water column).</summary>
        public bool IsDiving { get; private set; }

        /// <summary>2026-11-29: depth below the surface in m while
        /// diving (0 otherwise). HUD readout, via SetDiveStatus.</summary>
        public float DiveDepth { get; private set; }

        /// <summary>Current fly altitude (m above the terrain), 2–1,000 m.
        /// Live readout, updated by FollowAir while flying; 0 on the
        /// ground. (Used to be the pitch buttons' target altitude —
        // 2026-11-29 pitch now angles the vehicle instead.)</summary>
        public float FlyTargetAltitude { get; private set; }

        /// <summary>v5: true while the BOOST button is held (player only).</summary>
        public bool IsBoosting { get; private set; }

        /// <summary>2026-11-29: boost charge 0..1 (1 = full). Drains
        /// over 30 s while boosting. During the 60 s lockout it is
        /// the refill progress (0→1 over the lockout), so the
        /// MobileControls charge bar shows the lockout counting down.
        /// The MobileControls charge bar reads this.</summary>
        public float BoostCharge { get; private set; }

        /// <summary>2026-11-29: true during the hard 60 s lockout
        /// that starts the moment BOOST is released or the charge
        /// runs out — BOOST stays unavailable until the lockout ends
        /// and the charge is full again. The MobileControls BOOST
        /// button greys while this is true.</summary>
        public bool BoostLockedOut { get; private set; }

        /// <summary>
        /// 2026-11-30 (Jesse): GoF2-style autopilot, engaged by
        /// TargetLockSystem (AUTO/Y cycles stations). True while the
        /// controller is steering itself toward the waypoint list.
        /// Any player input disengages it (see Update).
        /// </summary>
        public bool IsAutopilotActive { get { return autopilotActive; } }

        // Build #464 (Jesse): STRATEGIC autopilot — the AUTO
        // PILOT button. No destination: it cruises and runs
        // strategic maneuvers for the CURRENT drive mode
        // (sky/space flight, ground driving, ocean diving),
        // sequencing the existing SpecialManeuver set. Any
        // fresh player input cancels it; engaging the
        // destination autopilot (AUTO DOCK / DEST) replaces it.
        public bool StrategicAutopilotActive { get; private set; }
        private float strategicTimer;
        private int strategicIndex;
        private bool strategicBaseSteer;
        private bool strategicBaseThrottle;
        // Build #468 (Jesse): underwater strategic autopilot —
        // auto-fish + slow dive/ascend inside the safe depth
        // band. strategicPitchInput is the gentle pitch command
        // (throttle stays the cruise speed; the two were the
        // same variable, which pitched the nose up all dive).
        private float strategicPitchInput;
        private float strategicDivePhase;
        private float strategicTargetDepth = -1f;

        public void ToggleStrategicAutopilot()
        {
            if (!IsPlayerVehicle)
            {
                return;
            }
            if (StrategicAutopilotActive)
            {
                StrategicAutopilotActive = false;
                OceanFishing.AutoFishing = false;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Autopilot off", 1.5f);
                }
                return;
            }
            DisengageAutopilot();
            StrategicAutopilotActive = true;
            strategicTimer = 1.2f;
            strategicTargetDepth = -1f;
            strategicBaseSteer = Mathf.Abs(InputProvider.Steer) > 0.2f;
            strategicBaseThrottle = Mathf.Abs(InputProvider.Throttle) > 0.2f;
            stopLatched = false;
            MobileControls.ClearStopLatch();
            if (HUD.IsCreated)
            {
                string mode = IsDiving ? "auto-fishing, staying underwater"
                    : IsFlying ? (JumpGateSystem.IsInSpace ? "space flight" : "sky flight")
                    : "driving";
                HUD.Instance.ShowMessage(
                    "AUTOPILOT — strategic " + mode + " maneuvers", 2.5f);
            }
        }

        private void CancelStrategicAutopilot(bool toast)
        {
            if (!StrategicAutopilotActive)
            {
                return;
            }
            StrategicAutopilotActive = false;
            OceanFishing.AutoFishing = false;
            if (toast && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Autopilot off", 1.5f);
            }
        }

        // Build #468 (Jesse): underwater strategic autopilot.
        // Auto-fishes (OceanFishing.AutoFishing hooks + reels by
        // itself), steers toward the fish, and otherwise cruises
        // slowly diving and ascending between a shallow target
        // and a deep target — always below the surface, never
        // deeper than the safe depth for the vehicle as
        // currently fitted (CrushDepth band, with a margin;
        // a badly damaged hull stays shallower still), and
        // never into the seabed/shore. No Plunge/NoseDive/
        // BottomDrive maneuvers underwater any more — they
        // could surface or over-dive. Rates/band margins are
        // Jewel's calls.
        private void UpdateStrategicDive(float dt,
            ref float steer, ref float throttle, ref bool brake)
        {
            brake = false;
            throttle = 0.35f;
            OceanFishing.AutoFishing = true;
            float minDepth;
            float maxDepth;
            CrushDepth.SafeDepthBandForCurrentVehicle(
                out minDepth, out maxDepth);
            // Current state: a hurt hull handles less pressure.
            float hullFrac = health != null && health.MaxHealth > 0f
                ? Mathf.Clamp01(health.Health / health.MaxHealth)
                : 1f;
            float safeMax = maxDepth * (0.55f + 0.45f * hullFrac);
            float floorDepth = OceanBuilder.WaterY
                - DiveFloorY(transform.position);
            float shallow = Mathf.Max(minDepth + 8f, 15f);
            float deep = Mathf.Min(safeMax - 25f, safeMax * 0.92f);
            deep = Mathf.Min(deep, floorDepth - 12f);
            if (deep < shallow + 10f)
            {
                // Shallow water / low safe depth: stay in what
                // band there is, still submerged.
                deep = Mathf.Max(8f, Mathf.Min(deep, floorDepth - 6f));
                shallow = Mathf.Min(shallow, Mathf.Max(6f, deep - 4f));
            }
            // Slow dive/ascend cycle (~90 s), or hold near the
            // fish's depth (clamped into the band) while hunting.
            strategicDivePhase += dt * (Mathf.PI * 2f / 90f);
            float cycle = 0.5f - 0.5f * Mathf.Cos(strategicDivePhase);
            float targetDepth = Mathf.Lerp(shallow, deep, cycle);
            bool haveFish = OceanFishing.AutoFishHasTarget;
            Vector3 fishPos = OceanFishing.AutoFishTargetPosition;
            if (haveFish)
            {
                float fishDepth = OceanBuilder.WaterY - fishPos.y;
                targetDepth = Mathf.Clamp(fishDepth, shallow, deep);
            }
            // Rate-limit the target so the dive/ascend is slow
            // even when the safe band is kilometres deep.
            if (strategicTargetDepth < 0f)
            {
                strategicTargetDepth = Mathf.Clamp(
                    Mathf.Max(0f, DiveDepth), shallow, deep);
            }
            strategicTargetDepth = Mathf.MoveTowards(
                strategicTargetDepth, targetDepth, 2.5f * dt);
            strategicTargetDepth = Mathf.Clamp(
                strategicTargetDepth, shallow, deep);
            float depth = Mathf.Max(0f, DiveDepth);
            float depthError = strategicTargetDepth - depth;
            // Gentle pitch toward the target depth (positive =
            // nose up = ascend); hard limits override the cycle.
            strategicPitchInput = Mathf.Clamp(
                -depthError / 60f, -0.25f, 0.25f);
            if (depth <= shallow && depthError < 0f)
            {
                strategicPitchInput = Mathf.Min(
                    strategicPitchInput, -0.15f);
            }
            if (depth >= deep && depthError > 0f)
            {
                strategicPitchInput = Mathf.Max(
                    strategicPitchInput, 0.15f);
            }
            // Steer: toward the fish when there is one (keep a
            // little distance while reeling), else a slow weave.
            steer = Mathf.Sin(Time.time * 0.35f) * 0.4f;
            if (haveFish)
            {
                Vector3 toFish = fishPos - transform.position;
                toFish.y = 0f;
                float dist = toFish.magnitude;
                if (dist > 1f)
                {
                    float want = Mathf.Atan2(toFish.x, toFish.z)
                        * Mathf.Rad2Deg;
                    float diff = Mathf.DeltaAngle(heading, want);
                    steer = Mathf.Clamp(diff / 35f, -0.85f, 0.85f);
                    if (OceanFishing.AutoFishHunting && dist < 25f)
                    {
                        throttle = 0.18f;
                    }
                }
            }
            // Shore / seabed ahead: turn away before the beach
            // exit or the floor can take the vehicle out of
            // the water. Probe ahead and to both sides.
            Vector3 fwd = HeadingForward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f)
            {
                fwd.Normalize();
                Vector3 probe = transform.position + fwd * 55f;
                bool shoreAhead = !OceanBuilder.IsOutsideLandRect(probe)
                    || TerrainGenerator.SampleHeight(probe.x, probe.z)
                        > OceanBuilder.WaterY - 18f;
                if (shoreAhead)
                {
                    Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                    Vector3 probeR = transform.position
                        + (fwd + right).normalized * 55f;
                    Vector3 probeL = transform.position
                        + (fwd - right).normalized * 55f;
                    float hR = TerrainGenerator.SampleHeight(
                        probeR.x, probeR.z);
                    float hL = TerrainGenerator.SampleHeight(
                        probeL.x, probeL.z);
                    bool rBad = !OceanBuilder.IsOutsideLandRect(probeR);
                    bool lBad = !OceanBuilder.IsOutsideLandRect(probeL);
                    steer = (rBad || (!lBad && hL < hR)) ? -0.9f : 0.9f;
                    throttle = 0.3f;
                }
            }
            // Solid obstacle dead ahead (station, hull, rock).
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 1.5f;
            if (Physics.SphereCast(origin, 2.5f, HeadingForward,
                    out hit, 28f, ~0, QueryTriggerInteraction.Ignore)
                && hit.transform != transform
                && !hit.transform.IsChildOf(transform))
            {
                float side = Vector3.Cross(HeadingForward,
                    hit.point - transform.position).y;
                steer = side > 0f ? -0.9f : 0.9f;
            }
        }

        // One strategic step: cruise weave + obstacle steer-away
        // + sequence mode maneuvers. Rates are Jewel's calls.
        private void UpdateStrategicAutopilot(float dt,
            ref float steer, ref float throttle, ref bool brake)
        {
            if (IsDiving)
            {
                UpdateStrategicDive(dt, ref steer,
                    ref throttle, ref brake);
                return;
            }
            OceanFishing.AutoFishing = false;
            brake = false;
            throttle = IsDiving ? 0.55f : IsFlying ? 0.65f : 0.6f;
            steer = Mathf.Sin(Time.time * 0.7f) * 0.55f;
            // Steer away from anything solid dead ahead (buildings,
            // stations, NPC hulls): sphere-cast along the nose.
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 1.5f;
            if (Physics.SphereCast(origin, 2.5f, HeadingForward,
                    out hit, 28f, ~0, QueryTriggerInteraction.Ignore)
                && hit.transform != transform
                && !hit.transform.IsChildOf(transform))
            {
                float side = Vector3.Cross(HeadingForward,
                    hit.point - transform.position).y;
                steer = side > 0f ? -0.9f : 0.9f;
            }
            strategicTimer -= dt;
            if (strategicTimer > 0f || maneuverTimer > 0f
                || barrelRollTimer > 0f)
            {
                return;
            }
            SpecialManeuver[] set;
            if (IsDiving)
            {
                set = new[] { SpecialManeuver.Plunge,
                    SpecialManeuver.NoseDive,
                    SpecialManeuver.BottomDrive };
            }
            else if (IsFlying && JumpGateSystem.IsInSpace)
            {
                set = new[] { SpecialManeuver.ZeroGBarrelRoll,
                    SpecialManeuver.SnapTurn,
                    SpecialManeuver.BoostDrift,
                    SpecialManeuver.SpaceUTurn,
                    SpecialManeuver.RetrogradeFlipBurn };
            }
            else if (IsFlying)
            {
                set = new[] { SpecialManeuver.Barrel,
                    SpecialManeuver.Aileron,
                    SpecialManeuver.Corkscrew,
                    SpecialManeuver.Immelmann,
                    SpecialManeuver.SplitS,
                    SpecialManeuver.Hammerhead,
                    SpecialManeuver.KnifeEdge,
                    SpecialManeuver.Loop };
            }
            else
            {
                set = new[] { SpecialManeuver.Drifting,
                    SpecialManeuver.JTurn,
                    SpecialManeuver.BootlegTurn,
                    SpecialManeuver.UTurn,
                    SpecialManeuver.Donuts,
                    SpecialManeuver.RockfordTurn };
            }
            // Try the next few in sequence; a mode-gated refusal
            // (e.g. BottomDrive away from the seabed) just moves on.
            for (int i = 0; i < set.Length; i++)
            {
                SpecialManeuver kind =
                    set[(strategicIndex + i) % set.Length];
                if (TryStartManeuver(kind))
                {
                    strategicIndex += i + 1;
                    break;
                }
            }
            strategicTimer = 3.5f;
        }

        /// <summary>Build #381 / v373 piece B: true while the
        /// accelerating planet-approach run is engaged (see
        /// EngagePlanetApproach).</summary>
        public bool IsPlanetApproachActive { get { return planetApproachActive; } }

        /// <summary>Build #29: stunt state for StuntScoring — true
        /// while the vehicle is in a hill-jump arc (airJumping) or
        /// locked to a loop (loopActive). While loop-locked the
        /// vehicle is ON the loop surface, not airborne.</summary>
        public bool IsAirJumping { get { return airJumping; } }
        public bool IsLoopLocked { get { return loopActive; } }
        public int LoopIndex { get { return loopIndex; } }
        /// <summary>Build #29: the air-control turn rates (deg/s,
        /// CD2's turnSpeed.x/y) — the scoring system's flip/spin
        /// source. Pitch > 0 is nose-down (frontflip), < 0 nose-up
        /// (backflip).</summary>
        public float StuntAirPitchRate { get { return stuntTurnX; } }
        public float StuntAirYawRate { get { return stuntTurnY; } }

        /// <summary>
        /// 2026-11-30 (Jesse): the Time.time the autopilot last
        /// arrived at a station, or -1 when it never has.
        /// GarageZone reads it to auto-dock on autopilot arrival.
        /// Consumed (back to -1) by ConsumeAutopilotArrival when a
        /// zone auto-docks on it, so one arrival cannot dock the
        /// player at a second station they drive to afterwards.
        /// </summary>
        public float LastAutopilotArrivalTime { get; private set; } = -1f;

        /// <summary>2026-11-30 (Jesse): clears LastAutopilotArrivalTime after a zone auto-docked on it (see above).</summary>
        public void ConsumeAutopilotArrival()
        {
            LastAutopilotArrivalTime = -1f;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): true when the vehicle is down where
        /// it can dock — on the ground / pad (not flying, y at the
        /// surface it stands on), or diving (water pad — there is no
        /// landing, the pad is the destination), or in space away
        /// from the moon plain (no landing exists, the dock is the
        /// destination). False while flying somewhere a landing is
        /// possible (ground / sky / rig / moon pad), and while still
        /// descending onto the pad after fly-off: ToggleFly clears
        /// IsFlying at once, but FollowGround needs ~0.5 s to settle
        /// the vehicle onto the surface. GarageZone gates the
        /// auto-dock on this, so an autopilot arrival flies down,
        /// lands with fly off, and only then docks — never mid-air.
        /// </summary>
        public bool IsReadyToDock
        {
            get
            {
                // Space dock: no landing, dock as before — except
                // over the moon's landing plain, where the same
                // gate as ToggleFly applies and arrival lands the
                // vehicle.
                if (JumpGateSystem.IsInSpace
                    && !SpaceEnvironment.IsOverMoonLandingPlain(transform.position))
                {
                    return true;
                }
                // Water pad: diving IS the arrival, there is no landing.
                if (IsDiving)
                {
                    return true;
                }
                // Still flying, or still descending after fly-off: y
                // above the surface FollowGround is settling onto
                // (terrain, deck, sky disc, moon plain — GroundY is
                // the same surface the vehicle lands on).
                if (IsFlying)
                {
                    return false;
                }
                float groundY = GroundY(transform.position.x, transform.position.z, transform.position.y);
                return transform.position.y - groundY < 1f;
            }
        }

        /// <summary>2026-11-30: the autopilot's final waypoint (the
        /// garage / pad / dock itself). TargetLockSystem reads the
        /// same point for the distance gauge.</summary>
        public Vector3 AutopilotTarget
        {
            get
            {
                return autopilotWaypoints != null && autopilotWaypoints.Length > 0
                    ? autopilotWaypoints[autopilotWaypoints.Length - 1]
                    : Vector3.zero;
            }
        }

        /// <summary>v5: rear thruster glow material (per-vehicle instance,
        /// set by VehicleBuilder). Its emission is bright while boosting,
        /// medium while flying, dim otherwise.</summary>
        public Material ThrusterGlow { get; set; }

        /// <summary>2026-11-29: underside flight-exhaust group
        /// ("FlyExhaust" — four blue corner jets), set by
        /// VehicleBuilder. The controller shows it only while flying;
        /// null-safe (anything built without it simply has no flight
        /// exhaust). Raiders never fly, so theirs stays off.</summary>
        public GameObject FlyExhaust { get; set; }

        /// <summary>2026-11-29 exhaust animation: white-hot core
        /// material (Batmobile rear-disc centre + core flame), set
        /// by VehicleBuilder. UNUSED since the 2026-12-01 GoF2 look
        /// (the Batmobile's flame uses fresh materials now, and the
        /// core disc + core flame are driven via FlameCoreGlow) —
        /// kept so the property still exists for any other reader;
        /// the drive below is null-safe and never fires.</summary>
        public Material ThrusterCoreGlow { get; set; }

        /// <summary>2026-12-01 GoF2 look: one flame plume per
        /// engine mount — the outer plumes (transparent gradient
        /// tubes) and white-hot cores, set by VehicleBuilder. The
        /// singular ThrusterFlameBlue / ThrusterFlameCore below are
        /// the FIRST plume, kept for the single-flame readers.
        /// Null / empty when the vehicle has no rear flame.</summary>
        public System.Collections.Generic.List<Transform> ThrusterFlameBlues { get; set; }
        public System.Collections.Generic.List<Transform> ThrusterFlameCores { get; set; }

        public Transform ThrusterFlameBlue
        {
            get
            {
                return ThrusterFlameBlues != null && ThrusterFlameBlues.Count > 0
                    ? ThrusterFlameBlues[0]
                    : null;
            }
        }

        public Transform ThrusterFlameCore
        {
            get
            {
                return ThrusterFlameCores != null && ThrusterFlameCores.Count > 0
                    ? ThrusterFlameCores[0]
                    : null;
            }
        }

        /// <summary>
        /// 2026-12-01 GoF2 look: the flame materials, fresh per
        /// vehicle (no vehicle shares the thruster-bar materials
        /// any more — the Batmobile's flame is its own exhaust
        /// colour now, the bar stays cyan via ThrusterGlow). Set by
        /// VehicleBuilder alongside the flame lists; driven in
        /// UpdateThrusterGlow in the model's FlameColor (outer disc
        /// + outer plume) and white-hot (core disc + core flame) at
        /// 2x the bar's emission level so the flame reads hotter
        /// than the bar. FlameOuterGlow is the transparent gradient
        /// outer-plume material; FlameBlueGlow is the opaque nozzle
        /// disc. Null when the vehicle has no rear flame.
        /// </summary>
        public Material FlameBlueGlow { get; set; }
        public Material FlameCoreGlow { get; set; }
        public Material FlameOuterGlow { get; set; }

        /// <summary>
        /// 2026-11-29 rear-exhaust look: the glow pool on the road
        /// under the rear nozzle (the splash's blue light spilling
        /// onto the wet road) — a flat additive quad built by
        /// VehicleBuilder, toggled here with the flame. Null when
        /// the vehicle has no rear flame.
        /// </summary>
        public GameObject ThrusterGlowSpill { get; set; }

        /// <summary>Current HP, via VehicleHealth (DESIGN.md §10).</summary>
        public float Health
        {
            get { return health != null ? health.Health : (Data != null ? Data.MaxHealth : 100f); }
        }

        /// <summary>True for the player vehicle; false for raiders.</summary>
        public bool IsPlayerVehicle { get; set; }

        private VehicleHealth health;
        private float heading;
        private float pitch;
        private float roll;
        private bool groundSnapped;
        private bool flyExhaustOn;
        // 2026-11-29 rear-exhaust look: the glow-spill quad's
        // material, resolved lazily (see UpdateExhaustFlame).
        private Material glowSpillMaterial;
        // 2026-11-29 fly pitch: current smoothed pitch angle in
        // degrees, positive = nose up (the transform's Euler X is
        // the negation — Unity +X pitches the nose down).
        // 2026-12-10 (build #334): UNWRAPPED in manual flight —
        // it runs past ±90°/±180° through a vertical loop (the
        // air maneuvers already set it to ±180°/360° the same
        // way); FollowAir's rotation + move direction read it
        // unwrapped. Build #342: in SPACE (and the mine band) the
        // stick integrates it at the loop rate (build #351:
        // SpaceFlyPitchLoopRate in space, FlyPitchLoopRate in
        // the mine) and a centred
        // stick eases it to the nearest level (multiple of 360°);
        // in the SKY the stick targets the nearest equivalent
        // ±30° attitude (FlyMaxPitchAngle) and the PITCH UP /
        // PITCH DOWN buttons integrate it at FlyPitchLoopRate.
        // Diving / autopilot still use it as a ±30° target angle.
        private float flyPitch;
        // Build #383 (Jesse, v374): true only on frames where a
        // centred stick is auto-levelling flyPitch in manual
        // flight. The movement step reads it to cruise flat
        // (heading-forward, zero vertical) while the nose eases
        // level, so levelling changes ORIENTATION only — the
        // altitude the ship climbed to is retained instead of
        // the ease path (e.g. 270° -> 360°, sin(pitch) < 0)
        // flying it straight back down.
        private bool pitchAutoLeveling;
        // Build #384 (Jesse, v375 video): sign of the manual pitch
        // input this frame (+1 pitch up, -1 pitch down, 0 none).
        // The movement step clamps manual vertical velocity to
        // this sign, so a held pitch-up loop can climb or hold
        // height but NEVER descend on its inverted segment, and
        // a held pitch-down loop can descend or hold but never
        // climb back. Reset every frame with pitchAutoLeveling.
        private float manualPitchDirection;
        // Build #385 (Jesse): release-stop pitch loop.
        // Letting go of the pitch button (sky) or stick
        // (space) stops the loop rotation at once; the
        // ship settles level by UNWINDING back the way it
        // came (never continuing around to complete the
        // 360), heading retained — nose ends pointed the
        // same way, level, position held (pitchAutoLeveling
        // flat cruise during the settle).
        private bool pitchLoopSettling;
        private float pitchLoopSettleTarget;
        private float pitchLoopDirection;
        private bool pitchLoopInputHeld;
        // Build #445 (v437, Jesse video 2026-12-20): sky
        // PITCH UP / PITCH DOWN release HOLD. Tapping or
        // holding a pitch button and letting go leaves
        // flyPitch exactly where it was released (no
        // release-stop unwind, no centred-stick ease) —
        // skyPitchHoldActive latches that attitude until a
        // double-tap of the same pitch button levels the
        // ship back out (skyPitchLeveling slews to the
        // nearest level, heading retained), the stick is
        // deflected (stick takes over), or autopilot /
        // maneuver / STOP / input-blocked / docking /
        // leaving the sky clears it. Holding the button
        // still integrates flyPitch through the full 360
        // loop, ceiling/floor included (the video is at
        // the 1,000 m ceiling, where the old suppression +
        // FollowAir flatten returned the pitch to level).
        // Double-tap = a second short tap of the SAME
        // button within the window after a short first tap
        // (timings Jewel's calls); the second press is
        // consumed by the levelling, so holding it does
        // not pitch. While the attitude is held the ship
        // cruises flat at the altitude reached (movement
        // step: manualPitchDirection 0), like the old
        // auto-level altitude hold — only the nose angle
        // remains.
        private const float SkyPitchDoubleTapWindow = 0.35f;
        private const float SkyPitchTapMaxDuration = 0.35f;
        private bool skyPitchHoldActive;
        private bool skyPitchLeveling;
        private float skyPitchLevelTarget;
        private float skyPitchButtonHeldDirection;
        private float skyPitchButtonPressTime;
        private bool skyPitchButtonPressConsumed;
        private float skyPitchLastTapDirection;
        private float skyPitchLastTapReleaseTime = -10f;
        private float skyPitchLastTapDuration;

        private void ClearSkyPitchHold()
        {
            skyPitchHoldActive = false;
            skyPitchLeveling = false;
            skyPitchButtonHeldDirection = 0f;
            skyPitchButtonPressConsumed = false;
            skyPitchLastTapDirection = 0f;
            skyPitchLastTapDuration = 0f;
        }
        // Build #390 (382, Jesse GoF2 reference video): manual
        // SPACE flight is true 6DOF orientation, GoF2-style.
        // spaceOrientation is the ship's full attitude; stick
        // left/right rotates it about the ship's OWN up axis and
        // stick up/down about its OWN right axis (both at the
        // yaw rate), velocity is along the nose, and releasing
        // the stick holds the attitude/heading exactly — no
        // auto-level, no settle-unwind, no flat-heading cruise,
        // no XZ freeze, no one-way vertical clamp. heading /
        // flyPitch are kept synced as derived readouts for HUD /
        // autopilot handoff; they no longer define the attitude
        // in manual space. spaceOrientationValid is false until
        // first manual-space frame (seeded from the live
        // transform) and cleared whenever another system owns
        // attitude (autopilot, maneuver, sky, ground, dive), so
        // re-entry always seeds from the current pose, no snap.
        private Quaternion spaceOrientation = Quaternion.identity;
        private bool spaceOrientationValid;
        private float spacePitchInput;
        private bool manualSpaceFlight;
        // Build #392 (Jesse): double-tap move button in space =
        // auto-level smoothly, heading retained. Target is the
        // yaw-only attitude at the heading captured on request
        // (nose XZ heading; near-vertical nose keeps the derived
        // heading readout). Slerp eases in/out; any stick input,
        // autopilot, maneuver or leaving manual space cancels.
        private bool spaceAutoLevelActive;
        private Quaternion spaceAutoLevelTarget = Quaternion.identity;
        public bool IsSpaceAutoLeveling { get { return spaceAutoLevelActive; } }
        /// <summary>Build #393 (Jesse): docking always levels
        /// the ship with the station/hangar, whatever direction
        /// or attitude it approached from — inverted, rolled or
        /// pitched in space, sky or underwater. Heading is kept
        /// (nose XZ projection; a near-vertical nose keeps the
        /// derived heading readout), pitch/roll/bank/lean and
        /// every attitude state (space, dive, pitch loop,
        /// auto-level) reset to that level attitude, so the
        /// hangar shows it level and undocking leaves level.
        /// Called by GarageUI.OpenGarage, the one funnel for
        /// every dock (INTERACT, auto-dock, DOCK button,
        /// autopilot arrival, docked-save restore).</summary>
        public void LevelForDocking()
        {
            Vector3 nose = transform.forward;
            float levelHeading = heading;
            if (Mathf.Abs(nose.y) < 0.98f)
            {
                levelHeading = Mathf.Repeat(
                    Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg, 360f);
            }
            heading = levelHeading;
            pitch = 0f;
            roll = 0f;
            flyPitch = 0f;
            flyBankTarget = 0f;
            spaceVisualBank = 0f;
            spaceVisualPitchLean = 0f;
            pitchAutoLeveling = false;
            manualPitchDirection = 0f;
            pitchLoopSettling = false;
            pitchLoopInputHeld = false;
            ClearSkyPitchHold();
            // Build #496: docking ends any underwater depth
            // hold — its locked Y must never yank the vehicle
            // back to the pre-dock depth on undocking.
            ClearDiveDepthHold();
            ResetDiveButtonTapTracking();
            spaceAutoLevelActive = false;
            Quaternion level = Quaternion.Euler(0f, heading, 0f);
            transform.rotation = level;
            spaceOrientation = level;
            spaceOrientationValid = true;
            diveOrientation = level;
            diveOrientationValid = true;
        }

        public void RequestSpaceAutoLevel()
        {
            if (!manualSpaceFlight || !spaceOrientationValid
                || autopilotActive || maneuverTimer > 0f)
            {
                return;
            }
            Vector3 nose = spaceOrientation * Vector3.forward;
            float levelHeading = heading;
            if (Mathf.Abs(nose.y) < 0.98f)
            {
                levelHeading = Mathf.Repeat(
                    Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg, 360f);
            }
            spaceAutoLevelTarget = Quaternion.Euler(0f, levelHeading, 0f);
            spaceAutoLevelActive = true;
        }
        // Build #392 (Jesse): manual UNDERWATER attitude, same
        // user-controlled model as manual space above. Stick
        // left/right rotates about the ship's OWN up axis and
        // stick up/down about its OWN right axis, proportional
        // to deflection, through the full 360° range; releasing
        // the stick HOLDS the attitude exactly (no automatic
        // loop, no auto-level). Velocity follows the nose.
        // diveOrientationValid seeds from the live transform on
        // entry and clears whenever autopilot / a maneuver /
        // another mode owns attitude, so re-entry never snaps.
        private Quaternion diveOrientation = Quaternion.identity;
        private bool diveOrientationValid;
        private float divePitchInput;
        private bool manualDiveFlight;
        // Build #496 (Jesse): double-tap ASCEND or DIVE
        // underwater levels the depth — the underwater twin of
        // the sky PITCH double-tap (build #445). A second short
        // tap of the SAME button within the window after a short
        // first tap engages the depth hold: diveOrientation
        // slews to the yaw-only level attitude at the heading
        // captured on the second press (diveDepthLeveling, the
        // space auto-level slerp), vertical velocity is zeroed
        // and Y is locked to the depth at that press
        // (diveDepthHoldY) from the first frame, so the vehicle
        // cruises flat at that depth while the nose levels and
        // keeps holding it after. The second press is consumed
        // (holding it does not ascend/dive), exactly as the sky
        // double-tap press is. A single tap or a hold is
        // unchanged straight-vertical movement and answers at
        // once — the first tap is never delayed waiting for a
        // possible second. The hold ends on the next fresh
        // ASCEND/DIVE press (which then moves vertically as
        // normal), a stick pitch input, DRIVE's automated
        // ascent, autopilot / strategic autopilot, a maneuver,
        // docking, or leaving the dive; steering (yaw) during
        // the leveling slew cancels it (space auto-level rule),
        // steering after level keeps the depth. Timings match
        // the sky pitch double-tap (Jewel's calls).
        private const float DiveDepthDoubleTapWindow = 0.35f;
        private const float DiveDepthTapMaxDuration = 0.35f;
        private bool diveDepthHoldActive;
        private bool diveDepthLeveling;
        private Quaternion diveDepthLevelTarget = Quaternion.identity;
        private float diveDepthHoldY;
        private float diveButtonHeldDirection;
        private float diveButtonPressTime;
        private bool diveButtonPressConsumed;
        private float diveLastTapDirection;
        private float diveLastTapReleaseTime = -10f;
        private float diveLastTapDuration;

        private void ClearDiveDepthHold()
        {
            diveDepthHoldActive = false;
            diveDepthLeveling = false;
        }

        private void ResetDiveButtonTapTracking()
        {
            diveButtonHeldDirection = 0f;
            diveButtonPressConsumed = false;
            diveLastTapDirection = 0f;
            diveLastTapDuration = 0f;
        }
        // Build #392 (Jesse): sky-ceiling prompt state. Armed
        // only after the ship has been at/below the rearm
        // altitude in the sky; firing needs a manual crossing
        // into the ceiling (prev below, now at), so arrivals
        // AT the top of the sky (return gate / planet descent /
        // save restore — SyncHeading disarms) never pop it.
        // While open, inputBlocked holds the ship (brake) until
        // Jesse answers YES (JumpGateSystem.RequestSkyAscent)
        // or NO (stay in the sky, disarmed until rearm).
        private bool skyCeilingPromptOpen;
        private bool skyCeilingPromptArmed;
        private float prevSkyAltitude = -1f;
        // 2026-11-29 flight banking: target roll (deg) for this
        // frame, computed in Update from the turn input and applied
        // by FollowAir / FollowDive. 0 when not flying/diving, not
        // the player vehicle, or input is blocked — NPC flyers keep
        // the old level-out (roll -> 0).
        private float flyBankTarget;
        // Build #391 / v383 (Jesse): SPACE visual lean — while
        // turning in manual space flight the ship model banks
        // (left/right) and pitch-leans (up/down) in proportion
        // to stick deflection, easing back to level RELATIVE TO
        // THE RETAINED GoF2 attitude on release. Purely visual:
        // composed onto transform.rotation in FollowAir's space
        // branch only; spaceOrientation, velocity (nose dir),
        // heading/flyPitch readouts are never touched by it.
        public const float SpaceVisualMaxBankAngle = 30f;
        public const float SpaceVisualMaxPitchLeanAngle = 18f;
        private float spaceVisualBank;
        private float spaceVisualPitchLean;
        // 2026-11-29 takeoff assist: true right after takeoff until
        // the vehicle reaches the 14 m hover or the player gives
        // pitch input — takeoff still lifts off on its own.
        private bool flyTakeoffAssist;
        private float boostLockoutTimer;
        private bool useExternalInput;
        private float externalSteer;
        private float externalThrottle;
        private bool externalBrake;
        // 2026-11-30 (Jesse): STOP tap toggle — full stop in every
        // mode. Read once per Update frame (player only, never on
        // external input) and shared with FollowAir so the takeoff
        // assist holds still instead of rising while STOP is
        // latched. One tap latches it; any move / boost input
        // clears the latch (below), so the vehicle resumes.
        private bool stopLatched;
        // 2026-11-30 autopilot (Jesse): the waypoint list from
        // TargetLockSystem, the index being steered toward, and the
        // jump-gate leg state (a gate waypoint advances only when
        // the jump flips the space flag — never on proximity, so a
        // jump on cooldown cannot strand the vehicle steering at
        // a dock 8 km away). Player-only; NPCs never engage it.
        private bool autopilotActive;
        private Vector3[] autopilotWaypoints;
        private int autopilotWaypointIndex;
        private int autopilotGateIndex = -1;
        private bool autopilotGateExpectSpace;
        private float autopilotGateWaitTimer;
        private float autopilotArriveRadius;
        // 2026-11-30 (Jesse): DIVE / ASCEND — straight vertical
        // movement while diving. Set by UpdateAutopilot when the
        // final waypoint is (nearly) straight below (the water
        // station's pad); read by Update's movement step, which
        // then replaces the pitched forward move with a vertical
        // drop at the dive cruise speed. Cleared on disengage.
        private bool autopilotVerticalDescent;
        // 2026-12-01 (Jesse): auto-dock at 2x — true while the
        // autopilot is running a route that ends at a hangar or
        // station (set by EngageAutopilot's docking parameter:
        // EngageStation passes true except for the mine exit
        // portal; EngageJumpgate leaves it false). The mine
        // exit and the jump-gate destination travel at normal
        // speed. Cleared on disengage.
        private bool autopilotDocking;
        // 2026-12-01 (Jesse): auto-dock at 2x — per-frame cruise
        // flag, computed in UpdateAutopilot: true while a docking
        // route is outside the final 80 m creep and not still
        // climbing to a high final waypoint (the sky pad). Read
        // by Update's speed block, which doubles the cruise
        // targetSpeed while it is true. Cleared on disengage.
        private bool autopilotDockingCruise;
        // Build #359 (Jesse): space-station final approach. Latched
        // in UpdateAutopilot once a docking route's final waypoint
        // is the current/transit destination world's station dock
        // centre and the ship is within
        // AutopilotSpaceDockLatchDistance of it. While latched the
        // speed block commands autopilotSpaceDockSpeedCap (a
        // distance-based cap ending at the old 10% brake-creep at
        // the arrive radius), the heading integrator gets a turn-
        // authority floor, and UpdateAutopilot may command up to
        // AutopilotSpaceDockMaxPitchAngle of pitch. This is the
        // Kaamo circling fix: the old approach kept the 2x docking
        // cruise until 80 m, then brake-creep speed also collapsed
        // yaw authority (heading integrates steer x speedRatio),
        // leaving a minimum turn radius about as wide as the 25 m
        // capture sphere — a fast ship that missed the sphere
        // orbited it instead of docking. Cleared on engage and
        // disengage; ground/sky/water/mine/moon/gate routes never
        // latch it (see IsSpaceStationDockWaypoint).
        private bool autopilotSpaceDockFinalApproach;
        private float autopilotSpaceDockSpeedCap;
        // Build #381 / v373 piece B (Jesse): planet approach
        // flight — the accelerating straight run at a locked
        // neighbor planet's disc (SpaceEnvironment owns the
        // state machine; this controller owns the flying). While
        // set, Update's speed block commands a smoothstep ramp
        // from the engagement speed to planetApproachPeakSpeed
        // over planetApproachRampSeconds, ignoring the speed
        // slider (a slider at zero must not strand the flight,
        // the space-dock latch's lesson), and UpdateAutopilot
        // may pitch up to PlanetApproachMaxPitchAngle at the
        // disc (its centre sits well above the space Y band, so
        // the general 30° cap would leave the nose under it)
        // with no final-80 m brake creep. Fresh player input
        // disengages exactly like any autopilot run. Cleared by
        // every EngageAutopilot and by DisengageAutopilot, so a
        // superseding engagement can never inherit it.
        private bool planetApproachActive;
        private float planetApproachStartSpeed;
        private float planetApproachPeakSpeed;
        private float planetApproachRampSeconds;
        private float planetApproachElapsed;
        private const float PlanetApproachMaxPitchAngle = 60f;
        // Build #381 / v373 piece B: after an approach cancel at
        // travel speed, Speed bleeds back to cruise at
        // PlanetApproachBleedRate instead of the normal decel
        // (240 m/s at Accel x1.5 would carry ~800 m past the
        // cancel). Set by DisengageAutopilot when it ends an
        // approach run fast; cleared at cruise, on any engage,
        // and by SettleForPlanetArrival.
        private bool planetApproachSpeedBleed;
        private const float PlanetApproachBleedRate = 120f;
        // Build #381 (Jesse — autopilot/DEST/Khador arrival must
        // work in ALL terrain at ANY speed): generalized approach
        // control, the space-station final approach above extended
        // to every waypoint in every mode (space gate, sky, ground
        // drive, dive, mine). Latched per waypoint inside
        // AutopilotApproachLatchDistance; while latched the speed
        // block commands autopilotApproachSpeedCap (distance-based,
        // ending at brake-creep at a final/gate capture radius),
        // steering sharpens, pitch may steepen, and the heading
        // integrator gets a turn-authority floor. The old profile
        // ran the player's speed slider (100% = full top speed,
        // 2x that on a docking cruise) right up to an 80 m binary
        // brake on final waypoints only — a gate leg never slowed
        // at all — so at over 50% slider the turn radius
        // (speed / yaw rate) was wider than the 14 m gate trigger
        // / 5 m arrive sphere and the ship orbited the gate.
        // Cleared on engage, disengage and waypoint change.
        private bool autopilotApproachActive;
        private float autopilotApproachSpeedCap;
        private int autopilotApproachWaypointIndex = -1;
        // 2026-12-01 (Jesse): DEST sometimes didn't work — the
        // disengage guard in Update fired on the LEVEL of the
        // input, so input already held when the autopilot engaged
        // (stick still deflected while the player tapped DEST with
        // the other hand, BRAKE still held) dropped it the instant
        // it engaged, or on the first wiggle after. The baseline
        // snapshots the input at engagement; only FRESH input
        // disengages — an axis that was neutral going live, a
        // button that was up going down, a newly latched STOP.
        // Held input is ignored until it is released, when its
        // baseline clears, so a later press still takes over at
        // once. Cleared on disengage.
        private bool autopilotBaseSteerActive;
        private bool autopilotBaseThrottleActive;
        private bool autopilotBaseBrake;
        private bool autopilotBaseStop;
        private bool autopilotBaseClimb;
        private bool autopilotBaseDescend;
        private bool autopilotBaseDive;
        private bool autopilotBaseAscend;
        private bool autopilotBaseAltitudeUp;
        private bool autopilotBaseAltitudeDown;
        /// <summary>Disengage dead zone — the same 0.2 the guard
        // used as a literal before this snapshot existed.</summary>
        private const float AutopilotInputDeadZone = 0.2f;
        /// <summary>2026-12-01 (Jesse): a grounded waypoint sits
        // on the terrain under it (a metre or two of sampling
        // difference at most); an air waypoint sits 14 m or more
        // above it (cruise point, sky pad, jump gate). A waypoint
        // more than this far above the terrain is a flight leg —
        // the autopilot takes off for it instead of driving.</summary>
        private const float AutopilotTakeoffMargin = 10f;
        /// <summary>2026-12-01 (Jesse): auto-dock at 2x — the
        /// docking run travels at twice the normal autopilot
        /// cruise speed (fly/dive slider cruise, ground full
        /// throttle). Applied in Update's speed block while
        /// autopilotDockingCruise is true.</summary>
        private const float AutopilotDockingSpeedMultiplier = 2f;
        /// <summary>Build #359: a space-station docking route
        /// latches its final-approach mode this far from the dock
        /// centre. 2000 m covers the whole space play box (the
        /// farthest corner is about 1.73 km from the Void dock
        /// centre, less for every other station), so a docking
        /// run engaged anywhere in the destination world's space
        /// is under final-approach control from the start — in
        /// particular it cannot strand at a zero speed slider,
        /// which the old slider-driven cruise could. A cross-
        /// world route only latches in the last 2 km of its
        /// corridor leg. Once latched it stays latched until
        /// arrival or disengage, so an overshoot cannot re-enter
        /// 2x cruise and circle.</summary>
        private const float AutopilotSpaceDockLatchDistance = 2000f;
        /// <summary>Build #359: at and beyond this distance the
        /// final-approach speed cap is the normal docking cruise
        /// (FlyCruiseFraction x AutopilotDockingSpeedMultiplier
        /// of top speed — the old default-slider docking speed),
        /// so latching early does not slow the long leg.</summary>
        private const float AutopilotSpaceDockCruiseDistance = 500f;
        /// <summary>Build #359: inside this distance the final-
        /// approach speed cap eases from FlyCruiseFraction of top
        /// speed down to FlyBrakeMinFraction at the arrive
        /// radius (between here and the cruise distance it eases
        /// from the docking cruise down to the cruise fraction),
        /// so the ship is already slow enough to turn into the
        /// capture sphere.</summary>
        private const float AutopilotSpaceDockSlowDistance = 240f;
        /// <summary>Build #359: steepest pitch the space-station
        /// final approach may command. The general autopilot cap
        /// is FlyMaxPitchAngle (30°), but a tall station's centre
        /// can sit almost straight below the arrival point
        /// (Kaamo centre Y about 39, arrival Y 260 only 280 m
        /// away horizontally); at 30° the ship descended too
        /// shallowly, overshot, and circled. Space has no stall
        /// model here, so the docking approach may point much
        /// more directly at the centre.</summary>
        private const float AutopilotSpaceDockMaxPitchAngle = 80f;
        /// <summary>Build #359: minimum heading authority during
        /// the space-station final approach, in the same units as
        /// speedRatio. At brake-creep speedRatio is 0.1 and the
        /// old yaw rate gave a turn radius comparable to the
        /// 25 m dock sphere; 0.75 keeps the radius to a few
        /// metres at creep speed, so a missed pass turns back
        /// into the sphere instead of orbiting it. Manual flight
        /// and every non-space-station autopilot route keep the
        /// exact old speedRatio rule.</summary>
        private const float AutopilotSpaceDockTurnAuthority = 0.75f;
        /// <summary>Build #381: generalized approach control (all
        /// modes, any slider speed) latches this far from the
        /// current waypoint and stays latched for that waypoint
        /// through any overshoot, so a fast pass cannot re-enter
        /// full cruise and circle. 500 m at BrakeDecel (40 m/s^2)
        /// is far more than the braking distance from the fastest
        /// approach entry (2x docking cruise / boost), so the cap
        /// profile below is always reachable before capture.</summary>
        private const float AutopilotApproachLatchDistance = 500f;
        /// <summary>Build #381: inside this distance the approach
        /// speed cap eases from FlyCruiseFraction of top speed
        /// down to the capture floor (between here and the latch
        /// distance it eases from the docking cruise down to the
        /// cruise fraction) — the same profile as the space-station
        /// final approach, now for every waypoint.</summary>
        private const float AutopilotApproachSlowDistance = 240f;
        /// <summary>Build #381: capture radius of a jump-gate leg —
        /// the gate trigger sphere (JumpGateSystem col.radius).
        /// The approach cap reaches brake-creep here, so the ship
        /// crosses the ring slow enough to turn into it instead
        /// of orbiting outside the trigger.</summary>
        private const float AutopilotGateCaptureRadius = 14f;
        /// <summary>Build #381: capture radius of an intermediate
        /// waypoint — the proximity advance distance in
        /// UpdateAutopilot. Intermediate waypoints only need a
        /// pass-through, so their cap floor is the cruise
        /// fraction, not brake-creep.</summary>
        private const float AutopilotIntermediateCaptureRadius = 40f;
        /// <summary>Build #381: steepest pitch the generalized
        /// approach may command (air/space/dive) — same 80° as
        /// the space-station final approach, so a destination
        /// almost straight above/below is reached directly
        /// instead of spiralled around at the 30° cap.</summary>
        private const float AutopilotApproachMaxPitchAngle = 80f;
        /// <summary>Build #381: minimum heading authority while
        /// approach control is latched, all modes — slowing to
        /// brake-creep no longer collapses the turn (heading
        /// integrates steer x speedRatio), so a missed pass turns
        /// back into the capture radius instead of orbiting it.
        /// Manual flight keeps the exact old speedRatio rule.</summary>
        private const float AutopilotApproachTurnAuthority = 0.75f;
        // 2026-12-01 (Jesse): hill-jump airtime — monster-truck
        // style. Cresting a hill at speed launches the vehicle
        // off the crest instead of hugging the terrain down the
        // far side: while airborne the y is ballistic (see
        // FollowGround), not lerped to the ground. airJumpVy is
        // the vertical speed; airJumping is set on launch and
        // cleared on landing, on any teleport / snap, and on
        // leaving ground mode (takeoff, dive entry). Ground mode
        // only — the mine is excluded at the launch check (the
        // tunnels have roofs).
        private bool airJumping;
        private float airJumpVy;
        /// <summary>Minimum forward speed for a crest launch —
        // crawling over a hill at less than this just follows the
        // ground (about a third of a fast car's top speed).</summary>
        private const float HillJumpMinSpeed = 15f;
        /// <summary>Launch vertical speed, clamped: the slope's
        // share of the forward speed, at least a small hop, at
        // most a big crest at full speed.</summary>
        private const float HillJumpMinVy = 3f;
        private const float HillJumpMaxVy = 12f;
        /// <summary>Gravity while rising / near the apex — less
        // than Earth, so the arc floats a little at the top
        // (the "anti-gravity" Jesse asked for).</summary>
        private const float HillJumpRiseGravity = 6f;
        /// <summary>Gravity while falling — more than Earth, so
        // the vehicle comes back down quickly and the airtime
        // stays brief.</summary>
        private const float HillJumpFallGravity = 20f;
        // 2026-12-05 (build #141 — Jesse: stall on FLY-off):
        // turning off fly mode while flying cuts the lift — the
        // vehicle descends toward the surface. The forward speed
        // bleeds off at the existing brake decel (BrakeDecel,
        // 40 m/s^2). 2026-12-10 (build #328 — Jesse: FLY-off
        // must not kill): the descent is a controlled
        // auto-landing, not the old hill-jump plunge (20 m/s^2,
        // no cap, nose +25 deg, exploding on impact) — the sink
        // rate is height-proportional (StallDescentGain),
        // capped between StallDescentMinSink (gentle touchdown)
        // and StallDescentMaxSink, the nose levels instead of
        // dropping, and on reaching the surface the vehicle
        // switches to drive mode (StallLand) instead of
        // exploding. The stall only ever lives on the player
        // vehicle (ToggleFly is player-only, and the trigger is
        // the player's FLY tap in Update) — NPCs never stall.
        private bool stallActive;
        private float stallVy;
        private float stallWarnTimer;
        // Build #379 / v371 (Jesse): DRIVE descent — the DRIVE
        // button in fly mode descends slowly to the ground, then
        // manual driving (no auto-dock, no flying). It rides the
        // controlled-descent machinery above (stallActive /
        // StallFall / StallSurfaceY / StallLand) with its own
        // flag, so every existing guard that keeps a descending
        // vehicle out of dive conversion / FollowGround's plunge
        // lerp applies unchanged. Differences from a FLY-off
        // descent: a slower sink (below), and the player's
        // throttle/steering stay live (the speed block's stall
        // bleed-off is skipped) so the landing spot can be
        // aimed while coming down. Cleared by CancelStall and
        // StallLand, so it can never outlive the descent.
        private bool driveDescentActive;
        /// <summary>Controlled-descent sink rate (build #328):
        // sink = clamp(height above the surface * gain, min,
        // max) m/s — steady from altitude, gentle at touchdown.
        // Build 372 (Jesse): twice as fast — gain/min/max all
        // doubled from 0.3 / 3 / 15.</summary>
        private const float StallDescentGain = 0.6f;
        private const float StallDescentMinSink = 6f;
        private const float StallDescentMaxSink = 30f;
        /// <summary>How fast the sink rate is approached (m/s^2)
        // — the descent eases in instead of snapping. Build 372:
        // doubled with the sink rate, same ease-in time.</summary>
        private const float StallDescentAccel = 60f;
        /// <summary>How often the stall toast re-fires while
        // falling (s) — the toast itself lasts the same long.</summary>
        private const float StallWarnInterval = 2.5f;
        /// <summary>Build #379 / v371 (Jesse): DRIVE-descent sink
        /// rate — sink = clamp(height * gain, min, max) m/s, the
        /// same shape as the FLY-off descent but slower.
        /// Build 372 (Jesse): twice as fast — gain/min/max all
        /// doubled from 0.35 / 1.2 / 5: 10 m/s from altitude
        /// (above ~14 m), easing through ~7 m/s at 10 m and
        /// ~3.5 m/s at 5 m to a 2.4 m/s touchdown. From the
        /// 14 m hover that is roughly 3.5 s to the ground
        /// (~13 s from 100 m, ~43 s from the 400 m ceiling) —
        /// FLY (or DRIVE again) cancels back to flight at any
        /// point. Manual steering/throttle and touchdown to
        /// manual drive unchanged; still no auto-dock.</summary>
        private const float DriveDescentGain = 0.7f;
        private const float DriveDescentMinSink = 2.4f;
        private const float DriveDescentMaxSink = 10f;
        /// <summary>How fast the DRIVE-descent sink rate is
        /// approached (m/s^2) — gentler than the FLY-off
        /// descent's, so pressing DRIVE eases into the sink
        /// (~0.8 s to full rate) instead of dropping. Build
        /// 372: doubled with the sink rate, same ease-in.</summary>
        private const float DriveDescentAccel = 12f;
        /// <summary>Nose-up attitude held in the air (deg — the
        // same sign as the terrain pitch: negative is nose up).</summary>
        private const float HillJumpAirPitch = -8f;
        // 2026-12-02 (build #27 — CD2 stunt loops): a true loop needs
        // the vehicle to invert, but FollowGround clamps pitch to
        // +-20 deg, so a vehicle cannot invert from height samples
        // alone. The loop lock fixes that: entering a loop's bottom
        // point at speed locks the vehicle to that loop (loopActive,
        // loopIndex); GroundY then returns the circle height and
        // FollowGround drives the pitch from the loop angle instead
        // (loopAngle, unwrapped 0 -> 360 deg through the top, so the
        // pitch runs continuously instead of snapping). The lock
        // releases when the angle completes (360 deg full loop,
        // 180 deg half-loop — the track ends at the top and the
        // vehicle launches off it) or when the vehicle leaves the
        // loop's track. Cleared on any teleport / snap, like airJumping.
        private bool loopActive;
        private int loopIndex = -1;
        private float loopAngle;
        // 2026-12-02 (build #29 — CD2 stunt controls): air control
        // while airborne in ground mode (CD2 §5.2 ApplyTurning).
        // stuntTurnX/Y are the turn rates (deg/s) the stick feeds;
        // stuntAirPitch/Yaw are the unwrapped air rotation (deg) they
        // integrate into; stuntAirSmooth ramps the landing-prediction
        // auto-level (§5.4) in when no tilt is held. The rates are
        // the scoring system's flip/spin source.
        private float stuntTurnX;
        private float stuntTurnY;
        private float stuntAirPitch;
        private float stuntAirYaw;
        private float stuntAirSmooth;
        /// <summary>CD2 §5.2: tilt/yaw accel 250 deg/s^2, decay
        /// 1.5/s — terminal air-rotation rate ~167 deg/s, so a full
        /// flip or spin takes ~2.16 s of held input.</summary>
        private const float StuntAirTurnAccel = 250f;
        private const float StuntAirTurnFriction = 1.5f;
        /// <summary>CD2 §5.4: landing-prediction correction speed
        /// (1.0/s exponential ease toward level).</summary>
        private const float StuntAirLevelRate = 1f;
        // 2026-12-02 (build #29 — CD2 stunt boost): the stunt-area
        // boost profile (CD2 §7.2 — 100 units, 0.5/tick drain at
        // 50 Hz = 4 s burn, 0.3/tick refill after 0.1 s idle =
        // ~6.7 s to full, no lockout). On the 0..1 charge scale:
        // drain 0.25/s, refill 0.15/s.
        private const float StuntBoostDrainRate = 0.25f;
        private const float StuntBoostRefillRate = 0.15f;
        private const float StuntBoostIdleDelay = 0.1f;
        private float stuntBoostIdleTimer;
        private bool stuntBoostWasActive;
        // 2026-12-01 (Jesse): barrel roll — one full 360° roll
        // around the forward axis. barrelRollTimer counts down
        // from BarrelRollDuration while a roll runs; the angle is
        // derived from it (0..-360, rolling right) and added to
        // the bank roll at the rotation line in FollowAir, so the
        // flight path never changes — only the attitude spins.
        // Taps while a roll runs are ignored (TryStartBarrelRoll
        // returns false). Flying only — driving / diving never
        // start one, and the angle is 0 outside FollowAir.
        private float barrelRollTimer;
        private float barrelRollAngle;
        /// <summary>One full roll takes this long (Jesse asked
        // for roughly 1–1.5 s).</summary>
        private const float BarrelRollDuration = 1.25f;
        // 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
        // radials): the special-maneuver state machine. One generic
        // timer (maneuverTimer counts down from maneuverDuration)
        // drives all 32 maneuvers (25 from #82, 7 space kinds from
        // build #134); AdvanceManeuver (called from
        // Update right after input/autopilot) computes the per-frame
        // outputs from the progress p = 1 - timer/duration:
        // maneuverRollAngle / maneuverPitchAngle are additive at the
        // rotation lines (FollowAir's three lines take the roll,
        // FollowGround takes roll + pitch), so attitude never
        // touches the bank / terrain pitch underneath; flyPitch is
        // set directly for the air maneuvers that own it (the pitch
        // block is gated off while a maneuver runs, so the stick
        // never fights it); the heading is driven absolutely (from
        // maneuverStartHeading) or by a yaw rate, and persists
        // after the maneuver; maneuverSpeedOverride (when set)
        // replaces the speed block's target; maneuverLateralSpeed
        // is a sideways position offset in the movement step (same
        // shape as the dodge burst — StuntScoring measures the
        // position delta, so a drift slide scores through the
        // normal drift path, with no direct DoTrick call).
        // groundRolloverAngle is the PERSISTENT part of Controlled
        // Rollovers: after a flip the car stays on its roof (-180)
        // until the player taps it again (back to 0). The barrel
        // roll is NOT here — it keeps its own timer/angle above,
        // and TryStartManeuver(Barrel) delegates to it.
        private SpecialManeuver maneuverKind = SpecialManeuver.None;
        private float maneuverTimer;
        private float maneuverDuration;
        private float maneuverStartHeading;
        private float maneuverStartSpeed;
        private float maneuverRollAngle;
        private float maneuverPitchAngle;
        private float maneuverLateralSpeed;
        private bool maneuverHasSpeedOverride;
        private float maneuverSpeedOverride;
        private float groundRolloverAngle;
        private GameObject firewallEffect;
        private bool wallOfDeathLoopEntered;
        private bool wallOfDeathHasTarget;
        private Vector3 wallOfDeathTarget;
        // 2026-12-05 (build #134 — Jesse: space stunts): the
        // slingshot's start state — the heading bend (deg,
        // signed toward the nearest moon) and the speed boost
        // (0..0.6), both scaled by moon proximity at the tap.
        // Captured in TryStartManeuver; the moon does not move,
        // so the start values stay true for the run.
        private float maneuverSlingshotBend;
        private float maneuverSlingshotBoost;
        // 2026-12-05 (build #133 — Jesse: water stunts): the
        // breach's phase flag — set the first frame the breach
        // is out of the water (surfaced), so the run ends when
        // it dives back in. Reset at the start (TryStartManeuver)
        // and the end (EndManeuver) of every maneuver.
        private bool breachSurfaced;
        // 2026-12-08 (build #276 — Jesse: only a couple of the
        // water stunts work): whether the running maneuver
        // started while diving. The water run gates use it so a
        // maneuver started underwater keeps running underwater
        // (plunge / nose dive / hydroplane dive to the surface
        // or the seabed), while one started flying / on the
        // surface keeps its old end condition (plunge ends at
        // the splash, hydroplane ends when it leaves the
        // surface). Captured in TryStartManeuver, cleared in
        // EndManeuver — same shape as breachSurfaced above.
        private bool maneuverStartedDiving;
        // Shared unit quad (1x1, XY plane, facing +Z, UV v=1 at
        // the bottom) for the Firewall Runs flame wall — built
        // once, reused by every quad of every wall.
        private static Mesh firewallQuadMesh;
        // 2026-12-01 (Jesse): swipe to dodge — a quick lateral
        // sidestep in the swipe direction (left/right) to get out
        // of the line of fire. dodgeTimer counts down from
        // DodgeDuration while a dodge runs; dodgeDirection is -1
        // (left) or +1 (right); dodgeCooldownTimer blocks a second
        // dodge until DodgeCooldown has passed (no spam). dodgeRoll
        // is the visual lean into the dodge (deg, same sign
        // convention as the flight bank: a right dodge banks
        // right, i.e. negative) — added to the roll at the four
        // rotation lines in FollowAir / FollowDive / FollowGround,
        // like barrelRollAngle, so it never touches the terrain /
        // bank roll underneath. The displacement is applied in
        // Update's movement step (see below), so it works in all
        // three modes — ground, flying and diving — and the world
        // clamps still apply to the dodged position. Player-only:
        // TryStartDodge gates on IsPlayerVehicle, and NPC
        // controllers never receive a swipe.
        private float dodgeTimer;
        private float dodgeDirection;
        private float dodgeCooldownTimer;
        private float dodgeRoll;
        /// <summary>How long one dodge lasts (s).</summary>
        private const float DodgeDuration = 0.4f;
        /// <summary>Lateral speed during a dodge (m/s) — 18 m/s
        /// over 0.4 s is a ~7 m sidestep, about two vehicle widths
        /// for the Batmobile: enough to clear a tracer line.</summary>
        private const float DodgeSpeed = 18f;
        /// <summary>Time between dodges (s).</summary>
        private const float DodgeCooldown = 1.5f;
        /// <summary>Visual lean into the dodge (deg).</summary>
        private const float DodgeLeanAngle = 18f;
        // 2026-12-05 (build #142 — Jesse: high-speed drift):
        // a sudden sharp turn above half speed makes the car
        // drift — the rear steps out and the car slides
        // sideways while the nose points into the turn — and
        // it straightens itself out afterward with no input
        // needed. driftAngle is the slide itself (deg, signed:
        // + = the travel direction sits right of the heading,
        // i.e. a right-hand drift): the body yaw stays on the
        // heading (FollowGround rotates to it) while the car
        // moves along heading - driftAngle. driftEngaged is
        // the slide state; driftSteerSmallTimer is the time
        // since the wheel was near-centre, which is what
        // "suddenly" is measured against. The numbers:
        // DriftSpeedFraction 0.5 (the "50% speed" gate, on
        // speedRatio = Speed / current top speed — road /
        // off-road / boost factors included); DriftSteerLock
        // 0.8 (near-full lock to engage); DriftSteerSmall 0.4
        // (near-centre); DriftSuddenWindow 0.2 s (lock must be
        // reached within 0.2 s of being near-centre); DriftMax
        // Angle 15 deg (the full slide); DriftAttackRate 90
        // deg/s (how fast the slide steps out); DriftRecovery
        // Rate 30 deg/s (how fast it straightens itself out
        // — the autocorrect, ~0.5 s from a full slide).
        private float driftAngle;
        private float driftSteerSmallTimer;
        private bool driftEngaged;
        private const float DriftSpeedFraction = 0.5f;
        private const float DriftSteerLock = 0.8f;
        private const float DriftSteerHold = 0.7f;
        private const float DriftSteerSmall = 0.4f;
        private const float DriftSuddenWindow = 0.2f;
        private const float DriftMaxAngle = 15f;
        private const float DriftAttackRate = 90f;
        private const float DriftRecoveryRate = 30f;
        // 2026-12-01 (Jesse): stealth cloak — GoF2 cloak devices
        // (Sight Suppressor II / U'tool / Shadow Ninja) turn the
        // player's vehicle invisible for the item's duration, then
        // the item's recharge must pass before re-use. cloakTimer
        // counts the invisibility down, cloakRechargeTimer the
        // recharge; the active item's duration / recharge are
        // cached at activation (longest-duration fitted cloak
        // wins — see EquipmentEffects.CloakForCurrentVehicle).
        // cloakHiddenRenderers is the hide list: every renderer
        // under the vehicle root that was enabled when the cloak
        // started (meshes, exhaust jets, flames, glow, muzzle
        // flash quads, tracers) — disabled while cloaked and
        // re-enabled exactly on uncloak. Player-only; NPCs never
        // cloak (their controllers are disabled and never read
        // the STEALTH input).
        // 2026-12-05 (Jesse, build #131): the hide is no longer
        // instant — the vehicle fades / shimmers out over
        // CloakFadeDuration and fades back in when the cloak
        // ends, instead of vanishing in one frame. The fade is
        // RENDERING ONLY: the timers (and IsCloaked, which the
        // NPCs read) still engage at the tap, so hostile NPCs
        // stop attacking from the tap, exactly as before. The
        // fade swaps each cached renderer's materials for
        // transparent clones (the OceanBuilder transparent-water
        // setup, proven on device) and animates their alpha;
        // the originals are restored when the fade finishes, so
        // the fully-hidden state is byte-for-byte today's state
        // (same materials, same disabled list). cloakFadePhase
        // is 0 none, +1 fading out, -1 fading in; cloakFadeT
        // is 0..1 progress. The parallel cloakFade* lists are
        // per-renderer, per-material-slot: originals, clones,
        // original _BaseColor (or _Color), original emission.
        private float cloakTimer;
        private float cloakRechargeTimer;
        private float cloakRechargeS;
        private readonly List<Renderer> cloakHiddenRenderers = new List<Renderer>();
        private const float CloakFadeDuration = 0.8f;
        private const float CloakShimmerRipple = 0.12f;
        private const float CloakShimmerCycles = 6f;
        private int cloakFadePhase;
        private float cloakFadeT;
        // Build #410 / v402 (Jesse: stealth should hide the
        // turrets too): throttle for the fully-cloaked rescan
        // that adopts renderers built after the cloak started
        // (turret heads rebuild on loadout-version changes).
        private float cloakRescanTimer;
        private readonly List<Material[]> cloakFadeOriginals = new List<Material[]>();
        private readonly List<Material[]> cloakFadeMaterials = new List<Material[]>();
        private readonly List<Color[]> cloakFadeBaseColors = new List<Color[]>();
        private readonly List<Color[]> cloakFadeEmissions = new List<Color[]>();
        private readonly Collider[] overlapBuffer = new Collider[16];
        // Build #390 / v381 piece B (Jesse — building collisions
        // OFF, steer around instead): the building-avoidance
        // state. buildingAvoidSteer is the smoothed signed steer
        // the avoidance adds to the heading (+ = turn right, in
        // travel-direction terms, so reverse works too);
        // buildingAvoidDeflect is the same signal smoothed for
        // the velocity deflection in the movement step (the
        // travel direction is rotated tangentially by up to
        // BuildingAvoidMaxDeflectDegrees, so the path curves
        // around the footprint even where the yaw rate alone
        // could not turn tightly enough). buildingAvoidSide is
        // the last chosen side (+1 right / -1 left) — the
        // hysteresis that stops a head-on approach flip-flopping
        // left/right every frame. All three decay to neutral
        // whenever the avoidance is gated off (autopilot,
        // garage zone, space, dive, mine, maneuver...), so no
        // stale deflection can leak into another mode.
        private float buildingAvoidSteer;
        private float buildingAvoidDeflect;
        private float buildingAvoidSide = 1f;
        private readonly RaycastHit[] buildingProbeBuffer = new RaycastHit[16];
        /// <summary>Build #390: whisker probe half-angle (deg).
        /// The two side probes at +/- this angle are what tell
        /// the avoidance which side of a building has clearance
        /// (corner approaches) and catch a wall the centre probe
        /// would only clip.</summary>
        private const float BuildingAvoidWhiskerDegrees = 18f;
        /// <summary>Build #390: lookahead = clamp(min + |Speed| x
        /// seconds, min, max) metres. ~1.1 s of travel: 26 m at
        /// a 15 m/s drive, 43 m at a 30 m/s fly cruise, capped
        /// at 60 m under boost so a dense city does not steer
        /// the ship from two blocks away.</summary>
        private const float BuildingAvoidLookaheadMin = 35f;
        private const float BuildingAvoidLookaheadMax = 240f;
        private const float BuildingAvoidLookaheadSeconds = 2.4f;
        /// <summary>Build #390: the avoidance never commands
        /// more than this fraction of full steer, so a full
        /// opposite player steer always out-turns it — the
        /// player can still deliberately squeeze past / through
        /// (building collision is off, so nothing stops them).</summary>
        private const float BuildingAvoidMaxSteer = 1.0f;
        /// <summary>Build #390: peak tangential velocity
        /// deflection (deg) at full urgency. The nose turns by
        /// the steer term; the travel direction additionally
        /// rotates by up to this much, then eases back to the
        /// nose as the building clears.</summary>
        private const float BuildingAvoidMaxDeflectDegrees = 85f;
        /// <summary>382: probe/guard sphere radius — the 2.4 m
        /// collision sphere plus a skin margin, so the hull
        /// width (not just the centre ray) is what gets kept
        /// out of the footprint.</summary>
        private const float BuildingAvoidRadius = 2.65f;
        /// <summary>
        /// Build #44 (Jesse 2026-12-02): ship-to-ship collision
        /// damage. Grounded against weapon damage (WeaponCatalogue:
        /// the lightest primary, Micro Gun MK I, is 2 dmg/shot at
        /// 4.55 shots/s ≈ 9 DPS; a mid gun is 12–28/shot; the
        /// Raccoon is ~120/shot): 5 HP per tick at a 1 s per-pair
        /// cooldown is 5 DPS — below the weakest gun's DPS and a
        /// small fraction of one mid-gun shot, so a scrape is felt
        /// but never melts a hull. Against a 3000-hull fallback NPC
        /// (750 shield + 750 armour + 3000 hull = 4500 effective)
        /// a kill from full would take 900 ticks of continuous
        /// contact — and the floor below stops neutrals ever dying
        /// from bumps at all. Both ships take the same tick.
        /// </summary>
        private const float CollisionDamageAmount = 5f;
        private const float CollisionDamageCooldownSeconds = 1f;
        /// <summary>
        /// Last collision-damage time per NPC hull (the pair is the
        /// player + that NPC). Entries for despawned/destroyed NPCs
        /// go stale — they are dropped on access, and the whole map
        /// is cleared if it ever grows past the cap (cooldown state
        /// is 1 s ephemeral; worst case a ram right after a clear
        /// deals one tick early).
        /// </summary>
        private const int CollisionDamageTimesCap = 128;
        private readonly Dictionary<VehicleHealth, float> collisionDamageTimes =
            new Dictionary<VehicleHealth, float>();
        // 2026-11-29 exhaust animation: cached transforms for the
        // rear-exhaust disc scale pulse ("Thruster" + white centre
        // "ThrusterCore", direct children of the root), the lazily
        // resolved fly-jet material + jet transforms (bottom-fixed
        // length pulse), and the trailing-flame lengths.
        private Transform thrusterTransform;
        private Vector3 thrusterBaseScale;
        private Transform thrusterCoreTransform;
        private Vector3 thrusterCoreBaseScale;
        private Material flyExhaustMat;
        private Transform[] flyJetTransforms;
        private float[] flyJetBaseBottom;
        private float[] flyJetBaseScaleY;
        private bool flyJetsResolved;
        private float flameLength;
        private float flameCoreLength;
        private bool flameVisible;

        private void Awake()
        {
            Fuel = FuelCapacity;
            WorldData.OnOriginShifted += OnOriginShifted407;
            BoostCharge = 1f;
            FlyTargetAltitude = FlyDefaultAltitude;
            health = GetComponent<VehicleHealth>();
            if (health == null)
            {
                health = gameObject.AddComponent<VehicleHealth>();
            }
            heading = transform.eulerAngles.y;
            if (Data == null)
            {
                Data = VehicleData.Get(VehicleId.Duster);
            }
        }

        /// <summary>
        /// 2026-12-05 (build #131): a vehicle switch destroys
        /// this GameObject (GameManager.SpawnPlayerVehicle) — if
        /// a cloak fade was mid-flight, its cloned transparent
        /// materials would leak (new Material() is not part of
        /// the GameObject, so destroying the vehicle does not
        /// destroy them). Cancel the fade: originals back,
        /// clones destroyed. No-op when no fade is running
        /// (NPC controllers never cloak).
        /// </summary>
        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            if (autopilotWaypoints != null)
            {
                for (int i = 0; i < autopilotWaypoints.Length; i++)
                {
                    autopilotWaypoints[i].x += deltaX;
                }
            }
            wallOfDeathTarget.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
            CancelCloakFade();
        }

        /// <summary>Re-reads heading from the live transform rotation.
        /// Call after spawn positioning: Awake runs at Instantiate time
        /// with identity rotation, so the heading captured there is stale
        /// (pre-flight P1-3) and the player would always snap to +Z.</summary>
        public void SyncHeading()
        {
            heading = transform.eulerAngles.y;
            spaceOrientationValid = false;
            diveOrientationValid = false;
            manualDiveFlight = false;
            // Build #496: spawn / teleport / save restore ends
            // any underwater depth hold (stale locked Y).
            ClearDiveDepthHold();
            ResetDiveButtonTapTracking();
            // Build #392: SyncHeading runs on spawn / teleport /
            // save restore only, never in normal flight — an
            // arrival at the top of the sky must not read as
            // "hitting" the 1,000 m ceiling. Disarm; descending
            // to the rearm altitude in the sky re-arms it.
            skyCeilingPromptArmed = false;
            prevSkyAltitude = -1f;
        }

        private void Start()
        {
            // Safety net for the Awake staleness (see SyncHeading):
            // Start runs after the spawn frame's positioning in the
            // normal flow, so this picks up the real yaw.
            SyncHeading();
            if (Data == null)
            {
                Data = VehicleData.Get(VehicleId.Duster);
            }
            health.SetMaxHealth(Data.MaxHealth);
            // 2026-11-29 exhaust animation: cache the rear-exhaust
            // disc (+ white centre) transforms for the scale pulse.
            // Direct children of the root; the DeLorean and mod
            // vehicles have none — null-safe.
            thrusterTransform = transform.Find("Thruster");
            if (thrusterTransform != null)
            {
                thrusterBaseScale = thrusterTransform.localScale;
            }
            thrusterCoreTransform = transform.Find("ThrusterCore");
            if (thrusterCoreTransform != null)
            {
                thrusterCoreBaseScale = thrusterCoreTransform.localScale;
            }
        }

        /// <summary>
        /// Applies a (possibly upgrade-adjusted) data set. HP is kept at
        /// the same fraction of the new max, so an Armor upgrade does not
        /// silently full-heal and a fresh spawn (fraction 1) stays full.
        /// </summary>
        public void SetData(VehicleData data)
        {
            if (data == null)
            {
                return;
            }
            Data = data;
            if (health != null)
            {
                health.SetMaxHealth(data.MaxHealth);
            }
        }

        public void ApplyDamage(float amount)
        {
            if (health != null)
            {
                health.ApplyDamage(amount);
            }
        }

        public void SetFuel(float value)
        {
            // Build #436 (Jesse): fuel never runs out — the tank is
            // always full, whatever value a caller (load, respawn,
            // an old save's stored fuel) passes in. The parameter
            // stays so every existing call site compiles unchanged;
            // the save format is unchanged too (data.fuel is still
            // written, and already ignored on load).
            Fuel = FuelCapacity;
        }

        public void AddFuel(float amount)
        {
            SetFuel(Fuel + amount);
        }

        /// <summary>Build #391 (Jesse — load saved game): a docked
        /// restore / undock parks the ship. It sits at the dock
        /// point (inside the station bounds for a space dock); any
        /// retained speed, vertical rate or autopilot would fly it
        /// out through the station the moment the hangar closes.
        /// Build #392 (Jesse): undocking is at 50% speed instead of
        /// zero — the fly/dive sliders are set to 50%
        /// (MobileControls.SetUndockSpeedSliders), so on LEAVE the
        /// ship accelerates from parked to half top speed.
        /// Mode (flying/diving/grounded) is untouched — only motion.</summary>
        public void StopForDockedRestore()
        {
            IsStationDeparting = false;
            Speed = 0f;
            Velocity = Vector3.zero;
            airJumpVy = 0f;
            dockStopActive = false;
            if (autopilotActive)
            {
                DisengageAutopilot();
            }
        }

        // 2026-12-19 (Jesse, build #417): the dock stop. Docking
        // used to only brake (garage-open input blocking), so
        // residual speed carried the ship forward past the pad
        // position the hangar was placed on while it decelerated
        // (~45 m from 60 m/s at BrakeDecel). StopAtDockPosition
        // hard-stops every motion source at the dock point and
        // captures it; while the garage is open, Update re-pins
        // the ship to that exact position at the end of the
        // frame, so it always stops there and never goes past
        // it — no residual speed, maneuver/dodge slide, stall
        // descent or ground/air/dive settling can move it.
        // Released by CloseGarage (ReleaseDockStop); the undock
        // rules (parked + 50% sliders) are unchanged.
        private Vector3 dockStopPosition;
        private bool dockStopActive;

        public void StopAtDockPosition()
        {
            dockStopPosition = transform.position;
            dockStopActive = true;
            Speed = 0f;
            Velocity = Vector3.zero;
            airJumpVy = 0f;
            CancelStall();
            if (maneuverTimer > 0f)
            {
                EndManeuver();
            }
            maneuverLateralSpeed = 0f;
            dodgeTimer = 0f;
            barrelRollTimer = 0f;
            barrelRollAngle = 0f;
            if (autopilotActive)
            {
                DisengageAutopilot();
            }
        }

        /// <summary>Build #417: LEAVE releases the dock pin.
        /// Speed stays parked (CloseGarage's StopForDockedRestore
        /// + 50% undock sliders own the departure).</summary>
        public void ReleaseDockStop()
        {
            dockStopActive = false;
        }

        // 2026-12-25 (Jesse): station departure. Leaving any
        // space station exits just outside the station and
        // SHOWS the user's ship leaving: CloseGarage calls
        // BeginStationDeparture with the station centre and
        // the exit point (StationMaterials.
        // StationExitDistanceFor out along the ship's
        // heading); the ship then flies itself out along
        // that line over a few seconds (smoothstep, nose
        // outward, fly mode already forced by CloseGarage)
        // while ChaseCamera frames ship + station from the
        // side. Input is held for the sequence
        // (inputBlocked below), then control returns at the
        // exit point with the usual 50% undock sliders.
        // Travel chosen from the hangar (leave-first DEST /
        // Khador / map) cancels it instead of fighting the
        // trip: autopilot engagement, leaving space, a
        // teleport jump, or the garage re-opening all end
        // the sequence where it stands.
        public bool IsStationDeparting { get; private set; }
        public Vector3 StationDepartureCentre { get; private set; }
        public Vector3 StationDepartureDirection { get; private set; }
        public Vector3 StationDepartureExit { get; private set; }
        // 2026-12-26 (Jesse): ChaseCamera reads the travel
        // progress so its side-tracking shot can start wide
        // enough to show the station, dolly in on the vehicle
        // as it emerges, and hold at the exit before the
        // normal chase view returns.
        public float StationDepartureProgress
        {
            get
            {
                return departureTravelDuration > 0f
                    ? Mathf.Clamp01(departureTime
                        / departureTravelDuration)
                    : 1f;
            }
        }
        private Vector3 departureStart;
        private Vector3 departureExit;
        private Vector3 departureLastPos;
        private float departureTime;
        private float departureTravelDuration;
        private float departureDuration;

        public void BeginStationDeparture(Vector3 stationCentre,
            Vector3 exitPoint)
        {
            departureStart = transform.position;
            departureExit = exitPoint;
            departureLastPos = departureStart;
            StationDepartureCentre = stationCentre;
            StationDepartureExit = exitPoint;
            Vector3 delta = exitPoint - departureStart;
            StationDepartureDirection = delta.sqrMagnitude > 0.01f
                ? delta.normalized : transform.forward;
            departureTravelDuration = Mathf.Clamp(
                delta.magnitude / 28f, 2.2f, 4.5f);
            // Hold the departure camera on the vehicle just
            // outside the station for a beat after it clears
            // the hull; only then does control / the normal
            // chase camera return.
            departureDuration = departureTravelDuration + 0.9f;
            departureTime = 0f;
            IsStationDeparting = true;
            Speed = 0f;
            Velocity = Vector3.zero;
            if (autopilotActive)
            {
                DisengageAutopilot();
            }
        }

        public void CancelStationDeparture()
        {
            IsStationDeparting = false;
        }

        private void AdvanceStationDeparture(float dt)
        {
            if (!IsStationDeparting)
            {
                return;
            }
            if ((GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                || autopilotActive || StrategicAutopilotActive
                || !JumpGateSystem.IsInSpace
                || Vector3.Distance(transform.position,
                    departureLastPos) > 40f)
            {
                IsStationDeparting = false;
                return;
            }
            departureTime += dt;
            float t = Mathf.Clamp01(
                departureTime / departureTravelDuration);
            float s = t * t * (3f - 2f * t);
            Vector3 pos = Vector3.Lerp(
                departureStart, departureExit, s);
            transform.position = pos;
            departureLastPos = pos;
            if (StationDepartureDirection.sqrMagnitude > 0.01f)
            {
                Quaternion facing = Quaternion.LookRotation(
                    StationDepartureDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, facing,
                    Mathf.Clamp01(dt * 2f));
            }
            float speedNow = t >= 1f ? 0f : Vector3.Distance(
                    departureStart, departureExit)
                / departureTravelDuration * (6f * t * (1f - t));
            Speed = speedNow;
            Velocity = StationDepartureDirection * speedNow;
            if (t >= 1f)
            {
                transform.position = departureExit;
                departureLastPos = departureExit;
                Speed = 0f;
                Velocity = Vector3.zero;
            }
            if (departureTime >= departureDuration)
            {
                IsStationDeparting = false;
            }
        }

        /// <summary>v5: FLY toggle (player only). Tap to rise to the hover
        /// altitude, tap again to descend and resume driving. Blocked by
        /// the caller when input is blocked (dialogue / garage / destroyed).
        /// Landing is anywhere — FollowGround resumes on the next frame.
        /// (Build #390: buildings no longer push the player out — the
        /// steering avoidance manoeuvres around them.)</summary>
        public void ToggleFly()
        {
            if (!IsPlayerVehicle)
            {
                return;
            }
            // 2026-12-04 (build #99 — Jesse: fly above the ocean
            // after leaving it): FLY from a dive surfaces the
            // vehicle and switches to flight, instead of doing
            // nothing. A diving player had no way out with the
            // FLY button — the tap even disengaged the autopilot
            // first (see Update) and then returned here, so the
            // button looked dead. The vehicle is lifted just
            // above the water plane in the same frame (WaterY +
            // 0.5, same as FollowDive's surfacing branch) or the
            // dive-entry check at the top of Update (IsInOcean
            // needs y < WaterY) would convert it straight back
            // to a dive. Takeoff assist is armed, so it rises to
            // the 14 m hover like a normal takeoff, and the
            // splash plays like any other surfacing. The mine has
            // no water surface to lift to — diving cannot happen
            // underground (the dive entry is gated on
            // !IsUnderground), so that state is unreachable and
            // keeps the old no-op. Explicit DIVE is untouched:
            // pitching down from flight still enters the water
            // through the dive-entry check.
            if (IsDiving)
            {
                if (MineGateway.IsUnderground)
                {
                    return;
                }
                IsDiving = false;
                IsFlying = true;
                DiveDepth = 0f;
                flyPitch = 0f;
                Vector3 surfacedPos = transform.position;
                surfacedPos.y = OceanBuilder.WaterY + 0.5f;
                transform.position = surfacedPos;
                flyTakeoffAssist = true;
                AudioManager.PlaySplashOut();
                return;
            }
            // 2026-12-03 (build #68 — Jesse: fly in the mines):
            // flying underground is ALLOWED now. The old block
            // here (no flying in the mine — tunnels have roofs)
            // is gone: FollowAir clamps a flying vehicle to the
            // fly band (2 m clear of the floor and the ceiling
            // slab) and the tunnel clamp keeps it out of the rock,
            // so the roof can never be clipped. Landing and
            // takeoff work exactly like the surface.
            // 2026-11-29 jump gate: no landing in space — there is
            // no ground to land on; the only way back is the return
            // gate.
            // 2026-11-30 moon: EXCEPT on the moon's landing plain
            // (flat top, y = 350) — FLY-off there lands and drives
            // on the moon; everywhere else in space the block
            // stands, so the planet and the station pad still have
            // no landing.
            if (IsFlying && JumpGateSystem.IsInSpace
                && !SpaceEnvironment.IsOverMoonLandingPlain(transform.position))
            {
                return;
            }
            IsFlying = !IsFlying;
            // Landing resets the fly state: level, no takeoff assist,
            // altitude readout back to 0 (ground). Takeoff arms the
            // assist, so the vehicle rises to the 14 m hover on its
            // own until the player gives pitch input.
            if (!IsFlying)
            {
                FlyTargetAltitude = 0f;
                flyPitch = 0f;
                flyTakeoffAssist = false;
                // 2026-12-02 (build #31 — Jesse: Oil Rig plunge):
                // landing under a low deck — a vehicle that flew in
                // low over the water (below the 6 m rig deck) and
                // lands has no deck under it in GroundY (the deck
                // only counts at y >= deckY - 0.5), so FollowGround
                // would lerp it down to the -30000 m seabed and the
                // dive hook would throw it into the ocean instead
                // of docking it — one frame after landing at y 3 m
                // the vehicle is already 4.6 km down. A deck just
                // overhead (within 8 m, low over the water — the
                // rig / bridge decks at 6 m; the 200 m sky disc is
                // never a landing snap) catches the landing
                // instead: the vehicle steps up onto it, then
                // FollowGround settles it on the deck and the
                // fly-in auto-dock can fire. Flying into the water
                // to dive never lands here — the dive hook converts
                // it while still flying — and landing in open water
                // (no deck overhead) still dives, as before.
                float deckOverheadY;
                if (OceanBuilder.TryDeckHeight(transform.position.x, transform.position.z, out deckOverheadY)
                    && transform.position.y >= OceanBuilder.WaterY
                    && deckOverheadY <= 10f
                    && deckOverheadY - transform.position.y > 0.5f
                    && deckOverheadY - transform.position.y <= 8f)
                {
                    Vector3 landedPos = transform.position;
                    landedPos.y = deckOverheadY;
                    transform.position = landedPos;
                }
            }
            else
            {
                flyTakeoffAssist = true;
                // 2026-12-02 (build #27 — CD2 stunt loops): taking off
                // ends a loop — FollowAir must not keep reading the
                // loop height as its floor.
                loopActive = false;
                loopIndex = -1;
                // Taking off also ends any air-control state (build #29).
                ClearStuntAir();
            }
        }

        /// <summary>
        /// 2026-12-05 (build #141 — Jesse: stall on FLY-off):
        /// start the stall — called only from the player's FLY
        /// input site in Update, when ToggleFly has just turned
        /// flight off while the vehicle was airborne. Lift is
        /// cut: forward speed bleeds off in the speed block
        /// (target 0 at BrakeDecel) and the vehicle descends in
        /// StallFall. 2026-12-10 (build #328 — Jesse: FLY-off
        /// must not kill): the descent is a controlled
        /// auto-landing, not a plunge — it sinks gently to the
        /// surface and switches to drive mode on touchdown
        /// (StallLand), never exploding. A running maneuver /
        /// barrel roll ends at once (the vehicle is descending,
        /// not performing). The landing toast fires at once and
        /// re-fires while descending; FLY climbs out of it and
        /// DRIVE converts it into the slower DRIVE descent
        /// (build #379 / v371).
        /// </summary>
        private void StartStall()
        {
            StartControlledDescent(false);
        }

        /// <summary>
        /// Build #379 / v371 (Jesse): DRIVE pressed in fly mode —
        /// turn flight off and descend slowly to the ground,
        /// then manual driving (StallLand hands over to
        /// FollowGround; MobileControls' DRIVE sequence owns the
        /// "Drive mode" toast and never engages an autopilot,
        /// dock or takeoff). Returns false without touching
        /// anything when the descent cannot start (not the
        /// player, not flying, diving, or ToggleFly refuses —
        /// space away from the moon landing plain), so the
        /// caller can stand its sequence down instead of waiting
        /// on a landing that will never happen.
        /// </summary>
        public bool BeginDriveDescent()
        {
            if (!IsPlayerVehicle || !IsFlying || IsDiving)
            {
                return false;
            }
            ToggleFly();
            if (IsFlying || IsDiving)
            {
                return false;
            }
            StartControlledDescent(true);
            return true;
        }

        /// <summary>
        /// Build #379 / v371 (Jesse): DRIVE pressed during a
        /// FLY-off descent — convert that descent into the DRIVE
        /// descent in place (same vertical state, the slower
        /// sink profile eases the rate down in StallFall)
        /// instead of cancelling it into FollowGround's plunge
        /// lerp. No-op returning false unless a plain controlled
        /// descent is running.
        /// </summary>
        public bool ConvertStallToDriveDescent()
        {
            if (!stallActive || driveDescentActive || IsFlying || IsDiving)
            {
                return false;
            }
            driveDescentActive = true;
            stallWarnTimer = StallWarnInterval;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "Descending to drive — tap FLY to cancel", StallWarnInterval);
            }
            return true;
        }

        /// <summary>
        /// Build #379 / v371 (Jesse): cancel a DRIVE descent and
        /// resume flying — the second DRIVE tap, and the DRIVE
        /// sequence standing down mid-descent because the
        /// context turned invalid (mine / space away from the
        /// moon plain). Flight resumes through ToggleFly, so the
        /// takeoff assist lifts a low vehicle back to the 14 m
        /// hover and a high one simply keeps flying. A destroyed
        /// vehicle only clears the descent. False when no DRIVE
        /// descent was running.
        /// </summary>
        public bool CancelDriveDescentToFly()
        {
            if (!driveDescentActive)
            {
                return false;
            }
            CancelStall();
            if (!IsFlying && !IsDiving
                && (health == null || !health.Destroyed))
            {
                ToggleFly();
            }
            return true;
        }

        /// <summary>Shared start for both controlled descents:
        /// FLY-off (driveDescent false) and DRIVE (true). Flight
        /// is already off in both cases; only the sink profile,
        /// the toast and the speed bleed-off differ.</summary>
        private void StartControlledDescent(bool driveDescent)
        {
            stallActive = true;
            driveDescentActive = driveDescent;
            stallVy = 0f;
            stallWarnTimer = StallWarnInterval;
            EndManeuver();
            barrelRollTimer = 0f;
            barrelRollAngle = 0f;
            flyPitch = 0f;
            // 2026-12-10 (build #334): the stall levels the nose
            // from the attitude it starts in — but the attitude
            // (pitch, Euler X) may be unwrapped after a vertical
            // loop (e.g. -200°), and easing that to 0 would tumble
            // the vehicle the long way round. Normalise it to the
            // equivalent angle in [-180°, 180°] first, so the
            // StallFall ease to level takes the short path. A
            // no-op for normal flight (|pitch| <= 30°).
            pitch = Mathf.DeltaAngle(0f, pitch);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    driveDescent
                        ? "Descending to drive — tap FLY to cancel"
                        : "Landing — descending to drive",
                    StallWarnInterval);
            }
        }

        /// <summary>
        /// 2026-12-05 (build #141): cancel a stall without
        /// exploding — the save. Called from the FLY input site
        /// (FLY re-engages flight right after) and from
        /// MobileControls.OnDriveTapped (DRIVE runs the #114
        /// controlled landing right after), and from the guards
        /// (garage open, destroyed, flight re-engaged). Only
        /// clears the state — the caller owns the recovery.
        /// </summary>
        public void CancelStall()
        {
            stallActive = false;
            driveDescentActive = false;
            stallVy = 0f;
            stallWarnTimer = 0f;
        }

        /// <summary>
        /// 2026-12-05 (build #141): the descent itself — runs
        /// in Update's dispatch instead of FollowGround while
        /// a stall is active. 2026-12-10 (build #328 — Jesse:
        /// FLY-off must not kill): the descent is a controlled
        /// auto-landing, not the old hill-jump plunge. The sink
        /// rate is height-proportional — clamp(height above the
        /// surface * StallDescentGain, StallDescentMinSink,
        /// StallDescentMaxSink) — so it comes down steadily
        /// from altitude (~16 s from the 400 m ceiling, ~4 s
        /// from the 14 m hover) and arrives gently (~3 m/s).
        /// The nose levels instead of dropping, the wings
        /// level, and the heading holds (steering fades with
        /// the speed, which is bleeding to 0 in the speed
        /// block). The landing surface is GroundY with the
        /// water surface floored in over the ocean (a deck
        /// over the water still counts — GroundY answers it);
        /// the mine floor in the mine (the WaterY floor must
        /// NOT apply there — the floor is at -500, so the
        /// vehicle would otherwise "land" at y = -1, above the
        /// mine ceiling). Reaching the surface lands the
        /// vehicle in drive mode (StallLand) — no damage, no
        /// explosion. Pausing freezes the descent (same scaled
        /// dt as everything else); the garage opening or the
        /// vehicle dying cancels the stall.
        /// </summary>
        private void StallFall(float dt)
        {
            if (health != null && health.Destroyed)
            {
                CancelStall();
                return;
            }
            // Build #379 / v371: a DRIVE descent is exempt from
            // the garage-open cancel — landing is its whole
            // point, and cancelling mid-air would hand the
            // vehicle to FollowGround's plunge lerp. It settles
            // onto the pad while the hangar is open (input is
            // blocked, so it comes straight down); a FLY-off
            // descent keeps the old cancel.
            if (!driveDescentActive
                && GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                CancelStall();
                return;
            }
            Vector3 pos = transform.position;
            float surfaceY = StallSurfaceY(pos);
            float height = pos.y - surfaceY;
            // Build #379 / v371 (Jesse): the DRIVE descent sinks
            // slower than a FLY-off descent and eases into its
            // rate (DriveDescent* constants); the FLY-off profile
            // is unchanged.
            float targetSink = driveDescentActive
                ? Mathf.Clamp(height * DriveDescentGain, DriveDescentMinSink, DriveDescentMaxSink)
                : Mathf.Clamp(height * StallDescentGain, StallDescentMinSink, StallDescentMaxSink);
            float sinkAccel = driveDescentActive ? DriveDescentAccel : StallDescentAccel;
            stallVy = Mathf.MoveTowards(stallVy, -targetSink, sinkAccel * dt);
            pos.y += stallVy * dt;
            pitch = Mathf.MoveTowards(pitch, 0f, FlyPitchSlewRate * dt);
            roll = Mathf.Lerp(roll, 0f, 1f - Mathf.Exp(-4f * dt));
            transform.rotation = Quaternion.Euler(pitch, heading, roll);
            stallWarnTimer -= dt;
            if (stallWarnTimer <= 0f)
            {
                stallWarnTimer = StallWarnInterval;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        driveDescentActive
                            ? "Descending to drive — tap FLY to cancel"
                            : "Landing — descending to drive",
                        StallWarnInterval);
                }
            }
            if (pos.y <= surfaceY)
            {
                pos.y = surfaceY;
                transform.position = pos;
                StallLand();
                return;
            }
            transform.position = pos;
        }

        /// <summary>
        /// 2026-12-10 (build #328 — Jesse: FLY-off must not
        /// kill): the touchdown at the end of a FLY-off
        /// descent — the vehicle lands in drive mode. The
        /// stall ends, the attitude is levelled, and the
        /// vehicle is exactly on the surface; flight is already
        /// off (ToggleFly cleared it), so the Update dispatch
        /// resumes FollowGround on the next frame and the
        /// player is driving. No damage, no explosion — the
        /// player cannot die from a FLY-off landing. Over open
        /// water the surface is the water plane and the vehicle
        /// drives on it (FollowGround holds it at WaterY);
        /// in the Water World the driving branch then converts
        /// it to a dive, which is the safe existing behaviour
        /// there (no land to drive on). In the Void the lava
        /// surface damage still ticks after landing — the
        /// landing itself is safe, but the player must drive
        /// out of the lava as before.
        /// </summary>
        private void StallLand()
        {
            // Build #379 / v371: a DRIVE touchdown stays quiet
            // here — MobileControls' DRIVE sequence shows
            // "Drive mode" on the next poll, and two toasts in
            // two frames would just overwrite each other.
            bool driveDescent = driveDescentActive;
            stallActive = false;
            driveDescentActive = false;
            stallVy = 0f;
            stallWarnTimer = 0f;
            pitch = 0f;
            roll = 0f;
            transform.rotation = Quaternion.Euler(pitch, heading, roll);
            if (!driveDescent && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Landed — driving", 2f);
            }
        }

        /// <summary>
        /// 2026-12-05 (build #141): the surface a stalling
        /// vehicle falls onto — GroundY (terrain / deck / stunt
        /// / moon plain / mine floor), floored at the water
        /// surface over the ocean (the seabed is not the
        /// surface — the water is). The mine is excluded from
        // the water floor: its floor is at -500, below WaterY,
        // so the floor would read as y = -1, above the mine
        // ceiling.
        /// </summary>
        private float StallSurfaceY(Vector3 pos)
        {
            float surfaceY = GroundY(pos.x, pos.z, pos.y);
            // 2026-12-05 (build #162 — Jesse: fly below the lava
            // in the Void): the water/lava floor only applies
            // while the vehicle is still above the surface. A
            // vehicle already below it — a flyer under the Void
            // lava who turns FLY off — must fall to the real
            // surface under it (the seabed), not "impact" the
            // surface above it on the first frame: without this,
            // FLY-off under the lava would explode instantly
            // with no chance to tap FLY or DRIVE. In Terran a
            // flying vehicle can never be below the surface (the
            // dive-entry check converts it on the frame it
            // crosses), so this is a no-op there — the floor
            // still catches every stall that starts above the
            // water.
            // 2026-12-06 (build #186 — Martian Prime): no WaterY
            // surface on Mars — a flyer over a Mars valley must
            // never get floored at the (absent) water plane.
            if (!MineGateway.IsUnderground
                && OceanBuilder.IsOutsideLandRect(pos)
                && surfaceY < OceanBuilder.WaterY
                && pos.y >= OceanBuilder.WaterY
                && WorldData.WorldForX(pos.x) != WorldId.Mars
                && WorldData.WorldForX(pos.x) != WorldId.Arrakis)
            {
                surfaceY = OceanBuilder.WaterY;
            }
            return surfaceY;
        }

        // 2026-12-10 (build #328 — Jesse: FLY-off must not
        // kill): StallImpact (the #141 FLY-off crash — lethal
        // hull damage on touchdown) is REMOVED. A FLY-off
        // descent now ends in StallLand (drive mode, no
        // damage). Other crash/death mechanics are untouched
        // — collision damage, lava, and weapon kills still
        // work exactly as before.

        /// <summary>True while a barrel roll is running.</summary>
        public bool IsBarrelRolling
        {
            get { return barrelRollTimer > 0f; }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): Kahdor jump — surface a diving
        /// vehicle into flight WITHOUT needing ascent input or
        /// an autopilot leg. The surfacing switch only: dive off,
        /// fly on, depth zeroed, pitch levelled, takeoff assist
        /// armed (the 14 m hover, same as ToggleFly's takeoff).
        /// Needed because FollowDive clamps y to [floorY, WaterY
        /// − 0.5] every frame — a diving vehicle teleported to
        /// the sky station / space / mine would be yanked back
        /// down to y = −1.5 on the next frame. The caller runs
        /// this in the same frame as the teleport (coroutine code
        /// between yields — no Update runs in between). No-op
        /// unless diving; never touches the garage / autopilot.
        /// </summary>
        public void ExitDiveToFly()
        {
            if (!IsDiving)
            {
                return;
            }
            IsDiving = false;
            IsFlying = true;
            DiveDepth = 0f;
            flyPitch = 0f;
            manualDiveFlight = false;
            diveOrientationValid = false;
            flyTakeoffAssist = true;
        }

        /// <summary>
        /// 2026-12-03 (build #68 — Jesse: fly in the mines): restore
        /// a save made while flying underground. Sets the fly state
        /// WITHOUT the takeoff assist — the vehicle keeps its saved
        /// altitude (clamped to the fly band by the caller), instead
        /// of rising to the 14 m hover like a fresh ToggleFly takeoff
        /// (which would push it against the ceiling). Same shape as
        /// ExitDiveToFly: a direct state set, no teleport, no
        /// autopilot touch. Only the mine save restore calls it.
        /// No-op unless the player is grounded (a fresh spawn is)
        /// and not diving.
        /// </summary>
        public void RestoreFlying()
        {
            if (!IsPlayerVehicle || IsDiving)
            {
                return;
            }
            IsFlying = true;
            flyTakeoffAssist = false;
            flyPitch = 0f;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): barrel roll — one full 360° roll
        /// around the forward axis over BarrelRollDuration
        /// (1.25 s). Player-only, flying only (driving and diving
        /// excluded; space flight counts as flying — IsFlying is
        /// true there too). The flight path never changes: the
        /// angle is added to the bank roll in FollowAir, so the
        /// vehicle keeps its heading, pitch and speed straight
        /// through the roll and hands back to normal banking at
        /// the end (360° is exactly level, so the reset is
        /// seamless). Taps during a roll are ignored — no queuing,
        /// no spam. False when it refuses (not flying, already
        /// rolling); the ROLL button is hidden unless flying, so
        /// a refusal is only reachable from the editor key.
        /// </summary>
        public bool TryStartBarrelRoll()
        {
            if (!IsPlayerVehicle || !IsFlying || IsDiving || barrelRollTimer > 0f)
            {
                return false;
            }
            barrelRollTimer = BarrelRollDuration;
            barrelRollAngle = 0f;
            // 2026-12-04 (build #98, Jesse): air-stunt whoosh.
            AudioManager.PlayStuntSound(true);
            return true;
        }

        /// <summary>True while any of the 32 maneuvers runs
        /// (the barrel roll has its own timer — see
        /// IsAnyManeuverRunning).</summary>
        public bool IsSpecialManeuverRunning
        {
            get { return maneuverTimer > 0f; }
        }

        /// <summary>True while any maneuver runs, barrel roll
        /// included — the radial mains' disabled-while-running
        /// check. The barrel roll is not a SpecialManeuver (it
        /// keeps its own timer), so it is OR-ed in here.</summary>
        public bool IsAnyManeuverRunning
        {
            get { return maneuverTimer > 0f || barrelRollTimer > 0f; }
        }

        /// <summary>
        /// 2026-12-07 (build #224 — Jesse: Khador portal circling):
        /// cancel a running stunt maneuver from outside (the Khador
        /// jump). A maneuver zeroes the steering and owns flyPitch
        /// while it runs (AdvanceManeuver), and a speed override
        /// beats the hold brake — so a jump that starts mid-maneuver
        /// can never steer into its portal: the ship loops/spins
        /// around the ring until the 8 s timeout. The jump owns the
        /// ship (like it already owns the autopilot, the STOP latch
        /// and a dive), so it cancels the maneuver at jump start and
        /// again every frame of the hold/flight. Safe no-op when
        /// nothing runs. The barrel roll is visual-only (it never
        /// touches steering) and is left alone.
        /// </summary>
        public void CancelManeuver()
        {
            if (maneuverTimer > 0f)
            {
                EndManeuver();
            }
        }

        /// <summary>True while an AIR or SPACE maneuver runs —
        /// the chase camera's roll-with-the-ship blend
        /// (ChaseCamera). Ground maneuvers never move the camera
        /// (air / space only). Space spins roll the camera the
        /// same way air rolls do (build #134).</summary>
        public bool IsAirManeuverRunning
        {
            get { return maneuverTimer > 0f && (IsAirManeuver(maneuverKind) || IsSpaceManeuver(maneuverKind)); }
        }

        /// <summary>2026-12-10 (build #334 — Jesse: full vertical
        /// flight): true while the player is flying pitched steeply
        /// — more than 45° from level, either way — so the chase
        /// camera follows the ship's orientation through a manual
        /// vertical loop the same way it does through an air
        /// maneuver (ChaseCamera maneuverCamBlend). DeltaAngle
        /// reads the unwrapped flyPitch against the nearest level.
        /// </summary>
        /// <summary>Build #384: flat heading forward (yaw only),
        /// immune to flyPitch — the chase camera anchors to this
        /// in manual flight so a pitch loop cannot flip the
        /// camera to the ship's front on the inverted segment.</summary>
        public Vector3 HeadingForward
        {
            get
            {
                float yawRad = heading * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            }
        }

        public bool IsSteepPitchFlying
        {
            get { return IsFlying && Mathf.Abs(Mathf.DeltaAngle(0f, flyPitch)) > 45f; }
        }

        // Build #385 (Jesse): true while a pitch LOOP is
        // running — PITCH UP/DOWN buttons in the sky, or
        // stick pitch in space (build #387: stick pitch at the
        // yaw rate, translating along the nose; pair is ALT
        // UP/DOWN).
        // Latched until the nose returns near level, so the
        // chase camera keeps the scenery rolling around the
        // upright ship through the loop and the auto-level
        // ease back. Sky stick (±30° target) never sets it.
        public bool IsPitchLooping { get; private set; }

        /// <summary>Build #390 (382): true while the player is
        /// manually flying in space (GoF2 orientation mode). The
        /// chase camera locks behind the ship frame whenever
        /// this is true — not only while pitch input is held —
        /// so the ship stays upright in frame and the scenery
        /// pitches/rolls around it, exactly as the GoF2
        /// reference. Autopilot / maneuver / sky / ground are
        /// false (their existing camera behaviour is kept).</summary>
        public bool IsManualSpaceFlight
        {
            get { return manualSpaceFlight; }
        }

        /// <summary>Build #392: true while the player manually
        /// controls underwater attitude (full 360 pitch/yaw,
        /// release holds). Camera locks behind the ship frame
        /// exactly as manual space; autopilot / maneuvers /
        /// NPCs are false and keep existing behaviour.</summary>
        public bool IsManualDiveFlight
        {
            get { return manualDiveFlight; }
        }

        /// <summary>Manual space OR manual dive: full-attitude
        /// ship-frame control (camera anchor).</summary>
        public bool IsManualAttitudeFlight
        {
            get { return manualSpaceFlight || manualDiveFlight; }
        }

        /// <summary>Build #390: ship nose direction in manual
        /// space (velocity direction); transform.forward
        /// otherwise.</summary>
        public Vector3 NoseForward
        {
            get
            {
                if (manualSpaceFlight && spaceOrientationValid)
                {
                    return spaceOrientation * Vector3.forward;
                }
                if (manualDiveFlight && diveOrientationValid)
                {
                    return diveOrientation * Vector3.forward;
                }
                return transform.forward;
            }
        }

        /// <summary>Build #392 (Jesse: space tilt not working):
        /// camera-frame up — the clean GoF2/dive attitude plus
        /// barrel/maneuver/dodge roll, WITHOUT the visual lean
        /// (spaceVisualBank/PitchLean). ChaseCamera must frame
        /// from this, not transform.up: transform.up includes
        /// the lean, so the camera rolled/pitched with the ship
        /// and cancelled the tilt on screen (sky bank shows
        /// only because the sky camera stays level). Lean stays
        /// visual-only on the model, exactly like sky banking;
        /// attitude/velocity/camera lock are untouched.
        /// transform.up outside manual attitude flight.</summary>
        public Vector3 CameraFrameUp
        {
            get
            {
                if (manualSpaceFlight && spaceOrientationValid)
                {
                    return spaceOrientation
                        * Quaternion.Euler(0f, 0f, barrelRollAngle
                            + maneuverRollAngle + dodgeRoll)
                        * Vector3.up;
                }
                if (manualDiveFlight && diveOrientationValid)
                {
                    return diveOrientation
                        * Quaternion.Euler(0f, 0f, dodgeRoll)
                        * Vector3.up;
                }
                return transform.up;
            }
        }

        /// <summary>Build #390: ship up in manual space (camera
        /// up / offset axis); transform.up otherwise.</summary>
        public Vector3 ShipUp
        {
            get
            {
                if (manualSpaceFlight && spaceOrientationValid)
                {
                    return spaceOrientation * Vector3.up;
                }
                if (manualDiveFlight && diveOrientationValid)
                {
                    return diveOrientation * Vector3.up;
                }
                return transform.up;
            }
        }

        /// <summary>
        /// 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
        /// radials): start one of the 40 maneuvers. Guards (same
        /// shape as TryStartBarrelRoll): player vehicle only, no
        /// maneuver already running (barrel roll included), air
        /// kinds need flying + not diving, ground kinds need
        /// driving (not flying, not diving, not mid hill-jump, not
        /// loop-locked), space kinds need flying + not diving +
        /// orbit — except DiveToOrbit, which needs flying + the
        /// atmosphere (build #134; see ManeuverModeGateOk, the
        /// one gate both TryStartManeuver and the radial UI use).
        /// Barrel delegates to TryStartBarrelRoll —
        /// the radial's BARREL option is the old ROLL button's
        /// behaviour, byte-identical. A maneuver is a deliberate
        /// move input: it clears the STOP latch (same as a stick
        /// move) so the maneuver's speed override is not fought by
        /// a latched stop. The autopilot is NOT disengaged — its
        /// steer is zeroed while the maneuver runs (AdvanceManeuver)
        /// and it resumes when the maneuver ends. False when it
        /// refuses (wrong mode, already running).
        /// </summary>
        public bool TryStartManeuver(SpecialManeuver kind)
        {
            if (kind == SpecialManeuver.None)
            {
                return false;
            }
            if (kind == SpecialManeuver.Barrel)
            {
                return TryStartBarrelRoll();
            }
            if (!IsPlayerVehicle || maneuverTimer > 0f || barrelRollTimer > 0f)
            {
                return false;
            }
            if (!ManeuverModeGateOk(kind))
            {
                return false;
            }
            stopLatched = false;
            MobileControls.ClearStopLatch();
            maneuverKind = kind;
            maneuverDuration = ManeuverDuration(kind);
            maneuverTimer = maneuverDuration;
            maneuverStartHeading = heading;
            maneuverStartSpeed = Speed;
            maneuverRollAngle = 0f;
            maneuverPitchAngle = 0f;
            maneuverLateralSpeed = 0f;
            maneuverHasSpeedOverride = false;
            maneuverSpeedOverride = 0f;
            wallOfDeathLoopEntered = false;
            wallOfDeathHasTarget = false;
            breachSurfaced = false;
            maneuverStartedDiving = IsDiving;
            if (kind == SpecialManeuver.FirewallRuns)
            {
                SpawnFirewallEffect();
            }
            if (kind == SpecialManeuver.WallOfDeath)
            {
                // In the stunt area the run steers for the nearest
                // loop and lasts until the loop is driven (20 s
                // timeout); anywhere else — or with no loop built —
                // it is the 6 s banked circle instead.
                AcquireWallOfDeathTarget();
                maneuverDuration = wallOfDeathHasTarget ? 20f : 6f;
                maneuverTimer = maneuverDuration;
            }
            if (kind == SpecialManeuver.GravitySlingshot)
            {
                CaptureSlingshotStart();
            }
            // 2026-12-04 (build #98, Jesse): stunt-radial sound —
            // air whoosh for air maneuvers, tire screech for ground
            // ones (the A/B split is a UI grouping, not a sound).
            // 2026-12-05 (build #134): space maneuvers take the
            // air whoosh too — they are flight, not driving.
            // 2026-12-05 (build #133): water maneuvers take the
            // splash (PlayWaterStuntSound) — except the three that
            // end in a water entry (plunge, nose dive, breach):
            // the dive-entry splash the game already plays IS
            // their sound, so the tap stays quiet apart from the
            // radial click (and the breach gets the surfacing
            // splash mid-run too).
            if (IsWaterManeuver(kind))
            {
                // 2026-12-08 (build #276): the plunge / nose dive
                // rely on the dive-entry splash for their sound —
                // but a dive started underwater has no entry, so
                // it plays the water-stunt splash instead, or the
                // tap would be silent and look dead. The breach
                // keeps its old silence (its mid-run surfacing
                // splash is its sound).
                bool entrySplashCoversSound = (kind == SpecialManeuver.Plunge
                    || kind == SpecialManeuver.NoseDive) && !IsDiving;
                if (kind != SpecialManeuver.Breach && !entrySplashCoversSound)
                {
                    AudioManager.PlayWaterStuntSound();
                }
            }
            else
            {
                AudioManager.PlayStuntSound(IsAirManeuver(kind) || IsSpaceManeuver(kind));
            }
            return true;
        }

        /// <summary>
        /// 2026-12-03 (build #82): how long each maneuver runs.
        /// The numbers are the maneuver's own definition (see
        /// AdvanceManeuver for the profile each duration carries):
        /// Aileron is the quick axial roll (0.9 s — faster than the
        /// 1.25 s barrel roll, the honest distinction between the
        /// two); Snap Roll is twice that rate again (0.45 s — the
        /// "rapid, high-G" snap); Ruade is the slow rolling turn
        /// (2.0 s); Corkscrew the helix (2.5 s); Loop the full
        /// vertical circle (4.0 s); Cuban Eight two 5/8 loops plus
        /// the half-roll (6.0 s). Wall of Death's 6 s is the
        /// fallback circle — a loop-targeted run overrides it to
        /// 20 s in TryStartManeuver. 2026-12-05 (build #134): the
        /// space durations are the maneuver's own definition too —
        /// Slingshot 4.0 s (the swing), Flip-and-Burn 3.0 s (1 s
        /// flip + 2 s burn), Aerobrake 4.0 s (dip, hold, skip),
        /// Dive-to-Orbit 5.0 s (the climb + gate-seek), Zero-G
        /// Barrel 2.0 s (the floaty roll), Snap Turn 0.8 s (the
        /// whip), Boost-Drift 2.5 s (the slide). 2026-12-05
        /// (build #158): Space U-Turn 3.0 s (the smooth,
        /// controlled 180° reversal at held speed). 2026-12-05
        /// (build #133): the water durations are the maneuver's
        /// own definition too — Hydroplane 3.0 s (the skim),
        /// Plunge 4.0 s (the steep dive — it ends at the splash,
        /// so 4.0 s is the timeout), Nose Dive 2.0 s (the bury),
        /// Bottom-Drive 4.0 s (the seabed run), Breach 5.0 s
        /// (1 s dive + 2 s climb + 2 s airborne), Ballast Blow
        /// 4.0 s (the ascent — it ends on surfacing, so 4.0 s is
        /// the timeout). Public (build #103): stunt NPCs run the
        /// same air maneuvers over the stunt area, reusing these
        /// durations (NpcAI).
        /// </summary>
        public static float ManeuverDuration(SpecialManeuver kind)
        {
            switch (kind)
            {
                case SpecialManeuver.Barrel: return 1.25f;
                case SpecialManeuver.Aileron: return 0.9f;
                case SpecialManeuver.Ruade: return 2.0f;
                case SpecialManeuver.Corkscrew: return 2.5f;
                case SpecialManeuver.SnapRoll: return 0.45f;
                case SpecialManeuver.KnifeEdge: return 3.0f;
                case SpecialManeuver.Spin: return 3.0f;
                case SpecialManeuver.Lomcevak: return 2.0f;
                case SpecialManeuver.Loop: return 4.0f;
                case SpecialManeuver.CubanEight: return 6.0f;
                case SpecialManeuver.Hammerhead: return 3.5f;
                case SpecialManeuver.Immelmann: return 3.0f;
                case SpecialManeuver.SplitS: return 3.0f;
                case SpecialManeuver.FallingLeaf: return 4.0f;
                case SpecialManeuver.Tailslide: return 3.0f;
                case SpecialManeuver.UTurn: return 2.0f;
                case SpecialManeuver.Drifting: return 3.0f;
                case SpecialManeuver.Donuts: return 4.0f;
                case SpecialManeuver.JTurn: return 2.5f;
                case SpecialManeuver.RockfordTurn: return 1.5f;
                case SpecialManeuver.BootlegTurn: return 1.2f;
                case SpecialManeuver.TwoWheelSkiing: return 3.0f;
                case SpecialManeuver.Wheelies: return 2.0f;
                case SpecialManeuver.FirewallRuns: return 2.5f;
                case SpecialManeuver.WallOfDeath: return 6.0f;
                case SpecialManeuver.ControlledRollovers: return 1.2f;
                case SpecialManeuver.GravitySlingshot: return 4.0f;
                case SpecialManeuver.RetrogradeFlipBurn: return 3.0f;
                case SpecialManeuver.Aerobrake: return 4.0f;
                case SpecialManeuver.DiveToOrbit: return 5.0f;
                case SpecialManeuver.ZeroGBarrelRoll: return 2.0f;
                case SpecialManeuver.SnapTurn: return 0.8f;
                case SpecialManeuver.BoostDrift: return 2.5f;
                case SpecialManeuver.SpaceUTurn: return 3.0f;
                case SpecialManeuver.Hydroplane: return 3.0f;
                case SpecialManeuver.Plunge: return 4.0f;
                case SpecialManeuver.NoseDive: return 2.0f;
                case SpecialManeuver.BottomDrive: return 4.0f;
                case SpecialManeuver.Breach: return 5.0f;
                case SpecialManeuver.BallastBlow: return 4.0f;
                default: return 0f;
            }
        }

        /// <summary>
        /// 2026-12-05 (build #134 — Jesse: space stunts): the
        /// space kinds are the 8 in the SPACE STUNT A / B radials
        /// (build #158 adds the U-turn to B).
        /// They are a third family, not air kinds: air kinds run
        /// anywhere the vehicle flies, space kinds need orbit
        /// (JumpGateSystem.IsInSpace) — except DiveToOrbit, which
        /// needs the atmosphere (it ends by flying through the
        /// ground gate INTO space). Both worlds share the code:
        /// every lookup here (NearestMoonCentre, the ground gate,
        /// the space flag) is world-routed by construction.
        /// </summary>
        private static bool IsSpaceManeuver(SpecialManeuver kind)
        {
            switch (kind)
            {
                case SpecialManeuver.GravitySlingshot:
                case SpecialManeuver.RetrogradeFlipBurn:
                case SpecialManeuver.Aerobrake:
                case SpecialManeuver.DiveToOrbit:
                case SpecialManeuver.ZeroGBarrelRoll:
                case SpecialManeuver.SnapTurn:
                case SpecialManeuver.BoostDrift:
                case SpecialManeuver.SpaceUTurn:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 2026-12-05 (build #133 — Jesse: water stunts): the
        /// water kinds are the 6 in the WATER STUNT A / B radials.
        /// They are a fourth family, not air kinds: air kinds run
        /// anywhere the vehicle flies, water kinds need the water
        /// — each in its own state (see WaterManeuverGateOk).
        /// Both worlds share the code: every lookup here (the
        /// land rect, the water surface, the seabed, the dive
        /// floor) is world-routed by construction.
        /// </summary>
        private static bool IsWaterManeuver(SpecialManeuver kind)
        {
            switch (kind)
            {
                case SpecialManeuver.Hydroplane:
                case SpecialManeuver.Plunge:
                case SpecialManeuver.NoseDive:
                case SpecialManeuver.BottomDrive:
                case SpecialManeuver.Breach:
                case SpecialManeuver.BallastBlow:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True for the one space kind that runs in the
        /// atmosphere instead of orbit: the dive-to-orbit jump
        /// climbs out of the air and into the ground gate.</summary>
        private static bool ManeuverNeedsAtmosphere(SpecialManeuver kind)
        {
            return kind == SpecialManeuver.DiveToOrbit;
        }

        /// <summary>
        /// 2026-12-05 (build #134): the mode gate for one
        /// maneuver kind — the single gate TryStartManeuver
        /// enforces and the radial UI greys options by (see
        /// IsManeuverAvailable). Air kinds need flying + not
        /// diving; ground kinds need driving (not flying, not
        /// diving, not mid hill-jump, not loop-locked); space
        /// kinds need flying + not diving + orbit, except
        /// DiveToOrbit, which needs flying + the atmosphere.
        /// Water kinds need their own water state each — see
        /// WaterManeuverGateOk. Running-state guards live in
        /// TryStartManeuver, not here — a maneuver that is
        /// already running still passes this gate, so the UI can
        /// grey by mode alone.
        /// </summary>
        private bool ManeuverModeGateOk(SpecialManeuver kind)
        {
            if (IsWaterManeuver(kind))
            {
                return WaterManeuverGateOk(kind);
            }
            if (IsSpaceManeuver(kind))
            {
                if (!IsFlying || IsDiving)
                {
                    return false;
                }
                return ManeuverNeedsAtmosphere(kind)
                    ? !JumpGateSystem.IsInSpace
                    : JumpGateSystem.IsInSpace;
            }
            if (IsAirManeuver(kind))
            {
                return IsFlying && !IsDiving;
            }
            return !IsFlying && !IsDiving && !airJumping && !loopActive;
        }

        /// <summary>
        /// 2026-12-05 (build #133 — Jesse: water stunts): the
        /// water-state gate, one per stunt — the state Jesse's
        /// list implies, enforced at the tap (TryStartManeuver
        /// is still the authority; AdvanceManeuver ends a run
        /// whose state goes away, and the breach's run gate
        /// allows its designed dive → fly → dive crossing).
        /// Hydroplane: driving ON the surface, at speed — the
        /// vehicle planes instead of submerging. Plunge: flying
        /// (the powered steep dive; the dive-entry conversion
        /// ends it at the splash — driving off a dock / cliff
        /// already plunges through the existing dive entry).
        /// Nose dive: flying low over the water (the bow buries
        /// on entry). Bottom-drive: diving, at the seabed.
        /// Breach: diving with room to dive then climb (5 m).
        /// Ballast blow: diving deep (10 m — a blow from the
        /// shallows is just surfacing). Land-only vehicles are
        /// never offered these: every gate needs the water, and
        /// the dive gates need dive mode, which a vehicle only
        /// enters by going in the water.
        /// 2026-12-08 (build #276 — Jesse: only a couple of the
        /// water stunts work): the four that could not start
        /// while diving now can — the plunge and the nose dive
        /// run as steep dives underwater, the hydroplane rises
        /// to the surface, the bottom-drive descends to the
        /// seabed first and then drives along it. The flying /
        /// surface starts are unchanged, and the breach /
        /// ballast blow are untouched.
        /// </summary>
        private bool WaterManeuverGateOk(SpecialManeuver kind)
        {
            // 2026-12-06 (build #183 — Jesse: the Void sea is
            // lava, not water): no water maneuver may start in
            // the Void world — there is no water to hydroplane
            // on, plunge into or nose-dive into. The dive kinds
            // (BottomDrive / Breach / BallastBlow) are unreachable
            // there anyway (a dive can never start in Void, build
            // #146), but the gate is uniform so a stale radial
            // can never fire one either. This is the one gate
            // TryStartManeuver enforces and the radial UI greys
            // by, so gating here closes both the offer and the
            // execution — and the water-stunt splash with them
            // (it only fires when a water maneuver starts).
            // 2026-12-06 (build #186 — Martian Prime): no water
            // maneuvers on Mars either — there is no water to
            // hydroplane on, plunge into or nose-dive into.
            if (GameManager.CurrentWorld == WorldId.Void
                || GameManager.CurrentWorld == WorldId.Mars)
            {
                return false;
            }
            switch (kind)
            {
                case SpecialManeuver.Hydroplane:
                    // 2026-12-08 (build #276): a diving start is
                    // allowed too — the run rises to the surface
                    // and skims (see AdvanceManeuver). The surface
                    // start is unchanged: driving on the water at
                    // speed. Flying can never hydroplane.
                    return !IsFlying && !airJumping && !loopActive
                        && ((IsOnWaterSurface() && Speed >= 15f) || IsDiving);
                case SpecialManeuver.Plunge:
                    // 2026-12-08 (build #276): a steep powered
                    // dive is a plunge whether it starts in the
                    // air or already underwater.
                    return IsFlying || IsDiving;
                case SpecialManeuver.NoseDive:
                    // 2026-12-08 (build #276): same as Plunge —
                    // the bow-down dive runs from the air (low
                    // over the ocean, as before) or from a dive.
                    return IsDiving
                        || (IsFlying
                            && OceanBuilder.IsOutsideLandRect(transform.position)
                            && transform.position.y <= OceanBuilder.WaterY + 40f);
                case SpecialManeuver.BottomDrive:
                    // 2026-12-08 (build #276): any dive, not only
                    // at the seabed — the run descends to the
                    // floor first, then drives along it (see
                    // AdvanceManeuver). The old at-the-floor-only
                    // gate is what made the button dead at normal
                    // diving depths.
                    return IsDiving;
                case SpecialManeuver.Breach:
                    return IsDiving && DiveDepth >= 5f;
                case SpecialManeuver.BallastBlow:
                    return IsDiving && DiveDepth >= 10f;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 2026-12-05 (build #133): driving on the water
        /// surface — outside the land rect (the ocean, on any
        /// side) with the seabed below the surface, so
        /// FollowGround's water-surface rule (groundY = WaterY)
        /// is what the vehicle stands on. Not in space (no
        /// water up there) and not in the mine (the same mine
        /// gate as the dive-entry branch — the southern tunnels
        /// satisfy the 2D ocean test with no water in them).
        /// Public since build #135: the shared stunt pair reads
        /// it to decide when driving on the water surface.
        /// </summary>
        public bool IsOnWaterSurface()
        {
            // 2026-12-06 (build #183 — Jesse: the Void sea is
            // lava, not water): the lava surface is not a water
            // surface — driving on it never reads as water (the
            // shared stunt pair and the Hydroplane gate both read
            // this helper). Position-routed, like the land-rect
            // test below it.
            // 2026-12-06 (build #186 — Martian Prime): Mars has
            // no water surface at all — driving over a Mars valley
            // or the outer skirt never reads as water either.
            if (WorldData.WorldForX(transform.position.x) == WorldId.Void
                || WorldData.WorldForX(transform.position.x) == WorldId.Mars)
            {
                return false;
            }
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return false;
            }
            if (!OceanBuilder.IsOutsideLandRect(transform.position))
            {
                return false;
            }
            float seabed = TerrainGenerator.SampleHeight(
                transform.position.x, transform.position.z);
            return seabed < OceanBuilder.WaterY;
        }

        /// <summary>Public (build #134): can this maneuver be
        /// picked right now, mode-wise? The radial UI greys out
        /// options that fail (a space stunt while still in the
        /// atmosphere, the dive-to-orbit jump while already in
        /// orbit). TryStartManeuver is still the authority — it
        /// re-checks the gate and the running guards.</summary>
        public bool IsManeuverAvailable(SpecialManeuver kind)
        {
            return kind != SpecialManeuver.None && ManeuverModeGateOk(kind);
        }

        /// <summary>
        /// 2026-12-05 (build #134): capture the slingshot's
        /// start state — the bend and the boost, both scaled by
        /// moon proximity at the tap. The bend is up to 60°,
        /// signed toward the nearest moon (Terran or Vossk by
        /// NearestMoonCentre); the boost is up to +60% speed.
        /// Full at the moon's surface (dist = MoonRadius), zero
        /// 3000 m out — far from any moon the run is a gentle
        /// arc, because the moon's pull is real but weak at
        /// distance. A dead-ahead moon bends right (sign +1).
        /// </summary>
        private void CaptureSlingshotStart()
        {
            Vector3 moon = SpaceEnvironment.NearestMoonCentre(transform.position.x, transform.position.z);
            Vector3 toMoon = moon - transform.position;
            float dist = toMoon.magnitude;
            float proximity = Mathf.Clamp01(1f - (dist - SpaceEnvironment.MoonRadius) / 3000f);
            float moonBearing = Mathf.Atan2(toMoon.x, toMoon.z) * Mathf.Rad2Deg;
            float toward = Mathf.DeltaAngle(maneuverStartHeading, moonBearing);
            float sign = Mathf.Sign(toward);
            maneuverSlingshotBend = 60f * proximity * (sign == 0f ? 1f : sign);
            maneuverSlingshotBoost = 0.6f * proximity;
        }

        /// <summary>
        /// 2026-12-03 (build #82): air vs ground kinds. Air kinds
        /// are the 16 in the AIR ROLL A / B radials (fly-only);
        /// ground kinds are the 10 in the GROUND ROLL A / B radials
        /// (drive-only). Barrel counts as air (it is the fly-only
        /// barrel roll, even though it runs on its own timer).
        /// </summary>
        private static bool IsAirManeuver(SpecialManeuver kind)
        {
            switch (kind)
            {
                case SpecialManeuver.Barrel:
                case SpecialManeuver.Aileron:
                case SpecialManeuver.Ruade:
                case SpecialManeuver.Corkscrew:
                case SpecialManeuver.SnapRoll:
                case SpecialManeuver.KnifeEdge:
                case SpecialManeuver.Spin:
                case SpecialManeuver.Lomcevak:
                case SpecialManeuver.Loop:
                case SpecialManeuver.CubanEight:
                case SpecialManeuver.Hammerhead:
                case SpecialManeuver.Immelmann:
                case SpecialManeuver.SplitS:
                case SpecialManeuver.FallingLeaf:
                case SpecialManeuver.Tailslide:
                case SpecialManeuver.UTurn:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 2026-12-03 (build #82): advance the running maneuver
        /// one frame. Called from Update right after input /
        /// autopilot and before the pitch / speed / heading blocks,
        /// so the maneuver's outputs are what those blocks see.
        /// The maneuver zeroes the steering (player stick and
        /// autopilot alike — the autopilot stays engaged and
        /// resumes when the maneuver ends) and owns flyPitch (the
        /// pitch block is gated off while a maneuver runs).
        /// Mode guards: a maneuver ends at once if the mode that
        /// owns it goes away (landed mid-loop, crested a hill
        /// mid-donut, dived, destroyed) — the end path restores
        /// flyPitch / roll and destroys the firewall effect, so no
        /// state ever sticks. Wall of Death is the one exception
        /// to the loop-lock guard: the loop lock IS its goal, so a
        /// loop entry does not end it — the run ends when the loop
        /// completes instead. Outputs are computed from the
        /// progress p = 1 - timer/duration (0..1) or the elapsed
        /// seconds t, per kind — see the case comments for each
        /// maneuver's flight / driving profile.
        /// </summary>
        private void AdvanceManeuver(float dt, ref float steer)
        {
            if (!IsPlayerVehicle || maneuverTimer <= 0f)
            {
                return;
            }
            bool air = IsAirManeuver(maneuverKind);
            bool space = IsSpaceManeuver(maneuverKind);
            bool water = IsWaterManeuver(maneuverKind);
            bool modeOk;
            if (water)
            {
                // A water maneuver ends at once if its water
                // state goes away — the hydroplane leaves the
                // water (it sinks on the next frame, like
                // stopping planing), the plunge / nose dive
                // splash in (the dive entry IS the finish),
                // the bottom-drive surfaces or drives up a
                // beach, the ballast blow surfaces. The breach
                // is the exception: it is DESIGNED to cross
                // dive → fly → dive, so its run gate allows
                // either mode and ends only on the re-entry
                // after it has surfaced (breachSurfaced).
                if (maneuverKind == SpecialManeuver.Breach)
                {
                    modeOk = (IsDiving || IsFlying)
                        && !(IsDiving && breachSurfaced);
                }
                else if (maneuverKind == SpecialManeuver.Hydroplane)
                {
                    // 2026-12-08 (build #276): a hydroplane
                    // started underwater runs until it surfaces
                    // (the surfacing branch flips it to flying,
                    // which ends the run — the rise IS the
                    // maneuver); one started on the surface keeps
                    // its old end (leaves the surface, it sinks
                    // and the run ends).
                    modeOk = maneuverStartedDiving
                        ? (IsDiving && !IsFlying && !airJumping && !loopActive)
                        : (!IsFlying && !IsDiving && !airJumping && !loopActive
                            && IsOnWaterSurface());
                }
                else if (maneuverKind == SpecialManeuver.Plunge
                    || maneuverKind == SpecialManeuver.NoseDive)
                {
                    // 2026-12-08 (build #276): a plunge / nose
                    // dive started underwater keeps diving until
                    // its timer runs out; one started in the air
                    // still ends at the splash, as before.
                    modeOk = maneuverStartedDiving
                        ? IsDiving
                        : (IsFlying && !IsDiving);
                }
                else
                {
                    modeOk = IsDiving;
                }
            }
            else if (space)
            {
                // A space maneuver ends at once if orbit goes
                // away (return gate mid-slingshot) or, for the
                // dive-to-orbit jump, once the gate jump lands
                // the vehicle in orbit — the jump IS the finish.
                modeOk = IsFlying && !IsDiving
                    && (ManeuverNeedsAtmosphere(maneuverKind)
                        ? !JumpGateSystem.IsInSpace
                        : JumpGateSystem.IsInSpace);
            }
            else if (air)
            {
                modeOk = IsFlying && !IsDiving;
            }
            else
            {
                modeOk = !IsFlying && !IsDiving && !airJumping
                    && (maneuverKind == SpecialManeuver.WallOfDeath || !loopActive);
            }
            if (!modeOk || (health != null && health.Destroyed))
            {
                EndManeuver();
                return;
            }
            steer = 0f;
            maneuverTimer -= dt;
            float t = maneuverDuration - maneuverTimer;
            float p = maneuverDuration > 0f
                ? Mathf.Clamp01(t / maneuverDuration)
                : 1f;
            switch (maneuverKind)
            {
                // --- AIR ROLL A: the roll family ---
                // Aileron: fast axial 360° (0.9 s), heading
                // unchanged — the classic aileron roll. Faster than
                // the 1.25 s barrel roll; that rate is the honest
                // distinction between the two (the game's barrel
                // roll is itself an axial spin).
                case SpecialManeuver.Aileron:
                    maneuverRollAngle = -360f * p;
                    break;
                // Ruade (Jesse's name — not "rudder"): slow roll
                // with yaw coupling — a rolling turn. 2.0 s, roll
                // 0..-360° while the heading swings +45° (22.5°/s),
                // same altitude: the nose swings as it rolls, so
                // the ship comes out on a different heading.
                case SpecialManeuver.Ruade:
                    maneuverRollAngle = -360f * p;
                    heading = Mathf.Repeat(maneuverStartHeading + 45f * p, 360f);
                    break;
                // Corkscrew: roll combined with a continuous pitch
                // change — the ship traces a helix. 2.5 s, roll
                // 0..-360° while flyPitch oscillates ±25° (one full
                // sine) and the heading oscillates with a 50°/s
                // sine yaw rate (amplitude 50*T/2π ≈ 19.9°, it
                // integrates to 0) — the nose describes a circle
                // as it rolls, the screenshot's "barrel" shape.
                case SpecialManeuver.Corkscrew:
                    maneuverRollAngle = -360f * p;
                    flyPitch = 25f * Mathf.Sin(2f * Mathf.PI * p);
                    heading = Mathf.Repeat(maneuverStartHeading
                        + 19.9f * (1f - Mathf.Cos(2f * Mathf.PI * p)), 360f);
                    break;
                // Snap Roll: much faster axial roll than the
                // aileron roll — 360° in 0.45 s, twice the
                // aileron's rate (the "rapid, high-G" snap).
                case SpecialManeuver.SnapRoll:
                    maneuverRollAngle = -360f * p;
                    break;
                // Knife-Edge Pass: sustained sideways flight at
                // ~90° bank. 3.0 s: bank eases to -90° (0.5 s),
                // holds 2 s, eases back to level (0.5 s). Heading
                // unchanged — the ship flies straight, on its side.
                case SpecialManeuver.KnifeEdge:
                    if (p < 1f / 6f)
                    {
                        maneuverRollAngle = -90f * (p / (1f / 6f));
                    }
                    else if (p < 5f / 6f)
                    {
                        maneuverRollAngle = -90f;
                    }
                    else
                    {
                        maneuverRollAngle = -90f * (1f - (p - 5f / 6f) / (1f / 6f));
                    }
                    break;
                // Spin (one option covers the upright spin and the
                // inverted flat spin — the inverted entry differs
                // only in attitude, not in what this engine can
                // implement distinctly): descending spiral stall.
                // 3.0 s, roll -720° (2 turns) + heading +360°
                // (120°/s) + flyPitch forced -25° (descending
                // spiral). Ends on the same heading, lower.
                case SpecialManeuver.Spin:
                    maneuverRollAngle = -720f * p;
                    heading = Mathf.Repeat(maneuverStartHeading + 360f * p, 360f);
                    flyPitch = -25f;
                    break;
                // Lomcevak: end-over-end tumbling. 2.0 s, flyPitch
                // 0..-360° (the nose tumbles through the vertical
                // plane) + roll wobble -45°·sin(2πp). Heading
                // unchanged, ends level.
                case SpecialManeuver.Lomcevak:
                    flyPitch = -360f * p;
                    maneuverRollAngle = -45f * Mathf.Sin(2f * Mathf.PI * p);
                    break;
                // --- AIR ROLL B: loops, turns and stalls ---
                // Loop: full vertical circle from straight, level
                // flight. 4.0 s, flyPitch 0..+360° — the nose
                // traces the circle through the vertical (up,
                // inverted at the top, down the back side) and the
                // ship ends level on the same heading/altitude.
                case SpecialManeuver.Loop:
                    flyPitch = 360f * p;
                    break;
                // Cuban Eight: figure-eight of loops and half-rolls.
                // 6.0 s in three phases: A (2.5 s) flyPitch
                // 0..+225° (5/8 loop, past the top, descending on
                // the back side); B (1 s) half-roll 0..-180°; C
                // (2.5 s) flyPitch +225°..0° (second loop in the
                // opposite sense). The roll MUST unwind -180°..-360°
                // through phase C: in Euler terms the roll is not
                // the body roll once the nose is pitched, and a
                // fixed -180° roll would end the maneuver inverted
                // — unwinding it is what brings the ship back
                // upright on the same heading. Ends level, same
                // heading, roughly the start altitude.
                case SpecialManeuver.CubanEight:
                    if (p < 5f / 12f)
                    {
                        flyPitch = 225f * (p / (5f / 12f));
                        maneuverRollAngle = 0f;
                    }
                    else if (p < 7f / 12f)
                    {
                        flyPitch = 225f;
                        maneuverRollAngle = -180f * ((p - 5f / 12f) / (2f / 12f));
                    }
                    else
                    {
                        float q = (p - 7f / 12f) / (5f / 12f);
                        flyPitch = 225f * (1f - q);
                        maneuverRollAngle = -180f * (1f + q);
                    }
                    break;
                // Hammerhead / Stall Turn: vertical climb, rudder
                // pivot at the top, straight-down dive. 3.5 s: A
                // (1.5 s) climb flyPitch 0..+85°, speed easing to
                // 10 m/s; B (1 s) pivot — flyPitch held at +85°
                // while the heading sweeps +180° (the stall turn,
                // pivoting around the near-vertical nose); C (1 s)
                // pitch over flyPitch +85°..-85° into the dive.
                // Ends diving at -85° on the reciprocal heading —
                // flyPitch is deliberately NOT reset at the end
                // (EndManeuver leaves it), so the player recovers
                // from the dive with the stick.
                case SpecialManeuver.Hammerhead:
                    if (t < 1.5f)
                    {
                        flyPitch = 85f * (t / 1.5f);
                        SetManeuverSpeed(Mathf.Lerp(maneuverStartSpeed, 10f, t / 1.5f));
                    }
                    else if (t < 2.5f)
                    {
                        flyPitch = 85f;
                        heading += 180f * dt;
                        SetManeuverSpeed(10f);
                    }
                    else
                    {
                        flyPitch = 85f - 170f * ((t - 2.5f) / 1f);
                        ClearManeuverSpeed();
                    }
                    break;
                // Immelmann: half-loop then half-roll, ends higher
                // and reversed. 3.0 s: A (2 s) flyPitch 0..+180°
                // (up, over the top, inverted); B (1 s) half-roll
                // 0..-180° with flyPitch HELD at +180° (the roll
                // is about the nose axis — dropping flyPitch at
                // the phase boundary would pop the visual upright
                // a second early). The heading flip (+180°) and
                // the flyPitch reset happen at the END
                // (EndManeuver), not the boundary: the
                // pre-completion attitude (flyPitch +180°, roll
                // -180°) is exactly level-reversed-upright, so the
                // flip is seamless.
                case SpecialManeuver.Immelmann:
                    if (p < 2f / 3f)
                    {
                        flyPitch = 180f * (p / (2f / 3f));
                        maneuverRollAngle = 0f;
                    }
                    else
                    {
                        flyPitch = 180f;
                        maneuverRollAngle = -180f * ((p - 2f / 3f) / (1f / 3f));
                    }
                    break;
                // Split S: half-roll then half-loop, ends lower and
                // reversed — the Immelmann in reverse order. 3.0 s:
                // A (1 s) half-roll 0..-180° (inverted, level); B
                // (2 s) half-loop flyPitch 0..-180° in the inverted
                // frame (nose down through the vertical, ending
                // upright). Same end rule as the Immelmann: the
                // heading flip + flyPitch reset land in
                // EndManeuver, where the attitude is already
                // level-reversed-upright.
                case SpecialManeuver.SplitS:
                    if (p < 1f / 3f)
                    {
                        maneuverRollAngle = -180f * (p / (1f / 3f));
                        flyPitch = 0f;
                    }
                    else
                    {
                        maneuverRollAngle = -180f;
                        flyPitch = -180f * ((p - 1f / 3f) / (2f / 3f));
                    }
                    break;
                // Falling Leaf: controlled, alternating stall and
                // slip — the plane drifts side to side. 4.0 s,
                // heading oscillates ±20° (2 full cycles) + roll
                // wobble ±15° (same 2 cycles) + flyPitch forced
                // -5° (gentle sink). Ends level, same heading,
                // slightly lower.
                case SpecialManeuver.FallingLeaf:
                    heading = Mathf.Repeat(maneuverStartHeading
                        + 20f * Mathf.Sin(4f * Mathf.PI * p), 360f);
                    maneuverRollAngle = 15f * Mathf.Sin(4f * Mathf.PI * p);
                    flyPitch = -5f;
                    break;
                // Tailslide: climb vertically until the airspeed
                // drops to zero, slide backward briefly, pitch
                // over. 3.0 s: A (1 s) climb flyPitch 0..+85°,
                // speed easing to 5 m/s; B (1 s) backward slide —
                // speed override -6 m/s with the nose still at
                // +85°, so the slide runs straight DOWN the climb
                // (tail-first, as the real slide does); C (1 s)
                // pitch over flyPitch +85°..0°. Ends level, slow.
                case SpecialManeuver.Tailslide:
                    if (t < 1f)
                    {
                        flyPitch = 85f * t;
                        SetManeuverSpeed(Mathf.Lerp(maneuverStartSpeed, 5f, t));
                    }
                    else if (t < 2f)
                    {
                        flyPitch = 85f;
                        SetManeuverSpeed(-6f);
                    }
                    else
                    {
                        flyPitch = 85f * (1f - (t - 2f));
                        ClearManeuverSpeed();
                    }
                    break;
                // U-Turn: quick 180° heading reversal while
                // flying. 2.0 s, heading +180° (90°/s, right) +
                // bank -45°·sin(πp) (banks in, levels out). Ends
                // level, reversed, same altitude, still flying.
                case SpecialManeuver.UTurn:
                    heading = Mathf.Repeat(maneuverStartHeading + 180f * p, 360f);
                    maneuverRollAngle = -45f * Mathf.Sin(Mathf.PI * p);
                    break;
                // --- SPACE STUNT A: orbital mechanics ---
                // Gravity Slingshot: swing past the nearest moon
                // to steal speed and bend the path. 4.0 s: the
                // heading bends toward the moon by the captured
                // bend (up to 60°, scaled by moon proximity at
                // the tap) on a smoothstep, and the speed peaks
                // mid-swing (up to +60% at closest approach).
                // Ends on the new heading, back at cruise speed.
                // Far from any moon the bend/boost are ~0 and the
                // run is a gentle arc — the moon's pull is real
                // but weak at distance (see
                // CaptureSlingshotStart).
                case SpecialManeuver.GravitySlingshot:
                    heading = Mathf.Repeat(maneuverStartHeading
                        + maneuverSlingshotBend * Mathf.SmoothStep(0f, 1f, p), 360f);
                    SetManeuverSpeed(maneuverStartSpeed
                        * (1f + maneuverSlingshotBoost * Mathf.Sin(Mathf.PI * p)));
                    break;
                // Retrograde Flip-and-Burn: spin 180° and fire
                // the main engine forward to brake. 3.0 s: A
                // (1 s) yaw +180° with a -30° roll flick; B
                // (2 s) the burn — speed eases to a quarter of
                // cruise (never above the entry speed, so a slow
                // entry never speeds up) while flyPitch eases to
                // -20° (dropping out of orbit toward the planet).
                // Ends reversed, slow, level (EndManeuver resets
                // the pitch).
                case SpecialManeuver.RetrogradeFlipBurn:
                    if (p < 1f / 3f)
                    {
                        float q = p / (1f / 3f);
                        heading = Mathf.Repeat(maneuverStartHeading + 180f * q, 360f);
                        maneuverRollAngle = -30f * Mathf.Sin(Mathf.PI * q);
                        flyPitch = 0f;
                    }
                    else
                    {
                        float q = (p - 1f / 3f) / (2f / 3f);
                        flyPitch = -20f * q;
                        float endSpeed = Mathf.Min(maneuverStartSpeed,
                            Data.TopSpeed * FlyCruiseFraction * 0.25f);
                        SetManeuverSpeed(Mathf.Lerp(maneuverStartSpeed, endSpeed, q));
                    }
                    break;
                // Aerobrake & Skip Re-entry: skim the top of the
                // air to bleed speed, then bounce off it. 4.0 s:
                // A (1.5 s) pitch down to -30° and bleed speed to
                // 35% of the start speed; B (1 s) hold the
                // descent; C (1.5 s) pitch up to +25° — the skip
                // back off the upper air. This game has no
                // continuous atmosphere gradient: the space fly
                // band's floor (y 60 m, JumpGateSystem.SpaceMinY)
                // stands in for the upper air, and FollowAir
                // clamps the dip there if the run starts low.
                case SpecialManeuver.Aerobrake:
                    if (t < 1.5f)
                    {
                        flyPitch = -30f * (t / 1.5f);
                        SetManeuverSpeed(Mathf.Lerp(maneuverStartSpeed, 0.35f * maneuverStartSpeed, t / 1.5f));
                    }
                    else if (t < 2.5f)
                    {
                        flyPitch = -30f;
                        SetManeuverSpeed(0.35f * maneuverStartSpeed);
                    }
                    else
                    {
                        float q = (t - 2.5f) / 1.5f;
                        flyPitch = -30f + 55f * q;
                        SetManeuverSpeed(0.35f * maneuverStartSpeed);
                    }
                    break;
                // Atmospheric Dive-to-Orbit Jump: launch straight
                // from high-speed surface flight up into orbit.
                // 5.0 s, atmosphere-only: climb at the max pitch
                // (+30°) at 1.5x top speed, steering for the
                // nearest ground gate (the game's way into orbit).
                // Flying through the ring fires the normal gate
                // jump and ends the maneuver (the mode guard);
                // with no gate near, the run just climbs to the
                // 400 m ceiling. Ends level (EndManeuver resets
                // the pitch).
                case SpecialManeuver.DiveToOrbit:
                {
                    flyPitch = FlyMaxPitchAngle * Mathf.Min(1f, t / 0.5f);
                    SetManeuverSpeed(Mathf.Max(maneuverStartSpeed, 1.5f * Data.TopSpeed));
                    Vector3 gate = JumpGateSystem.GroundGatePositionFor(GameManager.CurrentWorld);
                    Vector3 toGate = gate - transform.position;
                    float want = Mathf.Atan2(toGate.x, toGate.z) * Mathf.Rad2Deg;
                    float diff = Mathf.DeltaAngle(heading, want);
                    float yawRate = Mathf.Clamp(diff * 2f, -60f, 60f);
                    heading += yawRate * dt;
                    maneuverRollAngle = -Mathf.Clamp(yawRate * 0.3f, -30f, 30f);
                    break;
                }
                // --- SPACE STUNT B: zero-G handling ---
                // Zero-G Barrel Roll: the floaty cousin of the
                // air barrel roll — a slow 360° roll (2.0 s vs
                // the air roll's 1.25 s) with a gentle ±10°
                // pitch drift, so the ship hangs weightless
                // through the turn. Ends level, same heading.
                case SpecialManeuver.ZeroGBarrelRoll:
                    maneuverRollAngle = -360f * p;
                    flyPitch = 10f * Mathf.Sin(2f * Mathf.PI * p);
                    break;
                // Snap Turn: whip the heading around 180° in
                // 0.8 s (the air U-Turn's 2.0 s, snapped) with a
                // -60° roll flick. Ends level, reversed.
                case SpecialManeuver.SnapTurn:
                    heading = Mathf.Repeat(maneuverStartHeading + 180f * p, 360f);
                    maneuverRollAngle = -60f * Mathf.Sin(Mathf.PI * p);
                    break;
                // Space U-Turn (build #158 — Jesse): the smooth,
                // controlled 180° reversal in orbit — the
                // deliberate cousin of the Snap Turn whip. 3.0 s:
                // heading +180° on a smoothstep (slow at the
                // ends, fastest mid-turn — the wide orbital arc),
                // bank -30°·sin(πp) easing in and out, speed held
                // at the entry speed throughout. Unlike the
                // Retrograde Flip-and-Burn there is no burn and
                // no drop toward the planet; unlike the air
                // U-Turn the turn is eased, not a constant 90°/s.
                // Ends reversed, level, same speed.
                case SpecialManeuver.SpaceUTurn:
                    heading = Mathf.Repeat(maneuverStartHeading + 180f * Mathf.SmoothStep(0f, 1f, p), 360f);
                    maneuverRollAngle = -30f * Mathf.Sin(Mathf.PI * p);
                    SetManeuverSpeed(maneuverStartSpeed);
                    break;
                // Boost-Drift / Lateral Thruster Slide: fire the
                // side thrusters and slide sideways at 18 m/s
                // while the nose stays aimed forward — the
                // weapons/camera never leave the target. 2.5 s,
                // heading locked, speed held. The slide is a
                // genuine position displacement (same shape as
                // the dodge burst and the ground Drifting slide),
                // so StuntScoring's drift path observes it.
                case SpecialManeuver.BoostDrift:
                    maneuverLateralSpeed = 18f;
                    SetManeuverSpeed(maneuverStartSpeed);
                    break;
                // --- WATER STUNT A: surface and entry (build #133) ---
                // Hydroplane / Water-Skipping: skim across the
                // surface at speed instead of sinking. 3.0 s, top
                // speed, heading held. The skip reads in the
                // nose: maneuverPitchAngle bobs ±6° at 2 Hz
                // (FollowGround applies it additively, like the
                // wheelie pitch). The surface hold itself is the
                // dive-entry guard in Update (a hydroplaning
                // vehicle does not submerge) + FollowGround's
                // water-surface rule (groundY = WaterY over deep
                // water). Ends still skimming — or sinking, if it
                // runs out over deep water (the next frame dives
                // it, like stopping planing).
                case SpecialManeuver.Hydroplane:
                    // 2026-12-08 (build #276): started underwater,
                    // rise toward the surface (the ceiling clamp
                    // holds it just under the water and the
                    // surfacing branch ends the run as it breaks
                    // out — the rise IS the maneuver, like the
                    // plunge ending at the splash). Started on the
                    // surface, the old skim (pitch bob, top speed).
                    if (maneuverStartedDiving)
                    {
                        flyPitch = 45f;
                        SetManeuverSpeed(Data.TopSpeed);
                    }
                    else
                    {
                        maneuverPitchAngle = 6f * Mathf.Sin(4f * Mathf.PI * t);
                        SetManeuverSpeed(Data.TopSpeed);
                    }
                    break;
                // Pier / Bridge Plunge: launch off a dock, cliff
                // or drawbridge into deep water. 4.0 s (a timeout
                // — the run ends at the splash): pitch -60° at top
                // speed. Over the ocean FollowAir's floor is the
                // seabed, so the steep dive carries the vehicle
                // through the surface and the dive-entry check
                // converts it to a dive (splash + the maneuver
                // ends); over land the 2 m floor clamp levels it
                // out instead, so a mistimed plunge is a steep
                // dive, never a crash.
                case SpecialManeuver.Plunge:
                    flyPitch = -60f;
                    SetManeuverSpeed(Data.TopSpeed);
                    break;
                // Jet-Ski Nose Dive / Submarining: bury the bow
                // from the surface. 2.0 s (a timeout — the run
                // ends on entry): pitch -70° at top speed. The
                // gate needs the vehicle low over the water
                // (within 40 m of the surface), so the bow is in
                // the water inside the run; the dive-entry check
                // converts it to a dive on the way down.
                case SpecialManeuver.NoseDive:
                    flyPitch = -70f;
                    SetManeuverSpeed(Data.TopSpeed);
                    break;
                // --- WATER STUNT B: submerged (build #133) ---
                // Submerged Bottom-Driving: drive along the
                // lakebed / riverbed. 4.0 s, speed held (at
                // least 8 m/s — a crawl still reads as driving),
                // nose pinned -10° onto the seabed. FollowDive's
                // floor clamp holds the vehicle at DiveFloorY, so
                // the run hugs the bottom; if the seabed rises
                // to a beach, FollowDive exits to ground driving
                // and the run ends. Ends still diving.
                case SpecialManeuver.BottomDrive:
                    // 2026-12-08 (build #276): started above the
                    // seabed, descend to it first (a steep -30°
                    // dive at top speed), then drive along it at
                    // -10° as before. The old code only ever ran
                    // at the floor, because the gate only let it
                    // start there.
                    if (transform.position.y > DiveFloorY(transform.position) + 3f)
                    {
                        flyPitch = -30f;
                        SetManeuverSpeed(Data.TopSpeed);
                    }
                    else
                    {
                        flyPitch = -10f;
                        SetManeuverSpeed(Mathf.Max(maneuverStartSpeed, 8f));
                    }
                    break;
                // Porpoising / Breaching: dive sharply, rocket
                // upward, launch airborne, plunge back in.
                // 5.0 s in three phases: A (1 s) dive -30° at top
                // speed (deeper, faster); B (2 s) climb +70° at
                // top speed — at the ceiling the surfacing branch
                // fires (flyPitch > 0) and the vehicle breaks the
                // surface into flight (breachSurfaced set, splash
                // out); C (2 s) pitch -60° to plunge back in —
                // flying into the water converts to a dive and the
                // run ends on the re-entry. Too shallow or too
                // deep (the trench) and it just ends underwater.
                case SpecialManeuver.Breach:
                    if (!IsDiving)
                    {
                        breachSurfaced = true;
                    }
                    if (t < 1f)
                    {
                        flyPitch = -30f;
                        SetManeuverSpeed(Data.TopSpeed);
                    }
                    else if (t < 3f)
                    {
                        flyPitch = 70f;
                        SetManeuverSpeed(Data.TopSpeed);
                    }
                    else
                    {
                        flyPitch = -60f;
                        SetManeuverSpeed(Data.TopSpeed);
                    }
                    break;
                // Emergency Ballast Blow: vent the tanks and shoot
                // upward from deep water. 4.0 s (a timeout — the
                // run ends on surfacing): pitch +85° at top speed,
                // so the vertical speed is ~top speed straight
                // up. At the ceiling the surfacing branch fires
                // (flyPitch > 0) and the bow breaks the surface
                // with the splash-out + takeoff-assist rise. From
                // the trench it simply runs out still diving.
                case SpecialManeuver.BallastBlow:
                    flyPitch = 85f;
                    SetManeuverSpeed(Data.TopSpeed);
                    break;
                // --- GROUND ROLL A: turns and slides ---
                // Drifting: sliding sideways around a corner with
                // controlled oversteer while keeping momentum.
                // 3.0 s, speed held (at least 15 m/s — the skid
                // threshold), heading +45°/s, lateral slide -18
                // m/s (left). The slide is a genuine position
                // displacement, so StuntScoring's drift path (which
                // measures the position delta, localVel.x > 15
                // m/s) observes and scores it — no direct DoTrick
                // call, no double count.
                case SpecialManeuver.Drifting:
                    heading += 45f * dt;
                    maneuverLateralSpeed = -18f;
                    SetManeuverSpeed(Mathf.Max(maneuverStartSpeed, 15f));
                    break;
                // Donuts: spinning continuously in tight circles
                // around the rear axis. 4.0 s, heading +180°/s (2
                // full turns), speed override 5 m/s, lateral slide
                // -18 m/s — the lateral + the turn rate put the
                // position on a ~6 m circle. Ends on the same
                // heading, in place.
                case SpecialManeuver.Donuts:
                    heading += 180f * dt;
                    maneuverLateralSpeed = -18f;
                    SetManeuverSpeed(5f);
                    break;
                // J-Turn: reversing fast, then whipping the
                // steering to spin 180° and drive forward in the
                // same direction (the direction the car was
                // reversing in). 2.5 s: A (1 s) reverse at
                // -0.8x top speed; B (0.8 s) spin +180° right
                // (225°/s) with the speed bled to 0 (the car
                // pivots as the reverse slide decays); C (0.7 s)
                // forward at +0.8x top speed. Ends facing and
                // travelling -D (D = the original facing).
                case SpecialManeuver.JTurn:
                    if (t < 1f)
                    {
                        SetManeuverSpeed(-0.8f * Data.TopSpeed);
                    }
                    else if (t < 1.8f)
                    {
                        SetManeuverSpeed(0f);
                        heading += 225f * dt;
                    }
                    else
                    {
                        SetManeuverSpeed(0.8f * Data.TopSpeed);
                    }
                    break;
                // Rockford Turn / Reverse 180: reversing at speed,
                // steering + handbrake to spin 180°, then
                // accelerating forward in the opposite direction
                // (opposite to the original facing — the same end
                // state as the J-turn, from the other reference
                // frame; the difference is the entry: no reverse
                // phase, the spin starts at once). 1.5 s: A (0.8 s)
                // immediate 180° spin LEFT (225°/s) with handbrake
                // lateral slide -18 m/s, speed bled to 0; B (0.7 s)
                // forward at +0.8x top speed.
                case SpecialManeuver.RockfordTurn:
                    if (t < 0.8f)
                    {
                        SetManeuverSpeed(0f);
                        heading -= 225f * dt;
                        maneuverLateralSpeed = -18f;
                    }
                    else
                    {
                        SetManeuverSpeed(0.8f * Data.TopSpeed);
                        maneuverLateralSpeed = 0f;
                    }
                    break;
                // Bootleg Turn: handbrake + steering to slide the
                // rear end around and flip direction quickly — the
                // fastest of the three 180° flips. 1.2 s: A (0.8 s)
                // spin +180° right (225°/s) with lateral slide
                // -18 m/s, speed bled to 0; B (0.4 s) forward at
                // +0.8x top speed.
                case SpecialManeuver.BootlegTurn:
                    if (t < 0.8f)
                    {
                        SetManeuverSpeed(0f);
                        heading += 225f * dt;
                        maneuverLateralSpeed = -18f;
                    }
                    else
                    {
                        SetManeuverSpeed(0.8f * Data.TopSpeed);
                        maneuverLateralSpeed = 0f;
                    }
                    break;
                // --- GROUND ROLL B: balance and specialty ---
                // Two-Wheel Skiing: balancing the car on two side
                // wheels, kept upright through steering. 3.0 s,
                // roll eases to -45° (0.5 s, up on the two right
                // wheels — the same right-bank sign as the rolls),
                // holds 2 s, eases back (0.5 s). Heading straight,
                // speed held.
                case SpecialManeuver.TwoWheelSkiing:
                    if (p < 1f / 6f)
                    {
                        maneuverRollAngle = -45f * (p / (1f / 6f));
                    }
                    else if (p < 5f / 6f)
                    {
                        maneuverRollAngle = -45f;
                    }
                    else
                    {
                        maneuverRollAngle = -45f * (1f - (p - 5f / 6f) / (1f / 6f));
                    }
                    SetManeuverSpeed(maneuverStartSpeed);
                    break;
                // Wheelies: lifting the front wheels off the ground
                // under heavy acceleration. 2.0 s, pitch eases to
                // -25° nose-up (0.3 s), holds 1.4 s, eases out
                // (0.3 s); speed override = top speed.
                case SpecialManeuver.Wheelies:
                    if (p < 0.15f)
                    {
                        maneuverPitchAngle = -25f * (p / 0.15f);
                    }
                    else if (p < 0.85f)
                    {
                        maneuverPitchAngle = -25f;
                    }
                    else
                    {
                        maneuverPitchAngle = -25f * (1f - (p - 0.85f) / 0.15f);
                    }
                    SetManeuverSpeed(Data.TopSpeed);
                    break;
                // Firewall Runs: driving through a wall of fire on
                // the ground. 2.5 s straight run at top speed,
                // heading locked. The wall itself: there is no fire
                // wall prop in the world, so the maneuver stages
                // one — a row of 9 flame quads across the path,
                // ~15 m ahead, built from the exhaust flames'
                // gradient texture/material (SpawnFirewallEffect),
                // visual only (no colliders, no damage), destroyed
                // when the maneuver ends.
                case SpecialManeuver.FirewallRuns:
                    SetManeuverSpeed(Data.TopSpeed);
                    break;
                // Wall of Death / Loop Driving: driving at high
                // speed along steep, curved surfaces. There is no
                // vertical-cylinder wall prop — but the CD2 stunt
                // area HAS drivable loops (StuntArea.s_loops), so
                // in the stunt area the run steers for the nearest
                // loop entry at top speed and the existing loop
                // lock drives the loop (the run ends when the loop
                // completes, or at the 20 s timeout). Anywhere else
                // it is the fallback: a fast banked circle (top
                // speed, +60°/s for 6 s, roll -30°) — the turn
                // itself is the wall.
                case SpecialManeuver.WallOfDeath:
                    SetManeuverSpeed(Data.TopSpeed);
                    if (loopActive)
                    {
                        // In the tube: the loop lock owns the pitch,
                        // hold the bank level and let it drive.
                        wallOfDeathLoopEntered = true;
                        maneuverRollAngle = 0f;
                    }
                    else if (wallOfDeathLoopEntered)
                    {
                        // The loop finished — the run is done.
                        EndManeuver();
                        return;
                    }
                    else if (wallOfDeathHasTarget)
                    {
                        Vector3 toEntry = wallOfDeathTarget - transform.position;
                        float want = Mathf.Atan2(toEntry.x, toEntry.z) * Mathf.Rad2Deg;
                        float diff = Mathf.DeltaAngle(heading, want);
                        float yawRate = Mathf.Clamp(diff * 2f, -90f, 90f);
                        heading += yawRate * dt;
                        maneuverRollAngle = -Mathf.Clamp(yawRate * 0.3f, -30f, 30f);
                    }
                    else
                    {
                        heading += 60f * dt;
                        maneuverRollAngle = -30f;
                    }
                    break;
                // Controlled Rollovers: flipping a vehicle onto its
                // roof or sides during choreographed stunts. 1.2 s
                // per flip: roll 0..-180° (relative), and the flip
                // PERSISTS — EndManeuver toggles groundRolloverAngle
                // (0 <-> -180), so the car stays on its roof until
                // the player taps it again (roll -180°..-360°, back
                // upright). The persistent angle rides at the
                // FollowGround rotation line, so it never touches
                // the terrain pitch/roll underneath; flying is
                // unaffected (FollowAir never reads it).
                case SpecialManeuver.ControlledRollovers:
                    maneuverRollAngle = -180f * p;
                    break;
            }
            if (maneuverTimer <= 0f)
            {
                EndManeuver();
            }
        }

        /// <summary>
        /// 2026-12-03 (build #82): finish a maneuver — restore
        /// the attitude the maneuver owned, destroy the staged
        /// firewall effect, clear the state. Most kinds reset
        /// flyPitch to level (their profiles already land at a
        /// level-equivalent attitude, so this is seamless).
        /// Immelmann / Split S flip the heading +180° here (see
        /// AdvanceManeuver: the pre-completion attitude is already
        /// level-reversed-upright, so the flip + flyPitch reset
        /// changes nothing visually). Hammerhead is the exception:
        /// it ends in a dive, so flyPitch stays at -85° and the
        /// player recovers with the stick. Controlled Rollovers
        /// toggles the persistent roof angle (see the case
        /// comment). A destroyed vehicle also lands here with its
        /// roof angle cleared, so a respawn never starts on its
        /// roof.
        /// </summary>
        private void EndManeuver()
        {
            SpecialManeuver kind = maneuverKind;
            maneuverKind = SpecialManeuver.None;
            maneuverTimer = 0f;
            maneuverDuration = 0f;
            ClearSkyPitchHold();
            maneuverRollAngle = 0f;
            maneuverPitchAngle = 0f;
            maneuverLateralSpeed = 0f;
            maneuverHasSpeedOverride = false;
            maneuverSpeedOverride = 0f;
            breachSurfaced = false;
            maneuverStartedDiving = false;
            DestroyFirewallEffect();
            if (kind == SpecialManeuver.Immelmann || kind == SpecialManeuver.SplitS)
            {
                heading = Mathf.Repeat(maneuverStartHeading + 180f, 360f);
                flyPitch = 0f;
            }
            else if (kind == SpecialManeuver.Hammerhead)
            {
                // Ends diving — flyPitch stays at -85°; the pitch
                // block (ungated now) eases it level as the player
                // recovers. Nothing else to restore.
            }
            else if (kind == SpecialManeuver.ControlledRollovers)
            {
                groundRolloverAngle = (groundRolloverAngle == 0f) ? -180f : 0f;
                flyPitch = 0f;
            }
            else
            {
                flyPitch = 0f;
            }
            if (health != null && health.Destroyed)
            {
                groundRolloverAngle = 0f;
            }
        }

        private void SetManeuverSpeed(float targetSpeed)
        {
            maneuverHasSpeedOverride = true;
            maneuverSpeedOverride = targetSpeed;
        }

        private void ClearManeuverSpeed()
        {
            maneuverHasSpeedOverride = false;
            maneuverSpeedOverride = 0f;
        }

        /// <summary>
        /// 2026-12-03 (build #82): pick the Wall of Death loop
        /// target — the nearest loop entry in the CD2 stunt area
        /// (StuntArea.NearestLoopEntry), or nothing when not in
        /// the area / no loop is built (the run falls back to the
        /// banked circle, and TryStartManeuver gives it the 6 s
        /// duration instead of 20 s).
        /// </summary>
        private void AcquireWallOfDeathTarget()
        {
            wallOfDeathHasTarget = false;
            if (!StuntArea.Contains(transform.position.x, transform.position.z))
            {
                return;
            }
            Vector3 entry;
            Vector3 forward;
            if (StuntArea.NearestLoopEntry(transform.position, out entry, out forward))
            {
                wallOfDeathTarget = entry;
                wallOfDeathHasTarget = true;
            }
        }

        /// <summary>
        /// 2026-12-03 (build #82 — Jesse: Firewall Runs): stage
        /// the temporary flame wall — a row of 9 flame quads
        /// across the path, ~15 m ahead of the vehicle, 2.5 m
        /// apart (22.5 m wide), 4 m tall, standing on the ground
        /// under the run. Built from the exhaust flames' own
        /// assets: the gradient texture + MatFlameGlow recipe
        /// (VehicleBuilder.CreateFlameGlowMaterial), orange flame
        /// colour, double-sided transparent, render queue 3000 —
        /// the same flames the exhausts use. No colliders, no
        /// damage, visual only; the whole wall is one GameObject
        /// destroyed by DestroyFirewallEffect when the maneuver
        /// ends (or the next wall spawns).
        /// </summary>
        private void SpawnFirewallEffect()
        {
            DestroyFirewallEffect();
            Material flameMat = VehicleBuilder.CreateFlameGlowMaterial(
                new Color(1f, 0.45f, 0.05f));
            if (flameMat == null)
            {
                return;
            }
            if (firewallQuadMesh == null)
            {
                firewallQuadMesh = BuildFirewallQuadMesh();
            }
            GameObject wall = new GameObject("FirewallRunWall");
            Vector3 forward = new Vector3(
                Mathf.Sin(heading * Mathf.Deg2Rad), 0f,
                Mathf.Cos(heading * Mathf.Deg2Rad));
            Vector3 centre = transform.position + forward * 15f;
            float groundY = GroundY(centre.x, centre.z, centre.y);
            wall.transform.position = new Vector3(centre.x, groundY + 2f, centre.z);
            wall.transform.rotation = Quaternion.Euler(0f, heading, 0f);
            for (int i = 0; i < 9; i++)
            {
                GameObject quad = new GameObject("FirewallQuad");
                quad.transform.SetParent(wall.transform, false);
                quad.transform.localPosition = new Vector3((i - 4) * 2.5f, 0f, 0f);
                quad.transform.localScale = new Vector3(2.5f, 4f, 1f);
                MeshFilter filter = quad.AddComponent<MeshFilter>();
                filter.sharedMesh = firewallQuadMesh;
                MeshRenderer renderer = quad.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = flameMat;
            }
            firewallEffect = wall;
        }

        private void DestroyFirewallEffect()
        {
            if (firewallEffect != null)
            {
                Object.Destroy(firewallEffect);
                firewallEffect = null;
            }
        }

        /// <summary>
        /// 2026-12-03 (build #82): the firewall quad — a unit
        /// 1x1 quad in the XY plane, facing +Z, UV v=1 at the
        /// bottom edge (the flame gradient's bright base, so the
        /// wall burns brightest at the ground and dissolves
        /// toward the top, like the exhaust plumes).
        /// </summary>
        private static Mesh BuildFirewallQuadMesh()
        {
            Mesh mesh = new Mesh();
            mesh.name = "FirewallQuad";
            mesh.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
            };
            mesh.uv = new Vector2[]
            {
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f),
                new Vector2(0f, 0f),
            };
            mesh.normals = new Vector3[]
            {
                Vector3.forward,
                Vector3.forward,
                Vector3.forward,
                Vector3.forward,
            };
            mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>True while a swipe dodge is running.</summary>
        public bool IsDodging
        {
            get { return dodgeTimer > 0f; }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): swipe to dodge — one quick lateral
        /// sidestep, left (direction &lt; 0) or right (&gt; 0).
        /// Works driving, flying and diving (the displacement is
        /// applied in Update's movement step, which all three modes
        /// share). Gates: player-only, not already dodging, cooldown
        /// expired, vehicle alive, garage closed, no dialogue open.
        /// A dodge is a player TAKEOVER, not a visual like the
        /// barrel roll (which never changes the flight path): it
        /// disengages the autopilot exactly like any other fresh
        /// input (FLY tap, stick, BRAKE — see FreshAutopilotInput),
        /// with the same "Autopilot off" toast. The dodge itself is
        /// 0.4 s and does not cancel steering or braking — the
        /// stick still turns the vehicle mid-dodge (the dash follows
        /// the vehicle's current right, so steering curves it) and
        /// BRAKE still zeroes the forward speed; only the lateral
        /// burst is fixed. A STOP latch does NOT block a dodge: the
        /// vehicle sidesteps and then holds still again. Returns
        /// false when it refuses (cooldown, mid-dodge, blocked).
        /// </summary>
        public bool TryStartDodge(float direction)
        {
            if (!IsPlayerVehicle || dodgeTimer > 0f || dodgeCooldownTimer > 0f)
            {
                return false;
            }
            if (health != null && health.Destroyed)
            {
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return false;
            }
            if (DialogueUI.IsDialogueOpen)
            {
                return false;
            }
            if (autopilotActive)
            {
                DisengageAutopilot();
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Autopilot off", 1.5f);
                }
            }
            dodgeDirection = direction >= 0f ? 1f : -1f;
            dodgeTimer = DodgeDuration;
            dodgeCooldownTimer = DodgeCooldown;
            return true;
        }

        /// <summary>True while the stealth cloak is active.</summary>
        public bool IsCloaked
        {
            get { return cloakTimer > 0f; }
        }

        /// <summary>Build #410 / v402: true once the cloak
        /// fade-out has finished and the vehicle is fully
        /// hidden (false during the dissolve / reform fades).
        /// VehicleTurretSystem reads it to keep turret heads
        /// hidden without fighting the cloak fade.</summary>
        public bool CloakFullyHidden
        {
            get { return cloakTimer > 0f && cloakFadePhase == 0; }
        }

        /// <summary>Build #410 / v402: true while the cloak
        /// dissolve / reform fade is running.</summary>
        public bool CloakFading
        {
            get { return cloakFadePhase != 0; }
        }

        /// <summary>Seconds of invisibility left (0 when not cloaked).</summary>
        public float CloakTimeRemaining
        {
            get { return Mathf.Max(0f, cloakTimer); }
        }

        /// <summary>Seconds of recharge left before the cloak can
        /// be used again (0 when ready).</summary>
        public float CloakRechargeRemaining
        {
            get { return Mathf.Max(0f, cloakRechargeTimer); }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): stealth cloak — one tap with a
        /// GoF2 cloak device fitted (Sight Suppressor II 20 s,
        /// U'tool 10 s, Yin Co. Shadow Ninja 40 s) turns the
        /// player's vehicle invisible for that item's duration.
        /// Longest-duration fitted cloak wins (one per category
        /// is the fit rule, so several is only a defensive case).
        /// After it ends the item's GoF2 recharge (6.5 / 2.0 /
        /// 3.5 s) must pass before re-use. Player-only; false
        /// when nothing is fitted, already cloaked, or still
        /// recharging. No Energy Cell cost — Energy Cells are not
        /// a tracked inventory item in Groundfire (they appear
        /// only in description strings). The vehicle hides with
        /// a fade / shimmer (build #131, see BeginCloakFadeOut):
        /// the GAMEPLAY state engages at the tap — the timers
        /// start and hostile NPCs stop attacking at once — while
        /// the RENDERING dissolves over 0.8 s; the collider,
        /// camera and weapons keep working — firing while
        /// cloaked does not break it (no fire-breaks-cloak rule
        /// was asked for).
        /// </summary>
        public bool TryActivateCloak()
        {
            if (!IsPlayerVehicle || IsCloaked || cloakRechargeTimer > 0f)
            {
                return false;
            }
            float durationS;
            float rechargeS;
            if (!EquipmentEffects.CloakForCurrentVehicle(out durationS, out rechargeS))
            {
                return false;
            }
            // 2026-12-28 (Jesse): fixed 30 s recharge for
            // every cloak, whatever the fitted item says.
            cloakRechargeS = EquipmentEffects.CloakRechargeSeconds;
            cloakTimer = durationS;
            cloakRechargeTimer = 0f;
            BeginCloakFadeOut();
            // 2026-12-04 (build #98, Jesse): cloak-engage shimmer.
            AudioManager.PlayStealth();
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    "CLOAKED — invisible for " + Mathf.RoundToInt(durationS) + " s", 2f);
            }
            return true;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): cloak timers — ticks every frame
        /// (called from Update for the player vehicle only). The
        /// invisibility counts down, then the cloak ends and the
        /// item's recharge counts down. Ends early, with no
        /// recharge penalty, when the garage opens (the hangar
        /// shows the vehicle) or the vehicle is destroyed (the
        /// respawn starts clean). While cloaked, any renderer
        /// that got re-enabled since the hide (a muzzle-flash
        /// quad or tracer firing while cloaked) is switched off
        /// again — the cached list is re-swept, never re-scanned,
        /// so this costs no allocation per frame.
        /// 2026-12-05 (build #131): the fade runs on the same
        /// clock — the fade-out is the first 0.8 s of the cloak
        /// and the fade-in the 0.8 s after it ends, so both tick
        /// even while the other timer counts down. The re-sweep
        /// is skipped while fading OUT (it would switch the
        /// dissolving renderers off on frame one); a tracer
        /// fired mid-dissolve shows for its lifetime, as it
        /// would in the first frame after today's instant hide.
        /// The cloak ENDS at expiry — recharge starts and the
        /// toast fires then — only the rendering fades back in.
        /// </summary>
        private void UpdateCloak(float dt)
        {
            if (cloakTimer <= 0f && cloakRechargeTimer <= 0f && cloakFadePhase == 0)
            {
                return;
            }
            bool garageOpen = GarageUI.Instance != null && GarageUI.Instance.IsOpen;
            bool destroyed = health != null && health.Destroyed;
            if (garageOpen || destroyed)
            {
                // 2026-12-28 (Jesse): docking must not wipe the
                // 30 s cloak recharge — invisibility ends at
                // the garage door, but the recharge starts (or
                // keeps counting) and ticks while docked, so
                // it is still showing on undock. Destruction
                // still resets it (respawn starts clean).
                EndCloak(destroyed);
                if (!destroyed && cloakRechargeTimer > 0f)
                {
                    cloakRechargeTimer -= dt;
                    if (cloakRechargeTimer <= 0f)
                    {
                        cloakRechargeTimer = 0f;
                    }
                }
                return;
            }
            if (cloakFadePhase != 0)
            {
                AdvanceCloakFade(dt);
            }
            if (cloakTimer > 0f)
            {
                cloakTimer -= dt;
                if (cloakTimer <= 0f)
                {
                    cloakTimer = 0f;
                    cloakRechargeTimer = cloakRechargeS;
                    // 2026-12-05 (build #131): defensive — a
                    // fade-out still running here (a duration
                    // shorter than the 0.8 s fade) is finished
                    // at once before the fade-in starts. The
                    // GoF2 durations (10 / 20 / 40 s) make this
                    // unreachable in practice.
                    if (cloakFadePhase == 1)
                    {
                        FinishCloakFadeOut();
                    }
                    BeginCloakFadeIn();
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Cloak faded — recharging 30 s", 2f);
                    }
                }
                else if (cloakFadePhase != 1)
                {
                    for (int i = 0; i < cloakHiddenRenderers.Count; i++)
                    {
                        Renderer r = cloakHiddenRenderers[i];
                        if (r != null && r.enabled)
                        {
                            r.enabled = false;
                        }
                    }
                    // Build #410 / v402 (Jesse: stealth should
                    // hide the turrets too): the cached list
                    // cannot see renderers built AFTER the cloak
                    // started — turret heads rebuild whenever the
                    // loadout version changes, spawning visible
                    // mid-cloak. Rescan throttled (4x/s) while
                    // fully hidden and adopt + hide any newcomer;
                    // uncloak restores the adopted list exactly.
                    cloakRescanTimer -= dt;
                    if (cloakRescanTimer <= 0f)
                    {
                        cloakRescanTimer = 0.25f;
                        Renderer[] now = GetComponentsInChildren<Renderer>(true);
                        for (int i = 0; i < now.Length; i++)
                        {
                            Renderer r = now[i];
                            if (r != null && r.enabled
                                && !cloakHiddenRenderers.Contains(r))
                            {
                                cloakHiddenRenderers.Add(r);
                                r.enabled = false;
                            }
                        }
                    }
                }
            }
            else if (cloakRechargeTimer > 0f)
            {
                cloakRechargeTimer -= dt;
                if (cloakRechargeTimer <= 0f)
                {
                    cloakRechargeTimer = 0f;
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Cloak ready", 1.5f);
                    }
                }
            }
        }

        /// <summary>
        /// Ends the cloak at once (garage open / destroyed /
        /// timer expiry path): restores exactly the renderers
        /// that were on when it started and clears both timers,
        /// so the next use is fresh. Calling it with no cloak
        /// running is a no-op. 2026-12-05 (build #131): a fade
        /// in progress is completed AT ONCE first — the hangar
        /// / wreck shows the vehicle, never a half-transparent
        /// hull — then the old instant restore runs for a
        /// fully-hidden cloak.
        /// </summary>
        private void EndCloak(bool destroyed = false)
        {
            CancelCloakFade();
            bool wasCloaked = cloakTimer > 0f;
            if (wasCloaked)
            {
                SetCloakHidden(false);
            }
            cloakTimer = 0f;
            if (destroyed)
            {
                cloakRechargeTimer = 0f;
            }
            else if (wasCloaked)
            {
                // 2026-12-28 (Jesse): a cloak ended early by
                // docking still owes its full 30 s recharge.
                cloakRechargeTimer = cloakRechargeS > 0f
                    ? cloakRechargeS
                    : EquipmentEffects.CloakRechargeSeconds;
            }
            // Already recharging: preserve the timer as-is.
        }

        /// <summary>
        /// 2026-12-05 (build #131): records the renderers that
        /// were on, once per cloak — the hide list shared by
        /// the instant hide and the fade. A later activation
        /// re-scans (the list is cleared on uncloak / cancel),
        /// so a newly fitted weapon's renderer is picked up.
        /// </summary>
        private void CacheCloakRenderers()
        {
            if (cloakHiddenRenderers.Count != 0)
            {
                return;
            }
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    cloakHiddenRenderers.Add(renderers[i]);
                }
            }
        }

        /// <summary>
        /// Hides / restores the whole visible vehicle while
        /// cloaked — the NpcSpawner hangar pattern (record the
        /// renderers that were on, switch them off; restore
        /// exactly those). Every renderer under the vehicle root
        /// is a visual: body meshes, the FlyExhaust jets, the
        /// rear turbine flame + core + glow pool, the muzzle-flash
        /// quads and the tracers (all LineRenderers / quads built
        /// by VehicleWeapon). The first hide caches the list; a
        /// later hide re-uses it. Colliders, the controller, the
        /// camera and the weapon systems are untouched — the
        /// invisible vehicle still drives, collides and fires.
        /// </summary>
        private void SetCloakHidden(bool hidden)
        {
            if (hidden)
            {
                CacheCloakRenderers();
                for (int i = 0; i < cloakHiddenRenderers.Count; i++)
                {
                    if (cloakHiddenRenderers[i] != null)
                    {
                        cloakHiddenRenderers[i].enabled = false;
                    }
                }
            }
            else
            {
                for (int i = 0; i < cloakHiddenRenderers.Count; i++)
                {
                    if (cloakHiddenRenderers[i] != null)
                    {
                        cloakHiddenRenderers[i].enabled = true;
                    }
                }
                cloakHiddenRenderers.Clear();
            }
        }

        /// <summary>
        /// 2026-12-05 (Jesse, build #131): starts the cloak
        /// fade-OUT — the hull dissolves over CloakFadeDuration
        /// instead of vanishing in one frame. The gameplay state
        /// is already engaged (cloakTimer started in
        /// TryActivateCloak, NPCs stop attacking from the tap);
        /// only the rendering fades. Every cached renderer's
        /// materials are swapped for transparent clones at full
        /// opacity; AdvanceCloakFade animates them to 0, then
        /// FinishCloakFadeOut restores the originals and
        /// disables the renderers — the fully-hidden state is
        /// exactly today's state.
        /// </summary>
        private void BeginCloakFadeOut()
        {
            CacheCloakRenderers();
            BuildCloakFadeMaterials(1f);
            cloakFadePhase = 1;
            cloakFadeT = 0f;
        }

        /// <summary>
        /// 2026-12-05 (Jesse, build #131): starts the cloak
        /// fade-IN — the hull reforms over CloakFadeDuration
        /// instead of popping back in one frame. The cloak has
        /// already ended (recharge is counting); only the
        /// rendering fades. The hide list is still cached from
        /// the fade-out, so the same renderers come back.
        /// </summary>
        private void BeginCloakFadeIn()
        {
            for (int i = 0; i < cloakHiddenRenderers.Count; i++)
            {
                Renderer r = cloakHiddenRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            BuildCloakFadeMaterials(0f);
            cloakFadePhase = -1;
            cloakFadeT = 0f;
        }

        /// <summary>
        /// 2026-12-05 (build #131): advances the running fade
        /// one frame (scaled dt, so a pause freezes the fade
        /// with the game). Progress eases with a smoothstep and
        /// carries a ±12% alpha ripple at 3 cycles per fade —
        /// the shimmer as the hull dissolves / reforms. At
        /// completion the matching Finish method restores the
        /// original materials and lands the end state.
        /// </summary>
        private void AdvanceCloakFade(float dt)
        {
            cloakFadeT += dt / CloakFadeDuration;
            if (cloakFadeT >= 1f)
            {
                cloakFadeT = 1f;
                if (cloakFadePhase == 1)
                {
                    ApplyCloakFadeAlpha(0f);
                    FinishCloakFadeOut();
                }
                else
                {
                    ApplyCloakFadeAlpha(1f);
                    FinishCloakFadeIn();
                }
                return;
            }
            float t = cloakFadeT;
            float eased = t * t * (3f - 2f * t);
            float ripple = 1f - CloakShimmerRipple * Mathf.Sin(t * Mathf.PI * CloakShimmerCycles);
            float alpha = cloakFadePhase == 1 ? (1f - eased) * ripple : eased * ripple;
            ApplyCloakFadeAlpha(Mathf.Clamp01(alpha));
        }

        /// <summary>
        /// 2026-12-05 (build #131): applies one fade alpha to
        /// every cloned material — the _BaseColor (or _Color)
        /// alpha is the original alpha times the fade, and the
        /// emission colour is scaled by the same factor, so
        /// exhaust flames and glow pools dissolve with the hull
        /// instead of hanging in the air. Materials without a
        /// colour property keep their clone untouched (they
        /// still toggle with the renderers at the fade ends).
        /// </summary>
        private void ApplyCloakFadeAlpha(float alpha)
        {
            for (int i = 0; i < cloakHiddenRenderers.Count; i++)
            {
                if (i >= cloakFadeMaterials.Count)
                {
                    break;
                }
                Material[] mats = cloakFadeMaterials[i];
                Color[] baseColors = cloakFadeBaseColors[i];
                Color[] emissions = cloakFadeEmissions[i];
                if (mats == null)
                {
                    continue;
                }
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null)
                    {
                        continue;
                    }
                    if (mat.HasProperty("_BaseColor"))
                    {
                        Color c = baseColors[m];
                        c.a = baseColors[m].a * alpha;
                        mat.SetColor("_BaseColor", c);
                    }
                    else if (mat.HasProperty("_Color"))
                    {
                        Color c = baseColors[m];
                        c.a = baseColors[m].a * alpha;
                        mat.SetColor("_Color", c);
                    }
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.SetColor("_EmissionColor", emissions[m] * alpha);
                    }
                }
            }
        }

        /// <summary>
        /// 2026-12-05 (build #131): lands the fade-out — the
        /// original (opaque) materials go back first, then the
        /// renderers are disabled. The hidden state is exactly
        /// today's: same materials, same disabled list (kept
        /// cached for the re-sweep and the fade-in).
        /// </summary>
        private void FinishCloakFadeOut()
        {
            RestoreCloakFadeMaterials();
            for (int i = 0; i < cloakHiddenRenderers.Count; i++)
            {
                Renderer r = cloakHiddenRenderers[i];
                if (r != null)
                {
                    r.enabled = false;
                }
            }
            cloakFadePhase = 0;
        }

        /// <summary>
        /// 2026-12-05 (build #131): lands the fade-in — the
        /// original (opaque) materials go back, the renderers
        /// stay enabled, and the hide list is cleared, exactly
        /// as the old instant unhide did.
        /// </summary>
        private void FinishCloakFadeIn()
        {
            RestoreCloakFadeMaterials();
            cloakFadePhase = 0;
            cloakHiddenRenderers.Clear();
        }

        /// <summary>
        /// 2026-12-05 (build #131): abandons a running fade
        /// and lands the vehicle fully visible AT ONCE —
        /// originals back, renderers on, clones destroyed, hide
        /// list cleared. Used by EndCloak (garage open /
        /// destroyed: the hangar / wreck shows the vehicle,
        /// never a half-transparent hull) and OnDestroy (a
        /// vehicle switch destroys this GameObject mid-fade:
        /// the clones are new Materials, not part of the
        /// GameObject, so they must be destroyed here or they
        /// leak). No-op when no fade is running.
        /// </summary>
        private void CancelCloakFade()
        {
            if (cloakFadePhase == 0)
            {
                return;
            }
            RestoreCloakFadeMaterials();
            for (int i = 0; i < cloakHiddenRenderers.Count; i++)
            {
                Renderer r = cloakHiddenRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            cloakFadePhase = 0;
            cloakHiddenRenderers.Clear();
        }

        /// <summary>
        /// 2026-12-05 (build #131): builds the transparent
        /// clones for the cached renderers — one clone per
        /// material slot, originals + base colours + emissions
        /// recorded in parallel lists — and assigns them at the
        /// given starting alpha. Defensive: any clones left
        /// over from an interrupted fade are destroyed first,
        /// so clones never stack.
        /// </summary>
        private void BuildCloakFadeMaterials(float startAlpha)
        {
            DestroyCloakFadeMaterials();
            cloakFadeOriginals.Clear();
            for (int i = 0; i < cloakHiddenRenderers.Count; i++)
            {
                Renderer r = cloakHiddenRenderers[i];
                if (r == null)
                {
                    cloakFadeOriginals.Add(null);
                    cloakFadeMaterials.Add(new Material[0]);
                    cloakFadeBaseColors.Add(new Color[0]);
                    cloakFadeEmissions.Add(new Color[0]);
                    continue;
                }
                Material[] originals = r.sharedMaterials;
                Material[] clones = new Material[originals.Length];
                Color[] baseColors = new Color[originals.Length];
                Color[] emissions = new Color[originals.Length];
                for (int m = 0; m < originals.Length; m++)
                {
                    Material orig = originals[m];
                    if (orig == null)
                    {
                        clones[m] = null;
                        baseColors[m] = Color.white;
                        emissions[m] = Color.black;
                        continue;
                    }
                    clones[m] = MakeCloakFadeMaterial(orig);
                    if (orig.HasProperty("_BaseColor"))
                    {
                        baseColors[m] = orig.GetColor("_BaseColor");
                    }
                    else if (orig.HasProperty("_Color"))
                    {
                        baseColors[m] = orig.GetColor("_Color");
                    }
                    else
                    {
                        baseColors[m] = Color.white;
                    }
                    emissions[m] = orig.HasProperty("_EmissionColor")
                        ? orig.GetColor("_EmissionColor")
                        : Color.black;
                }
                cloakFadeOriginals.Add(originals);
                cloakFadeMaterials.Add(clones);
                cloakFadeBaseColors.Add(baseColors);
                cloakFadeEmissions.Add(emissions);
                r.materials = clones;
            }
            ApplyCloakFadeAlpha(startAlpha);
        }

        /// <summary>
        /// 2026-12-05 (build #131): one transparent clone of a
        /// vehicle material — the OceanBuilder transparent-water
        /// setup, proven on device (the transparent URP Lit
        /// variant is in the build because the ocean uses it).
        /// Culling is kept as the original had it (the ocean
        /// forces double-sided; hulls keep theirs).
        /// </summary>
        private Material MakeCloakFadeMaterial(Material original)
        {
            Material clone = new Material(original);
            clone.SetFloat("_Surface", 1f);
            clone.SetFloat("_Blend", 0f);
            clone.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            clone.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            clone.SetInt("_ZWrite", 0);
            clone.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return clone;
        }

        /// <summary>
        /// 2026-12-05 (build #131): puts the recorded original
        /// materials back on every cached renderer and destroys
        /// the clones. Called by every fade landing path, so a
        /// fade can never leave a transparent clone behind.
        /// </summary>
        private void RestoreCloakFadeMaterials()
        {
            for (int i = 0; i < cloakHiddenRenderers.Count; i++)
            {
                Renderer r = cloakHiddenRenderers[i];
                if (r == null || i >= cloakFadeOriginals.Count)
                {
                    continue;
                }
                Material[] originals = cloakFadeOriginals[i];
                if (originals != null)
                {
                    r.sharedMaterials = originals;
                }
            }
            cloakFadeOriginals.Clear();
            DestroyCloakFadeMaterials();
        }

        /// <summary>
        /// 2026-12-05 (build #131): destroys every fade clone
        /// and clears the parallel lists. Called by the restore
        /// path and defensively before building new clones.
        /// </summary>
        private void DestroyCloakFadeMaterials()
        {
            for (int i = 0; i < cloakFadeMaterials.Count; i++)
            {
                Material[] mats = cloakFadeMaterials[i];
                if (mats == null)
                {
                    continue;
                }
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null)
                    {
                        Destroy(mats[m]);
                    }
                }
            }
            cloakFadeMaterials.Clear();
            cloakFadeBaseColors.Clear();
            cloakFadeEmissions.Clear();
        }

        /// <summary>
        /// 2026-11-30 mine: force the next FollowGround to snap onto
        /// the destination floor instead of lerping to it. Used by
        /// MineGateway's teleports — without this the vehicle would
        /// ease 500 m through rock between the surface and the mine
        /// floor. Same mechanism as the moon limb wrap (which clears
        /// groundSnapped directly).
        /// </summary>
        public void SnapToGround()
        {
            groundSnapped = false;
        }

        /// <summary>
        /// 2026-11-30 mine: ground height for THIS vehicle. The
        /// player underground drives on MineGateway's underground
        /// floor (flat -500 m now; the world worker's tunnel-grid
        /// height in wave 2); everyone else — NPCs, raiders, and the
        /// player on the surface — keeps surface GroundHeight.At.
        /// 2026-11-30 (Jesse): the ocean blocker — the y-aware
        /// overload, so a deck only counts when this vehicle is at
        /// or above it (see GroundHeight.At(x, z, y)): flying at
        /// water level under the bridge falls through to the seabed
        /// and can dive, instead of being floored at deck+2 m.
        /// Callers pass the vehicle's own y (the pitch/roll
        /// samples pass it too — a sample beside the vehicle reads
        /// the surface the vehicle itself is on).
        /// </summary>
        private float GroundY(float x, float z, float y)
        {
            if (IsPlayerVehicle && MineGateway.IsUnderground)
            {
                return MineGateway.UndergroundHeightAt(x, z);
            }
            // 2026-12-02 (build #27 — CD2 stunt loops): while the loop
            // lock is active, the ground is the loop's circle (the
            // branch comes from the loop angle, not from y — see
            // StuntArea.LoopHeight). Outside the tube this falls
            // through to the stunt/terrain height below.
            if (IsPlayerVehicle && loopActive)
            {
                float loopY;
                if (StuntArea.LoopHeight(loopIndex, x, z, loopAngle, out loopY))
                {
                    return loopY;
                }
            }
            float ground = GroundHeight.At(x, z, y);
            // 2026-12-05 (build #146 — Void homeworld): in the Void
            // world the lava surface IS the ground over the lava sea
            // — the seabed is 30 km down and there is no diving in
            // the Void, so a driver entering the lava would
            // otherwise sink to the seabed instead of driving on
            // the surface (with lava damage ticking). The floor
            // only applies where the seabed is below the surface
            // (the beach ramp above WaterY keeps its own height,
            // so the drive up out of the lava is continuous).
            // Position-routed (WorldForX), like every other query
            // in this file — Terran/Vossk are untouched, because
            // over water the vehicle dives there, it never drives
            // on the surface. FollowAir already floors the same
            // way over the ocean (groundY = WaterY), so air and
            // ground agree. Stunt heights (1.1..200 m) and the
            // moon plain (350 m) are above WaterY, so the floor
            // can never catch them.
            if (WorldData.WorldForX(x) == WorldId.Void
                && OceanBuilder.IsOutsideLandRect(x, z)
                && ground < OceanBuilder.WaterY)
            {
                return OceanBuilder.WaterY;
            }
            // 2026-12-08 (build #266 — Water World): Water has no
            // land — SampleHeight answers phantom Terran-mirror
            // hills inside the land rect (up to ~+200 m) and
            // -30,000 m outside it, so a surfaced player would
            // stand on an invisible hill. The ground in Water is
            // the flat seabed (SeabedDepth, -30,000 m) — NOT the
            // water surface: a station deck when one applies
            // (y-aware, decks above the water never count), else
            // the seabed. This is the same reference Terran's
            // ocean already gets (GroundY does NOT floor at the
            // surface there — see the Void branch's note and
            // build #162): FollowAir's altitude reference still
            // floors at WaterY through its own overOcean rule,
            // and StallSurfaceY still floors a stall at WaterY,
            // so only the push-down floor changes.
            // 2026-12-08 (build #285 — Jesse: "in the water
            // world, the user should be able to dive down into
            // the water from anywhere"): the old branch returned
            // WaterY here, which made the surface impenetrable
            // everywhere in Water — FollowAir's descending floor
            // sat at WaterY + FlyMinAltitude (+1 m) and
            // FollowGround held a driver at exactly WaterY, so
            // the dive-entry check (y < WaterY) could never fire
            // and the player could never dive, from anywhere.
            // With the seabed as the ground, a flyer pushes
            // through the surface and converts to a dive, and a
            // driver sinks below the surface and converts the
            // next frame — the whole world acts like water.
            // The phantom hills are avoided because the seabed
            // is flat, not SampleHeight. Position-routed
            // (WorldForX), like the Void branch above — every
            // other world is untouched.
            if (WorldData.WorldForX(x) == WorldId.Water)
            {
                float deckY;
                if (OceanBuilder.TryDeckHeightAtY(x, z, y, out deckY)
                    && deckY < OceanBuilder.WaterY)
                {
                    return deckY;
                }
                return OceanBuilder.SeabedDepth;
            }
            return ground;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): GoF2-style autopilot. Called by
        /// TargetLockSystem when the player locks a station (AUTO).
        /// Player-only. The list is flown / driven / dived waypoint
        /// by waypoint (see UpdateAutopilot): the autopilot works
        /// in the mode it was engaged in — grounded it stays
        /// driving until a waypoint needs flight (sky pad, jump
        /// gate, air cruise point), flying stays flying, diving
        /// stays diving. A gate waypoint at <paramref name="gateIndex"/>
        /// (-1 when the route has none) advances only when the jump
        /// flips the space flag — <paramref name="gateExpectSpace"/>
        /// true means the outbound jump (expect IsInSpace), false
        /// the return jump (expect ground). Arrival lands the
        /// vehicle unless it is in space or diving. Only FRESH
        /// player input disengages it (see Update) — input already
        /// held at engagement is baselined away, so tapping DEST
        /// while still steering no longer drops it on the next
        /// frame; the player stays in charge.
        /// </summary>
        public void EngageAutopilot(Vector3[] waypoints, float arriveRadius,
            int gateIndex, bool gateExpectSpace, bool docking = false)
        {
            if (!IsPlayerVehicle || waypoints == null || waypoints.Length == 0)
            {
                return;
            }
            CancelStrategicAutopilot(false);
            autopilotWaypoints = waypoints;
            autopilotWaypointIndex = 0;
            autopilotGateIndex = gateIndex;
            autopilotGateExpectSpace = gateExpectSpace;
            autopilotGateWaitTimer = 0f;
            autopilotArriveRadius = Mathf.Max(5f, arriveRadius);
            autopilotActive = true;
            // 2026-12-01 (Jesse): auto-dock at 2x — remember
            // whether this route ends at a hangar/station; the
            // per-frame cruise flag is computed in UpdateAutopilot.
            autopilotDocking = docking;
            autopilotDockingCruise = false;
            autopilotSpaceDockFinalApproach = false;
            autopilotSpaceDockSpeedCap = 0f;
            // Build #381 / v373 piece B: any ordinary engagement
            // supersedes a planet approach — its speed ramp and
            // pitch allowance never leak into another route.
            // EngagePlanetApproach re-sets them after this call.
            planetApproachActive = false;
            planetApproachElapsed = 0f;
            planetApproachSpeedBleed = false;
            autopilotApproachActive = false;
            autopilotApproachSpeedCap = 0f;
            autopilotApproachWaypointIndex = -1;
            // 2026-12-01 (Jesse): snapshot the input baseline —
            // the disengage guard only fires on input that is NEW
            // relative to this (see FreshAutopilotInput). No takeoff
            // here any more: the first UpdateAutopilot frame decides
            // drive vs fly from the first waypoint (grounded +
            // ground waypoint = drive; air waypoint = take off).
            // Diving stays diving — the route's waypoints steer the
            // dive; a ground route exits the water at the beach and
            // the Update hook below takes off then.
            autopilotBaseSteerActive = Mathf.Abs(InputProvider.Steer) > AutopilotInputDeadZone;
            autopilotBaseThrottleActive = Mathf.Abs(InputProvider.Throttle) > AutopilotInputDeadZone;
            autopilotBaseBrake = InputProvider.Brake;
            autopilotBaseStop = InputProvider.Stop;
            autopilotBaseClimb = InputProvider.ClimbHeld;
            autopilotBaseDescend = InputProvider.DescendHeld;
            autopilotBaseDive = InputProvider.DiveHeld;
            autopilotBaseAscend = InputProvider.AscendHeld;
            autopilotBaseAltitudeUp = InputProvider.AltitudeUpHeld;
            autopilotBaseAltitudeDown = InputProvider.AltitudeDownHeld;
        }

        /// <summary>
        /// Build #381 / v373 piece B (Jesse): engage the planet
        /// approach run — autopilot straight at
        /// <paramref name="waypoint"/> (the locked neighbor
        /// disc's centre, far outside the space box; the flight
        /// clamps keep the ship inside this world's space while
        /// it closes) with speed ramping from the current speed
        /// to <paramref name="peakSpeed"/> over
        /// <paramref name="rampSeconds"/>. Same fresh-input
        /// disengage, same steering, as every autopilot run;
        /// SpaceEnvironment times the approach and loads the
        /// destination space at its end, so this run never
        /// "arrives" (arrive radius 5 m at a centre the clamps
        /// keep 1600+ m away).
        /// </summary>
        public void EngagePlanetApproach(Vector3 waypoint, float peakSpeed,
            float rampSeconds)
        {
            EngageAutopilot(new Vector3[] { waypoint }, 5f, -1, false);
            if (!autopilotActive)
            {
                return;
            }
            planetApproachActive = true;
            planetApproachStartSpeed = Mathf.Max(Speed,
                Data.TopSpeed * FlyCruiseFraction);
            planetApproachPeakSpeed = Mathf.Max(peakSpeed,
                planetApproachStartSpeed);
            planetApproachRampSeconds = Mathf.Max(0.1f, rampSeconds);
            planetApproachElapsed = 0f;
        }

        /// <summary>2026-11-30: drops the autopilot (player input,
        /// arrival, FLY tap, TargetLockSystem cycling off). The
        /// vehicle keeps its current speed and heading — it never
        /// brakes or snaps on disengage.</summary>
        public void DisengageAutopilot()
        {
            autopilotActive = false;
            autopilotVerticalDescent = false;
            autopilotDocking = false;
            autopilotDockingCruise = false;
            autopilotSpaceDockFinalApproach = false;
            autopilotSpaceDockSpeedCap = 0f;
            // Build #381 / v373 piece B: ending an approach run
            // fast arms the speed bleed (see the field note).
            if (planetApproachActive
                && Speed > Data.TopSpeed * FlyCruiseFraction)
            {
                planetApproachSpeedBleed = true;
            }
            planetApproachActive = false;
            planetApproachElapsed = 0f;
            autopilotApproachActive = false;
            autopilotApproachSpeedCap = 0f;
            autopilotApproachWaypointIndex = -1;
            autopilotBaseSteerActive = false;
            autopilotBaseThrottleActive = false;
            autopilotBaseBrake = false;
            autopilotBaseStop = false;
            autopilotBaseClimb = false;
            autopilotBaseDescend = false;
            autopilotBaseDive = false;
            autopilotBaseAscend = false;
            autopilotBaseAltitudeUp = false;
            autopilotBaseAltitudeDown = false;
            autopilotWaypoints = null;
            autopilotWaypointIndex = 0;
            autopilotGateIndex = -1;
            autopilotGateWaitTimer = 0f;
        }

        /// <summary>
        /// Build #381 / v373 piece B: planet-approach arrival
        /// settle — called by JumpGateSystem.TeleportInterWorld
        /// as the destination space loads (behind the loading
        /// screen). The approach ends at travel speed pitched up
        /// at the disc; arriving free-flying means cruise speed,
        /// level pitch, no bleed — never 240 m/s nose-up 280 m
        /// from the destination station.
        /// </summary>
        public void SettleForPlanetArrival()
        {
            planetApproachSpeedBleed = false;
            float cruise = Data.TopSpeed * FlyCruiseFraction;
            if (Speed > cruise)
            {
                Speed = cruise;
            }
            flyPitch = NearestLevelPitch(flyPitch);
            pitch = 0f;
            roll = 0f;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): the disengage test — true only on
        /// FRESH input, i.e. input that was NOT already held when
        /// the autopilot engaged (see the baseline snapshot in
        /// EngageAutopilot). An axis that was live at engagement
        /// stays "held" until it returns to neutral; a button that
        /// was down stays "held" until it is released. Only once
        /// an input has been released does going live again count
        /// as the player taking over. The player still disengages
        /// at once on any genuinely new input — the baseline only
        /// forgives what was already happening at engagement.
        /// </summary>
        private bool FreshAutopilotInput(float steer, float throttle, bool brake)
        {
            if (Mathf.Abs(steer) <= AutopilotInputDeadZone)
            {
                autopilotBaseSteerActive = false;
            }
            if (Mathf.Abs(throttle) <= AutopilotInputDeadZone)
            {
                autopilotBaseThrottleActive = false;
            }
            if (!brake)
            {
                autopilotBaseBrake = false;
            }
            if (!stopLatched)
            {
                autopilotBaseStop = false;
            }
            if (!InputProvider.ClimbHeld)
            {
                autopilotBaseClimb = false;
            }
            if (!InputProvider.DescendHeld)
            {
                autopilotBaseDescend = false;
            }
            if (!InputProvider.DiveHeld)
            {
                autopilotBaseDive = false;
            }
            if (!InputProvider.AscendHeld)
            {
                autopilotBaseAscend = false;
            }
            if (!InputProvider.AltitudeUpHeld)
            {
                autopilotBaseAltitudeUp = false;
            }
            if (!InputProvider.AltitudeDownHeld)
            {
                autopilotBaseAltitudeDown = false;
            }
            return (Mathf.Abs(steer) > AutopilotInputDeadZone && !autopilotBaseSteerActive)
                || (Mathf.Abs(throttle) > AutopilotInputDeadZone && !autopilotBaseThrottleActive)
                || (brake && !autopilotBaseBrake)
                || (stopLatched && !autopilotBaseStop)
                || (InputProvider.ClimbHeld && !autopilotBaseClimb)
                || (InputProvider.DescendHeld && !autopilotBaseDescend)
                || (InputProvider.DiveHeld && !autopilotBaseDive)
                || (InputProvider.AscendHeld && !autopilotBaseAscend)
                || (InputProvider.AltitudeUpHeld && !autopilotBaseAltitudeUp)
                || (InputProvider.AltitudeDownHeld && !autopilotBaseAltitudeDown);
        }

        /// <summary>
        /// Build #359: true when a final waypoint is a space
        /// station's dock centre — the current world's, or the
        /// transit destination's while a cross-world trip is
        /// still in its corridor leg. Matching the centre point
        /// itself (rather than a station-kind flag) covers every
        /// one of the 20 station zones, including any whose
        /// TownId classification is a ground twin, and excludes
        /// the moon pad, towns, sky/water/mine pads and gates,
        /// whose final waypoints are different points.
        /// </summary>
        private static bool IsSpaceStationDockWaypoint(Vector3 waypoint)
        {
            if ((waypoint - StationMaterials.StationDockPositionFor(
                    GameManager.CurrentWorld)).sqrMagnitude <= 1f)
            {
                return true;
            }
            return GalaxyTravel.InTransit
                && (waypoint - StationMaterials.StationDockPositionFor(
                    GalaxyTravel.TransitTo)).sqrMagnitude <= 1f;
        }

        /// <summary>
        /// 2026-11-30 autopilot steering (one frame): drives or
        /// flies to the current waypoint (grounded + ground
        /// waypoint = drive; air waypoint = take off), waits out a
        /// jump-gate leg, advances waypoints, and writes the steer
        /// / pitch / brake overrides. While airborne the stick's
        /// vertical axis IS pitch, so the pitch command rides the
        /// <paramref name="throttle"/> variable into the pitch
        /// block below; on the ground the same variable IS the
        /// drive throttle (see the driving branch). The speed
        /// itself is the normal auto-forward cruise (60% flying,
        /// 40% diving) — the autopilot never touches BOOST.
        /// </summary>
        private void UpdateAutopilot(float dt, ref float steer, ref float throttle, ref bool brake)
        {
            if (planetApproachActive)
            {
                planetApproachElapsed += dt;
            }
            if (autopilotWaypoints == null || autopilotWaypoints.Length == 0)
            {
                DisengageAutopilot();
                return;
            }
            // 2026-12-01 (Jesse): NO default to fly mode — the
            // takeoff decision moved below (after the waypoint is
            // known): grounded with a ground waypoint it stays
            // driving; a waypoint well above the terrain means the
            // route needs flight, so it takes off there.
            // Gate leg: the waypoint advances ONLY when the jump
            // flips the space flag. Flying through the ring fires
            // the jump (RequestJump); the teleport flips the flag
            // and the next waypoint is the dock / cruise point.
            // If the vehicle sits within 40 m of the gate for 5 s
            // without a jump (e.g. the 5 s jump cooldown), give up
            // rather than circling the gate forever.
            if (autopilotGateIndex >= 0 && autopilotWaypointIndex == autopilotGateIndex)
            {
                if (JumpGateSystem.IsInSpace == autopilotGateExpectSpace)
                {
                    autopilotWaypointIndex++;
                    autopilotGateIndex = -1;
                    autopilotGateWaitTimer = 0f;
                    if (autopilotWaypointIndex >= autopilotWaypoints.Length)
                    {
                        ArriveAutopilot();
                        return;
                    }
                }
                else
                {
                    Vector3 gate = autopilotWaypoints[autopilotWaypointIndex];
                    if (Vector3.Distance(transform.position, gate) < 40f)
                    {
                        autopilotGateWaitTimer += dt;
                        // 2026-12-25 (Jesse: none of the space
                        // gates working from the planet): wait
                        // 12 s, not 5 — the jump cooldown alone
                        // is 5 s, so giving up at 5 s could quit
                        // the same frame the gate became able
                        // to fire again.
                        if (autopilotGateWaitTimer > 12f)
                        {
                            DisengageAutopilot();
                            if (HUD.IsCreated)
                            {
                                HUD.Instance.ShowMessage(
                                    "Autopilot off — jump gate did not fire", 2.5f);
                            }
                            return;
                        }
                    }
                    else
                    {
                        autopilotGateWaitTimer = 0f;
                    }
                }
            }
            Vector3 wp = autopilotWaypoints[autopilotWaypointIndex];
            Vector3 toWp = wp - transform.position;
            float horizDist = new Vector2(toWp.x, toWp.z).magnitude;
            float dist3D = toWp.magnitude;
            bool isFinal = autopilotWaypointIndex == autopilotWaypoints.Length - 1;
            // Advance past intermediate waypoints: close in 3D, or
            // underneath a cruise point (horizontal < 30 m, height
            // within 60 m) — the vehicle never spirals trying to hit
            // a point directly overhead.
            // 2026-12-05 (build #121, Jesse — the galaxy map flew
            // him up to the jump gate in the sky, then flew away
            // instead of taking him to Vossk): NEVER the jump-gate
            // leg. The gate waypoint advances ONLY when the jump
            // flips the space flag (the gate-leg block above) — the
            // old proximity test advanced past it the first frame
            // the vehicle came within 40 m of the ring, before it
            // could fly through the r14 trigger, so the autopilot
            // abandoned the jump and flew on to the corridor
            // waypoint. Same rule the diving clause below already
            // had for its own case (a skipped gate flew the diver
            // to the space dock in ground space, where it pinned
            // at the ocean clamp forever); it now covers every
            // mode, because the gate is the only way to space.
            if (!isFinal && autopilotWaypointIndex != autopilotGateIndex)
            {
                if (dist3D < 40f || (horizDist < 30f && Mathf.Abs(toWp.y) < 60f)
                    // 2026-12-01: diving past a waypoint that sits
                    // above the water (the shore point of a drive-in
                    // water route, or the surface point of a fly-in
                    // one) — the diver can never climb to it, and
                    // chasing it would surface the vehicle back into
                    // fly mode. Skip ahead to the first submerged
                    // waypoint instead.
                    || (IsDiving && wp.y > OceanBuilder.WaterY))
                {
                    autopilotWaypointIndex++;
                    wp = autopilotWaypoints[autopilotWaypointIndex];
                    toWp = wp - transform.position;
                    horizDist = new Vector2(toWp.x, toWp.z).magnitude;
                    dist3D = toWp.magnitude;
                    isFinal = autopilotWaypointIndex == autopilotWaypoints.Length - 1;
                }
            }
            // Build #359 (Jesse — Kaamo Club circling): latch the
            // space-station final approach. The old profile ran
            // the 2x docking cruise until 80 m from a 25 m capture
            // sphere, then brake-creep; because yaw authority is
            // speedRatio, creep speed also meant creep turning,
            // with a minimum turn radius about the sphere's own
            // radius, and the 30° autopilot pitch cap could not
            // descend steeply enough to a tall station's centre.
            // A ship that missed the sphere therefore orbited it.
            // Latching across the space box (and staying latched
            // through any
            // overshoot) lets the speed cap, turn-authority floor
            // and steep pitch below guarantee capture instead.
            if (!autopilotSpaceDockFinalApproach && isFinal && autopilotDocking
                && JumpGateSystem.IsInSpace
                && dist3D <= AutopilotSpaceDockLatchDistance
                && IsSpaceStationDockWaypoint(wp))
            {
                autopilotSpaceDockFinalApproach = true;
            }
            if (autopilotSpaceDockFinalApproach)
            {
                // Piecewise cap: docking cruise beyond 500 m,
                // easing to cruise fraction at 240 m, then to
                // brake-creep at the arrive radius.
                float capFraction;
                if (dist3D >= AutopilotSpaceDockCruiseDistance)
                {
                    capFraction = FlyCruiseFraction * AutopilotDockingSpeedMultiplier;
                }
                else if (dist3D >= AutopilotSpaceDockSlowDistance)
                {
                    float cruiseT = (dist3D - AutopilotSpaceDockSlowDistance)
                        / (AutopilotSpaceDockCruiseDistance - AutopilotSpaceDockSlowDistance);
                    capFraction = Mathf.Lerp(
                        FlyCruiseFraction,
                        FlyCruiseFraction * AutopilotDockingSpeedMultiplier,
                        cruiseT);
                }
                else
                {
                    float approachT = Mathf.Clamp01(
                        (dist3D - autopilotArriveRadius)
                        / Mathf.Max(1f, AutopilotSpaceDockSlowDistance - autopilotArriveRadius));
                    capFraction = Mathf.Lerp(
                        FlyBrakeMinFraction, FlyCruiseFraction, approachT);
                }
                autopilotSpaceDockSpeedCap = Data.TopSpeed * capFraction;
            }
            // Build #381 (Jesse — arrival in ALL terrain at ANY
            // speed): generalized approach control. Every waypoint
            // that is not already under the space-station final
            // approach gets the same treatment once inside the
            // latch distance: a distance-based speed cap ending at
            // brake-creep at the capture radius (gate trigger /
            // final arrive radius), cruise fraction at an
            // intermediate pass-through. The cap is commanded in
            // the speed block and deliberately does not read the
            // speed slider — at 100% slider (2x on a docking
            // cruise) the old profile's turn radius was wider than
            // the capture radius and the ship orbited the gate /
            // destination; at 0% slider it never moved at all.
            // Latched per waypoint: an overshoot stays under
            // approach control instead of re-entering full cruise,
            // and a waypoint change re-arms the latch for the new
            // leg. Ground, sky, space, dive and mine all run this
            // same block — the mode only changes how the speed
            // block and pitch block consume the cap/steer/pitch.
            bool gateLeg = autopilotGateIndex >= 0
                && autopilotWaypointIndex == autopilotGateIndex;
            if (autopilotApproachWaypointIndex != autopilotWaypointIndex)
            {
                autopilotApproachActive = false;
                autopilotApproachSpeedCap = 0f;
                autopilotApproachWaypointIndex = autopilotWaypointIndex;
            }
            if (!autopilotApproachActive && !autopilotSpaceDockFinalApproach
                && dist3D <= AutopilotApproachLatchDistance)
            {
                autopilotApproachActive = true;
            }
            if (autopilotApproachActive)
            {
                float captureRadius = gateLeg
                    ? AutopilotGateCaptureRadius
                    : isFinal
                        ? autopilotArriveRadius
                        : AutopilotIntermediateCaptureRadius;
                float captureFloor = isFinal || gateLeg
                    ? FlyBrakeMinFraction
                    : FlyCruiseFraction;
                float capFraction;
                if (dist3D >= AutopilotApproachLatchDistance)
                {
                    capFraction = FlyCruiseFraction * AutopilotDockingSpeedMultiplier;
                }
                else if (dist3D >= AutopilotApproachSlowDistance)
                {
                    float cruiseT = (dist3D - AutopilotApproachSlowDistance)
                        / (AutopilotApproachLatchDistance - AutopilotApproachSlowDistance);
                    capFraction = Mathf.Lerp(
                        FlyCruiseFraction,
                        FlyCruiseFraction * AutopilotDockingSpeedMultiplier,
                        cruiseT);
                }
                else
                {
                    float approachT = Mathf.Clamp01(
                        (dist3D - captureRadius)
                        / Mathf.Max(1f, AutopilotApproachSlowDistance - captureRadius));
                    capFraction = Mathf.Lerp(
                        captureFloor, FlyCruiseFraction, approachT);
                }
                autopilotApproachSpeedCap = Data.TopSpeed * capFraction;
            }
            // Arrival: inside the final waypoint's radius.
            // 2026-12-01 (Jesse): high final waypoint (the sky
            // pad) — computed once here, used by the arrival
            // check below and by the auto-dock 2x cruise gate
            // further down.
            bool highFinalWaypoint = isFinal && !JumpGateSystem.IsInSpace && !IsDiving
                && wp.y - TerrainGenerator.SampleHeight(wp.x, wp.z) > AutopilotTakeoffMargin;
            // 2026-12-25 (Jesse: Void space gate keeps taking
            // him to the sky station instead of space): a
            // gate leg is NEVER a final arrival. EngageJumpgate
            // is a single waypoint, so isFinal was true at the
            // ring centre; if the jump was refused that frame
            // (cooldown/grace) ArriveAutopilot toggled fly off
            // at the ring, the ship fell 100 m onto the sky
            // station pad directly below the gate, and the
            // autopilot-arrival stamp auto-docked it there.
            // The gate leg above already advances only when
            // the jump flips the space flag (and gives up
            // after 5 s within 40 m, staying airborne), so
            // the arrival check must skip it entirely.
            if (isFinal && autopilotWaypointIndex != autopilotGateIndex
                && dist3D <= autopilotArriveRadius)
            {
                // 2026-12-01 (Jesse): sky pad — the final waypoint
                // is the disc centre 200 m up and this check is a
                // 3D sphere around it, so it used to fire while the
                // vehicle was still BELOW the disc; ArriveAutopilot
                // then toggled fly off and FollowGround dropped the
                // vehicle to the terrain underneath it, 200 m below
                // the zone, and it never docked. A final waypoint
                // well above the terrain (same test as the takeoff
                // decision above — the sky pad) only counts as
                // arrived once the vehicle is up at pad height: the
                // deck only counts in GroundY at y >= deckY - 0.5
                // (see TryDeckHeightAtY), so arriving any lower
                // would fall straight through it. While below the
                // pad the vehicle just keeps climbing — fall through
                // to the steering below, which pitches up toward
                // the waypoint. Space and diving arrivals are
                // untouched (no landing there; the dock / pad is
                // the destination).
                // 2026-12-26 (Jesse): a final waypoint on a
                // deck above the water (the oil rig deck at
                // 6 m, the sky pad) only counts as arrived up
                // at deck height and over the deck -- even
                // when highFinalWaypoint is false (terrain
                // sample within the takeoff margin, or the
                // vehicle arriving DIVING from underneath).
                // The 20 m rig arrive sphere used to catch
                // the vehicle below / beside the deck, arrival
                // toggled fly off there, and it plunged below
                // the water instead of docking at the rig.
                // While below the deck the route keeps flying
                // / surfacing toward the waypoint.
                bool deckPadAboveWater = OceanBuilder.TryDeckHeight(wp.x, wp.z, out float wpDeckY)
                    && Mathf.Abs(wpDeckY - wp.y) <= 0.5f
                    && wpDeckY > OceanBuilder.WaterY;
                bool arrived = (!highFinalWaypoint && !deckPadAboveWater)
                    || transform.position.y >= wp.y - 0.5f;
                // 2026-12-02 (build #38 — Jesse: autopilot cannot
                // dock at the Oil Rig from underneath): a high
                // final waypoint on a deck pad only counts as
                // arrived when the vehicle is OVER that deck. The
                // arrive sphere (25 m) is wider than the rig deck
                // (40 m across, 20 m half-size) and the sky disc
                // (18 m radius), so the sphere used to catch the
                // vehicle off-deck and ToggleFly landed it where
                // GroundY is the -30,000 m seabed (rig) or the
                // terrain 200 m below (sky pad), and FollowGround
                // plunged it — 37 plunges of 84 sim runs, worst
                // for slow ships, whose brake-creep turn radius
                // (top / turn / 1.5 = 34-37 m) is wider than the
                // deck. With the gate the spiral keeps flying
                // until it crosses the deck (or the player takes
                // over) instead of landing in the water. Ground
                // towns, the jump gate, mine and water arrivals
                // are untouched: their final waypoints sit on no
                // deck (see IsOverPadDeck).
                if (arrived && (highFinalWaypoint || deckPadAboveWater) && !IsOverPadDeck(wp))
                {
                    arrived = false;
                }
                if (arrived)
                {
                    ArriveAutopilot();
                    return;
                }
            }
            // 2026-12-01 (Jesse): drive vs fly, per waypoint.
            // Grounded and the current waypoint sits on the terrain
            // under it — a ground route's pad, shore point or mine
            // mouth — the vehicle stays driving (driving = true
            // below, which swaps the pitch command for a drive
            // throttle). A waypoint well above the terrain (sky
            // pad, jump gate, air cruise point) means this leg
            // needs flight: take off now (takeoff assist lifts to
            // the 14 m hover; the steering below takes over from
            // there). Flying stays flying, diving stays diving —
            // and a ground route that exits the water at the beach
            // takes off here on the next frame, as before.
            bool driving = false;
            if (!IsFlying && !IsDiving)
            {
                float wpTerrainY = TerrainGenerator.SampleHeight(wp.x, wp.z);
                if (wp.y - wpTerrainY > AutopilotTakeoffMargin)
                {
                    ToggleFly();
                }
                else
                {
                    driving = true;
                }
            }
            // Steer: heading toward the waypoint (proportional turn),
            // pitch from the elevation angle (clamped to the 30° fly
            // limit, so a climb is a steady spiral, never a stall).
            // Diving steers the same way in 3D — the dive pitch
            // block below reads the same throttle variable.
            float desiredHeading = Mathf.Atan2(toWp.x, toWp.z) * Mathf.Rad2Deg;
            float headingDiff = Mathf.DeltaAngle(heading, desiredHeading);
            // Build #359: the space-station final approach steers
            // twice as sharply for a given heading error, so a
            // tangent/orbiting pass is pulled back toward the
            // centre instead of holding a wide circle. Build #381:
            // the generalized approach steers the same way in
            // every mode.
            steer = Mathf.Clamp(
                headingDiff / (autopilotSpaceDockFinalApproach
                    || autopilotApproachActive || planetApproachActive ? 12f : 25f), -1f, 1f);
            float elevation = Mathf.Atan2(toWp.y, Mathf.Max(0.001f, horizDist)) * Mathf.Rad2Deg;
            // Build #359: pitchInput is in FlyMaxPitchAngle units
            // (the pitch block multiplies it back by 30°), so the
            // final approach's 80° cap is expressed as 80/30 here.
            // Build #381: generalized approach steep cap; planet
            // approach pitches to PlanetApproachMaxPitchAngle
            // (disc centre above space band). Others +-1 (30deg).
            float pitchLimit = planetApproachActive
                ? PlanetApproachMaxPitchAngle / FlyMaxPitchAngle
                : autopilotSpaceDockFinalApproach
                ? AutopilotSpaceDockMaxPitchAngle / FlyMaxPitchAngle
                : autopilotApproachActive
                    ? AutopilotApproachMaxPitchAngle / FlyMaxPitchAngle
                    : 1f;
            float pitchInput = Mathf.Clamp(
                elevation / FlyMaxPitchAngle, -pitchLimit, pitchLimit);
            // Creep in close to the destination (BRAKE = 10% creep
            // in the air, the same as holding BRAKE by hand) — final
            // waypoint only, so a gate approach never slows down
            // and loiters inside the ring.
            // Build #359: the latched final approach commands its
            // own distance-based speed cap in the speed block, so
            // the binary 80 m brake (and the 2x cruise outside it)
            // no longer applies to space-station docking. Build
            // #381: generalized approach cap / planet ramp
            // replace the binary brake the same way.
            brake = !autopilotSpaceDockFinalApproach && !autopilotApproachActive && !planetApproachActive
                && isFinal && dist3D < 80f;
            // 2026-12-01 (Jesse): auto-dock at 2x — the docking
            // run travels at twice the normal autopilot cruise
            // speed. The cruise flag is true only outside the
            // final 80 m creep (brake), and not while still
            // climbing to a high final waypoint (the sky pad:
            // the climb keeps its existing speed — only the
            // level close at pad height runs at 2x). The
            // post-arrival landing runs with the autopilot
            // disengaged, so it is never sped up. Read by
            // Update's speed block.
            autopilotDockingCruise = autopilotDocking && !brake
                && !autopilotSpaceDockFinalApproach
                && !autopilotApproachActive
                && !(highFinalWaypoint && transform.position.y < wp.y - 0.5f);
            // The controller flips the pitch input when
            // PauseMenu.InvertPitch is on (the player's stick
            // mapping) — negate here so the autopilot climbs and
            // descends correctly either way.
            throttle = PauseMenu.InvertPitch ? -pitchInput : pitchInput;
            // 2026-11-30 mine, 2026-12-01 driving autopilot:
            // grounded autopilot — on the ground the throttle
            // variable IS the drive throttle, and the pitch command
            // above would sit at ~0 for a level waypoint, so drive
            // it: full forward, easing to a creep inside 80 m of
            // the final waypoint. BRAKE stays off — on the ground
            // it stops the vehicle dead, and the arrival check (the
            // zone radius) would never be reached. This used to be
            // mine-only (ToggleFly was blocked underground then, so
            // the vehicle was always grounded there — build #68
            // allows flying in the mine now); it is now the general
            // ground-drive branch, and the mine tunnels are one
            // case of it.
            if (driving)
            {
                throttle = isFinal && dist3D < 80f ? 0.25f : 1f;
                brake = false;
            }
            // 2026-11-30 (Jesse): DIVE button, autopilot form —
            // vertical descent. When diving and the final waypoint
            // is (nearly) straight below (horizontal < 40 m, more
            // than 100 m down), stop flying forward and drop
            // straight down at the dive cruise speed instead of
            // yo-yoing at the 30° pitch cap. This is the water
            // station leg: the route puts a column waypoint over
            // the pad first (-150, -20, -950), then the pad itself
            // is the final waypoint below it — so from the column
            // the descent is a straight 10 km shaft. The flag is
            // read by Update's movement step; steer/throttle/brake
            // are zeroed here so the vehicle holds its heading and
            // level pitch while it drops. It only ever fires for
            // the water pad — every other final waypoint is above
            // the water or above the seabed, never 100 m below a
            // diving vehicle.
            autopilotVerticalDescent = false;
            if (IsDiving && isFinal && horizDist < 40f && toWp.y < -100f)
            {
                autopilotVerticalDescent = true;
                steer = 0f;
                throttle = 0f;
                brake = false;
            }
        }

        /// <summary>
        /// 2026-12-02 (build #38 — Jesse: autopilot cannot dock at
        /// the Oil Rig from underneath): true when the vehicle is
        /// over the deck the given final waypoint sits on — or when
        /// the waypoint sits on no deck at all, in which case the
        /// gate does not bite and the arrival is exactly today's.
        /// The waypoint is a deck pad when a deck sits under it at
        /// its height (the rig deck at 6 m, the sky pad at 200 m);
        /// ground towns, the jump-gate ring (300 m, no deck there),
        /// mine and water pads are not. The vehicle is over the pad
        /// when a deck sits under IT at the pad's height —
        /// TryDeckHeightAtY is y-aware, so a deck overhead does not
        /// count, and the bridge deck (6 m, at the rig's height)
        /// counts only for a vehicle actually standing over the
        /// bridge at the rig's doorstep, which lands on a deck at
        /// pad height inside the zone — no plunge either way.
        /// </summary>
        private bool IsOverPadDeck(Vector3 waypoint)
        {
            if (!OceanBuilder.TryDeckHeight(waypoint.x, waypoint.z, out float padDeckY)
                || Mathf.Abs(padDeckY - waypoint.y) > 0.5f)
            {
                return true;
            }
            return OceanBuilder.TryDeckHeightAtY(transform.position.x, transform.position.z,
                transform.position.y, out float deckY)
                && Mathf.Abs(deckY - waypoint.y) < 0.5f;
        }

        /// <summary>
        /// 2026-11-30: autopilot arrival. Lands the vehicle when it
        /// flew here on the ground (towns, rig, sky pad — the garage
        /// prompt is already showing, the zone trigger fired on
        /// entry); stays put when diving (water pad) or in space
        /// (dock), where there is no landing — except on the moon's
        /// landing plain, where the same gate as ToggleFly applies
        /// and arrival lands the vehicle.
        /// </summary>
        private void ArriveAutopilot()
        {
            bool wasFlying = IsFlying;
            DisengageAutopilot();
            // 2026-11-30 (Jesse): stamp the arrival — GarageZone
            // auto-docks on it (see LastAutopilotArrivalTime).
            LastAutopilotArrivalTime = Time.time;
            if (wasFlying && (!JumpGateSystem.IsInSpace
                || SpaceEnvironment.IsOverMoonLandingPlain(transform.position)))
            {
                ToggleFly();
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Arrived — autopilot off", 2f);
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): DEST / AUTO from underwater — true
        /// while the autopilot is engaged and its CURRENT waypoint
        /// needs the air. FollowDive surfaces on it: the diver
        /// climbs to the ceiling and switches to fly mode instead
        /// of relying on the pitch alone — the pitch block zeroes
        /// the climb input within 0.05 m of the ceiling, so on a
        /// shallow climb flyPitch can ease to 0 right there and
        /// strand the vehicle just under the surface with the
        /// autopilot still commanding climb. The rule is the
        /// waypoint's, not the mode's: the current waypoint must
        /// sit above the water AND the route must stay in the air
        /// after it (final waypoint, or a next leg that is also
        /// above water — the jump gate before the space dock). A
        /// water route's surface / shore point fails the second
        /// half (its next waypoint is the submerged column), so a
        /// diver on a water route never surfaces for it — the
        /// dive-skip passes it instead. Manual diving (no
        /// autopilot) never wants air; NPCs never have one.
        /// </summary>
        private bool AutopilotWantsAir()
        {
            if (!autopilotActive || autopilotWaypoints == null || autopilotWaypoints.Length == 0)
            {
                return false;
            }
            int index = Mathf.Clamp(autopilotWaypointIndex, 0, autopilotWaypoints.Length - 1);
            if (autopilotWaypoints[index].y <= OceanBuilder.WaterY)
            {
                return false;
            }
            if (index + 1 >= autopilotWaypoints.Length)
            {
                return true;
            }
            return autopilotWaypoints[index + 1].y > OceanBuilder.WaterY;
        }

        public void SetExternalInput(float steer, float throttle, bool brake)
        {
            useExternalInput = true;
            externalSteer = Mathf.Clamp(steer, -1f, 1f);
            externalThrottle = Mathf.Clamp(throttle, -1f, 1f);
            externalBrake = brake;
        }

        public void ClearExternalInput()
        {
            useExternalInput = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Data == null)
            {
                return;
            }

            float steer;
            float throttle;
            bool brake;
            if (useExternalInput)
            {
                steer = externalSteer;
                throttle = externalThrottle;
                brake = externalBrake;
            }
            else
            {
                steer = InputProvider.Steer;
                throttle = InputProvider.Throttle;
                brake = InputProvider.Brake;
            }

            // 2026-11-30 (Jesse): STOP — tap toggle, full stop in
            // every mode (speed block below). Player only: NPCs /
            // raiders run on external input and never read it, and
            // it is ignored while external input drives the vehicle.
            stopLatched = IsPlayerVehicle && !useExternalInput && InputProvider.Stop;
            // 2026-11-30 (Jesse): resume — any move input (stick
            // steer / throttle past the dead zone, climb / descend,
            // dive / ascend) or BOOST clears the STOP latch, so one
            // tap stops the vehicle and it stays stopped until the
            // player drives again. Same dead zone as the autopilot
            // disengage (0.2). The local is cleared too, so the
            // speed block later in this frame already sees the
            // resume — no one-frame lag. (Editor B is a momentary
            // hold, not a latch, so clearing here just re-reads
            // true next frame while B is down — correct there.)
            if (stopLatched && (Mathf.Abs(steer) > 0.2f || Mathf.Abs(throttle) > 0.2f
                || InputProvider.BoostHeld
                || InputProvider.ClimbHeld || InputProvider.DescendHeld
                || InputProvider.DiveHeld || InputProvider.AscendHeld
                || InputProvider.AltitudeUpHeld || InputProvider.AltitudeDownHeld))
            {
                MobileControls.ClearStopLatch();
                stopLatched = false;
            }

            // Garage UI open pauses driving input only (§3); destroyed
            // vehicles do not drive. (Time.timeScale == 0 in the pause
            // menu already yields dt == 0 above.)
            // W6 integration fix (DESIGN.md §6): driving input is also
            // zeroed while a story dialogue is showing, same pattern as
            // the garage-open guard — the joystick must not drive the
            // vehicle while the player is reading/advancing dialogue.
            bool inputBlocked = (health != null && health.Destroyed) ||
                (GarageUI.Instance != null && GarageUI.Instance.IsOpen) ||
                DialogueUI.IsDialogueOpen ||
                // Build #392: the sky-ceiling YES/NO prompt holds
                // the ship (brake, no pitch/steer) until answered.
                skyCeilingPromptOpen ||
                // 2026-12-25 (Jesse): the station-departure
                // sequence flies the ship out itself; input
                // returns at the exit point.
                IsStationDeparting;
            // 2026-12-30 (Jesse): STEALTH stays usable while
            // story / pirate dialogue is showing, as long as a
            // stealth (cloak) device is equipped -- dialogue is
            // deliberately NOT in this gate, unlike inputBlocked
            // above (driving still stays blocked while reading).
            // Destroyed / garage / sky-ceiling prompt / station
            // departure still block it; TryActivateCloak itself
            // gates on a fitted cloak, not already cloaked, and
            // not recharging. The STEALTH button already shows
            // whenever a cloak is fitted (MobileControls poll)
            // and sits above the dialogue panel, so it stays
            // visible and tappable over the dialogue.
            bool stealthBlocked = (health != null && health.Destroyed) ||
                (GarageUI.Instance != null && GarageUI.Instance.IsOpen) ||
                skyCeilingPromptOpen ||
                IsStationDeparting;
            if (inputBlocked)
            {
                steer = 0f;
                throttle = 0f;
                brake = true;
            }
            // Build #416 (Jesse): while the user flies the
            // Liberator, the ship flies DEFENSIVE maneuvers
            // itself — a hard weave at cruise throttle with a
            // barrel roll every few seconds (flying only;
            // on the ground/water it weaves at cruise). The
            // stick is on the missile, not the ship. When
            // the Liberator is destroyed this stops and the
            // user is back in control. Weave/roll rates are
            // Jewel's calls.
            else if (IsPlayerVehicle && !useExternalInput
                && Missile.GuidingLiberator)
            {
                steer = Mathf.Sin(Time.time * 1.6f) * 0.9f;
                throttle = 0.65f;
                brake = false;
                if (Mathf.Repeat(Time.time, 4f) < dt)
                {
                    TryStartBarrelRoll();
                }
            }

            // Build #464: strategic autopilot drive + fresh-input
            // cancel (input already held at engagement is baselined).
            if (StrategicAutopilotActive && IsPlayerVehicle
                && !useExternalInput && !inputBlocked
                && !Missile.GuidingLiberator)
            {
                bool freshSteer = Mathf.Abs(steer) > 0.2f
                    && !strategicBaseSteer;
                bool freshThrottle = Mathf.Abs(throttle) > 0.2f
                    && !strategicBaseThrottle;
                if (Mathf.Abs(steer) <= 0.2f) { strategicBaseSteer = false; }
                if (Mathf.Abs(throttle) <= 0.2f) { strategicBaseThrottle = false; }
                if (freshSteer || freshThrottle || brake
                    || InputProvider.BoostHeld
                    || (IsDiving && (InputProvider.DiveHeld
                        || InputProvider.AscendHeld)))
                {
                    CancelStrategicAutopilot(true);
                }
                else
                {
                    UpdateStrategicAutopilot(dt,
                        ref steer, ref throttle, ref brake);
                }
            }

            // v5: FLY toggle (edge, player only, not while input is blocked).
            if (IsPlayerVehicle && !inputBlocked && InputProvider.FlyPressed)
            {
                // 2026-11-30 autopilot: a FLY tap is the player
                // taking over — drop the autopilot, then toggle.
                DisengageAutopilot();
                // 2026-12-05 (build #141 — Jesse: stall on
                // FLY-off): a FLY tap DURING a stall is the save —
                // cancel the stall first, then ToggleFly re-engages
                // flight (takeoff assist, 14 m hover).
                if (stallActive)
                {
                    // Build #379 / v371 (Jesse): FLY during a DRIVE
                    // descent cancels the descent and resumes
                    // flying (ToggleFly below re-engages flight;
                    // MobileControls stands its DRIVE sequence
                    // down on the tap / the flying takeover).
                    bool wasDriveDescent = driveDescentActive;
                    CancelStall();
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage(
                            wasDriveDescent
                                ? "Descent cancelled — flying again"
                                : "Stall recovered — flying again",
                            2f);
                    }
                }
                bool wasFlying = IsFlying;
                ToggleFly();
                // FLY-off while airborne stalls: the lift is cut
                // and the vehicle descends in a controlled
                // auto-landing (StartStall). wasFlying
                // is the guard — a takeoff (was grounded), a dive
                // surfacing (was diving), and the space refusal
                // (ToggleFly returned early, still flying) all
                // read false here and never stall. DRIVE's landing
                // and the autopilot's landing call ToggleFly
                // directly, never through this site, so controlled
                // landings never stall. 2026-12-05 (Jesse): the
                // stall NEVER applies in space — only in the air.
                // Over the moon landing plain ToggleFly allows the
                // landing, but the stall stays off there too, so
                // FLY-off over the plain is the gentle pre-#141
                // FollowGround landing again.
                if (wasFlying && !IsFlying && !IsDiving && !JumpGateSystem.IsInSpace)
                {
                    StartStall();
                }
            }

            // 2026-12-01 (Jesse): barrel roll — one tap while
            // flying spins one full 360° roll (TryStartBarrelRoll
            // gates on flying + not already rolling, so taps on
            // the ground, while diving, or mid-roll do nothing).
            // The roll is a visual maneuver, not a takeover: the
            // autopilot stays engaged and the flight path never
            // changes.
            if (IsPlayerVehicle && !inputBlocked && InputProvider.RollPressed)
            {
                TryStartBarrelRoll();
            }

            // 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
            // radials): one maneuver-request edge from the radials
            // (InputProvider.ManeuverRequested carries the kind the
            // player picked; Barrel dispatches to the untouched
            // TryStartBarrelRoll). Same guards as the roll: player,
            // flying, not diving, no maneuver running — all inside
            // TryStartManeuver. The maneuver is a visual / driving
            // takeover, not an autopilot drop: the autopilot stays
            // engaged (its steer is zeroed while the maneuver runs)
            // and resumes when the maneuver ends.
            if (IsPlayerVehicle && !inputBlocked)
            {
                SpecialManeuver requested = InputProvider.ManeuverRequested;
                if (requested != SpecialManeuver.None)
                {
                    TryStartManeuver(requested);
                }
            }

            // 2026-12-01 (Jesse): stealth cloak — one tap with a
            // cloak device fitted turns the vehicle invisible for
            // the item's GoF2 duration (TryActivateCloak gates on
            // fitted / not already cloaked / not recharging).
            if (IsPlayerVehicle && !stealthBlocked && InputProvider.StealthPressed)
            {
                TryActivateCloak();
            }

            // 2026-12-01 (Jesse): cloak timers — ticks every frame
            // for the player vehicle only (NPC controllers are
            // disabled and never reach Update). Ends the cloak at
            // the garage door or on destruction; the timers are
            // not gated on inputBlocked, so a cloak started before
            // a dialogue still runs its course.
            if (IsPlayerVehicle)
            {
                UpdateCloak(dt);
            }

            // 2026-11-30 autopilot (Jesse): GoF2-style auto-flight
            // to a locked station. The override runs here, right
            // after input is read and blocked, so every consumer
            // below (pitch, boost, speed, heading) sees the
            // autopilot's steer / pitch / brake as if the player
            // had given them — nothing downstream knows the
            // difference. Only FRESH player input disengages it at
            // once (see FreshAutopilotInput): input already held
            // when it engaged is baselined away, so tapping DEST
            // while still steering no longer drops it. A blocked
            // frame drops it too — garage open or destroyed — but
            // NOT a story dialogue any more: the world keeps
            // running while the player reads, and the car driving
            // itself there is the point (dropping it made DEST
            // "sometimes not work" whenever a dialogue was
            // showing). Disengage never brakes or snaps — the
            // vehicle keeps its speed and heading, and the player
            // just drives.
            if (autopilotActive)
            {
                bool autopilotBlocked = (health != null && health.Destroyed) ||
                    (GarageUI.Instance != null && GarageUI.Instance.IsOpen);
                if (autopilotBlocked)
                {
                    DisengageAutopilot();
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Autopilot off", 1.5f);
                    }
                }
                else if (FreshAutopilotInput(steer, throttle, brake))
                {
                    DisengageAutopilot();
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Autopilot off", 1.5f);
                    }
                }
                else
                {
                    UpdateAutopilot(dt, ref steer, ref throttle, ref brake);
                }
            }

            // 2026-12-03 (build #60 — Jesse: water effects in
            // space): a dive must never survive in space. A dive
            // that reaches a gate / Kahdor / load without being
            // cleared (JumpGateSystem never called ExitDiveToFly)
            // would otherwise keep FollowDive clamping y to the
            // trench floor 30 km under the moon. Any dive state
            // in space exits to fly here, before the entry checks
            // and before FollowDive runs — the space fly band
            // then holds y 60–500 m. Player only: IsInSpace is
            // the player's flag, and NPCs never go to space.
            if (IsPlayerVehicle && IsDiving && JumpGateSystem.IsInSpace)
            {
                ExitDiveToFly();
            }

            // 2026-12-05 (build #146 — Void homeworld): a dive
            // must never survive in the Void either. Travel
            // (gate / Kahdor) already clears dives on arrival, so
            // this is a safety net only — if any path ever leaves
            // the player diving in Void, surface it to flight
            // here, before the entry checks and before FollowDive
            // runs, the same shape as the space guard above.
            // 2026-12-06 (build #186 — Martian Prime): the same
            // safety net for Mars — a dive can never start there
            // (no water), so a diving player in Mars is always a
            // stale state.
            if (IsPlayerVehicle && IsDiving
                && (GameManager.CurrentWorld == WorldId.Void
                    || GameManager.CurrentWorld == WorldId.Mars))
            {
                ExitDiveToFly();
            }

            // 2026-12-05 (build #162 — Jesse: fly below the lava
            // in the Void): the "No diving in the Void" refusal
            // toast that used to live here is gone. Descending
            // through the lava is now legitimate sub-lava flight
            // (FollowAir's floor is the seabed under the plane),
            // so the toast would have fired on every descent and
            // its premise — the dive is refused — no longer
            // describes what happens. The dive itself is still
            // impossible: both entry branches below stay gated
            // on the world, DIVE/ASCEND stay hidden in Void
            // (MobileControls poll), and the ExitDiveToFly safety
            // net above still surfaces any dive that ever
            // survives into Void. A driver on the lava surface
            // never reaches this either — driving sits at
            // y = WaterY, and IsInOcean needs y < WaterY — so
            // driving on lava stays driving, with damage
            // ticking in the surface layer.

            // 2026-11-29: dive entry + fly-to-dive conversion (player
            // and NPCs/raiders alike — they share this controller).
            // Flying into the water converts to dive; driving into
            // water deep enough to submerge switches to dive mode.
            // 2026-11-30 mine (underground world): GATED — the mine
            // floor is y -500 with z < -700 in the south tunnels,
            // which satisfies IsInOcean (z < ShoreZ && y < WaterY)
            // even though there is no water down here. Without this
            // gate a driving player in a southern tunnel would be
            // thrown into dive mode. NPCs/raiders never go
            // underground, so the gate costs them nothing.
            // 2026-12-05 (build #141): gated on !stallActive —
            // a stalling vehicle must NOT convert to a dive on
            // the way down; the stall owns the descent and the
            // surface landing switches it to drive mode
            // (build #328). (The flying branch
            // cannot fire during a stall — IsFlying is already
            // false — but it is gated for the same reason.)
            // 2026-12-05 (build #146 — Void homeworld): both
            // branches are ALSO gated on CurrentWorld != Void —
            // there is no diving in the Void (the seas are lava).
            // Flying into lava stays flying (and takes lava
            // damage); driving into lava stays driving on the
            // lava surface (GroundY floors it there). Terran and
            // Vossk dive entry is unchanged.
            // 2026-12-06 (build #186 — Martian Prime): no diving
            // on Mars either — there is no water to dive into.
            if (!MineGateway.IsUnderground
                && !stallActive
                && GameManager.CurrentWorld != WorldId.Void
                && GameManager.CurrentWorld != WorldId.Mars
                && IsFlying && OceanBuilder.IsInOcean(transform.position))
            {
                IsFlying = false;
                IsDiving = true;
                // 2026-12-10 (build #334): keep the equivalent
                // attitude instead of snapping level — a vehicle
                // looping down into the water keeps its nose
                // attitude and the dive control eases it level
                // from there. A no-op for normal flight
                // (|flyPitch| <= 30°).
                flyPitch = Mathf.DeltaAngle(0f, flyPitch);
                flyTakeoffAssist = false;
                // 2026-12-01 (Jesse): splash — flying into the
                // water. Player only, once per transition (this
                // branch fires on the single frame the mode flips).
                // A hill jump ends here too: the vehicle is in the
                // water now, not in the air over land.
                airJumping = false;
                airJumpVy = 0f;
                loopActive = false;
                loopIndex = -1;
                ClearStuntAir();
                if (IsPlayerVehicle)
                {
                    AudioManager.PlaySplashIn();
                }
            }
            else if (!MineGateway.IsUnderground
                && !stallActive
                && GameManager.CurrentWorld != WorldId.Void
                && GameManager.CurrentWorld != WorldId.Mars
                && !IsFlying && !IsDiving
                && (OceanBuilder.IsInOcean(transform.position)
                    // 2026-12-08 (build #285 — Water World): a
                    // driver ON the surface in Water (y == WaterY)
                    // must dive too — there is no land to drive on,
                    // and FollowGround's ground is the seabed, so
                    // without this the driver would plunge toward
                    // -30,000 m for a frame before the strict
                    // y < WaterY test could fire. Surface-inclusive
                    // here only; IsInOcean stays strict everywhere
                    // else (fishing, sonar, the flying branch).
                    || (WorldData.WorldForX(transform.position.x) == WorldId.Water
                        && transform.position.y <= OceanBuilder.WaterY))
                // 2026-12-05 (build #133 — Jesse: water stunts):
                // a hydroplaning vehicle does not submerge — the
                // skim holds it on the surface (see Hydroplane).
                // When the run ends over deep water, the next
                // frame dives it, like stopping planing.
                && maneuverKind != SpecialManeuver.Hydroplane)
            {
                float seabed = TerrainGenerator.SampleHeight(transform.position.x, transform.position.z);
                // 2026-12-08 (build #266 — Water World): a surface
                // driver in Water can always dive — the phantom
                // Terran-mirror hills inside the land rect would
                // otherwise fail the depth check (seabed reads
                // above the waterline there) and block diving over
                // the phantom land.
                if (WorldData.WorldForX(transform.position.x) == WorldId.Water
                    || seabed < OceanBuilder.WaterY - DiveSubmergeDepth)
                {
                    IsDiving = true;
                    flyPitch = 0f;
                    // 2026-12-01 (Jesse): splash — driving into
                    // water deep enough to submerge (same one-shot
                    // rule as the flying entry above; a jump over
                    // the shoreline lands in the water and dives
                    // on the next frame, so it splashes on entry
                    // exactly like driving in).
                    airJumping = false;
                    airJumpVy = 0f;
                    loopActive = false;
                    loopIndex = -1;
                    ClearStuntAir();
                    if (IsPlayerVehicle)
                    {
                        AudioManager.PlaySplashIn();
                    }
                }
            }
            // 2026-12-05 (build #146 — Void homeworld): lava
            // damage — player only, Void only (LavaDamage owns
            // the world/test and the 30 s drain). Runs every
            // frame, right after the dive-entry checks, so a
            // flyer dipping into the lava and a driver on the
            // lava surface both start draining on the same frame
            // they touch it. NPCs never reach this (player-only
            // call — their controller shares Update, but the
            // tick is gated here, not in LavaDamage).
            if (IsPlayerVehicle)
            {
                LavaDamage.Tick(this, health, dt);
            }
            // Build #451 (Jesse): new GroundFire gear effects
            // (driving + sky/space/underwater), read once per
            // frame, player only; NPCs get zeros. The current
            // slot set matches the environment (sky = Ground
            // set), so one read serves every mode.
            EquipmentEffects.Effects groundDrive = IsPlayerVehicle
                ? EquipmentEffects.GroundDrivingForCurrentVehicle()
                : new EquipmentEffects.Effects();
            bool flying = IsFlying;
            bool diving = IsDiving;
            // Diving behaves like flying for speed, pitch and exhaust
            // (auto-forward, stick = pitch, no off-road penalty).
            bool airborne = flying || diving;

            // 2026-11-30 (Jesse): DIVE / ASCEND — straight vertical
            // movement while diving, at the dive speed-slider fraction
            // of top speed (0.4 by default, the old dive cruise rate —
            // same fraction the pitch dive cruises at).
            // +1 = ascend, -1 = dive, 0 = normal pitch dive.
            // Manual: the touch DIVE / ASCEND buttons (editor: X /
            // C, via InputProvider). Autopilot: the vertical-descent
            // leg UpdateAutopilot flags (water-station route).
            // Dive-only — on the ground or in the air the buttons
            // do nothing. The vehicle holds its heading and levels
            // its pitch while moving vertically (the pitch block
            // below sees no throttle input, so flyPitch eases to 0);
            // steering still turns the vehicle in place, so the
            // descent column can be aimed. The limits are the same
            // as the pitch dive — DiveFloorY below, the surface
            // above — enforced by FollowDive's clamp, and the dive
            // has two exits: the FollowDive seabed check (driving
            // up the beach) and, since 2026-11-30, surfacing —
            // ascending to the ceiling in open water switches fly
            // mode on (FollowDive).
            float verticalDive = 0f;
            // Build #496 (Jesse): ASCEND / DIVE double-tap tap
            // tracking, the sky PITCH pattern (build #445)
            // underwater. Raw direction is the player's own
            // buttons only: DIVE (DiveHeld) and the ASCEND
            // button itself (AscendButtonHeld — NOT AscendHeld,
            // which also carries DRIVE's automated surfacing
            // hold; that hold must never read as a tap). DIVE
            // keeps its existing priority when both are held.
            // Tracking runs only in manual dive: autopilot /
            // strategic autopilot / a maneuver / leaving the
            // dive clear the depth hold and the tap state, so
            // none of it carries across. Input-blocked frames
            // (garage / dialogue) pause tracking without faking
            // a release, and the hold itself survives them (the
            // leveling slew pauses in the heading step).
            float rawDiveButtonInput = 0f;
            bool diveTapTracking = IsPlayerVehicle && diving
                && maneuverTimer <= 0f && !autopilotActive
                && !StrategicAutopilotActive;
            if (!diveTapTracking)
            {
                ClearDiveDepthHold();
                ResetDiveButtonTapTracking();
            }
            else if (!inputBlocked)
            {
                if (InputProvider.DiveHeld)
                {
                    rawDiveButtonInput = -1f;
                }
                else if (InputProvider.AscendButtonHeld)
                {
                    rawDiveButtonInput = 1f;
                }
                if (rawDiveButtonInput != diveButtonHeldDirection)
                {
                    float diveNow = Time.time;
                    if (diveButtonHeldDirection != 0f
                        && !diveButtonPressConsumed)
                    {
                        diveLastTapDirection =
                            diveButtonHeldDirection;
                        diveLastTapReleaseTime = diveNow;
                        diveLastTapDuration = diveNow
                            - diveButtonPressTime;
                    }
                    diveButtonPressConsumed = false;
                    if (rawDiveButtonInput != 0f)
                    {
                        bool diveDoubleTap =
                            diveLastTapDirection
                                == rawDiveButtonInput
                            && diveLastTapDuration
                                <= DiveDepthTapMaxDuration
                            && diveNow - diveLastTapReleaseTime
                                <= DiveDepthDoubleTapWindow;
                        diveButtonPressTime = diveNow;
                        if (diveDoubleTap)
                        {
                            // Level the depth: lock Y where the
                            // second press landed and slew the
                            // nose to the yaw-only level attitude
                            // at the current nose heading (a
                            // near-vertical nose keeps the heading
                            // readout — LevelForDocking pattern).
                            // The press is consumed, so holding
                            // it cannot ascend/dive.
                            Vector3 diveNose = diveOrientationValid
                                ? diveOrientation * Vector3.forward
                                : transform.forward;
                            float diveLevelHeading = heading;
                            if (Mathf.Abs(diveNose.y) < 0.98f)
                            {
                                diveLevelHeading = Mathf.Repeat(
                                    Mathf.Atan2(diveNose.x, diveNose.z)
                                        * Mathf.Rad2Deg, 360f);
                            }
                            diveDepthLevelTarget = Quaternion.Euler(
                                0f, diveLevelHeading, 0f);
                            diveDepthHoldY = transform.position.y;
                            diveDepthHoldActive = true;
                            diveDepthLeveling = true;
                            diveButtonPressConsumed = true;
                            diveLastTapDirection = 0f;
                        }
                        else
                        {
                            // Any other fresh press is the player
                            // taking the vertical back: the depth
                            // hold ends and the press moves
                            // vertically as normal below.
                            ClearDiveDepthHold();
                        }
                    }
                    diveButtonHeldDirection = rawDiveButtonInput;
                }
            }
            // 2026-12-05 (build #133): no vertical input while a
            // maneuver runs — the maneuver owns the vertical (the
            // pitch block below is gated the same way), so the
            // autopilot's descent leg and the held DIVE / ASCEND
            // buttons cannot fight a ballast blow or a breach.
            // Air / ground maneuvers never run while diving, so
            // this only ever bites on water maneuvers.
            if (IsPlayerVehicle && diving && !inputBlocked && maneuverTimer <= 0f)
            {
                if (diveButtonPressConsumed
                    && rawDiveButtonInput != 0f)
                {
                    // Build #496: the double-tap's second press
                    // is consumed by the depth leveling — no
                    // vertical movement while it is held.
                    verticalDive = 0f;
                }
                else if (InputProvider.DiveHeld)
                {
                    verticalDive = -1f;
                }
                else if (InputProvider.AscendHeld)
                {
                    verticalDive = 1f;
                }
                else if (autopilotActive && autopilotVerticalDescent)
                {
                    verticalDive = -1f;
                }
                if (verticalDive != 0f && diveDepthHoldActive
                    && rawDiveButtonInput == 0f)
                {
                    // Build #496: vertical movement with no
                    // player button held is DRIVE's automated
                    // ascent — it ends the depth hold and
                    // surfaces as before. (A player press clears
                    // the hold in the tap tracking above; the
                    // autopilot descent leg never reaches here
                    // with a hold, the tracking gate cleared it.)
                    ClearDiveDepthHold();
                }
            }
            // STOP latched: no vertical movement either — hold depth.
            // (Speed is already 0 below, so the vertical move would
            // be zero anyway; this keeps verticalDive honest for
            // anything reading it.)
            if (stopLatched)
            {
                verticalDive = 0f;
            }

            // 2026-12-11 (build #337 — Jesse): ALT UP / ALT DOWN —
            // straight vertical climb / descend while flying,
            // independent of pitch (the nose keeps whatever attitude
            // the stick gives it; this only adds vertical velocity
            // in the movement step below, at AltitudeButtonSpeed).
            // 2026-12-11 (build #342 — Jesse): SPACE ONLY. In the
            // sky the same physical pair is PITCH UP / PITCH DOWN
            // and is read by the pitch block below instead, so no
            // altitude velocity is added there. Flight-only: not
            // while driving, diving, underground in the mine,
            // blocked, stopped, on autopilot (a fresh press
            // disengages it first — see FreshAutopilotInput), or
            // while a maneuver owns the vehicle. The limits are
            // FollowAir's existing space-band clamp (60-500 m, moon
            // floor included), applied after the move, so holding a
            // button at a limit just holds there.
            float verticalFly = 0f;
            // Build #390 (382, GoF2 reference): ALT UP / ALT DOWN
            // no longer add straight vertical velocity in manual
            // space — GoF2 has no collective; up/down is stick
            // pitch and velocity is along the nose only. The pair
            // is inert in space (labels are MobileControls'; the
            // sky PITCH pair is unchanged).
            if (false && IsPlayerVehicle && flying && !diving && !inputBlocked
                && !stopLatched && !autopilotActive && maneuverTimer <= 0f
                && JumpGateSystem.IsInSpace && !MineGateway.IsUnderground)
            {
                if (InputProvider.AltitudeUpHeld)
                {
                    verticalFly = 1f;
                }
                else if (InputProvider.AltitudeDownHeld)
                {
                    verticalFly = -1f;
                }
                if (verticalFly != 0f)
                {
                    flyTakeoffAssist = false;
                }
            }

            // 2026-12-03 (build #82): advance the special maneuver
            // (if any) — right after input/autopilot, before the
            // pitch / speed / heading blocks, so the maneuver's
            // outputs (yaw rate, pitch target, roll angle, speed
            // override, lateral speed) are what those blocks see.
            // The maneuver zeroes the steering (player + autopilot)
            // while it runs; the autopilot itself stays engaged.
            AdvanceManeuver(dt, ref steer);

            // 2026-11-29 (Jesse): fly pitch changes the VEHICLE'S
            // ANGLE — the move stick's vertical axis pitches the
            // nose (push up = nose up, pull down = nose down) and
            // climb/descent follows from the pitch (vertical speed
            // = forward speed x sin(pitch), applied in the movement
            // step below). Editor-only PageUp/PageDown still work
            // as climb/descend (full pitch up/down). The pause
            // menu's "Invert pitch" option flips the mapping.
            // 2026-12-10 (build #334 — Jesse: full vertical
            // flight): manual flight became RATE control — holding
            // the stick pitched the nose continuously at
            // FlyPitchLoopRate through a full 360° vertical loop.
            // 2026-12-11 (build #342 — Jesse): SKY / SPACE SPLIT.
            // Sky: the stick is back to its original function
            // (position = target pitch, capped at ±30°, centred =
            // level) and the PITCH UP / PITCH DOWN buttons own the
            // 360° loop while held. Space: unchanged — stick rate
            // control loops 360°, centred eases to the nearest
            // level, and the pair stays ALT UP / ALT DOWN above.
            // The mine band keeps the build-#334 stick loop (not
            // part of the request; the pair never shows there).
            // Build #380 (Jesse, pitch hold): centred stick
            // holds flyPitch in SPACE — the centred ease there
            // is superseded for manual flight. Build #381
            // (Jesse): sky reverted to the centred ease above
            // (pitch levels back out in the sky, holds only in
            // space). Autopilot, mine, dive, input-blocked and
            // STOP still ease level everywhere.
            // Diving and the autopilot keep the old 30°
            // target-angle control below. Input blocked (dialogue /
            // garage / destroyed) also eases level — the vehicle
            // hovers instead of cruising. 2026-12-03 (build #82):
            // gated off while a maneuver runs — the maneuver owns
            // flyPitch (AdvanceManeuver sets it directly), so
            // neither stick nor buttons may fight it.
            // Build #383: recomputed every frame by the pitch
            // block below; cleared here so a maneuver / autopilot
            // / dive frame can never inherit a stale altitude hold.
            pitchAutoLeveling = false;
            manualPitchDirection = 0f;
            // Build #390: manual-space mode is recomputed in the
            // pitch block below; clear it here so a maneuver /
            // autopilot / sky / ground frame can never inherit
            // it (FollowAir rotation + camera read it).
            manualSpaceFlight = false;
            spacePitchInput = 0f;
            manualDiveFlight = false;
            divePitchInput = 0f;
            // Build #385: pitch-loop latch clears near level
            // (re-set below while button/space-stick held).
            if (Mathf.Abs(Mathf.DeltaAngle(0f, flyPitch)) < 2f)
            {
                IsPitchLooping = false;
            }
            if (IsPlayerVehicle && airborne && maneuverTimer <= 0f)
            {
                float pitchInput = 0f;
                float skyPitchButtonInput = 0f;
                float rawSkyPitchButtonInput = 0f;
                bool inSpace = JumpGateSystem.IsInSpace;
                bool inSky = flying && !diving && !inSpace
                    && !MineGateway.IsUnderground;
                if (!inputBlocked && !stopLatched)
                {
                    pitchInput = throttle;
                    // Build #468: underwater autopilot pitch is
                    // the gentle depth command, not the cruise
                    // throttle.
                    if (StrategicAutopilotActive && diving)
                    {
                        pitchInput = strategicPitchInput;
                    }
                    // v581 (Jesse: gyro up/down in the sky):
                    // in the sky the gyro tilt axis is pitch,
                    // not throttle — tilt back climbs, tilt
                    // forward descends, calibrated level is
                    // centred (MobileControls.GyroSkyPitch
                    // negates the ground speed-up axis, whose
                    // sign climbed on a forward tilt). It
                    // feeds the same sky stick target-pitch
                    // path below (±30° cap, ceiling/floor
                    // suppression, centred = level), in every
                    // scheme where gyro steering is active
                    // (manual GYROSCOPE + GoF1 / Space
                    // Commander / Crash Drive 2). A level
                    // phone reads 0 through the gyro dead
                    // zone, so a PITCH-button hold still
                    // holds until a real tilt takes over,
                    // exactly like a centred stick. Ground
                    // throttle, space and dive pitch keep
                    // the throttle axis unchanged; the
                    // autopilot keeps its own pitch command.
                    if (inSky && !autopilotActive
                        && InputProvider.GyroSteeringActive)
                    {
                        pitchInput = InputProvider.GyroSkyPitch;
                    }
                    if (InputProvider.ClimbHeld)
                    {
                        pitchInput = 1f;
                    }
                    else if (InputProvider.DescendHeld)
                    {
                        pitchInput = -1f;
                    }
                    if (PauseMenu.InvertPitch)
                    {
                        pitchInput = -pitchInput;
                    }
                    // Build #342: the raw AltitudeUpHeld /
                    // AltitudeDownHeld pair is PITCH UP / PITCH
                    // DOWN in the sky (MobileControls relabels it;
                    // in space the verticalFly block above reads
                    // the same holds as altitude). Literal
                    // direction — INVERT PITCH flips the stick
                    // only. A fresh press has already disengaged
                    // the autopilot (FreshAutopilotInput); a hold
                    // baselined at engagement stays ignored until
                    // released, exactly as ALT behaved.
                    if (inSky && !autopilotActive)
                    {
                        if (InputProvider.AltitudeUpHeld)
                        {
                            rawSkyPitchButtonInput = 1f;
                        }
                        else if (InputProvider.AltitudeDownHeld)
                        {
                            rawSkyPitchButtonInput = -1f;
                        }
                    }
                }
                // Build #445 (Jesse): pitch-button tap tracking.
                // A press after a short tap of the same button
                // inside the double-tap window levels the ship
                // back out instead of pitching (the press is
                // consumed, so holding it cannot pitch); any
                // other press latches the pitch hold. Release
                // records the tap and leaves flyPitch exactly
                // where it was — no unwind, no ease to level.
                if (rawSkyPitchButtonInput
                    != skyPitchButtonHeldDirection)
                {
                    float pitchNow = Time.time;
                    if (skyPitchButtonHeldDirection != 0f
                        && !skyPitchButtonPressConsumed)
                    {
                        skyPitchLastTapDirection =
                            skyPitchButtonHeldDirection;
                        skyPitchLastTapReleaseTime = pitchNow;
                        skyPitchLastTapDuration = pitchNow
                            - skyPitchButtonPressTime;
                    }
                    skyPitchButtonPressConsumed = false;
                    if (rawSkyPitchButtonInput != 0f)
                    {
                        bool skyPitchDoubleTap = skyPitchHoldActive
                            && skyPitchLastTapDirection
                                == rawSkyPitchButtonInput
                            && skyPitchLastTapDuration
                                <= SkyPitchTapMaxDuration
                            && pitchNow - skyPitchLastTapReleaseTime
                                <= SkyPitchDoubleTapWindow;
                        skyPitchButtonPressTime = pitchNow;
                        if (skyPitchDoubleTap)
                        {
                            skyPitchLeveling = true;
                            skyPitchLevelTarget =
                                NearestLevelPitch(flyPitch);
                            skyPitchButtonPressConsumed = true;
                            skyPitchLastTapDirection = 0f;
                        }
                        else
                        {
                            skyPitchLeveling = false;
                            skyPitchHoldActive = true;
                        }
                    }
                    skyPitchButtonHeldDirection =
                        rawSkyPitchButtonInput;
                }
                skyPitchButtonInput = skyPitchButtonPressConsumed
                    ? 0f : rawSkyPitchButtonInput;
                if (!inSky || autopilotActive)
                {
                    // Space/dive/mine/ground and the autopilot
                    // own the attitude — the sky pitch latch
                    // never carries into them.
                    ClearSkyPitchHold();
                    skyPitchButtonInput = 0f;
                }
                // Any real stick / key input takes over from the
                // takeoff assist — checked on the raw input, before
                // the ceiling/floor suppression below (at takeoff the
                // vehicle sits under the 2 m floor, where a pull-down
                // is suppressed to 0 but must still cancel the rise).
                if (Mathf.Abs(pitchInput) > 0.05f || skyPitchButtonInput != 0f)
                {
                    flyTakeoffAssist = false;
                }
                // At the ceiling/floor the stick can't push further
                // out: level off instead of fighting the clamp in
                // FollowAir / FollowDive.
                if (diving && autopilotActive)
                {
                    // Autopilot dive limits unchanged: surface above,
                    // seabed/deck below; ease level at limits.
                    // Build #392: MANUAL dive is exempt, exactly as
                    // manual space is exempt at its band edges — the
                    // player may pitch through the full 360 at the
                    // surface/floor; FollowDive's Y clamp (and its
                    // surfacing/beach exits) owns position, attitude
                    // is never flattened or auto-levelled.
                    float floorY = DiveFloorY(transform.position);
                    if (transform.position.y >= OceanBuilder.WaterY - DiveCeilingClearance - 0.05f && pitchInput > 0f)
                    {
                        pitchInput = 0f;
                    }
                    else if (transform.position.y <= floorY + 0.05f && pitchInput < 0f)
                    {
                        pitchInput = 0f;
                    }
                }
                else
                {
                    // 2026-11-29 jump gate: in space the ceiling/floor
                    // are the space band (60–500 m absolute), not 2–1,000 m
                    // above the terrain — there is no terrain out there.
                    float altitude;
                    float climbAltitude;
                    float altMax;
                    float altMin;
                    if (inSpace)
                    {
                        altitude = transform.position.y;
                        climbAltitude = altitude;
                        altMax = JumpGateSystem.SpaceMaxY;
                        // Build #359: tall stations dock at their
                        // mesh bounds centre, below the old Y 60
                        // floor at Mars/Kaamo/Void — the stick's
                        // floor follows SpaceMinYFor so it eases
                        // level at the real clamp, not above it.
                        altMin = JumpGateSystem.SpaceMinYFor(GameManager.CurrentWorld);
                        // 2026-11-30 moon: over the moon the floor
                        // is the moon's surface + 2 m, not the
                        // 60 m band floor — otherwise the stick
                        // could keep pushing down through the rock
                        // (FollowAir's clamp would catch it, but
                        // the pitch would never ease level).
                        float moonY;
                        if (SpaceEnvironment.TryMoonHeight(
                            transform.position.x, transform.position.z, out moonY))
                        {
                            altMin = Mathf.Max(altMin, moonY + FlyMinAltitude);
                        }
                    }
                    else
                    {
                        float groundY0 = GroundY(
                            transform.position.x, transform.position.z,
                            transform.position.y);
                        altitude = transform.position.y - groundY0;
                        altMax = FlyMaxAltitude;
                        altMin = FlyMinAltitude;
                        // 2026-12-03 (build #68 — Jesse: fly in the
                        // mines): the ceiling is 12 m up, not 400 m
                        // — cap the climb at the top of the fly band
                        // (10 m above the floor), so the stick eases
                        // level there instead of fighting FollowAir's
                        // clamp. The floor (altMin 2 m) is already
                        // right: GroundY is the mine floor down here.
                        if (IsPlayerVehicle && MineGateway.IsUnderground)
                        {
                            altMax = UndergroundMine.FlyBandMaxY - UndergroundMine.FloorY;
                        }
                        // 2026-12-04 (build #100 — Jesse: climb over
                        // the ocean): the climb ceiling over the ocean
                        // is the water surface + 1,000 m, not the seabed
                        // + 1,000 m — the seabed (down to -30,000 m in
                        // the trench) made the stick think it was
                        // already 30 km up, so a climb was suppressed
                        // the moment the vehicle left the water. This
                        // mirrors FollowAir's groundY (outside the
                        // land rect with the seabed below the surface,
                        // the reference is the water surface), so the
                        // climb now eases level at the same ceiling
                        // FollowAir clamps to. The FLOOR check below
                        // deliberately keeps the raw seabed altitude:
                        // a push-down over the ocean must never be
                        // suppressed, or the vehicle could never push
                        // through the surface into a dive (the
                        // dive-entry check converts it the frame y
                        // drops below WaterY). Gated off underground:
                        // the mine's south tunnels sit outside the
                        // land rect, and the mine floor is the right
                        // reference down there.
                        climbAltitude = altitude;
                        if (!(IsPlayerVehicle && MineGateway.IsUnderground)
                            && OceanBuilder.IsOutsideLandRect(transform.position)
                            && groundY0 < OceanBuilder.WaterY)
                        {
                            climbAltitude = transform.position.y - OceanBuilder.WaterY;
                        }
                    }
                    // 2026-12-05 (build #162 — Jesse: fly below
                    // the lava in the Void): over the Void lava
                    // sea GroundY floors to the lava surface, so
                    // `altitude` here would read y + 1 and the
                    // floor check below would suppress every
                    // push-down the moment the vehicle dipped
                    // under the surface — the sub-lava flyer
                    // could never descend. The floor reference
                    // is the raw seabed (the same reference
                    // Terran water already gets, because
                    // GroundY does NOT floor there), so the
                    // push-down is suppressed only 2 m above the
                    // seabed, like everywhere else. The ceiling
                    // check below already uses the surface
                    // reference in both worlds, so the 1,000 m
                    // ceiling is unchanged. Player only.
                    if (!inSpace && IsPlayerVehicle
                        && GameManager.CurrentWorld == WorldId.Void
                        && !MineGateway.IsUnderground
                        && OceanBuilder.IsOutsideLandRect(transform.position))
                    {
                        altitude = transform.position.y
                            - TerrainGenerator.SampleHeight(
                                transform.position.x, transform.position.z);
                    }
                    // Build #342: suppress stick and sky PITCH
                    // button independently — at the ceiling a held
                    // PITCH UP levels off instead of fighting
                    // FollowAir's clamp (the build-#334 stick-loop
                    // behaviour), while a stick push-down (or the
                    // reverse at the floor) still answers. In space
                    // skyPitchButtonInput is always 0, so this is
                    // the old suppression unchanged.
                    // Build #380 (Jesse, v371: "can't fly 360 going
                    // up in space"): manual space flight is exempt
                    // from the suppression. The space band top
                    // (SpaceMaxY, ALT 500) is where a climbing loop
                    // spends its first half, so zeroing pitch-up
                    // there — then easing flyPitch to the nearest
                    // level in the rate block below — killed every
                    // upward loop at the ceiling and flipped the
                    // ship back level. In space the band clamp in
                    // FollowAir now owns Y alone; the stick keeps
                    // integrating flyPitch through the full 360°
                    // at SpaceFlyPitchLoopRate and the ship loops
                    // in place against the ceiling/floor. Mine,
                    // dive and autopilot suppression are
                    // unchanged.
                    // Build #381 (Jesse): exemption SPACE only;
                    // sky pitch levels back out (pre-#380
                    // suppression/flatten). Planet approach is
                    // exempt in space so nose stays on disc.
                    bool manualPitchHold = (!autopilotActive || planetApproachActive) && inSpace;
                    // Build #445 (Jesse video at the 1,000 m
                    // ceiling): the sky PITCH buttons are exempt
                    // from the ceiling/floor suppression, like
                    // manual space pitch — holding one keeps
                    // the 360 loop going and releasing it holds
                    // the pitch; FollowAir's altitude clamp
                    // owns Y alone. The stick is still
                    // suppressed at the limits exactly as
                    // before.
                    if (!manualPitchHold && climbAltitude >= altMax - 0.05f)
                    {
                        if (pitchInput > 0f)
                        {
                            pitchInput = 0f;
                        }
                    }
                    if (!manualPitchHold && altitude <= altMin + 0.05f)
                    {
                        if (pitchInput < 0f)
                        {
                            pitchInput = 0f;
                        }
                    }
                }
                // Build #385 release-stop: input let go while
                // looping -> settle level by unwinding.
                // Build #387: space pitch answers any nonzero
                // stick Y (like yaw answers any nonzero stick X
                // past the joystick's radial dead zone) — no
                // extra 0.05 gate eating diagonal deflections.
                // Build #390 (382, GoF2): manual space pitch is
                // orientation input, applied with yaw in the
                // heading step below (local-axis quaternion).
                // No flyPitch integration, no release settle.
                bool manualSpace = inSpace && flying && !autopilotActive
                    && maneuverTimer <= 0f && IsPlayerVehicle;
                manualSpaceFlight = manualSpace;
                spacePitchInput = manualSpace ? pitchInput : 0f;
                if (manualSpace)
                {
                    pitchLoopSettling = false;
                    pitchLoopInputHeld = false;
                    IsPitchLooping = pitchInput != 0f;
                    if (!spaceOrientationValid)
                    {
                        spaceOrientation = transform.rotation;
                        spaceOrientationValid = true;
                    }
                }
                else
                {
                    spaceOrientationValid = false;
                    spaceAutoLevelActive = false;
                }
                // Build #392 (Jesse): manual dive = player diving,
                // no autopilot, no maneuver. Stick pitch is
                // proportional rate input (applied with yaw in
                // the heading step); centred/released stick holds
                // attitude. DIVE/ASCEND buttons keep straight
                // vertical translation (movement override) and
                // simply hold this attitude while they run.
                bool manualDive = diving && !autopilotActive
                    && !StrategicAutopilotActive
                    && maneuverTimer <= 0f && IsPlayerVehicle;
                manualDiveFlight = manualDive;
                divePitchInput = manualDive ? pitchInput : 0f;
                if (manualDive)
                {
                    pitchLoopSettling = false;
                    pitchLoopInputHeld = false;
                    IsPitchLooping = pitchInput != 0f;
                    if (!diveOrientationValid)
                    {
                        diveOrientation = transform.rotation;
                        diveOrientationValid = true;
                    }
                }
                else
                {
                    diveOrientationValid = false;
                }
                // Build #445 (Jesse): releasing a sky PITCH
                // button holds the pitch (skyPitchHoldActive
                // above) — the release-stop unwind below is
                // only for the space stick case now.
                bool pitchLoopHeldNow =
                    inSpace && !manualSpace && pitchInput != 0f;
                if (pitchLoopInputHeld && !pitchLoopHeldNow && IsPitchLooping)
                {
                    pitchLoopSettling = true;
                    pitchLoopSettleTarget = pitchLoopDirection > 0f
                        ? Mathf.Floor(flyPitch / 360f) * 360f
                        : Mathf.Ceil(flyPitch / 360f) * 360f;
                    if (Mathf.Abs(flyPitch - pitchLoopSettleTarget) < 0.01f)
                    {
                        pitchLoopSettling = false;
                        IsPitchLooping = false;
                    }
                }
                pitchLoopInputHeld = pitchLoopHeldNow;
                if (flying && !autopilotActive)
                {
                    if (skyPitchLeveling && skyPitchButtonInput == 0f
                        && !inputBlocked && !stopLatched)
                    {
                        // Build #445 (Jesse): double-tap pitch
                        // up/down levels back out — slew to the
                        // nearest level at the usual rate,
                        // heading retained, altitude held
                        // (pitchAutoLeveling flat cruise).
                        pitchAutoLeveling = true;
                        flyPitch = Mathf.MoveTowards(flyPitch,
                            skyPitchLevelTarget, FlyPitchSlewRate * dt);
                        if (Mathf.Abs(flyPitch - skyPitchLevelTarget)
                            < 0.01f)
                        {
                            flyPitch = skyPitchLevelTarget;
                            skyPitchLeveling = false;
                            skyPitchHoldActive = false;
                            IsPitchLooping = false;
                        }
                    }
                    else if (pitchLoopSettling && skyPitchButtonInput == 0f
                        && !(inSpace && pitchInput != 0f))
                    {
                        pitchAutoLeveling = true;
                        flyPitch = Mathf.MoveTowards(flyPitch,
                            pitchLoopSettleTarget, FlyPitchSlewRate * dt);
                        if (Mathf.Abs(flyPitch - pitchLoopSettleTarget) < 0.01f)
                        {
                            flyPitch = pitchLoopSettleTarget;
                            pitchLoopSettling = false;
                            IsPitchLooping = false;
                        }
                    }
                    else if (skyPitchButtonInput != 0f)
                    {
                        // Build #342, sky PITCH UP / PITCH DOWN:
                        // while held the button owns pitch outright
                        // (the stick is ignored) and integrates the
                        // unwrapped flyPitch at the build-#334 loop
                        // rate — straight up, over the top inverted,
                        // straight down, a full 360° turn in 4 s.
                        // Build #381 (Jesse): sky ceiling/floor
                        // suppression applies again — the button
                        // is zeroed at a limit and the loop
                        // flattens there (pre-#380 behaviour);
                        // releasing it mid-loop eases back to
                        // the nearest level in the stick branch
                        // below. Space pitch still holds.
                        manualPitchDirection = Mathf.Sign(skyPitchButtonInput);
                        IsPitchLooping = true;
                        pitchLoopDirection = Mathf.Sign(skyPitchButtonInput);
                        // Build #445 (Jesse): release holds this
                        // pitch — never arm the unwind settle.
                        pitchLoopInputHeld = false;
                        pitchLoopSettling = false;
                        skyPitchHoldActive = true;
                        skyPitchLeveling = false;
                        // Pitch Servo Array: +40% sky pitch rate.
                        flyPitch += skyPitchButtonInput * FlyPitchLoopRate
                            * (1f + groundDrive.SkyPitchPct / 100f) * dt;
                    }
                    else if (skyPitchHoldActive && inSky
                        && !inputBlocked && !stopLatched
                        && Mathf.Abs(pitchInput) <= 0.05f)
                    {
                        // Build #445 (Jesse): button released —
                        // the pitch remains exactly where it
                        // was let go. No ease, no unwind; the
                        // centred stick does not level it. The
                        // ship cruises flat at this altitude
                        // (manualPitchDirection stays 0) with
                        // the nose held at the released angle,
                        // inverted included, until a double-tap
                        // levels it or the stick takes over.
                        IsPitchLooping =
                            Mathf.Abs(Mathf.DeltaAngle(0f, flyPitch))
                            >= 2f;
                    }
                    else if (manualSpace)
                    {
                        // Build #390: attitude integrated in the
                        // heading step; flyPitch stays a derived
                        // readout (synced there). Release holds
                        // attitude exactly — nothing eases level.
                        manualPitchDirection = pitchInput != 0f
                            ? Mathf.Sign(pitchInput) : 0f;
                    }
                    else if (inSpace || MineGateway.IsUnderground)
                    {
                        // Space and the mine band: build-#334
                        // stick rate control. A held stick
                        // integrates flyPitch around the full
                        // loop. ClimbHeld / DescendHeld (PageUp /
                        // PageDown) are full-deflection rate inputs.
                        // Build #351 (Jesse): space loops at half
                        // speed (SpaceFlyPitchLoopRate, 45°/s);
                        // the mine band was not part of the
                        // request and keeps FlyPitchLoopRate.
                        // Build #382 (Jesse): pitch auto-levels
                        // back out in SPACE too — centred stick
                        // eases to the nearest level in space,
                        // sky and mine alike. A HELD stick still
                        // loops the full 360 (ceiling exemption
                        // above unchanged); only release levels.
                        // Build #387 (Jesse): space up/down works
                        // like left/right — pitch integrates at
                        // the EXACT yaw rate: Data.TurnRate x
                        // TurnSharpness x turnAuthority, where
                        // authority is speedRatio (Speed over the
                        // boost-adjusted top speed), or full
                        // ZeroSpeedTurnAuthority when zero speed
                        // is commanded (BRAKE held or slider 0%),
                        // mirroring the heading integrator below
                        // (build #352). Deflection-proportional,
                        // no extra dead zone. This block runs
                        // before the speed step, so Speed is the
                        // pre-step value — at steady cruise the
                        // pitch and yaw rates are identical; they
                        // differ by at most one frame of accel
                        // while speed is changing. Mine band
                        // unchanged (FlyPitchLoopRate, 0.05 gate).
                        if (inSpace ? pitchInput != 0f
                            : Mathf.Abs(pitchInput) > 0.05f)
                        {
                            float loopRate;
                            if (inSpace)
                            {
                                float spaceTopSpeed = Data.TopSpeed
                                    * (IsBoosting
                                        ? BoostTopSpeedMultiplier
                                            + EquipmentEffects.BoostTopSpeedBonus()
                                        : 1f);
                                float spaceSpeedRatio =
                                    spaceTopSpeed > 0.001f
                                        ? Mathf.Clamp(
                                            Speed / spaceTopSpeed, -1f, 1f)
                                        : 0f;
                                bool zeroSpeedCommanded = brake
                                    || InputProvider.SpeedSliderFraction
                                        <= 0.001f;
                                float spaceTurnAuthority =
                                    zeroSpeedCommanded
                                        ? ZeroSpeedTurnAuthority
                                        : spaceSpeedRatio;
                                loopRate = Data.TurnRate
                                    * TurnSharpness
                                    * spaceTurnAuthority
                                    * Mathf.Rad2Deg;
                            }
                            else
                            {
                                loopRate = FlyPitchLoopRate;
                            }
                            manualPitchDirection = Mathf.Sign(pitchInput);
                            if (inSpace)
                            {
                                IsPitchLooping = true;
                                pitchLoopDirection = Mathf.Sign(pitchInput);
                                pitchLoopInputHeld = true;
                                pitchLoopSettling = false;
                            }
                            flyPitch += pitchInput * loopRate * dt;
                        }
                        else
                        {
                            float level = NearestLevelPitch(flyPitch);
                            // Build #383 (Jesse): auto-level is
                            // orientation only — altitude holds
                            // while the nose eases level (see
                            // pitchAutoLeveling / movement step).
                            pitchAutoLeveling = flyPitch != level;
                            flyPitch = Mathf.MoveTowards(flyPitch, level, FlyPitchSlewRate * dt);
                        }
                    }
                    else
                    {
                        // Build #342, sky stick: the original
                        // target-angle control — stick position sets
                        // a target pitch capped at FlyMaxPitchAngle
                        // (±30°), centred = level, slewed at
                        // FlyPitchSlewRate (PageUp / PageDown are
                        // full-deflection targets again). The target
                        // is taken at the equivalent attitude NEAREST
                        // the current unwrapped flyPitch (DeltaAngle is
                        // the shortest signed difference), so
                        // releasing a PITCH button mid-loop hands
                        // back to the stick with no snap and no
                        // long-way tumble: released at 200° with the
                        // stick centred it eases 200° -> 360° (the
                        // nearest level); released at 170° it eases
                        // back 170° -> 0°. While the button is held
                        // this branch never runs, so the two inputs
                        // cannot fight.
                        // Build #381 (Jesse): sky auto-level
                        // restored after build #380's pitch hold —
                        // pitch levels back out in the sky and
                        // holds only in space (branch above).
                        // Build #445 (Jesse): a deflected stick
                        // (or STOP / input-blocked, which zero
                        // the inputs) takes over from the pitch
                        // hold and the old target-angle control
                        // resumes, centred = level.
                        ClearSkyPitchHold();
                        float stickTargetPitch = pitchInput * FlyMaxPitchAngle;
                        float nearestStickTargetPitch = flyPitch
                            + Mathf.DeltaAngle(flyPitch, stickTargetPitch);
                        // Build #383 (Jesse): centred stick =
                        // auto-level, orientation only, altitude
                        // holds. A deflected stick is a deliberate
                        // climb/descent target and still moves Y.
                        pitchAutoLeveling = Mathf.Abs(pitchInput) <= 0.05f
                            && flyPitch != nearestStickTargetPitch;
                        if (Mathf.Abs(pitchInput) > 0.05f)
                        {
                            manualPitchDirection = Mathf.Sign(pitchInput);
                        }
                        flyPitch = Mathf.MoveTowards(
                            flyPitch, nearestStickTargetPitch,
                            FlyPitchSlewRate
                                * (1f + groundDrive.SkyPitchPct / 100f)
                                * dt);
                    }
                }
                else if (manualDiveFlight)
                {
                    // Build #392: attitude integrated in heading
                    // step; flyPitch derived readout. Release
                    // holds exactly — no auto-level/settle.
                    manualPitchDirection = divePitchInput != 0f
                        ? Mathf.Sign(divePitchInput) : 0f;
                }
                else
                {
                    ClearSkyPitchHold();
                    // Autopilot dive (and autopilot flight): old 30° target
                    // angle. The autopilot's pitchInput is an
                    // elevation error, not a stick hold — rate
                    // control would overshoot the waypoint
                    // altitude, so it keeps position control.
                    // From an unwrapped flyPitch (a loop just
                    // ended) this slews back to ±30° at the same
                    // 90°/s.
                    float targetPitch = pitchInput * FlyMaxPitchAngle;
                    flyPitch = Mathf.MoveTowards(
                        flyPitch, targetPitch, FlyPitchSlewRate * dt);
                }
            }

            // v5: BOOST (hold, player only). While boosting the
            // top speed is x1.75 and acceleration x1.5. (2026-11-29:
            // BOOST used to need fuel and drain it x3 — fuel never
            // runs out now, so there is no fuel gate and no drain.)
            // 2026-11-29 (Jesse, "60 second lockout"): HARD 60 s lockout
            // after ANY boost use. Holding BOOST drains a full charge
            // in 30 s; the moment BOOST is released — or the charge
            // runs out — a 60 s lockout starts, during which BOOST
            // cannot be used at all. After the 60 s the charge is full
            // again. A 2 s tap costs the same 60 s as a full 30 s burn.
            // Supersedes the proportional-refill version (partial use
            // used to refill proportionally and stay usable while any
            // charge remained). During the lockout BoostCharge is the
            // refill progress (0→1 over the 60 s), so the MobileControls
            // bar shows the lockout counting down. The AudioManager
            // whoosh (rising edge of IsBoosting) and the thruster glow
            // follow automatically.
            // 2026-12-02 (build #29 — CD2 stunt controls): in the
            // stunt area BOOST is CD2's — 100 units, a 4 s burn,
            // ~6.7 s refill after 0.1 s idle, no lockout, and no
            // booster needed (every CD2 car boosts). Outside the
            // area the Groundfire boost below is untouched. The
            // stunt drain never starts a lockout: leaving the area
            // mid-boost just stops boosting (stuntBoostWasActive).
            // 2026-12-07 (build #221, Part A): the world check —
            // a stale flag on Mars must not grant the CD2 boost
            // (no booster needed) on Mars land. PlayerInStuntArea
            // is flag AND CurrentWorld == Terran (the #213
            // pattern — see StuntCourses.UpdateRingVisibility).
            bool inStuntArea = IsPlayerVehicle && StuntArea.PlayerInStuntArea();
            bool wantBoost = IsPlayerVehicle && InputProvider.BoostHeld
                // 2026-12-01 (Jesse): BOOST only works with a
                // booster fitted — a GoF2 booster (Linear +60% up
                // to Polytron +300%) or a Deep one (Pinch Pro,
                // SubSprint Mark IV, Direct Inject DI 10 — they
                // enable the base 1.75x only, no invented %). With
                // nothing fitted the BOOST button is hidden and
                // this stays false, so IsBoosting can never become
                // true and the charge / lockout never moves.
                // (In the stunt area the booster is not needed —
                // CD2's boost is on every car.)
                && (inStuntArea || EquipmentEffects.HasFittedBooster());
            if (inStuntArea)
            {
                if (wantBoost && BoostCharge > 0f)
                {
                    IsBoosting = true;
                    BoostCharge = Mathf.Max(0f, BoostCharge - dt * StuntBoostDrainRate);
                    stuntBoostIdleTimer = 0f;
                    stuntBoostWasActive = true;
                }
                else
                {
                    IsBoosting = false;
                    stuntBoostIdleTimer += dt;
                    if (stuntBoostIdleTimer >= StuntBoostIdleDelay && BoostCharge < 1f)
                    {
                        BoostCharge = Mathf.Min(1f, BoostCharge + dt * StuntBoostRefillRate);
                    }
                    stuntBoostWasActive = false;
                }
            }
            else if (BoostLockedOut)
            {
                IsBoosting = false;
                boostLockoutTimer += dt;
                // Rapid Boost Cooler: lockout 60 s -> 35 s.
                float lockoutSeconds = Mathf.Max(5f,
                    BoostLockoutSeconds
                        - groundDrive.GroundBoostLockoutCutSeconds);
                BoostCharge = Mathf.Min(1f, boostLockoutTimer / lockoutSeconds);
                if (boostLockoutTimer >= lockoutSeconds)
                {
                    BoostLockedOut = false;
                    BoostCharge = 1f;
                }
            }
            else if (wantBoost && BoostCharge > 0f)
            {
                IsBoosting = true;
                // Auxiliary Boost Reservoir: burn 30 s -> 45 s.
                BoostCharge = Mathf.Max(0f, BoostCharge - dt
                    / (BoostDurationSeconds
                        + groundDrive.GroundBoostExtraSeconds));
                if (BoostCharge <= 0f)
                {
                    // Charge spent: the lockout starts now.
                    BoostLockedOut = true;
                    boostLockoutTimer = 0f;
                }
                stuntBoostWasActive = false;
            }
            else
            {
                // BOOST not held: if we were boosting under the
                // Groundfire profile, the release starts the lockout.
                // A stunt-profile boost never locks out. If we never
                // boosted, nothing changes.
                if (IsBoosting && !stuntBoostWasActive)
                {
                    BoostLockedOut = true;
                    boostLockoutTimer = 0f;
                    BoostCharge = 0f;
                }
                IsBoosting = false;
                stuntBoostWasActive = false;
            }

            // 2026-11-29 garage approach road: the driveway to each
            // garage door counts as road — no x0.75 penalty on the
            // approach (the garage sits 22 m off the road centreline,
            // so without this the whole driveway would be off-road).
            // 2026-11-29: the bridge deck, rig deck and station pads
            // count as road too (IsOnStructureDeck).
            bool onRoad = RoadBuilder.IsOnRoad(transform.position)
                || RoadBuilder.IsOnDriveway(transform.position)
                || OceanBuilder.IsOnStructureDeck(transform.position);
            // v5: flying ignores the off-road penalty (no terrain under
            // the wheels); driving keeps it. Diving ignores it too.
            // 2026-11-29 (Jesse): hull damage does NOT affect speed —
            // top speed and acceleration come only from the vehicle
            // data, the road/off-road factor, and BOOST. There is no
            // limp mode and no health multiplier anywhere in the speed
            // path (verified by grep: the only health uses here are
            // the Destroyed stop and SetMaxHealth).
            // 2026-12-25 (Jesse): station departure runs last,
            // after every movement/settling/clamp write this
            // frame (same pattern as the dock pin above), so
            // nothing fights the ship on its way out.
            if (IsPlayerVehicle)
            {
                AdvanceStationDeparture(dt);
            }

            // 2026-11-29 (Jesse): fuel never runs out — the old
            // empty-fuel 5 m/s cap is gone with the fuel drain, so
            // there is no fuel term in the speed path at all.
            // Low-Range Transfer Case: off-road factor
            // 0.75 -> 0.95 (capped at road speed).
            float offRoadFactor = Mathf.Min(1f, OffRoadFactor
                + groundDrive.GroundOffRoadPctPoints / 100f);
            float topSpeed = airborne ? Data.TopSpeed : Data.TopSpeed * (onRoad ? 1f : offRoadFactor);
            // Build #451 follow-up: sky / space / underwater
            // top-speed gear, each only in its environment.
            if (IsPlayerVehicle && airborne)
            {
                if (diving)
                {
                    topSpeed *= 1f + groundDrive.UnderSpeedPct / 100f;
                }
                else if (JumpGateSystem.IsInSpace)
                {
                    topSpeed *= 1f + groundDrive.SpaceSpeedPct / 100f;
                }
                else if (!MineGateway.IsUnderground)
                {
                    topSpeed *= 1f + groundDrive.SkySpeedPct / 100f;
                }
            }
            if (IsBoosting)
            {
                // 2026-11-30 (garage equipment): a fitted GoF2 booster
                // adds its % to the boost multiplier (Linear +60% up to
                // Polytron +300%). IsBoosting is player-only, so the
                // store read here never touches NPCs.
                float envBoostPct = diving
                    ? groundDrive.UnderBoostPct
                    : JumpGateSystem.IsInSpace
                        ? groundDrive.SpaceBoostPct
                        : groundDrive.SkyBoostPct;
                topSpeed *= BoostTopSpeedMultiplier
                    + EquipmentEffects.BoostTopSpeedBonus()
                    + envBoostPct / 100f
                    // 2026-12-25: Space Commander energy routing.
                    + MobileControls.EnergyEngineBoostBonus;
            }

            // 2026-11-29 (Jesse): GoF2-style auto-forward while flying.
            // The stick's vertical axis is pitch (climb/descend) in the
            // air, so forward speed no longer comes from it: the vehicle
            // cruises at the SPEED SLIDER fraction of top speed on its
            // own (2026-11-30: InputProvider.SpeedSliderFraction —
            // one fraction per mode, fly 0.6 / dive 0.4 by default, the
            // old cruise values, each remembered across mode changes).
            // Holding BRAKE stops the vehicle outright in flight
            // (2026-12-04, build #98 — it used to dial down to a
            // slow 10% hover-creep and never stop); release returns
            // to the slider speed. BOOST still multiplies topSpeed
            // (above). Diving keeps its 10% creep, at its own slider
            // fraction. Input blocked (dialogue / garage / destroyed)
            // hovers in place instead of cruising.
            // On the ground everything below is unchanged: stick
            // vertical = throttle/brake-reverse, capped by the slider.
            float targetSpeed;
            float rate;
            if (airborne && IsPlayerVehicle)
            {
                // 2026-11-30: the slider is read once per frame, here
                // (player only — NPCs / raiders take the else branch and
                // never read it). STOP / input-blocked are checked first,
                // so they override the slider while held.
                float speedSlider = InputProvider.SpeedSliderFraction;

                // STOP latched: full stop, not the BRAKE 10% creep —
                // targetSpeed 0 at BrakeDecel, so the vehicle
                // decelerates to a standstill and stays there: hover
                // in place in the air (and in space, which shares
                // this path), hold still at depth while diving.
                // Pitch already eased level above, so the hover is
                // level. STOP itself still blocks turning (build
                // #352's zero-speed turn authority excludes the
                // latch; steer past the dead zone resumes as
                // before, slider 0% is the turn-in-place route).
                float envBrakeMult = 1f + (diving
                    ? groundDrive.UnderBrakePct
                    : JumpGateSystem.IsInSpace
                        ? groundDrive.SpaceBrakePct
                        : groundDrive.SkyBrakePct) / 100f;
                float envAccelMult = 1f + (diving
                    ? 0f
                    : JumpGateSystem.IsInSpace
                        ? groundDrive.SpaceAccelPct
                        : groundDrive.SkyAccelPct) / 100f;
                if (inputBlocked || stopLatched)
                {
                    targetSpeed = 0f;
                    rate = BrakeDecel * envBrakeMult;
                }
                else if (brake)
                {
                    // 2026-12-04 (build #98, Jesse): BRAKE must
                    // actually stop the vehicle in flight, like it
                    // does on the ground (targetSpeed 0 while held;
                    // release returns to the slider cruise). The
                    // autopilot's own final-approach brake keeps the
                    // old 10% creep — autopilotActive is true only
                    // when no fresh player input disengaged it, so a
                    // player BRAKE press (which disengages first, see
                    // FreshAutopilotInput) always lands here with the
                    // autopilot off. Diving keeps its 10% creep: the
                    // dive band is a hover, not a stop.
                    targetSpeed = diving
                        ? topSpeed * DiveBrakeMinFraction
                        : (autopilotActive ? topSpeed * FlyBrakeMinFraction : 0f);
                    rate = BrakeDecel * envBrakeMult;
                }
                else
                {
                    // 2026-11-30: the slider IS the cruise target —
                    // dragging it up speeds the vehicle up, down slows
                    // it, bottom = stop. Defaults are the old cruise
                    // fractions (0.6 flying / 0.4 diving), so the
                    // behaviour is unchanged until the player drags it.
                    // Build #381 (Jesse — arrival at ANY speed): the
                    // autopilot floors its cruise at the old cruise
                    // fraction, so a 0%/low slider cannot strand a
                    // DEST/Khador run short of the approach latch;
                    // a slider above cruise still cruises faster on
                    // the long leg, and approach control (below)
                    // owns the speed inside 500 m either way.
                    // Manual flight keeps the exact slider target.
                    float cruiseFraction = autopilotActive
                        ? Mathf.Max(speedSlider,
                            diving ? DiveCruiseFraction : FlyCruiseFraction)
                        : speedSlider;
                    targetSpeed = topSpeed * cruiseFraction;
                    rate = Data.Accel * envAccelMult
                        * (IsBoosting ? BoostAccelMultiplier : 1f);
                }
            }
            else
            {
                // 2026-11-30: speed slider on the ground — it caps the
                // forward stick throttle (default 1.0 = uncapped, the
                // old behaviour). Reverse is never capped: the slider is
                // a forward throttle, and BRAKE / STOP still zero the
                // speed outright while held (below). NPCs / raiders are
                // not the player, so IsPlayerVehicle gates the read and
                // they keep the old uncapped behaviour.
                float groundThrottle = throttle;
                // Build #381: the autopilot's drive throttle is
                // not slider-capped — a 0%/low ground slider used
                // to strand a DEST drive leg exactly like the
                // airborne slider stranded a flight leg. Manual
                // driving keeps the exact slider cap.
                if (IsPlayerVehicle && throttle > 0f && !autopilotActive)
                {
                    groundThrottle = Mathf.Min(throttle, InputProvider.SpeedSliderFraction);
                }

                // High-Speed Reverse Gears: +25% reverse.
                targetSpeed = groundThrottle >= 0f
                    ? groundThrottle * topSpeed
                    : groundThrottle * topSpeed * ReverseFactor
                        * (1f + groundDrive.GroundReversePct / 100f);

                // v4 fix (reverse): stick-down is brake-then-reverse. While
                // the vehicle is moving forward, stick-down brakes it to a
                // stop; once it is stopped (or nearly), stick-down reverses.
                // Previously the joystick-down brake fed InputProvider.Brake
                // and this block zeroed targetSpeed whenever the stick passed
                // -0.5, so reverse was unreachable and the stick felt dead
                // in both directions. The BRAKE button (brake) still stops
                // the vehicle from any direction.
                bool stickBraking = throttle < 0f && Speed > 0.5f;
                if (brake || stopLatched || stickBraking)
                {
                    targetSpeed = 0f;
                    // Trail Brake Kit: +50% braking while driving.
                    rate = BrakeDecel
                        * (1f + groundDrive.GroundBrakePct / 100f);
                }
                else if (Mathf.Abs(targetSpeed) > Mathf.Abs(Speed))
                {
                    // Launch Gearbox +35% acceleration; AWD
                    // adds +30% more off-road.
                    float accelMult = 1f
                        + groundDrive.GroundAccelPct / 100f;
                    if (!onRoad)
                    {
                        accelMult *= 1f
                            + groundDrive.GroundAwdAccelPct / 100f;
                    }
                    rate = Data.Accel * accelMult
                        * (IsBoosting ? BoostAccelMultiplier : 1f);
                }
                else
                {
                    rate = Data.Accel * 1.5f * (IsBoosting ? BoostAccelMultiplier : 1f);
                }
            }
            // 2026-12-01 (Jesse): auto-dock at 2x — while the
            // autopilot runs a docking route outside the final
            // 80 m creep (and not climbing to the sky pad), the
            // docking run travels at twice the normal autopilot
            // cruise speed: fly/dive slider cruise and ground
            // full throttle both double. This is a no-op wherever
            // targetSpeed is already 0 (STOP / input-blocked /
            // BRAKE creep), and NPCs never engage the autopilot,
            // so manual speeds and NPC speeds are untouched. The
            // touchdown is untouched too: the landing runs with
            // the autopilot disengaged.
            if (autopilotActive && autopilotDockingCruise)
            {
                targetSpeed *= AutopilotDockingSpeedMultiplier;
            }
            // 2026-12-03 (build #82): a running maneuver may
            // override the target speed (J-turn reverse, donuts
            // crawl, wheelie top speed...) — applied after the
            // autopilot docking cruise so the maneuver wins while
            // it runs; the accel / decel rate is the normal one,
            // so the override is approached, never snapped to.
            if (maneuverTimer > 0f && maneuverHasSpeedOverride)
            {
                targetSpeed = maneuverSpeedOverride;
            }
            // Build #359 (Jesse — Kaamo Club circling): the
            // latched space-station final approach commands the
            // distance-based speed cap directly. It deliberately
            // does not read the speed slider (a low/zero slider
            // must not strand the docking run) and it brakes at
            // BrakeDecel whenever the ship enters the latch fast
            // (2x cruise, boost, or a gate teleport at speed), so
            // by the time it reaches the capture sphere it is at
            // brake-creep and can turn inside it. STOP / blocked
            // input still win, and the stall override below still
            // wins over this.
            if (autopilotActive && autopilotSpaceDockFinalApproach
                && !inputBlocked && !stopLatched)
            {
                targetSpeed = autopilotSpaceDockSpeedCap;
                rate = Speed > targetSpeed
                    ? BrakeDecel
                    : Mathf.Max(rate, Data.Accel);
            }
            // Build #381 / v373 piece B: the planet approach speed
            // ramp — smoothstep from the engagement speed to the
            // peak SpaceEnvironment chose for the run across the
            // box, commanded directly like the space-dock cap (the
            // speed slider is not read, so a zero slider cannot
            // strand the flight; STOP / blocked input still win,
            // and fresh input disengages before this ever runs).
            // The accel rate tracks the ramp's steepest slope so
            // Speed follows the curve instead of lagging it.
            if (autopilotActive && planetApproachActive
                && !inputBlocked && !stopLatched)
            {
                float rampT = Mathf.Clamp01(
                    planetApproachElapsed / planetApproachRampSeconds);
                float rampEase = rampT * rampT * (3f - 2f * rampT);
                targetSpeed = Mathf.Lerp(planetApproachStartSpeed,
                    planetApproachPeakSpeed, rampEase);
                float rampRate = 2f * (planetApproachPeakSpeed
                    - planetApproachStartSpeed) / planetApproachRampSeconds;
                rate = Speed > targetSpeed
                    ? BrakeDecel
                    : Mathf.Max(rate, Mathf.Max(Data.Accel, rampRate));
            }
            // Build #381 / v373 piece B: post-cancel speed bleed
            // (see the field note) — travel speed returns to
            // cruise in about two seconds while the player
            // already has steering. STOP / blocked input keep
            // their own targets; any engage clears the bleed.
            if (planetApproachSpeedBleed && !autopilotActive
                && !inputBlocked && !stopLatched)
            {
                float cruise = Data.TopSpeed * FlyCruiseFraction;
                if (Speed <= cruise + 0.5f)
                {
                    planetApproachSpeedBleed = false;
                }
                else
                {
                    targetSpeed = cruise;
                    rate = PlanetApproachBleedRate;
                }
            }
            // Build #381 (Jesse — arrival in ALL terrain at ANY
            // speed): the generalized approach cap, commanded the
            // same way in every mode (space / sky / ground drive /
            // dive / mine). It overrides the speed slider, the
            // docking 2x and BOOST top speed inside the latch
            // distance, braking at BrakeDecel whenever the vehicle
            // enters fast, so by capture it is slow enough to turn
            // into the gate trigger / arrive sphere instead of
            // orbiting it. STOP / blocked input still win, a
            // running maneuver still wins, and the stall override
            // below still wins over this.
            if (autopilotActive && autopilotApproachActive && !planetApproachActive
                && !inputBlocked && !stopLatched && maneuverTimer <= 0f)
            {
                targetSpeed = autopilotApproachSpeedCap;
                rate = Speed > targetSpeed
                    ? BrakeDecel
                    : Mathf.Max(rate, Data.Accel);
            }
            // 2026-12-05 (build #141): stalled — the lift is cut,
            // so the forward speed bleeds off at the existing
            // brake decel (40 m/s^2: a 30 m/s cruise stops in
            // ~0.75 s). The stick cannot power out of a stall —
            // the override sits after the maneuver override, so
            // it wins over every target. The descent itself is
            // in StallFall, below.
            // Build #379 / v371 (Jesse): a DRIVE descent keeps
            // manual throttle/steering — the ground speed rules
            // above already computed the target (stick up drives
            // forward, centred eases to a stop, stick down
            // brakes/reverses), so the landing spot can be aimed
            // while descending and touchdown is seamless. Only a
            // FLY-off descent bleeds speed off here.
            if (stallActive && !driveDescentActive)
            {
                targetSpeed = 0f;
                rate = BrakeDecel;
            }
            Speed = Mathf.MoveTowards(Speed, targetSpeed, rate * dt);

            // Heading integrates steer * turnRate * (speed / topSpeed) (§2).
            // v5: TurnSharpness x1.5 — turning is 50% sharper.
            float speedRatio = topSpeed > 0.001f
                ? Mathf.Clamp(Speed / topSpeed, -1f, 1f)
                : 0f;
            // Build #352 (Jesse): manual zero-speed turning in
            // space, air, land, and sea. This single heading
            // integrator serves all four modes, and pitch above
            // already ignores forward speed, so yaw was the only
            // frozen axis. A commanded targetSpeed of 0 (after
            // slider/throttle/brake and the overrides above)
            // gives the player full turn authority in place;
            // any nonzero command keeps the exact old speedRatio
            // handling, including inverted steering in reverse.
            // The floor is positive even while residual reverse
            // speed bleeds off, so steer-right always turns the
            // nose right once zero is commanded. No propulsion is
            // added: Speed still moves toward targetSpeed 0 and
            // the position step below is moveDir * Speed * dt.
            // Excluded so their behaviour is preserved exactly:
            // autopilot, external-input NPCs/raiders, blocked
            // input, STOP latch, maneuvers, FLY-off stall, hill
            // jumps, and stunt loops.
            float turnAuthority = speedRatio;
            // Build #451 follow-up driving gear (ground only):
            // Power Steering Rack floors low-speed steering
            // authority at 65%; Downforce Spoiler adds +20%
            // steering over half top speed.
            if (IsPlayerVehicle && !airborne && !autopilotActive
                && !inputBlocked && !stopLatched
                && maneuverTimer <= 0f)
            {
                float steerFloor =
                    groundDrive.GroundSteeringFloorPct / 100f;
                if (steerFloor > 0f
                    && Mathf.Abs(turnAuthority) < steerFloor
                    && Mathf.Abs(targetSpeed) > 0.001f)
                {
                    turnAuthority = (speedRatio < 0f ? -1f : 1f)
                        * steerFloor;
                }
                if (Mathf.Abs(speedRatio) > 0.5f)
                {
                    turnAuthority *= 1f
                        + groundDrive.GroundDownforcePct / 100f;
                }
            }
            if (IsPlayerVehicle && !useExternalInput
                && !autopilotActive && !inputBlocked && !stopLatched
                && maneuverTimer <= 0f
                && (!stallActive || driveDescentActive)
                && !airJumping && !loopActive
                && Mathf.Abs(targetSpeed) <= 0.001f)
            {
                turnAuthority = ZeroSpeedTurnAuthority;
            }
            // Build #359: final-approach turn-authority floor —
            // see AutopilotSpaceDockTurnAuthority. This is the
            // other half of the circling fix: slowing down no
            // longer slows the turn, so the ship can always turn
            // back into the dock sphere. Build #381: generalized
            // approach gets same floor below, every mode.
            if (autopilotActive && (autopilotSpaceDockFinalApproach
                || planetApproachActive))
            {
                turnAuthority = Mathf.Max(
                    turnAuthority, AutopilotSpaceDockTurnAuthority);
            }
            if (autopilotActive && autopilotApproachActive)
            {
                turnAuthority = Mathf.Max(
                    turnAuthority, AutopilotApproachTurnAuthority);
            }
            // Build #390 / v381 piece B (Jesse): building
            // steering avoidance. Manual player flight/drive
            // only — the method gates itself off for the
            // autopilot (untouched), NPCs/raiders (external
            // input), space, diving, the mine, maneuvers,
            // stalls, jumps/loops, STOP, blocked input and
            // inside any garage zone (docking entry untouched),
            // and decays its state to neutral there. It probes
            // ahead along the travel direction for BUILDING
            // colliders only (IsBuildingCollider) and returns
            // the extra heading change (deg) that steers
            // tangentially around the footprint; the matching
            // velocity deflection is applied to moveDir below.
            float buildingAvoidHeadingDelta = UpdateBuildingAvoidance(
                dt, steer, speedRatio, diving, inputBlocked);
            if ((manualSpaceFlight && spaceOrientationValid)
                || (manualDiveFlight && diveOrientationValid))
            {
                // Build #390 (382, GoF2) space + #392 dive: stick rotates ship
                // about its OWN axes — left/right about ship up,
                // up/down about ship right — both at the exact
                // yaw rate (TurnRate x TurnSharpness x
                // turnAuthority; full authority at commanded
                // zero speed, so the ship rotates in place like
                // GoF2). Simultaneous diagonal input composes in
                // one local rotation. No world-Y heading
                // integration: inverted, left still turns the
                // nose screen-left. heading/flyPitch synced as
                // derived readouts only.
                if (manualSpaceFlight && spaceAutoLevelActive)
                {
                    // Stick input takes back control at once.
                    if (Mathf.Abs(steer) > 0.01f
                        || Mathf.Abs(spacePitchInput) > 0.01f)
                    {
                        spaceAutoLevelActive = false;
                    }
                    else
                    {
                        float levelK = 1f - Mathf.Exp(-2.2f * dt);
                        spaceOrientation = Quaternion.Normalize(
                            Quaternion.Slerp(spaceOrientation,
                                spaceAutoLevelTarget, levelK));
                        if (Quaternion.Angle(spaceOrientation,
                                spaceAutoLevelTarget) < 0.1f)
                        {
                            spaceOrientation = spaceAutoLevelTarget;
                            spaceAutoLevelActive = false;
                        }
                        Vector3 levelNose = spaceOrientation
                            * Vector3.forward;
                        heading = Mathf.Repeat(Mathf.Atan2(
                            levelNose.x, levelNose.z)
                            * Mathf.Rad2Deg, 360f);
                        flyPitch = Mathf.Asin(Mathf.Clamp(
                            levelNose.y, -1f, 1f)) * Mathf.Rad2Deg;
                    }
                }
                // Build #496 (Jesse): underwater depth leveling.
                // Stick pitch takes the vertical back at once
                // (hold and leveling end); steering during the
                // leveling slew cancels it too (space auto-level
                // rule), steering once level keeps the depth —
                // yaw about the ship's own up holds a level
                // attitude level. The slew itself is the space
                // auto-level slerp to the captured yaw-only
                // target, paused while input-blocked / STOPped
                // (the depth lock in the movement step still
                // holds Y; speed is already 0 there).
                if (manualDiveFlight && diveDepthHoldActive)
                {
                    if (Mathf.Abs(divePitchInput) > 0.01f
                        || (diveDepthLeveling
                            && Mathf.Abs(steer) > 0.01f))
                    {
                        ClearDiveDepthHold();
                        // A consumed double-tap press still held
                        // becomes a normal press next frame (the
                        // tap tracking sees a fresh edge), so the
                        // button the player is holding answers.
                        ResetDiveButtonTapTracking();
                    }
                    else if (diveDepthLeveling && !inputBlocked
                        && !stopLatched)
                    {
                        float diveLevelK = 1f - Mathf.Exp(-2.2f * dt);
                        diveOrientation = Quaternion.Normalize(
                            Quaternion.Slerp(diveOrientation,
                                diveDepthLevelTarget, diveLevelK));
                        if (Quaternion.Angle(diveOrientation,
                                diveDepthLevelTarget) < 0.1f)
                        {
                            diveOrientation = diveDepthLevelTarget;
                            diveDepthLeveling = false;
                        }
                    }
                }
                // RCS Thruster Grid / Rudder Fin Array:
                // +35% turn and pitch rate in space / underwater.
                float envTurnMult = 1f + (manualDiveFlight
                    ? groundDrive.UnderTurnPct
                    : groundDrive.SpaceTurnPct) / 100f;
                float rateDeg = Data.TurnRate * TurnSharpness
                    * envTurnMult
                    * turnAuthority * Mathf.Rad2Deg;
                float attitudePitchInput = manualDiveFlight
                    ? divePitchInput : spacePitchInput;
                Quaternion localTurn = spaceAutoLevelActive
                    || (manualDiveFlight && diveDepthLeveling)
                    ? Quaternion.identity
                    : Quaternion.AngleAxis(steer * rateDeg * dt, Vector3.up)
                    * Quaternion.AngleAxis(-attitudePitchInput * rateDeg * dt, Vector3.right);
                if (manualDiveFlight)
                {
                    diveOrientation = Quaternion.Normalize(diveOrientation * localTurn);
                }
                else
                {
                    spaceOrientation = Quaternion.Normalize(spaceOrientation * localTurn);
                }
                Vector3 nose = (manualDiveFlight ? diveOrientation : spaceOrientation)
                    * Vector3.forward;
                heading = Mathf.Repeat(
                    Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg, 360f);
                flyPitch = Mathf.Asin(Mathf.Clamp(nose.y, -1f, 1f))
                    * Mathf.Rad2Deg;
            }
            else
            {
                // Vector Thruster Vanes: +30% sky turn rate
                // (sky only — not ground, not the mine).
                float skyTurnMult = IsPlayerVehicle && flying
                    && !diving && !JumpGateSystem.IsInSpace
                    && !MineGateway.IsUnderground
                    ? 1f + groundDrive.SkyTurnPct / 100f : 1f;
                heading += steer * Data.TurnRate * TurnSharpness
                    * skyTurnMult * turnAuthority * dt * Mathf.Rad2Deg
                    + buildingAvoidHeadingDelta;
                heading = Mathf.Repeat(heading, 360f);
            }

            // 2026-11-29 flight banking (Jesse): while flying or
            // diving, roll into the turn — left turn rolls left,
            // right turn rolls right. The target follows the actual
            // yaw rate (steer x speedRatio), so there is no bank
            // while hovering in place or with no turn input, and the
            // bank is strongest at speed. Player only: NPC flyers
            // keep the old level-out (their target stays 0).
            flyBankTarget = 0f;
            if (IsPlayerVehicle && airborne && !inputBlocked)
            {
                // Gyro Bank Wings: +40% bank angle in the sky.
                float bankMult = !diving
                    && !JumpGateSystem.IsInSpace
                    ? 1f + groundDrive.SkyBankPct / 100f : 1f;
                flyBankTarget = -steer * speedRatio
                    * FlyMaxBankAngle * bankMult;
            }
            // Build #391 / v383: space visual lean targets —
            // proportional to deflection (not speed, so it reads
            // even rotating in place like GoF2), zero on release
            // or outside manual space flight. Signs match the
            // existing bank (right turn = negative Euler Z) and
            // the space pitch rotation (pitch up = negative
            // Euler X, nose leans further up).
            float visualBankTarget = 0f;
            float visualPitchTarget = 0f;
            if ((manualSpaceFlight || manualDiveFlight) && !inputBlocked)
            {
                visualBankTarget = -Mathf.Clamp(steer, -1f, 1f)
                    * SpaceVisualMaxBankAngle;
                visualPitchTarget = -Mathf.Clamp(
                    manualDiveFlight ? divePitchInput : spacePitchInput, -1f, 1f)
                    * SpaceVisualMaxPitchLeanAngle;
            }
            float visualK = 1f - Mathf.Exp(-6f * dt);
            spaceVisualBank = Mathf.Lerp(spaceVisualBank,
                visualBankTarget, visualK);
            spaceVisualPitchLean = Mathf.Lerp(spaceVisualPitchLean,
                visualPitchTarget, visualK);

            float yawRad = heading * Mathf.Deg2Rad;
            Vector3 forward = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));
            // 2026-12-05 (build #142 — Jesse: high-speed drift):
            // the slide state, updated here in the movement step
            // so it runs in the same frame as the heading it
            // lags behind. Engagement: driving on the ground
            // only (!airborne, !airJumping — a drift cannot start
            // mid-air — !loopActive), player only (NPCs / raiders
            // drive through this same Update on external input
            // and keep today's behaviour), no autopilot (its
            // steering is smooth — clamp(headingDiff / 25) — and
            // could never pass the suddenness test anyway, but
            // the gate is explicit), no maneuver running (a
            // maneuver owns the slide instead — driftAngle is
            // cleared while one runs, so the two never fight),
            // and not input-blocked. "50% speed" is speedRatio >
            // 0.5 (Speed over half the current top speed — the
            // same ratio the heading already uses, so the road /
            // off-road factor and BOOST are included: boosting
            // still drifts by the same rule). "Suddenly" is the
            // wheel reaching near-full lock (|steer| >= 0.8)
            // within 0.2 s of being near-centre (|steer| < 0.4):
            // a flick engages it; easing into the same lock, or
            // accelerating through a corner already held at lock,
            // does not. Once engaged the slide holds while the
            // hard turn is held (|steer| >= 0.7, still over half
            // speed) and grows toward 15 deg at 90 deg/s; the
            // moment the wheel straightens or the speed drops
            // under half, the angle decays back to 0 at 30 deg/s
            // — the autocorrect, no player input needed. The
            // slide is pure direction: forward speed is untouched,
            // and the existing ResolveCollisions path still stops
            // the car at props (build #390: buildings no longer
            // collide — the avoidance steers around them). A slide started
            // before a hill-jump launch keeps its travel
            // direction through the air (ballistic) and decays
            // there; it cannot re-engage until the wheels are
            // back down.
            if (maneuverTimer > 0f)
            {
                driftAngle = 0f;
                driftEngaged = false;
            }
            else
            {
                if (Mathf.Abs(steer) < DriftSteerSmall)
                {
                    driftSteerSmallTimer = 0f;
                }
                else
                {
                    driftSteerSmallTimer += dt;
                }
                bool driftGround = !airborne && !airJumping && !loopActive;
                // Drift Steering Kit: engage from 40% speed
                // (stock 50%), slide to 25 deg (stock 15).
                float driftSpeedFraction =
                    groundDrive.GroundDriftSpeedPct > 0f
                        ? groundDrive.GroundDriftSpeedPct / 100f
                        : DriftSpeedFraction;
                float driftMaxAngle =
                    groundDrive.GroundDriftMaxAngle > 0f
                        ? groundDrive.GroundDriftMaxAngle
                        : DriftMaxAngle;
                bool driftCanEngage = IsPlayerVehicle && !inputBlocked
                    && !autopilotActive && driftGround
                    && speedRatio > driftSpeedFraction
                    && Mathf.Abs(steer) >= DriftSteerLock
                    && driftSteerSmallTimer <= DriftSuddenWindow;
                if (driftCanEngage)
                {
                    driftEngaged = true;
                }
                else if (driftEngaged
                    && (Mathf.Abs(steer) < DriftSteerHold || speedRatio <= driftSpeedFraction))
                {
                    driftEngaged = false;
                }
                if (driftEngaged)
                {
                    float driftTarget = Mathf.Sign(steer) * driftMaxAngle;
                    driftAngle = Mathf.MoveTowards(driftAngle, driftTarget, DriftAttackRate * dt);
                }
                else
                {
                    driftAngle = Mathf.MoveTowards(driftAngle, 0f, DriftRecoveryRate * dt);
                }
            }

            // 2026-12-05 (build #142): the drift slide in the
            // move direction — on the ground the car travels
            // along the travel heading (nose heading minus the
            // drift angle), so the body points into the turn
            // while the car slides along its old line, and
            // Velocity (moveDir x Speed) genuinely points along
            // the travel direction. Airborne the pitched nose
            // direction above still rules.
            // 2026-11-29 fly pitch: while flying, advance along the
            // pitched nose direction (flyPitch + = nose up; Unity
            // Euler +X pitches the nose down, hence the negation),
            // so vertical speed = forward speed x sin(pitch) — nose
            // up climbs, nose down descends. On the ground the move
            // direction stays flat, as before.
            Vector3 moveDir = forward;
            if (manualDiveFlight && diveOrientationValid)
            {
                // Build #392: underwater velocity along nose,
                // always — held pitch flies the loop trajectory,
                // release keeps travelling in held attitude
                // (inverted included). DIVE/ASCEND override below
                // still replaces this with straight vertical.
                // Build #496: while the double-tap depth hold is
                // active the cruise is flat instead — heading
                // forward at the locked depth (Y pinned below),
                // so leveling the nose never climbs or sinks the
                // vehicle on the way to level, like the sky
                // pitch leveling's flat cruise (build #383/#445).
                moveDir = diveDepthHoldActive
                    ? forward
                    : diveOrientation * Vector3.forward;
            }
            else if (airborne && IsPlayerVehicle && !autopilotActive
                && maneuverTimer <= 0f && !diving)
            {
                // Build #386 made manual pitch orientation
                // only (flat heading, zero vertical translation)
                // in space AND sky. Build #387 (Jesse): that is
                // superseded in both — altitude changes with
                // the ship going up/down again.
                // SPACE: up/down works like left/right
                // (build #387 rate), but build #388 (Jesse,
                // v379 video: up/down "still not keeping
                // it's position", ALT swinging) decouples
                // translation from the pitched nose, and
                // build #389 (Jesse v380 video: "space
                // flight still not fixed") freezes XZ
                // outright while pitch input is held: the
                // ship does not cruise forward at all while
                // pitching — XZ position is exactly frozen,
                // only altitude moves, straight vertical.
                // Cruise resumes the frame the input is
                // released (settle / centred stick). Altitude is a
                // pure vertical velocity, Speed x
                // sin(flyPitch), one-way clamped to the held
                // input's sign (pitch up: climb or hold,
                // never descend; pitch down: descend or
                // hold, never climb), so a held 360 loop
                // gains (or loses) height in the nose-up
                // (nose-down) half and holds it through the
                // inverted half instead of swinging back.
                // Release-stop settle / centred stick:
                // vert = 0, ALT holds at the height reached
                // while the nose levels and flat cruise
                // resumes. At commanded zero speed the ship
                // pitches in place (no travel, ALT
                // unchanged), exactly like yaw turning in
                // place. The space-band clamp in FollowAir
                // still owns the Y limits (60-500 m, moon
                // floor). ALT UP / ALT DOWN (verticalFly)
                // still adds straight vertical velocity on
                // top.
                // SKY: back how it was pre-378 (build #384) —
                // pitch climbs/descends altitude: stick
                // target ±30° and the PITCH UP / PITCH DOWN
                // loop both move Y at Speed x sin(flyPitch),
                // one-way clamped to the held input's sign
                // (pitch up: climb or hold, never descend;
                // pitch down: descend or hold, never climb),
                // horizontal = heading forward x max(cos,0)
                // (never backward; vertical/inverted holds
                // position), and centred stick / release-stop
                // settle auto-levels flat at the current
                // altitude (pitchAutoLeveling, build #383).
                // Ceiling/floor suppression in the pitch
                // block above and FollowAir's 2-1,000 m clamp
                // still own the sky limits. The mine band
                // keeps the #386 flat-heading hold (Jesse
                // asked for the sky; the 10 m mine band was
                // not part of the request).
                if (manualSpaceFlight && spaceOrientationValid)
                {
                    // Build #390 (382, GoF2 reference): velocity
                    // is along the nose, always — held pitch
                    // flies the loop trajectory, release keeps
                    // flying the held attitude/heading, inverted
                    // flight travels inverted. Supersedes #386
                    // orientation-only, #387 nose translation
                    // with world-Y heading, #388 decoupled
                    // vertical, and #389 XZ freeze. The space
                    // band Y clamp in FollowAir still owns the
                    // Groundfire space layout limits (station /
                    // gates / planets sit in the 60-500 m band);
                    // attitude is never flattened by it.
                    moveDir = spaceOrientation * Vector3.forward;
                }
                else if (JumpGateSystem.IsInSpace)
                {
                    // Autopilot / maneuver space: pitched-nose
                    // direction from heading + flyPitch, as the
                    // airborne branch below (unchanged).
                    moveDir = Quaternion.Euler(-flyPitch, heading, 0f)
                        * Vector3.forward;
                }
                else if (MineGateway.IsUnderground)
                {
                    moveDir = forward;
                }
                else
                {
                    float pitchRad = flyPitch * Mathf.Deg2Rad;
                    float horiz = Mathf.Max(Mathf.Cos(pitchRad), 0f);
                    float vert = Mathf.Sin(pitchRad);
                    if (pitchAutoLeveling || manualPitchDirection == 0f)
                    {
                        vert = 0f;
                        horiz = 1f;
                    }
                    else if (manualPitchDirection > 0f)
                    {
                        vert = Mathf.Max(vert, 0f);
                    }
                    else
                    {
                        vert = Mathf.Min(vert, 0f);
                    }
                    moveDir = forward * horiz + Vector3.up * vert;
                }
            }
            else if (airborne)
            {
                moveDir = Quaternion.Euler(-flyPitch, heading, 0f) * Vector3.forward;
            }
            else if (driftAngle != 0f)
            {
                float travelRad = (heading - driftAngle) * Mathf.Deg2Rad;
                moveDir = new Vector3(Mathf.Sin(travelRad), 0f, Mathf.Cos(travelRad));
            }
            // Build #390 / v381 piece B (Jesse): the tangential
            // velocity deflection — rotate moveDir's horizontal
            // component by the avoidance signal (up to
            // BuildingAvoidMaxDeflectDegrees at full urgency),
            // preserving its magnitude and the vertical
            // component, so a pitched climb/descent keeps its
            // climb rate while the ground track curves around
            // the building. Heading-sign rotation: (sin, cos)
            // heading convention, + angle turns the travel
            // direction right, forward or reverse alike. Zero
            // whenever the avoidance is gated off / clear, so
            // ordinary flight and driving are byte-identical.
            if (buildingAvoidDeflect != 0f)
            {
                float deflectRad = buildingAvoidDeflect
                    * BuildingAvoidMaxDeflectDegrees * Mathf.Deg2Rad;
                float cosD = Mathf.Cos(deflectRad);
                float sinD = Mathf.Sin(deflectRad);
                moveDir = new Vector3(
                    moveDir.x * cosD + moveDir.z * sinD,
                    moveDir.y,
                    -moveDir.x * sinD + moveDir.z * cosD);
            }
            // 2026-12-01 (Jesse): swipe to dodge — tick the dodge
            // and cooldown here, in the shared movement step, so
            // they run in every mode (ground / fly / dive). The
            // lean eases toward the dodge bank while dodging and
            // back to level after, at 180°/s — fast enough to read
            // as a snap into the sidestep, smooth enough not to pop.
            if (dodgeCooldownTimer > 0f)
            {
                dodgeCooldownTimer -= dt;
            }
            if (dodgeTimer > 0f)
            {
                dodgeTimer -= dt;
            }
            float dodgeRollTarget = dodgeTimer > 0f
                ? -dodgeDirection * DodgeLeanAngle
                : 0f;
            dodgeRoll = Mathf.MoveTowards(dodgeRoll, dodgeRollTarget, 180f * dt);

            Vector3 pos = transform.position + moveDir * Speed * dt;
            Velocity = moveDir * Speed;
            // 2026-11-30 DIVE / ASCEND (Jesse): straight vertical
            // movement replaces the pitched forward move while
            // diving — no horizontal drift, so the 10 km shaft is
            // a straight line down (at ±30° pitch the same drop
            // would need ~17 km of horizontal run and could never
            // fit the 2 km ocean). The vertical rate is the same
            // Speed the controller already computed (dive cruise
            // 40% of top speed, BRAKE creep 10%, 0 when input is
            // blocked) — so the speedometer, the exhaust drive and
            // the descent rate all agree.
            if (verticalDive != 0f)
            {
                // Ballast Pump Kit: +50% dive/ascend speed.
                float verticalSpeed = Speed
                    * (1f + groundDrive.UnderVerticalPct / 100f);
                pos = transform.position + new Vector3(0f, verticalDive, 0f) * verticalSpeed * dt;
                Velocity = new Vector3(0f, verticalDive, 0f) * verticalSpeed;
            }

            // Build #496 (Jesse): depth hold — vertical velocity
            // zeroed and Y pinned to the double-tap depth, from
            // the second press until the hold ends (fresh
            // ASCEND/DIVE press, stick pitch, DRIVE ascent,
            // autopilot, maneuver, docking, leaving the dive).
            // FollowDive's floor/ceiling clamp still wins after
            // this and the hold adopts the clamped Y there, so
            // rising terrain lifts the held depth instead of
            // the vehicle snapping back down past a drop.
            if (diveDepthHoldActive && diving && verticalDive == 0f)
            {
                pos.y = diveDepthHoldY;
                Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
            }

            // 2026-12-11 (build #337 — Jesse): ALT UP / ALT DOWN —
            // the vertical velocity rides ON TOP of the pitched
            // forward move (unlike verticalDive, which replaces
            // it): the vehicle keeps cruising and steering while
            // it climbs / descends level. Build #342: space only
            // (verticalFly is never set in the sky, where the pair
            // pitches instead). FollowAir clamps Y to the space
            // band right after this, so the buttons stop at the
            // ceiling / floor on their own.
            if (verticalFly != 0f)
            {
                pos.y += verticalFly * AltitudeButtonSpeed * dt;
                Velocity += new Vector3(0f, verticalFly * AltitudeButtonSpeed, 0f);
            }

            // 2026-12-01 (Jesse): swipe to dodge — the lateral
            // burst, applied after the forward move (and after the
            // vertical-dive override, so a dodge during a descent
            // still moves sideways) and before the world clamps, so
            // a dodge can never push through the land / ocean / space
            // bounds. The right vector is the yaw-only right
            // (same convention as FollowGround's Cross(up, forward));
            // it follows the heading, so steering mid-dodge curves
            // the dash. Forward speed, pitch and heading are
            // untouched — only the position sidesteps. In the mine
            // the tunnel clamp below trims the dash to the corridor
            // (max 6 m from the centreline), which is the walls
            // doing their job, not a bug.
            if (dodgeTimer > 0f)
            {
                Vector3 dodgeRight = new Vector3(Mathf.Cos(yawRad), 0f, -Mathf.Sin(yawRad));
                pos += dodgeRight * dodgeDirection * DodgeSpeed * dt;
            }

            // 2026-12-03 (build #82): maneuver lateral slide
            // (drifting, donuts, the 180° flips) — same shape as
            // the dodge burst above: a position offset along the
            // yaw-only right vector, before the world clamps, so a
            // slide can never push through a bound. It is a real
            // displacement, so StuntScoring (which measures the
            // position delta) sees the sideways speed and scores
            // the drift — no direct DoTrick call, no double count.
            if (maneuverTimer > 0f && maneuverLateralSpeed != 0f)
            {
                Vector3 maneuverRight = new Vector3(Mathf.Cos(yawRad), 0f, -Mathf.Sin(yawRad));
                pos += maneuverRight * maneuverLateralSpeed * dt;
            }

            // 2026-11-29 jump gate: in space the ground-world clamp
            // does not apply — the player flies in a box around the
            // space station instead (player only; NPCs/raiders always
            // use the ground clamp).
            // 2026-11-30 moon (spherical wrap): the box edge at
            // x = -550 sits INSIDE the moon's east limb (-800 + 350
            // = -450), so the box clamp would fence a moon driver
            // off the limb before the wrap could ever fire. Ground
            // driving near the moon skips the box clamp — the moon's
            // own wrap (below) is the boundary there instead. Flying
            // over the moon still clamps to the box as before.
            // 2026-12-07 (build #251): the box edge and the moon
            // both moved by Δ = (−9550, +550) — the edge is still
            // 100 m inside the limb, as before.
            bool moonGroundDrive = !flying && !diving
                && SpaceEnvironment.TryMoonHeight(pos.x, pos.z, out _);
            if (IsPlayerVehicle && JumpGateSystem.IsInSpace && !moonGroundDrive)
            {
                // 2026-12-02 (galaxy map, build 18 — Vossk copy):
                // the space box is the CURRENT world's — the Terran
                // static (centre 8000) would clamp a Vossk-space
                // player (x ≈ 28000) back to Terran space the
                // instant they arrived.
                // 2026-12-02 (galaxy map, build 19 — corridor):
                // while a cross-world trip is active (or the player
                // is physically in the corridor — IsInCorridor is
                // the safety net, so a player who took over
                // mid-corridor can never snap back to the origin
                // box) the clamp spans BOTH space boxes: 7000 to
                // 29000 m, so the 18,000 m of deep space between
                // them is flyable.
                // 2026-12-05 (build #145 — Void homeworld): the
                // clamp is PAIR-aware now (TransitClampMin/MaxXFor):
                // a Terran<->Vossk trip still clamps 7000..29000
                // (the old constants, byte-identical), a
                // Vossk<->Void trip 27000..49000, a Terran<->Void
                // trip the whole span 7000..49000. A player who
                // took over mid-corridor with no trip active gets
                // the WIDEST span (7000..69000) — the pair is
                // unknowable then, and the widest span can never
                // snap them back to either box.
                // 2026-12-07 (build #204 — Jesse: check all the
                // gates): the widest span was still 7000..49000 —
                // the Void<->Mars corridor (49000..67000) was not
                // covered, so taking over mid-corridor there
                // snapped the player back to x = 49000, up to
                // 18 km. Mars extends the span to 69000.
                float spaceMinX, spaceMaxX;
                if (GalaxyTravel.InTransit)
                {
                    spaceMinX = GalaxyTravel.TransitClampMinXFor(GalaxyTravel.TransitFrom, GalaxyTravel.TransitTo);
                    spaceMaxX = GalaxyTravel.TransitClampMaxXFor(GalaxyTravel.TransitFrom, GalaxyTravel.TransitTo);
                }
                else if (GalaxyTravel.IsInCorridor(pos))
                {
                    // Build #409 (Jesse: space kept switching to
                    // Mars): the span is the two boxes flanking
                    // this corridor — the old fixed Terran..Mars
                    // span snapped post-Mars ships into Mars' box.
                    GalaxyTravel.CorridorClampSpanForPosition(
                        pos, out spaceMinX, out spaceMaxX);
                }
                else
                {
                    float spaceCenterX = JumpGateSystem.SpaceCenterXFor(GameManager.CurrentWorld);
                    // Build #516: The Black Hole is a big room
                    // (4,400 m box); every other world keeps
                    // the standard 2,000 m box.
                    float half = JumpGateSystem.SpaceHalfExtentFor(
                        GameManager.CurrentWorld);
                    spaceMinX = spaceCenterX - half;
                    spaceMaxX = spaceCenterX + half;
                }
                pos.x = Mathf.Clamp(pos.x, spaceMinX, spaceMaxX);
                // 2026-12-07 (build #251): the space box is centred
                // on SpaceCenterZ (550) now, not on z=0 — the whole
                // space layer moved rigidly by (-9550, +550).
                float halfZ = JumpGateSystem.SpaceHalfExtentFor(
                    GameManager.CurrentWorld);
                pos.z = Mathf.Clamp(pos.z,
                    JumpGateSystem.SpaceCenterZ - halfZ,
                    JumpGateSystem.SpaceCenterZ + halfZ);
            }
            else if (!IsPlayerVehicle || !JumpGateSystem.IsInSpace)
            {
                // 2026-11-30 (Jesse: ocean on all sides): the player
                // clamps to the land rect on land (x ±3000,
                // z -700..3000) and to the ocean rect inset 20 m
                // once outside it (x ±9180, z -6880..9180 since
                // build #246; Mars keeps the old x ±4980,
                // z -2680..4980) — the test is the 2D outside-rect
                // test, not IsInOcean, so a flyer over the ocean
                // is not fenced to the land rect mid-air. NPCs/raiders
                // keep the ±980 desert clamp — they never leave the
                // desert.
                // 2026-11-30 (Jesse: blocked from the water): the
                // land clamp used to be inset 20 m (z >= -680),
                // which fenced the player OFF the ocean entirely —
                // the ocean starts at the rect edge (z < -700), so
                // every frame inside the rect pushed the player
                // back to -680 and the ocean clamp could never
                // engage; at ~1 m/frame the 20 m band was
                // uncrossable by driving OR flying, on all four
                // shores. The land clamp is now the rect edge
                // itself, so crossing it hands over to the ocean
                // clamp cleanly. The terrain mesh extends 300 m
                // past the rect on every side, so no inset is
                // needed to stay on terrain.
                // 2026-11-30 mine (underground world): NO surface
                // rect clamp down here — the land rect ends at
                // z -700 (LandMinZ), so the z >= -700 land clamp
                // below would shove an underground driver north
                // every frame. The tunnel clamp after
                // transform.position = pos is the only boundary in
                // the mine.
                // 2026-12-02 (galaxy map, build 17 — Vossk copy):
                // the clamp limits are the CURRENT world's — the
                // ocean/land rects are the Terran rects +20,000 m
                // on X in Vossk (WorldForX routes by position;
                // IsOutsideLandRect above already routes the same
                // way, so the land/ocean handover works in both
                // worlds). Z limits are identical in both worlds.
                if (IsPlayerVehicle && MineGateway.IsUnderground)
                {
                }
                // 2026-12-02 (build #27 — CD2 stunt area): no surface
                // rect clamp in the stunt area — it is 60,000 x 50,000 m,
                // far outside the land/ocean rects, and clamping to them
                // would shove the player back to Terran/Vossk every
                // frame. The stunt rect itself is the fence (the terrain
                // ends at its edges); the gate is the way out.
                else if (IsPlayerVehicle && StuntArea.Contains(pos.x, pos.z))
                {
                    pos.x = Mathf.Clamp(pos.x, StuntArea.RectMinX, StuntArea.RectMaxX);
                    pos.z = Mathf.Clamp(pos.z, StuntArea.RectMinZ, StuntArea.RectMaxZ);
                }
                else if (IsPlayerVehicle && OceanBuilder.IsOutsideLandRect(pos))
                {
                    WorldId clampWorld = WorldData.WorldForX(pos.x);
                    pos.x = Mathf.Clamp(pos.x, OceanBuilder.OceanWestLimitFor(clampWorld), OceanBuilder.OceanEastLimitFor(clampWorld));
                    pos.z = Mathf.Clamp(pos.z, OceanBuilder.OceanSouthLimitFor(clampWorld), OceanBuilder.OceanNorthLimitFor(clampWorld));
                }
                else if (IsPlayerVehicle)
                {
                    WorldId clampWorld = WorldData.WorldForX(pos.x);
                    pos.x = Mathf.Clamp(pos.x, WorldData.LandMinXFor(clampWorld), WorldData.LandMaxXFor(clampWorld));
                    pos.z = Mathf.Clamp(pos.z, WorldData.LandMinZ, WorldData.LandMaxZ);
                }
                else
                {
                    // 2026-12-02 (galaxy map, build 18 — Vossk
                    // copy): NPCs/raiders keep the ±980 desert
                    // clamp — of THEIR OWN desert. The Terran
                    // ±980 box would drag every Vossk NPC to the
                    // Terran desert the first frame they moved.
                    // Routed by position, like NpcAI's clamps.
                    WorldId npcWorld = WorldData.WorldForX(pos.x);
                    float halfSize = WorldData.WorldHalfSize;
                    float centreX = WorldData.WorldOffsetFor(npcWorld);
                    pos.x = Mathf.Clamp(pos.x, centreX - halfSize, centreX + halfSize);
                    pos.z = Mathf.Clamp(pos.z, -halfSize, halfSize);
                }
            }
            // 382: swept building guard — the frame's whole
            // displacement (cruise + dodge + maneuver slide +
            // clamps) is sphere-cast against building
            // colliders and slid tangentially, so no speed,
            // drift, dodge or dense-block geometry can put the
            // ship inside a footprint, flying or driving.
            pos = GuardBuildingEntry(transform.position, pos);
            transform.position = pos;

            // 2026-11-30 mine (underground world): tunnel clamp —
            // the drivable area is the corridor network and the
            // rest is solid rock, so a player is projected back to
            // the nearest corridor centreline (max 6 m from it,
            // 1 m inside the 7 m wall) whenever they stray. Player
            // only, ground mode AND flying (build #68: a flyer
            // must stay out of the rock exactly like a driver —
            // the clamp is x/z only, so it never fights FollowAir's
            // y band); diving never happens down here.
            if (IsPlayerVehicle && MineGateway.IsUnderground && !diving)
            {
                Vector3 clampedPos = transform.position;
                UndergroundMine.ClampToTunnels(ref clampedPos);
                transform.position = clampedPos;
            }

            ResolveCollisions(forward);
            // 2026-11-30 moon (Jesse): spherical terrain — no
            // driving off the moon. Crossing the limb (d >= 350 m
            // from the moon's axis) while driving loops the vehicle
            // back to the landing plain (moon-local (0, -60), 60 m
            // south of the pad), heading and speed unchanged, still
            // driving — see SpaceEnvironment.TryWrapMoonLimb for
            // the rule. groundSnapped is cleared so FollowGround
            // snaps onto the plain the same frame instead of
            // lerping up from the limb height (~0 m). Player only,
            // ground mode only, in space only: flying/diving never
            // wrap, and NPCs never drive on the moon.
            if (IsPlayerVehicle && JumpGateSystem.IsInSpace && !flying && !diving)
            {
                Vector3 wrappedPos;
                if (SpaceEnvironment.TryWrapMoonLimb(transform.position, out wrappedPos))
                {
                    transform.position = wrappedPos;
                    groundSnapped = false;
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage(
                            "Looped around the moon — back at the landing plain", 2.5f);
                    }
                }
            }
            // 2026-12-05 (build #141): flight re-engaged by any
            // path while a stall runs (autopilot takeoff, garage
            // restore) ends the stall — the stall only lives
            // while flight is off. Diving ends it the same way
            // (unreachable in practice — the dive-entry check
            // above is gated on !stallActive — but belt and
            // braces: a stall must never outlive the descent).
            if (stallActive && (IsFlying || IsDiving))
            {
                CancelStall();
            }
            if (flying)
            {
                FollowAir(forward, dt);
            }
            else if (diving)
            {
                FollowDive(forward, dt);
            }
            else if (stallActive)
            {
                StallFall(dt);
            }
            else
            {
                FollowGround(forward, dt);
            }
            // Build #392 (Jesse): 1,000 m sky ceiling prompt —
            // after FollowAir has clamped Y and written the live
            // altitude readout, so the crossing test reads the
            // same ALT value the HUD shows.
            UpdateSkyCeilingPrompt();
            // 2026-11-29 exhaust animation: how hard the engine is
            // working (0 = idling, 1 = full throttle / boost). On the
            // ground it is the stick throttle; in the air the stick
            // is pitch, so it is the auto-forward fraction — the speed
            // slider fraction (2026-11-30; 0.6 flying / 0.4 diving by
            // default), BRAKE creep 0.1; BOOST is full. Input blocked
            // (dialogue / garage / destroyed) reads as idling.
            float exhaustDrive = 0f;
            if (!inputBlocked)
            {
                // Build #381 / v373 piece B: the planet approach
                // run burns full — the flame matches the ramp.
                if (IsBoosting || (autopilotActive && planetApproachActive))
                {
                    exhaustDrive = 1f;
                }
                else if (IsFlying || IsDiving)
                {
                    // STOP latched: idling, not cruising — a halted
                    // vehicle shows no cruise flame (same as the
                    // input-blocked idle above).
                    exhaustDrive = stopLatched
                        ? 0f
                        : brake
                            // 2026-12-04 (build #98): a player BRAKE in
                            // flight stops the vehicle, so no cruise
                            // flame (0); the autopilot's own final-
                            // approach brake still creeps at 0.1, and
                            // diving keeps its 0.1 creep.
                            ? (IsDiving ? DiveBrakeMinFraction : (autopilotActive ? FlyBrakeMinFraction : 0f))
                            : (IsPlayerVehicle ? InputProvider.SpeedSliderFraction
                                : (IsDiving ? DiveCruiseFraction : FlyCruiseFraction));
                }
                else
                {
                    exhaustDrive = Mathf.Clamp01(Mathf.Abs(throttle));
                }
            }
            UpdateThrusterGlow(exhaustDrive);
            UpdateFlyExhaust(exhaustDrive);
            UpdateExhaustFlame(exhaustDrive);

            // 2026-11-29: dive depth readout (mirrors the missile
            // lock line: live, never a toast; written every frame).
            if (IsPlayerVehicle && HUD.IsCreated)
            {
                if (IsDiving)
                {
                    HUD.Instance.SetDiveStatus("DIVING — " + Mathf.RoundToInt(DiveDepth) + " m");
                }
                else
                {
                    HUD.Instance.SetDiveStatus(null);
                }

                // 2026-11-29 (Jesse): altimeter readout — same
                // pattern as the dive line. Shows while flying
                // ("ALT — 127 m", metres above the terrain; in
                // space it is the absolute height); hidden on the
                // ground, and the dive line takes over under water.
                if (IsFlying && !IsDiving)
                {
                    HUD.Instance.SetAltitudeStatus("ALT — " + Mathf.RoundToInt(FlyTargetAltitude) + " m");
                }
                else
                {
                    HUD.Instance.SetAltitudeStatus(null);
                }
            }

            // 2026-12-19 (Jesse, build #417): dock pin — while
            // the garage is open the ship stays exactly at the
            // dock position, never past it. Enforced at the END
            // of Update, after every movement/settling/clamp
            // write this frame. A vehicle switched to inside the
            // garage has no pin yet: it captures its respawn
            // spot (the same spot) on its first garage frame.
            if (IsPlayerVehicle && GarageUI.Instance != null
                && GarageUI.Instance.IsOpen)
            {
                if (!dockStopActive)
                {
                    StopAtDockPosition();
                }
                transform.position = dockStopPosition;
                Speed = 0f;
                Velocity = Vector3.zero;
            }

            // 2026-11-29 (Jesse): fuel never runs out — there is no
            // fuel drain in any mode (driving, boosting, or flying).
            // This used to drain Fuel here (cruising/full-throttle
            // rates, x2 while flying, x3 while boosting, driven by the
            // stick throttle on the ground and the auto-forward
            // fraction in the air) and cap speed at 5 m/s when empty.
            // Fuel stays at FuelCapacity; the HUD gauge stays full
            // (build #436: no Refuel section in the hangars).
        }

        /// <summary>
        /// Build #392/#468/#541 (Jesse): climbing back up to
        /// ALT 1,000 (the sky ceiling) asks "Do you want to fly to
        /// space?" — never on planet entry/descent. YES jumps to this
        /// world's orbit (JumpGateSystem.RequestSkyAscent — the
        /// ground gate's own TeleportToSpace route, loading
        /// screen and station arrival included); NO stays in
        /// the sky. Repeat handling: fires once per manual
        /// ascending crossing of SkyCeilingPromptAltitude
        /// (999.5 m, ALT 1,000 on the readout), then stays
        /// disarmed until the ship descends below
        /// SkyCeilingPromptRearmAltitude (950 m) and climbs
        /// back — planet entry at the sky top, descent, and
        /// cruising at the ceiling never
        /// pop the display.
        /// Arrivals at the top of the sky never fire it
        /// (SyncHeading disarms; a crossing, not mere presence
        /// at the ceiling, is required). Manual flight only:
        /// autopilot / maneuver / stall / DRIVE descent /
        /// garage / dialogue crossings do not interrupt — the
        /// prompt stays armed for the next manual climb.
        /// While the display is up, inputBlocked holds the ship.
        /// </summary>
        private void UpdateSkyCeilingPrompt()
        {
            if (!IsPlayerVehicle)
            {
                return;
            }
            bool inSky = IsFlying && !IsDiving
                && !JumpGateSystem.IsInSpace
                && !MineGateway.IsUnderground;
            if (!inSky)
            {
                if (skyCeilingPromptOpen)
                {
                    // Mode left the sky under an open prompt
                    // (destroyed / docked / teleported): close
                    // it rather than strand the modal.
                    skyCeilingPromptOpen = false;
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.HideSkyCeilingPrompt();
                    }
                }
                // Build #468: leaving the sky (space, ground,
                // dive, dock) disarms — planet entry can never
                // inherit an armed prompt from before space.
                skyCeilingPromptArmed = false;
                prevSkyAltitude = -1f;
                return;
            }
            float altitude = FlyTargetAltitude;
            if (altitude <= SkyCeilingPromptRearmAltitude)
            {
                skyCeilingPromptArmed = true;
            }
            bool manual = !autopilotActive
                && maneuverTimer <= 0f
                && !stallActive
                && !driveDescentActive
                && (health == null || !health.Destroyed)
                && !(GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                && !DialogueUI.IsDialogueOpen
                && !PhotoMode.IsPhotoModeActive;
            float trigger = SkyCeilingPromptAltitude;
            if (skyCeilingPromptArmed && manual && !skyCeilingPromptOpen
                && prevSkyAltitude >= 0f
                && prevSkyAltitude < trigger
                && altitude >= trigger
                && HUD.Instance.ShowSkyCeilingPrompt(
                    () =>
                    {
                        bool ok = JumpGateSystem.RequestSkyAscent(
                            GameManager.CurrentWorld);
                        if (ok)
                        {
                            skyCeilingPromptOpen = false;
                        }
                        return ok;
                    },
                    () =>
                    {
                        skyCeilingPromptOpen = false;
                        skyCeilingPromptArmed = false;
                    }))
            {
                skyCeilingPromptOpen = true;
                skyCeilingPromptArmed = false;
            }
            prevSkyAltitude = altitude;
        }

        /// <summary>2026-12-10 (build #334): flyPitch is unwrapped
        /// in manual flight, so a bare sign test on it no longer
        /// says whether the nose is climbing or descending
        /// (270° is nose-down but &gt; 0). These read the actual
        /// vertical direction from sin(pitch), and the nearest
        /// level attitude (a multiple of 360°) for easing level.
        /// </summary>
        private static bool FlyPitchClimbing(float p)
        {
            return Mathf.Sin(p * Mathf.Deg2Rad) > 0f;
        }

        private static bool FlyPitchDescending(float p)
        {
            return Mathf.Sin(p * Mathf.Deg2Rad) < 0f;
        }

        private static float NearestLevelPitch(float p)
        {
            return 360f * Mathf.Round(p / 360f);
        }

        /// <summary>
        /// v5: airborne follow — the vehicle flies along its pitched
        /// nose direction (see Update: vertical speed = forward speed
        /// x sin(pitch)), so Y is held only by the 2–1,000 m clamp, not
        /// by a target-altitude lerp. At the ceiling/floor the pitch
        /// eases back to level (no snap, no pushing through the
        /// limit). Right after takeoff the vehicle rises to the 14 m
        /// hover on its own (takeoff assist) until the player gives
        /// pitch input. Landing is just IsFlying = false: FollowGround
        /// resumes and lerps Y back to the terrain.
        /// </summary>
        private void FollowAir(Vector3 forward, float dt)
        {
            Vector3 pos = transform.position;

            // 2026-12-01 (Jesse): barrel roll — while a roll runs
            // the angle advances 0..-360° (rolling right) over
            // BarrelRollDuration, added to the bank roll at the
            // rotation lines below. The flight path never changes:
            // position, heading and pitch are untouched, only the
            // attitude spins. 360° is exactly level again, so the
            // angle resets to 0 with no visual pop. Runs in space
            // too (this is above the space branch).
            if (barrelRollTimer > 0f)
            {
                barrelRollTimer -= dt;
                if (barrelRollTimer <= 0f)
                {
                    barrelRollTimer = 0f;
                    barrelRollAngle = 0f;
                }
                else
                {
                    barrelRollAngle = -360f * (1f - barrelRollTimer / BarrelRollDuration);
                }
            }

            // 2026-11-29 jump gate: in space there is no terrain to
            // follow — the vehicle flies in a fixed band around the
            // station (Y 60–500), the takeoff assist is cancelled
            // (it would chase a terrain height that does not exist
            // here), and the altitude readout is the absolute height.
            if (IsPlayerVehicle && JumpGateSystem.IsInSpace)
            {
                flyTakeoffAssist = false;
                // 2026-11-30 moon: the 60–500 m band has no terrain
                // — but the moon does. Over the moon disc the floor
                // is the moon's surface + 2 m, so a low flyer is
                // lifted over the rock instead of clipping through
                // it (the band clamp on its own would happily hold
                // y = 100 straight through the moon's cap, whose
                // top is y = 350). Off the moon the floor is the
                // plain 60 m band floor, as before.
                // Build #359: per-world floor (see SpaceMinYFor)
                // so the bounds-centre dock point is reachable.
                float spaceFloorY = JumpGateSystem.SpaceMinYFor(GameManager.CurrentWorld);
                float moonY;
                if (SpaceEnvironment.TryMoonHeight(pos.x, pos.z, out moonY))
                {
                    spaceFloorY = Mathf.Max(spaceFloorY, moonY + FlyMinAltitude);
                }
                // Build #380 (Jesse): manual space flight does
                // NOT ease flyPitch level at the band edges — that
                // ease (90°/s toward the nearest level) fought
                // the stick's 45°/s loop integration and flipped
                // a climbing loop back level at the ceiling, so a
                // 360° loop going up was impossible from ALT 500.
                // The Y clamp below still holds the band; the
                // ship loops in place against it. Autopilot keeps
                // the old ease exactly.
                // Build #381 / v373 piece B: the planet approach
                // keeps its pitch at the band edges (nose on the
                // disc above the ceiling); the Y clamp below
                // still owns altitude.
                if (autopilotActive && !planetApproachActive && pos.y >= JumpGateSystem.SpaceMaxY && FlyPitchClimbing(flyPitch))
                {
                    flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
                }
                else if (autopilotActive && !planetApproachActive && pos.y <= spaceFloorY && FlyPitchDescending(flyPitch))
                {
                    flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
                }
                pos.y = Mathf.Clamp(pos.y, spaceFloorY, JumpGateSystem.SpaceMaxY);
                transform.position = pos;
                FlyTargetAltitude = pos.y;
                float spaceLevelK = 1f - Mathf.Exp(-4f * dt);
                // 2026-11-29 flight banking: ease toward the bank
                // target (0 when not turning) instead of level.
                // 2026-12-01: + the barrel-roll angle (0 unless a
                // roll is running). 2026-12-03 (build #82): + the
                // maneuver roll angle (0 unless a maneuver runs).
                roll = Mathf.Lerp(roll, flyBankTarget, spaceLevelK);
                pitch = -flyPitch;
                if (manualSpaceFlight && spaceOrientationValid)
                {
                    // Build #390 (GoF2): full attitude from the
                    // orientation quaternion; bank/barrel/maneuver
                    // roll compose in ship-local space.
                    // Build #391 / v383: the visual lean replaces
                    // the speed-scaled bank here (input-proportional
                    // bank + pitch lean, ship-local, on top of the
                    // retained attitude) — visual only, velocity
                    // still follows spaceOrientation's nose.
                    transform.rotation = spaceOrientation
                        * Quaternion.Euler(spaceVisualPitchLean, 0f,
                            spaceVisualBank + barrelRollAngle
                            + maneuverRollAngle + dodgeRoll);
                }
                else
                {
                    transform.rotation = Quaternion.Euler(pitch, heading, roll + barrelRollAngle + maneuverRollAngle + dodgeRoll);
                }
                return;
            }

            // 2026-12-03 (build #68 — Jesse: fly in the mines): the
            // mine fly band. The tunnels are 14 m wide with 12 m of
            // headroom (floor -500, ceiling slab -488), so a flyer
            // lives in [FlyBandMinY, FlyBandMaxY] — 2 m clear of the
            // floor and the slab, the same 2 m the surface fly floor
            // uses. Same shape as the space branch above: the band
            // clamp, the takeoff assist capped at the band top (the
            // plain 14 m hover would sit above the ceiling), the
            // pitch eased level at the band edges, and the altitude
            // readout as height above the mine floor. X/Z stay in
            // the corridors via the tunnel clamp in Update — this
            // branch only ever owns Y. Player only (NPCs never go
            // underground); the ground branch below never runs here.
            if (IsPlayerVehicle && MineGateway.IsUnderground)
            {
                float mineMinY = UndergroundMine.FlyBandMinY;
                float mineMaxY = UndergroundMine.FlyBandMaxY;
                if (flyTakeoffAssist)
                {
                    float hoverY = Mathf.Min(UndergroundMine.FloorY + FlyDefaultAltitude, mineMaxY);
                    if (pos.y < hoverY)
                    {
                        if (!stopLatched)
                        {
                            pos.y = Mathf.Min(hoverY, pos.y + FlyTakeoffRiseSpeed * dt);
                        }
                    }
                    else
                    {
                        flyTakeoffAssist = false;
                    }
                    pos.y = Mathf.Min(pos.y, mineMaxY);
                }
                else
                {
                    if (pos.y >= mineMaxY && FlyPitchClimbing(flyPitch))
                    {
                        flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
                    }
                    else if (pos.y <= mineMinY && FlyPitchDescending(flyPitch))
                    {
                        flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
                    }
                    pos.y = Mathf.Clamp(pos.y, mineMinY, mineMaxY);
                }
                transform.position = pos;
                FlyTargetAltitude = pos.y - UndergroundMine.FloorY;
                float mineLevelK = 1f - Mathf.Exp(-4f * dt);
                roll = Mathf.Lerp(roll, flyBankTarget, mineLevelK);
                pitch = -flyPitch;
                transform.rotation = Quaternion.Euler(pitch, heading, roll + barrelRollAngle + maneuverRollAngle + dodgeRoll);
                return;
            }

            // Decks win over terrain (GroundHeight.At): flying low
            // over the bridge/rig/sky pad holds above the deck, not
            // the seabed/terrain far below it.
            // 2026-11-30 (Jesse, surfacing): over the ocean the water
            // surface is the fly floor — the seabed (down to -30,000 m
            // in the trench) must never drag a surfaced vehicle back
            // underwater; without this, surfacing above the trench
            // would be clamped straight back down to the trench floor
            // on the next frame. (Same latent trap for any flyer
            // crossing the trench — this closes it for all of them.)
            // A vehicle deliberately descending keeps the seabed
            // floor (see the minY branch below), so it can push
            // through the surface and the dive-entry check at the top
            // of Update converts it to a dive — flying into the water
            // still works.
            float rawGroundY = GroundY(pos.x, pos.z, pos.y);
            float groundY = rawGroundY;
            // 2026-11-30 (Jesse: ocean on all sides): over the ocean
            // on ANY side — the 2D outside-land-rect test, not the
            // old south-only z < ShoreZ (the water surface is the
            // fly floor wherever the seabed is below it).
            // 2026-12-06 (build #186 — Martian Prime): no WaterY
            // fly floor on Mars — there is no water surface there,
            // so a flyer over the outer skirt keeps the raw terrain
            // as its floor instead of an invisible plane at -1 m.
            bool overOcean = OceanBuilder.IsOutsideLandRect(pos)
                && WorldData.WorldForX(pos.x) != WorldId.Mars;
            if (overOcean && rawGroundY < OceanBuilder.WaterY)
            {
                groundY = OceanBuilder.WaterY;
            }

            // Takeoff assist: rise to the 14 m hover at 10 m/s until
            // the player takes over with the stick (or PageUp /
            // PageDown). While it runs, the 2 m floor clamp below is
            // skipped — the vehicle starts on the ground, 2 m under
            // the floor, and snapping it up would pop on takeoff.
            if (flyTakeoffAssist)
            {
                float hoverY = groundY + FlyDefaultAltitude;
                if (pos.y < hoverY)
                {
                    // STOP latched: hold position — do not rise (the
                    // assist is paused, not cancelled; it resumes
                    // on release). Without this the vehicle would
                    // keep climbing to the 14 m hover while STOP
                    // is held right after takeoff.
                    if (!stopLatched)
                    {
                        pos.y = Mathf.Min(hoverY, pos.y + FlyTakeoffRiseSpeed * dt);
                    }
                }
                else
                {
                    flyTakeoffAssist = false;
                }
                pos.y = Mathf.Min(pos.y, groundY + FlyMaxAltitude);
            }
            else
            {
                // Altitude clamp (2–1,000 m above terrain — or above
                // the water surface over the ocean, see above). If the
                // clamp bites while still pitched, ease the pitch back
                // to level at the same slew rate — level off, don't snap.
                // Descending over the ocean: the floor is the seabed,
                // not the surface, so a deliberate push-down carries
                // the vehicle through the water plane and into a dive
                // (the pitch block's altitude check still uses the raw
                // seabed height, so the push-down is never suppressed
                // over the ocean in the first place).
                // 2026-12-02 (build #31 — Jesse: Oil Rig plunge):
                // except near the rig deck — the deck only counts
                // in GroundY at y >= deckY - 0.5, so a vehicle
                // spiralling down just off the 40x40 deck (the
                // autopilot's orbit radius is up to ~37 m, wider
                // than the deck) would fall through the water
                // plane into a dive instead of landing (the seabed
                // under the rig is -30000 m). Within the rig
                // approach disc (deck + 40 m) and at or above deck
                // height, the descending floor is the deck top +
                // 2 m, so the descent stops at 8 m and the arrival
                // / landing finishes on the deck. Below deck
                // height the floor stays the seabed, so flying
                // under the deck and diving beside the rig still
                // works — and a vehicle that wants to dive just
                // flies 60 m out first.
                float rigDeckY = 0f;
                float descendBaseY = rawGroundY;
                // 2026-12-05 (build #162) — the rig approach only counts
                // when it fires; the sub-lava floor below needs
                // to know, so it can keep the deck floor.
                bool nearRigDeck = overOcean && FlyPitchDescending(flyPitch)
                    && OceanBuilder.TryRigApproachHeight(pos.x, pos.z, pos.y, out rigDeckY);
                if (nearRigDeck)
                {
                    descendBaseY = Mathf.Max(descendBaseY, rigDeckY);
                }
                // 2026-12-05 (build #162 — Jesse: fly below the
                // lava in the Void): over the Void lava sea
                // GroundY floors to the lava surface, so
                // descendBaseY would be WaterY and the fly floor
                // would sit at +1 m — a flyer could never push
                // through the plane, and one already below it
                // would be snapped straight back up through it
                // by the clamp. Over the lava the floor is the
                // raw seabed (the same reference Terran water
                // already gets through GroundY): a deliberate
                // push-down carries the vehicle under the lava,
                // and level flight below the plane holds there.
                // Player only — NPCs never descend to the lava.
                bool overVoidLava = IsPlayerVehicle
                    && GameManager.CurrentWorld == WorldId.Void
                    && overOcean && !MineGateway.IsUnderground
                    && !JumpGateSystem.IsInSpace;
                float voidSeabedY = 0f;
                if (overVoidLava)
                {
                    voidSeabedY = TerrainGenerator.SampleHeight(pos.x, pos.z);
                }
                float minY;
                if (overVoidLava && (pos.y < OceanBuilder.WaterY || FlyPitchDescending(flyPitch)))
                {
                    // Below the plane, or pushing down toward
                    // it: the floor is the seabed. Near a rig
                    // deck (no rig is built in Void, but the
                    // approach disc is position-routed) the deck
                    // floor still wins, so the descent stops
                    // above it.
                    float subLavaFloorY = nearRigDeck
                        ? Mathf.Max(voidSeabedY, rigDeckY)
                        : voidSeabedY;
                    minY = subLavaFloorY + FlyMinAltitude;
                }
                else
                {
                    minY = (overOcean && FlyPitchDescending(flyPitch))
                        ? descendBaseY + FlyMinAltitude
                        : groundY + FlyMinAltitude;
                }
                float maxY = groundY + FlyMaxAltitude;
                // (Edge case, documented: if the player cancels the
                // takeoff assist with a pull-down in the first frames
                // after takeoff, while still under the 2 m floor, the
                // hard clamp steps the vehicle up to the floor once —
                // at most 2 m, one frame, mid-takeoff. Every other
                // arrival at the floor comes from above, where the
                // clamp only trims a centimetre-scale overshoot.)
                // Build #381 (Jesse): sky ceiling/floor
                // flatten restored for manual flight too
                // (build #380 exempted it for pitch hold;
                // Jesse wants pitch to level back out in the
                // sky, holding only in space — the space
                // branch above keeps its manual exemption,
                // mine/dive unchanged).
                // Build #445 (Jesse video at the ceiling):
                // while a sky pitch-button attitude is held
                // (button down, released-and-latched, or
                // double-tap levelling) the ceiling/floor
                // clamp owns Y alone and never flattens the
                // pitch back to level — the 360 loop and the
                // released pitch survive at 1,000 m / 2 m.
                bool skyPitchHoldExempt = skyPitchHoldActive
                    && IsPlayerVehicle && !autopilotActive
                    && maneuverTimer <= 0f;
                if (!skyPitchHoldExempt && pos.y >= maxY && FlyPitchClimbing(flyPitch))
                {
                    flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
                }
                else if (!skyPitchHoldExempt && pos.y <= minY && FlyPitchDescending(flyPitch))
                {
                    flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
                }
                pos.y = Mathf.Clamp(pos.y, minY, maxY);
            }
            transform.position = pos;

            // Live altitude readout (m above terrain).
            FlyTargetAltitude = pos.y - groundY;

            float levelK = 1f - Mathf.Exp(-4f * dt);
            // 2026-11-29 flight banking: ease toward the bank target
            // (0 when not turning) instead of level.
            // 2026-12-01: + the barrel-roll angle (0 unless a roll
            // is running). 2026-12-03 (build #82): + the maneuver
            // roll angle (0 unless a maneuver runs).
            roll = Mathf.Lerp(roll, flyBankTarget, levelK);
            // flyPitch + = nose up; Unity Euler +X pitches the nose down.
            pitch = -flyPitch;
            transform.rotation = Quaternion.Euler(pitch, heading, roll + barrelRollAngle + maneuverRollAngle + dodgeRoll);
        }

        /// <summary>
        /// 2026-11-29: dive floor — the seabed, except the water
        /// station pad, whose deck (-1000 m) is below the surface and
        /// must catch the vehicle instead of the trench floor
        /// (-30000 m) under it. Decks ABOVE the water (bridge, rig,
        /// sky pad) never count: a diving vehicle under the bridge
        /// must not teleport up onto its deck.
        /// </summary>
        private static float DiveFloorY(Vector3 pos)
        {
            // 2026-12-08 (build #266 — Water World): the seabed
            // is the flat -30,000 m floor (OceanBuilder.SeabedDepth)
            // — SampleHeight answers phantom Terran-mirror hills
            // inside the land rect, which would put the dive floor
            // above the water surface there.
            float seabed = WorldData.WorldForX(pos.x) == WorldId.Water
                ? OceanBuilder.SeabedDepth
                : TerrainGenerator.SampleHeight(pos.x, pos.z);
            float deckY;
            // 2026-11-30 (Jesse): y-aware — a diving vehicle below
            // a floating pad (approaching under it) does not pop up
            // onto it; a vehicle descending onto it from above still
            // lands on it (see OceanBuilder.TryDeckHeightAtY).
            if (OceanBuilder.TryDeckHeightAtY(pos.x, pos.z, pos.y, out deckY)
                && deckY < OceanBuilder.WaterY)
            {
                return Mathf.Max(seabed, deckY) + DiveFloorClearance;
            }
            return seabed + DiveFloorClearance;
        }

        /// <summary>
        /// 2026-11-29: dive follow — free movement through the water
        /// column, mirroring FollowAir: Y is held only by the floor
        /// (seabed/deck + 0.5 m) and ceiling (0.5 m under the
        /// surface) clamps, pitch eases level at the limits. Exits
        /// to ground mode when the seabed rises shallow enough to
        /// stand on (driving back up the beach), and — since
        /// 2026-11-30, Jesse: surfacing switches fly mode on — to
        /// fly mode when the player ascends to the ceiling in open
        /// water (see the surfacing branch below). NPCs/raiders
        /// have no pitch input, so they cruise at their entry depth
        /// and chase in 2D (recorded, not a bug).
        /// </summary>
        private void FollowDive(Vector3 forward, float dt)
        {
            Vector3 pos = transform.position;
            float floorY = DiveFloorY(pos);
            float ceilingY = OceanBuilder.WaterY - DiveCeilingClearance;
            float seabed = TerrainGenerator.SampleHeight(pos.x, pos.z);
            // 2026-12-08 (build #266 — Water World): no beach
            // exit in Water — the phantom Terran-mirror hills
            // inside the land rect read above the waterline, so
            // without this guard a dive would be kicked into
            // drive mode mid-ocean.
            if (seabed > OceanBuilder.WaterY - DiveSubmergeDepth
                && !StrategicAutopilotActive
                && WorldData.WorldForX(pos.x) != WorldId.Water)
            {
                IsDiving = false;
                DiveDepth = 0f;
                flyPitch = 0f;
                manualDiveFlight = false;
                diveOrientationValid = false;
                // 2026-12-01 (Jesse): splash — driving back up the
                // beach out of the water. Player only, once: this
                // branch fires on the single frame the mode flips
                // back to ground driving.
                if (IsPlayerVehicle)
                {
                    AudioManager.PlaySplashOut();
                }
                FollowGround(forward, dt);
                return;
            }
            // 2026-11-30 (Jesse): surfacing — ascending to the
            // ceiling in open water exits the dive and switches fly
            // mode on, so the player can fly away from the surface.
            // Either ascent input counts: the ASCEND button / C key
            // (InputProvider.AscendHeld) or a pitch-up (climbing,
            // sin(flyPitch) > 0 — stick up / PageUp, still climbing
            // for a few frames at
            // the ceiling, where the pitch block has already eased
            // it toward 0). Player only: NPCs/raiders have no ascent
            // input and cruise at entry depth. The vehicle is lifted
            // just above the water plane in the same frame, or the
            // dive-entry check at the top of Update (IsInOcean needs
            // y < WaterY) would convert it straight back to a dive.
            // Takeoff assist is armed, so it rises to the 14 m hover
            // like a normal takeoff; FollowAir runs at once, so the
            // HUD switches from the dive line to the altimeter in the
            // same frame. Autopilot needs no handling here: any
            // ascent input disengages it in Update, and its dive leg
            // only ever descends.
            // Build #496: the depth hold never surfaces — a
            // double-tap at the ceiling levels and holds there
            // even while the nose is still slewing down from a
            // climb (FlyPitchClimbing) or the consumed ASCEND
            // press is still held (AscendHeld). The next fresh
            // ASCEND press clears the hold in Update and
            // surfaces through here as before.
            if (IsPlayerVehicle && !StrategicAutopilotActive
                && !diveDepthHoldActive
                && pos.y >= ceilingY - 0.05f
                && (InputProvider.AscendHeld || FlyPitchClimbing(flyPitch)
                    // 2026-12-01 (Jesse): DEST / AUTO from
                    // underwater — the autopilot's current waypoint
                    // needs the air (ground pad, sky pad, mine
                    // mouth, jump gate), so surface deterministically
                    // at the ceiling instead of hoping flyPitch is
                    // still positive there (see AutopilotWantsAir).
                    // A water route never wants air, so this never
                    // fires on a dive leg.
                    || AutopilotWantsAir()))
            {
                IsDiving = false;
                IsFlying = true;
                DiveDepth = 0f;
                flyPitch = 0f;
                manualDiveFlight = false;
                diveOrientationValid = false;
                pos.y = OceanBuilder.WaterY + 0.5f;
                transform.position = pos;
                flyTakeoffAssist = true;
                // 2026-12-01 (Jesse): splash — surfacing out of
                // the water into flight. Player only, once per
                // surfacing (this branch fires on the single frame
                // the mode flips).
                AudioManager.PlaySplashOut();
                FollowAir(forward, dt);
                return;
            }
            // Build #392: manual dive attitude is never eased
            // level at surface/floor — Y clamp only, player can
            // pitch through 360 against either limit (surfacing
            // exit above still fires when nose is climbing at
            // ceiling / ASCEND held; beach exit above unchanged).
            if (!manualDiveFlight && pos.y >= ceilingY && FlyPitchClimbing(flyPitch))
            {
                flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
            }
            else if (!manualDiveFlight && pos.y <= floorY && FlyPitchDescending(flyPitch))
            {
                flyPitch = Mathf.MoveTowards(flyPitch, NearestLevelPitch(flyPitch), FlyPitchSlewRate * dt);
            }
            pos.y = Mathf.Clamp(pos.y, floorY, ceilingY);
            transform.position = pos;
            // Build #496: the depth hold adopts the clamped Y —
            // rising terrain / the ceiling move the held depth
            // with the clamp instead of the movement step
            // snapping the vehicle back to the old depth.
            if (diveDepthHoldActive)
            {
                diveDepthHoldY = pos.y;
            }
            DiveDepth = OceanBuilder.WaterY - pos.y;
            float levelK = 1f - Mathf.Exp(-4f * dt);
            roll = Mathf.Lerp(roll, flyBankTarget, levelK);
            pitch = -flyPitch;
            if (manualDiveFlight && diveOrientationValid)
            {
                // Full attitude + visual lean/dodge in ship-local
                // space (lean settles on release; attitude holds).
                transform.rotation = diveOrientation
                    * Quaternion.Euler(spaceVisualPitchLean, 0f,
                        spaceVisualBank + dodgeRoll);
            }
            else
            {
                transform.rotation = Quaternion.Euler(pitch, heading, roll + dodgeRoll);
            }
        }

        /// <summary>
        /// v5: thruster glow brightness — bright while boosting, medium
        /// while flying, dim otherwise. The material is a per-vehicle
        /// instance (VehicleBuilder), so raiders are unaffected.
        /// 2026-11-29 exhaust animation: the brightness is now a live
        /// pulse — the base colour is the old three-level rule, scaled
        /// by a level (idle ~0.55, full throttle ~1.0) times a
        /// 2026-12-01 GoF2 look (Jesse: every vehicle's exhaust
        /// like the Galaxy on Fire 2 engine plumes): the bar drive
        /// below is unchanged, but the function no longer
        /// early-returns when the vehicle has no thruster bar — the
        /// DeLorean and mod vehicles have no bar, yet they DO have
        /// a rear flame now, and its materials (FlameBlueGlow /
        /// FlameOuterGlow / FlameCoreGlow, set by VehicleBuilder)
        /// need the same drive. The flame is driven in the model's
        /// own exhaust colour (FlameColor, default yellow — red
        /// for Batwings)
        /// at 2x the bar's emission level, with a white-hot core,
        /// hotter on BOOST.
        /// </summary>
        private void UpdateThrusterGlow(float drive)
        {
            float t = Time.time;
            float flicker = 0.6f * Mathf.Sin(t * 23.7f) + 0.4f * Mathf.Sin(t * 41.3f + 1.7f);
            float amp = 0.08f + 0.22f * drive;
            float level = (0.55f + 0.45f * drive) * (1f + amp * flicker);
            if (IsBoosting)
            {
                level *= 2f;
            }
            if (ThrusterGlow != null)
            {
                Color glow = IsBoosting
                    ? new Color(0.25f, 1.6f, 2.0f)
                    : IsFlying
                        ? new Color(0.10f, 0.9f, 1.2f)
                        : new Color(0.05f, 0.35f, 0.45f);
                ThrusterGlow.SetColor("_EmissionColor", glow * level);
            }
            float coreLevel = level * (IsBoosting ? 1.6f : 1f);
            if (ThrusterCoreGlow != null)
            {
                ThrusterCoreGlow.SetColor("_EmissionColor", new Color(1.9f, 1.9f, 1.8f) * coreLevel);
            }
            if (FlameBlueGlow != null)
            {
                // 2026-12-01 GoF2 look: the model's own exhaust
                // colour (default yellow — red for Batwings), 2x the
                // bar level — the flame is the brightest thing at
                // the rear, not the bar. The old hardcoded splash
                // blue (0.19, 0.40, 0.76) is gone; FlameColor
                // carries the per-model setting (Model Settings
                // exhaust colour).
                FlameBlueGlow.SetColor("_EmissionColor",
                    FlameColor * (level * 2f));
            }
            if (FlameOuterGlow != null)
            {
                // The transparent outer plume: same colour and drive
                // as the disc, so the plume and the nozzle face match.
                FlameOuterGlow.SetColor("_EmissionColor",
                    FlameColor * (level * 2f));
            }
            if (FlameCoreGlow != null)
            {
                FlameCoreGlow.SetColor("_EmissionColor",
                    new Color(1.9f, 1.9f, 1.8f) * coreLevel);
            }
            float pulse = 1f + 0.04f * flicker * (0.5f + 0.5f * drive);
            if (thrusterTransform != null)
            {
                thrusterTransform.localScale = thrusterBaseScale * pulse;
            }
            if (thrusterCoreTransform != null)
            {
                thrusterCoreTransform.localScale = thrusterCoreBaseScale * pulse;
            }
        }

        /// <summary>
        /// 2026-11-29: underside flight exhaust — visible only while
        /// flying. Toggles the whole "FlyExhaust" group on the
        /// IsFlying edge, so there is no per-frame SetActive churn
        /// and no one-frame flash on spawn (the builder creates the
        /// group inactive, and flyExhaustOn starts false to match).
        /// Raiders never fly, so theirs stays off. Null-safe.
        /// 2026-11-29 exhaust animation: while the group is active
        /// the four jets flicker (one shared material, so one
        /// emission value for all four) and pulse in length, each
        /// with its own phase so they do not throb in lockstep. The
        /// length pulse keeps each jet's bottom fixed (the tops grow
        /// up into the floor, hidden) so a jet never dips below the
        /// ground. The material + jet transforms are resolved lazily
        /// on first use (covers the player, NPC flyers — NpcAI
        /// switches their group on directly — and the police car, all
        /// of which build fresh per-vehicle materials). Animation is
        /// gated on the group's actual active state, not just
        /// IsFlying, for the same reason.
        /// </summary>
        private void UpdateFlyExhaust(float drive)
        {
            if (FlyExhaust == null)
            {
                return;
            }
            if (IsFlying != flyExhaustOn)
            {
                flyExhaustOn = IsFlying;
                FlyExhaust.SetActive(IsFlying);
            }
            if (!FlyExhaust.activeSelf)
            {
                return;
            }
            if (health != null && health.Destroyed)
            {
                return;
            }
            ResolveFlyJets();
            if (flyExhaustMat == null)
            {
                return;
            }
            float t = Time.time;
            float flicker = 0.6f * Mathf.Sin(t * 27.3f) + 0.4f * Mathf.Sin(t * 43.1f + 1.7f);
            float jetLevel = (0.8f + 0.3f * drive) * (1f + 0.2f * flicker);
            if (IsBoosting)
            {
                jetLevel *= 1.6f;
            }
            flyExhaustMat.SetColor("_EmissionColor", new Color(0.19f, 0.40f, 0.76f) * jetLevel);
            if (flyJetTransforms != null)
            {
                for (int i = 0; i < flyJetTransforms.Length; i++)
                {
                    Transform jet = flyJetTransforms[i];
                    if (jet == null)
                    {
                        continue;
                    }
                    float phase = i * 1.7f;
                    float s = 0.6f * Mathf.Sin(t * 27.3f + phase) + 0.4f * Mathf.Sin(t * 43.1f + phase * 2.3f);
                    float scaleY = flyJetBaseScaleY[i] * (1f + 0.18f * s);
                    Vector3 scale = jet.localScale;
                    scale.y = scaleY;
                    jet.localScale = scale;
                    Vector3 pos = jet.localPosition;
                    pos.y = flyJetBaseBottom[i] + scaleY;
                    jet.localPosition = pos;
                }
            }
        }

        /// <summary>2026-11-29 exhaust animation: one-time resolve of
        /// the fly-jet material (the first jet's sharedMaterial —
        /// all four jets of one vehicle share one fresh instance)
        /// and the per-jet transforms + base bottoms / heights for
        /// the bottom-fixed length pulse. Runs once, on first use.</summary>
        private void ResolveFlyJets()
        {
            if (flyJetsResolved || FlyExhaust == null)
            {
                return;
            }
            flyJetsResolved = true;
            int count = FlyExhaust.transform.childCount;
            if (count <= 0)
            {
                return;
            }
            Transform first = FlyExhaust.transform.GetChild(0);
            Renderer firstRenderer = first != null ? first.GetComponent<Renderer>() : null;
            if (firstRenderer != null)
            {
                flyExhaustMat = firstRenderer.sharedMaterial;
            }
            flyJetTransforms = new Transform[count];
            flyJetBaseBottom = new float[count];
            flyJetBaseScaleY = new float[count];
            for (int i = 0; i < count; i++)
            {
                Transform jet = FlyExhaust.transform.GetChild(i);
                flyJetTransforms[i] = jet;
                if (jet != null)
                {
                    flyJetBaseScaleY[i] = jet.localScale.y;
                    flyJetBaseBottom[i] = jet.localPosition.y - jet.localScale.y;
                }
            }
        }

        /// <summary>
        /// 2026-11-29 exhaust animation: the rear turbine flame
        /// (GoF2 style, splash look — bright blue outer flame,
        /// white-hot core, glow pool on the road). EVERY vehicle
        /// has one now (2026-11-29, Jesse: "make the engine
        /// exhaust of every vehicle look more like the exhaust in
        /// this picture" — the loading splash); it was Batmobile-
        /// only before. The blue outer flame and white-hot core
        /// grow with throttle / cruise and flare on BOOST (blue
        /// 0.19 m coasting → 0.35 m full throttle / flying →
        /// 0.51 m boosting; the core is ~70% of the blue, so the
        /// flame reads tapered: white core, coloured tip). Lengths
        /// shortened 70% 2026-11-29 at Jesse's request (bases
        /// 0.9 / 0.65 m → 0.27 / 0.195 m) — the splash change is
        /// about the flame's APPEARANCE (bigger, brighter, nozzle
        /// + glow pool), not restoring the old length. 2026-12-01
        /// GoF2 look: the bases are the model's exhaust settings
        /// again (outer 1.20 m by default) and there is one plume
        /// per engine mount. Length slews toward its target at
        /// 3 m/s with a ±12% flicker, so it grows/shrinks smoothly
        /// instead of popping. The flames show only while the
        /// engine is working (moving, flying or boosting) — a
        /// parked car in the hangar has no flame — and never while
        /// destroyed. The anchor z is per-plume
        /// (ThrusterFlameAnchorZs, set by the builder from each
        /// nozzle). Null-safe: a vehicle built without flame parts
        /// simply has no flame.
        /// </summary>
        private void UpdateExhaustFlame(float drive)
        {
            int plumeCount = ThrusterFlameBlues != null ? ThrusterFlameBlues.Count : 0;
            int coreCount = ThrusterFlameCores != null ? ThrusterFlameCores.Count : 0;
            if (plumeCount == 0 && coreCount == 0)
            {
                return;
            }
            bool destroyed = health != null && health.Destroyed;
            bool working = !destroyed && (IsFlying || IsBoosting || Mathf.Abs(Speed) > 0.5f || drive > 0.05f);
            float lengthFactor = IsBoosting ? 1.9f : IsFlying ? 1.3f : 0.7f + 0.6f * drive;
            // 2026-12-01 GoF2 look: the base lengths are the model's
            // exhaust settings (outer 1.20 m by default), not the old
            // 0.27 / 0.195 m stubs.
            float targetLength = working ? FlameBaseLength * lengthFactor : 0f;
            float targetCoreLength = working ? FlameCoreBaseLength * lengthFactor : 0f;
            float dt = Time.deltaTime;
            flameLength = Mathf.MoveTowards(flameLength, targetLength, 3f * dt);
            flameCoreLength = Mathf.MoveTowards(flameCoreLength, targetCoreLength, 3f * dt);
            bool show = flameLength > 0.02f;
            if (show != flameVisible)
            {
                flameVisible = show;
                for (int i = 0; i < plumeCount; i++)
                {
                    if (ThrusterFlameBlues[i] != null)
                    {
                        ThrusterFlameBlues[i].gameObject.SetActive(show);
                    }
                }
                for (int i = 0; i < coreCount; i++)
                {
                    if (ThrusterFlameCores[i] != null)
                    {
                        ThrusterFlameCores[i].gameObject.SetActive(show);
                    }
                }
                // 2026-11-29 rear-exhaust look: the glow pool on
                // the road under the nozzle follows the flame —
                // never visible while parked or destroyed.
                SetGlowSpillActive(show);
            }
            if (!flameVisible)
            {
                return;
            }
            UpdateGlowSpillAlpha(drive);
            float t = Time.time;
            for (int i = 0; i < plumeCount; i++)
            {
                if (ThrusterFlameBlues[i] == null)
                {
                    continue;
                }
                float anchorZ = ThrusterFlameAnchorZs != null && i < ThrusterFlameAnchorZs.Count
                    ? ThrusterFlameAnchorZs[i]
                    : ThrusterFlameAnchorZ;
                // Per-plume flicker phase so a multi-engine ship's
                // plumes don't pulse in perfect unison.
                float displayLength = flameLength * (1f + 0.12f * Mathf.Sin(t * 31f + i * 1.7f));
                SetFlameLength(ThrusterFlameBlues[i], anchorZ, displayLength);
            }
            for (int i = 0; i < coreCount; i++)
            {
                if (ThrusterFlameCores[i] == null)
                {
                    continue;
                }
                float anchorZ = ThrusterFlameAnchorZs != null && i < ThrusterFlameAnchorZs.Count
                    ? ThrusterFlameAnchorZs[i]
                    : ThrusterFlameAnchorZ;
                float displayCoreLength = flameCoreLength * (1f + 0.12f * Mathf.Sin(t * 31f + 1.3f + i * 1.7f));
                SetFlameLength(ThrusterFlameCores[i], anchorZ, displayCoreLength);
            }
        }

        /// <summary>2026-11-29 rear-exhaust look: the glow pool on
        /// the road under the rear nozzle (the splash's blue light
        /// spilling onto the wet road). Active only while the flame
        /// is visible; brightness follows throttle, hotter on BOOST.
        /// The material is resolved lazily from the spill quad's
        /// renderer (the builder sets ThrusterGlowSpill; vehicles
        /// without one simply have no pool).</summary>
        private void SetGlowSpillActive(bool active)
        {
            if (ThrusterGlowSpill == null)
            {
                return;
            }
            ThrusterGlowSpill.SetActive(active);
        }

        private void UpdateGlowSpillAlpha(float drive)
        {
            if (ThrusterGlowSpill == null || !ThrusterGlowSpill.activeSelf)
            {
                return;
            }
            if (glowSpillMaterial == null)
            {
                Renderer renderer = ThrusterGlowSpill.GetComponent<Renderer>();
                if (renderer == null)
                {
                    return;
                }
                glowSpillMaterial = renderer.material;
                if (glowSpillMaterial == null)
                {
                    return;
                }
            }
            float alpha = (0.20f + 0.30f * drive) * (IsBoosting ? 1.5f : 1f);
            Color c = glowSpillMaterial.GetColor("_BaseColor");
            c.a = Mathf.Clamp01(alpha);
            glowSpillMaterial.SetColor("_BaseColor", c);
        }

        /// <summary>2026-11-29 exhaust animation: sets one flame
        /// cylinder's length (local Y, axis along Z after its 90° X
        /// rotation) and re-centres it so its front face stays
        /// embedded 0.02 m inside the disc's rear face.</summary>
        private void SetFlameLength(Transform flame, float anchorZ, float length)
        {
            Vector3 scale = flame.localScale;
            scale.y = Mathf.Max(0.001f, length * 0.5f);
            flame.localScale = scale;
            Vector3 pos = flame.localPosition;
            pos.z = anchorZ - length * 0.5f;
            flame.localPosition = pos;
        }

        /// <summary>
        /// Build #390 / v381 piece B (Jesse): is this collider a
        /// BUILDING — the thing building-collision-off and the
        /// steering avoidance apply to? Buildings are the
        /// combined city/town meshes TownBuilder builds with
        /// colliders, identified by their GameObject name
        /// prefix (the nameSuffix / taper / chunk suffixes ride
        /// after the prefix, so StartsWith covers every world):
        /// the glass tower bodies (CityGlassBlue/Light, every
        /// taper — hero tower and Void/Terran/Earth infill
        /// included), the Apartment / Office / Poly ring-tower
        /// bodies, Jesse's Terran skyscraper / small building
        /// (ring batches and their _FallbackBox chunks) and the
        /// Terran infill collider-only tapered boxes, the Vossk
        /// town ring buildings (station-mesh bodies — they ARE
        /// Vossk's town buildings; the actual space station and
        /// the hangar exteriors are different objects and are
        /// NOT in this list), and the Mars outpost town bodies
        /// (one baked collider for all 8 towns; the Mars
        /// garages are separate HangarExterior shelters).
        /// Deliberately NOT buildings: hangar/garage shells,
        /// station structures, pads/decks (no colliders),
        /// GarageZone triggers, NPC/raider hulls, asteroids,
        /// rocks/props, stunt props, mine geometry, terrain.
        /// MeshCollider only — every building collider in the
        /// game is one, and the type check keeps a same-named
        /// primitive from ever matching.
        /// </summary>
        private static bool IsBuildingCollider(Collider col)
        {
            if (!(col is MeshCollider))
            {
                return false;
            }
            string name = col.gameObject.name;
            return name.StartsWith("CityGlassBlue")
                || name.StartsWith("CityApartmentGlass")
                || name.StartsWith("CityOfficeGlass")
                || name.StartsWith("CityPolyTower")
                || name.StartsWith("CityTerranSkyscraper")
                || name.StartsWith("CityTerranSmallBuilding")
                || name.StartsWith("CityTerranInfillCollider")
                || name.StartsWith("VosskStationBase")
                || name.StartsWith("MarsOutpostCollider");
        }

        /// <summary>
        /// Build #390: one avoidance probe ray — the nearest
        /// BUILDING hit within lookahead, or -1 when clear.
        /// Everything else the ray passes (terrain, NPCs, props,
        /// the hangar shell, triggers) is ignored, so the
        /// avoidance steers for buildings only and never
        /// swerves for a ship or a rock. A ray starting inside
        /// a building mesh does not hit its exit face (back
        /// faces are not raycast), so a ship already inside a
        /// footprint — collision is off — is not steered by
        /// that building; it simply passes through and the
        /// next building ahead still probes normally.
        /// </summary>
        private float ProbeBuilding(Vector3 origin, Vector3 dir,
            float lookahead, out Vector3 hitNormal)
        {
            hitNormal = Vector3.zero;
            float best = -1f;
            // 382: sphere cast, not a zero-width ray — the hull
            // has width, and corner/drift approaches the centre
            // ray missed until too late are caught by the sphere.
            int count = Physics.SphereCastNonAlloc(
                origin, BuildingAvoidRadius, dir,
                buildingProbeBuffer, lookahead);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = buildingProbeBuffer[i];
                if (hit.collider == null || hit.collider.isTrigger
                    || !IsBuildingCollider(hit.collider))
                {
                    continue;
                }
                if (best < 0f || hit.distance < best)
                {
                    best = hit.distance;
                    hitNormal = hit.normal;
                }
            }
            return best;
        }

        /// <summary>
        /// Build #390 / v381 piece B (Jesse — "turn off building
        /// collisions, ship/vehicle steers around buildings
        /// instead, flying and driving"): one frame of building
        /// steering avoidance. Returns the extra heading change
        /// (degrees) for this frame and refreshes
        /// buildingAvoidDeflect for the movement step.
        ///
        /// Manual player only. Gated OFF (state decays to
        /// neutral, returns 0) for: NPCs/raiders (external
        /// input), the autopilot and planet approach (untouched
        /// — their routes, arrival and docking behave exactly
        /// as before; they simply no longer get pushed out of
        /// a building they cross), space (no buildings; the
        /// station keeps its own rules), diving, the mine,
        /// maneuvers / barrel rolls / hill jumps / stunt loops
        /// / stalls / dodges (those own the trajectory), STOP,
        /// blocked input, inside any garage zone or with the
        /// garage open (docking/garage entry untouched), and
        /// near-zero speed (nothing to steer around yet).
        ///
        /// Probes: centre + two whiskers at
        /// +/-BuildingAvoidWhiskerDegrees, from the collision
        /// sphere's centre (position + 1 m), horizontal along
        /// the TRAVEL direction (reverse probes rearward), so
        /// flying below a roof probes the wall, flying above
        /// it probes clear air, and driving probes the wall —
        /// one rule for both. Lookahead scales with speed.
        ///
        /// Steering: a centre hit steers tangentially — toward
        /// the side with whisker clearance when one side is
        /// clearly freer, else along the wall tangent that
        /// keeps the travel direction's progress, else the
        /// last chosen side (hysteresis). Whisker-only hits
        /// (clipping a corner) steer away from that side,
        /// weaker. Urgency grows as the hit closes in; the
        /// signal is smoothed (fast attack, slower release)
        /// and capped under full player steer, and a player
        /// steering deliberately the other way scales it down
        /// — player intent wins. The heading term turns the
        /// nose; buildingAvoidDeflect additionally rotates the
        /// velocity tangentially in the movement step, so the
        /// ground track curves around the footprint smoothly
        /// instead of stopping against it.
        /// </summary>
        private float UpdateBuildingAvoidance(float dt, float steer,
            float speedRatio, bool diving, bool inputBlocked)
        {
            // Build #392 / v384 (Jesse): settings toggle for
            // auto building maneuvering. OFF = no steer-around
            // at all, signal zeroed this frame (no glide-out
            // deflection). GuardBuildingEntry is deliberately
            // NOT gated — see BuildingManeuverSettings.
            if (!BuildingManeuverSettings.Enabled)
            {
                buildingAvoidSteer = 0f;
                buildingAvoidDeflect = 0f;
                return 0f;
            }
            bool active = IsPlayerVehicle && !useExternalInput
                && !autopilotActive && !planetApproachActive
                && !inputBlocked && !stopLatched
                && maneuverTimer <= 0f && barrelRollTimer <= 0f
                && dodgeTimer <= 0f
                && !airJumping && !loopActive && !stallActive
                && !diving && !JumpGateSystem.IsInSpace
                && !MineGateway.IsUnderground
                && !(GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                && !GarageZone.PlayerInsideAnyZone
                && Mathf.Abs(Speed) > 1.5f;
            float desired = 0f;
            if (active)
            {
                float travelSign = Speed >= 0f ? 1f : -1f;
                float yawRad = heading * Mathf.Deg2Rad;
                Vector3 travelDir = new Vector3(
                    Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad)) * travelSign;
                // Travel-direction right (steer + = this way).
                Vector3 travelRight = new Vector3(
                    travelDir.z, 0f, -travelDir.x);
                Vector3 origin = transform.position + Vector3.up * 1f;
                float lookahead = Mathf.Clamp(
                    BuildingAvoidLookaheadMin
                        + Mathf.Abs(Speed) * BuildingAvoidLookaheadSeconds,
                    BuildingAvoidLookaheadMin, BuildingAvoidLookaheadMax);
                Vector3 centreNormal;
                float centreDist = ProbeBuilding(
                    origin, travelDir, lookahead, out centreNormal);
                float whiskerRad = BuildingAvoidWhiskerDegrees * Mathf.Deg2Rad;
                float cosW = Mathf.Cos(whiskerRad);
                float sinW = Mathf.Sin(whiskerRad);
                Vector3 leftDir = travelDir * cosW - travelRight * sinW;
                Vector3 rightDir = travelDir * cosW + travelRight * sinW;
                Vector3 whiskerNormal;
                float leftDist = ProbeBuilding(
                    origin, leftDir, lookahead, out whiskerNormal);
                float rightDist = ProbeBuilding(
                    origin, rightDir, lookahead, out whiskerNormal);
                // 382: outer whiskers at +/-42 deg — in dense
                // blocks they see the neighbouring tower the
                // inner pair threads between, so the chosen side
                // is the side with real clearance, and a wall
                // approached at an angle registers before the
                // centre probe is committed.
                float outerRad = 42f * Mathf.Deg2Rad;
                float cosO = Mathf.Cos(outerRad);
                float sinO = Mathf.Sin(outerRad);
                float outerLeftDist = ProbeBuilding(origin,
                    travelDir * cosO - travelRight * sinO,
                    lookahead, out whiskerNormal);
                float outerRightDist = ProbeBuilding(origin,
                    travelDir * cosO + travelRight * sinO,
                    lookahead, out whiskerNormal);
                if (outerLeftDist >= 0f
                    && (leftDist < 0f || outerLeftDist < leftDist))
                {
                    leftDist = outerLeftDist;
                }
                if (outerRightDist >= 0f
                    && (rightDist < 0f || outerRightDist < rightDist))
                {
                    rightDist = outerRightDist;
                }
                // Clearance per side: no hit = full lookahead.
                float leftClear = leftDist < 0f ? lookahead : leftDist;
                float rightClear = rightDist < 0f ? lookahead : rightDist;
                if (centreDist >= 0f)
                {
                    float urgency = 1f - centreDist / lookahead;
                    float side;
                    if (Mathf.Abs(leftClear - rightClear)
                        > 0.25f * lookahead)
                    {
                        // One side is clearly freer — go that way
                        // (corner approaches, gaps between towers).
                        side = rightClear > leftClear ? 1f : -1f;
                    }
                    else
                    {
                        // Tangential: the wall tangent that keeps
                        // making progress along the travel
                        // direction. Head-on (|tangentRight| ~ 1
                        // but either way round is equal progress)
                        // and flat-wall cases fall through to the
                        // hysteresis side when the tangent gives
                        // no clear preference.
                        Vector3 tangent = new Vector3(
                            centreNormal.z, 0f, -centreNormal.x);
                        if (Vector3.Dot(tangent, travelDir) < 0f)
                        {
                            tangent = -tangent;
                        }
                        float tangentRight = Vector3.Dot(tangent, travelRight);
                        float forwardIntoWall = -Vector3.Dot(
                            centreNormal, travelDir);
                        side = forwardIntoWall < 0.85f
                                && Mathf.Abs(tangentRight) > 0.25f
                            ? Mathf.Sign(tangentRight)
                            : buildingAvoidSide;
                    }
                    buildingAvoidSide = side;
                    desired = side * (0.25f + 0.75f
                        * urgency * Mathf.Sqrt(urgency));
                }
                else
                {
                    // No centre hit: a whisker clipping a corner
                    // nudges away from that side, weaker than a
                    // centre hit so threading a gap stays calm.
                    if (leftDist >= 0f)
                    {
                        float u = 1f - leftDist / lookahead;
                        desired += 0.45f * u * Mathf.Sqrt(u);
                    }
                    if (rightDist >= 0f)
                    {
                        float u = 1f - rightDist / lookahead;
                        desired -= 0.45f * u * Mathf.Sqrt(u);
                    }
                    if (desired != 0f)
                    {
                        buildingAvoidSide = Mathf.Sign(desired);
                    }
                }
                // 382 (Jesse video: ship drove straight through
                // the hero building): player steer no longer
                // cancels the avoidance. Steering away still
                // adds to it; holding the stick toward a building
                // curves around it instead of overriding into
                // the footprint. The swept guard below is the
                // hard backstop either way.
                _ = steer;
                _ = speedRatio;
                desired = Mathf.Clamp(desired,
                    -BuildingAvoidMaxSteer, BuildingAvoidMaxSteer);
            }
            // Smooth: fast attack toward a stronger signal,
            // slower release back to neutral — the steer-in is
            // prompt, the steer-out is a glide, never a snap.
            float steerRate = Mathf.Abs(desired) > Mathf.Abs(buildingAvoidSteer)
                || Mathf.Sign(desired) != Mathf.Sign(buildingAvoidSteer)
                ? 5.0f : 2.0f;
            buildingAvoidSteer = Mathf.MoveTowards(
                buildingAvoidSteer, desired, steerRate * dt);
            float deflectRate = Mathf.Abs(desired) > Mathf.Abs(buildingAvoidDeflect)
                || Mathf.Sign(desired) != Mathf.Sign(buildingAvoidDeflect)
                ? 6.0f : 2.5f;
            buildingAvoidDeflect = Mathf.MoveTowards(
                buildingAvoidDeflect, desired, deflectRate * dt);
            if (!active)
            {
                return 0f;
            }
            // Yaw authority: the vehicle's own turn rate, with a
            // floor so slow driving still steers around a wall
            // instead of creeping into it, capped at the full-
            // speed rate under boost.
            float authority = Mathf.Clamp(Mathf.Abs(speedRatio), 0.35f, 1f);
            return buildingAvoidSteer * Data.TurnRate * TurnSharpness
                * authority * dt * Mathf.Rad2Deg;
        }


        /// <summary>
        /// 382 (Jesse: "This should not happen" — ship through
        /// the hero building): swept backstop for the steering
        /// avoidance. Sphere-casts the frame displacement
        /// against BUILDING colliders only; on a hit, stops at
        /// the wall skin and slides the remaining motion along
        /// the wall tangent, iterating up to 4 times so a
        /// corner or a dense block (two walls in one frame)
        /// resolves wall by wall. Head-on: the tangential
        /// remainder is ~zero and the ship simply stops at the
        /// wall until the avoidance/player steer turns it —
        /// no thud, no damage, no Speed cut (building
        /// collision stays OFF; this is steering geometry).
        /// Player only, flying and driving, every world;
        /// autopilot included (its town arrivals slide around
        /// towers instead of crossing them). Exempt: space
        /// (no buildings), the mine (tunnel clamp owns it),
        /// garage open / inside a garage zone (docking entry
        /// untouched). If the ship already overlaps a
        /// building at frame start (teleport/spawn inside a
        /// footprint) the guard stands down for that frame so
        /// it can always exit — entry is what is prevented.
        /// NPCs/raiders keep their existing push-out.
        /// </summary>
        private Vector3 GuardBuildingEntry(Vector3 from, Vector3 to)
        {
            if (!IsPlayerVehicle || JumpGateSystem.IsInSpace
                || MineGateway.IsUnderground
                || (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                || GarageZone.PlayerInsideAnyZone)
            {
                return to;
            }
            Vector3 start = from + Vector3.up * 1f;
            // Already inside a footprint: allow the exit.
            int overlapCount = Physics.OverlapSphereNonAlloc(
                start, BuildingAvoidRadius, overlapBuffer);
            for (int i = 0; i < overlapCount; i++)
            {
                Collider c = overlapBuffer[i];
                if (c != null && !c.isTrigger
                    && !c.transform.IsChildOf(transform)
                    && IsBuildingCollider(c))
                {
                    return to;
                }
            }
            Vector3 current = start;
            Vector3 remaining = (to + Vector3.up * 1f) - start;
            for (int iter = 0; iter < 4; iter++)
            {
                float dist = remaining.magnitude;
                if (dist < 0.0001f)
                {
                    break;
                }
                Vector3 dir = remaining / dist;
                int count = Physics.SphereCastNonAlloc(
                    current, BuildingAvoidRadius, dir,
                    buildingProbeBuffer, dist);
                float bestDist = -1f;
                Vector3 bestNormal = Vector3.zero;
                for (int i = 0; i < count; i++)
                {
                    RaycastHit hit = buildingProbeBuffer[i];
                    if (hit.collider == null || hit.collider.isTrigger
                        || hit.collider.transform.IsChildOf(transform)
                        || !IsBuildingCollider(hit.collider))
                    {
                        continue;
                    }
                    if (bestDist < 0f || hit.distance < bestDist)
                    {
                        bestDist = hit.distance;
                        bestNormal = hit.normal;
                    }
                }
                if (bestDist < 0f)
                {
                    current += remaining;
                    remaining = Vector3.zero;
                    break;
                }
                // Advance to just short of the wall, then slide
                // what is left along the tangent plane. The
                // normal is used whole (not flattened): a roof
                // descent slides horizontally across the roof
                // edge instead of sinking through it, and a
                // wall slide keeps the climb/descent component.
                float advance = Mathf.Max(bestDist - 0.05f, 0f);
                current += dir * advance;
                Vector3 leftover = remaining - dir * advance;
                float intoWall = Vector3.Dot(leftover, bestNormal);
                if (intoWall < 0f)
                {
                    leftover -= bestNormal * intoWall;
                }
                remaining = leftover;
            }
            return current - Vector3.up * 1f;
        }

        /// <summary>
        /// Sphere-overlap push-out vs building/prop colliders (§2).
        /// Triggers (garage zones) and our own colliders are ignored.
        /// A hit pushes the vehicle out along the normal and kills a
        /// fraction of its speed.
        /// The terrain is the GROUND, not an obstacle — FollowGround
        /// already keeps the vehicle on it — so the TerrainCollider is
        /// excluded here. (v4 fix: the overlap sphere is centred 1 m
        /// above the vehicle with radius 2.4 m, so it intersected the
        /// TerrainCollider every frame; each hit multiplied Speed by 0.6
        /// — equilibrium ~0.55 m/s, ~2 km/h on the speedometer, so the
        /// joystick felt dead — and shoved the vehicle along the terrain
        /// surface normal, up to ~1.4 m/frame, which on slopes has a
        /// large horizontal component and hurled the vehicle downhill
        /// at ~30 m/s. The player could not steer it and the objective
        /// distance grew while the speedo read ~0. Only building/prop
        /// colliders belong in this test.)
        /// </summary>
        private void ResolveCollisions(Vector3 forward)
        {
            // 2026-12-01 (Jesse): nothing may collide with the
            // player while in the hangar. The docked-hide
            // (GarageUI.SetOutsideVehiclesHidden) is renderers-only,
            // so NPCs / raiders / moon rovers keep driving with live
            // root BoxColliders — and this push-out is the game's
            // only physical collision response, so an NPC passing
            // within 2.4 m of the parked vehicle shoved it (and
            // played the thud) every frame. While the garage is open
            // the parked vehicle is exempt: no push-out, no thud, no
            // speed cut. Player only: NPC controllers are disabled
            // and never reach this method. The player's own collider
            // is deliberately NOT disabled: the GarageZone trigger
            // and the hangar SpinHit raycast both need it live
            // while docked.
            // 2026-12-03 (build #81, Jesse): "When the user docks
            // at the hangar, there should be no collision and no
            // collision sound." The Dec 1 gate only covered the
            // open garage — but the garage is still closed through
            // the whole docking approach (entering the zone,
            // driving / flying in through the doorway, landing on
            // the pad, waiting for INTERACT or auto-dock), so the
            // hangar shell (Arch / Shell / DoorFrame MeshColliders)
            // and any NPC ship inside the zone could still shove
            // the player, play the thud, and tick 5 HP collision
            // damage on the way in. The gate now also covers being
            // inside any garage zone (GarageZone.
            // PlayerInsideAnyZone): the zone sphere IS the hangar
            // for gameplay (25 m towns, 15–20 m stations), so
            // inside it the hangar is a safe zone — no push-out, no
            // thud, no damage, on either side (the NPC tick is
            // called from this same method, so it is suppressed
            // too). The first frame after LEAVE still collides
            // normally only once the player has left the zone; a
            // player who closes the garage while still standing in
            // it stays collision-free until they drive out. Outside
            // every zone the gate lifts and collisions are exactly
            // as before — same 2.4 m sphere, same thud, same 5 HP
            // tick, same anti-collision shield intake.
            // Build #381 / v373 piece B: the planet approach run
            // is collision-exempt like the hangar safe zone — at
            // travel speed a station / asteroid clip would cut
            // Speed 40%, tick damage and shove the ship off the
            // straight line to the disc. The flight is a travel
            // run, not a docking approach; collisions resume the
            // frame it ends.
            if (IsPlayerVehicle
                && ((GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                    || GarageZone.PlayerInsideAnyZone
                    || planetApproachActive))
            {
                return;
            }
            const float radius = 2.4f;
            Vector3 center = transform.position + Vector3.up * 1f;
            int count = Physics.OverlapSphereNonAlloc(center, radius, overlapBuffer);
            bool hit = false;
            for (int i = 0; i < count; i++)
            {
                Collider col = overlapBuffer[i];
                if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (col is TerrainCollider)
                {
                    continue;
                }
                // v683 (Jesse 2027-01-02): no collision with a
                // Terran carrier -- the player must be able to
                // land onto it and dock in its hangar. The
                // static dockable carrier's colliders are
                // already disabled (SpaceEnvironment), but a
                // roaming NPC carrier flagship carries a live
                // hull collider, and this push-out (plus the
                // speed cut / thud / ship-collision tick below)
                // shoved the player off its deck. Carrier hull
                // colliders are skipped outright: no push-out,
                // no speed cut, no thud, no collision damage.
                // Weapons still hit the carrier (raycasts are
                // untouched), and every other ship collides
                // exactly as before.
                if (IsTerranCarrierCollider(col))
                {
                    continue;
                }
                // Build #390 / v381 piece B (Jesse — building
                // collisions OFF): a BUILDING collider never
                // pushes the player out, never cuts Speed, never
                // plays the thud — the steering avoidance
                // (UpdateBuildingAvoidance) manoeuvres the
                // ship/vehicle around the footprint instead,
                // flying (below the roof) and driving, in every
                // world. The colliders themselves stay live in
                // the scene: weapon raycasts, NPC raycasts and
                // NPC/raider push-out (external input — the skip
                // is player-only) are all untouched. Everything
                // that is NOT a building keeps colliding exactly
                // as before: hangar/garage shell (Arch / Shell /
                // DoorFrame and the custom station exteriors),
                // NPC/raider hulls (ship-collision damage
                // below), asteroids (bump shatter below), rocks
                // and other props, stunt props, mine geometry.
                // GarageZone triggers were never collided with
                // (isTrigger skip above) and the inside-a-zone
                // safe gate above still owns docking entry.
                if (IsPlayerVehicle && IsBuildingCollider(col))
                {
                    continue;
                }
                // Build #120: inside recovery — the vehicle centre is
                // already INSIDE this box collider (tunnelled through
                // the 2.4 m band in one frame at boost speed on a
                // lagging phone, or spawned inside a prop). The
                // ClosestPoint path below would push the WRONG way
                // here (the nearest face is behind the centre, so it
                // shoves the car deeper in) or skip outright (nearest
                // face further than the radius). Push out along the
                // minimum-penetration local axis instead — exact for
                // a box (local-space containment, rotation- and
                // scale-aware), so no false push past a rotated
                // box's corner. BoxCollider only: MeshColliders
                // (town buildings, hangar shell) keep the existing
                // ClosestPoint path untouched.
                BoxCollider boxCol = col as BoxCollider;
                if (boxCol != null)
                {
                    Vector3 local = boxCol.transform.InverseTransformPoint(center);
                    Vector3 bc = boxCol.center;
                    Vector3 half = boxCol.size * 0.5f;
                    Vector3 toMin = local - (bc - half);
                    Vector3 toMax = (bc + half) - local;
                    if (toMin.x >= 0f && toMin.y >= 0f && toMin.z >= 0f
                        && toMax.x >= 0f && toMax.y >= 0f && toMax.z >= 0f)
                    {
                        float penX = Mathf.Min(toMin.x, toMax.x);
                        float penY = Mathf.Min(toMin.y, toMax.y);
                        float penZ = Mathf.Min(toMin.z, toMax.z);
                        Vector3 pushLocal;
                        if (penX <= penY && penX <= penZ)
                        {
                            pushLocal = new Vector3(
                                toMin.x < toMax.x ? -(penX + 0.05f) : (penX + 0.05f), 0f, 0f);
                        }
                        else if (penY <= penZ)
                        {
                            pushLocal = new Vector3(0f,
                                toMin.y < toMax.y ? -(penY + 0.05f) : (penY + 0.05f), 0f);
                        }
                        else
                        {
                            pushLocal = new Vector3(0f, 0f,
                                toMin.z < toMax.z ? -(penZ + 0.05f) : (penZ + 0.05f));
                        }
                        transform.position += boxCol.transform.TransformVector(pushLocal);
                        center = transform.position + Vector3.up * 1f;
                        hit = true;
                        HandleShipCollision(col);
                        continue;
                    }
                }
                Vector3 closest = col.ClosestPoint(center);
                Vector3 push = center - closest;
                float dist = push.magnitude;
                if (dist >= radius)
                {
                    continue;
                }
                Vector3 dir = dist > 0.001f ? push / dist : -forward;
                transform.position += dir * (radius - dist);
                center = transform.position + Vector3.up * 1f;
                hit = true;
                // Build #44: this contact is also a ship collision
                // when the collider belongs to an NPC vehicle — the
                // push-out above is the game's own collision response,
                // so damage fires exactly when it fires (never on a
                // near miss). Buildings / props / terrain have no
                // NpcAI / RaiderAI and are ignored here.
                HandleShipCollision(col);
                // Build #190 (Jesse: "I want it shatter when Bumped
                // too"): this contact is also a bump on an asteroid
                // when the collider belongs to a rock — the push-out
                // firing IS the bump, so it counts toward the 3-hit
                // shatter exactly when the ship genuinely touches
                // the rock (never on a near miss). Player only, like
                // HandleShipCollision above: NPC controllers are
                // disabled and never reach this method. The
                // per-bump cooldown and the drilling suppression
                // live in Asteroid.RegisterBump.
                if (IsPlayerVehicle)
                {
                    Asteroid bumpedRock =
                        col.GetComponentInParent<Asteroid>();
                    if (bumpedRock != null)
                    {
                        bumpedRock.RegisterBump(true);
                    }
                }
            }
            if (hit)
            {
                Speed *= 0.6f;
                // v6: collision thud (player only; AudioManager rate-
                // limits it so a scrape cannot spam the sound).
                if (IsPlayerVehicle)
                {
                    AudioManager.PlayThud();
                }
            }
        }

        /// <summary>
        /// Build #44 (Jesse 2026-12-02): ship-to-ship collision
        /// damage. Called from ResolveCollisions for every collider
        /// the push-out actually contacts — the 2.4 m overlap sphere
        /// is centred on the player, so an NPC box only reaches it
        /// when the hulls genuinely touch; a fly-past at any real
        /// separation never fires (the test is conservative: for a
        /// big player hull it fires late, never early, and it is the
        /// same test the game's own push-out already uses).
        /// Player only: NPC controllers are disabled and never reach
        /// ResolveCollisions, so this runs once per pair, from the
        /// player side. No damage while the garage is open or the
        /// player is inside a garage zone (build #81) — the
        /// ResolveCollisions gate above already returns before any
        /// contact is processed, and ApplyCollisionDamage re-checks
        /// the garage block itself (garage-open only — the zone
        /// case is covered by the ResolveCollisions gate, the only
        /// caller of this path).
        /// "Other ships" = NPC vehicles only (traffic, raiders,
        /// police). Moon rovers (NpcAI with IsMoonNpc) are excluded
        /// by Jesse's rule; ambient creatures have no NpcAI /
        /// RaiderAI and never reach here; stations are not vehicles.
        /// Damage only — no bouncing, pushing or deflection beyond
        /// the push-out that already exists.
        /// </summary>
        /// <summary>v683 (Jesse): true for a Terran carrier
        /// hull collider -- the roaming NPC flagship
        /// (NpcAI Vehicle Gof2TerranCarrier) or the static
        /// dockable carrier display hull
        /// (SpaceStationTerranCarrier*, colliders already
        /// disabled there; this is the belt to that braces).
        /// Read by ResolveCollisions so the carrier never
        /// collides with the player.</summary>
        private static bool IsTerranCarrierCollider(Collider col)
        {
            NpcAI npc = col.GetComponentInParent<NpcAI>();
            if (npc != null
                && npc.Vehicle == VehicleId.Gof2TerranCarrier)
            {
                return true;
            }
            Transform root = col.transform.root;
            return root != null
                && root.name.StartsWith("SpaceStationTerranCarrier");
        }

        private void HandleShipCollision(Collider col)
        {
            if (!IsPlayerVehicle || col == null)
            {
                return;
            }
            NpcAI npc = col.GetComponentInParent<NpcAI>();
            RaiderAI raider = npc == null ? col.GetComponentInParent<RaiderAI>() : null;
            if (npc == null && raider == null)
            {
                return;
            }
            // Moon rovers are NpcAI in moon mode — excluded.
            if (npc != null && npc.IsMoonNpc)
            {
                return;
            }
            // 2026-12-30 (Jesse): collision DAMAGE only with
            // hostiles. Allies (wingmen/defenders) and neutrals —
            // including pirates who turned neutral after being
            // paid — take no collision damage and deal none to
            // the player. The physical push-out / speed cut in
            // ResolveCollisions still happens; only the damage
            // tick is skipped. Raiders are hostile by definition.
            if (npc != null && !npc.IsHostile)
            {
                return;
            }
            VehicleHealth npcHealth = col.GetComponentInParent<VehicleHealth>();
            if (npcHealth == null || npcHealth.Destroyed)
            {
                return;
            }
            ApplyCollisionDamageToPair(npcHealth, npc);
        }

        /// <summary>
        /// One collision tick for the (player, NPC) pair: both ships
        /// take CollisionDamageAmount through the silent collision
        /// path, at most once per CollisionDamageCooldownSeconds per
        /// pair, so a sustained scrape or a long overlap ticks
        /// about once a second instead of melting either hull.
        /// The 3-hit rule is preserved by construction: collision
        /// damage goes through VehicleHealth.ApplyCollisionDamage,
        /// which fires neither OnHit (so it never counts toward
        /// NpcAI's provoke count and never turns a neutral hostile)
        /// nor OnDamaged — and an unprovoked neutral is floored at
        /// 1 HP here, mirroring NpcAI.OnHit's floor-heal: the tick
        /// is clamped to shield + armour + (hull − 1), so bumps
        /// alone can never kill it and therefore can never trigger
        /// the police response (Terran) or Vossk retaliation, both
        /// of which fire only from NpcAI.Die on a NEUTRAL death.
        /// Police and already-hostile NPCs have no floor (their
        /// OnHit returns early with no floor either), and raiders —
        /// hostile from spawn — have none: a ram-kill of one follows
        /// the existing death paths (RaiderAI.Die → OnRaiderKilled
        /// counts ANY raider death, same as a weapon kill).
        /// </summary>
        private void ApplyCollisionDamageToPair(VehicleHealth npcHealth, NpcAI npc)
        {
            if (npcHealth == null || npcHealth.Destroyed)
            {
                return;
            }
            float now = Time.time;
            float lastTime;
            if (collisionDamageTimes.TryGetValue(npcHealth, out lastTime))
            {
                if (now - lastTime < CollisionDamageCooldownSeconds)
                {
                    return;
                }
            }
            else if (collisionDamageTimes.Count >= CollisionDamageTimesCap)
            {
                collisionDamageTimes.Clear();
            }
            collisionDamageTimes[npcHealth] = now;

            float amount = CollisionDamageAmount;
            // Build #451 follow-up: Reinforced Ram Plate —
            // +100% collision damage DEALT while driving.
            // The player's own intake stays the base amount.
            float dealt = amount;
            if (!IsFlying && !IsDiving)
            {
                dealt *= 1f + EquipmentEffects
                    .GroundDrivingForCurrentVehicle()
                    .GroundRamPct / 100f;
            }
            if (npc != null && !npc.IsHostile && npc.PlayerHitCount < NpcAI.HitsToProvoke)
            {
                // Unprovoked neutral: clamp the tick so the hull
                // can never drop below 1 HP (pools drain first,
                // exactly like weapon damage).
                float safe = npcHealth.ShieldPool + npcHealth.ArmourPool
                    + Mathf.Max(0f, npcHealth.Health - 1f);
                if (safe <= 0f)
                {
                    return;
                }
                dealt = Mathf.Min(dealt, safe);
            }

            npcHealth.ApplyCollisionDamageFromPlayer(dealt);
            ApplyPlayerCollisionDamage(amount);
        }

        /// <summary>
        /// The player's own intake of a collision tick, split out
        /// so build #45 (anti-collision shield tiers) has one place
        /// to scale it: the shield reduces what the PLAYER takes
        /// (tier 4 = zero) and never reduces what the player deals
        /// — the NPC tick above is always the full amount.
        /// 2026-12-02 (build #45, Jesse): the fitted anti-collision
        /// shield (EquipmentEffects.AntiCollisionBlockPct — Fender
        /// 25 / Buffer 50 / Impact 75 / Aegis 100) blocks that
        /// percentage of this tick before it reaches the pools;
        /// Aegis (100%) takes zero collision damage. The block
        /// applies ONLY here, on the taken side — the dealt tick
        /// (npcHealth.ApplyCollisionDamage above) is a separate
        /// call and is never scaled. Weapon damage, NPC fire and
        /// crush never pass through this method.
        /// </summary>
        private void ApplyPlayerCollisionDamage(float amount)
        {
            if (health == null)
            {
                return;
            }
            float blockPct = EquipmentEffects.AntiCollisionBlockPct();
            if (blockPct >= 100f)
            {
                return;
            }
            if (blockPct > 0f)
            {
                amount *= 1f - blockPct / 100f;
            }
            health.ApplyCollisionDamage(amount);
        }

        /// <summary>Build #29: clears the stunt air-control state
        /// (air yaw/pitch offsets and turn rates). Called wherever
        /// airJumping is cleared (landing, snap, mode change, loop
        /// entry) so a stale rotation never resumes.</summary>
        private void ClearStuntAir()
        {
            stuntAirPitch = 0f;
            stuntAirYaw = 0f;
            stuntTurnX = 0f;
            stuntTurnY = 0f;
            stuntAirSmooth = 0f;
        }

        /// <summary>Build #29: landing hook — evaluates the clean
        /// landing from the touchdown attitude (CD2 §3.6 thresholds),
        /// tells the scoring system (the combo ends on every landing,
        /// clean or not), then folds the air yaw into the heading so
        /// the car keeps driving the way its nose points, and clears
        /// the air state. Called from FollowGround's landing branch
        /// while airJumpVy is still the impact speed.</summary>
        private void EvaluateStuntLanding()
        {
            float tilt = Vector3.Angle(transform.up, Vector3.up);
            float yawMis = Mathf.Abs(Mathf.DeltaAngle(0f, stuntAirYaw));
            float speed = Mathf.Abs(Speed);
            float totalSpeed = Mathf.Sqrt(speed * speed + airJumpVy * airJumpVy);
            float vertShare = totalSpeed > 0.1f ? Mathf.Abs(airJumpVy) / totalSpeed : 1f;
            bool clean = StuntScoring.EvaluateCleanLanding(tilt, yawMis, speed, vertShare);
            if (StuntScoring.Instance != null)
            {
                StuntScoring.Instance.OnLanded(clean);
            }
            heading = Mathf.Repeat(heading + stuntAirYaw, 360f);
            ClearStuntAir();
        }

        /// <summary>
        /// Ground follow: Y from TerrainGenerator.SampleHeight, pitch/roll
        /// from terrain samples ahead/behind and left/right, all lerped
        /// so the vehicle never snaps (§2).
        /// 2026-12-01 (Jesse): hill-jump airtime — monster-truck
        /// style. Cresting a hill at speed launches the vehicle off
        /// the crest instead of hugging the terrain down the far
        /// side: while airborne the y is ballistic (rise gravity
        /// 6 — floaty at the top — then fall gravity 20, back down
        /// quickly), the speed and heading carry straight through,
        /// and the nose holds slightly up until landing, when the
        /// vehicle re-snaps to the terrain and keeps driving. No
        /// landing damage — feel only. Slow over the same crest
        /// (under HillJumpMinSpeed, 15 m/s) it just follows the
        /// ground. Ground mode only, mine excluded (the tunnels
        /// have roofs). The ground-driving autopilot drives this
        /// same method, so it jumps too — consistent, not special.
        /// </summary>
        private void FollowGround(Vector3 forward, float dt)
        {
            Vector3 pos = transform.position;
            // 2026-12-02 (build #27 — CD2 stunt loops): the loop lock.
            // Entry is checked when not locked (bottom point, heading
            // in, at speed); while locked the angle is tracked unwrapped
            // (0 -> 360 through the top). The lock releases when the
            // angle completes (360 full loop, 180 half-loop — the track
            // ends at the top) or when the vehicle leaves the tube.
            // Player only, ground mode only (FLY is not blocked in the
            // stunt area, but a flyer never enters a loop this way).
            if (IsPlayerVehicle && !MineGateway.IsUnderground && !JumpGateSystem.IsInSpace)
            {
                if (!loopActive)
                {
                    int entry = StuntArea.TryLoopEntry(pos, forward, Speed);
                    if (entry >= 0)
                    {
                        loopActive = true;
                        loopIndex = entry;
                        loopAngle = 0f;
                        // The loop owns the pitch from here (build #29).
                        ClearStuntAir();
                    }
                }
                else
                {
                    float prevLoopAngle = loopAngle;
                    loopAngle = StuntArea.LoopAngle(loopIndex, pos, loopAngle);
                    // Build #29: loop-top crossing fires GAP_LOOP (+250,
                    // §4.1) — the angle passes 180 deg at the top.
                    if (prevLoopAngle < 180f && loopAngle >= 180f
                        && StuntScoring.Instance != null)
                    {
                        StuntScoring.Instance.OnLoopTop(loopIndex);
                    }
                    bool half = StuntArea.LoopIsHalf(loopIndex);
                    bool done = half ? loopAngle >= 180f : loopAngle >= 360f;
                    float offTube;
                    bool onTube = StuntArea.LoopHeight(loopIndex, pos.x, pos.z, loopAngle, out offTube);
                    if (done || !onTube)
                    {
                        loopActive = false;
                        loopIndex = -1;
                        // Normalise the pitch back to [-180, 180] so the
                        // normal pitch lerp does not swing the vehicle
                        // through a full turn on exit (360 -> 0).
                        pitch = Mathf.Repeat(pitch + 180f, 360f) - 180f;
                    }
                }
            }
            // 2026-12-02 (build #29 — CD2 stunt controls): air control
            // while airborne in ground mode. CD2's ApplyTurning (§5.2):
            // tilt (pitch) and steer (yaw) feed turn rates at 250
            // deg/s^2 with 1.5/s decay (terminal ~167 deg/s). The
            // stick's vertical axis is the tilt (up = nose down =
            // frontflip, down = nose up = backflip) and the horizontal
            // axis is the yaw spin — the same stick that steers on the
            // ground, so no new button is needed. The rates are the
            // scoring system's flip/spin source. The loop lock owns the
            // pitch while looping, so this never runs inside a loop.
            // With no tilt held, CD2's landing prediction (§5.4,
            // tilt-only) eases the pitch back toward the hill-jump
            // attitude (-8 deg) so the car lands upright unless the
            // player holds the flip.
            if (airJumping && !loopActive && IsPlayerVehicle)
            {
                float tiltInput = 0f;
                float yawInput = 0f;
                if (!autopilotActive && MobileControls.IsCreated
                    && MobileControls.Instance.IsVisible && !GarageUI.GarageOpen)
                {
                    tiltInput = InputProvider.Throttle;
                    yawInput = InputProvider.Steer;
                }
                stuntTurnX += tiltInput * StuntAirTurnAccel * dt;
                stuntTurnY += yawInput * StuntAirTurnAccel * dt;
                float airDecay = 1f - StuntAirTurnFriction * dt;
                stuntTurnX *= airDecay;
                stuntTurnY *= airDecay;
                stuntAirPitch += stuntTurnX * dt;
                stuntAirYaw += stuntTurnY * dt;
                if (Mathf.Abs(tiltInput) < 0.1f)
                {
                    stuntAirSmooth = Mathf.Min(1f, stuntAirSmooth + dt);
                    float nearestLevel = Mathf.Round(
                        (stuntAirPitch - HillJumpAirPitch) / 360f) * 360f + HillJumpAirPitch;
                    stuntAirPitch += (nearestLevel - stuntAirPitch)
                        * StuntAirLevelRate * stuntAirSmooth * dt;
                }
                else
                {
                    stuntAirSmooth = 0f;
                }
            }
            // Decks win over terrain (GroundHeight.At): the vehicle
            // lands on the bridge deck, the rig deck, the sky pad
            // or the water pad instead of falling through to the
            // terrain/seabed below it. Underground the player drives
            // on the mine floor instead (GroundY routes there).
            float groundY = GroundY(pos.x, pos.z, pos.y);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float hFwd = GroundY(pos.x + forward.x * 1.6f, pos.z + forward.z * 1.6f, pos.y);
            float hBack = GroundY(pos.x - forward.x * 1.6f, pos.z - forward.z * 1.6f, pos.y);
            if (!groundSnapped)
            {
                // Teleport / wrap / spawn: snap onto the surface
                // and cancel any jump — a wrapped moon driver or a
                // mine teleport must never resume a stale arc.
                pos.y = groundY;
                groundSnapped = true;
                airJumping = false;
                airJumpVy = 0f;
                loopActive = false;
                loopIndex = -1;
                ClearStuntAir();
            }
            else if (airJumping)
            {
                // Ballistic arc: reduced gravity while rising (the
                // floaty top), full gravity on the way down. The
                // horizontal move already happened in Update (Speed
                // x moveDir), so only the vertical speed integrates
                // here. Landing is y reaching the surface under the
                // vehicle — terrain, deck, or sky disc alike (a jump
                // off a deck edge lands on the terrain below, not
                // hover). A stale jump (mode changed mid-air, e.g.
                // a dive entry that FollowGround never saw) lands
                // on the first frame: pos.y is already at/below
                // the surface, so the check below clears it at once.
                float gravity = airJumpVy > 0f ? HillJumpRiseGravity : HillJumpFallGravity;
                airJumpVy -= gravity * dt;
                pos.y += airJumpVy * dt;
                if (pos.y <= groundY)
                {
                    pos.y = groundY;
                    // Build #29: landing — evaluate the clean landing
                    // from the touchdown attitude (before the pitch
                    // re-snaps below) and tell the scoring system
                    // (the combo ends on every landing, clean or
                    // not; nothing is ever lost). Folds the air yaw
                    // into the heading and clears the air state.
                    if (IsPlayerVehicle)
                    {
                        EvaluateStuntLanding();
                    }
                    airJumping = false;
                    airJumpVy = 0f;
                }
            }
            else
            {
                pos.y = Mathf.Lerp(pos.y, groundY, 1f - Mathf.Exp(-10f * dt));
                // Crest launch: still climbing right ahead (the
                // 1.6 m sample is higher than the ground under the
                // vehicle) but the terrain 4 m ahead already falls
                // away — the crest is between the two samples — at
                // forward speed. The launch speed is the slope's
                // share of the forward speed, clamped: faster over
                // the crest (or a steeper crest) means more air.
                // No launch crawling, reversing, underground, or
                // on flat / downhill ground. No launch on a loop
                // either — the loop top would otherwise fire it
                // mid-loop and throw the vehicle off the tube.
                if (IsPlayerVehicle && !MineGateway.IsUnderground && !loopActive && Speed >= HillJumpMinSpeed)
                {
                    float hAhead = GroundY(pos.x + forward.x * 4f, pos.z + forward.z * 4f, pos.y);
                    if (hFwd > groundY + 0.1f && hAhead < groundY - 0.2f)
                    {
                        float slope = Mathf.Atan2(hFwd - hBack, 3.2f);
                        // Jump Shocks: +40% launch (cap too).
                        float jumpMult = 1f + EquipmentEffects
                            .GroundDrivingForCurrentVehicle()
                            .GroundJumpPct / 100f;
                        airJumpVy = Mathf.Clamp(
                            Speed * Mathf.Sin(slope) * jumpMult,
                            HillJumpMinVy, HillJumpMaxVy * jumpMult);
                        airJumping = true;
                        // Build #29: the air-control state starts from
                        // the takeoff attitude (pitch) with no yaw
                        // offset and no turn rate.
                        stuntAirPitch = pitch;
                        stuntAirYaw = 0f;
                        stuntTurnX = 0f;
                        stuntTurnY = 0f;
                        stuntAirSmooth = 0f;
                    }
                }
            }
            transform.position = pos;

            float hLeft = GroundY(pos.x - right.x * 1.4f, pos.z - right.z * 1.4f, pos.y);
            float hRight = GroundY(pos.x + right.x * 1.4f, pos.z + right.z * 1.4f, pos.y);
            float targetPitch = Mathf.Atan2(hBack - hFwd, 3.2f) * Mathf.Rad2Deg;
            float targetRoll = Mathf.Atan2(hRight - hLeft, 2.8f) * Mathf.Rad2Deg;
            if (airJumping)
            {
                // In the air the terrain slope is meaningless — the
                // pitch is the stunt air pitch (build #29: the takeoff
                // attitude eased toward -8 deg with no input, the
                // player's flips while the stick is held), and the
                // wings stay level.
                targetPitch = stuntAirPitch;
                targetRoll = 0f;
            }
            if (loopActive)
            {
                // On a loop the pitch IS the loop angle (0 at the
                // entry, 90 on the far face, 180 inverted at the top,
                // 270 on the near face, 360 level at the exit) — the
                // +-20 deg clamp below would flatten the loop, so it
                // is skipped here. Roll stays level on the tube.
                targetPitch = loopAngle;
                targetRoll = 0f;
            }
            else
            {
                targetPitch = Mathf.Clamp(targetPitch, -20f, 20f);
                targetRoll = Mathf.Clamp(targetRoll, -20f, 20f);
            }
            float k = 1f - Mathf.Exp(-6f * dt);
            // LerpAngle (not Lerp): the loop pitch runs 0 -> 360, so
            // the wrap at the exit (360 -> 0) must take the short way.
            // Identical to Lerp for the normal +-20 deg range.
            pitch = Mathf.LerpAngle(pitch, targetPitch, k);
            roll = Mathf.LerpAngle(roll, targetRoll, k);
            // Build #29: the air yaw offset (spin) rides on the
            // heading visually — the travel heading itself never
            // changes in the air, and the offset folds into it on
            // landing (EvaluateStuntLanding).
            // 2026-12-03 (build #82): + the maneuver roll/pitch
            // (ground maneuvers — wheelies pitch, two-wheel
            // skiing and rollovers roll) and the persistent
            // rollover angle (a car flipped onto its roof stays
            // there until the player flips it back). All three are
            // additive, like dodgeRoll, so they never touch the
            // terrain pitch/roll underneath.
            transform.rotation = Quaternion.Euler(pitch + maneuverPitchAngle, heading + stuntAirYaw, roll + maneuverRollAngle + groundRolloverAngle + dodgeRoll);
        }
    }
}
