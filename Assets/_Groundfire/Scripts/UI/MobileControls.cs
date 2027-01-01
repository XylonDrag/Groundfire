using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Groundfire
{
    /// <summary>
    /// Touch controls (W4, DESIGN.md §13) — the PRIMARY input path.
    /// Singleton, builds its own touch Canvas IN CODE (sorting order 50,
    /// above the HUD's 10), safe-area aware, landscape phone layout:
    /// fixed bottom-left virtual joystick (ring ~178 px, knob ~76 px,
    /// dead zone 0.15; up = throttle, down = brake-reverse, left/right =
    /// steer), bottom-right FIRE (hold, ~90 px) + BRAKE (hold, ~84 px) +
    /// BOOST (hold, ~80 px, above BRAKE — v6, moved from above FIRE
    /// because that spot overlapped the FLY button on Jesse's phone) +
    /// MISSILE (tap, ~80 px, above BOOST — 2026-11-29, lock-on
    /// missiles), right-edge CAM / MISSIONS / FLY (tap, v5) + TARGET,
    /// USE + LOOK bottom-centre-left beside the joystick (2026-12-02),
    /// PAUSE top-right. (2026-11-30) LOCK + AUTO — tap toggles: LOCK
    /// cycles the NPC target lock (left edge, above the joystick),
    /// AUTO cycles the station lock and engages the autopilot
    /// (build #439, Jesse: above FLY on the right edge); both
    /// recolor while their lock holds (same pattern as FLY / LOOK).
    /// (2026-12-02, build #49) CONTROL SCHEMES — the picker in
    /// OptionsMenu (ControlScheme) re-skins this layout per source
    /// game: Groundfire (this scheme, the default), Galaxy on Fire 1
    /// (tilt + FIRE toggles auto-fire), Galaxy on Fire 2 (stick,
    /// double-tap FIRE auto-fire, REAR view, no speed slider),
    /// Galaxy on Fire 3 (two sticks, auto-fire always on, no FIRE
    /// button), Space Commander (tilt + swipe-to-look + AIM LOCK on
    /// the right), Crash Drive 2 (tilt + brake pedal bottom-right).
    /// The scheme is persisted in PlayerPrefs and applies live; no
    /// button's function ever changes, only positions, visibility,
    /// steering input and the fire behaviour above.
    /// (2026-11-30) DEST — tap button at the top of the left column:
    /// opens the GoF2-style destination picker popup (stations
    /// nearest-first + Jumpgate); a row tap engages the autopilot
    /// through TargetLockSystem, same as AUTO.
    /// (2026-11-30) SELF-DESTRUCT — tap button above STOP (Jesse):
    /// the player can destroy their own ship when stuck somewhere.
    /// Tap opens a two-step confirm dialog (YES, then YES, DESTRUCT);
    /// the second YES destroys the ship through the existing death
    /// path (VehicleHealth.ApplyDamageToHull -> GameManager.RespawnPlayer).
    /// The dialog is a DEST-picker-style modal: a fullscreen blocker
    /// swallows other touches while it is open, and the world stays
    /// live (no timeScale change) — same as the picker.
    /// (2026-11-30) AUTODOCK — tap toggle (build #440, Jesse:
    /// "Change the Auto on the left to AutoDock" — left column
    /// between DEST and KAHDOR, the spot AUTO held until build
    /// #439 moved it above FLY): when on, entering any
    /// garage/station zone opens the
    /// garage by itself (GarageZone reads the flag); autopilot
    /// arrivals auto-dock whether it is on or off. Persisted.
    /// (2026-11-30) DIVE + ASCEND — hold buttons: straight vertical
    /// movement while diving, at the dive cruise speed (DIVE = down,
    /// ASCEND = up). Hidden unless the player vehicle is diving
    /// (polled in Update, same pattern as the FLY recolor) — on the
    /// ground or in the air they do not exist. Editor keys X / C
    /// live in InputProvider. (2026-12-11, build #347 — Jesse:
    /// "have dive and ascend buttons show up in the same placement
    /// as pitch up or down when underwater") the pair now occupies
    /// the flight-pair stack right of AUTO / KAHDOR — ASCEND on
    /// top, DIVE below, same centres and same GoF2 / Space
    /// Commander one-row-up shift as PITCH / ALT. The three pairs
    /// are mutually exclusive by the Update polls (diving vs
    /// flying), so one stack spot serves sky (PITCH UP/DOWN),
    /// space (ALT UP/DOWN) and underwater (ASCEND/DIVE); the old
    /// top-strip spot is gone — no duplicate pair.
    /// (2026-11-30) SPEED SLIDER — GoF2-style throttle, vertical on
    /// the right edge (left of the STOP button): drag up to go faster,
    /// down to slow down, bottom = stop. It sets the target speed as
    /// a fraction of top speed in every mode — the cruise speed while
    /// flying / diving, a cap on the forward stick throttle while
    /// driving. One value per mode (fly 0.6, dive 0.4, ground 1.0 by
    /// default), each remembered when you switch modes, so the slider
    /// never resets. BRAKE overrides it while held (momentary);
    /// STOP latches it to zero until any move / boost input or a
    /// second STOP tap (2026-11-30, Jesse); BOOST still multiplies
    /// top speed on top of it. Editor keys [ / ] nudge it ±0.05
    /// (InputProvider).
    /// (2026-11-29) While flying, the joystick's vertical
    /// axis is pitch (push up = climb, pull down = descend, 2–400 m);
    /// the old left-edge pitch UP / DOWN buttons are gone.
    /// (2026-12-11, build #337 — Jesse) ALT UP / ALT DOWN — hold
    /// buttons vertically stacked to the RIGHT of AUTO / KAHDOR
    /// (centres (123,452) / (123,362), 84x80), flight-only (Update
    /// poll, same pattern as DIVE / ASCEND) — hidden while driving
    /// or diving. In the GoF2 / Space Commander schemes BRAKE /
    /// TARGET takes the (204,340) spot the lower button would
    /// cover, so there the pair shifts one row up, to (123,542) /
    /// (123,452) — still stacked, still right of the left column
    /// (ApplySchemeButtonPositions).
    /// (2026-12-11, build #342 — Jesse) the same physical pair
    /// changes label + function by environment: PITCH UP / PITCH
    /// DOWN in the sky (hold = continuous 360° vertical pitch;
    /// the stick is back to its original ±30° target pitch there)
    /// and ALT UP / ALT DOWN in space (hold = straight vertical
    /// climb / descend; space stick loop unaffected). The Update
    /// poll relabels the pair from JumpGateSystem.IsInSpace;
    /// VehicleController reads the raw AltitudeUpHeld /
    /// AltitudeDownHeld holds via InputProvider and routes them
    /// by the same flag, so label and function cannot disagree.
    /// (2026-11-29) LOOK — tap toggle, bottom-centre-left beside USE
    /// (2026-12-02, was the right-edge column above USE): turns
    /// ChaseCamera free-look on/off (drag to orbit, pinch to
    /// zoom through the full range — 2026-12-01, all the way in to
    /// just outside the hull, all the way out to 30 m); the button
    /// recolors while free-look is on, same pattern as FLY. CAM
    /// cycles ChaseFar → ChaseNear → Cockpit → HighRear → VeryFar →
    /// ChaseFar (2026-11-29, HighRear added 2026-12-01, VeryFar
    /// added 2026-12-02); CAM turns free-look off first, so it
    /// always moves. BOOST is a charge meter
    /// (2026-11-29): a thin bar under the BOOST button shows the
    /// charge; the button greys while the meter is locked out.
    ///
    /// RETARGET (Unity 6 + New Input System, 2026-11-27): this file makes
    /// NO legacy-Input calls. Touch detection is
    /// `Application.platform == RuntimePlatform.Android ||
    /// Touchscreen.current != null` (New Input System device). There is
    /// no `.inputactions` asset — input is direct device reads (via
    /// InputProvider) plus EventSystem pointer handlers here
    /// (IPointerDownHandler / IDragHandler / IPointerUpHandler and
    /// Button.onClick). Those handlers only fire if the scene contains
    /// an EventSystem with an InputSystemUIInputModule (W1 puts it in
    /// MainScene per §0) — without it the touch UI is dead.
    ///
    /// This class writes state that ONLY InputProvider (W1) reads — no
    /// gameplay script references MobileControls. InputProvider contract
    /// (verified against the on-disk W1 file):
    ///   float  JoystickSteer     (-1..1, + = right)
    ///   float  JoystickThrottle  (-1..1, + = up/throttle, - = reverse)
    ///   bool   FireHeld          (FIRE held, or AUTO FIRE latched on — 2026-12-01)
    ///   bool   BrakeHeld         (BRAKE button held)
    ///   bool   BoostHeld         (BOOST button held — v5)
    ///   bool   ConsumeInteractPressed()  (edge: INTERACT tapped, cleared on read)
    ///   bool   ConsumeFlyPressed()       (edge: FLY tapped, cleared on read — v5)
    ///   bool   ConsumePausePressed()     (edge: PAUSE tapped, cleared on read)
    ///   void   SetVisible(bool)  (called by GameManager on start)
    /// InputProvider's Brake is the BRAKE button only. (v4: stick-down
    /// used to count as Brake too (JoystickBrake, past -0.5), which
    /// zeroed targetSpeed and made reverse unreachable; stick-down is
    /// now brake-then-reverse, decided in VehicleController. The
    /// JoystickBrake property is removed.) Its InteractPressed /
    /// PausePressed come from the Consume* methods.
    /// Hold-to-fire/brake use IPointerDownHandler / IPointerUpHandler,
    /// not taps. CAM calls ChaseCamera.NextCameraMode() (W2 provides
    /// it — verified on disk). MISSIONS toggles the HUD tracker panel
    /// via HUD.ToggleTrackerPanel().
    ///
    /// Android-only scope: touch is the shipped control scheme. There is
    /// no keyboard path in this file; the editor-only keyboard path lives
    /// in InputProvider behind #if UNITY_EDITOR.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        private static MobileControls instance;
        public static MobileControls Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("MobileControls");
                    instance = go.AddComponent<MobileControls>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public const float JoystickDeadZone = 0.15f;

        /// <summary>InputProvider reads: -1 (left) .. 1 (right). In
        /// Gyroscope movement mode this returns the tilt steer
        /// instead of the stick position (see GyroSteer).</summary>
        public float JoystickSteer
        {
            get { return UseGyroSteering ? GyroSteer() : joystickSteer; }
            private set { joystickSteer = value; }
        }
        private float joystickSteer;

        /// <summary>InputProvider reads: +1 full throttle (up) .. -1 reverse (down).
        /// In Gyroscope movement mode this returns the tilt throttle
        /// instead of the stick position (see GyroThrottle).</summary>
        public float JoystickThrottle
        {
            get { return UseGyroSteering ? GyroThrottle() : joystickThrottle; }
            private set { joystickThrottle = value; }
        }
        private float joystickThrottle;

        /// <summary>v581 (Jesse): true while calibrated gyro
        /// tilt is really driving steer/throttle (manual
        /// GYROSCOPE in any scheme, plus the tilt schemes
        /// GoF1 / Space Commander / Crash Drive 2, which select
        /// it). InputProvider / VehicleController read this to
        /// route the sky pitch axis below.</summary>
        public bool GyroSteeringActive
        {
            get { return UseGyroSteering; }
        }

        /// <summary>v581 (Jesse: gyro up/down in the sky):
        /// sky pitch from gyro tilt, -1..1, + = climb.
        /// GyroThrottle's + is "lean/push the phone forward"
        /// (ground speed-up); reusing it verbatim as sky
        /// pitch made tilting the top of the phone forward
        /// climb and tilting back descend — backwards for a
        /// ship-as-phone tilt (top edge = nose). Sky pitch is
        /// therefore the negated throttle axis: tilt back
        /// (nose up) climbs, tilt forward (nose down)
        /// descends, calibrated level is 0. Same calibration,
        /// gain and 0.15 dead zone as GyroThrottle; ground
        /// throttle, space and dive pitch are unchanged.
        /// VehicleController feeds this into the existing sky
        /// stick target-pitch path (proportional, capped
        /// ±30°), so returning the phone to level levels the
        /// ship exactly like centring the stick, and a
        /// PITCH-button hold still holds while the phone is
        /// level (dead zone) until a real tilt takes over.</summary>
        public float GyroSkyPitch
        {
            get { return UseGyroSteering ? -GyroThrottle() : 0f; }
        }

        /// <summary>InputProvider reads: FIRE button held, OR the
        /// AUTO FIRE toggle is latched on (2026-12-01, Jesse) —
        /// either way the primaries fire through the same
        /// VehicleWeapon path (same aim, ranges, garage gate).</summary>
        public bool FireHeld { get { return fireHeld || autoFireOn; } private set { fireHeld = value; } }
        private bool fireHeld;

        /// <summary>2026-12-07 (build #223, Jesse): InputProvider
        /// reads this — the SEC FIRE hold button. The twin of
        /// FireHeld, but for the fitted secondary: no AUTO FIRE
        /// latch on this one (Jesse asked for a hold button, not
        /// a latch), and it never drives the primaries.</summary>
        public bool SecondaryFireHeld { get { return secondaryFireHeld; } private set { secondaryFireHeld = value; } }
        private bool secondaryFireHeld;

        /// <summary>2026-12-01 (Jesse): manual aim — VehicleWeapon
        /// and HUD read this. While on, the crosshair follows a
        /// drag anywhere on empty screen (ManualAimViewport) and
        /// the primaries fire toward it; while off, today's lock /
        /// straight-ahead aim. Defaults to centre (0.5, 0.5) with
        /// no instance yet, so a shot before the controls exist
        /// still fires straight ahead.</summary>
        public static bool ManualAimOn { get { return instance != null && instance.manualAimOn; } }

        /// <summary>2026-12-18 (Jesse, build #402): true while
        /// the AUTO FIRE latch is on — AudioManager routes those
        /// primary shots to the Page 2 AUTO FIRE volume
        /// instead of PRIMARY FIRE (ENEMY FIRE is its own
        /// slider for NPC shots).</summary>
        public static bool AutoFireOn { get { return instance != null && instance.autoFireOn; } }
        public static Vector2 ManualAimViewport
        {
            get { return instance != null ? instance.manualAimViewport : new Vector2(0.5f, 0.5f); }
        }

        /// <summary>2026-12-01 (Jesse): editor-side toggle for the
        /// touch TARGET button (InputProvider, A key) — routes
        /// through the instance so the toast + button recolor run.</summary>
        public static void ToggleManualAimFromEditor()
        {
            if (instance != null)
            {
                instance.SetManualAim(!instance.manualAimOn);
            }
        }

        /// <summary>InputProvider reads: BRAKE button held.</summary>
        public bool BrakeHeld { get; private set; }

        /// <summary>2026-11-30 (Jesse): InputProvider reads: STOP
        /// latched — one tap stops the vehicle and it stays
        /// stopped until any move / boost input clears the latch
        /// (VehicleController) or STOP is tapped again.</summary>
        public bool StopLatched { get; private set; }

        /// <summary>v5: InputProvider reads: BOOST button held.</summary>
        public bool BoostHeld { get; private set; }

        /// <summary>2026-11-30 (Jesse): InputProvider reads: DIVE
        /// button held — straight down while diving.</summary>
        public bool DiveHeld { get; private set; }

        /// <summary>2026-11-30 (Jesse): InputProvider reads: ASCEND
        /// button held — straight up while diving.
        /// 2026-12-02 (build 35): DRIVE's surfacing leg holds it
        /// too (driveAscendHeld) — the same input through the same
        /// getter, so a diving vehicle surfaces exactly like
        /// holding ASCEND. The setter still writes the button's
        /// own flag; the getter ORs the DRIVE hold in.</summary>
        private bool ascendHeld;
        public bool AscendHeld { get { return ascendHeld || driveAscendHeld; } private set { ascendHeld = value; } }

        /// <summary>Build #496 (Jesse): the ASCEND button's own
        /// hold only, without DRIVE's surfacing leg
        /// (driveAscendHeld). VehicleController's underwater
        /// double-tap depth-level detection reads this raw hold
        /// via InputProvider.AscendButtonHeld, so the automated
        /// DRIVE ascent can never read as the second tap of a
        /// double-tap (and get consumed, hanging the surfacing
        /// leg at depth). No layout change — same button.</summary>
        public bool AscendButtonHeld { get { return ascendHeld; } }

        /// <summary>2026-12-11 (build #337, Jesse): InputProvider
        /// reads: upper flight-pair button held. Build #342: the
        /// pair is PITCH UP in the sky (continuous vertical pitch)
        /// and ALT UP in space (straight vertical climb) — the raw
        /// hold is environment-neutral; VehicleController routes
        /// it by JumpGateSystem.IsInSpace.</summary>
        public bool AltitudeUpHeld { get; private set; }

        /// <summary>2026-12-11 (build #337, Jesse): InputProvider
        /// reads: lower flight-pair button held — PITCH DOWN in
        /// the sky, ALT DOWN in space (same note as
        /// AltitudeUpHeld).</summary>
        public bool AltitudeDownHeld { get; private set; }

        /// <summary>2026-11-30 (Jesse): GoF2-style speed slider —
        /// InputProvider reads: the throttle fraction (0..1 of top
        /// speed) for the CURRENT mode. One value per mode, each
        /// remembered across mode changes: fly 0.6, dive 0.4, ground
        /// 1.0 (= uncapped) by default — the modes' current cruise
        /// behaviour, so nothing changes until the player drags it.</summary>
        public float SpeedSliderFraction
        {
            get
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                if (vehicle != null && vehicle.IsDiving)
                {
                    return speedSliderDive;
                }
                if (vehicle != null && vehicle.IsFlying)
                {
                    return speedSliderFly;
                }
                return speedSliderGround;
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): Kahdor jump — the portal flight
        /// steers with external input, but forward speed in the
        /// air still comes from the SPEED SLIDER fraction (0 =
        /// hover in place), so a player who dragged the slider
        /// to 0 would never reach the portal. Raise the CURRENT
        /// mode's fraction to at least the normal cruise (fly 0.6
        /// / dive 0.4 / ground 1.0) for the flight and return the
        /// saved value; KahdorJump restores it when the jump ends
        /// (RestoreSpeedSliderFraction). The slider visuals
        /// re-sync from SpeedSliderFraction in Update, so the knob
        /// follows the bump and the restore.
        /// </summary>
        public float EnsureKahdorCruise()
        {
            float saved = SpeedSliderFraction;
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle != null && vehicle.IsDiving)
            {
                if (speedSliderDive < 0.4f)
                {
                    speedSliderDive = 0.4f;
                }
            }
            else if (vehicle != null && vehicle.IsFlying)
            {
                // Build #404 (Jesse): dead stop before the gate,
                // then a gentle creep in — entry fraction is a
                // slow 0.12, not the 0.6 cruise that carried the
                // ship through/past the ring at speed. Saved
                // value restored at jump end as before.
                speedSliderFly = 0.12f;
            }
            else
            {
                if (speedSliderGround < 1f)
                {
                    speedSliderGround = 1f;
                }
            }
            return saved;
        }

        /// <summary>Build #392 (Jesse): after undocking the ship is
        /// at 50% speed instead of zero. Supersedes build #391's
        /// zeroed sliders: flying/diving auto-forward comes from the
        /// remembered slider, so a slider left at 100% before docking
        /// launched the ship out of the station at full speed on
        /// LEAVE, and 0% left it hovering. Set the fly + dive
        /// fractions to 50% on every garage leave and on a docked
        /// save restore (parked in the hangar, 50% takes effect on
        /// LEAVE) — flying, diving and space (space shares the fly
        /// fraction) all undock at half top speed, slider reading
        /// 50%. The ground fraction (a throttle cap, stick centred
        /// = stopped) is untouched. DEST / Khador / Galaxy
        /// autopilot floors its cruise fraction, so leave-first
        /// travel still runs.</summary>
        public const float UndockSpeedFraction = 0.5f;

        public void SetUndockSpeedSliders()
        {
            speedSliderFly = UndockSpeedFraction;
            speedSliderDive = UndockSpeedFraction;
        }

        /// <summary>
        /// 2026-12-02 (Jesse): Kahdor jump — restore the speed
        /// slider fraction saved by EnsureKahdorCruise. Restores
        /// the CURRENT mode's fraction; the flight is 10 m, so
        /// the mode cannot change mid-flight except across a
        /// beach line while diving, in which case the restored
        /// value lands on the new mode — harmless (the slider is
        /// per-mode and player-settable).
        /// </summary>
        public void RestoreSpeedSliderFraction(float saved)
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle != null && vehicle.IsDiving)
            {
                speedSliderDive = saved;
            }
            else if (vehicle != null && vehicle.IsFlying)
            {
                speedSliderFly = saved;
            }
            else
            {
                speedSliderGround = saved;
            }
        }

        public bool IsVisible { get; private set; }

        // Edge-triggered flags: set on tap, cleared when InputProvider
        // consumes them. Never read directly by gameplay code.
        private bool interactPressed;
        private bool fishPressed;
        private bool pausePressed;
        // 2026-11-30 (Jesse): speed slider state — one fraction per
        // mode (see SpeedSliderFraction). Instance fields on this
        // persistent singleton, so the settings survive vehicle swaps
        // and mode changes; they are never reset by SetVisible.
        private float speedSliderGround = 1f;
        private float speedSliderFly = 0.6f;
        private float speedSliderDive = 0.4f;
        // 2026-11-30: speed slider visuals (track / fill / knob / %
        // label) + the last fraction the visuals were drawn for
        // (Update re-syncs when the mode changes under the knob).
        private RectTransform speedSliderTrackRect;
        private RectTransform speedSliderFillRect;
        private RectTransform speedSliderKnobRect;
        private Text speedSliderLabel;
        private float lastSpeedSliderFraction = -1f;
        private const float SpeedSliderHeight = 228f;
        private const float SpeedSliderWidth = 40f;
        // v5: FLY tap edge (same pattern as INTERACT/PAUSE).
        private bool flyPressed;
        // 2026-12-01 (Jesse): ROLL / STEALTH tap edges (same pattern).
        private bool rollPressed;
        private bool stealthPressed;
        // 2026-11-29: MISSILE tap edge — lock-on missile fire
        // (VehicleMissileSystem reads it via InputProvider).
        private bool missilePressed;
        // 2026-11-30: LOCK / AUTO tap edges — target lock cycle
        // (LOCK) and station lock + autopilot (AUTO), both read by
        // TargetLockSystem via InputProvider.
        private bool lockPressed;
        private bool autoPressed;

        private GameObject canvasObj;
        // 2026-12-04 (build 85): the touch canvas itself — the
        // pickers + world map are its children again (see
        // BuildDestPicker), so the modal layer raise/restore
        // (SetTouchCanvasAboveGarage) needs it. Set in BuildUI.
        private Canvas touchCanvas;
        private RectTransform joystickRingRect;
        private RectTransform joystickKnobRect;
        private ChaseCamera cachedCamera;
        // 2026-12-01 (Jesse): swipe to dodge — one-finger horizontal
        // flick tracking. Only one candidate touch at a time; it is
        // the touch that began on empty screen (see
        // TouchBeganOnControl), and it dies the moment it is too slow
        // to be a flick, goes mostly vertical, or lifts — so taps and
        // slow drags never dodge. While LOOK (free-look) is on the
        // camera owns every touch instead (see UpdateSwipeToDodge).
        private int swipeTouchId = -1;
        private Vector2 swipeStartPos;
        private float swipeStartTime;
        /// <summary>Minimum horizontal travel for a flick (px).</summary>
        private const float SwipeMinDistancePx = 80f;
        /// <summary>A flick must cover the distance within this long (s).</summary>
        private const float SwipeMaxDurationS = 0.4f;
        /// <summary>Horizontal must beat vertical by this factor.</summary>
        private const float SwipeHorizontalDominance = 1.5f;
        // v5: FLY button, recolored while flying (polled from the
        // player vehicle's IsFlying — the toggle itself lives in
        // VehicleController, read via InputProvider.FlyPressed).
        private Button flyButton;
        private bool flyButtonFlying;
        // 2026-11-29: LOOK button, recolored while ChaseCamera
        // free-look is on (polled from the camera, same pattern as FLY).
        private Button lookButton;
        private bool lookButtonActive;
        // 2026-12-05 (build #138 — Jesse: 360 buttons): 360 H
        // (under LOOK) and 360 V (under VORTEX since build #416,
        // the old USE spot) — recolored while
        // their pan runs (polled from the camera, same pattern
        // as LOOK; see the Update poll and UpdatePan360Buttons).
        private Button pan360HButton;
        private Button pan360VButton;
        private bool pan360HActive;
        private bool pan360VActive;
        // 2026-11-30: LOCK / AUTO buttons, recolored while their
        // lock holds (polled from TargetLockSystem, same pattern
        // as FLY / LOOK).
        private Button fishButton;
        private Button lockButton;
        private bool lockButtonActive;
        private Button autoButton;
        private bool autoButtonActive;
        // Build #373 (Jesse): DRIVE button — manual drive mode,
        // the ground twin of FLY. Tap = cancel any autopilot
        // trip, land first (or surface first while diving), then
        // hand control straight back to the player: drive mode
        // NEVER engages the autopilot, never heads for a dock,
        // and never takes off or flies. (Build 35 made DRIVE an
        // auto-drive — land, then AutoTap() to the tracked
        // mission / station cycle, flying again wherever the
        // route required it, plus a fly-to-shore leg over open
        // water. Jesse reversed that: in drive mode the user
        // drives where they steer, full stop. AUTO / DEST /
        // KAHDOR / DOCK remain the explicit autopilot routes.)
        // drivePending runs the land/surface-then-manual
        // sequence in the Update poll; driveLanded marks the
        // landing so a player takeoff afterwards reads as a
        // takeover and cancels; driveAscendHeld holds ASCEND
        // for the surfacing leg (same input as the ASCEND
        // button).
        private Button driveButton;
        // 2026-12-06 (Jesse, build #180): the +/− camera zoom buttons
        // are GONE — removed entirely, no replacement. (They were the
        // build-42 buttons that stepped the chase camera distance
        // 1 m per tap via ChaseCamera.AdjustZoom.)
        private bool driveButtonActive;
        private bool drivePending;
        private bool driveLanded;
        private VehicleController lastDriveVehicle;
        private bool driveAscendHeld;
        // 2026-11-30 (Jesse): GoF2-style destination picker —
        // DEST button + popup. The popup lists every autopilot
        // destination from TargetLockSystem's live list (stations
        // nearest-first + Jumpgate last); tapping one engages the
        // autopilot through the same path AUTO uses. The picker
        // lives on its own runtime canvas (sortingOrder 120, see
        // BuildDestPicker) — NOT a child of the touch canvas, so
        // it survives the hangar hiding the touch controls (build
        // #205). It still hides with the rest of the controls
        // because every hide path calls CloseDestPicker explicitly
        // (pause / garage / main menu / photo mode).
        private Button destButton;
        private GameObject destPickerCanvasObj;
        private GameObject destPickerObj;
        private Transform destPickerContent;
        private ScrollRect destPickerScroll;
        // 2026-12-08 (build #262, Jesse): WINGMEN command popup —
        // a grid of tap buttons (the DEST picker / stunt radial
        // shape, NOT a nested options menu) listing the five GoF2
        // orders. Own runtime canvas (sortingOrder 121, see
        // BuildWingmanPopup), built hidden; OpenWingmanPopup shows
        // it. The count / order / gun status lines are refreshed
        // on every open (RefreshWingmanPopup); the three order
        // buttons highlight the current order, and the gun button
        // shows only the switch-to action for the other gun.
        // WingmanOwnedCap is Jesse's settled maximum (design §2.2:
        // purchase 3–100 wingmen) — the "Wingmen: N / 100" count
        // line reads against it.
        private const int WingmanOwnedCap = 100;
        private GameObject wingmanPopupCanvasObj;
        private GameObject wingmanPopupObj;
        private Text wingmanCountText;
        private Text wingmanOrderText;
        private Text wingmanGunText;
        private Button wingmanFireAtWillButton;
        private Button wingmanAttackTargetButton;
        private Button wingmanSecureWaypointButton;
        private Button wingmanGunButton;
        private Text wingmanGunLabel;
        // 2026-12-08 (build #263, Jesse): FORMATION row in the
        // WINGMEN popup (§4.1 — the primary proposal, no new HUD
        // button) + the formation picker popup it opens (7
        // formations with one-line descriptions). The picker is a
        // second modal (sortingOrder 122, above the WINGMEN popup's
        // 121); tapping a formation sets it and returns to the
        // WINGMEN popup. The row label shows the current formation.
        private Button wingmanFormationRowButton;
        private Text wingmanFormationRowLabel;
        private GameObject formationPickerCanvasObj;
        private GameObject formationPickerObj;
        private static readonly Color WingmanCmdIdleColor =
            new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color WingmanCmdActiveColor =
            new Color(1.00f, 0.72f, 0.15f, 0.90f);
        // 2026-12-02 (Jesse): DEST from inside the hangar —
        // true while the picker was opened from the garage DEST
        // button. A row tap then closes the garage first and
        // engages after (see OnDestRowTapped); a cancel just
        // clears it (CloseDestPicker).
        private bool destPickerFromGarage;
        // 2026-12-02 (Jesse): KAHDOR picker — the same modal
        // shape as the DEST picker (dim blocker, centred panel,
        // title, X, scrollable rows). It is still a plain child
        // of the touch canvas (build 85 revert — see
        // BuildDestPicker), unlike DEST since build #205, which
        // has its own canvas. A row tap opens the portal and
        // jumps instead of engaging the autopilot.
        // Build #367 (Jesse): the station/garage bottom bar has
        // a KAHDOR button beside DEST — opened from there, the
        // picker reparents to the garage canvas while open (the
        // touch canvas is hidden for the whole garage visit)
        // and a row tap leaves first, then jumps, exactly like
        // DEST. A cancel just clears the flag (CloseKahdorPicker).
        private GameObject kahdorPickerObj;
        // Build #416 (Jesse): picker title carries the Energy
        // Cell count ("KAHDOR JUMP — CELLS: 3 (BY DISTANCE)");
        // each row shows its own distance-priced cost.
        private Text kahdorPickerTitle;
        private Transform kahdorPickerContent;
        private ScrollRect kahdorPickerScroll;
        // Build #404: virtualized Khador rows. At 466 worlds
        // the list is ~1,400 destinations; creating a
        // GameObject+Image+Button+Text per row on every open
        // froze the picker (worst in space, where Jesse hit
        // it). A fixed pool of rows is rebound to the visible
        // slice on scroll; content height carries the rest.
        private const int KahdorRowPoolSize = 18;
        private const float KahdorRowHeight = 56f;
        private const float KahdorRowStride = 64f;
        private List<TargetLockSystem.AutopilotDestination> kahdorDestinations;
        private Vector3 kahdorFromPos;
        private int kahdorFirstRow = -1;
        private readonly List<GameObject> kahdorRowPool =
            new List<GameObject>();
        private readonly List<Text> kahdorRowPoolText = new List<Text>();
        private readonly List<DestRowTapHandler> kahdorRowPoolTap =
            new List<DestRowTapHandler>();
        private bool kahdorPickerFromGarage;
        private bool kahdorPickerParentedToGarage;
        // Build #417 (Jesse): Khador confirmation dialog —
        // shown before any Khador jump (picker row or Galaxy
        // Map), quoting the Energy Cell cost, YES travels,
        // NO dismisses only the dialog. Built once, reparented
        // to whichever canvas the opener sits on (touch or
        // garage), always last sibling so it draws on top.
        private GameObject khadorConfirmObj;
        private Text khadorConfirmText;
        private System.Action khadorConfirmYes;
        // Build #428 (Jesse): the dialog's YES/NO buttons, so
        // a refusal message can reuse the dialog with a single
        // OK (see ShowKhadorMessage).
        private Button khadorConfirmYesButton;
        private Button khadorConfirmNoButton;
        // v550 (Jesse, 2026-12-25): route confirmation
        // dialog — shown before Galaxy Map normal-space /
        // jump-gate travel to another world, route listed
        // (systems passed, gates used), TRAVEL confirms,
        // CANCEL dismisses only the dialog. Built once,
        // reparented like the Khador confirmation.
        private GameObject routeConfirmObj;
        private Text routeConfirmTitle;
        private Text routeConfirmText;
        private ScrollRect routeConfirmScroll;
        private RectTransform routeConfirmContentRect;
        private System.Action routeConfirmYes;
        // 2026-12-25 (Jesse): AUTO TRAVEL on the jump-gate
        // route confirmation — a third button between TRAVEL
        // (choose at every gate yourself) and CANCEL, shown
        // only on gate routes; it runs the same trip with
        // every gate on the route taken automatically.
        private System.Action routeConfirmAuto;
        private Button routeConfirmTravelButton;
        private Button routeConfirmAutoButton;
        private Button routeConfirmCancelButton;
        // Build #428 (Jesse): Galaxy prompt Khador button
        // label — shows the Energy Cell cost + cells aboard.
        private Text galaxyTravelKhadorLabel;
        // 2026-12-02 (Jesse): galaxy map (build 19) — a plain
        // child of the touch canvas like the KAHDOR picker
        // (build 85 revert — see BuildDestPicker; DEST has its
        // own canvas since build #205), data-driven rows from
        // GalaxyTravel.Homeworlds, so the third, fourth, …
        // homeworlds slot in by appending to that list. The map
        // buttons (GALAXY MAP + WORLD MAP) are poll-gated like
        // STEALTH / KAHDOR (NOT in hideableButtons): always visible in
        // gameplay, hidden with HIDE BUTTONS and while the
        // hangar is open.
        private Button mapButton;
        private bool mapButtonVisible;
        private Button worldMapButton;
        private bool worldMapButtonVisible;
        private GameObject galaxyMapPicker;
        // Build #357: station-menu Map opens the Galaxy Map
        // parented to the garage canvas (touch canvas hidden
        // while docked); restored on close.
        private bool galaxyMapParentedToGarage;
        private Transform galaxyMapContent;
        // 2026-12-08 (build #257 — Jesse: three systems, two-tap
        // flow, GoF2-style map): the system the detail view is
        // showing (-1 = the top-level system view), the system the
        // player last tapped (kept across BACK, for the square
        // highlight + yellow route line on the system view), and
        // the world the player last tapped (for the orange
        // selected-world highlight). The detail-view chrome below
        // is built once in BuildGalaxyMap and toggled per rebuild.
        private int galaxySelectedSystem = -1;
        private int galaxyLastTappedSystem = -1;
        private int galaxySelectedWorld = -1;
        // 2026-12-08 (build #295 — Jesse: Galaxy Map travel
        // modes): the travel-mode prompt shown when the player
        // taps another world — its root (blocker + panel, built
        // once in BuildGalaxyMap, toggled per tap), its title
        // ("Travel to X?"), and the world the choice is for.
        // The prompt sits on top of the map; "No thanks" (or a
        // tap outside the panel) hides it and leaves the map
        // open. A travel pick hides it, closes the map and
        // starts that mode's travel.
        private GameObject galaxyTravelPrompt;
        private Text galaxyTravelPromptTitle;
        private WorldId galaxyTravelPromptWorld;
        // 2026-12-12 (build #375): Sol planet the travel
        // prompt is for (-1 = a plain world prompt), and the
        // tapped Sol planet (orange highlight in the detail).
        private int galaxyTravelPromptSolPlanet = -1;
        // 2026-12-19 (Jesse, build #417): Galaxy Map sub
        // destination for every planet — Planet Ground /
        // Planet Sky / Space Area / Space Station, picked in
        // the travel prompt above the travel modes. Default
        // Planet Ground (the old arrival).
        private TargetLockSystem.GalaxySubDestination galaxySubDestination =
            TargetLockSystem.GalaxySubDestination.PlanetGround;
        private readonly Button[] galaxySubDestinationButtons = new Button[4];
        private int galaxySelectedSolPlanet = -1;
        private Button galaxyCloseButton;
        private Button galaxyBackTopButton;
        private Button galaxyDetailCloseButton;
        private Button galaxyBackBottomButton;
        private Button galaxyKeyButton;
        // Build #403 (Jesse, 2026-12-18): Galaxy Map category
        // pages — PREV / NEXT + page indicator in a reserved
        // bottom strip, category title under GALAXY MAP. The
        // 49-system 7x7 grid was too small/crammed (Jesse's
        // screenshot); pages hold at most 11 systems at 4x3.
        private Button galaxyPrevPageButton;
        private Button galaxyNextPageButton;
        private Text galaxyPageIndicatorText;
        private Text galaxyPageTitleText;
        private int galaxyMapPage;
        // Build #404 (Jesse, 2026-12-18): main Galaxy Map
        // page linking every category subpage. The map
        // opens on the main page; tapping a category link
        // opens that subpage, BACK returns here.
        private bool galaxyOnMainPage = true;
        private GameObject galaxyInfoPanel;
        private Text galaxyInfoNameText;
        private Text galaxyInfoCountText;
        private GameObject galaxyLegendPanel;
        // Build #526 (Jesse): Explore Galaxy backgrounds —
        // space background on the main + subcategory
        // (system list) screens, galaxy background on the
        // planet (system detail) screen. Full-panel images
        // behind every other panel child, toggled by
        // UpdateGalaxyMapChrome, so the hangar/world no
        // longer bleeds through the panel.
        private Image galaxySpaceBackground;
        private Image galaxyGalaxyBackground;
        // 2026-12-01 (Jesse): DOCK button beside DEST — dock at a
        // hangar (TargetLockSystem.DockNearestGarage): garage opens
        // at once when already down on the pad inside a zone, else
        // the autopilot takes the vehicle to the nearest reachable
        // garage and docks on arrival. Same canvas as DEST, so it
        // hides with the rest of the touch controls.
        private Button dockButton;
        // 2026-11-30 (Jesse): SELF-DESTRUCT — tap button above STOP
        // + two-step confirm dialog. The dialog root is a child of
        // this canvas, so it hides with the rest of the touch controls
        // (pause / garage / main menu / photo mode). selfDestructStep
        // is 0 = closed, 1 = first confirm, 2 = final confirm.
        private Button selfDestructButton;
        // 2026-12-08 (build #269 — Pirate bribe PAY/REFUSE
        // buttons, Jesse, 2026-12-08 10:45 EST): shown only
        // while the Pirate bribe offer is pending
        // (UpdatePirateBribeButtons polls NpcSpawner.
        // PirateBribeOfferPending). NOT in hideableButtons:
        // a hidden bribe prompt would force a refusal on
        // timeout, so these always show during the window.
        private Button piratePayButton;
        private Button pirateRefuseButton;
        private GameObject selfDestructDialogObj;
        private Text selfDestructQuestionText;
        private Button selfDestructYesButton;
        private Text selfDestructYesLabel;
        private Text selfDestructNoLabel;
        private int selfDestructStep;
        // 2026-12-04 (build #97, Jesse): SELF DESTRUCT must look
        // like an actual self-destruct button — red fill like
        // FIRE (was dark maroon), with the yellow/black hazard
        // ring applied at build (SetHazardRing). Active is the
        // brighter red used for the highlighted state and for
        // the confirm dialog's YES button.
        private static readonly Color SelfDestructIdleColor = new Color(0.85f, 0.20f, 0.12f, 0.85f);
        private static readonly Color SelfDestructActiveColor = new Color(0.95f, 0.32f, 0.20f, 0.90f);
        // 2026-12-01 (Jesse): DOCK button colours — teal-green
        // garage tint, so DOCK reads apart from dark DEST beside it.
        private static readonly Color DockIdleColor = new Color(0.08f, 0.42f, 0.38f, 0.85f);
        private static readonly Color DockActiveColor = new Color(0.14f, 0.60f, 0.54f, 0.90f);
        // 2026-11-30 (Jesse): AUTODOCK — tap toggle button (build
        // #440: left column, where AUTO sat until #439). When on,
        // entering any garage/station zone
        // opens the garage by itself (GarageZone reads this flag).
        // Autopilot arrivals auto-dock whether this is on or off.
        // Persisted in PlayerPrefs; default off.
        private Button autoDockButton;
        private bool autoDockButtonActive;
        private const string AutoDockPrefKey = "Groundfire.AutoDockEnabled";
        public static bool AutoDockEnabled { get; private set; }
        // 2026-12-02 (Jesse): HIDE BUTTONS toggle — hides every
        // gameplay button except the joystick, FIRE, DEST and this
        // toggle itself, so the player can fly / drive with a clean
        // screen and still steer, shoot and pick a destination.
        // Persisted in PlayerPrefs (default shown). The static flag
        // mirrors it so HUD can gate the tracker Abandon ✕ buttons
        // even before this instance's Awake has run.
        private const string HideButtonsPrefKey = "Groundfire.HideButtons";
        public static bool ButtonsHidden { get; private set; }
        private Button hideButtonsButton;
        private Text hideButtonsLabel;
        private readonly List<GameObject> hideableButtons = new List<GameObject>();
        // 2026-12-02 (Jesse): HIDE LABELS toggle — hides the word
        // labels (name + distance) of every destination marker;
        // the marker icons (◆/▶/◀/▲/▼) stay visible so the player
        // can still see where things are. Persisted in
        // PlayerPrefs (default shown). The static flag mirrors it
        // so HUD can read the state when composing marker text.
        private const string HideLabelsPrefKey = "Groundfire.HideDestinationLabels";
        public static bool DestinationLabelsHidden { get; private set; }
        private Button hideLabelsButton;
        private Text hideLabelsLabel;
        // 2026-12-05 (build #163, Jesse — correction of #156):
        // RADAR toggle — hides the radar scope box (UI/RadarScope,
        // top-left panel); tap again brings it back. This is the
        // #156 SPEED button repurposed: Jesse meant the radar box,
        // not the speedometer. Same left-side spot above DOCK,
        // same toggle / persist / hideable pattern as #156.
        // Persisted in PlayerPrefs (default shown). The static
        // flag mirrors it so RadarScope can gate its panel on it.
        private const string RadarHiddenPrefKey = "Groundfire.RadarHidden";
        public static bool RadarHidden { get; private set; }
        private Button radarButton;
        private Text radarLabel;
        // 2026-12-05 (build #163, Jesse): SONAR toggle — hides
        // the sonar scope box (HUD.cs, dive-only panel); tap again
        // brings it back. Same pattern as RADAR (toggle / persist
        // / hideable). The static flag mirrors it so HUD can gate
        // the sonar panel on it. RADAR stays visible so its box
        // can always be brought back; SONAR is underwater-only
        // (build #414, Jesse 2026-12-18 — see the Update poll).
        private const string SonarHiddenPrefKey = "Groundfire.SonarHidden";
        public static bool SonarHidden { get; private set; }
        private Button sonarButton;
        private Text sonarLabel;
        // Build #414: change-detection for the underwater-only
        // SONAR button poll (same pattern as diveButtonsVisible).
        private bool sonarButtonVisible;
        // 2026-12-01 (Jesse): AUTODOCK off-on-leave — leaving a
        // hangar turns the toggle off for 10 s so the garage does
        // not re-open at once while the vehicle still stands in
        // the zone, then turns it back on. Only when it was on
        // before leaving: an explicit off stays off. A manual tap
        // during the window wins and cancels the pending restore
        // (see OnAutoDockTapped). Real elapsed time
        // (Time.realtimeSinceStartup) so pause can never stretch
        // the window.
        private const float AutoDockRestoreDelaySeconds = 10f;
        private static bool autoDockRestorePending;
        private static float autoDockRestoreAt;
        // 2026-12-01 (Jesse): Options menu — movement input choice:
        // the virtual joystick (Buttons, default) or gyroscope tilt
        // steering (Gyroscope). Persisted in PlayerPrefs, same
        // pattern as AUTODOCK. Gyro maps tilt onto the SAME steer /
        // throttle the stick feeds InputProvider, so driving /
        // flying / diving all respond; only the stick itself hides
        // in gyro mode (FIRE, MISSILE, FLY, DEST and the rest stay
        // as buttons). A device with no gyroscope falls back to
        // Buttons — SetMovementInput stores Buttons in that case,
        // so the persisted choice stays truthful.
        public enum MovementInput { Buttons, Gyroscope }
        public const string MovementInputPrefKey = "Groundfire.MovementInput";
        public static MovementInput CurrentMovementInput { get; private set; }
        public static bool GyroscopeSupported { get { return SystemInfo.supportsGyroscope; } }

        // 2026-12-02 (build #49, Jesse — Discord suggestion from
        // "Galaxy on fire 2 gamer, 55.", then Jesse: "And from all
        // the Galaxy on Fire games"): control schemes from the games
        // Groundfire gets assets from. One preset per source game
        // plus today's Groundfire default. Each preset is a real,
        // playable layout built from that game's ACTUAL controls,
        // researched from verifiable sources — never a guess dressed
        // up as the game's scheme. Where Groundfire has no exact
        // equivalent for a feature, the preset uses the closest
        // faithful one and the comment says so. No preset changes
        // what any button DOES (FIRE still fires, FLY still toggles
        // fly, etc.) — only where buttons sit, which are shown, the
        // steering input, and the fire behaviour below.
        //
        // Galaxy on Fire 1 (2009) — All About Symbian review of
        // v1.11 (Oct 2010) + the Fishlabs iPhone press release:
        // two control modes, "Touch with virtual analogue stick
        // and sensor controls"; tilt is the preferred one ("While
        // you have the option to use a virtual joystick on the
        // screen, it's far easier (and more accurate) to use the
        // tilt sensors (accelerometers) option. Rotate your
        // landscape-orientated phone forward and back for the
        // pitch control, and left and right to turn your craft").
        // "Firing is just as easy, one tap on the fire button
        // switches the auto-fire on, and it'll stay spewing out
        // energised death metal until you mash the button down
        // again. Similar illuminated buttons activate your boost
        // ..., toggle weapons, and fire missiles." Preset: tilt
        // steering (the tree's Gyroscope mode), FIRE tap toggles
        // auto-fire, no speed slider (GoF1's tilt mode has no
        // throttle axis — speed stays at the remembered cruise
        // value; BOOST and BRAKE still work).
        //
        // Galaxy on Fire 2 — Pocket Gamer hands-on + iPad
        // hands-on + TouchArcade + the GoF2 review: "by default a
        // joystick sits bottom-left and a 'fire' button
        // bottom-right, with a rear-view button attached to fire";
        // "switchable to accelerometer (tilt) controls at any
        // time"; "double-tapping 'fire' triggers auto-fire"; Y
        // axis inverted by default; "virtual buttons in the
        // opposite corner fire primary and secondary weapons";
        // additional buttons for free camera and weapon
        // switching. The review's criticism is the honest touch:
        // "you CANNOT adjust velocity (analogue stick lower-left
        // moves the ship, no throttle control)". Preset: stick
        // left, FIRE bottom-right, REAR button attached to FIRE
        // (jumps the camera to HighRear), double-tap FIRE toggles
        // auto-fire, speed slider HIDDEN (GoF2 has no velocity
        // adjust), BRAKE moved to the free left-column spot.
        //
        // Galaxy on Fire 3: Manticore — Pocket Gamer review +
        // GameGrin + LevelWinner + Gamezebo: "pared-back,
        // two-stick scheme — ONE joystick (left) controls the
        // direction the ship flies in, the camera follows
        // automatically; on the other side ANOTHER joystick lets
        // you speed up, slow down, and dodge (push up = boost,
        // pull down = brake, push left/right = roll); NO fire
        // button — the game fires automatically when the reticle
        // is in the correct position; auto-aim/auto-fire can be
        // turned off". Preset: main stick left, a SECOND stick
        // lower-centre (120 px ring at (600, 350) — the right
        // edge is a full button grid with no 178 px hole, so the
        // second stick sits in the free space above the drive
        // panel); its vertical axis sets the speed fraction (the
        // closest faithful equivalent of up=boost/down=brake on
        // Groundfire's persistent cruise-speed slider — the stick
        // stays where you leave it, like the slider knob);
        // horizontal past ±0.6 fires a barrel roll (Groundfire's
        // roll is a single non-directional 360° spin — the closest
        // equivalent of GoF3's directional roll); FIRE hidden and
        // auto-fire forced on (the player's previous auto-fire
        // setting is saved and restored on leaving the preset);
        // speed slider hidden (the right stick replaces it).
        //
        // Space Commander: War and Trade — Uptodown review +
        // Phoneky + GameFAQs + the nowf guide: "pilot your ship
        // using your phone's accelerometer, or you can always
        // activate the typical virtual joystick from the options
        // menu"; "swipe the screen for viewing angle"; "press
        // buttons on the right-hand side to move at high speeds";
        // "during combat use the touchscreen to route ship energy
        // to weapons/shield/engines"; tutorial text: "press and
        // hold the AIM LOCK button" when the target is close and
        // in front. Preset: tilt steering (accelerometer first in
        // SC's own description), swipe-to-look (LOOK on when the
        // scheme is picked), LOCK moved to the right edge as the
        // prominent AIM LOCK — Groundfire's LOCK is tap-to-cycle,
        // not SC's hold-to-lock, the closest faithful equivalent;
        // TARGET swaps to LOCK's old spot. Energy routing has no
        // Groundfire equivalent and is not attempted.
        //
        // Crash Drive 2 — techbloat review + the web version's
        // documented keys: "leverage tilt controls or standard
        // joysticks, depending on their preference. Acceleration
        // and braking are intuitive"; web: arrows to drive, Space
        // = brake, Ctrl = turbo/nitro. Preset: tilt steering,
        // pedals first — BRAKE takes FIRE's big bottom-right
        // spot, FIRE sits left of it, BOOST (nitro) above BRAKE,
        // the speed slider stays as the gas pedal. Honest note:
        // CD2's mobile scheme is documented only in general terms
        // (tilt-or-joystick + gas/brake/turbo), so this is the
        // closest faithful equivalent from what is known, not a
        // claim of CD2's exact button positions.
        //
        // Galaxy on Fire: Alliances gets NO preset: it is a
        // base-building strategy game, not a flight game — it has
        // no flight controls to copy.
        //
        // Gyro note: the GoF1 / Space Commander / Crash Drive 2
        // presets steer by tilt through the tree's existing
        // Gyroscope mode (SetMovementInput) — the gyro path itself
        // is build #50's fix (Jesse: tilt steering "is not
        // working" on build #19); #49 only SELECTS the mode, it
        // does not touch the gyro internals.
        public enum ControlScheme
        {
            Groundfire,
            GalaxyOnFire1,
            GalaxyOnFire2,
            GalaxyOnFire3,
            SpaceCommander,
            CrashDrive2
        }
        public const string ControlSchemePrefKey = "Groundfire.ControlScheme";
        public static ControlScheme CurrentControlScheme { get; private set; }

        /// <summary>Options menu: pick the control scheme. Persists
        /// immediately and applies live — layout, steering input,
        /// fire behaviour. Safe to call before MobileControls
        /// exists — the choice is restored in Awake.</summary>
        public static void SetControlScheme(ControlScheme scheme)
        {
            CurrentControlScheme = scheme;
            PlayerPrefs.SetInt(ControlSchemePrefKey, (int)scheme);
            PlayerPrefs.Save();
            if (instance != null)
            {
                instance.ApplyControlScheme(true);
            }
        }

        /// <summary>Picker label for a scheme (OptionsMenu).</summary>
        public static string ControlSchemeDisplayName(ControlScheme scheme)
        {
            switch (scheme)
            {
                case ControlScheme.GalaxyOnFire1: return "GOF 1";
                case ControlScheme.GalaxyOnFire2: return "GOF 2";
                case ControlScheme.GalaxyOnFire3: return "GOF 3";
                case ControlScheme.SpaceCommander: return "SPACE CMDR";
                case ControlScheme.CrashDrive2: return "CRASH DRIVE 2";
                default: return "GROUNDFIRE";
            }
        }

        /// <summary>One-line picker description for a scheme
        /// (OptionsMenu) — what changes vs the default.</summary>
        public static string ControlSchemeDescription(ControlScheme scheme)
        {
            switch (scheme)
            {
                case ControlScheme.GalaxyOnFire1:
                    return "Galaxy on Fire (2009) — tilt, tap FIRE for auto-fire.";
                case ControlScheme.GalaxyOnFire2:
                    return "Galaxy on Fire 2 — stick, double-tap FIRE, REAR view.";
                case ControlScheme.GalaxyOnFire3:
                    return "Galaxy on Fire 3 — two sticks, auto-fire on, SEC FIRE stays.";
                case ControlScheme.SpaceCommander:
                    return "Space Commander — tilt, swipe look, ENERGY routing.";
                case ControlScheme.CrashDrive2:
                    return "Crash Drive 2 — tilt, brake pedal, nitro above it.";
                default:
                    return "Today's controls — left stick, hold FIRE, speed slider.";
            }
        }
        // 2026-12-25 (Jesse): Space Commander energy routing —
        // the original routes ship energy to weapons / shield /
        // engines during combat (Uptodown review; Steam guide:
        // more power = that system recharges faster, changeable
        // on the fly). Groundfire mapping onto existing systems:
        // WEAPONS = primary fire rate x1.35, SHIELD = shield
        // recharge x2 (Deep regen + Phoenix injector), ENGINES =
        // +0.25 boost multiplier; the unrouted systems dip
        // slightly, BALANCED is exactly today's numbers. The
        // multipliers read 1 outside the Space Commander scheme,
        // so no other scheme's balance moves.
        public enum EnergyRouting { Balanced, Weapons, Shield, Engines }
        public static EnergyRouting CurrentEnergyRouting { get; private set; }
        private static bool EnergyRoutingActive
        {
            get { return CurrentControlScheme == ControlScheme.SpaceCommander; }
        }
        public static float EnergyWeaponRateMultiplier
        {
            get
            {
                if (!EnergyRoutingActive) return 1f;
                switch (CurrentEnergyRouting)
                {
                    case EnergyRouting.Weapons: return 1.35f;
                    case EnergyRouting.Shield: return 0.9f;
                    case EnergyRouting.Engines: return 0.9f;
                    default: return 1f;
                }
            }
        }
        public static float EnergyShieldRegenMultiplier
        {
            get
            {
                if (!EnergyRoutingActive) return 1f;
                switch (CurrentEnergyRouting)
                {
                    case EnergyRouting.Shield: return 2f;
                    case EnergyRouting.Weapons: return 0.5f;
                    case EnergyRouting.Engines: return 0.5f;
                    default: return 1f;
                }
            }
        }
        public static float EnergyEngineBoostBonus
        {
            get
            {
                if (!EnergyRoutingActive) return 0f;
                switch (CurrentEnergyRouting)
                {
                    case EnergyRouting.Engines: return 0.25f;
                    case EnergyRouting.Weapons: return -0.10f;
                    case EnergyRouting.Shield: return -0.10f;
                    default: return 0f;
                }
            }
        }
        private Button energyButton;
        private Text energyLabel;
        private void OnEnergyRoutingTapped()
        {
            CurrentEnergyRouting = (EnergyRouting)(((int)CurrentEnergyRouting + 1) % 4);
            UpdateEnergyButton();
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("ENERGY: "
                    + CurrentEnergyRouting.ToString().ToUpperInvariant(), 1.5f);
            }
        }
        private void UpdateEnergyButton()
        {
            if (energyButton != null)
            {
                energyButton.gameObject.SetActive(
                    CurrentControlScheme == ControlScheme.SpaceCommander);
            }
            if (energyLabel != null)
            {
                energyLabel.text = "ENERGY\n"
                    + CurrentEnergyRouting.ToString().ToUpperInvariant();
            }
        }

        /// <summary>True once a gyro calibration has landed (a real
        /// attitude + gravity reading is stored). The Options menu
        /// shows "calibrating…" until this is true.</summary>
        public static bool GyroReady { get { return instance != null && instance.gyroCalibrated; } }
        // True only when tilt steering is really driving the
        // getters: gyro mode selected, a gyro exists, and a level
        // calibration has landed (the Update poll retries the
        // calibration until the first sensor reading arrives).
        private bool UseGyroSteering
        {
            get { return CurrentMovementInput == MovementInput.Gyroscope && SystemInfo.supportsGyroscope && gyroCalibrated; }
        }
        private Quaternion gyroReferenceAttitude = Quaternion.identity;
        private Vector3 gyroReferenceGravity = Vector3.zero;
        private float gyroThrottleSign = 1f;
        private bool gyroCalibrated;
        private bool gyroEnabled;
        private bool gyroFromInputSystem;
        // Full deflection at ~38 deg of tilt from level.
        private const float GyroTiltGain = 1.6f;

        /// <summary>Options menu: pick the movement input. Persists
        /// immediately; enables/disables the gyro sensor and hides
        /// or shows the stick. Safe to call before MobileControls
        /// exists — the choice is restored in Awake.</summary>
        public static void SetMovementInput(MovementInput mode)
        {
            if (mode == MovementInput.Gyroscope && !SystemInfo.supportsGyroscope)
            {
                mode = MovementInput.Buttons;
            }
            CurrentMovementInput = mode;
            PlayerPrefs.SetInt(MovementInputPrefKey, (int)mode);
            PlayerPrefs.Save();
            if (instance != null)
            {
                instance.ApplyMovementInput();
            }
        }

        /// <summary>Options menu: re-centre the gyro — the phone's
        /// current tilt becomes level. Returns true when a sensor
        /// reading was actually stored; false when the gyro has no
        /// reading yet (the Update poll retries, and the Options
        /// menu says so instead of claiming success). Safe to call
        /// before MobileControls exists (false then); the Update
        /// poll also calibrates automatically when gyro mode is
        /// first enabled.</summary>
        public static bool CalibrateGyro()
        {
            if (instance != null)
            {
                return instance.CalibrateGyroNow();
            }
            return false;
        }

        private void ApplyMovementInput()
        {
            bool useGyro = CurrentMovementInput == MovementInput.Gyroscope && SystemInfo.supportsGyroscope;
            if (useGyro && !gyroEnabled)
            {
                // 2026-12-25 (Jesse: "Gyroscope controls don't
                // work"): the project ran InputSystem-only
                // (activeInputHandler 1), which starves the legacy
                // Input.gyro this path reads — attitude stayed
                // zero, calibration never landed, and the stick
                // hid anyway, leaving no steering at all.
                // ProjectSettings now enables Both handlers, and
                // the InputSystem sensors are enabled here too so
                // sensor fusion is awake whichever API delivers.
                Input.gyro.enabled = true;
                if (AttitudeSensor.current != null)
                {
                    AttitudeSensor.current.samplingFrequency = 60f;
                    InputSystem.EnableDevice(AttitudeSensor.current);
                }
                if (GravitySensor.current != null)
                {
                    GravitySensor.current.samplingFrequency = 60f;
                    InputSystem.EnableDevice(GravitySensor.current);
                }
                gyroEnabled = true;
            }
            else if (!useGyro && gyroEnabled)
            {
                Input.gyro.enabled = false;
                if (AttitudeSensor.current != null)
                {
                    InputSystem.DisableDevice(AttitudeSensor.current);
                }
                if (GravitySensor.current != null)
                {
                    InputSystem.DisableDevice(GravitySensor.current);
                }
                gyroEnabled = false;
                gyroCalibrated = false;
            }
            if (useGyro)
            {
                CalibrateGyroNow();
            }
            ResetJoystick();
            UpdateJoystickVisibility();
        }

        // 2026-12-02 (Jesse, build #50): calibration stores the
        // phone's full orientation (Input.gyro.attitude), not just
        // gravity — see GyroSteer / GyroThrottle for why. Returns
        // false (and leaves any earlier calibration in place) when
        // the sensor has no reading yet; the Update poll retries.
        private bool CalibrateGyroNow()
        {
            if (!SystemInfo.supportsGyroscope)
            {
                return false;
            }
            Quaternion attitude = ConvertGyroAttitude(Input.gyro.attitude);
            Vector3 g = Input.gyro.gravity;
            bool fromInputSystem = false;
            if (attitude.x * attitude.x + attitude.y * attitude.y
                + attitude.z * attitude.z + attitude.w * attitude.w < 0.25f
                || g.sqrMagnitude < 0.25f)
            {
                // Legacy gyro delivered nothing — fall back to the
                // InputSystem sensors (AttitudeSensor /
                // GravitySensor). Their attitude is already in
                // Unity space, so no ConvertGyroAttitude mirror;
                // the delta axes are the device axes either way
                // (z = screen normal, y = long axis).
                if (AttitudeSensor.current == null
                    || GravitySensor.current == null)
                {
                    return false; // No reading yet — poll retries.
                }
                attitude = AttitudeSensor.current.attitude.ReadValue();
                g = GravitySensor.current.gravity.ReadValue();
                fromInputSystem = true;
                if (attitude.x * attitude.x + attitude.y * attitude.y
                    + attitude.z * attitude.z + attitude.w * attitude.w < 0.25f
                    || g.sqrMagnitude < 0.25f)
                {
                    return false; // No reading yet — poll retries.
                }
            }
            gyroFromInputSystem = fromInputSystem;
            gyroReferenceAttitude = attitude;
            gyroReferenceGravity = g.normalized;
            gyroThrottleSign = GyroThrottleSign(attitude, gyroReferenceGravity);
            gyroCalibrated = true;
            // Calibration landed — now the stick may hide.
            UpdateJoystickVisibility();
            return true;
        }

        // Unity's gyro attitude is right-handed; this is the
        // documented conversion to Unity space (Gyroscope.attitude):
        // (x, y, -z, -w). Both the stored reference and every live
        // reading go through it, so the delta between them is the
        // phone's real rotation since calibration, in the device
        // frame at calibration time.
        private static Quaternion ConvertGyroAttitude(Quaternion raw)
        {
            return new Quaternion(raw.x, raw.y, -raw.z, -raw.w);
        }

        // Which way is "yoke-forward" on this phone: the long-axis
        // rotation reads the same physical tilt with opposite signs
        // in landscape-left vs landscape-right, so the sign is fixed
        // once, at calibration, from the sensors — never from
        // Screen.orientation (its LandscapeLeft/Right mapping is
        // easy to get backwards and the game never reads it
        // elsewhere). While the phone is upright-ish, gravity's
        // x-component says it (landscape-left: gravity runs down
        // the -x side, so -sign(g.x) = +1); near flat, gravity
        // carries nothing, so the top edge's world x-component
        // says it instead (device +y in world: west = left,
        // east = right). Both encode the same direction.
        private static float GyroThrottleSign(Quaternion attitude, Vector3 gravity)
        {
            if (Mathf.Abs(gravity.x) >= 0.5f)
            {
                return gravity.x < 0f ? 1f : -1f;
            }
            Vector3 topEdge = attitude * Vector3.up;
            if (Mathf.Abs(topEdge.x) < 0.01f)
            {
                return 1f;
            }
            return topEdge.x < 0f ? 1f : -1f;
        }

        // The rotation from the calibrated orientation to now, in
        // the calibrated device frame. False when the live attitude
        // has no reading yet (delta is identity then).
        private bool TryGyroAttitudeDelta(out Quaternion delta)
        {
            delta = Quaternion.identity;
            Quaternion attitude = gyroFromInputSystem
                && AttitudeSensor.current != null
                ? AttitudeSensor.current.attitude.ReadValue()
                : ConvertGyroAttitude(Input.gyro.attitude);
            if (attitude.x * attitude.x + attitude.y * attitude.y
                + attitude.z * attitude.z + attitude.w * attitude.w < 0.25f)
            {
                return false;
            }
            delta = Quaternion.Inverse(gyroReferenceAttitude) * attitude;
            return true;
        }

        private void UpdateJoystickVisibility()
        {
            // 2026-12-25 (Jesse): the stick stays visible until a
            // gyro calibration has actually landed — gyro mode
            // must never leave the player with no steering.
            bool showStick = CurrentMovementInput != MovementInput.Gyroscope
                || !SystemInfo.supportsGyroscope || !gyroCalibrated;
            if (joystickRingRect != null && joystickRingRect.gameObject.activeSelf != showStick)
            {
                // The knob is a child of the ring, so hiding the ring
                // hides both — and the JoystickHandler with it, so no
                // drag can arrive while tilt steering is active.
                joystickRingRect.gameObject.SetActive(showStick);
            }
        }

        /// <summary>2026-12-02 (build #49): the steering input a
        /// scheme uses — tilt for the three tilt games (GoF1, Space
        /// Commander, Crash Drive 2), the stick for the rest.</summary>
        private static MovementInput SchemeSteering(ControlScheme scheme)
        {
            switch (scheme)
            {
                case ControlScheme.GalaxyOnFire1:
                case ControlScheme.SpaceCommander:
                case ControlScheme.CrashDrive2:
                    return MovementInput.Gyroscope;
                default:
                    return MovementInput.Buttons;
            }
        }

        /// <summary>2026-12-02 (build #49): apply the current
        /// scheme's layout + fire behaviour. applySteering true
        /// (the picker) also sets the steering input to the
        /// scheme's own; false (Awake restore) leaves the saved
        /// MovementInput alone — see the Awake comment. Every step
        /// null-guards, so calling it before BuildUI finishes is
        /// safe (the Awake call runs after BuildUI anyway).</summary>
        private void ApplyControlScheme(bool applySteering)
        {
            ControlScheme scheme = CurrentControlScheme;
            if (applySteering)
            {
                SetMovementInput(SchemeSteering(scheme));
            }
            ApplySchemeButtonPositions(scheme);
            schemeFireTogglesAutoFire = scheme == ControlScheme.GalaxyOnFire1;
            schemeDoubleTapAutoFire = scheme == ControlScheme.GalaxyOnFire2;
            bool forceAutoFire = scheme == ControlScheme.GalaxyOnFire3;
            if (forceAutoFire && !schemeForceAutoFire)
            {
                // Entering GoF3: the ship fires on its own, so the
                // player's own auto-fire setting is saved for the
                // way back out.
                savedAutoFireOn = autoFireOn;
                hasSavedAutoFire = true;
                SetAutoFire(true);
            }
            else if (!forceAutoFire && schemeForceAutoFire && hasSavedAutoFire)
            {
                // Leaving GoF3: the player's own setting comes back.
                SetAutoFire(savedAutoFireOn);
                hasSavedAutoFire = false;
            }
            schemeForceAutoFire = forceAutoFire;
            // Speed slider: visible in EVERY scheme (build #426,
            // Jesse — the blue speed bar was missing on v415).
            // It used to hide in GoF1/GoF2/GoF3 (build #49: tilt
            // has no throttle axis, GoF2 has no velocity adjust,
            // GoF3's right stick replaces it), but Jesse's v415
            // screenshot is the GoF2 scheme with the bar gone, so
            // the bar + % label now show whatever scheme is
            // picked. The fraction logic is untouched.
            // 2026-12-25 (Jesse): HIDE BUTTONS also hides the
            // blue speed bar, so respect the hidden state here.
            SetSpeedSliderVisible(!ButtonsHidden);
            // FIRE: GoF3 has no fire button (auto-fire is the
            // scheme). Nothing else writes fireButtonObj's active
            // state, so this cannot fight the poll.
            if (fireButtonObj != null)
            {
                fireButtonObj.SetActive(scheme != ControlScheme.GalaxyOnFire3);
            }
            // 2026-12-25 (Jesse): SEC FIRE / SEC TOGGLE stay in
            // GoF3 — each scheme is unique to its game WITHOUT
            // losing existing functions. GoF3 still hides FIRE
            // (auto-fire is its scheme); secondaries keep their
            // hold button and cycle button. The Update poll owns
            // the no-secondary-fitted hide for SEC TOGGLE.
            if (secFireButtonObj != null)
            {
                secFireButtonObj.SetActive(true);
            }
            if (secToggleButtonObj != null)
            {
                secToggleButtonObj.SetActive(true);
            }
            UpdateEnergyButton();
            // Space Commander: swipe to look — free-look on when the
            // scheme is picked (the LOOK button still toggles it
            // afterwards). Only on pick, not on Awake restore: the
            // camera may not exist yet at Awake, and a restore must
            // not steal a look the player turned off.
            if (applySteering && scheme == ControlScheme.SpaceCommander)
            {
                if (cachedCamera == null)
                {
                    cachedCamera = FindFirstObjectByType<ChaseCamera>();
                }
                if (cachedCamera != null && !cachedCamera.FreeLookEnabled)
                {
                    cachedCamera.SetFreeLook(true);
                    UpdateLookButton(true);
                }
            }
            // v581: per-scheme button styles (Groundfire
            // restores today's look exactly).
            ApplySchemeButtonStyles(scheme);
            UpdateRightStickVisibility();
            CustomControls.ApplyToHud();
        }

        /// <summary>2026-12-02 (build #49): per-scheme positions
        /// for the four buttons that move. Every other button stays
        /// exactly where BuildUI put it in every scheme — the
        /// Groundfire default is byte-identical to today. Centres
        /// are in the layout script's coordinates (x from left, y
        /// from bottom, 1280x720); hud_layout_check.py verifies
        /// every preset against the same rules as the default.</summary>
        private void ApplySchemeButtonPositions(ControlScheme scheme)
        {
            // FIRE — default bottom-right (1225, 50); CD2 pedals
            // put it left of the brake pedal (1031, 50).
            if (scheme == ControlScheme.CrashDrive2)
            {
                SetSchemeButtonPosition(schemeFireRect, 1f, 0f, 1031f, 50f);
            }
            else
            {
                SetSchemeButtonPosition(schemeFireRect, 1f, 0f, 1225f, 50f);
            }
            // BRAKE restored to the bottom (build #426, Jesse —
            // BRAKE missing too on v415): bottom left of FIRE
            // (1032, 50) in every scheme. GoF2 used to move it
            // to the left column (204, 340) so REAR could take
            // its place; REAR now lives in the bottom row right
            // of VORTEX (build #424), so nothing needs the spot.
            // CD2 pedals keep BRAKE on FIRE's big bottom-right
            // spot (1225, 50) — still the bottom.
            if (scheme == ControlScheme.CrashDrive2)
            {
                SetSchemeButtonPosition(schemeBrakeRect, 1f, 0f, 1225f, 50f);
            }
            else
            {
                SetSchemeButtonPosition(schemeBrakeRect, 1f, 0f, 1032f, 50f);
            }
            // LOCK — default in the left column (29, 242;
            // build #428, Jesse: left stack down 30 px).
            // 2026-12-04
            // (build #97): Space Commander no longer moves it to
            // the right edge — the old AIM LOCK spot (TARGET's
            // home) is gone, row B is packed edge to edge, and the
            // tilt scheme frees the left thumb, so LOCK at home
            // is reachable as-is. TARGET still moves (below).
            SetSchemeButtonPosition(schemeLockRect, 0f, 0f, 29f, 242f);
            // TARGET — default right-edge column (1235, 338, anchor
            // (1, 0.5)); SC moves it to the free left-column spot
            // (204, 340) — the old LOCK-home swap no longer fits,
            // the left column is stacked tight at 90 px centres.
            if (scheme == ControlScheme.SpaceCommander)
            {
                SetSchemeButtonPosition(schemeTargetRect, 0f, 0f, 204f, 340f);
            }
            else
            {
                SetSchemeButtonPosition(schemeTargetRect, 1f, 0.5f, 1235f, 338f);
            }
            // Flight pair (2026-12-11, build #337 — Jesse; PITCH
            // UP/DOWN in the sky, ALT UP/DOWN in space since build
            // #342) — default stacked right of AUTO / KAHDOR at
            // (123,452) / (123,362), 10 px clear of the left column.
            // Space Commander TARGET sits at (204,340)
            // (x 162-246, y 300-380), which the default lower button
            // (x 81-165, y 322-402) would cover by 3 px — so in
            // that scheme the pair shifts one row up, to
            // (123,542) / (123,452): the lower button then sits
            // right of AUTO, the upper right of DEST, still stacked
            // and clear of BRAKE / TARGET (32 px), DEST (10 px) and
            // the stats panel (30 px). hud_layout_check.py verifies
            // both placements and both label sets in every scheme.
            // Build #347: ASCEND / DIVE ride the same stack
            // while diving (ASCEND = up spot, DIVE = down
            // spot) — same centres, same shift, so the stack
            // never moves between sky / space / underwater.
            if (scheme == ControlScheme.SpaceCommander)
            {
                SetSchemeButtonPosition(schemeAltitudeUpRect, 0f, 0f, 123f, 542f);
                SetSchemeButtonPosition(schemeAltitudeDownRect, 0f, 0f, 123f, 452f);
                SetSchemeButtonPosition(schemeAscendRect, 0f, 0f, 123f, 542f);
                SetSchemeButtonPosition(schemeDiveRect, 0f, 0f, 123f, 452f);
            }
            else
            {
                SetSchemeButtonPosition(schemeAltitudeUpRect, 0f, 0f, 123f, 452f);
                SetSchemeButtonPosition(schemeAltitudeDownRect, 0f, 0f, 123f, 362f);
                SetSchemeButtonPosition(schemeAscendRect, 0f, 0f, 123f, 452f);
                SetSchemeButtonPosition(schemeDiveRect, 0f, 0f, 123f, 362f);
            }
        }

        /// <summary>2026-12-02 (build #49): place a button so its
        /// CENTRE lands at (cx, cy) in layout-script coordinates,
        /// whatever anchor it currently has. anchorX 0 = left
        /// edge, 1 = right edge; anchorY 0 = bottom, 0.5 = vertical
        /// centre (TARGET's home). Mirrors the anchoredPosition
        /// math BuildUI uses for each anchor, safe-area insets
        /// included.</summary>
        private void SetSchemeButtonPosition(RectTransform rect, float anchorX, float anchorY, float cx, float cy)
        {
            if (rect == null)
            {
                return;
            }
            rect.anchorMin = new Vector2(anchorX, anchorY);
            rect.anchorMax = new Vector2(anchorX, anchorY);
            float x = anchorX == 0f
                ? safeLeftInset + cx
                : -(safeRightInset + (1280f - cx));
            float y = anchorY > 0.25f ? cy - 360f : safeBottomInset + cy;
            rect.anchoredPosition = new Vector2(x, y);
        }


        // v581 (Jesse): control-scheme button styles. Each
        // non-Groundfire scheme re-skins every gameplay button
        // (CreateHoldButton / CreateTapButton / maneuver
        // options — registered at build) with a procedural
        // shape overlay: a translucent SchemeFill + SchemeFrame
        // child pair under the label, generated in code (no
        // copied artwork/icons/fonts). The overlay approach
        // is deliberate: rects, hit areas, labels, functions
        // and every existing state recolour (pressed /
        // active / cooldown ColorBlocks and poll colours)
        // stay exactly as built and show through the fill,
        // so no function is lost, nothing moves or overlaps
        // (STOP included — frame only, red octagon kept),
        // text fit is untouched, and the Groundfire scheme
        // simply deactivates the overlays and restores the
        // snapshotted label/slider/stick colours — visually
        // byte-for-byte today's HUD. Style tokens follow
        // groundfire-control-scheme-button-styles-spec.md
        // (verified layout/colour families; exact hex/alpha
        // are inferred — Jesse's eye on the preview decides).
        private readonly List<GameObject> schemeStyledButtons =
            new List<GameObject>();
        private readonly Dictionary<GameObject, Color>
            schemeOriginalLabelColors =
                new Dictionary<GameObject, Color>();
        private bool schemeStyleSnapshotTaken;
        private Color schemeOrigSliderTrack;
        private Color schemeOrigSliderFill;
        private Color schemeOrigSliderKnob;
        private Color schemeOrigSliderLabel;
        private static readonly Dictionary<string, Sprite>
            schemeShapeCache = new Dictionary<string, Sprite>();

        private struct SchemeStyle
        {
            public string Shape;      // disc/angular/ghost/hex/pedal
            public float FrameInner;  // frame band inner edge (0..1)
            public Color Fill;
            public Color Edge;
            public Color Label;
            public Color PrimaryFill;
            public Color PrimaryEdge;
            public Color PrimaryLabel;
            public Color SliderFill;
            public Color SliderLabel;
            public Color StickTint;
            public Color KnobTint;
        }

        private static SchemeStyle StyleForScheme(ControlScheme scheme)
        {
            SchemeStyle st = new SchemeStyle();
            switch (scheme)
            {
                case ControlScheme.GalaxyOnFire1:
                    // Deep navy discs, bright cyan glowing ring.
                    st.Shape = "disc"; st.FrameInner = 0.84f;
                    st.Fill = new Color(0.04f, 0.16f, 0.29f, 0.55f);
                    st.Edge = new Color(0.21f, 0.71f, 1.00f, 1f);
                    st.Label = new Color(0.85f, 0.96f, 1.00f, 1f);
                    st.PrimaryFill = new Color(0.08f, 0.30f, 0.55f, 0.65f);
                    st.PrimaryEdge = new Color(0.45f, 0.85f, 1.00f, 1f);
                    st.PrimaryLabel = Color.white;
                    st.SliderFill = new Color(0.21f, 0.71f, 1.00f, 0.65f);
                    st.SliderLabel = new Color(0.85f, 0.96f, 1.00f, 1f);
                    st.StickTint = new Color(0.55f, 0.85f, 1.00f, 1f);
                    st.KnobTint = new Color(0.70f, 0.90f, 1.00f, 1f);
                    break;
                case ControlScheme.GalaxyOnFire2:
                    // Steel-blue angular panels, pale-cyan edge.
                    st.Shape = "angular"; st.FrameInner = 0.90f;
                    st.Fill = new Color(0.07f, 0.23f, 0.37f, 0.50f);
                    st.Edge = new Color(0.50f, 0.83f, 1.00f, 0.95f);
                    st.Label = Color.white;
                    st.PrimaryFill = new Color(0.10f, 0.32f, 0.52f, 0.60f);
                    st.PrimaryEdge = new Color(0.70f, 0.90f, 1.00f, 1f);
                    st.PrimaryLabel = Color.white;
                    st.SliderFill = new Color(0.30f, 0.65f, 0.95f, 0.60f);
                    st.SliderLabel = Color.white;
                    st.StickTint = Color.white;
                    st.KnobTint = Color.white;
                    break;
                case ControlScheme.GalaxyOnFire3:
                    // Minimal ghost rings, amber selected/SEC,
                    // cyan boost (special-cased below).
                    st.Shape = "ghost"; st.FrameInner = 0.93f;
                    st.Fill = new Color(1f, 1f, 1f, 0.12f);
                    st.Edge = new Color(0.85f, 0.97f, 1.00f, 0.85f);
                    st.Label = new Color(1f, 1f, 1f, 0.92f);
                    st.PrimaryFill = new Color(1f, 0.76f, 0.20f, 0.22f);
                    st.PrimaryEdge = new Color(1f, 0.76f, 0.20f, 1f);
                    st.PrimaryLabel = Color.white;
                    st.SliderFill = new Color(0.31f, 0.89f, 1.00f, 0.50f);
                    st.SliderLabel = Color.white;
                    st.StickTint = new Color(1f, 1f, 1f, 0.55f);
                    st.KnobTint = new Color(1f, 1f, 1f, 0.75f);
                    break;
                case ControlScheme.SpaceCommander:
                    // Chunky dark-blue hex-cut, orange primaries
                    // (FIRE / LOCK=AIM LOCK / ENERGY), red brake.
                    st.Shape = "hex"; st.FrameInner = 0.88f;
                    st.Fill = new Color(0.04f, 0.18f, 0.36f, 0.70f);
                    st.Edge = new Color(0.35f, 0.65f, 1.00f, 1f);
                    st.Label = Color.white;
                    st.PrimaryFill = new Color(1.00f, 0.54f, 0.12f, 0.88f);
                    st.PrimaryEdge = new Color(1.00f, 0.85f, 0.25f, 1f);
                    st.PrimaryLabel = new Color(0.08f, 0.10f, 0.16f, 1f);
                    st.SliderFill = new Color(1.00f, 0.54f, 0.12f, 0.70f);
                    st.SliderLabel = new Color(1.00f, 0.85f, 0.25f, 1f);
                    st.StickTint = new Color(0.65f, 0.80f, 1.00f, 1f);
                    st.KnobTint = new Color(1.00f, 0.70f, 0.40f, 1f);
                    break;
                case ControlScheme.CrashDrive2:
                    // Arcade pedals: translucent white/grey,
                    // thick white border, dark labels (readable
                    // on the pale fill — Jewel's call; labels
                    // keep their Groundfire names/functions,
                    // BOOST is the nitro pedal, BRAKE the
                    // brake pedal, speed slider unchanged).
                    st.Shape = "pedal"; st.FrameInner = 0.82f;
                    st.Fill = new Color(0.92f, 0.94f, 0.96f, 0.42f);
                    st.Edge = new Color(1f, 1f, 1f, 0.95f);
                    st.Label = new Color(0.10f, 0.12f, 0.16f, 1f);
                    st.PrimaryFill = new Color(0.20f, 0.65f, 1.00f, 0.45f);
                    st.PrimaryEdge = Color.white;
                    st.PrimaryLabel = new Color(0.08f, 0.10f, 0.16f, 1f);
                    st.SliderFill = new Color(0.85f, 0.88f, 0.92f, 0.60f);
                    st.SliderLabel = Color.white;
                    st.StickTint = new Color(1f, 1f, 1f, 0.85f);
                    st.KnobTint = Color.white;
                    break;
                default:
                    st.Shape = "disc"; st.FrameInner = 0.88f;
                    st.Fill = Color.clear; st.Edge = Color.clear;
                    st.Label = Color.white;
                    st.PrimaryFill = Color.clear;
                    st.PrimaryEdge = Color.clear;
                    st.PrimaryLabel = Color.white;
                    st.SliderFill = Color.clear;
                    st.SliderLabel = Color.white;
                    st.StickTint = Color.white;
                    st.KnobTint = Color.white;
                    break;
            }
            return st;
        }

        private static float SchemeShapeMetric(string shape,
            float u, float v)
        {
            float au = Mathf.Abs(u);
            float av = Mathf.Abs(v);
            switch (shape)
            {
                case "angular":
                    return Mathf.Max(Mathf.Max(au, av),
                        (au + av) / 1.72f);
                case "hex":
                    return Mathf.Max(Mathf.Max(au, av * 1.08f),
                        (au + 0.55f * av) / 1.28f);
                case "pedal":
                    float qx = Mathf.Max(au - 0.55f, 0f);
                    float qy = Mathf.Max(av - 0.55f, 0f);
                    return Mathf.Sqrt(qx * qx + qy * qy) / 0.45f;
                default: // disc / ghost
                    return Mathf.Sqrt(u * u + v * v);
            }
        }

        private static Sprite SchemeShapeSprite(string shape,
            bool frame, float frameInner)
        {
            string key = shape + (frame ? "Frame" : "Fill")
                + frameInner.ToString("F2");
            Sprite cached;
            if (schemeShapeCache.TryGetValue(key, out cached)
                && cached != null)
            {
                return cached;
            }
            int s = 256;
            Texture2D tex = NewStyleTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                float v = ((y + 0.5f) - c) / c;
                for (int x = 0; x < s; x++)
                {
                    float u = ((x + 0.5f) - c) / c;
                    float m = SchemeShapeMetric(shape, u, v);
                    float alpha;
                    if (frame)
                    {
                        alpha = Mathf.Clamp01((m - frameInner) / 0.02f)
                            * Mathf.Clamp01((1f - m) / 0.02f);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01((0.98f - m) / 0.02f);
                    }
                    px[y * s + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex,
                new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect);
            schemeShapeCache[key] = sprite;
            return sprite;
        }

        private static Image EnsureSchemeOverlay(GameObject root,
            string childName)
        {
            Transform existing = root.transform.Find(childName);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(childName);
                go.transform.SetParent(root.transform, false);
                Image created = go.AddComponent<Image>();
                created.raycastTarget = false;
                RectTransform rect = go.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            return go.GetComponent<Image>();
        }

        private void SnapshotSchemeStyleOriginals()
        {
            if (schemeStyleSnapshotTaken)
            {
                return;
            }
            schemeStyleSnapshotTaken = true;
            for (int i = 0; i < schemeStyledButtons.Count; i++)
            {
                GameObject root = schemeStyledButtons[i];
                if (root == null) continue;
                Text label = root.GetComponentInChildren<Text>();
                if (label != null
                    && !schemeOriginalLabelColors.ContainsKey(root))
                {
                    schemeOriginalLabelColors[root] = label.color;
                }
            }
            if (speedSliderTrackRect != null)
            {
                Image img = speedSliderTrackRect.GetComponent<Image>();
                if (img != null) schemeOrigSliderTrack = img.color;
            }
            if (speedSliderFillRect != null)
            {
                Image img = speedSliderFillRect.GetComponent<Image>();
                if (img != null) schemeOrigSliderFill = img.color;
            }
            if (speedSliderKnobRect != null)
            {
                Image img = speedSliderKnobRect.GetComponent<Image>();
                if (img != null) schemeOrigSliderKnob = img.color;
            }
            if (speedSliderLabel != null)
            {
                schemeOrigSliderLabel = speedSliderLabel.color;
            }
        }

        private static bool IsSchemePrimaryButton(string name)
        {
            return name == "FireButton" || name == "SecFireButton"
                || name == "BoostButton" || name == "MissileButton"
                || name == "LockButton" || name == "EnergyButton";
        }

        /// <summary>v581: apply a scheme's button style (or
        /// restore Groundfire exactly). Called from
        /// ApplyControlScheme on pick and on Awake restore;
        /// safe before BuildUI finishes (null-guarded, and
        /// the registry only holds built buttons).</summary>
        private void ApplySchemeButtonStyles(ControlScheme scheme)
        {
            SnapshotSchemeStyleOriginals();
            bool groundfire = scheme == ControlScheme.Groundfire;
            SchemeStyle st = StyleForScheme(scheme);
            for (int i = 0; i < schemeStyledButtons.Count; i++)
            {
                GameObject root = schemeStyledButtons[i];
                if (root == null) continue;
                Image fill = EnsureSchemeOverlay(root, "SchemeFill");
                Image frame = EnsureSchemeOverlay(root, "SchemeFrame");
                Text label = root.GetComponentInChildren<Text>();
                if (groundfire)
                {
                    fill.gameObject.SetActive(false);
                    frame.gameObject.SetActive(false);
                    Color orig;
                    if (label != null
                        && schemeOriginalLabelColors.TryGetValue(
                            root, out orig))
                    {
                        label.color = orig;
                    }
                    CanvasGroup group =
                        root.GetComponent<CanvasGroup>();
                    if (group != null) group.alpha = 1f;
                    continue;
                }
                bool primary = IsSchemePrimaryButton(root.name);
                // STOP / SELF DESTRUCT keep their safety faces
                // (red octagon / hazard ring): scheme frame
                // only, no fill over them, label untouched.
                bool safety = root.name == "StopButton"
                    || root.name == "SelfDestructButton";
                Color fillColor = primary ? st.PrimaryFill : st.Fill;
                Color edgeColor = primary ? st.PrimaryEdge : st.Edge;
                Color labelColor = primary
                    ? st.PrimaryLabel : st.Label;
                // Scheme accents the spec calls out.
                if (scheme == ControlScheme.GalaxyOnFire3
                    && root.name == "BoostButton")
                {
                    fillColor = new Color(0.31f, 0.89f, 1f, 0.18f);
                    edgeColor = new Color(0.31f, 0.89f, 1f, 1f);
                    labelColor = Color.white;
                }
                if (scheme == ControlScheme.SpaceCommander
                    && root.name == "BrakeButton")
                {
                    fillColor = new Color(0.45f, 0.08f, 0.08f, 0.75f);
                    edgeColor = new Color(1f, 0.30f, 0.25f, 1f);
                    labelColor = Color.white;
                }
                if (scheme == ControlScheme.CrashDrive2
                    && root.name == "BoostButton")
                {
                    // Nitro pedal.
                    fillColor = new Color(1f, 0.55f, 0.15f, 0.55f);
                }
                if (scheme == ControlScheme.CrashDrive2
                    && root.name == "BrakeButton")
                {
                    fillColor = new Color(0.85f, 0.25f, 0.20f, 0.45f);
                }
                fill.sprite = SchemeShapeSprite(st.Shape, false,
                    st.FrameInner);
                fill.color = fillColor;
                fill.gameObject.SetActive(!safety);
                frame.sprite = SchemeShapeSprite(st.Shape, true,
                    st.FrameInner);
                frame.color = edgeColor;
                frame.gameObject.SetActive(true);
                if (label != null && !safety
                    && root.name != "KahdorButton")
                {
                    // KAHDOR's label colour is poll-owned
                    // (red at 0 cells) — never fight it.
                    label.color = labelColor;
                    label.transform.SetAsLastSibling();
                }
            }
            // Speed slider recoloured per scheme only;
            // visibility (incl. HIDE BUTTONS hiding it) and
            // the fraction logic are untouched.
            if (speedSliderTrackRect != null)
            {
                Image img = speedSliderTrackRect.GetComponent<Image>();
                if (img != null)
                {
                    img.color = groundfire
                        ? schemeOrigSliderTrack
                        : new Color(st.SliderFill.r, st.SliderFill.g,
                            st.SliderFill.b, 0.35f);
                }
            }
            if (speedSliderFillRect != null)
            {
                Image img = speedSliderFillRect.GetComponent<Image>();
                if (img != null)
                {
                    img.color = groundfire
                        ? schemeOrigSliderFill : st.SliderFill;
                }
            }
            if (speedSliderLabel != null)
            {
                speedSliderLabel.color = groundfire
                    ? schemeOrigSliderLabel : st.SliderLabel;
            }
            // Sticks tinted per scheme (both sticks; the
            // right stick only shows in GoF3 as before).
            ApplyStickTint(joystickRingRect, joystickKnobRect,
                groundfire, st);
            ApplyStickTint(rightStickRingRect, rightStickKnobRect,
                groundfire, st);
        }

        private static void ApplyStickTint(RectTransform ring,
            RectTransform knob, bool groundfire, SchemeStyle st)
        {
            if (ring != null)
            {
                Image img = ring.GetComponent<Image>();
                if (img != null)
                {
                    img.color = groundfire ? Color.white : st.StickTint;
                }
            }
            if (knob != null)
            {
                Image img = knob.GetComponent<Image>();
                if (img != null)
                {
                    img.color = groundfire ? Color.white : st.KnobTint;
                }
            }
        }

        // v581: disabled tap buttons dim as a whole in a
        // styled scheme (the overlay would otherwise keep
        // them looking live); Groundfire alpha stays 1.
        private void UpdateSchemeStyleStates()
        {
            if (CurrentControlScheme == ControlScheme.Groundfire)
            {
                return;
            }
            for (int i = 0; i < schemeStyledButtons.Count; i++)
            {
                GameObject root = schemeStyledButtons[i];
                if (root == null || !root.activeInHierarchy)
                {
                    continue;
                }
                Button button = root.GetComponent<Button>();
                if (button == null) continue;
                CanvasGroup group = root.GetComponent<CanvasGroup>();
                if (group == null)
                {
                    group = root.AddComponent<CanvasGroup>();
                }
                group.alpha = button.interactable ? 1f : 0.45f;
            }
        }

        private void SetSpeedSliderVisible(bool visible)
        {
            // The fill + knob are children of the track, so hiding
            // the track hides them; the % label is a separate object
            // under the canvas and hides with it.
            if (speedSliderTrackRect != null)
            {
                speedSliderTrackRect.gameObject.SetActive(visible);
            }
            if (speedSliderLabel != null)
            {
                speedSliderLabel.gameObject.SetActive(visible);
            }
        }

        private void UpdateRightStickVisibility()
        {
            // Sticks are never hidden by HIDE BUTTONS (same as the
            // main stick) — only by the scheme. Called from
            // ApplyControlScheme and from the Update poll.
            // 2026-12-03 (build #82): hidden while a maneuver
            // radial is open — the GoF3 right stick is the only
            // stick overlapping a radial option (AIR ROLL B's
            // right column). The main joystick keeps steering
            // while choosing; the radial blocker leaves it
            // uncovered.
            bool show = CurrentControlScheme == ControlScheme.GalaxyOnFire3
                && openRadial == RadialNone;
            if (rightStickRingRect != null && rightStickRingRect.gameObject.activeSelf != show)
            {
                rightStickRingRect.gameObject.SetActive(show);
                if (show)
                {
                    SyncRightStickKnob();
                }
            }
        }

        // Tilt steering (2026-12-01, Jesse; reworked 2026-12-02,
        // build #50 — the gravity-only version was broken, see
        // below). Steering is the phone's rotation about the
        // screen normal since calibration (roll it like a steering
        // wheel); throttle is the rotation about the long axis
        // since calibration (push the yoke forward to speed up).
        // Both come from Input.gyro.attitude, so they work from
        // ANY calibration hold — upright, reclined, or flat — and
        // in both landscape orientations; yawing the phone (turning
        // it in the horizontal plane) moves neither axis. Both use
        // the stick's 0.15 dead zone and -1..1 range.
        //
        // Why gravity alone could not work (proven in
        // ~/workspace/gof2_ground/build50/gyro_sim.py, 42 checks):
        // gravity cannot sense rotation about itself. Calibrated
        // flat, the roll axis IS the gravity axis, so GyroSteer
        // was exactly 0 and GyroThrottle ~0 no matter how far the
        // phone was tilted — the mode was dead whenever the player
        // calibrated with the phone in their lap. Near flat the
        // throttle also faded (0.55 upright -> 0.19 at 60 deg
        // recline). The attitude delta has none of that: the same
        // 20 deg tilt reads 0.56 from every hold. Signs were
        // verified against the old formulas wherever the old ones
        // were alive, so the control directions do not change.
        // Calibrate in the hold you play in — the calibration IS
        // level, so calibrating upright and playing reclined still
        // leaves a constant offset (any relative scheme does).
        private float GyroSteer()
        {
            if (!gyroCalibrated)
            {
                return 0f;
            }
            Quaternion delta;
            if (!TryGyroAttitudeDelta(out delta))
            {
                return 0f;
            }
            // delta.z is sin(roll / 2): rolling the phone clockwise
            // as seen by the player is a negative rotation about the
            // screen normal (+z, out of the screen toward the
            // player), so the minus sign makes roll-right steer
            // right. Full deflection at ~38 deg (GyroTiltGain).
            float roll = -2f * Mathf.Asin(Mathf.Clamp(delta.z, -1f, 1f)) * GyroTiltGain;
            return ApplyGyroDeadZone(roll);
        }

        private float GyroThrottle()
        {
            if (!gyroCalibrated)
            {
                return 0f;
            }
            Quaternion delta;
            if (!TryGyroAttitudeDelta(out delta))
            {
                return 0f;
            }
            // delta.y is sin(pitch / 2): rotation about the long
            // axis since calibration. gyroThrottleSign (fixed at
            // calibration) makes pushing the yoke forward positive
            // in both landscape orientations.
            float pitch = gyroThrottleSign * 2f * Mathf.Asin(Mathf.Clamp(delta.y, -1f, 1f)) * GyroTiltGain;
            return ApplyGyroDeadZone(pitch);
        }

        private static float ApplyGyroDeadZone(float value)
        {
            if (Mathf.Abs(value) < JoystickDeadZone)
            {
                return 0f;
            }
            return Mathf.Clamp(value, -1f, 1f);
        }
        // 2026-12-01 (Jesse): AUTO FIRE — tap toggle directly above
        // FIRE. While on, primaries fire continuously through the
        // exact same path as holding FIRE (FireHeld ORs this in, so
        // VehicleWeapon sees no difference) — same aim, ranges,
        // and garage / dialogue gates. Primaries only: missiles
        // (tap edge) and turrets (own logic) are untouched.
        // Auto-off on garage open, vehicle destruction, and
        // vehicle switch (Update poll + SetVisible).
        private Button autoFireButton;
        private bool autoFireOn;
        private VehicleController lastAutoFireVehicle;
        // 2026-12-02 (build #49): control-scheme state. The
        // scheme's steering input is the existing MovementInput
        // (SetMovementInput); these fields are only the layout /
        // behaviour bits the picker adds. The gyro internals
        // (GyroSteer / CalibrateGyroNow) are NOT touched here —
        // build #50 owns that path.
        private Button rearButton;
        private Text rearLabel;
        private bool rearButtonVisible;
        private bool rearButtonActive;
        private RectTransform rightStickRingRect;
        private RectTransform rightStickKnobRect;
        private bool rightStickRollArmed = true;
        private bool schemeFireTogglesAutoFire;
        private bool schemeDoubleTapAutoFire;
        private bool schemeForceAutoFire;
        private float lastFireDownTime = -10f;
        // Build #392 (Jesse): double-tap move joystick in space =
        // auto-level. Tap state: down time, worst deflection this
        // touch, last completed tap time. Steering drags (deflection
        // >= 0.35) and holds (> 0.25 s) never count as taps, so a
        // single tap or normal steering cannot trigger it.
        private float joystickDownTime = -10f;
        private float joystickTouchMaxDeflection;
        private float lastJoystickTapTime = -10f;
        private bool savedAutoFireOn;
        private bool hasSavedAutoFire;
        private bool autoFireButtonVisible;
        private GameObject fireButtonObj;
        // 2026-12-07 (build #223, Jesse): SEC FIRE — the hold
        // twin of FIRE for the fitted secondary. Hidden in GoF3
        // with FIRE (same block below); stays visible with FIRE
        // when buttons are hidden (not in hideableButtons — the
        // fire buttons stay by design, same as FIRE).
        private GameObject secFireButtonObj;
        // 2026-12-07 (build #239, Jesse): SEC TOGGLE — the tap
        // button left of SEC FIRE that picks the default secondary
        // (the cycle start). Its label shows the current default
        // secondary's name. Hidden when no secondary is fitted
        // and in GoF3 with FIRE / SEC FIRE (the scheme method owns
        // GoF3, the Update poll owns the fitted check — both agree,
        // same dual ownership as REAR). Stays visible with FIRE
        // when buttons are hidden (not in hideableButtons — the
        // fire buttons stay by design, same as FIRE / SEC FIRE).
        // lastSecToggleDefaultId / lastSecToggleVersion are the
        // label cache: the label is re-read only when the default
        // or the loadout Version changes.
        private Button secToggleButton;
        private GameObject secToggleButtonObj;
        private Text secToggleLabel;
        private string lastSecToggleDefaultId;
        private int lastSecToggleVersion = -1;
        // v581: label cache also keys on the vehicle, the
        // active slot set and the cycle's slot ids, so a
        // mode transition (Space/Sky/Ground/Underwater;
        // Dune/mine = Ground) re-filters the label at once
        // even if the default id and Version look the same.
        private string lastSecToggleVehicleKey;
        private SlotEnvironment lastSecToggleEnv;
        private string lastSecToggleCycleIds;
        // 2026-12-08 (build #262, Jesse): WINGMEN — the tap button
        // that opens the wingman command popup (the five GoF2
        // orders). Hidden when the player owns 0 wingmen (same
        // pattern as SEC TOGGLE, which hides when no secondary is
        // fitted); the Update poll owns the hide, gated with
        // !ButtonsHidden like the other conditional buttons — NOT
        // in hideableButtons, so the hide can never fight the
        // poll's change-detection. Shows in all modes (air /
        // space / land / water) and all control schemes whenever
        // wingmen are owned.
        private Button wingmanButton;
        private GameObject wingmanButtonObj;
        private RectTransform schemeFireRect;
        private RectTransform schemeBrakeRect;
        private RectTransform schemeLockRect;
        private RectTransform schemeTargetRect;
        // 2026-12-11 (build #337, Jesse): flight-pair rects
        // (PITCH UP/DOWN in the sky, ALT UP/DOWN in space since
        // build #342) — ApplySchemeButtonPositions shifts the pair
        // one row up in the GoF2 / Space Commander schemes (see
        // the header note).
        private RectTransform schemeAltitudeUpRect;
        private RectTransform schemeAltitudeDownRect;
        // 2026-12-11 (build #347, Jesse): DIVE / ASCEND rects —
        // the pair sits in the flight-pair stack while diving
        // (ASCEND top = altitude-up spot, DIVE below =
        // altitude-down spot), so ApplySchemeButtonPositions
        // shifts it with the flight pair.
        private RectTransform schemeAscendRect;
        private RectTransform schemeDiveRect;
        private float safeLeftInset;
        private float safeRightInset;
        private float safeBottomInset;
        private static readonly Color AutoFireIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color AutoFireActiveColor = new Color(0.95f, 0.35f, 0.15f, 0.90f);
        // 2026-12-01 (Jesse): TURRET — tap toggle for the player's
        // fitted turret(s). On by default (VehicleTurretSystem.
        // TurretEnabled); off = turrets silent. Bright gold while
        // on (the turret tracer / muzzle-flash colour), dark while
        // off — same toggle language as AUTODOCK / STOP / AUTO
        // FIRE. Session toggle, not persisted; unlike AUTO FIRE it
        // has no auto-off — the hangar gate already suppresses fire
        // while docked, and the choice survives garage visits and
        // vehicle switches. Editor key U lives in InputProvider.
        private Button turretButton;
        private bool turretButtonOn = true;
        private static readonly Color TurretIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color TurretActiveColor = new Color(0.95f, 0.75f, 0.15f, 0.90f);
        // 2026-12-01 (Jesse): MANUAL AIM — tap toggle for drag-to-aim
        // primary fire. On = the crosshair follows a drag anywhere
        // on empty screen and the primaries fire toward it
        // (VehicleWeapon reads ManualAimViewport); off = today's
        // lock / straight-ahead aim. Session toggle, not persisted.
        // Auto-off on autopilot engage, garage open, vehicle
        // destroyed / switched (Update poll + SetVisible), same
        // gates as AUTO FIRE. Editor key A lives in InputProvider.
        private Button manualAimButton;
        private bool manualAimOn;
        private Vector2 manualAimViewport = new Vector2(0.5f, 0.5f);
        private VehicleController lastManualAimVehicle;
        private int aimTouchId = -1;
        private Vector2 aimStartViewport = new Vector2(0.5f, 0.5f);
        private static readonly Color ManualAimIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color ManualAimActiveColor = new Color(0.15f, 0.85f, 1.00f, 0.90f);
        private static readonly Vector2 ManualAimViewportMin = new Vector2(0.06f, 0.06f);
        private static readonly Vector2 ManualAimViewportMax = new Vector2(0.94f, 0.94f);
        // 2026-11-30 (Jesse): STOP — tap toggle button, left of
        // BRAKE. Dark crimson idle; bright red while latched, so
        // the stopped state reads at a glance (same pattern as
        // AUTO / AUTODOCK).
        private Button stopButton;
        private static readonly Color StopIdleColor = new Color(0.70f, 0.12f, 0.18f, 0.85f);
        private static readonly Color StopActiveColor = new Color(0.95f, 0.30f, 0.25f, 0.90f);
        private static readonly Color LockIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color LockActiveColor = new Color(0.85f, 0.20f, 0.12f, 0.90f);
        private static readonly Color AutoIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color AutoActiveColor = new Color(0.05f, 0.55f, 0.75f, 0.90f);
        // 2026-11-30: DIVE / ASCEND buttons (hold, dive-only) —
        // hidden unless the player vehicle is diving (Update poll).
        private GameObject diveButtonObj;
        private GameObject ascendButtonObj;
        private bool diveButtonsVisible;
        // 2026-12-11 (build #337, Jesse): flight-pair buttons
        // (hold, flight-only) — hidden unless the player vehicle
        // is flying in the sky or space (Update poll). Build #342:
        // the cached labels switch PITCH UP/DOWN (sky) vs ALT
        // UP/DOWN (space) in that poll; altitudeButtonsInSpace is
        // the last environment the labels were set for.
        private GameObject altitudeUpButtonObj;
        private GameObject altitudeDownButtonObj;
        private Text altitudeUpLabel;
        private Text altitudeDownLabel;
        private bool altitudeButtonsVisible;
        private bool altitudeButtonsInSpace;
        // 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
        // radials): the old single ROLL button is gone — replaced by
        // radial mains. AIR STUNT A / AIR STUNT B opened fly-only
        // radials of 8 air maneuvers each; DRIVE STUNT A / B opened
        // drive-only radials of 5 ground maneuvers each.
        // 2026-12-05 (build #135 — Jesse: one shared stunt-button
        // pair for all four modes): the AIR STUNT mains are gone —
        // ONE pair (STUNT A / B, at the old DRIVE STUNT positions)
        // serves every mode, its labels switching with the mode
        // (DRIVE / AIR / WATER / SPACE STUNT A/B — GetStuntMode).
        // The mains keep the old ROLL poll pattern (mode-gated +
        // !ButtonsHidden, bright + disabled while a maneuver runs);
        // the radials are built once in BuildUI and hidden until
        // opened. openRadial is 0 (none) or 1..8 (Air A, Air B,
        // Ground A, Ground B, Space A, Space B, Water A, Water B).
        // 2026-12-05 (build #133 — Jesse: water stunts): the
        // WATER STUNT A / B radials have NO buttons of their own
        // in this build — build #135 owns the one shared stunt
        // pair (drive / air / water / space, switching by mode)
        // and opens these radials through the public
        // OpenWaterStuntRadialA / OpenWaterStuntRadialB methods
        // below. The option grids are built here like the others.
        // pendingManeuver is the radial pick
        // InputProvider reads once (ConsumeManeuverRequest).
        // maneuverBlockerObj is the tap-outside catcher (three
        // transparent buttons tiling the screen around the main
        // joystick, so the stick still steers while a radial is
        // open — see BuildManeuverBlocker).
        // 2026-12-05 (build #134 — Jesse: space stunts): the
        // SPACE STUNT A / B radials have NO buttons of their own
        // in this build — build #135 owns the one shared stunt
        // pair (drive / air / water / space, switching by mode)
        // and opens these radials through the public
        // OpenSpaceStuntRadialA / OpenSpaceStuntRadialB methods
        // below. The option grids are built here like the others.
        // 2026-12-05 (build #135): the ONE shared stunt pair —
        // the old AIR STUNT mains are gone; the DRIVE STUNT mains
        // became this pair (same GameObjects, same positions).
        // stuntALabel / stuntBLabel are the cached label Texts so
        // UpdateManeuverButtons can re-letter them per mode;
        // currentStuntMode is the mode the labels last showed
        // (StuntModeNone until the first poll); openRadialMode is
        // the mode the open radial was opened in (StuntModeNone
        // when none is open) — the radial closes when the mode
        // leaves it, except the space radials, which ride the
        // flying regime (see UpdateManeuverButtons).
        private Button stuntAButton;
        private Button stuntBButton;
        private bool stuntAVisible;
        private bool stuntBVisible;
        private Text stuntALabel;
        private Text stuntBLabel;
        private int currentStuntMode = StuntModeNone;
        private int openRadialMode = StuntModeNone;
        private bool maneuverButtonsRunning;
        private int openRadial;
        private SpecialManeuver pendingManeuver = SpecialManeuver.None;
        private Button[] airRollAOptions;
        private Button[] airRollBOptions;
        private Button[] groundRollAOptions;
        private Button[] groundRollBOptions;
        private Button[] spaceRollAOptions;
        private Button[] spaceRollBOptions;
        private Button[] waterRollAOptions;
        private Button[] waterRollBOptions;
        private GameObject maneuverBlockerObj;
        private const int RadialNone = 0;
        private const int RadialAirA = 1;
        private const int RadialAirB = 2;
        private const int RadialGroundA = 3;
        private const int RadialGroundB = 4;
        private const int RadialSpaceA = 5;
        private const int RadialSpaceB = 6;
        private const int RadialWaterA = 7;
        private const int RadialWaterB = 8;
        // 2026-12-05 (build #135): the mode the shared stunt
        // pair serves. Space wins over flying (IsFlying stays
        // true in space); diving wins over both. The water mode
        // also covers flying over the ocean and driving on the
        // water surface (Jesse's widening, 2026-12-05): the
        // plunge / nose dive / hydroplane are directly pickable
        // from the pair in those states, not only via the
        // dive-first route. Accepted trade-off: while flying
        // over the ocean the pair reads WATER, not AIR; while
        // driving on the surface it reads WATER, not DRIVE.
        // Precedence: space > diving > water (ocean / surface)
        // > flying > driving. StuntModeNone = no player vehicle
        // or HIDE BUTTONS — the pair is hidden then, exactly as
        // the old drive/air pairs were. Mode-based, not
        // world-based: the same switch runs in Terran and Vossk.
        private const int StuntModeNone = 0;
        private const int StuntModeDrive = 1;
        private const int StuntModeFly = 2;
        private const int StuntModeDive = 3;
        private const int StuntModeSpace = 4;
        // 2026-12-05 (build #134): the space option kinds, in
        // the same order as the grids in BuildManeuverRadials —
        // ApplySpaceRadialAvailability greys options by them
        // (the verifier checks the orders match).
        private static readonly SpecialManeuver[] SpaceAOptionKinds =
        {
            SpecialManeuver.GravitySlingshot,
            SpecialManeuver.RetrogradeFlipBurn,
            SpecialManeuver.Aerobrake,
            SpecialManeuver.DiveToOrbit,
        };
        private static readonly SpecialManeuver[] SpaceBOptionKinds =
        {
            SpecialManeuver.ZeroGBarrelRoll,
            SpecialManeuver.SnapTurn,
            SpecialManeuver.BoostDrift,
            SpecialManeuver.SpaceUTurn, // build #158: U-turn (4th option)
        };
        // 2026-12-05 (build #133): the water option kinds, in
        // the same order as the grids in BuildManeuverRadials —
        // ApplyWaterRadialAvailability greys options by them
        // (the verifier checks the orders match).
        private static readonly SpecialManeuver[] WaterAOptionKinds =
        {
            SpecialManeuver.Hydroplane,
            SpecialManeuver.Plunge,
            SpecialManeuver.NoseDive,
        };
        private static readonly SpecialManeuver[] WaterBOptionKinds =
        {
            SpecialManeuver.BottomDrive,
            SpecialManeuver.Breach,
            SpecialManeuver.BallastBlow,
        };
        private static readonly Color RollIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color RollActiveColor = new Color(0.05f, 0.55f, 0.75f, 0.90f);
        // 2026-12-05 (build #134): a space option that cannot
        // run where the vehicle is right now (orbit stunt in the
        // atmosphere, dive-to-orbit jump already in orbit) —
        // dimmed + non-interactable until the vehicle is where
        // it applies.
        private static readonly Color ManeuverOptionUnavailableColor = new Color(0.12f, 0.14f, 0.18f, 0.35f);
        // 2026-12-01 (Jesse): STEALTH button (tap, cloak fitted
        // only) — hidden unless a cloak device is fitted (Update
        // poll). While the cloak runs the label shows the seconds
        // left; while recharging the button is dimmed and disabled.
        private Button stealthButton;
        private Text stealthLabel;
        private bool stealthButtonVisible;
        // Build #415 (Jesse): VORTEX button — Rhoda Vortex
        // fitted only; tap slows the game to 50% for 60 s.
        private Button vortexButton;
        private Text vortexLabel;
        private bool vortexButtonVisible;
        // Build #416 (Jesse): DETONATE — remote-detonates
        // the Liberator / Ion Lambda in flight; visible
        // only while one is flying.
        private Button detonateButton;
        private bool detonateButtonVisible;
        private static readonly Color StealthIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color StealthActiveColor = new Color(0.05f, 0.65f, 0.55f, 0.90f);
        private static readonly Color StealthRechargeColor = new Color(0.25f, 0.25f, 0.28f, 0.85f);
        // 2026-12-02 (Jesse): KAHDOR button (tap, Khador Drive
        // fitted only) — hidden unless a Khador Drive is fitted
        // on the current vehicle (Update poll, same pattern as
        // STEALTH / BOOST). While a jump is in progress the
        // button stays visible as the abort tap.
        private Button kahdorButton;
        private bool kahdorButtonVisible;
        // Build #416 (Jesse): KAHDOR label shows the Energy
        // Cell count ("KAHDOR / 3 CELLS", red at 0); the poll
        // only rewrites it when the count changes.
        private Text kahdorLabel;
        private int kahdorCellsShown = -1;
        // 2026-12-02 (Jesse): EQUIP button — opens the in-flight
        // 2026-12-04 (build #97, Jesse): EQUIP removed — the
        // button is gone from the HUD (not in the reference
        // image); the in-flight loadout panel itself is
        // untouched (LoadoutPanel.cs) and still opens from the
        // hangar's Equip tab.
        // 2026-12-01 (Jesse): BOOST needs a fitted booster — the
        // button + charge bar hide entirely without one (Update
        // poll), so there is never a dead BOOST button on screen.
        private bool boostButtonsVisible = true;
        private static readonly Color LookIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color LookActiveColor = new Color(0.05f, 0.65f, 0.45f, 0.90f);
        // 2026-11-29: BOOST charge bar (VehicleController meter) —
        // a thin bar under the BOOST button: fill width = charge,
        // purple while charge remains, orange while locked out and
        // recharging. The BOOST button itself greys while locked out.
        private Image boostButtonImage;
        private GameObject boostBarObj;
        private RectTransform boostBarFillRect;
        private float lastBoostCharge = -1f;
        private bool lastBoostLockedOut;
        private static readonly Color BoostButtonColor = new Color(0.45f, 0.25f, 0.75f, 0.85f);
        private static readonly Color BoostButtonLockedColor = new Color(0.25f, 0.25f, 0.28f, 0.85f);
        private static readonly Color BoostBarFillColor = new Color(0.55f, 0.35f, 0.90f, 0.95f);
        private static readonly Color BoostBarRechargeColor = new Color(0.95f, 0.55f, 0.10f, 0.95f);
        private static readonly Color FlyIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color FlyActiveColor = new Color(0.05f, 0.55f, 0.75f, 0.90f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            WorldData.OnOriginShifted += OnOriginShifted407;
            // 2026-11-30 (Jesse): AUTODOCK toggle, restored before
            // BuildUI so the button is coloured correctly on open.
            AutoDockEnabled = PlayerPrefs.GetInt(AutoDockPrefKey, 0) == 1;
            // 2026-12-01 (Jesse): Options menu — movement input
            // choice, restored the same way (default Buttons).
            CurrentMovementInput = (MovementInput)PlayerPrefs.GetInt(MovementInputPrefKey, 0);
            // 2026-12-02 (Jesse): HIDE BUTTONS toggle, restored
            // the same way (default shown); applied at the end of
            // BuildUI, once the toggle exists.
            ButtonsHidden = PlayerPrefs.GetInt(HideButtonsPrefKey, 0) == 1;
            // 2026-12-02 (Jesse): HIDE LABELS toggle, restored
            // the same way (default shown).
            DestinationLabelsHidden = PlayerPrefs.GetInt(HideLabelsPrefKey, 0) == 1;
            // 2026-12-05 (build #163, Jesse — correction of #156):
            // RADAR + SONAR toggles, restored the same way
            // (default shown).
            RadarHidden = PlayerPrefs.GetInt(RadarHiddenPrefKey, 0) == 1;
            SonarHidden = PlayerPrefs.GetInt(SonarHiddenPrefKey, 0) == 1;
            BuildUI();
            // Apply the restored choice (gyro on + stick hidden when
            // Gyroscope was saved) — after BuildUI so the joystick
            // exists for UpdateJoystickVisibility.
            ApplyMovementInput();
            // 2026-12-02 (build #49): control scheme, restored the
            // same way (default Groundfire). Applied with
            // applySteering false: the layout + fire behaviour
            // follow the saved scheme, but the steering input stays
            // the saved MovementInput — a player who picked a gyro
            // scheme and then tapped BUTTONS keeps that override
            // across restarts; picking a scheme in the menu is what
            // re-sets the steering.
            int savedScheme = PlayerPrefs.GetInt(ControlSchemePrefKey, 0);
            CurrentControlScheme = (savedScheme >= 0 && savedScheme <= (int)ControlScheme.CrashDrive2)
                ? (ControlScheme)savedScheme
                : ControlScheme.Groundfire;
            ApplyControlScheme(false);
            SetVisible(false);
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            kahdorFromPos.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


        private void Start()
        {
            // Auto-show on touch devices if GameManager has not called
            // SetVisible yet (GameManager is the owner per §10).
            // New Input System detection (§0): Touchscreen.current, never
            // the legacy Input.touchSupported.
            // Pre-flight fix (P1-6): do not show over the main menu.
            // MainMenuUI hides us on Show and re-shows on Hide, but
            // script Start order is undefined — without this gate we
            // re-appeared over the menu on Android.
            if (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
            {
                return;
            }
            if (Application.platform == RuntimePlatform.Android || Touchscreen.current != null)
            {
                SetVisible(true);
            }
        }

        // v5: polls the player vehicle's IsFlying and recolors the FLY
        // button when it changes (the toggle itself is in
        // VehicleController, via InputProvider.FlyPressed).
        // 2026-11-29: also polls ChaseCamera.FreeLookEnabled and
        // recolors the LOOK button with it, and polls the boost meter
        // for the charge bar under the BOOST button.
        // 2026-11-30: also polls TargetLockSystem and recolors the
        // LOCK button while an NPC is locked and the AUTO button
        // while the autopilot is engaged.
        private void Update()
        {
            // 2026-12-01 (Jesse): AUTODOCK off-on-leave — the 10 s
            // restore is checked before the visibility early return,
            // so it can never stall while the controls are hidden
            // (garage / pause / photo mode). Fires on real elapsed
            // time; the restore is the same setter the manual tap
            // uses, so the button recolors and toasts exactly as if
            // the player had tapped it back on. After the window
            // the toggle is simply on again — normal zone rules
            // apply from there (driving back into a zone docks;
            // a zone whose autoDockedThisEntry is still set from
            // the visit just left does not re-open while the
            // vehicle still stands in it).
            if (autoDockRestorePending
                && Time.realtimeSinceStartup >= autoDockRestoreAt)
            {
                autoDockRestorePending = false;
                SetAutoDockEnabled(true, true);
            }
            // 2026-12-02 (Jesse, build #50): gyroscope calibration
            // retry — this runs BEFORE the IsVisible early return
            // below on purpose. It is a sensor read, not UI: the
            // player may enable gyro mode from the Options menu
            // while the controls are hidden (main menu / pause),
            // and the calibration must land there, while the menu
            // is still open, instead of waiting for the first
            // gameplay frame. Retries until the first sensor
            // reading arrives (right after enabling, the sensor may
            // still report zero for a frame or two).
            if (CurrentMovementInput == MovementInput.Gyroscope && SystemInfo.supportsGyroscope)
            {
                if (!gyroCalibrated)
                {
                    CalibrateGyroNow();
                }
            }
            // 2026-12-02 (Jesse): the poll below is the only thing
            // that shows the conditional buttons — if IsVisible
            // ever drifts from the canvas (field says hidden while
            // the canvas is showing), the early return would hide
            // every poll-driven button with no way back. Re-sync
            // from the canvas itself before gating.
            if (canvasObj != null && canvasObj.activeSelf != IsVisible)
            {
                IsVisible = canvasObj.activeSelf;
            }
            if (!IsVisible)
            {
                return;
            }
            UpdateSchemeStyleStates(); // v581 disabled dimming
            // 2026-12-02 (Jesse): HIDE BUTTONS reconciliation —
            // the flag is the single source of truth. If any
            // hideable button's real state disagrees with it (a
            // missed transition, a stale flag, a rebuild), fix it
            // now instead of waiting for the next tap: a tap must
            // never be the only thing that can unstick the buttons.
            // Nothing else writes these objects' active state, so
            // this cannot fight any other visibility logic.
            if (hideableButtons != null)
            {
                for (int i = 0; i < hideableButtons.Count; i++)
                {
                    GameObject go = hideableButtons[i];
                    if (go != null && go.activeSelf == ButtonsHidden)
                    {
                        go.SetActive(!ButtonsHidden);
                    }
                }
            }
            if (flyButton != null)
            {
                UpdateFlyButton();
            }
            // 2026-12-07 (build #239, Jesse): SEC TOGGLE — hide
            // when no secondary is fitted (and in GoF3, same as
            // FIRE / SEC FIRE) and keep its label on the current
            // default secondary. Same cached poll pattern as FLY /
            // LOOK above; the label itself is re-read only when
            // the default or the loadout Version changes.
            if (secToggleButtonObj != null)
            {
                UpdateSecToggleButton();
            }
            // 2026-12-08 (build #262, Jesse): WINGMEN — hide when
            // the player owns 0 wingmen (same cached poll pattern
            // as SEC TOGGLE above) and close the command popup
            // with it, so it can never sit open with no squad.
            if (wingmanButtonObj != null)
            {
                UpdateWingmanButton();
            }
            // 2026-12-08 (build #269 — Pirate bribe PAY/REFUSE
            // buttons): show PAY + REFUSE only while the Pirate
            // bribe offer is pending; hide on timeout / after
            // either press (the spawner clears the pending flag).
            // Same cached poll pattern as FLY / SEC TOGGLE.
            UpdatePirateBribeButtons();
            UpdateFishButton();
            if (lookButton != null)
            {
                if (cachedCamera == null)
                {
                    cachedCamera = FindFirstObjectByType<ChaseCamera>();
                }
                bool freeLook = cachedCamera != null && cachedCamera.FreeLookEnabled;
                if (freeLook != lookButtonActive)
                {
                    UpdateLookButton(freeLook);
                }
            }
            // 2026-12-05 (build #138 — Jesse: 360 buttons): recolor
            // 360 H / 360 V from the camera state (same pattern as
            // LOOK above) — so a pan that ends on its own, or is
            // cancelled by target loss, un-highlights the button
            // without a tap.
            if (pan360HButton != null || pan360VButton != null)
            {
                if (cachedCamera == null)
                {
                    cachedCamera = FindFirstObjectByType<ChaseCamera>();
                }
                UpdatePan360Buttons();
            }
            if (lockButton != null)
            {
                bool locked = TargetLockSystem.Instance != null
                    && TargetLockSystem.Instance.HasAnyLock;
                if (locked != lockButtonActive)
                {
                    UpdateLockButton(locked);
                }
            }
            if (autoButton != null)
            {
                GameManager gmAuto = GameManager.Instance;
                bool autoActive = gmAuto != null
                    && gmAuto.PlayerVehicle != null
                    && gmAuto.PlayerVehicle.StrategicAutopilotActive;
                if (autoActive != autoButtonActive)
                {
                    UpdateAutoButton(autoActive);
                }
            }
            if (autoDockButton != null)
            {
                bool dockActive = TargetLockSystem.Instance != null
                    && TargetLockSystem.Instance.HasStationLock;
                if (dockActive != autoDockButtonActive)
                {
                    UpdateAutoDockButton(dockActive);
                }
            }
            if (driveButton != null)
            {
                // Build #373 (Jesse): DRIVE — run the
                // land/surface-then-manual sequence while pending;
                // the button is lit only while that sequence runs.
                // Manual drive itself needs no latch: once landed,
                // the player simply drives (no trip to track).
                if (drivePending)
                {
                    UpdateDrivePending();
                }
                if (drivePending != driveButtonActive)
                {
                    UpdateDriveButton(drivePending);
                }
            }
            // 2026-12-01 (Jesse): AUTO FIRE auto-off — the latch
            // must never survive a state where firing is suppressed
            // or the ship has changed: garage open (the garage does
            // NOT hide these controls, so SetVisible can't catch
            // it), vehicle destroyed, or vehicle switched (buying
            // / respawn builds a new PlayerVehicle instance).
            // The vehicle reference is tracked every frame whether
            // the latch is on or off — otherwise the first poll
            // after switching it on would see a stale reference
            // and kill it at once. SetVisible(false) clears the
            // latch too, so the pause / main-menu / photo-mode
            // hides are covered as well.
            if (autoFireButton != null)
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                bool vehicleChanged = vehicle != lastAutoFireVehicle;
                lastAutoFireVehicle = vehicle;
                // 2026-12-02 (build #49): GoF3 forces auto-fire on
                // (it is the scheme, not a latch) — the auto-off
                // below is skipped there, and a latch cleared by a
                // vehicle switch / SetVisible is re-lit here. The
                // garage gate still applies to the re-light (the
                // hangar suppresses fire while docked anyway).
                if (schemeForceAutoFire)
                {
                    if (!autoFireOn && vehicle != null && !GarageUI.GarageOpen)
                    {
                        SetAutoFire(true);
                    }
                }
                else if (autoFireOn && (vehicleChanged || vehicle == null || GarageUI.GarageOpen))
                {
                    ClearAutoFireSilent();
                }
                // 2026-12-02 (build #49): AUTO FIRE is scheme-gated
                // — hidden in the GoF3 preset (no fire button there;
                // auto-fire is the scheme). NOT in hideableButtons
                // (same convention as ROLL / DIVE): the poll gates
                // it with !ButtonsHidden so the hide can never fight
                // the flag.
                bool showAutoFire = CurrentControlScheme != ControlScheme.GalaxyOnFire3 && !ButtonsHidden;
                if (showAutoFire != autoFireButtonVisible
                    || autoFireButton.gameObject.activeSelf != showAutoFire)
                {
                    autoFireButtonVisible = showAutoFire;
                    autoFireButton.gameObject.SetActive(showAutoFire);
                }
            }
            // Build #417 (Jesse): REAR / FRONT — every scheme
            // now (was GoF2-only HighRear jump), poll-gated with
            // !ButtonsHidden and hidden in the hangar, same
            // convention as VORTEX / DETONATE (not in
            // hideableButtons, so the hide loop can never fight
            // it). Label + colour follow the camera state, so a
            // CAM / LOOK / pan tap that clears the rear view
            // flips the button back to REAR without a tap.
            if (rearButton != null)
            {
                bool showRear = !ButtonsHidden && !GarageUI.GarageOpen;
                if (showRear != rearButtonVisible
                    || rearButton.gameObject.activeSelf != showRear)
                {
                    rearButtonVisible = showRear;
                    rearButton.gameObject.SetActive(showRear);
                }
                if (cachedCamera == null)
                {
                    cachedCamera = FindFirstObjectByType<ChaseCamera>();
                }
                bool rearOn = cachedCamera != null
                    && cachedCamera.RearViewEnabled;
                if (rearOn != rearButtonActive)
                {
                    UpdateRearButton(rearOn);
                }
            }
            // 2026-12-01 (Jesse): TURRET — the button must stay
            // truthful even when the flag flips elsewhere (the
            // editor T key in InputProvider). No auto-off: the
            // hangar gate suppresses fire while docked and the
            // choice is a session preference, like AUTODOCK.
            if (turretButton != null)
            {
                bool turretOn = VehicleTurretSystem.TurretEnabled;
                if (turretOn != turretButtonOn)
                {
                    UpdateTurretButton(turretOn);
                }
            }
            // 2026-12-01 (Jesse): MANUAL AIM auto-off — engaging
            // the autopilot (AUTO / DEST / DOCK) turns manual aim
            // off, and so do garage open, vehicle destroyed and
            // vehicle switched (same gates as AUTO FIRE). Silent —
            // the player didn't tap anything.
            if (manualAimButton != null)
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                bool vehicleChanged = vehicle != lastManualAimVehicle;
                lastManualAimVehicle = vehicle;
                if (manualAimOn && (vehicleChanged || vehicle == null || GarageUI.GarageOpen
                    || vehicle.IsAutopilotActive))
                {
                    ClearManualAimSilent();
                }
            }
            // 2026-12-01 (Jesse): gyroscope steering — the stick
            // hides while tilt steering is active (same poll pattern
            // as DIVE / ASCEND). The calibration retry lives at the
            // top of Update now (before the IsVisible gate), so it
            // can land while the Options menu is open.
            UpdateJoystickVisibility();
            // 2026-12-02 (build #49): GoF3's second stick — same
            // poll call as the main stick, same rule (scheme only,
            // never HIDE BUTTONS).
            UpdateRightStickVisibility();
            // 2026-11-30: DIVE / ASCEND are dive-only — show them
            // while the player vehicle is diving, hide them
            // otherwise (same poll pattern as the FLY recolor). A
            // hold left stuck by hiding mid-press is cleared here
            // (and in SetVisible), so a later dive never starts
            // descending on its own.
            if (diveButtonObj != null && ascendButtonObj != null)
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                // 2026-12-02 (Jesse): HIDE BUTTONS gates them too —
                // the poll, not a forced SetActive, so hiding can
                // never fight this block's change-detection flag.
                // 2026-12-05 (build #146 — Void homeworld): no
                // diving in the Void — the DIVE / ASCEND pair never
                // shows there (they share this dive-only poll; the
                // dive entry itself is gated in VehicleController,
                // so this is the visible half of the same rule).
                // 2026-12-06 (build #186 — Martian Prime): no
                // diving on Mars either — same rule, same reason.
                // Visibility only — no layout moves, so no button
                // can cover another.
                bool diving = vehicle != null && vehicle.IsDiving && !ButtonsHidden
                    && GameManager.CurrentWorld != WorldId.Void
                    && GameManager.CurrentWorld != WorldId.Mars;
                if (diving != diveButtonsVisible
                    || diveButtonObj.activeSelf != diving
                    || ascendButtonObj.activeSelf != diving)
                {
                    diveButtonsVisible = diving;
                    diveButtonObj.SetActive(diving);
                    ascendButtonObj.SetActive(diving);
                    if (!diving)
                    {
                        DiveHeld = false;
                        AscendHeld = false;
                    }
                }
            }
            // 2026-12-18 (build #414 — Jesse): SHOW/HIDE SONAR is
            // underwater-only — the scope it toggles is dive-only
            // (HUD.IsSonarVisible), so the button follows the same
            // gate (diving, not in space) and hides on land, in
            // the sky and in space. Same poll pattern as DIVE /
            // ASCEND above: NOT in hideableButtons, the poll gates
            // it with !ButtonsHidden so HIDE BUTTONS can never
            // fight the change-detection flag. The persisted
            // SonarHidden state is untouched — dive again and the
            // button (and scope) return as the player left them.
            if (sonarButton != null)
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                bool showSonar = vehicle != null && vehicle.IsDiving
                    && !JumpGateSystem.IsInSpace && !ButtonsHidden;
                if (showSonar != sonarButtonVisible
                    || sonarButton.gameObject.activeSelf != showSonar)
                {
                    sonarButtonVisible = showSonar;
                    sonarButton.gameObject.SetActive(showSonar);
                }
            }
            // 2026-12-11 (build #337 — Jesse): flight pair —
            // flight-only, same poll pattern as DIVE / ASCEND above
            // (the pair is NOT in hideableButtons; the poll gates it
            // with !ButtonsHidden so hiding can never fight the
            // change-detection flag, and a hold left stuck by hiding
            // mid-press or landing is cleared here and in
            // SetVisible / SetButtonsHidden). Shows while flying in
            // the sky or space — IsFlying covers both (space flight
            // counts as flying) — and never while diving, driving,
            // or underground in the mine (the buttons are for sky /
            // space flight; VehicleController gates the input the
            // same way). Build #342: the labels follow the
            // environment — PITCH UP / PITCH DOWN in the sky, ALT
            // UP / ALT DOWN in space — switched here from the same
            // JumpGateSystem.IsInSpace flag VehicleController
            // routes the holds by, before the pair is shown, so a
            // visible label always matches the function. No
            // re-fit on switch: the widest lines ("PITCH" 48.0 px,
            // "DOWN" 50.7 px at 16 pt) both sit inside the 73.9 px
            // round fill of the unchanged 84x80 buttons.
            if (altitudeUpButtonObj != null && altitudeDownButtonObj != null)
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                bool inSpace = JumpGateSystem.IsInSpace;
                string upLabel = inSpace ? "ALT\nUP" : "PITCH\nUP";
                string downLabel = inSpace ? "ALT\nDOWN" : "PITCH\nDOWN";
                if (inSpace != altitudeButtonsInSpace
                    || (altitudeUpLabel != null && altitudeUpLabel.text != upLabel)
                    || (altitudeDownLabel != null && altitudeDownLabel.text != downLabel))
                {
                    altitudeButtonsInSpace = inSpace;
                    if (altitudeUpLabel != null)
                    {
                        altitudeUpLabel.text = upLabel;
                    }
                    if (altitudeDownLabel != null)
                    {
                        altitudeDownLabel.text = downLabel;
                    }
                }
                bool flying = vehicle != null && vehicle.IsFlying && !vehicle.IsDiving
                    && !MineGateway.IsUnderground && !ButtonsHidden;
                if (flying != altitudeButtonsVisible
                    || altitudeUpButtonObj.activeSelf != flying
                    || altitudeDownButtonObj.activeSelf != flying)
                {
                    altitudeButtonsVisible = flying;
                    altitudeUpButtonObj.SetActive(flying);
                    altitudeDownButtonObj.SetActive(flying);
                    if (!flying)
                    {
                        AltitudeUpHeld = false;
                        AltitudeDownHeld = false;
                    }
                }
            }
            // 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
            // radials): the four radial mains + radial management
            // (see UpdateManeuverButtons — fly-only air mains,
            // drive-only ground mains, bright + disabled while a
            // maneuver runs, radial forced closed on mode change).
            UpdateManeuverButtons();
            // 2026-12-01 (Jesse): STEALTH is cloak-only — show it
            // only when a cloak device is fitted, never a dead
            // button. While the cloak runs the label counts the
            // seconds down; while recharging the button is dimmed
            // and disabled (a tap then does nothing — the controller
            // gates on the recharge too).
            if (stealthButton != null)
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                float dummyDuration;
                float dummyRecharge;
                // 2026-12-02 (Jesse): HIDE BUTTONS gates it too (see
                // the DIVE / ASCEND block above for why the poll does
                // this instead of a forced SetActive).
                bool fitted = EquipmentEffects.CloakForCurrentVehicle(out dummyDuration, out dummyRecharge) && !ButtonsHidden;
                if (fitted != stealthButtonVisible
                    || stealthButton.gameObject.activeSelf != fitted)
                {
                    stealthButtonVisible = fitted;
                    stealthButton.gameObject.SetActive(fitted);
                }
                if (fitted && vehicle != null)
                {
                    if (vehicle.IsCloaked)
                    {
                        stealthButton.interactable = true;
                        Color color = StealthActiveColor;
                        Image image = stealthButton.GetComponent<Image>();
                        if (image != null)
                        {
                            image.color = color;
                        }
                        ColorBlock colors = stealthButton.colors;
                        colors.normalColor = color;
                        stealthButton.colors = colors;
                        if (stealthLabel != null)
                        {
                            stealthLabel.text = "STEALTH\n" + Mathf.CeilToInt(vehicle.CloakTimeRemaining) + "s";
                        }
                    }
                    else if (vehicle.CloakRechargeRemaining > 0f)
                    {
                        stealthButton.interactable = false;
                        Color color = StealthRechargeColor;
                        Image image = stealthButton.GetComponent<Image>();
                        if (image != null)
                        {
                            image.color = color;
                        }
                        ColorBlock colors = stealthButton.colors;
                        colors.normalColor = color;
                        stealthButton.colors = colors;
                        if (stealthLabel != null)
                        {
                            stealthLabel.text = "RECHARGE\n" + Mathf.CeilToInt(vehicle.CloakRechargeRemaining) + "s";
                        }
                    }
                    else
                    {
                        stealthButton.interactable = true;
                        Color color = StealthIdleColor;
                        Image image = stealthButton.GetComponent<Image>();
                        if (image != null)
                        {
                            image.color = color;
                        }
                        ColorBlock colors = stealthButton.colors;
                        colors.normalColor = color;
                        stealthButton.colors = colors;
                        if (stealthLabel != null)
                        {
                            stealthLabel.text = "STEALTH";
                        }
                    }
                }
            }
            // Build #415 (Jesse): VORTEX — Rhoda Vortex fitted
            // only, same poll pattern as STEALTH. Label counts
            // the slow down, then the recharge.
            if (vortexButton != null)
            {
                bool showVortex = EquipmentEffects
                    .HasFittedCategory(
                        EquipmentCategory.TimeExtender)
                    && !ButtonsHidden && !GarageUI.GarageOpen;
                if (showVortex != vortexButtonVisible
                    || vortexButton.gameObject.activeSelf
                        != showVortex)
                {
                    vortexButtonVisible = showVortex;
                    vortexButton.gameObject.SetActive(showVortex);
                }
                if (showVortex && vortexLabel != null)
                {
                    if (EquipmentSystems.RhodaActive)
                    {
                        vortexButton.interactable = false;
                        vortexLabel.text = "VORTEX\n"
                            + Mathf.CeilToInt(
                                EquipmentSystems.RhodaRemaining)
                            + "s";
                    }
                    else if (EquipmentSystems
                            .RhodaRechargeRemaining > 0f)
                    {
                        vortexButton.interactable = false;
                        vortexLabel.text = "VORTEX\n"
                            + Mathf.CeilToInt(EquipmentSystems
                                .RhodaRechargeRemaining) + "s";
                    }
                    else
                    {
                        vortexButton.interactable = true;
                        vortexLabel.text = "VORTEX";
                    }
                }
            }
            // Build #416 (Jesse): DETONATE — visible only
            // while a Liberator / Ion Lambda is in flight.
            if (detonateButton != null)
            {
                bool showDetonate = Missile.RemoteDetonateAvailable
                    && !ButtonsHidden && !GarageUI.GarageOpen;
                if (showDetonate != detonateButtonVisible
                    || detonateButton.gameObject.activeSelf
                        != showDetonate)
                {
                    detonateButtonVisible = showDetonate;
                    detonateButton.gameObject.SetActive(showDetonate);
                }
            }
            // 2026-12-01 (Jesse): BOOST needs a fitted booster —
            // without one the BOOST button + charge bar hide
            // entirely (never a dead button). The poll picks up
            // garage fit / remove on close; the controller gates
            // IsBoosting the same way, so a hidden button and a
            // dead boost can never disagree. Build #29: in the
            // stunt area BOOST is CD2's — on every car, no booster
            // needed — so the button shows there regardless.
            if (boostButtonImage != null && boostBarObj != null)
            {
                // 2026-12-02 (Jesse): HIDE BUTTONS gates them too —
                // the button and its charge bar hide as a pair, the
                // same as the no-booster case (see the DIVE / ASCEND
                // block above for why the poll does this instead of
                // a forced SetActive).
                bool hasBooster = (EquipmentEffects.HasFittedBooster()
                    || StuntArea.PlayerInStuntArea()) && !ButtonsHidden;
                if (hasBooster != boostButtonsVisible
                    || boostButtonImage.gameObject.activeSelf != hasBooster
                    || boostBarObj.activeSelf != hasBooster)
                {
                    boostButtonsVisible = hasBooster;
                    boostButtonImage.gameObject.SetActive(hasBooster);
                    boostBarObj.SetActive(hasBooster);
                }
            }
            // 2026-12-02 (Jesse): KAHDOR — visible only while a
            // Khador Drive is fitted on the current vehicle (same
            // poll pattern as STEALTH / BOOST: the poll picks up
            // garage fit / remove on close). While a jump is in
            // progress the button stays visible as the abort tap —
            // the drive is still fitted, so the condition holds
            // anyway. Hidden with HIDE BUTTONS like the rest.
            if (kahdorButton != null)
            {
                // Build #510 (Jesse): fitted in ANY set =
                // visible in EVERY mode (space/sky/ground/
                // ocean/underwater); only HIDE BUTTONS hides it.
                bool showKahdor = EquipmentEffects.HasFittedKhadorDrive() && !ButtonsHidden;
                if (showKahdor != kahdorButtonVisible
                    || kahdorButton.gameObject.activeSelf != showKahdor)
                {
                    kahdorButtonVisible = showKahdor;
                    kahdorButton.gameObject.SetActive(showKahdor);
                }
                // Build #416 (Jesse): Energy Cell count on the
                // button, red at zero so the refusal is visible
                // before the tap.
                if (showKahdor && kahdorLabel != null)
                {
                    int cells = KahdorJump.EnergyCellCount();
                    if (cells != kahdorCellsShown)
                    {
                        kahdorCellsShown = cells;
                        kahdorLabel.text = "KAHDOR\n" + cells
                            + (cells == 1 ? " CELL" : " CELLS");
                        kahdorLabel.color = cells > 0
                            ? Color.white
                            : new Color(1f, 0.45f, 0.40f, 1f);
                        // Large counts shrink to stay inside
                        // the 84 px round button.
                        kahdorLabel.fontSize = cells < 10 ? 14
                            : cells < 1000 ? 12 : 10;
                    }
                }
            }
            // 2026-12-04 (build #97, Jesse): EQUIP removed (see
            // the field note above) — no poll block any more.
            // 2026-12-02 (Jesse): MAP — always available in
            // gameplay (the galaxy map works flying, driving,
            // diving, in space and in the mine — travel is refused
            // underground with a toast, not by hiding the button),
            // hidden with HIDE BUTTONS and while the hangar is
            // open. Same self-heal pattern as EQUIP above. The map
            // itself closes with the hangar (SetVisible(false)
            // closes it, like the DEST / KAHDOR pickers), so a MAP
            // tap can never strand it over the garage.
            if (mapButton != null)
            {
                bool showMap = !ButtonsHidden && !GarageUI.GarageOpen;
                if (showMap != mapButtonVisible
                    || mapButton.gameObject.activeSelf != showMap)
                {
                    mapButtonVisible = showMap;
                    mapButton.gameObject.SetActive(showMap);
                }
            }
            // 2026-12-02 (Jesse): WORLD MAP button — same poll
            // gating as the galaxy map button (NOT in
            // hideableButtons): HIDE BUTTONS hides it, the hangar
            // hides it, and the poll can never fight the hide.
            if (worldMapButton != null)
            {
                bool showWorldMap = !ButtonsHidden && !GarageUI.GarageOpen;
                if (showWorldMap != worldMapButtonVisible
                    || worldMapButton.gameObject.activeSelf != showWorldMap)
                {
                    worldMapButtonVisible = showWorldMap;
                    worldMapButton.gameObject.SetActive(showWorldMap);
                }
            }
            // 2026-11-30 (Jesse): SELF-DESTRUCT dialog — if the ship
            // is destroyed by something else while the dialog is open
            // (an NPC finishes the player off mid-decision), the
            // dialog is stale: the death path is already running, so
            // close it quietly instead of letting the second YES fire
            // on the fresh vehicle after respawn.
            if (selfDestructDialogObj != null && selfDestructDialogObj.activeSelf)
            {
                GameManager dialogManager = GameManager.Instance;
                VehicleController dialogVehicle = dialogManager != null ? dialogManager.PlayerVehicle : null;
                if (dialogVehicle == null || dialogVehicle.Health <= 0f)
                {
                    CloseSelfDestructDialog();
                }
            }
            if (boostBarObj != null)
            {
                UpdateBoostBar();
            }
            // 2026-11-30: speed slider — the knob follows the current
            // mode's fraction, so switching modes (fly ↔ dive ↔ ground)
            // moves it to that mode's remembered setting instead of
            // leaving the old mode's position on screen.
            if (speedSliderTrackRect != null)
            {
                // Build #426 (Jesse): the blue speed bar must
                // never stay missing — re-assert visibility every
                // poll, whatever hid it. 2026-12-25 (Jesse): the
                // one exception is HIDE BUTTONS, which hides the
                // bar too; while hidden, keep it (and its % label)
                // off instead of re-asserting it back on.
                if (ButtonsHidden)
                {
                    if (speedSliderTrackRect.gameObject.activeSelf)
                    {
                        speedSliderTrackRect.gameObject.SetActive(false);
                    }
                    if (speedSliderLabel != null
                        && speedSliderLabel.gameObject.activeSelf)
                    {
                        speedSliderLabel.gameObject.SetActive(false);
                    }
                }
                else
                {
                    if (!speedSliderTrackRect.gameObject.activeSelf)
                    {
                        speedSliderTrackRect.gameObject.SetActive(true);
                    }
                    if (speedSliderLabel != null
                        && !speedSliderLabel.gameObject.activeSelf)
                    {
                        speedSliderLabel.gameObject.SetActive(true);
                    }
                }
                float fraction = SpeedSliderFraction;
                if (Mathf.Abs(fraction - lastSpeedSliderFraction) > 0.001f)
                {
                    ApplySpeedSliderVisuals(fraction);
                }
            }
            // 2026-12-01 (Jesse): swipe to dodge — polled last, after
            // the visibility early return above, so it can never fire
            // from a menu, the pause screen, photo mode, or while the
            // controls are hidden. The garage does NOT hide these
            // controls, so the garage / dialogue / destroyed gates
            // live in VehicleController.TryStartDodge instead.
            UpdateSwipeToDodge();
            UpdateManualAimDrag();
        }

        /// <summary>
        /// 2026-12-01 (Jesse): swipe to dodge — a fast horizontal
        /// flick anywhere on empty screen sidesteps the vehicle left
        /// or right (VehicleController.TryStartDodge). Read straight
        /// from Touchscreen.current, the same source ChaseCamera's
        /// free-look uses — no UI element is involved, so the gesture
        /// works while the player is holding FIRE or steering with
        /// the other hand (each touch is tracked by its own id).
        /// Separation from the other gestures, in order:
        /// - LOOK (free-look) on: the camera owns every touch — a
        ///   drag orbits, a pinch zooms — so the dodge is skipped
        ///   entirely while it is on (a flick there is an orbit, not
        ///   a dodge; LOOK off to dodge). The candidate is cleared
        ///   so a touch that started before LOOK turned on cannot
        ///   fire afterwards.
        /// - Buttons: a touch that began on a tap Button, a hold
        ///   button or the speed slider is never a candidate (same
        ///   three-component rule as ChaseCamera.TouchBeganOnButton,
        ///   plus the joystick ring rect — steering drags must never
        ///   dodge). The joystick check is skipped while the stick is
        ///   hidden (gyro mode), so a bottom-left flick dodges there.
        /// - Pinch: a flick is single-finger by construction — only
        ///   the candidate touch is tracked, and a second finger
        ///   (pinch) is a different touch id that is simply ignored.
        /// - Tap vs flick: the candidate must travel at least
        ///   SwipeMinDistancePx horizontally within
        ///   SwipeMaxDurationS of its start, with horizontal beating
        ///   vertical by SwipeHorizontalDominance — a tap lifts
        ///   before the distance, a slow drag runs out the clock, a
        ///   mostly-vertical drag fails dominance. One dodge per
        ///   touch (the candidate is consumed on fire); the 1.5 s
        ///   cooldown in the controller stops spam.
        /// </summary>
        private void UpdateSwipeToDodge()
        {
            if (IsFreeLookOn())
            {
                swipeTouchId = -1;
                return;
            }
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                return;
            }
            foreach (TouchControl touch in touchscreen.touches)
            {
                int id = touch.touchId.ReadValue();
                TouchPhase phase = touch.phase.ReadValue();
                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    if (id == swipeTouchId)
                    {
                        swipeTouchId = -1;
                    }
                    continue;
                }
                if (phase == TouchPhase.Began)
                {
                    if (swipeTouchId >= 0)
                    {
                        continue;
                    }
                    Vector2 startPos = touch.position.ReadValue();
                    if (TouchBeganOnControl(startPos))
                    {
                        continue;
                    }
                    swipeTouchId = id;
                    swipeStartPos = startPos;
                    swipeStartTime = Time.realtimeSinceStartup;
                    continue;
                }
                if (id != swipeTouchId || phase != TouchPhase.Moved)
                {
                    continue;
                }
                Vector2 delta = touch.position.ReadValue() - swipeStartPos;
                float elapsed = Time.realtimeSinceStartup - swipeStartTime;
                // Too slow to be a flick: a slow drag is never a
                // dodge, however far it travels.
                if (elapsed > SwipeMaxDurationS)
                {
                    swipeTouchId = -1;
                    continue;
                }
                if (Mathf.Abs(delta.x) < SwipeMinDistancePx)
                {
                    continue;
                }
                // Mostly vertical: a look-around / scroll-style drag,
                // not a dodge — kill the candidate so it cannot fire
                // later in the same touch.
                if (Mathf.Abs(delta.x) < SwipeHorizontalDominance * Mathf.Abs(delta.y))
                {
                    swipeTouchId = -1;
                    continue;
                }
                // 2026-12-01 (Jesse): a flick that dodges must
                // never also move the crosshair — if this touch
                // was dragging the aim, put the crosshair back
                // where the touch began and release the drag.
                if (id == aimTouchId)
                {
                    manualAimViewport = aimStartViewport;
                    aimTouchId = -1;
                }
                // Fire once per touch.
                swipeTouchId = -1;
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                if (vehicle != null)
                {
                    vehicle.TryStartDodge(Mathf.Sign(delta.x));
                }
            }
        }

        // 2026-12-01 (Jesse): MANUAL AIM tap — toggles drag-to-aim
        // primary fire. While on, a drag anywhere on empty screen
        // moves the crosshair (UpdateManualAimDrag) and the
        // primaries fire toward it; while off, today's lock /
        // straight-ahead aim returns. Session toggle, not persisted.
        internal void OnManualAimTapped()
        {
            SetManualAim(!manualAimOn);
            AudioManager.PlayClick();
        }

        private void SetManualAim(bool on)
        {
            if (manualAimOn == on)
            {
                return;
            }
            manualAimOn = on;
            UpdateManualAimButton(on);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(on
                    ? "Manual aim on — drag to move the crosshair"
                    : "Manual aim off", 2f);
            }
        }

        /// <summary>2026-12-01 (Jesse): silent manual-aim clear for
        /// the automatic off-conditions (autopilot engaged, garage
        /// open, vehicle destroyed / switched, controls hidden) —
        /// no toast, the player didn't tap anything. Safe to call
        /// when the button is null or the latch is already off.</summary>
        private void ClearManualAimSilent()
        {
            if (!manualAimOn)
            {
                return;
            }
            manualAimOn = false;
            aimTouchId = -1;
            UpdateManualAimButton(false);
        }

        private void UpdateManualAimButton(bool on)
        {
            if (manualAimButton == null)
            {
                return;
            }
            Color color = on ? ManualAimActiveColor : ManualAimIdleColor;
            Image image = manualAimButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = manualAimButton.colors;
            colors.normalColor = color;
            manualAimButton.colors = colors;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): manual aim drag — while the TARGET
        /// toggle is on, one finger dragging anywhere on empty
        /// screen moves the crosshair (and the primaries' aim
        /// point) freely; the crosshair follows the finger. Read
        /// straight from Touchscreen.current, the same source the
        /// swipe-to-dodge and free-look use — no UI element is
        /// involved, so the drag works while the player is holding
        /// FIRE or steering with the other hand (each touch is
        /// tracked by its own id). The drag only moves the
        /// crosshair; firing itself is unchanged (FIRE / AUTO FIRE
        /// still decide WHEN the guns shoot).
        /// Separation from the other gestures, in order:
        /// - LOOK (free-look) on: the camera owns every touch, so
        ///   the drag is skipped entirely while it is on (same as
        ///   the dodge). The candidate is cleared so a touch that
        ///   started before LOOK turned on cannot move the
        ///   crosshair afterwards.
        /// - Buttons / stick / slider: a touch that began on a
        ///   control is never a candidate (TouchBeganOnControl —
        ///   the same rule the dodge uses), so a stick drag, a
        ///   button tap or a slider drag never moves the crosshair.
        /// - Pinch: only the claimed touch is tracked; a second
        ///   finger is a different touch id and is ignored.
        /// - Dodge: a fast horizontal flick dodges instead — when
        ///   the dodge fires for this touch (UpdateSwipeToDodge,
        ///   which runs first each frame), the crosshair is put
        ///   back where the touch began and the drag is released,
        ///   so a dodge never also moves the crosshair.
        /// - Autopilot: starting an aim drag while the autopilot
        ///   is on disengages it exactly like any other fresh
        ///   input (same "Autopilot off" toast as the dodge);
        ///   engaging the autopilot turns manual aim off instead
        ///   (Update poll), so the two never fight.
        /// The crosshair is clamped 6% inside every screen edge so
        /// the "+" stays fully visible; the aim ray itself needs no
        /// hit — VehicleWeapon fires along the ray through the
        /// crosshair, and its never-shoot-backward clamp still
        /// applies when the camera looks behind the vehicle.
        /// </summary>
        private void UpdateManualAimDrag()
        {
            if (IsFreeLookOn())
            {
                aimTouchId = -1;
                return;
            }
            if (!manualAimOn)
            {
                aimTouchId = -1;
                return;
            }
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                return;
            }
            foreach (TouchControl touch in touchscreen.touches)
            {
                int id = touch.touchId.ReadValue();
                TouchPhase phase = touch.phase.ReadValue();
                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    if (id == aimTouchId)
                    {
                        aimTouchId = -1;
                    }
                    continue;
                }
                if (phase == TouchPhase.Began)
                {
                    if (aimTouchId >= 0)
                    {
                        continue;
                    }
                    Vector2 startPos = touch.position.ReadValue();
                    if (TouchBeganOnControl(startPos))
                    {
                        continue;
                    }
                    aimTouchId = id;
                    aimStartViewport = manualAimViewport;
                    // An aim drag is a player takeover — it
                    // disengages the autopilot like any other
                    // fresh input (same toast as the dodge).
                    GameManager gameManager = GameManager.Instance;
                    VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
                    if (vehicle != null && vehicle.IsAutopilotActive)
                    {
                        vehicle.DisengageAutopilot();
                        if (HUD.IsCreated)
                        {
                            HUD.Instance.ShowMessage("Autopilot off", 1.5f);
                        }
                    }
                    continue;
                }
                if (id != aimTouchId || phase != TouchPhase.Moved)
                {
                    continue;
                }
                Vector2 pos = touch.position.ReadValue();
                float x = Mathf.Clamp(pos.x / Screen.width, ManualAimViewportMin.x, ManualAimViewportMax.x);
                float y = Mathf.Clamp(pos.y / Screen.height, ManualAimViewportMin.y, ManualAimViewportMax.y);
                manualAimViewport = new Vector2(x, y);
            }
        }

        /// <summary>
        /// True when a touch began on a control that owns its own
        /// behaviour, so it must never become a dodge candidate.
        /// Same rule as ChaseCamera.TouchBeganOnButton (tap Button,
        /// hold button, speed slider — the DEST picker blocker is a
        /// Button, so a swipe over the picker is refused too), plus
        /// the joystick ring: steering drags begin there, and the
        /// ring's JoystickHandler is not a Button, so the raycast
        /// alone would miss it. The knob is a child inside the ring
        /// rect, so the rect covers it. Skipped while the stick is
        /// hidden (gyro mode) — a bottom-left flick dodges there.
        /// </summary>
        private bool TouchBeganOnControl(Vector2 screenPosition)
        {
            if (joystickRingRect != null && joystickRingRect.gameObject.activeSelf
                && RectTransformUtility.RectangleContainsScreenPoint(joystickRingRect, screenPosition))
            {
                return true;
            }
            // 2026-12-02 (build #49): GoF3's second stick owns its
            // drags too — a drag starting there must never become
            // a dodge candidate or a manual-aim drag either.
            if (rightStickRingRect != null && rightStickRingRect.gameObject.activeSelf
                && RectTransformUtility.RectangleContainsScreenPoint(rightStickRingRect, screenPosition))
            {
                return true;
            }
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }
            PointerEventData data = new PointerEventData(eventSystem);
            data.position = screenPosition;
            List<RaycastResult> results = new List<RaycastResult>();
            eventSystem.RaycastAll(data, results);
            for (int i = 0; i < results.Count; i++)
            {
                GameObject go = results[i].gameObject;
                if (go == null)
                {
                    continue;
                }
                if (go.GetComponent<UnityEngine.UI.Button>() != null)
                {
                    return true;
                }
                if (go.GetComponent<HoldButtonHandler>() != null)
                {
                    return true;
                }
                if (go.GetComponent<SpeedSliderHandler>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        private void UpdateFlyButton()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            bool flying = vehicle != null && vehicle.IsFlying;
            if (flying != flyButtonFlying)
            {
                flyButtonFlying = flying;
                Color color = flying ? FlyActiveColor : FlyIdleColor;
                Image image = flyButton.GetComponent<Image>();
                if (image != null)
                {
                    image.color = color;
                }
                ColorBlock colors = flyButton.colors;
                colors.normalColor = color;
                flyButton.colors = colors;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(flying ? "Flight mode ON — tap FLY to land" : "Flight mode OFF", 2f);
                }
            }
        }

        // 2026-11-29: polls the player vehicle's boost meter and
        // drives the charge bar under the BOOST button (fill width =
        // charge; orange while locked out and recharging) and greys
        // the BOOST button itself while locked out. Skips work when
        // nothing changed (the charge moves every frame while draining
        // or refilling, so this updates then).
        private void UpdateBoostBar()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle == null)
            {
                return;
            }
            float charge = Mathf.Clamp01(vehicle.BoostCharge);
            bool lockedOut = vehicle.BoostLockedOut;
            if (Mathf.Abs(charge - lastBoostCharge) < 0.005f && lockedOut == lastBoostLockedOut)
            {
                return;
            }
            lastBoostCharge = charge;
            lastBoostLockedOut = lockedOut;
            if (boostBarFillRect != null)
            {
                boostBarFillRect.sizeDelta = new Vector2(80f * charge, 10f);
                Image fillImage = boostBarFillRect.GetComponent<Image>();
                if (fillImage != null)
                {
                    fillImage.color = lockedOut ? BoostBarRechargeColor : BoostBarFillColor;
                }
            }
            if (boostButtonImage != null)
            {
                boostButtonImage.color = lockedOut ? BoostButtonLockedColor : BoostButtonColor;
            }
        }

        private void UpdateLookButton(bool active)
        {
            lookButtonActive = active;
            if (lookButton == null)
            {
                return;
            }
            Color color = active ? LookActiveColor : LookIdleColor;
            Image image = lookButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = lookButton.colors;
            colors.normalColor = color;
            lookButton.colors = colors;
        }

        // 2026-11-30: same recolor pattern as LOOK — red while an
        // NPC is locked, blue while the autopilot is engaged.
        private void UpdateLockButton(bool active)
        {
            lockButtonActive = active;
            if (lockButton == null)
            {
                return;
            }
            Color color = active ? LockActiveColor : LockIdleColor;
            Image image = lockButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = lockButton.colors;
            colors.normalColor = color;
            lockButton.colors = colors;
        }

        private void UpdateAutoButton(bool active)
        {
            autoButtonActive = active;
            if (autoButton == null)
            {
                return;
            }
            Color color = active ? AutoActiveColor : AutoIdleColor;
            Image image = autoButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = autoButton.colors;
            colors.normalColor = color;
            autoButton.colors = colors;
        }

        // Build #373 (Jesse): DRIVE — same recolor pattern as
        // AUTO (blue while its land/surface-then-manual
        // sequence is pending, dark otherwise).
        private void UpdateDriveButton(bool active)
        {
            driveButtonActive = active;
            if (driveButton == null)
            {
                return;
            }
            Color color = active ? AutoActiveColor : AutoIdleColor;
            Image image = driveButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = driveButton.colors;
            colors.normalColor = color;
            driveButton.colors = colors;
        }

        // 2026-11-30 (Jesse): AUTODOCK — same recolor pattern as
        // AUTO (blue while on, dark while off).
        private void UpdateAutoDockButton(bool active)
        {
            autoDockButtonActive = active;
            if (autoDockButton == null)
            {
                return;
            }
            Color color = active ? AutoActiveColor : AutoIdleColor;
            Image image = autoDockButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = autoDockButton.colors;
            colors.normalColor = color;
            autoDockButton.colors = colors;
        }

        /// <summary>2026-12-01 (Jesse): AUTODOCK off-on-leave —
        /// the one setter for the preference: flips the flag,
        /// persists it, and recolors the button — the same path
        /// the manual tap uses, so the button always shows the
        /// real state. Null-safe before the controls are built:
        /// the flag still flips and BuildUI recolors from it.</summary>
        private static void SetAutoDockEnabled(bool enabled, bool showToast)
        {
            AutoDockEnabled = enabled;
            PlayerPrefs.SetInt(AutoDockPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (Instance != null)
            {
                Instance.UpdateAutoDockButton(enabled);
            }
            if (showToast && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(enabled
                    ? "Autodock on — hangars open as you arrive"
                    : "Autodock off", 2f);
            }
        }

        /// <summary>2026-12-01 (Jesse): AUTODOCK off-on-leave —
        /// called by GarageUI.CloseGarage when the player leaves
        /// a hangar. Was on: switch it off and schedule the
        /// restore 10 s out, so the player can drive clear of
        /// the zone before the garage can re-open. Was already
        /// off inside a window (left, opened the garage again
        /// by hand, left again): restart the window from this
        /// leave instead of restoring on the first leave's
        /// clock. Was off with nothing pending: the player
        /// turned it off deliberately — leave it off. This only
        /// flips the toggle; it never docks anything itself, so
        /// re-entering a zone inside the window cannot dock the
        /// player — GarageZone reads the flag live, and the
        /// autopilot-arrival stamp path (which docks regardless
        /// of the toggle) is untouched.</summary>
        public static void OnLeftGarage()
        {
            if (AutoDockEnabled)
            {
                SetAutoDockEnabled(false, false);
                autoDockRestorePending = true;
                autoDockRestoreAt = Time.realtimeSinceStartup + AutoDockRestoreDelaySeconds;
            }
            else if (autoDockRestorePending)
            {
                autoDockRestoreAt = Time.realtimeSinceStartup + AutoDockRestoreDelaySeconds;
            }
        }

        /// <summary>2026-11-30 (Jesse): AUTODOCK tap — toggles the
        /// auto-dock preference, saves it, and recolors the button.
        /// GarageZone reads the flag live; autopilot arrivals
        /// auto-dock whether this is on or off.
        /// 2026-12-01 (Jesse): a manual tap during the
        /// off-on-leave window wins — the pending auto-restore
        /// is cancelled and the player's choice stands.</summary>
        private void OnAutoDockTapped()
        {
            // Build #464 (Jesse): AUTO DOCK now does the old
            // AUTO PILOT function — cycles the station lock and
            // engages the destination autopilot (TargetLockSystem
            // consumes autoPressed; arrivals auto-dock as before).
            // The old auto-dock preference toggle is retired; the
            // saved preference itself is left untouched.
            autoPressed = true;
            AudioManager.PlayClick();
            CloseDestPicker();
            CloseKahdorPicker();
        }

        // 2026-12-02 (Jesse): HIDE BUTTONS tap — flip the hidden
        // state, persist it, and apply it at once.
        private void OnHideButtonsTapped()
        {
            AudioManager.PlayClick();
            SetButtonsHidden(!ButtonsHidden);
        }

        /// <summary>
        /// 2026-12-02 (Jesse): HIDE BUTTONS toggle. Hides every
        /// gameplay button except the joystick, FIRE, DEST and the
        /// toggle itself; tap again restores them. The state
        /// persists in PlayerPrefs, so a restart opens in the state
        /// the player left. Conditional buttons (DIVE / ASCEND /
        /// ROLL / STEALTH / BOOST) are gated by the Update poll,
        /// not forced here. Momentary holds (FIRE / BRAKE / BOOST /
        /// DIVE / ASCEND) are cleared on hide — HoldButtonHandler
        /// has no OnDisable, so a hold left down while its button
        /// deactivates would otherwise stick forever with the
        /// button hidden. Latches (AUTO FIRE, manual aim) are NOT
        /// cleared: they are states, not holds, and keep running
        /// while hidden. Autopilot keeps running while hidden too
        /// — AUTO hides, the run does not stop (the autopilot state
        /// lives in TargetLockSystem / VehicleController, not in
        /// the button, and nothing on the hide path touches it).
        /// </summary>
        private void SetButtonsHidden(bool hidden)
        {
            ButtonsHidden = hidden;
            PlayerPrefs.SetInt(HideButtonsPrefKey, hidden ? 1 : 0);
            PlayerPrefs.Save();
            if (hidden)
            {
                FireHeld = false;
                BrakeHeld = false;
                BoostHeld = false;
                DiveHeld = false;
                AscendHeld = false;
                AltitudeUpHeld = false;
                AltitudeDownHeld = false;
            }
            ApplyButtonsHidden();
            UpdateHideButtonsLabel();
        }

        private void ApplyButtonsHidden()
        {
            // 2026-12-25 (Jesse): HIDE BUTTONS also hides the
            // blue speed boost/slide bar (track, fill, knob and
            // % label together); showing buttons brings it back
            // at the same speed setting.
            SetSpeedSliderVisible(!ButtonsHidden);
            if (hideableButtons != null)
            {
                foreach (GameObject go in hideableButtons)
                {
                    if (go != null)
                    {
                        go.SetActive(!ButtonsHidden);
                    }
                }
            }
            // The tracker panel's Abandon ✕ buttons live on the HUD
            // canvas, not this one — they are buttons, so they hide
            // with the rest; the panel text stays readable.
            if (HUD.IsCreated)
            {
                HUD.Instance.SetTrackerButtonsVisible(!ButtonsHidden);
            }
        }

        private void UpdateHideButtonsLabel()
        {
            if (hideButtonsLabel != null)
            {
                hideButtonsLabel.text = ButtonsHidden ? "SHOW BUTTONS" : "HIDE BUTTONS";
            }
        }

        // 2026-12-02 (Jesse): HIDE LABELS tap — flip the label
        // state, persist it, and apply it at once.
        private void OnHideLabelsTapped()
        {
            AudioManager.PlayClick();
            SetDestinationLabelsHidden(!DestinationLabelsHidden);
        }

        /// <summary>
        /// 2026-12-02 (Jesse): HIDE LABELS toggle. Hides only the
        /// word text (name + distance) of every destination marker;
        /// the marker icons stay visible. The state persists in
        /// PlayerPrefs, so a restart opens in the state the player
        /// left. HUD picks the change up on its next marker-text
        /// refresh (forced at once below, so the toggle feels
        /// instant). The labels state is independent of the
        /// buttons-hidden state: hiding the buttons also hides
        /// this toggle (it is a HUD button), but the labels stay
        /// in whatever state they were in, and the toggle works
        /// again as soon as the buttons are shown.
        /// </summary>
        private void SetDestinationLabelsHidden(bool hidden)
        {
            DestinationLabelsHidden = hidden;
            PlayerPrefs.SetInt(HideLabelsPrefKey, hidden ? 1 : 0);
            PlayerPrefs.Save();
            if (HUD.IsCreated)
            {
                HUD.Instance.InvalidateStationMarkerText();
            }
            UpdateHideLabelsLabel();
        }

        private void UpdateHideLabelsLabel()
        {
            if (hideLabelsLabel != null)
            {
                hideLabelsLabel.text = DestinationLabelsHidden ? "SHOW LABELS" : "HIDE LABELS";
            }
        }

        // 2026-12-05 (build #163, Jesse — correction of #156):
        // RADAR tap — flip the radar scope visibility, persist
        // it, and apply it at once.
        private void OnRadarTapped()
        {
            AudioManager.PlayClick();
            SetRadarHidden(!RadarHidden);
        }

        /// <summary>
        /// 2026-12-05 (build #163, Jesse): RADAR toggle. Hides
        /// only the radar scope box (UI/RadarScope); the contacts
        /// are re-collected live on the next refresh, so the scope
        /// is current the moment it is shown again. The state
        /// persists in PlayerPrefs, so a restart opens in the
        /// state the player left. RadarScope picks the change up
        /// on its next Refresh (every 0.2 s), so the toggle feels
        /// instant. The toggle hides with HIDE BUTTONS like every
        /// other gameplay button; the radar state itself is
        /// unaffected.
        /// </summary>
        private void SetRadarHidden(bool hidden)
        {
            RadarHidden = hidden;
            PlayerPrefs.SetInt(RadarHiddenPrefKey, hidden ? 1 : 0);
            PlayerPrefs.Save();
            UpdateRadarLabel();
        }

        private void UpdateRadarLabel()
        {
            if (radarLabel != null)
            {
                radarLabel.text = RadarHidden ? "SHOW RADAR" : "HIDE RADAR";
            }
        }

        // 2026-12-05 (build #163, Jesse): SONAR tap — flip the
        // sonar scope visibility, persist it, and apply it at
        // once.
        private void OnSonarTapped()
        {
            AudioManager.PlayClick();
            SetSonarHidden(!SonarHidden);
        }

        /// <summary>
        /// 2026-12-05 (build #163, Jesse): SONAR toggle. Hides
        /// only the sonar scope box (HUD.cs, dive-only); the
        /// contacts are re-collected live on the next refresh, so
        /// the scope is current the moment it is shown again. The
        /// state persists in PlayerPrefs, so a restart opens in
        /// the state the player left. HUD picks the change up on
        /// its next UpdateSonar (every frame), so the toggle feels
        /// instant. The toggle hides with HIDE BUTTONS like every
        /// other gameplay button; the sonar state itself is
        /// unaffected.
        /// </summary>
        private void SetSonarHidden(bool hidden)
        {
            SonarHidden = hidden;
            PlayerPrefs.SetInt(SonarHiddenPrefKey, hidden ? 1 : 0);
            PlayerPrefs.Save();
            UpdateSonarLabel();
        }

        private void UpdateSonarLabel()
        {
            if (sonarLabel != null)
            {
                sonarLabel.text = SonarHidden ? "SHOW SONAR" : "HIDE SONAR";
            }
        }

        /// <summary>§10 API. Called by GameManager on start.</summary>
        public void SetVisible(bool visible)
        {
            IsVisible = visible;
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
            if (!visible)
            {
                ResetJoystick();
                // 2026-11-30 (Jesse): the destination picker closes
                // with the rest of the controls (pause / garage /
                // main menu / photo mode) — it must never sit open
                // over one of those screens, or reopen with them.
                CloseDestPicker();
                // 2026-12-08 (build #262, Jesse): same for the
                // WINGMEN command popup — it must never sit open
                // over one of those screens either.
                CloseWingmanPopup();
                // 2026-12-02 (Jesse): same for the Kahdor picker
                // — it must never sit open over one of those
                // screens, or reopen with them.
                CloseKahdorPicker();
                // 2026-12-02 (Jesse): same for the galaxy map —
                // it must never sit open over one of those
                // screens, or reopen with them.
                CloseGalaxyMap();
                // 2026-12-04 (build 85): same for the world map —
                // it is a touch-canvas child now, so hiding the
                // canvas would hide it without closing it, and it
                // would reopen with the controls. Close it here
                // like the pickers (this also restores the touch
                // canvas to sortingOrder 50).
                CloseWorldMap();
                // 2026-11-30 (Jesse): same for the self-destruct
                // dialog — a stale confirm must never reopen over
                // the garage / pause menu / photo mode.
                CloseSelfDestructDialog();
                // 2026-12-03 (build #82): same for a maneuver
                // radial — it must never sit open over one of
                // those screens, or reopen with them.
                CloseManeuverRadial();
                // 2026-12-02 (Jesse): same for the in-flight
                // loadout panel and the ring course popup — both
                // are gameplay-only modals, never over a menu.
                LoadoutPanel.HideIfOpen();
                SkyRingCourse.ClosePopup();
                FireHeld = false;
                // 2026-12-01 (Jesse): AUTO FIRE latches off with
                // the rest (pause / garage / main menu / photo
                // mode) — it must never still be on when the
                // controls come back.
                ClearAutoFireSilent();
                lastAutoFireVehicle = null;
                // 2026-12-01 (Jesse): MANUAL AIM latches off with
                // the rest, same as AUTO FIRE.
                ClearManualAimSilent();
                lastManualAimVehicle = null;
                BrakeHeld = false;
                BoostHeld = false;
                // 2026-11-30: DIVE / ASCEND hold state resets with
                // the rest (see the Update poll — a hidden button
                // must never leave a stuck hold behind).
                DiveHeld = false;
                AscendHeld = false;
                AltitudeUpHeld = false;
                AltitudeDownHeld = false;
                flyButtonFlying = false;
                if (flyButton != null)
                {
                    Image image = flyButton.GetComponent<Image>();
                    if (image != null)
                    {
                        image.color = FlyIdleColor;
                    }
                    ColorBlock colors = flyButton.colors;
                    colors.normalColor = FlyIdleColor;
                    flyButton.colors = colors;
                }
                // Free-look itself is NOT turned off here — the camera
                // keeps its state; the button re-syncs from the camera
                // in Update when the controls show again.
                UpdateLookButton(false);
                // 2026-11-30: LOCK / AUTO buttons re-sync from
                // TargetLockSystem in Update when the controls show
                // again (same as LOOK above).
                UpdateLockButton(false);
                UpdateAutoButton(false);
                // 2026-11-29: boost bar state resets so the next show
                // re-syncs from the vehicle meter.
                lastBoostCharge = -1f;
                lastBoostLockedOut = false;
                if (boostButtonImage != null)
                {
                    boostButtonImage.color = BoostButtonColor;
                }
            }
        }

        /// <summary>InputProvider reads + clears: INTERACT was tapped.</summary>
        public bool ConsumeInteractPressed()
        {
            bool value = interactPressed;
            interactPressed = false;
            return value;
        }

        /// <summary>v5: InputProvider reads + clears: FLY was tapped.</summary>
        public bool ConsumeFlyPressed()
        {
            bool value = flyPressed;
            flyPressed = false;
            return value;
        }

        /// <summary>2026-12-01: InputProvider reads + clears: ROLL was tapped.</summary>
        public bool ConsumeRollPressed()
        {
            bool value = rollPressed;
            rollPressed = false;
            return value;
        }

        /// <summary>2026-12-03 (build #82): InputProvider reads +
        /// clears the maneuver picked in a radial (None = no pick
        /// since the last read). Same read-once shape as
        /// ConsumeRollPressed, but it carries the kind — one edge
        /// serves all 26 maneuvers. The old rollPressed edge stays
        /// (the GoF3 right-stick trigger + the editor R key still
        /// fire the plain barrel roll through it).</summary>
        public SpecialManeuver ConsumeManeuverRequest()
        {
            SpecialManeuver value = pendingManeuver;
            pendingManeuver = SpecialManeuver.None;
            return value;
        }

        /// <summary>2026-12-01: InputProvider reads + clears: STEALTH was tapped.</summary>
        public bool ConsumeStealthPressed()
        {
            bool value = stealthPressed;
            stealthPressed = false;
            return value;
        }

        /// <summary>2026-11-29: InputProvider reads + clears: MISSILE was tapped.</summary>
        public bool ConsumeMissilePressed()
        {
            bool value = missilePressed;
            missilePressed = false;
            return value;
        }

        /// <summary>2026-11-30: InputProvider reads + clears: LOCK was tapped.</summary>
        public bool ConsumeLockPressed()
        {
            bool value = lockPressed;
            lockPressed = false;
            return value;
        }

        /// <summary>2026-11-30: InputProvider reads + clears: AUTO was tapped.</summary>
        public bool ConsumeAutoPressed()
        {
            bool value = autoPressed;
            autoPressed = false;
            return value;
        }

        /// <summary>InputProvider reads + clears: PAUSE was tapped.</summary>
        public bool ConsumePausePressed()
        {
            bool value = pausePressed;
            pausePressed = false;
            return value;
        }

        private void OnInteractTapped()
        {
            interactPressed = true;
            AudioManager.PlayClick();
        }

        /// <summary>InputProvider reads + clears: FISH was tapped.</summary>
        public bool ConsumeFishPressed()
        {
            bool value = fishPressed;
            fishPressed = false;
            return value;
        }

        private void OnFishTapped()
        {
            fishPressed = true;
            AudioManager.PlayClick();
        }

        /// <summary>2026-12-11 (build #349, Jesse): FISH shows only
        /// while OceanFishing says a sea creature is detected
        /// within 50 m (build #376), a fish is aimed in range, or
        /// a hunt is running, left of WINGMEN (build #416, Jesse;
        /// was directly below USE). Poll-gated like
        /// WINGMEN (not in hideableButtons): HIDE BUTTONS hides it,
        /// and it also hides while the self-destruct dialog is open
        /// so it can never cover that modal's NO button (its rect
        /// sits in the dialog's row). SetVisible(false) hides the
        /// whole canvas for pause/garage/menu/photo mode.</summary>
        private void UpdateFishButton()
        {
            if (fishButton == null)
            {
                return;
            }
            bool show = !ButtonsHidden && selfDestructStep == 0
                && OceanFishing.FishButtonAvailable;
            if (fishButton.gameObject.activeSelf != show)
            {
                fishButton.gameObject.SetActive(show);
            }
            // Build #391 / v383 (Jesse): while a fish is hooked
            // the button reads REEL (pressing it reels the fish
            // to the ship); otherwise FISH.
            if (show)
            {
                Text label = fishButton.GetComponentInChildren<Text>();
                string wanted = OceanFishing.ReelButtonAvailable
                    ? "REEL" : "FISH";
                if (label != null && label.text != wanted)
                {
                    label.text = wanted;
                }
            }
        }

        // 2026-12-08 (build #269 — Pirate bribe PAY): pay the
        // tribute (NpcSpawner.PayPirateBribe); the spawner
        // clears the pending flag, so UpdatePirateBribeButtons
        // hides both buttons. Null-safe: no Pirate spawner
        // means no offer is pending, so there is nothing to pay.
        // 2026-12-09 (build #307 — Pirate2 bribe fix): the
        // offer can also come from the Pirate2 spawner, so pay
        // whichever spawner actually has an offer pending —
        // Pay is a no-op without one, so the pending check is
        // what picks the right world.
        private void OnPiratePayTapped()
        {
            // Build #403 / v395 (Jesse): the offer can come from any
            // pirate-tribute planet (GoF2/Neox), so check the current
            // world's spawner first, then Pirate/Pirate2.
            NpcSpawner currentSpawner =
                NpcSpawner.InstanceFor(GameManager.CurrentWorld);
            if (currentSpawner != null && currentSpawner.PirateBribeOfferPending)
            {
                currentSpawner.PayPirateBribe();
                AudioManager.PlayClick();
                return;
            }
            NpcSpawner pirateSpawner = NpcSpawner.InstanceFor(WorldId.Pirate);
            if (pirateSpawner != null && pirateSpawner.PirateBribeOfferPending)
            {
                pirateSpawner.PayPirateBribe();
            }
            else
            {
                NpcSpawner pirate2Spawner = NpcSpawner.InstanceFor(WorldId.Pirate2);
                if (pirate2Spawner != null && pirate2Spawner.PirateBribeOfferPending)
                {
                    pirate2Spawner.PayPirateBribe();
                }
            }
            AudioManager.PlayClick();
        }

        // 2026-12-08 (build #269 — Pirate bribe REFUSE): decline
        // the tribute (NpcSpawner.RefusePirateBribe); the pirates
        // turn hostile and the buttons hide.
        // 2026-12-09 (build #307 — Pirate2 bribe fix): refuse
        // only the spawner whose offer is pending — Refuse
        // triggers hostility even with no offer pending, so
        // calling the wrong world's spawner would wrongly turn
        // that world's pirates hostile.
        private void OnPirateRefuseTapped()
        {
            // Build #403 / v395 (Jesse): refuse only the spawner whose
            // offer is pending -- current world first (GoF2/Neox
            // pirate planets), then Pirate/Pirate2.
            NpcSpawner currentSpawner =
                NpcSpawner.InstanceFor(GameManager.CurrentWorld);
            if (currentSpawner != null && currentSpawner.PirateBribeOfferPending)
            {
                currentSpawner.RefusePirateBribe();
                AudioManager.PlayClick();
                return;
            }
            NpcSpawner pirateSpawner = NpcSpawner.InstanceFor(WorldId.Pirate);
            if (pirateSpawner != null && pirateSpawner.PirateBribeOfferPending)
            {
                pirateSpawner.RefusePirateBribe();
            }
            else
            {
                NpcSpawner pirate2Spawner = NpcSpawner.InstanceFor(WorldId.Pirate2);
                if (pirate2Spawner != null && pirate2Spawner.PirateBribeOfferPending)
                {
                    pirate2Spawner.RefusePirateBribe();
                }
            }
            AudioManager.PlayClick();
        }

        private void OnFlyTapped()
        {
            flyPressed = true;
            AudioManager.PlayClick();
            // Build #379 / v371 (Jesse): FLY is the takeover —
            // stand the DRIVE sequence down at once, in every
            // phase (surfacing leg, DRIVE descent, waiting to
            // settle). The vehicle side is VehicleController's
            // FLY input site: it cancels a running descent and
            // toggles flight, so nothing is restored here. (The
            // editor F key bypasses this button; the descent
            // still cancels there and UpdateDrivePending's
            // flying-takeover branch stands the sequence down.)
            if (drivePending)
            {
                CancelDrivePending();
            }
        }

        // 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
        // radials): the old ROLL tap is gone — the four mains now
        // OPEN their radial (tap again closes it), and a radial
        // option tap sets pendingManeuver and closes the radial.
        // The barrel roll itself is unchanged (pick BARREL in AIR
        // ROLL A, or fire the GoF3 right-stick / editor R key
        // through the untouched rollPressed edge).
        // 2026-12-05 (build #135 — Jesse: one shared stunt-button
        // pair): the pair's taps dispatch by the CURRENT mode —
        // each button opens that mode's radial (drive / air /
        // water / space A or B). The water/space openers are the
        // public methods build #133 / #134 expose (they toggle
        // like every other main: tap opens, tap again closes, and
        // ToggleRadial plays the click once).
        private void OnStuntATapped()
        {
            switch (GetStuntMode())
            {
                case StuntModeDrive: ToggleRadial(RadialGroundA); break;
                case StuntModeFly: ToggleRadial(RadialAirA); break;
                case StuntModeDive: OpenWaterStuntRadialA(); break;
                case StuntModeSpace: OpenSpaceStuntRadialA(); break;
            }
        }

        private void OnStuntBTapped()
        {
            switch (GetStuntMode())
            {
                case StuntModeDrive: ToggleRadial(RadialGroundB); break;
                case StuntModeFly: ToggleRadial(RadialAirB); break;
                case StuntModeDive: OpenWaterStuntRadialB(); break;
                case StuntModeSpace: OpenSpaceStuntRadialB(); break;
            }
        }

        // 2026-12-05 (build #135): the mode the shared stunt
        // pair currently serves, from the player vehicle alone
        // (no world branch — Terran and Vossk switch alike).
        // Space wins over flying (IsFlying stays true in space);
        // diving wins over both; otherwise flying, else driving.
        // 2026-12-05 (build #135 widening — Jesse): the water
        // mode also covers flying over the ocean and driving on
        // the water surface, so the plunge / nose dive /
        // hydroplane are directly pickable from the pair instead
        // of only via the dive-first route. Accepted trade-off:
        // while flying over the ocean the pair reads WATER, not
        // AIR; while driving on the surface it reads WATER, not
        // DRIVE. Precedence: space > diving > water-over-ocean /
        // water-surface > flying > driving.
        private int GetStuntMode()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle == null || ButtonsHidden)
            {
                return StuntModeNone;
            }
            if (JumpGateSystem.IsInSpace)
            {
                return StuntModeSpace;
            }
            if (vehicle.IsDiving)
            {
                return StuntModeDive;
            }
            if (vehicle.IsFlying)
            {
                // Flying over the ocean reads WATER: the same
                // land-rect test the nose-dive gate uses (build
                // #133), and not in the mine. No height limit —
                // the plunge is pickable at any height over the
                // water; the nose dive greys out until low
                // (IsManeuverAvailable), like every other option.
                // 2026-12-06 (build #183 — Jesse: the Void sea
                // is lava, not water): flying over the lava sea
                // reads AIR, not WATER — the lava is not an
                // ocean, and no water stunt may be offered over
                // it. (The IsDiving branch above is untouched: a
                // dive can never start in Void, build #146.)
                // 2026-12-06 (build #186 — Martian Prime): Mars
                // has no ocean at all, so flying over the outer
                // skirt reads AIR there too.
                if (!MineGateway.IsUnderground
                    && GameManager.CurrentWorld != WorldId.Void
                    && GameManager.CurrentWorld != WorldId.Mars
                    && GameManager.CurrentWorld != WorldId.Arrakis
                    && OceanBuilder.IsOutsideLandRect(vehicle.transform.position))
                {
                    return StuntModeDive;
                }
                return StuntModeFly;
            }
            // Driving on the water surface reads WATER: build
            // #133's surface helper (outside the land rect,
            // seabed below the surface) — now public for this
            // call. The hydroplane is then directly pickable.
            // 2026-12-06 (build #183): the helper itself
            // returns false in the Void world (the lava surface
            // is not a water surface), so driving on lava reads
            // DRIVE here, not WATER.
            if (vehicle.IsOnWaterSurface())
            {
                return StuntModeDive;
            }
            return StuntModeDrive;
        }

        // 2026-12-05 (build #135): re-letter the shared pair for
        // the mode. Called only when the mode changes (Update-
        // ManeuverButtons), never per frame. WATER STUNT A is the
        // widest label (98.0 px at 12pt, Liberation Sans) — the
        // re-fit grows the button to ~114 px on the first dive
        // (FitButtonToLabel grows only, cap 116) and the centre
        // never moves, so the pair stays clear of the slider.
        private void SetStuntLabels(int mode)
        {
            string labelA;
            string labelB;
            switch (mode)
            {
                case StuntModeFly:
                    labelA = "AIR STUNT A";
                    labelB = "AIR STUNT B";
                    break;
                case StuntModeDive:
                    labelA = "WATER STUNT A";
                    labelB = "WATER STUNT B";
                    break;
                case StuntModeSpace:
                    labelA = "SPACE STUNT A";
                    labelB = "SPACE STUNT B";
                    break;
                default:
                    labelA = "DRIVE STUNT A";
                    labelB = "DRIVE STUNT B";
                    break;
            }
            if (stuntALabel != null && stuntALabel.text != labelA)
            {
                stuntALabel.text = labelA;
                if (stuntAButton != null)
                {
                    FitButtonToLabel(stuntAButton.gameObject, 116f, ButtonLabelPad);
                }
            }
            if (stuntBLabel != null && stuntBLabel.text != labelB)
            {
                stuntBLabel.text = labelB;
                if (stuntBButton != null)
                {
                    FitButtonToLabel(stuntBButton.gameObject, 116f, ButtonLabelPad);
                }
            }
        }

        // 2026-12-05 (build #134 — Jesse: space stunts): the
        // space radials have no buttons of their own — build #135
        // owns the one shared stunt pair (drive / air / water /
        // space, switching by mode) and opens these radials
        // through these two public methods. They are named Open*
        // because #135 calls them to open the radial, but they
        // toggle like every other main: tap opens, tap again
        // closes (the radial's blocker tap closes too).
        public void OpenSpaceStuntRadialA()
        {
            ToggleRadial(RadialSpaceA);
        }

        public void OpenSpaceStuntRadialB()
        {
            ToggleRadial(RadialSpaceB);
        }

        // 2026-12-05 (build #133 — Jesse: water stunts): the
        // water radials have no buttons of their own — build #135
        // owns the one shared stunt pair (drive / air / water /
        // space, switching by mode) and opens these radials
        // through these two public methods. They are named Open*
        // because #135 calls them to open the radial, but they
        // toggle like every other main: tap opens, tap again
        // closes (the radial's blocker tap closes too).
        public void OpenWaterStuntRadialA()
        {
            ToggleRadial(RadialWaterA);
        }

        public void OpenWaterStuntRadialB()
        {
            ToggleRadial(RadialWaterB);
        }

        private void ToggleRadial(int radial)
        {
            AudioManager.PlayClick();
            if (openRadial == radial)
            {
                CloseManeuverRadial();
                return;
            }
            OpenManeuverRadial(radial);
        }

        private void OpenManeuverRadial(int radial)
        {
            CloseManeuverRadial();
            openRadial = radial;
            // 2026-12-05 (build #135): remember the mode this
            // radial was opened in — UpdateManeuverButtons closes
            // it when the mode leaves it (space radials excepted:
            // they ride the flying regime, see there).
            openRadialMode = GetStuntMode();
            SetRadialVisible(radial, true);
            if (radial == RadialSpaceA || radial == RadialSpaceB)
            {
                ApplySpaceRadialAvailability(radial);
            }
            if (radial == RadialWaterA || radial == RadialWaterB)
            {
                ApplyWaterRadialAvailability(radial);
            }
            if (maneuverBlockerObj != null)
            {
                maneuverBlockerObj.SetActive(true);
            }
            // The ship flies straight while choosing — the
            // joystick zeroes on open (same ResetJoystick the
            // garage uses when the controls hide).
            ResetJoystick();
            UpdateRightStickVisibility();
        }

        private void CloseManeuverRadial()
        {
            if (openRadial == RadialNone && maneuverBlockerObj != null
                && !maneuverBlockerObj.activeSelf)
            {
                return;
            }
            if (openRadial != RadialNone)
            {
                SetRadialVisible(openRadial, false);
                openRadial = RadialNone;
                openRadialMode = StuntModeNone;
            }
            if (maneuverBlockerObj != null)
            {
                maneuverBlockerObj.SetActive(false);
            }
            UpdateRightStickVisibility();
        }

        private void SetRadialVisible(int radial, bool visible)
        {
            Button[] options = null;
            switch (radial)
            {
                case RadialAirA: options = airRollAOptions; break;
                case RadialAirB: options = airRollBOptions; break;
                case RadialGroundA: options = groundRollAOptions; break;
                case RadialGroundB: options = groundRollBOptions; break;
                case RadialSpaceA: options = spaceRollAOptions; break;
                case RadialSpaceB: options = spaceRollBOptions; break;
                case RadialWaterA: options = waterRollAOptions; break;
                case RadialWaterB: options = waterRollBOptions; break;
            }
            if (options == null)
            {
                return;
            }
            foreach (Button option in options)
            {
                if (option != null)
                {
                    option.gameObject.SetActive(visible);
                }
            }
        }

        private void OnManeuverOptionTapped(SpecialManeuver kind)
        {
            AudioManager.PlayClick();
            pendingManeuver = kind;
            CloseManeuverRadial();
        }

        // 2026-12-05 (build #134): grey out the space options
        // that cannot run where the vehicle is right now — the
        // six orbit stunts while still in the atmosphere, the
        // dive-to-orbit jump while already in orbit. Re-evaluated
        // on every open (the gate cannot change while the radial
        // is open without a mode change, which closes it — and
        // TryStartManeuver re-checks the gate anyway, so a stale
        // tap after a gate jump is refused, never mis-fired).
        // The dual set (image color + disabledColor) mirrors the
        // mains' pattern in SetManeuverMainButton: the Button
        // owns the tint, the image colour is the same value.
        private void ApplySpaceRadialAvailability(int radial)
        {
            Button[] options = radial == RadialSpaceA ? spaceRollAOptions : spaceRollBOptions;
            SpecialManeuver[] kinds = radial == RadialSpaceA ? SpaceAOptionKinds : SpaceBOptionKinds;
            if (options == null || kinds == null)
            {
                return;
            }
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            for (int i = 0; i < options.Length && i < kinds.Length; i++)
            {
                if (options[i] == null)
                {
                    continue;
                }
                bool available = vehicle != null && vehicle.IsManeuverAvailable(kinds[i]);
                options[i].interactable = available;
                Image image = options[i].GetComponent<Image>();
                if (image != null)
                {
                    image.color = available ? RollIdleColor : ManeuverOptionUnavailableColor;
                }
                ColorBlock colors = options[i].colors;
                colors.disabledColor = ManeuverOptionUnavailableColor;
                options[i].colors = colors;
            }
        }

        // 2026-12-05 (build #133): grey out the water options
        // that cannot run where the vehicle is right now — the
        // hydroplane while slow or off the water, the plunge /
        // nose dive while not flying low over the water, the
        // bottom-drive while off the seabed, the breach while
        // shallow, the ballast blow while shallow. Same shape as
        // ApplySpaceRadialAvailability (re-evaluated on every
        // open; TryStartManeuver re-checks the gate anyway). This
        // greying is what makes one radial serve three water
        // states: diving shows the submerged three, flying low
        // over the ocean shows the plunge and the nose dive,
        // driving on the surface shows the hydroplane.
        private void ApplyWaterRadialAvailability(int radial)
        {
            Button[] options = radial == RadialWaterA ? waterRollAOptions : waterRollBOptions;
            SpecialManeuver[] kinds = radial == RadialWaterA ? WaterAOptionKinds : WaterBOptionKinds;
            if (options == null || kinds == null)
            {
                return;
            }
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            for (int i = 0; i < options.Length && i < kinds.Length; i++)
            {
                if (options[i] == null)
                {
                    continue;
                }
                bool available = vehicle != null && vehicle.IsManeuverAvailable(kinds[i]);
                options[i].interactable = available;
                Image image = options[i].GetComponent<Image>();
                if (image != null)
                {
                    image.color = available ? RollIdleColor : ManeuverOptionUnavailableColor;
                }
                ColorBlock colors = options[i].colors;
                colors.disabledColor = ManeuverOptionUnavailableColor;
                options[i].colors = colors;
            }
        }

        // 2026-12-03 (build #82): the radial mains' poll — same
        // pattern as the old ROLL poll it replaces (mode-gated +
        // !ButtonsHidden; bright + disabled while a maneuver runs,
        // like ROLL's bright-while-rolling). 2026-12-05 (build
        // #135 — Jesse: one shared stunt-button pair): the pair
        // shows in EVERY mode (hidden only with no vehicle or
        // HIDE BUTTONS, exactly as the old drive/air pairs were)
        // and its labels follow the mode — drive / fly / dive /
        // space. A radial is forced closed when its gating fails
        // (mode change, garage, HIDE BUTTONS) or while a maneuver
        // runs. Space radials ride the flying regime (orbit and
        // atmosphere are both flying — build #134): the radial
        // stays open across the space/atmosphere boundary and the
        // per-option availability greys by regime (the dive-to-
        // orbit jump is only pickable from the atmosphere side).
        // Water radials ride the water states (build #133): one
        // radial serves three states — diving (the submerged
        // three), flying low over the ocean (plunge, nose dive)
        // and driving on the surface (hydroplane) — so it stays
        // open across drive / fly / dive and closes only in space;
        // the per-option availability greys by state. Every other
        // radial closes the moment its mode leaves it
        // (openRadialMode, set on open).
        private void UpdateManeuverButtons()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            bool maneuverRunning = vehicle != null
                && (vehicle.IsBarrelRolling || vehicle.IsSpecialManeuverRunning);
            if (maneuverRunning != maneuverButtonsRunning)
            {
                maneuverButtonsRunning = maneuverRunning;
                if (maneuverRunning)
                {
                    CloseManeuverRadial();
                }
            }
            int mode = GetStuntMode();
            if (mode != StuntModeNone && mode != currentStuntMode)
            {
                currentStuntMode = mode;
                SetStuntLabels(mode);
            }
            bool pairVisible = mode != StuntModeNone;
            SetManeuverMainButton(stuntAButton, pairVisible, ref stuntAVisible, maneuverRunning);
            SetManeuverMainButton(stuntBButton, pairVisible, ref stuntBVisible, maneuverRunning);
            if (openRadial != RadialNone)
            {
                bool openGateOk;
                if (openRadial == RadialSpaceA || openRadial == RadialSpaceB)
                {
                    openGateOk = mode == StuntModeFly || mode == StuntModeSpace;
                }
                else if (openRadial == RadialWaterA || openRadial == RadialWaterB)
                {
                    // 2026-12-06 (build #183 — Jesse: the Void
                    // sea is lava, not water): a water radial
                    // never stays open in the Void world — one
                    // opened before entering Void closes on the
                    // next update instead of lingering with
                    // greyed-out water maneuvers. Terran/Vossk
                    // are unchanged (the radial still rides out
                    // a mode flicker there).
                    // 2026-12-06 (build #186 — Martian Prime):
                    // the same close on Mars — there is no water
                    // there either.
                    openGateOk = GameManager.CurrentWorld != WorldId.Void
                        && GameManager.CurrentWorld != WorldId.Mars
                        && (mode == StuntModeDrive || mode == StuntModeFly || mode == StuntModeDive);
                }
                else
                {
                    openGateOk = mode != StuntModeNone && openRadialMode == mode;
                }
                if (!openGateOk)
                {
                    CloseManeuverRadial();
                }
            }
        }

        private void SetManeuverMainButton(Button button, bool visible, ref bool visibleField, bool maneuverRunning)
        {
            if (button == null)
            {
                return;
            }
            if (visible != visibleField || button.gameObject.activeSelf != visible)
            {
                visibleField = visible;
                button.gameObject.SetActive(visible);
            }
            if (visible)
            {
                // While a maneuver runs the mains stay visible in
                // the active colour but do not accept taps
                // (reconciles the brief's "hidden/disabled" with
                // the old ROLL pattern — visible + bright while
                // rolling, taps ignored by the maneuver guard).
                button.interactable = !maneuverRunning;
                Color color = maneuverRunning ? RollActiveColor : RollIdleColor;
                Image image = button.GetComponent<Image>();
                if (image != null)
                {
                    image.color = color;
                }
                ColorBlock colors = button.colors;
                colors.normalColor = color;
                button.colors = colors;
            }
        }

        // 2026-12-01 (Jesse): STEALTH tap — turn invisible for the
        // fitted cloak's GoF2 duration (VehicleController.
        // TryActivateCloak; nothing fitted, already cloaked, or
        // recharging = nothing happens).
        private void OnStealthTapped()
        {
            stealthPressed = true;
            AudioManager.PlayClick();
        }

        // Build #415 (Jesse): VORTEX tap — Rhoda Vortex slows
        // the game to 50% for 60 seconds.
        private void OnVortexTapped()
        {
            AudioManager.PlayClick();
            EquipmentSystems.TryActivateRhoda();
        }

        // Build #416 (Jesse): DETONATE tap — blow the
        // Liberator / Ion Lambda in flight.
        private void OnDetonateTapped()
        {
            AudioManager.PlayClick();
            Missile.DetonateRemote();
        }

        // 2026-11-29: MISSILE tap — fires one homing missile at the
        // locked target (VehicleMissileSystem; no lock = no fire).
        private void OnMissileTapped()
        {
            missilePressed = true;
            AudioManager.PlayClick();
        }

        // 2026-11-30: LOCK tap — cycles the NPC target lock
        // (TargetLockSystem; nearest first, past the last clears).
        private void OnLockTapped()
        {
            // 2026-12-01 (Jesse): tapping LOCK while manual aim
            // is on turns manual aim off and returns to lock aim —
            // the crosshair is the authority only while manual aim
            // holds it; the lock cycle itself still runs, so one
            // tap both exits manual aim and picks the next target.
            if (manualAimOn)
            {
                SetManualAim(false);
            }
            lockPressed = true;
            AudioManager.PlayClick();
        }

        // 2026-11-30: AUTO tap — cycles the station lock and
        // engages the autopilot (TargetLockSystem; past the last
        // station disengages).
        private void OnAutoTapped()
        {
            // Build #464 (Jesse): AUTO PILOT is now the strategic
            // maneuver autopilot for the current drive mode
            // (sky/space, ground, ocean). The old destination
            // autopilot moved to the AUTO DOCK button.
            AudioManager.PlayClick();
            CloseDestPicker();
            CloseKahdorPicker();
            GameManager gm = GameManager.Instance;
            VehicleController vc = gm != null ? gm.PlayerVehicle : null;
            if (vc != null)
            {
                vc.ToggleStrategicAutopilot();
            }
        }

        // Build #373 (Jesse): DRIVE tap — manual drive mode.
        // Cancels any autopilot trip, then runs the sequence in
        // the Update poll: land first if flying, surface first
        // if diving, then hand control straight back — the
        // vehicle drives only where the user steers. DRIVE
        // never engages the autopilot, never heads for a dock,
        // and never takes off or flies (the build-35 auto-drive
        // did all three: AutoTap() to the tracked mission /
        // station cycle after landing, route takeoffs, and a
        // fly-to-shore leg over open water — all removed).
        // AUTO / DEST / KAHDOR / DOCK are still the explicit
        // autopilot routes, and docking still happens when the
        // user drives into a dock zone (INTERACT / AUTODOCK).
        // Second tap while the land/surface sequence is pending
        // stands it down.
        private void OnDriveTapped()
        {
            AudioManager.PlayClick();
            GameManager gameManager = GameManager.Instance;
            VehicleController vc = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vc == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return;
            }
            // 2026-12-05 (build #141 — Jesse: stall on FLY-off):
            // DRIVE during a FLY-off descent is the save. Build
            // #379 / v371: it converts that descent into the
            // slower DRIVE descent (below) and the normal flow
            // then waits for the touchdown. A stalled DRIVE tap
            // is a recovery, never the double-tap cancel: the
            // pending sequence is reset so the flow below starts
            // fresh.
            // Build #379 / v371 (Jesse): DRIVE again during its
            // own descent stands the descent down and resumes
            // flying — the player changed their mind, and
            // cancelling into FollowGround would plunge.
            if (vc.IsDriveDescending)
            {
                vc.CancelDriveDescentToFly();
                CancelDrivePending();
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Descent cancelled — flying again", 2f);
                }
                return;
            }
            bool wasStalling = vc.IsStalling;
            bool descentStarted = false;
            if (wasStalling)
            {
                // Build #379 / v371: a FLY-off descent converts
                // into the slower DRIVE descent in place instead
                // of cancelling into FollowGround's plunge lerp;
                // the sequence below then just waits for the
                // touchdown. (CancelStall remains the fallback
                // if the conversion refuses.)
                descentStarted = vc.ConvertStallToDriveDescent();
                if (!descentStarted)
                {
                    vc.CancelStall();
                }
                CancelDrivePending();
            }
            if (drivePending)
            {
                CancelDrivePending();
                return;
            }
            // Build #373 (Jesse): DRIVE always cancels a running
            // autopilot trip — drive mode is manual, so a trip
            // heading for a dock (or anywhere) ends here and the
            // land/surface sequence below puts the vehicle on
            // the ground under the player's control.
            if (vc.IsAutopilotActive)
            {
                TargetLockSystem targetLock = TargetLockSystem.Instance;
                if (targetLock != null)
                {
                    targetLock.CancelAutopilot();
                }
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Close the hangar first", 1.5f);
                }
                return;
            }
            if (MineGateway.IsUnderground)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive through the return portal first", 2.5f);
                }
                return;
            }
            if (JumpGateSystem.IsInSpace
                && !SpaceEnvironment.IsOverMoonLandingPlain(vc.transform.position))
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Return through the jump gate first", 2.5f);
                }
                return;
            }
            // Open water can never land — the ascent is vertical,
            // so the surface point is this (x, z), and landing
            // there only dives again. Build #373: DRIVE no longer
            // flies to shore for the user, so say so now and
            // leave the vehicle exactly as it is (flying or
            // diving, under the player's control) instead of
            // heading anywhere by itself. FLY-off still lands on
            // the water surface and drives there.
            if ((vc.IsDiving || vc.IsFlying)
                && !JumpGateSystem.IsInSpace
                && !CanLandHere(vc.transform.position))
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Can't land on water — fly to shore first", 2.5f);
                }
                return;
            }
            // Already grounded (and not mid-stall descent): the
            // vehicle is in manual drive mode already — the
            // autopilot cancel above is the whole job. No
            // pending sequence, so surface driving and hill
            // jumps never leave DRIVE lit waiting for a settle
            // that IsReadyToDock cannot see.
            if (!vc.IsFlying && !vc.IsDiving && !wasStalling)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Drive mode", 1.5f);
                }
                return;
            }
            drivePending = true;
            // A converted FLY-off descent is already landing:
            // driveLanded marks it, so a FLY takeover reads as
            // one and the touchdown shows "Drive mode".
            driveLanded = descentStarted;
            lastDriveVehicle = vc;
            UpdateDriveButton(true);
            if (HUD.IsCreated)
            {
                if (vc.IsDiving)
                {
                    HUD.Instance.ShowMessage("Surfacing, then driving", 2f);
                }
                else if (vc.IsFlying)
                {
                    HUD.Instance.ShowMessage("Landing, then driving", 2f);
                }
                else if (wasStalling)
                {
                    HUD.Instance.ShowMessage("Descending to drive — tap FLY to cancel", 2f);
                }
            }
        }

        // Build #373 (Jesse): DRIVE's land/surface-then-manual
        // sequence, one step per frame in the Update poll.
        // Diving: hold ASCEND (the same input as the ASCEND
        // button) until FollowDive surfaces the vehicle into
        // flight. Flying: BeginDriveDescent once (build #379 /
        // v371 — the slow descent to the ground), then wait for
        // the touchdown — driveLanded marks the landing, so a
        // player takeoff afterwards reads as a takeover and
        // cancels.
        // Grounded and settled (IsReadyToDock): done — control
        // is the player's, with NO autopilot engage, no dock
        // heading, and no takeoff. Cancels instead of fighting
        // the player: garage opens, vehicle switches / dies,
        // the player engages an explicit trip (AUTO / DEST /
        // KAHDOR / DOCK), or the context turns invalid
        // mid-sequence.
        private void UpdateDrivePending()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vc = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vc == null || vc != lastDriveVehicle || vc.Health <= 0f)
            {
                CancelDrivePending();
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                // Build #379 / v371: the sequence stands down,
                // but a running DRIVE descent still lands the
                // vehicle on the pad (StallFall exempts it from
                // the garage-open cancel) — no flight restore,
                // no plunge.
                CancelDrivePending();
                return;
            }
            if (MineGateway.IsUnderground
                || (JumpGateSystem.IsInSpace
                    && !SpaceEnvironment.IsOverMoonLandingPlain(vc.transform.position)))
            {
                CancelDrivePending(true);
                return;
            }
            // The player explicitly engaged a trip (AUTO / DEST /
            // KAHDOR / DOCK) while DRIVE was still landing —
            // their trip wins; DRIVE never engages one itself.
            if (vc.IsAutopilotActive)
            {
                // Build #379 / v371: the explicit trip wins and
                // DRIVE never engages one itself. No flight
                // restore here: the autopilot takes off itself
                // on an air leg (its waypoint rule) and drives
                // the descent down on a ground leg, so forcing
                // flight would only fight its route.
                CancelDrivePending();
                return;
            }
            if (vc.IsDiving)
            {
                driveAscendHeld = true;
                // A later landing is still ahead — reset the flag
                // so the flying branch below can ToggleFly once.
                driveLanded = false;
                return;
            }
            driveAscendHeld = false;
            if (vc.IsFlying)
            {
                // Drifted (or was steered) over open water before
                // the landing: DRIVE does not fly to shore and
                // does not land into a dive — stand down and
                // leave the vehicle flying under the player's
                // control, with the reason on screen.
                if (!JumpGateSystem.IsInSpace && !CanLandHere(vc.transform.position))
                {
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("Can't land on water — fly to shore first", 2.5f);
                    }
                    CancelDrivePending();
                    return;
                }
                if (!driveLanded)
                {
                    // Build #379 / v371 (Jesse): descend slowly
                    // to the ground first (BeginDriveDescent:
                    // flight off, ~5 m/s easing to a gentle
                    // touchdown, manual throttle/steering kept),
                    // then manual driving. If the descent cannot
                    // start (ToggleFly refused), stand down
                    // instead of waiting on a landing that will
                    // never happen.
                    if (!vc.BeginDriveDescent())
                    {
                        CancelDrivePending();
                        return;
                    }
                    driveLanded = true;
                }
                else
                {
                    // Flying again after DRIVE landed it — the
                    // player took off (FLY tap). Takeover wins.
                    CancelDrivePending();
                }
                return;
            }
            // Grounded: wait until settled on the surface, then
            // hand control back. No engage, no heading, no
            // takeoff — manual drive from here.
            // IsOnWaterSurface counts as settled too: a stall
            // landing on the water plane stands at WaterY while
            // GroundY answers the seabed, so IsReadyToDock alone
            // would wait forever there.
            if (!vc.IsReadyToDock && !vc.IsOnWaterSurface())
            {
                return;
            }
            bool landedToDrive = driveLanded;
            CancelDrivePending();
            if (landedToDrive && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Drive mode", 1.5f);
            }
        }

        // 2026-12-02 (build 35, Jesse): true when ToggleFly here
        // would land on something instead of diving — on the land
        // rect, or over a deck at or above the water (rig / bridge
        // at 6 m; the 200 m sky disc is over land anyway). Open
        // water and submerged pads (water station) are not landable:
        // FollowGround would settle toward the seabed and the dive
        // hook would throw the vehicle underwater.
        private bool CanLandHere(Vector3 pos)
        {
            if (!OceanBuilder.IsOutsideLandRect(pos))
            {
                return true;
            }
            float deckY;
            return OceanBuilder.TryDeckHeight(pos.x, pos.z, out deckY)
                && deckY >= OceanBuilder.WaterY;
        }

        private void CancelDrivePending()
        {
            CancelDrivePending(false);
        }

        // Build #379 / v371: restoreFlightIfDescending resumes
        // flying when the sequence stands down while its slow
        // descent is still running (the context turned invalid
        // mid-descent — mine / space away from the moon plain).
        // Completion, a FLY takeover
        // and a vehicle switch/death pass false: the first two
        // have no descent left to cancel, and a switched-away
        // vehicle's descent simply completes on its own.
        private void CancelDrivePending(bool restoreFlightIfDescending)
        {
            if (restoreFlightIfDescending && lastDriveVehicle != null)
            {
                lastDriveVehicle.CancelDriveDescentToFly();
            }
            drivePending = false;
            driveLanded = false;
            driveAscendHeld = false;
            lastDriveVehicle = null;
            UpdateDriveButton(false);
        }

        private void OnPauseTapped()
        {
            pausePressed = true;
            AudioManager.PlayClick();
        }

        private void OnCameraTapped()
        {
            AudioManager.PlayClick();
            if (cachedCamera == null)
            {
                cachedCamera = FindFirstObjectByType<ChaseCamera>();
            }
            if (cachedCamera != null)
            {
                // 2026-12-01 (Jesse): CAM always moves — it turns
                // free-look off first and then cycles (the guard used
                // to make CAM a silent no-op while LOOK was on).
                ChaseCamera.CameraMode before = cachedCamera.Mode;
                cachedCamera.NextCameraMode();
                if (cachedCamera.Mode != before && HUD.IsCreated)
                {
                    string modeName = cachedCamera.Mode == ChaseCamera.CameraMode.Cockpit
                        ? "Cockpit view"
                        : cachedCamera.Mode == ChaseCamera.CameraMode.HighRear
                            ? "Camera: High Rear"
                            : cachedCamera.Mode == ChaseCamera.CameraMode.VeryFar
                                ? "Camera: Very Far"
                                : cachedCamera.Mode == ChaseCamera.CameraMode.ChaseNear
                                    ? "Camera: Near"
                                    : "Camera: Far";
                    HUD.Instance.ShowMessage(modeName, 1.5f);
                }
            }
        }

        // 2026-12-06 (Jesse, build #180): the +/− zoom tap handlers
        // are GONE with the buttons — no replacement. Zoom stepping
        // by button is gone; LOOK pinch zoom still works.

        // 2026-11-29: LOOK tap toggles ChaseCamera free-look. The
        // button recolors immediately here and stays in sync via the
        // Update poll (the camera is the source of truth).
        private void OnLookTapped()
        {
            AudioManager.PlayClick();
            if (cachedCamera == null)
            {
                cachedCamera = FindFirstObjectByType<ChaseCamera>();
            }
            if (cachedCamera != null)
            {
                cachedCamera.SetFreeLook(!cachedCamera.FreeLookEnabled);
                UpdateLookButton(cachedCamera.FreeLookEnabled);
            }
        }

        // 2026-12-05 (build #138 — Jesse: 360 buttons): 360 H /
        // 360 V taps — start / cancel / switch the camera pan
        // (ChaseCamera.TogglePan360). Camera-only: the vehicle
        // keeps its course and the player keeps control. The
        // recolor follows the camera state via the Update poll
        // (same pattern as LOOK), so a pan that ends on its own
        // un-highlights the button without a tap.
        private void OnPan360HTapped()
        {
            AudioManager.PlayClick();
            if (cachedCamera == null)
            {
                cachedCamera = FindFirstObjectByType<ChaseCamera>();
            }
            if (cachedCamera != null)
            {
                cachedCamera.TogglePan360(false);
                UpdatePan360Buttons();
            }
        }

        private void OnPan360VTapped()
        {
            AudioManager.PlayClick();
            if (cachedCamera == null)
            {
                cachedCamera = FindFirstObjectByType<ChaseCamera>();
            }
            if (cachedCamera != null)
            {
                cachedCamera.TogglePan360(true);
                UpdatePan360Buttons();
            }
        }

        private void UpdatePan360Buttons()
        {
            bool hActive = cachedCamera != null && cachedCamera.IsPan360Active && !cachedCamera.IsPan360Vertical;
            bool vActive = cachedCamera != null && cachedCamera.IsPan360Active && cachedCamera.IsPan360Vertical;
            if (hActive != pan360HActive)
            {
                UpdatePan360Button(pan360HButton, hActive, ref pan360HActive);
            }
            if (vActive != pan360VActive)
            {
                UpdatePan360Button(pan360VButton, vActive, ref pan360VActive);
            }
        }

        private void UpdatePan360Button(Button button, bool active, ref bool flag)
        {
            flag = active;
            if (button == null)
            {
                return;
            }
            Color color = active ? LookActiveColor : LookIdleColor;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            button.colors = colors;
        }

        private void OnMissionsTapped()
        {
            AudioManager.PlayClick();
            if (HUD.IsCreated)
            {
                HUD.Instance.ToggleTrackerPanel();
            }
        }

        private void ResetJoystick()
        {
            JoystickSteer = 0f;
            JoystickThrottle = 0f;
            if (joystickKnobRect != null)
            {
                joystickKnobRect.anchoredPosition = Vector2.zero;
            }
        }

        internal void OnJoystickDown()
        {
            joystickDownTime = Time.time;
            joystickTouchMaxDeflection = 0f;
        }

        internal void OnJoystickDrag(Vector2 localPoint, float radius)
        {
            Vector2 value = localPoint / radius;
            joystickTouchMaxDeflection = Mathf.Max(
                joystickTouchMaxDeflection, value.magnitude);
            if (value.magnitude > 1f)
            {
                value = value.normalized;
            }
            if (value.magnitude < JoystickDeadZone)
            {
                JoystickSteer = 0f;
                JoystickThrottle = 0f;
                if (joystickKnobRect != null)
                {
                    joystickKnobRect.anchoredPosition = Vector2.zero;
                }
                return;
            }
            JoystickSteer = value.x;
            JoystickThrottle = value.y;
            if (joystickKnobRect != null)
            {
                // Knob travel stops with the knob's edge at the
                // ring's edge: radius minus half the knob (38 at
                // the GoF2 size), not the old hardcoded 30.
                float knobHalf = joystickKnobRect.sizeDelta.x * 0.5f;
                joystickKnobRect.anchoredPosition = value * (radius - knobHalf);
            }
        }

        internal void OnJoystickReleased()
        {
            float now = Time.time;
            bool isTap = now - joystickDownTime <= 0.25f
                && joystickTouchMaxDeflection < 0.35f;
            if (isTap && now - lastJoystickTapTime <= 0.35f)
            {
                lastJoystickTapTime = -10f;
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null
                    ? gameManager.PlayerVehicle : null;
                if (vehicle != null && vehicle.IsManualSpaceFlight)
                {
                    vehicle.RequestSpaceAutoLevel();
                }
            }
            else if (isTap)
            {
                lastJoystickTapTime = now;
            }
            else
            {
                lastJoystickTapTime = -10f;
            }
            ResetJoystick();
        }

        internal void OnFireChanged(bool held)
        {
            // 2026-12-02 (build #49): scheme fire behaviour.
            // GoF1 — one tap toggles auto-fire on/off (GoF1's own
            // fire button); holding never fires directly, the
            // auto-fire latch does the firing. GoF2 — double-tap
            // FIRE toggles auto-fire (GoF2's own rule); single taps
            // and holds fire normally, so the second tap of the
            // double-tap still fires while held.
            if (held && schemeFireTogglesAutoFire)
            {
                SetAutoFire(!autoFireOn);
                AudioManager.PlayClick();
                return;
            }
            if (held && schemeDoubleTapAutoFire)
            {
                float now = Time.time;
                if (now - lastFireDownTime < 0.35f)
                {
                    SetAutoFire(!autoFireOn);
                }
                lastFireDownTime = now;
            }
            FireHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        // 2026-12-07 (build #223, Jesse): SEC FIRE hold — the
        // secondary twin of OnFireChanged above, without any of
        // the scheme auto-fire behaviour (no tap-to-toggle, no
        // double-tap latch: this button only ever holds fire).
        // One click on hold-down, like FIRE.
        internal void OnSecondaryFireChanged(bool held)
        {
            SecondaryFireHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        /// <summary>2026-12-07 (build #239, Jesse): SEC TOGGLE tap
        /// — advances the default secondary to the NEXT fitted
        /// secondary in slot order, wrapping around (one fitted =
        /// stays on it). The tap sets the STORED default
        /// (WeaponLoadoutStore.SetDefaultSecondary), which bumps
        /// Version — the missile system's cycle re-syncs to the new
        /// default on the next trigger, so the next MISSILE tap /
        /// SEC FIRE hold tick fires the newly selected weapon. The
        /// label refreshes at once below (and the Update poll
        /// re-reads it anyway when the Version changes).
        /// v581 (Jesse, 2026-12-27): the cycle is
        /// WeaponLoadoutStore.CycleSecondarySlots for the
        /// CURRENT set — every fitted secondary appropriate
        /// to the current category/mode (Space/Sky/Ground/
        /// Underwater; Dune/mine read Ground), all-purpose
        /// included, purpose-mismatched excluded, no cap
        /// (unlimited secondaries). With no stored default
        /// the effective selection is the cycle's first
        /// (what the label shows and SEC FIRE starts at), so
        /// a tap advances from there and wraps through ALL
        /// of them back to the first. A toast names the
        /// pick and its place in the cycle ("Secondary
        /// 3/9: ...") so the full cycle is visible.</summary>
        private void OnSecToggleTapped()
        {
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            List<WeaponSlot> slots =
                WeaponLoadoutStore.CycleSecondarySlots(key);
            if (slots == null || slots.Count == 0)
            {
                return;
            }
            string current =
                WeaponLoadoutStore.GetDefaultSecondary(key);
            int idx = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].id == current)
                {
                    idx = i;
                    break;
                }
            }
            int nextIdx = (idx + 1) % slots.Count;
            string next = slots[nextIdx].id;
            WeaponLoadoutStore.SetDefaultSecondary(key, next);
            AudioManager.PlayClick();
            lastSecToggleDefaultId = null;
            UpdateSecToggleButton();
            if (HUD.IsCreated && HUD.Instance != null)
            {
                WeaponDef def = WeaponCatalogue.Find(next);
                HUD.Instance.ShowMessage("Secondary "
                    + (nextIdx + 1) + "/" + slots.Count + ": "
                    + (def != null ? def.Name : next)
                    + " (" + SlotEnvironments.Label(
                        SlotEnvironments.Current) + ")", 1.5f);
            }
        }

        /// <summary>2026-12-07 (build #239, Jesse): SEC TOGGLE
        /// poll — hides the button when no secondary is fitted
        /// and in GoF3 (same as FIRE / SEC FIRE), and keeps its
        /// label on the current default secondary's name. The
        /// label is re-read only when the default id or the
        /// loadout Version changes (fitting / unfitting / buying
        /// all bump Version, so a loadout change updates the
        /// label at once). Runs every frame from Update, after
        /// the IsVisible early return — like the FLY / LOOK polls.
        /// v581: reads the current set's cycle (see
        /// OnSecToggleTapped) and re-reads on vehicle / set /
        /// cycle-list change too, so switching mode re-filters
        /// at once; a stored default that is not in the new
        /// set's cycle falls back to that cycle's first.</summary>
        private void UpdateSecToggleButton()
        {
            if (secToggleButtonObj == null)
            {
                return;
            }
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            SlotEnvironment env = SlotEnvironments.Current;
            List<WeaponSlot> slots =
                WeaponLoadoutStore.CycleSecondarySlots(key, env);
            // 2026-12-25 (Jesse): shown in every scheme incl.
            // GoF3 — no function lost to a scheme.
            bool show = slots != null && slots.Count > 0;
            if (secToggleButtonObj.activeSelf != show)
            {
                secToggleButtonObj.SetActive(show);
            }
            if (!show)
            {
                lastSecToggleCycleIds = null;
                return;
            }
            string cycleIds = "";
            for (int i = 0; i < slots.Count; i++)
            {
                if (i > 0) cycleIds += "|";
                cycleIds += slots[i].id;
            }
            string defId = WeaponLoadoutStore.GetDefaultSecondary(key);
            if (defId == lastSecToggleDefaultId
                && WeaponLoadoutStore.Version == lastSecToggleVersion
                && key == lastSecToggleVehicleKey
                && env == lastSecToggleEnv
                && cycleIds == lastSecToggleCycleIds)
            {
                return;
            }
            lastSecToggleDefaultId = defId;
            lastSecToggleVersion = WeaponLoadoutStore.Version;
            lastSecToggleVehicleKey = key;
            lastSecToggleEnv = env;
            lastSecToggleCycleIds = cycleIds;
            string name = null;
            if (!string.IsNullOrEmpty(defId))
            {
                WeaponDef def = WeaponCatalogue.Find(defId);
                if (def != null)
                {
                    name = def.Name;
                }
            }
            if (string.IsNullOrEmpty(name) && slots.Count > 0)
            {
                WeaponDef first = WeaponCatalogue.Find(slots[0].id);
                if (first != null)
                {
                    name = first.Name;
                }
            }
            if (!string.IsNullOrEmpty(name))
            {
                SetSecToggleLabel(name);
            }
        }

        // 2026-12-08 (build #269 — Pirate bribe PAY/REFUSE
        // buttons): the buttons show only while the Pirate
        // world's bribe offer is pending (NpcSpawner.
        // PirateBribeOfferPending). The spawner clears the
        // pending flag on PAY, on REFUSE, and on timeout, so
        // the buttons hide on their own in all three cases.
        // Not in hideableButtons (see the field comment): a
        // hidden prompt would force a refusal on timeout.
        // Null-safe: the Pirate spawner is created by
        // NpcSpawner.EnsurePirate when the player enters the
        // Pirate world; before that InstanceFor returns null.
        // 2026-12-09 (build #307 — Pirate2 bribe fix): the
        // offer can also come from the Pirate2 spawner, so show
        // the buttons when either world has an offer pending.
        private void UpdatePirateBribeButtons()
        {
            bool show = false;
            // Build #403 / v395 (Jesse): show for a pending offer on
            // any pirate-tribute planet (current world), not just
            // Pirate/Pirate2.
            NpcSpawner currentSpawner =
                NpcSpawner.InstanceFor(GameManager.CurrentWorld);
            if (currentSpawner != null)
            {
                show = currentSpawner.PirateBribeOfferPending;
            }
            if (!show)
            {
                NpcSpawner pirateSpawner = NpcSpawner.InstanceFor(WorldId.Pirate);
                if (pirateSpawner != null)
                {
                    show = pirateSpawner.PirateBribeOfferPending;
                }
            }
            if (!show)
            {
                NpcSpawner pirate2Spawner = NpcSpawner.InstanceFor(WorldId.Pirate2);
                if (pirate2Spawner != null)
                {
                    show = pirate2Spawner.PirateBribeOfferPending;
                }
            }
            if (piratePayButton != null)
            {
                piratePayButton.gameObject.SetActive(show);
            }
            if (pirateRefuseButton != null)
            {
                pirateRefuseButton.gameObject.SetActive(show);
            }
        }

        /// <summary>2026-12-08 (build #262, Jesse): WINGMEN poll —
        /// hides the button when the player owns 0 wingmen (same
        /// pattern as SEC TOGGLE), gates it with !ButtonsHidden,
        /// and (build #416, Jesse: the button moved below USE,
        /// into the self-destruct dialog's NO row) hides it while
        /// that dialog is open, the same guard FISH has, so it
        /// can never cover the modal.
        /// (the same poll-gate convention as the other conditional
        /// buttons — the button is NOT in hideableButtons, so the
        /// hide can never fight the poll). Shows in all modes and
        /// all control schemes whenever wingmen are owned. Runs
        /// every frame from Update. Closing the popup here covers
        /// the 0-wingmen and HIDE BUTTONS cases; SetVisible(false)
        /// covers pause / garage / main menu / photo mode.</summary>
        private void UpdateWingmanButton()
        {
            if (wingmanButtonObj == null)
            {
                return;
            }
            bool show = !ButtonsHidden && selfDestructStep == 0
                && WingmanManager.HasWingmen;
            if (wingmanButtonObj.activeSelf != show)
            {
                wingmanButtonObj.SetActive(show);
            }
            if (!show)
            {
                CloseWingmanPopup();
            }
        }

        /// <summary>2026-12-08 (build #262, Jesse): WINGMEN tap —
        /// opens the command popup. A tap with no wingmen owned
        /// cannot happen (the button hides), but the guard reports
        /// instead of failing silently if it ever does.</summary>
        private void OnWingmanTapped()
        {
            AudioManager.PlayClick();
            OpenWingmanPopup();
        }

        private void OpenWingmanPopup()
        {
            if (!WingmanManager.HasWingmen)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("No wingmen", 1.5f);
                }
                return;
            }
            if (wingmanPopupObj == null)
            {
                // 2026-12-02 (Jesse): self-heal — the OpenDestPicker
                // shape: if BuildUI failed to build the popup, build
                // it on demand instead of refusing silently.
                if (wingmanPopupCanvasObj != null)
                {
                    Destroy(wingmanPopupCanvasObj);
                    wingmanPopupCanvasObj = null;
                    wingmanPopupObj = null;
                }
                try { BuildWingmanPopup(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildWingmanPopup failed on demand: "
                        + e.GetType().Name + ": " + e.Message);
                    Debug.LogException(e);
                }
            }
            if (wingmanPopupObj == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("WINGMEN unavailable", 1.5f);
                }
                return;
            }
            // One modal at a time — opening WINGMEN closes the other
            // pickers (the same CloseStep shape as OpenDestPicker).
            CloseStep(CloseDestPicker, "CloseDestPicker");
            CloseStep(CloseKahdorPicker, "CloseKahdorPicker");
            CloseStep(CloseGalaxyMap, "CloseGalaxyMap");
            CloseStep(LoadoutPanel.HideIfOpen, "LoadoutPanel.HideIfOpen");
            CloseStep(SkyRingCourse.ClosePopup, "SkyRingCourse.ClosePopup");
            RefreshWingmanPopup();
            wingmanPopupObj.SetActive(true);
            Debug.Log("[MobileControls] Wingman command popup opened");
        }

        private void CloseWingmanPopup()
        {
            if (wingmanPopupObj != null)
            {
                wingmanPopupObj.SetActive(false);
            }
            // The formation picker hangs off the WINGMEN popup —
            // closing the popup closes the picker with it, so no
            // orphan modal is left open over the HUD.
            CloseFormationPicker();
        }

        /// <summary>2026-12-08 (build #262, Jesse): refreshes the
        /// popup's live state on every open — the live wingman
        /// count ("Wingmen: N / 100"), the current order (also
        /// highlighted on its button below) and the current gun
        /// (also shown by the gun button's label, which is always
        /// the switch-to action for the OTHER gun — GoF2 shows
        /// only one gun command at a time).</summary>
        private void RefreshWingmanPopup()
        {
            if (wingmanCountText != null)
            {
                wingmanCountText.text = "Wingmen: " + WingmanManager.LiveCount
                    + " / " + WingmanOwnedCap;
            }
            WingmanOrder order = WingmanManager.CurrentOrder;
            if (wingmanOrderText != null)
            {
                wingmanOrderText.text = "Order: " + WingmanOrderName(order);
            }
            WingmanGun gun = WingmanManager.CurrentGun;
            if (wingmanGunText != null)
            {
                wingmanGunText.text = "Guns: " + (gun == WingmanGun.Laser ? "Laser" : "EMP");
            }
            if (wingmanGunLabel != null)
            {
                wingmanGunLabel.text = gun == WingmanGun.Laser
                    ? "Use EMP blaster" : "Use Laser";
            }
            // 2026-12-08 (build #263): the FORMATION row shows the
            // current formation, so the player can see it at a
            // glance — like the popup already shows the live wingman
            // count and the current order.
            if (wingmanFormationRowLabel != null)
            {
                wingmanFormationRowLabel.text = "FORMATION: "
                    + WingmanManager.FormationName(WingmanManager.CurrentFormation);
            }
            // Highlight the current order's button (gold); the
            // other two stay dark. The gun button is an action,
            // not a state, so it never highlights.
            SetWingmanCmdHighlight(wingmanFireAtWillButton,
                order == WingmanOrder.FireAtWill);
            SetWingmanCmdHighlight(wingmanAttackTargetButton,
                order == WingmanOrder.AttackMyTarget);
            SetWingmanCmdHighlight(wingmanSecureWaypointButton,
                order == WingmanOrder.SecureWaypoint);
        }

        private static string WingmanOrderName(WingmanOrder order)
        {
            if (order == WingmanOrder.AttackMyTarget)
            {
                return "Attack my target";
            }
            if (order == WingmanOrder.SecureWaypoint)
            {
                return "Secure next waypoint";
            }
            return "Fire at will";
        }

        private static void SetWingmanCmdHighlight(Button button, bool active)
        {
            if (button == null)
            {
                return;
            }
            Color color = active ? WingmanCmdActiveColor : WingmanCmdIdleColor;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            button.colors = colors;
        }

        /// <summary>2026-12-08 (build #262, Jesse): tapping a
        /// command issues it to ALL live wingmen at once (through
        /// WingmanManager) and closes the popup.</summary>
        private void OnWingmanOrderTapped(WingmanOrder order)
        {
            AudioManager.PlayClick();
            WingmanManager.IssueOrder(order);
            CloseWingmanPopup();
        }

        /// <summary>2026-12-08 (build #262, Jesse): tapping the
        /// gun button toggles the wingmen's guns (Laser ↔ EMP)
        /// and closes the popup. The button's label always names
        /// the gun being switched TO, so this is the inverse of
        /// the current gun.</summary>
        private void OnWingmanGunTapped()
        {
            AudioManager.PlayClick();
            WingmanManager.SetGun(WingmanManager.CurrentGun == WingmanGun.Laser
                ? WingmanGun.EMP : WingmanGun.Laser);
            CloseWingmanPopup();
        }

        /// <summary>2026-12-08 (build #263, Jesse): tapping the
        /// FORMATION row opens the formation picker (the second
        /// modal). The WINGMEN popup stays open underneath — the
        /// picker sits above it (sortingOrder 122 vs 121), and
        /// picking a formation returns to the WINGMEN popup so the
        /// player can also issue an order in the same visit.</summary>
        private void OnFormationRowTapped()
        {
            AudioManager.PlayClick();
            OpenFormationPicker();
        }

        private void OpenFormationPicker()
        {
            if (formationPickerObj == null)
            {
                if (formationPickerCanvasObj != null)
                {
                    Destroy(formationPickerCanvasObj);
                    formationPickerCanvasObj = null;
                }
                try { BuildFormationPicker(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildFormationPicker failed on demand: "
                        + e.GetType().Name + ": " + e.Message);
                    Debug.LogException(e);
                }
            }
            if (formationPickerObj == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("FORMATION unavailable", 1.5f);
                }
                return;
            }
            formationPickerObj.SetActive(true);
            Debug.Log("[MobileControls] Formation picker opened");
        }

        private void CloseFormationPicker()
        {
            if (formationPickerObj != null)
            {
                formationPickerObj.SetActive(false);
            }
        }

        /// <summary>2026-12-08 (build #263, Jesse): the formation
        /// picker — the second modal, listing the 7 formations with
        /// a one-line description each (design §2, from Jesse's
        /// screenshots). Same modal shape as the WINGMEN popup (own
        /// runtime canvas, dim fullscreen blocker, centred panel,
        /// title, X — tap outside = close and return to the WINGMEN
        /// popup). Panel 440x420, centred: title + 7 rows of 44 px
        /// with 4 px gaps. Each row shows the formation name (15 pt)
        /// and its description (12 pt, grey). Tapping a row sets
        /// the formation (free, instant — §4.3) and returns to the
        /// WINGMEN popup, refreshed so the FORMATION row shows the
        /// new formation. Own canvas at sortingOrder 122 (WINGMEN
        /// is 121), above the garage (100) and the hangar view (110).
        /// Built hidden; OpenFormationPicker shows it.</summary>
        private void BuildFormationPicker()
        {
            GameObject canvasGO = new GameObject("FormationPickerCanvas");
            canvasGO.transform.SetParent(transform, false);
            Canvas pickerCanvas = canvasGO.AddComponent<Canvas>();
            pickerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pickerCanvas.sortingOrder = 122;
            CanvasScaler pickerScaler = canvasGO.AddComponent<CanvasScaler>();
            pickerScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            pickerScaler.referenceResolution = new Vector2(1280f, 720f);
            pickerScaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            formationPickerCanvasObj = canvasGO;
            try
            {
                formationPickerObj = new GameObject("FormationPicker");
                formationPickerObj.transform.SetParent(canvasGO.transform, false);
                RectTransform pickerRect = formationPickerObj.AddComponent<RectTransform>();
                pickerRect.anchorMin = Vector2.zero;
                pickerRect.anchorMax = Vector2.one;
                pickerRect.offsetMin = Vector2.zero;
                pickerRect.offsetMax = Vector2.zero;

                // Dim blocker: taps outside the panel close the
                // picker and return to the WINGMEN popup.
                TryBuildChrome("FormationPicker blocker", () =>
                {
                    GameObject blockerObj = new GameObject("FormationPickerBlocker");
                    blockerObj.transform.SetParent(formationPickerObj.transform, false);
                    Image blockerImage = blockerObj.AddComponent<Image>();
                    blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
                    RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
                    blockerRect.anchorMin = Vector2.zero;
                    blockerRect.anchorMax = Vector2.one;
                    blockerRect.offsetMin = Vector2.zero;
                    blockerRect.offsetMax = Vector2.zero;
                    Button blockerButton = blockerObj.AddComponent<Button>();
                    blockerButton.onClick.AddListener(CloseFormationPicker);
                });

                // Centred panel.
                GameObject panelObj = new GameObject("FormationPickerPanel");
                panelObj.transform.SetParent(formationPickerObj.transform, false);
                Image panelImage = panelObj.AddComponent<Image>();
                panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
                RectTransform panelRect = panelObj.GetComponent<RectTransform>();
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.sizeDelta = new Vector2(440f, 420f);
                panelRect.anchoredPosition = Vector2.zero;

                // Title.
                TryBuildChrome("FormationPicker title", () =>
                {
                    Text titleText = CreateLabel(panelObj.transform, "FORMATION", 22);
                    RectTransform titleRect = titleText.rectTransform;
                    titleRect.anchorMin = new Vector2(0f, 1f);
                    titleRect.anchorMax = new Vector2(1f, 1f);
                    titleRect.pivot = new Vector2(0.5f, 1f);
                    titleRect.anchoredPosition = new Vector2(0f, -14f);
                    titleRect.sizeDelta = new Vector2(0f, 36f);
                });

                // X button, top-LEFT of the panel (the build #97
                // DEST picker rule: the top row's WORLD MAP button
                // sits where a top-right X would be).
                TryBuildChrome("FormationPicker close button", () =>
                {
                    Button closeButton = CreatePickerCloseButton(panelObj.transform, "FormationPickerClose");
                    RectTransform closeRect = closeButton.GetComponent<RectTransform>();
                    closeRect.anchorMin = new Vector2(0f, 1f);
                    closeRect.anchorMax = new Vector2(0f, 1f);
                    closeRect.pivot = new Vector2(0f, 1f);
                    closeRect.anchoredPosition = new Vector2(10f, -10f);
                    closeButton.onClick.AddListener(CloseFormationPicker);
                });

                // The 7 formation rows, top to bottom in picker
                // order: name (15 pt) + one-line description (12 pt,
                // grey). Each row is a 420x44 strip, 4 px gaps; the
                // first row starts 64 px below the panel top.
                WingmanFormation[] formations = new WingmanFormation[]
                {
                    WingmanFormation.Fingertip,
                    WingmanFormation.Route,
                    WingmanFormation.Echelon,
                    WingmanFormation.FightingWing,
                    WingmanFormation.LineAbreast,
                    WingmanFormation.FingerFour,
                    WingmanFormation.MissingMan,
                };
                for (int i = 0; i < formations.Length; i++)
                {
                    WingmanFormation formation = formations[i];
                    float y = -64f - i * 48f;
                    Button rowButton = CreateFormationPickerRow(
                        panelObj.transform, formation, y);
                    WingmanFormation captured = formation;
                    rowButton.onClick.AddListener(() => OnFormationPicked(captured));
                }

                formationPickerObj.SetActive(false);
            }
            catch (System.Exception)
            {
                if (formationPickerCanvasObj != null)
                {
                    Destroy(formationPickerCanvasObj);
                    formationPickerCanvasObj = null;
                }
                formationPickerObj = null;
                throw;
            }
        }

        /// <summary>Builds one formation picker row — a 420x44
        /// strip with the formation name (15 pt) on the first line
        /// and its one-line description (12 pt, grey) on the second.
        /// The current formation's row is highlighted gold (like the
        /// WINGMEN popup's current-order highlight); the others are
        /// dark. The row is rebuilt on every open (BuildFormationPicker
        /// runs on demand when the picker is null), so the highlight
        /// is always current.</summary>
        private Button CreateFormationPickerRow(Transform parent, WingmanFormation formation,
            float anchoredY)
        {
            GameObject go = new GameObject("FormationRow" + formation.ToString());
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            bool isCurrent = formation == WingmanManager.CurrentFormation;
            image.color = isCurrent ? WingmanCmdActiveColor : WingmanCmdIdleColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = isCurrent ? WingmanCmdActiveColor : WingmanCmdIdleColor;
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(420f, 44f);
            rect.anchoredPosition = new Vector2(0f, anchoredY);
            Text nameText = CreateLabel(go.transform,
                WingmanManager.FormationName(formation), 15);
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0f, 1f);
            nameRect.anchoredPosition = new Vector2(10f, -3f);
            nameRect.sizeDelta = new Vector2(-20f, 22f);
            nameText.alignment = TextAnchor.MiddleLeft;
            Text descText = CreateLabel(go.transform,
                WingmanManager.FormationDescription(formation), 12);
            descText.color = new Color(0.65f, 0.68f, 0.72f, 1f);
            RectTransform descRect = descText.rectTransform;
            descRect.anchorMin = new Vector2(0f, 1f);
            descRect.anchorMax = new Vector2(1f, 1f);
            descRect.pivot = new Vector2(0f, 1f);
            descRect.anchoredPosition = new Vector2(10f, -23f);
            descRect.sizeDelta = new Vector2(-20f, 18f);
            descText.alignment = TextAnchor.MiddleLeft;
            return button;
        }

        /// <summary>2026-12-08 (build #263, Jesse): tapping a
        /// formation sets it (free, instant — §4.3) and returns to
        /// the WINGMEN popup, refreshed so the FORMATION row shows
        /// the new formation. The squad reforms (§4.4) — wingmen
        /// fly to their new slots. The picker is destroyed so the
        /// next open rebuilds it with the new current-formation
        /// highlight.</summary>
        private void OnFormationPicked(WingmanFormation formation)
        {
            AudioManager.PlayClick();
            WingmanManager.SetFormation(formation);
            if (formationPickerCanvasObj != null)
            {
                Destroy(formationPickerCanvasObj);
                formationPickerCanvasObj = null;
            }
            formationPickerObj = null;
            RefreshWingmanPopup();
            Debug.Log("[MobileControls] Formation picked: "
                + WingmanManager.FormationName(formation));
        }

        /// <summary>Sets the SEC TOGGLE label to a secondary's
        /// name (build #239). One line when it fits the round
        /// fill; the longest names split across two lines (see
        /// SplitSecToggleName). The fill is 0.88 x the 84 px
        /// button and the layout checker allows text up to
        /// fill - 4 px (hud_layout_check.py check 4) — the same
        /// rule, measured here with the label's own
        /// preferredWidth, so the real in-game font decides.</summary>
        private void SetSecToggleLabel(string name)
        {
            if (secToggleLabel == null)
            {
                return;
            }
            secToggleLabel.text = name;
            float fillW = 84f * 0.88f;
            if (secToggleLabel.preferredWidth > fillW - 4f)
            {
                secToggleLabel.text = SplitSecToggleName(name);
            }
        }

        /// <summary>Splits a secondary name across two lines at
        /// the space that makes the widest line narrowest (build
        /// #239: "EMP Rocket Mk II" does not fit the 84 px round
        /// button on one line at 12 pt — "EMP" / "Rocket Mk II"
        /// does). Measured with the label's own preferredWidth
        /// per candidate line, so the real in-game font decides.
        /// Returns the name unchanged when it has no space to
        /// split at (no single-word secondary name exceeds the
        /// fill at 12 pt — the widest, "Tormentor", is ~55 px).</summary>
        private string SplitSecToggleName(string name)
        {
            if (secToggleLabel == null || string.IsNullOrEmpty(name))
            {
                return name;
            }
            int bestSplit = -1;
            float bestWidth = float.MaxValue;
            for (int i = 0; i < name.Length; i++)
            {
                if (name[i] != ' ')
                {
                    continue;
                }
                string first = name.Substring(0, i);
                string second = name.Substring(i + 1);
                secToggleLabel.text = first;
                float w1 = secToggleLabel.preferredWidth;
                secToggleLabel.text = second;
                float w2 = secToggleLabel.preferredWidth;
                float m = w1 > w2 ? w1 : w2;
                if (m < bestWidth)
                {
                    bestWidth = m;
                    bestSplit = i;
                }
            }
            if (bestSplit < 0)
            {
                return name;
            }
            return name.Substring(0, bestSplit) + "\n" + name.Substring(bestSplit + 1);
        }

        // Build #417 (Jesse): REAR / FRONT tap — REAR looks
        // behind the ship; the same button then reads FRONT
        // and tapping it returns to the default front view
        // (the camera mode underneath never changed).
        private void OnRearTapped()
        {
            AudioManager.PlayClick();
            if (cachedCamera == null)
            {
                cachedCamera = FindFirstObjectByType<ChaseCamera>();
            }
            if (cachedCamera != null)
            {
                cachedCamera.ToggleRearView();
                UpdateRearButton(cachedCamera.RearViewEnabled);
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        cachedCamera.RearViewEnabled
                            ? "Rear view — looking behind"
                            : "Front view", 1.5f);
                }
            }
        }

        private void UpdateRearButton(bool active)
        {
            rearButtonActive = active;
            if (rearButton == null)
            {
                return;
            }
            if (rearLabel != null)
            {
                rearLabel.text = active ? "FRONT" : "REAR";
            }
            Color color = active ? LookActiveColor : LookIdleColor;
            Image image = rearButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = rearButton.colors;
            colors.normalColor = color;
            rearButton.colors = colors;
        }

        /// <summary>2026-12-02 (build #49): GoF3's second stick.
        /// Vertical sets the speed fraction (up = faster / boost,
        /// down = slower / brake — GoF3's right stick), exactly
        /// like dragging the speed slider, and it stays where you
        /// leave it. Horizontal past ±0.6 fires a barrel roll
        /// (GoF3's left/right roll; Groundfire's roll is a single
        /// non-directional 360° spin), edge-triggered — re-arms
        /// once the stick comes back inside ±0.3. No dead zone:
        /// this is a position control (like the slider), not a
        /// steering stick — centre means half speed.</summary>
        internal void OnRightStickDrag(Vector2 localPoint, float radius)
        {
            Vector2 value = localPoint / radius;
            if (value.magnitude > 1f)
            {
                value = value.normalized;
            }
            OnSpeedSliderChanged((value.y + 1f) * 0.5f);
            if (Mathf.Abs(value.x) > 0.6f)
            {
                if (rightStickRollArmed)
                {
                    rollPressed = true;
                    rightStickRollArmed = false;
                }
            }
            else if (Mathf.Abs(value.x) < 0.3f)
            {
                rightStickRollArmed = true;
            }
            if (rightStickKnobRect != null)
            {
                float knobHalf = rightStickKnobRect.sizeDelta.x * 0.5f;
                rightStickKnobRect.anchoredPosition = value * (radius - knobHalf);
            }
        }

        internal void OnRightStickReleased()
        {
            // The speed fraction stays where the stick left it
            // (like the slider knob) — only the roll re-arms.
            rightStickRollArmed = true;
        }

        private void SyncRightStickKnob()
        {
            if (rightStickKnobRect == null || rightStickRingRect == null)
            {
                return;
            }
            float radius = rightStickRingRect.sizeDelta.x * 0.5f;
            float knobHalf = rightStickKnobRect.sizeDelta.x * 0.5f;
            float valueY = SpeedSliderFraction * 2f - 1f;
            rightStickKnobRect.anchoredPosition = new Vector2(0f, valueY * (radius - knobHalf));
        }

        internal void OnBrakeChanged(bool held)
        {
            BrakeHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        // 2026-11-30 (Jesse): STOP tap toggle — one press latches
        // the stop (the vehicle stays stopped); a second tap, or
        // any move / boost input (VehicleController), clears it.
        // The button recolors while latched, same pattern as AUTO.
        internal void OnStopTapped()
        {
            SetStopLatched(!StopLatched);
            AudioManager.PlayClick();
        }

        private void SetStopLatched(bool latched)
        {
            StopLatched = latched;
            UpdateStopButton(latched);
        }

        /// <summary>2026-11-30 (Jesse): clears the STOP latch from
        /// VehicleController when the player uses a move / boost
        /// control. Safe to call when the controls are not created
        /// or the latch is already off.</summary>
        public static void ClearStopLatch()
        {
            if (IsCreated)
            {
                Instance.SetStopLatched(false);
            }
        }

        private void UpdateStopButton(bool latched)
        {
            if (stopButton == null)
            {
                return;
            }
            Color color = latched ? StopActiveColor : StopIdleColor;
            Image image = stopButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = stopButton.colors;
            colors.normalColor = color;
            stopButton.colors = colors;
        }

        // 2026-12-01 (Jesse): AUTO FIRE tap — latches the primaries
        // on/off. While on, FireHeld reads true and VehicleWeapon
        // fires exactly as if FIRE were held (same aim, ranges,
        // garage / dialogue gates).
        internal void OnAutoFireTapped()
        {
            SetAutoFire(!autoFireOn);
            AudioManager.PlayClick();
        }

        private void SetAutoFire(bool on)
        {
            if (autoFireOn == on)
            {
                return;
            }
            autoFireOn = on;
            UpdateAutoFireButton(on);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(on
                    ? "Auto fire on — primaries fire automatically"
                    : "Auto fire off", 2f);
            }
        }

        /// <summary>2026-12-01 (Jesse): silent AUTO FIRE clear for
        /// the automatic off-conditions (garage open, vehicle
        /// destroyed / switched, controls hidden) — no toast, the
        /// player didn't tap anything. Safe to call when the
        /// button is null or the latch is already off.</summary>
        private void ClearAutoFireSilent()
        {
            if (!autoFireOn)
            {
                return;
            }
            autoFireOn = false;
            UpdateAutoFireButton(false);
        }

        private void UpdateAutoFireButton(bool on)
        {
            if (autoFireButton == null)
            {
                return;
            }
            Color color = on ? AutoFireActiveColor : AutoFireIdleColor;
            Image image = autoFireButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = autoFireButton.colors;
            colors.normalColor = color;
            autoFireButton.colors = colors;
        }

        // 2026-12-01 (Jesse): TURRET tap — flips the player's
        // fitted turret(s) on/off. The flag lives in
        // VehicleTurretSystem (the only consumer); the toast + the
        // button colour live here.
        internal void OnTurretTapped()
        {
            SetTurretEnabled(!VehicleTurretSystem.TurretEnabled);
            AudioManager.PlayClick();
        }

        private void SetTurretEnabled(bool on)
        {
            if (VehicleTurretSystem.TurretEnabled == on)
            {
                return;
            }
            VehicleTurretSystem.TurretEnabled = on;
            UpdateTurretButton(on);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(on ? "Turret on" : "Turret off", 2f);
            }
        }

        private void UpdateTurretButton(bool on)
        {
            turretButtonOn = on;
            if (turretButton == null)
            {
                return;
            }
            Color color = on ? TurretActiveColor : TurretIdleColor;
            Image image = turretButton.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = turretButton.colors;
            colors.normalColor = color;
            turretButton.colors = colors;
        }

        // v5: BOOST hold button.
        internal void OnBoostChanged(bool held)
        {
            BoostHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        // 2026-11-30 (Jesse): DIVE / ASCEND hold buttons — straight
        // vertical movement while diving (VehicleController reads
        // DiveHeld / AscendHeld via InputProvider; the buttons only
        // exist while diving, see the Update poll).
        internal void OnDiveChanged(bool held)
        {
            DiveHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        internal void OnAscendChanged(bool held)
        {
            AscendHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        // 2026-12-11 (build #337, Jesse): flight-pair hold
        // buttons. Build #342: PITCH UP / PITCH DOWN in the sky,
        // ALT UP / ALT DOWN in space (VehicleController reads the
        // raw AltitudeUpHeld / AltitudeDownHeld holds via
        // InputProvider and routes by environment; the buttons
        // only exist while flying, see the Update poll).
        internal void OnAltitudeUpChanged(bool held)
        {
            AltitudeUpHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        internal void OnAltitudeDownChanged(bool held)
        {
            AltitudeDownHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        // 2026-11-30 (Jesse): speed slider drag — writes the fraction
        // for the CURRENT mode (same resolution as the
        // SpeedSliderFraction getter, so dragging while flying sets
        // the fly value, while diving sets the dive value). The knob /
        // fill / label follow at once; the Update poll only re-syncs
        // when the mode changes under the knob.
        internal void OnSpeedSliderChanged(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle != null && vehicle.IsDiving)
            {
                speedSliderDive = fraction;
            }
            else if (vehicle != null && vehicle.IsFlying)
            {
                speedSliderFly = fraction;
            }
            else
            {
                speedSliderGround = fraction;
            }
            ApplySpeedSliderVisuals(fraction);
        }

        private void ApplySpeedSliderVisuals(float fraction)
        {
            lastSpeedSliderFraction = fraction;
            if (speedSliderFillRect != null)
            {
                speedSliderFillRect.sizeDelta = new Vector2(SpeedSliderWidth, SpeedSliderHeight * fraction);
            }
            if (speedSliderKnobRect != null)
            {
                speedSliderKnobRect.anchoredPosition = new Vector2(0f,
                    -SpeedSliderHeight * 0.5f + SpeedSliderHeight * fraction);
            }
            if (speedSliderLabel != null)
            {
                speedSliderLabel.text = Mathf.RoundToInt(fraction * 100f) + "%";
            }
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("TouchCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            touchCanvas = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Safe-area insets, converted from device pixels into canvas
            // (reference-resolution 1280x720) units so no control sits
            // under a notch / gesture bar.
            float safeLeft = Screen.safeArea.xMin / Screen.width * 1280f;
            float safeRight = (Screen.width - Screen.safeArea.xMax) / Screen.width * 1280f;
            float safeBottom = Screen.safeArea.yMin / Screen.height * 720f;
            float safeTop = (Screen.height - Screen.safeArea.yMax) / Screen.height * 720f;
            // 2026-12-02 (build #49): kept for the scheme layout —
            // ApplyControlScheme re-positions buttons with the same
            // insets BuildUI used.
            safeLeftInset = safeLeft;
            safeRightInset = safeRight;
            safeBottomInset = safeBottom;

            // ---- Virtual joystick, bottom-left (fixed) ----
            // Build #428 (Jesse): left stack down 30 px so
            // DEST is not at the ship-stats panel — DEST 512,
            // AUTODOCK 422 (build #440; AUTO until #439 moved
            // it above FLY), KAHDOR 332, LOCK 242, joystick 103
            // (10 px LOCK/joystick gap kept, joystick bottom
            // edge 14). Flight pair stays 452/362 (RADAR /
            // Space Commander TARGET clearance).
            // 2026-12-02 (Jesse): GoF2-sized — the ring is 178 px
            // across (GoF2's own stick is ~24.7% of screen height
            // in Jesse's GoF2 shots 187/188: ~230 px on a 945 px
            // tall screen; 0.247 x 720 = 178), knob 76 px in the
            // same proportion (60 x 178/140). 2026-12-04 (build
            // #97, Jesse): centre (safeLeft+29, safeBottom+133) —
            // the top edge (+222) keeps 10 px clear of LOCK's
            // bottom edge (+232). The drag radius comes
            // from the ring size at runtime (JoystickHandler), so
            // full deflection is still the ring edge — same
            // steering feel, bigger pad.
            GameObject ringObj = new GameObject("JoystickRing");
            ringObj.transform.SetParent(canvasObj.transform, false);
            Image ringImage = ringObj.AddComponent<Image>();
            // 2026-12-01 (Jesse): GoF2 joystick base — baked dark disc
            // + steel concentric rings; the sprite carries its own
            // alpha, so the tint stays white (the old 0.18 alpha
            // made the rings unreadable).
            ringImage.sprite = GoF2RoundButtonStyle.JoystickRing;
            ringImage.color = Color.white;
            ringImage.raycastTarget = true;
            joystickRingRect = ringObj.GetComponent<RectTransform>();
            joystickRingRect.anchorMin = new Vector2(0f, 0f);
            joystickRingRect.anchorMax = new Vector2(0f, 0f);
            joystickRingRect.pivot = new Vector2(0.5f, 0.5f);
            joystickRingRect.anchoredPosition = new Vector2(safeLeft + 44f, safeBottom + 103f);
            joystickRingRect.sizeDelta = new Vector2(178f, 178f);
            JoystickHandler joystick = ringObj.AddComponent<JoystickHandler>();
            joystick.owner = this;
            joystick.ringRect = joystickRingRect;

            GameObject knobObj = new GameObject("JoystickKnob");
            knobObj.transform.SetParent(ringObj.transform, false);
            Image knobImage = knobObj.AddComponent<Image>();
            // 2026-12-01 (Jesse): GoF2 joystick knob — baked blue
            // steel with four dark direction arrows.
            knobImage.sprite = GoF2RoundButtonStyle.JoystickKnob;
            knobImage.color = Color.white;
            knobImage.raycastTarget = false;
            joystickKnobRect = knobObj.GetComponent<RectTransform>();
            joystickKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            joystickKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            joystickKnobRect.sizeDelta = new Vector2(76f, 76f);
            joystickKnobRect.anchoredPosition = Vector2.zero;

            // 2026-12-02 (build #49): GoF3's SECOND stick — the
            // right-hand stick of Galaxy on Fire 3: Manticore
            // (left steers, right speeds up / slows down / rolls).
            // 120 px ring, 52 px knob (same proportions as the main
            // stick), centred at (600, 350): the right edge is a
            // full button grid with no 178 px hole, so the second
            // stick sits in the free space above the drive panel —
            // 48 px clear of DRIVE to the right, 16 px clear of the
            // self-destruct modal buttons below (hud_layout_check.py
            // verifies the GoF3 preset). (The +/− zoom buttons that
            // used to sit above it are gone — build #180.) Same GoF2
            // JoystickHandler with isRightStick set. Hidden by
            // default — the Update poll shows it only in the GoF3
            // preset (never HIDE BUTTONS, same as the main stick).
            GameObject rightRingObj = new GameObject("RightStickRing");
            rightRingObj.transform.SetParent(canvasObj.transform, false);
            Image rightRingImage = rightRingObj.AddComponent<Image>();
            rightRingImage.sprite = GoF2RoundButtonStyle.JoystickRing;
            rightRingImage.color = Color.white;
            rightRingImage.raycastTarget = true;
            rightStickRingRect = rightRingObj.GetComponent<RectTransform>();
            rightStickRingRect.anchorMin = new Vector2(0f, 0f);
            rightStickRingRect.anchorMax = new Vector2(0f, 0f);
            rightStickRingRect.pivot = new Vector2(0.5f, 0.5f);
            rightStickRingRect.anchoredPosition = new Vector2(safeLeft + 600f, safeBottom + 350f);
            rightStickRingRect.sizeDelta = new Vector2(120f, 120f);
            JoystickHandler rightStick = rightRingObj.AddComponent<JoystickHandler>();
            rightStick.owner = this;
            rightStick.ringRect = rightStickRingRect;
            rightStick.isRightStick = true;

            GameObject rightKnobObj = new GameObject("RightStickKnob");
            rightKnobObj.transform.SetParent(rightRingObj.transform, false);
            Image rightKnobImage = rightKnobObj.AddComponent<Image>();
            rightKnobImage.sprite = GoF2RoundButtonStyle.JoystickKnob;
            rightKnobImage.color = Color.white;
            rightKnobImage.raycastTarget = false;
            rightStickKnobRect = rightKnobObj.GetComponent<RectTransform>();
            rightStickKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            rightStickKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            rightStickKnobRect.sizeDelta = new Vector2(52f, 52f);
            rightStickKnobRect.anchoredPosition = Vector2.zero;
            rightRingObj.SetActive(false);

            // 2026-11-30: LOCK + AUTO (tap, 64 px). LOCK sits
            // above the joystick on the left edge — the left
            // thumb owns it, same as the stick. 2026-12-04
            // (build #97, Jesse): left column at safeLeft+29 —
            // LOCK centre +242, 10 px clear of the stick (top
            // edge +222) and of the top-left stats panel. LOCK
            // cycles the NPC target lock (nearest first, past
            // the last clears — red while a lock holds); AUTO
            // cycles the station lock and engages the autopilot
            // (blue while engaged). Editor keys T / Y live in
            // InputProvider.
            // Build #439 (Jesse: "Can we put auto pilot above
            // fly?"): AUTO (renamed AUTOPILOT in build #441,
            // Jesse: "Auto on the right to AutoPilot") moves
            // from the left column (29,422)
            // to directly above FLY on the right edge — centre
            // (1212,520), 84x80 after the BRAKE floor, 10 px
            // above FLY's top edge (470), same right-edge anchor
            // as FLY so the pair tracks safe-area insets
            // together. A move, not a duplicate: the left-column
            // spot between DEST (512) and KAHDOR (332) held
            // nothing until build #440 (Jesse: "Change the Auto
            // on the left to AutoDock") moved AUTODOCK into it.
            // The spot above FLY was the MISSIONS tracker
            // panel's right end, so HUD.cs shifts that panel
            // 108 px left (right edge 1160, 10 px clear of AUTO)
            // at its full 440 width — no mission row or Abandon
            // button is covered. See hud_layout_check.py.
            lockButton = CreateTapButton("LockButton", "LOCK", 64f);
            RectTransform lockRect = lockButton.GetComponent<RectTransform>();
            schemeLockRect = lockRect;
            lockRect.anchorMin = new Vector2(0f, 0f);
            lockRect.anchorMax = new Vector2(0f, 0f);
            lockRect.anchoredPosition = new Vector2(safeLeft + 29f, safeBottom + 242f);
            lockButton.onClick.AddListener(OnLockTapped);
            FitButtonToLabel(lockButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(lockButton.gameObject, RimRed);
            AddCrosshairTicks(lockButton.gameObject, RimRed);

            // Build #441 (Jesse: "Auto on the right to
            // AutoPilot"): label two-line AUTO / PILOT at
            // 16 pt (widest line ~47.1 px in the 73.9 px
            // round fill, like AUTO / DOCK on the left).
            // One line would either touch the ring (14 pt,
            // ~80.6 px) or grow the button into the
            // MISSIONS tracker panel (18 pt, ~103.7 px +
            // pad); the fit cap 84 keeps the 84x80 rect.
            autoButton = CreateTapButton("AutoButton", "AUTO\nPILOT", 64f);
            RectTransform autoRect = autoButton.GetComponent<RectTransform>();
            autoRect.anchorMin = new Vector2(1f, 0.5f);
            autoRect.anchorMax = new Vector2(1f, 0.5f);
            autoRect.anchoredPosition = new Vector2(-(safeRight + 68f), 160f);
            autoButton.onClick.AddListener(OnAutoTapped);
            Text autoLabel = autoButton.GetComponentInChildren<Text>();
            if (autoLabel != null)
            {
                autoLabel.fontSize = 16;
            }
            FitButtonToLabel(autoButton.gameObject, 84f, ButtonLabelPad);
            SetRimColor(autoButton.gameObject, RimCyan);

            // 2026-12-11 (build #337 — Jesse: "an altitude up and
            // altitude down button for flying in sky or space, put
            // vertically stacked to the right of Auto & Kahdor
            // buttons"): upper button (centre (123,452), right of
            // where AUTODOCK sits since build #440; AUTO sat
            // there until build #439 moved it above FLY)
            // and lower button (centre (123,362), right of
            // KAHDOR), both 84x80 hold buttons in the same dark
            // round / chrome-rim style as the rest of the HUD,
            // 10 px clear of the left column (its right edge is
            // x 71, theirs starts at x 81) and 10 px apart
            // vertically. Build #342: labels switch by environment
            // — PITCH UP / PITCH DOWN in the sky (built with those
            // labels), ALT UP / ALT DOWN in space (Update poll).
            // Two-line labels at 16 pt; widest lines "PITCH"
            // (48.0 px) and "DOWN" (50.7 px) both sit inside the
            // 73.9 px round fill, so the text never touches the
            // ring in either environment. Sky-blue fill + rim, the
            // flight family. Flight-only: they start hidden and
            // the Update poll shows them only while flying in the
            // sky or space. In the GoF2 / Space Commander schemes
            // the pair shifts one row up
            // (ApplySchemeButtonPositions) so the lower button
            // never covers BRAKE / TARGET at (204,340).
            altitudeUpButtonObj = CreateHoldButton("AltitudeUpButton", "PITCH\nUP", 64f,
                new Color(0.10f, 0.30f, 0.55f, 0.85f), 16);
            RectTransform altitudeUpRect = altitudeUpButtonObj.GetComponent<RectTransform>();
            schemeAltitudeUpRect = altitudeUpRect;
            altitudeUpRect.anchorMin = new Vector2(0f, 0f);
            altitudeUpRect.anchorMax = new Vector2(0f, 0f);
            altitudeUpRect.anchoredPosition = new Vector2(safeLeft + 123f, safeBottom + 452f);
            HoldButtonHandler altitudeUpHold = altitudeUpButtonObj.AddComponent<HoldButtonHandler>();
            altitudeUpHold.onHoldChanged = OnAltitudeUpChanged;
            SetRimColor(altitudeUpButtonObj, RimSkyBlue);
            altitudeUpLabel = altitudeUpButtonObj.GetComponentInChildren<Text>();
            altitudeUpButtonObj.SetActive(false);

            altitudeDownButtonObj = CreateHoldButton("AltitudeDownButton", "PITCH\nDOWN", 64f,
                new Color(0.10f, 0.30f, 0.55f, 0.85f), 16);
            RectTransform altitudeDownRect = altitudeDownButtonObj.GetComponent<RectTransform>();
            schemeAltitudeDownRect = altitudeDownRect;
            altitudeDownRect.anchorMin = new Vector2(0f, 0f);
            altitudeDownRect.anchorMax = new Vector2(0f, 0f);
            altitudeDownRect.anchoredPosition = new Vector2(safeLeft + 123f, safeBottom + 362f);
            HoldButtonHandler altitudeDownHold = altitudeDownButtonObj.AddComponent<HoldButtonHandler>();
            altitudeDownHold.onHoldChanged = OnAltitudeDownChanged;
            SetRimColor(altitudeDownButtonObj, RimSkyBlue);
            altitudeDownLabel = altitudeDownButtonObj.GetComponentInChildren<Text>();
            altitudeDownButtonObj.SetActive(false);

            // 2026-12-02 (Jesse): DIVE + ASCEND are 84x80 now (the
            // BRAKE floor). 2026-12-04 (build #97, Jesse): both
            // moved right 94 px — at the old spots they would
            // overlap the new left column (AUTO at (29, 452)).
            // 2026-12-08 (build #274, Jesse): moved to the left
            // of TURRET — but the pair split (DIVE (856, 430) in
            // TURRET's row, ASCEND (746, 520) in the top strip)
            // because same-row side-by-side did not fit (PAY
            // blocks it) and the stack cell is USE's now (build
            // #272). 2026-12-08 (build #274 REVISED, Jesse
            // 12:23 EST): "Put dive and ascend above drive
            // button in a row" — the split placement is
            // SUPERSEDED. The exact spot directly above DRIVE
            // (pair centred on DRIVE's column, y 480..560) is
            // blocked: it sits fully inside the tracker panel
            // (x 828..1268, y 468..636) and would cover the
            // mission rows. The only other x at that height,
            // the SONAR-to-tracker gap, is 163.4 px while the
            // pair needs 178 px. So the pair takes the closest
            // valid spot above DRIVE: a row in the top strip,
            // DIVE (682, 652) / ASCEND (776, 652) — bottom edge
            // 10 px clear of SONAR's top (602), right edge 10 px
            // clear of the tracker panel's left edge (828) and
            // 19 px clear of WORLD MAP (837). Both are
            // right-anchored now, like TURRET, so the gaps
            // survive safe-area insets. Both at the dive cruise
            // speed, both dive-only: they start hidden and the
            // Update poll shows them only while the player
            // vehicle is diving. Editor keys X / C live in
            // InputProvider.
            // 2026-12-11 (build #347 — Jesse: "have dive and
            // ascend buttons show up in the same placement as
            // pitch up or down when underwater"): the top-strip
            // placement above is SUPERSEDED. The pair moves
            // into the flight-pair stack right of AUTO /
            // KAHDOR — ASCEND on top (centre (123,452), the
            // PITCH UP / ALT UP spot), DIVE below (centre
            // (123,362), the PITCH DOWN / ALT DOWN spot) — up
            // = top, down = bottom, same 84x80 size. The
            // Update polls make the pairs mutually exclusive
            // (ASCEND/DIVE only while diving, PITCH/ALT only
            // while flying and not diving), so the stack shows
            // exactly one pair per environment and the old
            // spot holds nothing. In the GoF2 / Space
            // Commander schemes the pair shifts one row up
            // with the flight pair
            // (ApplySchemeButtonPositions), so DIVE never
            // covers BRAKE / TARGET at (204,340) either.
            // Wiring is unchanged: same objects, same
            // OnDiveChanged / OnAscendChanged holds, same
            // dive-only poll (Void / Mars still excluded).
            // Labels: "ASCEND" 66.7 px at 16 pt and "DIVE"
            // 42.0 px at 18 pt both sit inside the 73.9 px
            // round fill (hud_layout_check.py verifies).
            ascendButtonObj = CreateHoldButton("AscendButton", "ASCEND", 64f,
                new Color(0.05f, 0.65f, 0.55f, 0.85f), 16);
            RectTransform ascendRect = ascendButtonObj.GetComponent<RectTransform>();
            schemeAscendRect = ascendRect;
            ascendRect.anchorMin = new Vector2(0f, 0f);
            ascendRect.anchorMax = new Vector2(0f, 0f);
            ascendRect.anchoredPosition = new Vector2(safeLeft + 123f, safeBottom + 452f);
            HoldButtonHandler ascendHold = ascendButtonObj.AddComponent<HoldButtonHandler>();
            ascendHold.onHoldChanged = OnAscendChanged;
            ascendButtonObj.SetActive(false);

            diveButtonObj = CreateHoldButton("DiveButton", "DIVE", 64f,
                new Color(0.05f, 0.35f, 0.65f, 0.85f), 18);
            RectTransform diveRect = diveButtonObj.GetComponent<RectTransform>();
            schemeDiveRect = diveRect;
            diveRect.anchorMin = new Vector2(0f, 0f);
            diveRect.anchorMax = new Vector2(0f, 0f);
            diveRect.anchoredPosition = new Vector2(safeLeft + 123f, safeBottom + 362f);
            HoldButtonHandler diveHold = diveButtonObj.AddComponent<HoldButtonHandler>();
            diveHold.onHoldChanged = OnDiveChanged;
            diveButtonObj.SetActive(false);

            // 2026-11-30 (Jesse): DEST — GoF2-style destination
            // picker, tap button at the top of the left column.
            // 2026-12-04 (build #97, Jesse): left column at
            // safeLeft+29 — DEST centre +542 (spans +502..+582),
            // 30 px clear of the stats panel (bottom edge +612).
            // Tap = open the popup listing every place the
            // autopilot can take you (stations nearest-first +
            // Jumpgate, GoF2's popup); tap again = close it. The
            // popup itself is built at the end of BuildUI (it
            // needs the canvas first).
            destButton = CreateTapButton("DestButton", "DEST", 64f);
            RectTransform destRect = destButton.GetComponent<RectTransform>();
            destRect.anchorMin = new Vector2(0f, 0f);
            destRect.anchorMax = new Vector2(0f, 0f);
            destRect.anchoredPosition = new Vector2(safeLeft + 29f, safeBottom + 512f);
            destButton.onClick.AddListener(OnDestTapped);
            FitButtonToLabel(destButton.gameObject, 76f, ButtonLabelPad);
            SetRimColor(destButton.gameObject, RimGold);

            // 2026-12-01 (Jesse): DOCK — tap button in the
            // bottom-left cluster (2026-12-04, build #97, Jesse):
            // centre (safeLeft+185, safeBottom+160), beside LOOK
            // and USE, clear of the joystick (right edge +133).
            // 2026-12-06 (build #172, Jesse): the whole
            // bottom-left cluster moves 15 px right (joystick
            // +44, DOCK / CAM +185, LOOK / 360 H +279,
            // USE / 360 V +373) — the 10 px gaps inside the
            // cluster are unchanged.
            // Tap = dock at a hangar: already down on the pad
            // inside a garage zone, the garage opens at once;
            // otherwise the autopilot flies / drives / dives to
            // the nearest reachable garage and docks on arrival
            // (TargetLockSystem.DockNearestGarage — the same
            // EngageStation path AUTO / DEST use). Teal rim (build
            // #97) + teal-green idle tint so it reads apart from
            // the other dark buttons.
            dockButton = CreateTapButton("DockButton", "DOCK", 64f);
            RectTransform dockRect = dockButton.GetComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(0f, 0f);
            dockRect.anchorMax = new Vector2(0f, 0f);
            dockRect.anchoredPosition = new Vector2(safeLeft + 185f, safeBottom + 160f);
            Image dockImage = dockButton.GetComponent<Image>();
            if (dockImage != null)
            {
                dockImage.color = DockIdleColor;
            }
            ColorBlock dockColors = dockButton.colors;
            dockColors.normalColor = DockIdleColor;
            dockColors.highlightedColor = DockActiveColor;
            dockButton.colors = dockColors;
            dockButton.onClick.AddListener(OnDockTapped);
            FitButtonToLabel(dockButton.gameObject, 76f, ButtonLabelPad);
            SetRimColor(dockButton.gameObject, RimTeal);

            // ---- FIRE (hold, ~90 px) + BRAKE (hold, ~80 px), bottom-right ----
            GameObject fireObj = CreateHoldButton("FireButton", "FIRE", 90f,
                new Color(0.85f, 0.20f, 0.12f, 0.85f), 22);
            RectTransform fireRect = fireObj.GetComponent<RectTransform>();
            fireButtonObj = fireObj;
            schemeFireRect = fireRect;
            fireRect.anchorMin = new Vector2(1f, 0f);
            fireRect.anchorMax = new Vector2(1f, 0f);
            fireRect.anchoredPosition = new Vector2(-(safeRight + 55f), safeBottom + 50f);
            HoldButtonHandler fireHold = fireObj.AddComponent<HoldButtonHandler>();
            fireHold.onHoldChanged = OnFireChanged;

            // 2026-12-07 (build #223, Jesse): SEC FIRE — hold
            // button, 84x80, directly above FIRE in the same
            // bottom-right column (centre (1225, 150) in the
            // layout script's 1280x720 coords; code anchor
            // (-(safeRight + 55), safeBottom + 150)): 15 px clear
            // of FIRE's top edge (+95) and 16 px clear of AUTO
            // FIRE's bottom edge (+206, as the checker models
            // the strip), clear of BOOST / STOP / TARGET /
            // SELF-DESTRUCT. Held = fire the FITTED secondary
            // repeatedly (2 s cooldown paces it); nothing fitted
            // = nothing (no toast, no error). Label "SEC FIRE"
            // at 14 pt (64.6 px in the 73.9 px round fill — it
            // does not fit at FIRE's 22 pt). Warm orange-red
            // fill, red-orange rim — the secondary family, same
            // rim as MISSILE. No auto-fire latch on this one.
            // Stays visible with FIRE when buttons are hidden
            // (not in hideableButtons) and hides in GoF3 with
            // FIRE (same block as fireButtonObj below).
            GameObject secFireObj = CreateHoldButton("SecFireButton", "SEC FIRE", 84f,
                new Color(0.85f, 0.38f, 0.10f, 0.85f), 14);
            RectTransform secFireRect = secFireObj.GetComponent<RectTransform>();
            secFireButtonObj = secFireObj;
            secFireRect.anchorMin = new Vector2(1f, 0f);
            secFireRect.anchorMax = new Vector2(1f, 0f);
            secFireRect.anchoredPosition = new Vector2(-(safeRight + 55f), safeBottom + 150f);
            HoldButtonHandler secFireHold = secFireObj.AddComponent<HoldButtonHandler>();
            secFireHold.onHoldChanged = OnSecondaryFireChanged;
            FitButtonToLabel(secFireObj, 92f, ButtonLabelPad);
            SetRimColor(secFireObj, RimRedOrange);

            // 2026-12-07 (build #239, Jesse): SEC TOGGLE — tap
            // button that picks the default secondary, directly
            // left of SEC FIRE in the same row (centre (1128, 146)
            // in the layout script's 1280x720 coords; code anchor
            // (-(safeRight + 152), safeBottom + 146)): 13 px clear
            // of SEC FIRE to the right and of SELF-DESTRUCT to the
            // left, 20 px clear of BOOST above, 20 px clear of STOP
            // below, 3 px clear of the boost bar (189). The spot
            // DIRECTLY above SEC FIRE is AUTO FIRE's — the FIRE
            // column is packed end to end (FIRE / SEC FIRE / AUTO
            // FIRE / TARGET / FLY), so no 84x80 button fits there
            // without moving one; this is the nearest legal spot,
            // at SEC FIRE's height in the BOOST / MISSILE column.
            // Same size (84x80), same warm orange-red fill and
            // red-orange rim as SEC FIRE. Label = the current
            // default secondary's name at 12 pt (the longest names
            // — "EMP Rocket Mk II" — split across two lines; see
            // SetSecToggleLabel). One secondary fitted = the label
            // shows it and a tap stays on it. Hidden when no
            // secondary is fitted and in GoF3 with FIRE (the Update
            // poll owns the fitted check, the scheme method owns
            // GoF3). The build label is the widest one-line
            // secondary name ("Mamba EMP", 69.4 px at 12 pt) so
            // the fit is proven against the worst case; the Update
            // poll replaces it at once.
            Button secToggleButtonLocal = CreateTapButton("SecToggleButton", "Mamba EMP", 84f);
            secToggleButton = secToggleButtonLocal;
            secToggleButtonObj = secToggleButtonLocal.gameObject;
            RectTransform secToggleRect = secToggleButtonObj.GetComponent<RectTransform>();
            secToggleRect.anchorMin = new Vector2(1f, 0f);
            secToggleRect.anchorMax = new Vector2(1f, 0f);
            secToggleRect.anchoredPosition = new Vector2(-(safeRight + 152f), safeBottom + 146f);
            // SEC FIRE's fill, not the tap default dark fill.
            Image secToggleImage = secToggleButtonObj.GetComponent<Image>();
            if (secToggleImage != null)
            {
                secToggleImage.color = new Color(0.85f, 0.38f, 0.10f, 0.85f);
            }
            ColorBlock secToggleColors = secToggleButtonLocal.colors;
            secToggleColors.normalColor = new Color(0.85f, 0.38f, 0.10f, 0.85f);
            secToggleColors.highlightedColor = new Color(0.95f, 0.55f, 0.20f, 0.90f);
            secToggleColors.pressedColor = new Color(0.95f, 0.55f, 0.10f, 0.90f);
            secToggleButtonLocal.colors = secToggleColors;
            secToggleLabel = secToggleButtonObj.GetComponentInChildren<Text>();
            if (secToggleLabel != null)
            {
                // 12 pt: the longest secondary names fit the
                // 73.9 px round fill on one line, or split across
                // two (SetSecToggleLabel); at 14 pt "EMP Rocket"
                // alone is already at the limit.
                secToggleLabel.fontSize = 12;
            }
            // Cap 84: the button must never grow into the 13 px
            // gaps to SEC FIRE / SELF-DESTRUCT.
            FitButtonToLabel(secToggleButtonObj, 84f, ButtonLabelPad);
            SetRimColor(secToggleButtonObj, RimRedOrange);
            secToggleButtonLocal.onClick.AddListener(OnSecToggleTapped);

            // 2026-12-01 (Jesse): AUTO FIRE — tap toggle, 90x36,
            // directly above FIRE in the same bottom-right column
            // (x right 23–113, y 160–240 from the bottom): 10 px
            // clear of FIRE's top edge (+150) and 10 px clear of
            // the TARGET strip's bottom edge (+250). 2026-12-02
            // (Jesse): the BRAKE floor made it 90x80 (a round
            // button now, not a strip) and moved it up (centre
            // +178 -> +200) so its bottom edge (+160) keeps 10 px
            // clear of FIRE's top edge; its centre sits 2 px right
            // of FIRE's (x right 68, was 70) so its left edge keeps
            // 10 px clear of BOOST (90.4 px wide from its label).
            // = primaries keep firing hands-off; one tap again =
            // off. Bright orange-red while on (FIRE's colour
            // family), dark while off — same toggle language as
            // AUTODOCK / STOP. Editor key G lives in InputProvider.
            autoFireButton = CreateTapButton("AutoFireButton", "AUTO FIRE", 90f);
            RectTransform autoFireRect = autoFireButton.GetComponent<RectTransform>();
            autoFireRect.anchorMin = new Vector2(1f, 0f);
            autoFireRect.anchorMax = new Vector2(1f, 0f);
            // CreateTapButton is square — 90x90 by default; this
            // toggle is a 36 px strip above FIRE.
            autoFireRect.sizeDelta = new Vector2(90f, 36f);
            // 2026-12-01 (Jesse): GoF2 strip pair, not the round pair.
            GoF2RoundButtonStyle.SetStrip(autoFireButton.gameObject);
            autoFireRect.anchoredPosition = new Vector2(-(safeRight + 46f), safeBottom + 246f);
            Text autoFireLabel = autoFireButton.GetComponentInChildren<Text>();
            if (autoFireLabel != null)
            {
                // "AUTO FIRE" at the tap default 18 pt is ~88 px wide
                // in a 90 px button — 14 pt fits it on one line.
                autoFireLabel.fontSize = 14;
            }
            // 2026-12-02 (Jesse): full 16 px pad, not the strip
            // 12 — as a round 90x80 button the label (74.4 px)
            // needs the wider pad to clear the ring (90.4 px).
            FitButtonToLabel(autoFireButton.gameObject, 92f, ButtonLabelPad);
            SetRimColor(autoFireButton.gameObject, RimOrangeRed);
            autoFireButton.onClick.AddListener(OnAutoFireTapped);
            UpdateAutoFireButton(false);

            GameObject brakeObj = CreateHoldButton("BrakeButton", "BRAKE", 80f,
                new Color(0.95f, 0.65f, 0.10f, 0.85f), 20);
            RectTransform brakeRect = brakeObj.GetComponent<RectTransform>();
            schemeBrakeRect = brakeRect;
            brakeRect.anchorMin = new Vector2(1f, 0f);
            brakeRect.anchorMax = new Vector2(1f, 0f);
            brakeRect.anchoredPosition = new Vector2(-(safeRight + 248f), safeBottom + 50f);
            HoldButtonHandler brakeHold = brakeObj.AddComponent<HoldButtonHandler>();
            brakeHold.onHoldChanged = OnBrakeChanged;
            // 2026-12-01: whole BOOST / MISSILE column sits 12 px
            // further left than before (centre x right 168, was
            // 180) so label-grown BRAKE / BOOST / MISSILE keep
            // ~10 px clear of the STOP column on the left and FIRE
            // on the right. 2026-12-02 (Jesse): BRAKE is the
            // minimum every gameplay button is sized to — 84x80
            // as built (83.8 wide from its label fit, floored to
            // 84). Cap: BRAKE may grow to 86 px wide.
            FitButtonToLabel(brakeObj, 86f, ButtonLabelPad);

            // Build #417 (Jesse): REAR / FRONT — rear camera
            // view toggle in every scheme (the old GoF2-only
            // button sat on BRAKE's home spot and only jumped to
            // HighRear; BRAKE's GoF2 left-column move stays).
            // Build #424 (Jesse: "the rear button should be
            // somewhere near the bottom"): centre (467,160),
            // 84x80, right of VORTEX (373,160) in the bottom
            // cluster row (DOCK / LOOK / VORTEX / REAR), 10 px
            // gap to VORTEX, 10 px below the radar/sonar panel
            // bottom (210) and the stunt option rows (cy 250),
            // 34 px above the CAM / 360 row (top 86). Its
            // top-right corner overlaps the drive panel's
            // top-left corner in the shield layout and the
            // garage prompt's left edge — buttons draw above
            // both, same class as VORTEX over the garage
            // prompt; no button covers another button. Tap
            // REAR = look behind the ship; the button then
            // reads FRONT and tapping it returns to the
            // default front view. Poll-owned visibility (NOT
            // in hideableButtons).
            rearButton = CreateTapButton("RearButton", "REAR", 84f);
            RectTransform rearRect = rearButton.GetComponent<RectTransform>();
            rearRect.anchorMin = new Vector2(0f, 0f);
            rearRect.anchorMax = new Vector2(0f, 0f);
            rearRect.sizeDelta = new Vector2(84f, 80f);
            rearRect.anchoredPosition =
                new Vector2(safeLeft + 467f, safeBottom + 160f);
            rearLabel = rearButton.GetComponentInChildren<Text>();
            if (rearLabel != null)
            {
                rearLabel.fontSize = 14;
            }
            FitButtonToLabel(rearButton.gameObject, 84f,
                StripLabelPad);
            SetRimColor(rearButton.gameObject, RimTealBright);
            rearButton.onClick.AddListener(OnRearTapped);
            UpdateRearButton(false);

            // 2026-11-30 (Jesse): STOP — tap toggle button, ~80 px,
            // left of BRAKE in the same bottom-right row (x right
            // 228–312, y 18–98 from the bottom): clear of FIRE (x
            // right 25–115), BRAKE (126–210), BOOST / MISSILE above
            // BRAKE, the right-edge column (x right 16–80, y 198+)
            // and the joystick (bottom-left). 2026-12-02 (Jesse):
            // the whole STOP column moved DOWN to the bottom edge
            // (STOP centre +95 -> +58) — five 80 px buttons + 10 px
            // gaps need 440 px, and the tracker panel's bottom
            // edge (+468) leaves no room above; the column now
            // ends at TURRET's top edge (+458), 10 px under the
            // panel. One tap latches the
            // stop — standstill on the ground, hover in place in
            // the air, hold still at depth diving, hover in place
            // in space — and the vehicle stays stopped until any
            // move / boost input or a second tap (VehicleController
            // clears the latch). Bright red while latched.
            // Editor key B lives in InputProvider.
            stopButton = CreateTapButton("StopButton", "STOP", 80f);
            RectTransform stopRect = stopButton.GetComponent<RectTransform>();
            stopRect.anchorMin = new Vector2(1f, 0f);
            stopRect.anchorMax = new Vector2(1f, 0f);
            stopRect.anchoredPosition = new Vector2(-(safeRight + 152f), safeBottom + 46f);
            stopButton.onClick.AddListener(OnStopTapped);
            FitButtonToLabel(stopButton.gameObject, 120f, ButtonLabelPad);
            // 2026-12-04 (build #97, Jesse): STOP is a red octagon
            // now (SetOctagonStop below) — bold white label, like
            // a stop sign. Applied after the fit, which would
            // otherwise swap the octagon sprites back to round.
            Text stopLabel = stopButton.GetComponentInChildren<Text>();
            if (stopLabel != null)
            {
                stopLabel.fontStyle = FontStyle.Bold;
            }
            SetOctagonStop(stopButton.gameObject);
            UpdateStopButton(StopLatched);

            // 2026-11-30 (Jesse): SELF-DESTRUCT — tap button, 80x64,
            // directly above STOP in the same bottom-right column
            // (x right 224–316, y 108–188 from the bottom): 10 px of
            // clear space above STOP's top edge (+98), clear of FIRE
            // / BRAKE / BOOST / MISSILE (x right 25–220) and of the
            // speed slider (x right 330–370). Deliberately NOT in the
            // hold-button row — it is a tap, a different size, a
            // darker maroon than STOP's crimson, and two lines of
            // label, so a thumb reaching for STOP cannot land on it
            // by feel; the double-YES dialog is the real safety.
            // Tap = open the two-step confirm dialog (no destruction
            // from this button alone). Lives on this canvas, so it
            // hides with the rest of the controls in the garage /
            // pause / photo mode / main menu.
            selfDestructButton = CreateTapButton("SelfDestructButton", "SELF\nDESTRUCT", 64f);
            RectTransform selfDestructRect = selfDestructButton.GetComponent<RectTransform>();
            selfDestructRect.anchorMin = new Vector2(1f, 0f);
            selfDestructRect.anchorMax = new Vector2(1f, 0f);
            // Same 80 px width as STOP below it (x right 228–308),
            // 64 px tall (y 173–237 from the bottom).
            selfDestructRect.sizeDelta = new Vector2(80f, 64f);
            // 2026-12-01 (Jesse): GoF2 strip pair, not the round pair.
            GoF2RoundButtonStyle.SetStrip(selfDestructButton.gameObject);
            selfDestructRect.anchoredPosition = new Vector2(-(safeRight + 253f), safeBottom + 154f);
            Image selfDestructImage = selfDestructButton.GetComponent<Image>();
            if (selfDestructImage != null)
            {
                selfDestructImage.color = SelfDestructIdleColor;
            }
            ColorBlock selfDestructColors = selfDestructButton.colors;
            selfDestructColors.normalColor = SelfDestructIdleColor;
            selfDestructColors.highlightedColor = SelfDestructActiveColor;
            selfDestructButton.colors = selfDestructColors;
            Text selfDestructLabel = selfDestructButton.GetComponentInChildren<Text>();
            if (selfDestructLabel != null)
            {
                // "DESTRUCT" at the tap default 18 pt is ~88 px wide
                // in an 80 px button — 14 pt fits both lines.
                selfDestructLabel.fontSize = 14;
                // 2026-12-04 (build #97, Jesse): bold white label,
                // like the stop sign's — the hazard-ring button.
                selfDestructLabel.fontStyle = FontStyle.Bold;
            }
            // 2026-12-02 (Jesse): full 16 px pad, not the strip
            // 12 — as a round 92x80 button the widest label line
            // ("DESTRUCT", 76.2 px) needs the wider pad to clear
            // the ring.
            FitButtonToLabel(selfDestructButton.gameObject, 92f, ButtonLabelPad);
            // 2026-12-04 (build #97, Jesse): yellow/black hazard
            // ring (SetHazardRing below). Applied after the fit,
            // which would otherwise swap the hazard sprite back
            // to the steel ring.
            SetHazardRing(selfDestructButton.gameObject);
            selfDestructButton.onClick.AddListener(OnSelfDestructTapped);

            // 2026-12-08 (build #269 — Pirate bribe PAY/REFUSE
            // buttons, Jesse, 2026-12-08 10:45 EST "Yes make the
            // pirate pay/refuse button"): the provisional
            // INTERACT-within-60-seconds bribe input is REMOVED
            // (NpcSpawner) — these are the real buttons. Shown
            // only while the Pirate bribe offer is pending
            // (UpdatePirateBribeButtons polls NpcSpawner.
            // PirateBribeOfferPending); hidden on timeout or
            // after either press. Placement: a vertical stack in
            // the free centre-right column — PAY (760,430) /
            // REFUSE (760,330), 84x80 each, 20 px gap between
            // them. The centre of the screen is NOT free: the
            // stunt radial options occupy x 256..697, y 210..470
            // (AIR / GROUND / SPACE rows at cy 250/340, WATER at
            // cy 430) and the overlap check runs on them for real
            // — the first two placements (y 465, then y 335)
            // both overlapped the radials. This column clears
            // them: 21 px clear of the widest radial option
            // (SPACE B U-TURN ends x 697), 26 px clear of the
            // tracker panel to the right (starts x 828), and
            // 16 px clear of the self-destruct NO modal button
            // below (top edge 274 — REFUSE's bottom is 290; the
            // first stack, REFUSE at y 285, overlapped it). The
            // stack sits 103 px clear of the stunt pair below
            // (top edges 187). PAY is green-rimmed (agree, pirates stay
            // neutral); REFUSE is red-rimmed (decline, pirates
            // turn hostile). Both live on this canvas, so they
            // hide with the rest of the controls in the garage /
            // pause / photo mode / main menu — but they are NOT
            // in hideableButtons (see the field comment): a
            // hidden prompt would force a refusal.
            piratePayButton = CreateTapButton("PiratePayButton", "PAY", 64f);
            RectTransform piratePayRect = piratePayButton.GetComponent<RectTransform>();
            piratePayRect.anchorMin = new Vector2(0f, 0f);
            piratePayRect.anchorMax = new Vector2(0f, 0f);
            piratePayRect.anchoredPosition = new Vector2(safeLeft + 760f, safeBottom + 430f);
            piratePayButton.onClick.AddListener(OnPiratePayTapped);
            // "PAY" / "REFUSE" share 14 pt so the pair reads as
            // one prompt: "REFUSE" at the tap default 18 pt is
            // ~73 px wide and does not fit the 73.9 px round fill
            // (hud_layout_check.py check 4); at 14 pt it is
            // 56.8 px and both buttons stay the 84x80 floor.
            Text piratePayLabel = piratePayButton.GetComponentInChildren<Text>();
            if (piratePayLabel != null)
            {
                piratePayLabel.fontSize = 14;
            }
            FitButtonToLabel(piratePayButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(piratePayButton.gameObject, RimLime);
            piratePayButton.gameObject.SetActive(false);

            pirateRefuseButton = CreateTapButton("PirateRefuseButton", "REFUSE", 64f);
            RectTransform pirateRefuseRect = pirateRefuseButton.GetComponent<RectTransform>();
            pirateRefuseRect.anchorMin = new Vector2(0f, 0f);
            pirateRefuseRect.anchorMax = new Vector2(0f, 0f);
            pirateRefuseRect.anchoredPosition = new Vector2(safeLeft + 760f, safeBottom + 330f);
            pirateRefuseButton.onClick.AddListener(OnPirateRefuseTapped);
            Text pirateRefuseLabel = pirateRefuseButton.GetComponentInChildren<Text>();
            if (pirateRefuseLabel != null)
            {
                pirateRefuseLabel.fontSize = 14;
            }
            FitButtonToLabel(pirateRefuseButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(pirateRefuseButton.gameObject, RimRed);
            pirateRefuseButton.gameObject.SetActive(false);

            // 2026-11-30 (Jesse): AUTODOCK — tap toggle. It sat
            // above SELF-DESTRUCT in the bottom-right column
            // (1027,246; build #417 top-centre, build #424 back
            // there) until build #440 (Jesse: "Change the Auto
            // on the left to AutoDock"): it moves into the
            // left-column spot AUTO held until build #439 put
            // the autopilot above FLY — centre (29,422), between
            // DEST (512) and KAHDOR (332), 10 px gaps above and
            // below, 10 px clear of the flight pair (left edge
            // 81). A move, not a duplicate: the bottom-right
            // spot above SELF-DESTRUCT is left empty and AUTO
            // stays above FLY. 84x80 like the rest of the left
            // column (the old 95.1-wide rect would leave only
            // ~4.5 px to the flight pair); label two-line
            // AUTO / DOCK at 16 pt (widest line ~46.2 px in
            // the 73.9 px round fill, clear of the screen
            // edge — one line at 14 pt is 79.1 px, touching
            // the ring and clipping its first letter).
            // Tap = toggle auto-dock on/off (blue while on,
            // dark while off, same as AUTO). Lives on this
            // canvas, so it hides with the rest of the controls
            // in the garage / pause / photo mode / main menu.
            autoDockButton = CreateTapButton("AutoDockButton", "AUTO\nDOCK", 64f);
            RectTransform autoDockRect = autoDockButton.GetComponent<RectTransform>();
            autoDockRect.anchorMin = new Vector2(0f, 0f);
            autoDockRect.anchorMax = new Vector2(0f, 0f);
            autoDockRect.sizeDelta = new Vector2(84f, 80f);
            autoDockRect.anchoredPosition = new Vector2(safeLeft + 29f, safeBottom + 422f);
            Text autoDockLabel = autoDockButton.GetComponentInChildren<Text>();
            if (autoDockLabel != null)
            {
                autoDockLabel.fontSize = 16;
            }
            FitButtonToLabel(autoDockButton.gameObject, 84f, ButtonLabelPad);
            SetRimColor(autoDockButton.gameObject, RimTealBright);
            autoDockButton.onClick.AddListener(OnAutoDockTapped);
            UpdateAutoDockButton(AutoDockEnabled);

            // 2026-12-04 (build #97, Jesse): row B — centre (1044, 338).
            // 2026-12-01 (Jesse): STEALTH — tap button, 80x64,
            // in the bottom-right column (x right 228–312,
            // y 288–368 from the bottom; AUTODOCK sat below it
            // until build #440 moved AUTODOCK to the left
            // column): 100 px clear of the tracker panel's bottom
            // edge (+468), clear of MISSILE / ROLL (x right
            // 128–208) and of the speed slider (x right 330–370).
            // One tap = invisible for the fitted cloak's GoF2
            // duration (10/20/40 s); the button starts hidden and
            // the Update poll shows it only when a cloak device is
            // fitted, counts the seconds down while cloaked, and
            // dims + disables it while recharging. Editor key H
            // lives in InputProvider.
            stealthButton = CreateTapButton("StealthButton", "STEALTH", 80f);
            RectTransform stealthRect = stealthButton.GetComponent<RectTransform>();
            stealthRect.anchorMin = new Vector2(1f, 0f);
            stealthRect.anchorMax = new Vector2(1f, 0f);
            stealthRect.sizeDelta = new Vector2(80f, 64f);
            // 2026-12-01 (Jesse): GoF2 strip pair, not the round pair.
            GoF2RoundButtonStyle.SetStrip(stealthButton.gameObject);
            stealthRect.anchoredPosition = new Vector2(-(safeRight + 236f), safeBottom + 338f);
            stealthLabel = stealthButton.GetComponentInChildren<Text>();
            if (stealthLabel != null)
            {
                // "STEALTH" at the tap default 18 pt is ~77 px wide
                // in an 80 px button — 14 pt fits it (and the "12s"
                // countdown line) with room.
                stealthLabel.fontSize = 14;
            }
            FitButtonToLabel(stealthButton.gameObject, 84f, StripLabelPad);
            SetRimColor(stealthButton.gameObject, RimIndigo);
            stealthButton.onClick.AddListener(OnStealthTapped);
            stealthButton.gameObject.SetActive(false);

            // Build #415 (Jesse): VORTEX — tap button, 84x80.
            // Build #416 (Jesse): moved from top-centre (640,652)
            // to right of LOOK — centre (373,160), 10 px gap to
            // LOOK (279,160), 34 px above 360 V (373,46), 10 px
            // below the radar/sonar panel bottom (210) and the
            // stunt option rows (cy 250). Hidden unless a Rhoda
            // Vortex is fitted.
            vortexButton = CreateTapButton("VortexButton", "VORTEX", 80f);
            RectTransform vortexRect =
                vortexButton.GetComponent<RectTransform>();
            vortexRect.anchorMin = new Vector2(0f, 0f);
            vortexRect.anchorMax = new Vector2(0f, 0f);
            vortexRect.sizeDelta = new Vector2(84f, 80f);
            vortexRect.anchoredPosition =
                new Vector2(safeLeft + 373f, safeBottom + 160f);
            vortexLabel = vortexButton.GetComponentInChildren<Text>();
            if (vortexLabel != null)
            {
                vortexLabel.fontSize = 14;
            }
            FitButtonToLabel(vortexButton.gameObject, 84f,
                StripLabelPad);
            SetRimColor(vortexButton.gameObject, RimViolet);
            vortexButton.onClick.AddListener(OnVortexTapped);
            vortexButton.gameObject.SetActive(false);

            // Build #416 (Jesse): DETONATE — 96x80. Build #417
            // moved it left of AUTO FIRE, displacing AUTODOCK
            // top-centre; build #424 (Jesse: AUTODOCK and BOOST
            // back where they were, "put detonate somewhere
            // else near the bottom"): centre (473,46) in the
            // bottom row right of 360 V (373,46), 10 px gap,
            // below REAR (467,160), clear of the Liberator
            // ship inset (x 470..710, y 180..315) and the
            // stunt pair. Its right portion overlaps the
            // drive panel's left edge while shown — buttons
            // draw above the info panel; no button covers
            // another button. Visible only while a Liberator
            // or Ion Lambda is in flight (Update poll).
            detonateButton = CreateTapButton("DetonateButton",
                "DETONATE", 80f);
            RectTransform detonateRect =
                detonateButton.GetComponent<RectTransform>();
            detonateRect.anchorMin = new Vector2(0f, 0f);
            detonateRect.anchorMax = new Vector2(0f, 0f);
            detonateRect.sizeDelta = new Vector2(96f, 80f);
            detonateRect.anchoredPosition =
                new Vector2(safeLeft + 473f, safeBottom + 46f);
            Text detonateLabel =
                detonateButton.GetComponentInChildren<Text>();
            if (detonateLabel != null)
            {
                detonateLabel.fontSize = 14;
            }
            FitButtonToLabel(detonateButton.gameObject, 96f,
                StripLabelPad);
            SetRimColor(detonateButton.gameObject, RimRed);
            detonateButton.onClick.AddListener(OnDetonateTapped);
            detonateButton.gameObject.SetActive(false);

            // 2026-12-01 (Jesse): TURRET — tap toggle, 80x44,
            // directly above STEALTH in the same bottom-right
            // column (x right 228–312, y 378–458 from the bottom):
            // 10 px of clear space above STEALTH's top edge (+368)
            // and 10 px below the tracker panel's bottom edge (+468,
            // top-right, HUD.cs: tracker 440x168 at top-right),
            // clear of MISSILE / ROLL (x right 128–208), the FLY
            // column (x right 16–80) and the speed slider (x right
            // 330–370). One tap = fitted turret(s) on/off (on by
            // default); bright gold while on, dark while off. The
            // button stays visible with no turret fitted — tapping
            // it then just flips a flag nothing reads. Editor key U
            // lives in InputProvider. 2026-12-08 (build #274,
            // Jesse): DIVE + ASCEND were first moved left of
            // TURRET as a split pair — DIVE in this row at
            // (856, 430); ASCEND in the top strip at (746, 520).
            // 2026-12-08 (build #274 REVISED, Jesse 12:23 EST):
            // "Put dive and ascend above drive button in a row"
            // — the split is superseded; DIVE + ASCEND now sit
            // together in a row in the top strip at (682, 652) /
            // (776, 652), above DRIVE. TURRET itself never moved.
            turretButton = CreateTapButton("TurretButton", "TURRET", 80f);
            RectTransform turretRect = turretButton.GetComponent<RectTransform>();
            turretRect.anchorMin = new Vector2(1f, 0f);
            turretRect.anchorMax = new Vector2(1f, 0f);
            // CreateTapButton is square — 80x80 by default; this
            // toggle is a 44 px strip above STEALTH.
            turretRect.sizeDelta = new Vector2(80f, 44f);
            turretRect.anchoredPosition = new Vector2(-(safeRight + 278f), safeBottom + 430f);
            Text turretLabel = turretButton.GetComponentInChildren<Text>();
            if (turretLabel != null)
            {
                // "TURRET" at the tap default 18 pt is ~66 px wide
                // in an 80 px button — 14 pt fits it with room.
                turretLabel.fontSize = 14;
            }
            FitButtonToLabel(turretButton.gameObject, 84f, StripLabelPad);
            SetRimColor(turretButton.gameObject, RimSlate);
            turretButton.onClick.AddListener(OnTurretTapped);
            UpdateTurretButton(VehicleTurretSystem.TurretEnabled);

            // 2026-12-01 (Jesse): TARGET — tap toggle, 72x36
            // strip in the right-edge column between AUTO FIRE and
            // FLY (centre 290 from the bottom, spans 250–330):
            // 10 px clear of AUTO FIRE's top edge (+240, above
            // FIRE's top edge +150) and 10 px clear of FLY's
            // bottom edge (+340). Right edge pinned at x right 16.
            // 2026-12-02 (Jesse): the BRAKE floor made it 84x80
            // (a round button now) and moved it up (centre +224
            // -> +290) so its bottom edge (+250) keeps 10 px clear
            // of AUTO FIRE's top edge (+240). Before this it was a
            // 64 px circle centred on FIRE's top edge — the two
            // overlapped by 32 px and the label sat on the FIRE
            // disc (screenshot 212). The column above moved up for
            // it (FLY -76, TASK -2, CAM +74, USE +158, LOOK +238)
            // and AUTO FIRE shrank to 36 tall, so every gap in this
            // cluster is 10 px. Clear of the MISSILE / ROLL column
            // (x right 128–208), the speed slider (x right 330–370)
            // and the tracker panel (bottom edge +468).
            // One tap = manual aim on/off (bright cyan while on,
            // dark while off): drag anywhere on empty screen to
            // move the crosshair and the primaries fire toward it
            // — driving, flying and diving. Lives on this canvas,
            // so it hides with the rest of the controls in the
            // garage / pause / photo mode / main menu. Editor key
            // A lives in InputProvider.
            manualAimButton = CreateTapButton("TargetButton", "TARGET", 64f);
            RectTransform manualAimRect = manualAimButton.GetComponent<RectTransform>();
            schemeTargetRect = manualAimRect;
            manualAimRect.anchorMin = new Vector2(1f, 0.5f);
            manualAimRect.anchorMax = new Vector2(1f, 0.5f);
            // 72x36 strip, centre 290 from the bottom (spans
            // 250–330): 10 px clear of AUTO FIRE (+240) below
            // and FLY (+340) above. Right edge pinned at x right 16.
            manualAimRect.sizeDelta = new Vector2(72f, 36f);
            GoF2RoundButtonStyle.SetStrip(manualAimButton.gameObject);
            manualAimRect.anchoredPosition = new Vector2(-(safeRight + 45f), -22f);
            Text manualAimLabel = manualAimButton.GetComponentInChildren<Text>();
            if (manualAimLabel != null)
            {
                // "TARGET" at the tap default 18 pt is ~66 px wide
                // in a 64 px button — 14 pt fits it on one line.
                manualAimLabel.fontSize = 14;
            }
            FitButtonToLabel(manualAimButton.gameObject, 76f, StripLabelPad);
            SetRimColor(manualAimButton.gameObject, RimRed);
            AddCrosshairTicks(manualAimButton.gameObject, RimRed);
            manualAimButton.onClick.AddListener(OnManualAimTapped);
            UpdateManualAimButton(false);

            // 2026-12-25 (Jesse): Space Commander ENERGY routing
            // button — tap cycles BALANCED / WEAPONS / SHIELD /
            // ENGINES. It takes TARGET's right-edge strip spot,
            // which the Space Commander scheme frees (TARGET
            // moves to the left column there); hidden in every
            // other scheme, so no layout changes elsewhere.
            energyButton = CreateTapButton("EnergyButton", "ENERGY\nBALANCED", 64f);
            RectTransform energyRect = energyButton.GetComponent<RectTransform>();
            energyRect.anchorMin = new Vector2(1f, 0.5f);
            energyRect.anchorMax = new Vector2(1f, 0.5f);
            energyRect.sizeDelta = new Vector2(72f, 36f);
            GoF2RoundButtonStyle.SetStrip(energyButton.gameObject);
            energyRect.anchoredPosition = new Vector2(-(safeRight + 45f), -22f);
            energyLabel = energyButton.GetComponentInChildren<Text>();
            if (energyLabel != null)
            {
                energyLabel.fontSize = 11;
            }
            FitButtonToLabel(energyButton.gameObject, 76f, StripLabelPad);
            energyButton.onClick.AddListener(OnEnergyRoutingTapped);
            UpdateEnergyButton();

            // v5: BOOST — hold button, ~80 px. Held = top speed x1.75,
            // acceleration x1.5. (Fuel drain x3 was here until
            // 2026-11-29: fuel never runs out now.)
            // v6 MOVED: it used to sit above FIRE (-(safeRight + 70),
            // safeBottom + 205), which put it directly behind the FLY
            // button on Jesse's phone — BOOST spanned x right 30–110 /
            // y 165–245 while FLY spans x right 16–80 / y 198–262, an
            // overlap of x 30–80 / y 198–245. It now sits above BRAKE
            // (x right 128–208), clear of the whole FLY column and of
            // FIRE/BRAKE below it (30 px gap to BRAKE's top edge).
            // Build #424 (Jesse: AUTODOCK back where it was):
            // BOOST back to its original centre (1128,246),
            // AUTO FIRE (1234,246) right; DETONATE near the
            // bottom at (473,46). Build #440 moved AUTODOCK
            // from left of BOOST (1027,246) to the left
            // column; that spot is empty now. The boost bar
            // follows BOOST.
            GameObject boostObj = CreateHoldButton("BoostButton", "BOOST", 80f,
                new Color(0.45f, 0.25f, 0.75f, 0.85f), 20);
            RectTransform boostRect = boostObj.GetComponent<RectTransform>();
            boostRect.anchorMin = new Vector2(1f, 0f);
            boostRect.anchorMax = new Vector2(1f, 0f);
            boostRect.anchoredPosition = new Vector2(-(safeRight + 152f), safeBottom + 246f);
            HoldButtonHandler boostHold = boostObj.AddComponent<HoldButtonHandler>();
            boostHold.onHoldChanged = OnBoostChanged;
            boostButtonImage = boostObj.GetComponent<Image>();
            FitButtonToLabel(boostObj, 88f, ButtonLabelPad);

            // 2026-12-04 (build #97, Jesse): row B — centre (1139.5, 338).
            // 2026-11-29: MISSILE — tap button, ~80 px, directly above
            // BOOST in the same column (x right 128–208, back
            // there since build #424), y 265–345
            // from the bottom). Clear of the FLY column (x right
            // 16–80) and of the tracker panel (top-right), same
            // reasoning as the BOOST v6 move. One tap = one homing
            // missile at the locked target (2 s cooldown, no ammo).
            Button missileButton = CreateTapButton("MissileButton", "MISSILE", 80f);
            RectTransform missileRect = missileButton.GetComponent<RectTransform>();
            missileRect.anchorMin = new Vector2(1f, 0f);
            missileRect.anchorMax = new Vector2(1f, 0f);
            missileRect.anchoredPosition = new Vector2(-(safeRight + 140.5f), safeBottom + 338f);
            missileButton.onClick.AddListener(OnMissileTapped);
            FitButtonToLabel(missileButton.gameObject, 89f, ButtonLabelPad);
            SetRimColor(missileButton.gameObject, RimRedOrange);

            // 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
            // radials): the old single ROLL button is gone — radial
            // mains in its place. 2026-12-04 (build #102 — Jesse:
            // "put the air stunt B below the air stunt A and the
            // drive stunt B below the drive stunt A"): the pairs
            // were STACKED in one column at x 795 — AIR STUNT A / B
            // (fly-only) at centres (795,327) / (795,237); DRIVE
            // STUNT A / B (drive-only) at (795,147) / (795,57).
            // 2026-12-05 (build #135 — Jesse: one shared stunt-
            // button pair for all four modes): the AIR STUNT mains
            // are GONE — this ONE pair, at the old DRIVE STUNT
            // positions (centres (795,147) / (795,57)), serves
            // every mode, its labels switching DRIVE / AIR / WATER
            // / SPACE in UpdateManeuverButtons. The old AIR rows
            // (795,327) / (795,237) are empty now — no water or
            // space buttons were ever built there (builds #133 /
            // #134 build radials only; #135 owns the pair). The
            // pair keeps the drive mains' size (107.3x80, 12pt,
            // fitted to a 116 cap): WATER STUNT A is the widest
            // label (98.0 px), so the pair grows to ~114 px on
            // the first dive and stays there (FitButtonToLabel
            // grows only); the centre never moves and the 116 cap
            // keeps it clear of the speed slider (left edge 910).
            // The old ROLL sat at (1112,395) with MISSILE / BOOST
            // below, the tracker panel above, FLY / TARGET right
            // and TASK / CAM / DRIVE left — no free arc in any
            // direction, so the mains moved here (centre-left,
            // clear of the joystick ring, the FLY column, and the
            // GoF3 right stick). Each main is built at 18pt by
            // CreateTapButton (which calls FitButtonToLabel
            // internally), then reset to its designed size with a
            // 12pt label and fitted again — the 18pt fit would
            // leave the button too wide (115 px for AIR ROLL A).
            // The cap keeps the final size exact (116 for the
            // shared pair — the drive fit needs 115.4). Both start
            // hidden; the Update poll shows them in every mode.
            stuntAButton = CreateTapButton("StuntAButton", "DRIVE STUNT A", 84f);
            RectTransform stuntARect = stuntAButton.GetComponent<RectTransform>();
            stuntARect.anchorMin = new Vector2(1f, 0f);
            stuntARect.anchorMax = new Vector2(1f, 0f);
            stuntARect.sizeDelta = new Vector2(107.3f, 80f);
            stuntALabel = stuntAButton.GetComponentInChildren<Text>();
            if (stuntALabel != null)
            {
                stuntALabel.fontSize = 12;
            }
            stuntARect.anchoredPosition = new Vector2(-(safeRight + 485f), safeBottom + 147f);
            stuntAButton.onClick.AddListener(OnStuntATapped);
            FitButtonToLabel(stuntAButton.gameObject, 116f, ButtonLabelPad);
            SetRimColor(stuntAButton.gameObject, RimOrange);
            stuntAButton.gameObject.SetActive(false);

            stuntBButton = CreateTapButton("StuntBButton", "DRIVE STUNT B", 84f);
            RectTransform stuntBRect = stuntBButton.GetComponent<RectTransform>();
            stuntBRect.anchorMin = new Vector2(1f, 0f);
            stuntBRect.anchorMax = new Vector2(1f, 0f);
            stuntBRect.sizeDelta = new Vector2(107.3f, 80f);
            stuntBLabel = stuntBButton.GetComponentInChildren<Text>();
            if (stuntBLabel != null)
            {
                stuntBLabel.fontSize = 12;
            }
            stuntBRect.anchoredPosition = new Vector2(-(safeRight + 485f), safeBottom + 57f);
            stuntBButton.onClick.AddListener(OnStuntBTapped);
            FitButtonToLabel(stuntBButton.gameObject, 116f, ButtonLabelPad);
            SetRimColor(stuntBButton.gameObject, RimOrange);
            stuntBButton.gameObject.SetActive(false);

            // 2026-11-29: boost charge bar — thin (80x10) bar directly
            // under the BOOST button (button bottom edge safeBottom+165,
            // BRAKE top edge safeBottom+135, so the bar at
            // safeBottom+148..158 clears both; same column as BOOST,
            // clear of the FLY column at x right 16–80). Fill width =
            // charge, purple while usable, orange while locked out.
            boostBarObj = new GameObject("BoostBar");
            boostBarObj.transform.SetParent(canvasObj.transform, false);
            Image boostBarBg = boostBarObj.AddComponent<Image>();
            boostBarBg.color = new Color(0.08f, 0.08f, 0.10f, 0.85f);
            boostBarBg.raycastTarget = false;
            RectTransform boostBarRect = boostBarObj.GetComponent<RectTransform>();
            boostBarRect.anchorMin = new Vector2(1f, 0f);
            boostBarRect.anchorMax = new Vector2(1f, 0f);
            boostBarRect.pivot = new Vector2(0.5f, 0.5f);
            boostBarRect.anchoredPosition = new Vector2(-(safeRight + 152f), safeBottom + 194f);
            boostBarRect.sizeDelta = new Vector2(80f, 10f);
            GameObject boostFillObj = new GameObject("BoostBarFill");
            boostFillObj.transform.SetParent(boostBarObj.transform, false);
            Image boostFillImage = boostFillObj.AddComponent<Image>();
            boostFillImage.color = BoostBarFillColor;
            boostFillImage.raycastTarget = false;
            boostBarFillRect = boostFillObj.GetComponent<RectTransform>();
            boostBarFillRect.anchorMin = new Vector2(0f, 0.5f);
            boostBarFillRect.anchorMax = new Vector2(0f, 0.5f);
            boostBarFillRect.pivot = new Vector2(0f, 0.5f);
            boostBarFillRect.anchoredPosition = Vector2.zero;
            boostBarFillRect.sizeDelta = new Vector2(80f, 10f);

            // ---- Right edge: FLY only now (tap button, 64 px) ----
            // 2026-12-02 (Jesse): TASK + CAM used to sit in this
            // column above FLY (TASK +430..+510, CAM +520..+600)
            // but the MISSIONS tracker panel (bottom edge +468)
            // sits over that stretch, so TASK covered the bottom
            // row's Abandon ✕ and CAM covered the top two rows' ✕
            // buttons — and Jesse ruled that no button may cover
            // any other button. TASK + CAM now live in their own
            // column left of the speed slider (see below), clear
            // of the panel entirely; FLY stays here alone, 10 px
            // clear of TARGET below it (+330) and PAUSE above it.
            Button lookButton = CreateTapButton("LookButton", "LOOK", 64f);
            RectTransform lookRect = lookButton.GetComponent<RectTransform>();
            lookRect.anchorMin = new Vector2(0f, 0f);
            lookRect.anchorMax = new Vector2(0f, 0f);
            lookRect.anchoredPosition = new Vector2(safeLeft + 279f, safeBottom + 160f);
            lookButton.onClick.AddListener(OnLookTapped);
            this.lookButton = lookButton;
            FitButtonToLabel(lookButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(lookButton.gameObject, RimLightBlue);

            // 2026-12-04 (build #97, Jesse): bottom-left cluster,
            // centres y +160 (bottom edge +120) — 10 px clear of
            // the open stunt radials' bottom row above (+210) and
            // 34 px clear of the CAM row below (+86).
            // 2026-12-02 (Jesse): USE + LOOK moved here from the
            // right-edge column — bottom-centre-left, between the
            // joystick (right edge +133) and the drive panel (left
            // edge 470): LOOK spans x +237..+321, USE +331..+415
            // (10 px gap), both y +120..+200. Same buttons, same
            // behaviour, left-thumb reachable. (2026-12-06, build
            // #172: cluster +15 px right — the spans above are
            // the post-move values.)
            // 2026-12-08 (build #272, Jesse): USE moved out of
            // this cluster to sit immediately left of TASK (see
            // TASK below) — same y as TASK (+338), centre
            // (856,338), 10 px gap to TASK's left edge. LOOK
            // stays here; the gap where USE was is VORTEX since
            // build #416 (Jesse), and 360 V below sits under
            // VORTEX. Same button, same behaviour — position only.
            Button interactButton = CreateTapButton("InteractButton", "USE", 64f);
            RectTransform interactRect = interactButton.GetComponent<RectTransform>();
            interactRect.anchorMin = new Vector2(1f, 0f);
            interactRect.anchorMax = new Vector2(1f, 0f);
            interactRect.anchoredPosition = new Vector2(-(safeRight + 424f), safeBottom + 338f);
            interactButton.onClick.AddListener(OnInteractTapped);
            FitButtonToLabel(interactButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(interactButton.gameObject, RimAmber);

            // 2026-12-11 (build #349, Jesse): FISH, 84x80 after
            // the BRAKE floor. Build #416 (Jesse): moved from
            // directly below USE (856,248) — WINGMEN takes that
            // spot — to centre (762,240), left of WINGMEN:
            // REFUSE (760,330) bottom 290 vs FISH top 280,
            // STUNT A (795,147) top 187 vs FISH bottom 200,
            // WINGMEN left edge 814 vs FISH right 804.
            // Conditional (UpdateFishButton): only while a fish
            // is aimed in range / a hunt runs, and it hides if
            // the self-destruct dialog opens (its rect sits in
            // that modal's NO row).
            fishButton = CreateTapButton("FishButton", "FISH", 64f);
            RectTransform fishRect = fishButton.GetComponent<RectTransform>();
            fishRect.anchorMin = new Vector2(1f, 0f);
            fishRect.anchorMax = new Vector2(1f, 0f);
            fishRect.anchoredPosition = new Vector2(-(safeRight + 518f), safeBottom + 240f);
            fishButton.onClick.AddListener(OnFishTapped);
            FitButtonToLabel(fishButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(fishButton.gameObject, RimAmber);
            fishButton.gameObject.SetActive(false);

            // 2026-12-05 (build #138 — Jesse: 360 buttons): 360 H
            // + 360 V — tap to pan the camera a full 360° around
            // the vehicle and back to the chase camera (camera-only;
            // the vehicle keeps its course). 360 H orbits
            // horizontally (counter-clockwise from above, left side
            // first); 360 V loops vertically (over the top first,
            // then underneath). Both are 3.0 s; tapping the same
            // button again cancels the pan at once. Placement:
            // the bottom row under LOOK / VORTEX (the old USE
            // spot, build #416). Directly above
            // LOOK is the sonar panel (256..460, 210..380) and the
            // radar scope circle (centre (210,288), r 65) — a
            // button there would cover the scope and fail layout
            // check 6 — so 360 H sits UNDER LOOK instead (same
            // column, 24 px gap to LOOK above it); 360 V sits
            // under VORTEX (build #272 moved USE left of TASK;
            // build #416 put VORTEX in the old USE spot; 360 V
            // stays here). The +/− zoom pair that
            // used to sit in this bottom row moved above the drive
            // panel to make room (build #138), and was removed
            // entirely in build #180. Same 84x80 BRAKE floor,
            // same tap pattern + click SFX, same RimLightBlue
            // as LOOK (camera family); both follow LOOK's
            // visibility (hideableButtons, below).
            Button pan360HButton = CreateTapButton("Pan360HButton", "360 H", 64f);
            RectTransform pan360HRect = pan360HButton.GetComponent<RectTransform>();
            pan360HRect.anchorMin = new Vector2(0f, 0f);
            pan360HRect.anchorMax = new Vector2(0f, 0f);
            pan360HRect.anchoredPosition = new Vector2(safeLeft + 279f, safeBottom + 46f);
            pan360HButton.onClick.AddListener(OnPan360HTapped);
            this.pan360HButton = pan360HButton;
            FitButtonToLabel(pan360HButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(pan360HButton.gameObject, RimLightBlue);

            Button pan360VButton = CreateTapButton("Pan360VButton", "360 V", 64f);
            RectTransform pan360VRect = pan360VButton.GetComponent<RectTransform>();
            pan360VRect.anchorMin = new Vector2(0f, 0f);
            pan360VRect.anchorMax = new Vector2(0f, 0f);
            pan360VRect.anchoredPosition = new Vector2(safeLeft + 373f, safeBottom + 46f);
            pan360VButton.onClick.AddListener(OnPan360VTapped);
            this.pan360VButton = pan360VButton;
            FitButtonToLabel(pan360VButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(pan360VButton.gameObject, RimLightBlue);

            // 2026-12-02 (Jesse): CAM + TASK live in their own
            // column left of the speed slider — NOT in the
            // right-edge column, where they sat over the MISSIONS
            // tracker panel and covered its Abandon ✕ buttons.
            // No button may cover any other button. Centres
            // x +854 (spans +812..+896): 2 px clear of the target
            // panel's right edge (+810) and of the slider label
            // (+898), 14 px clear of the slider track (+910).
            // CAM centre +420 (spans +380..+460): 8 px clear of
            // the tracker panel's bottom edge (+468). TASK centre
            // +330 (spans +290..+370): 10 px clear of CAM below
            // it. Both keep the BRAKE floor (84x80) and their
            // labels; TASK still collapses the panel from here.
            // 2026-12-08 (build #272, Jesse): USE sits immediately
            // left of TASK — same y (+338), centre (856,338),
            // 10 px gap to TASK's left edge, 12 px clear of
            // REFUSE to the left, 10 px clear of the speed slider
            // below. TASK itself does not move.
            Button camButton = CreateTapButton("CamButton", "CAM", 64f);
            RectTransform camRect = camButton.GetComponent<RectTransform>();
            camRect.anchorMin = new Vector2(0f, 0f);
            camRect.anchorMax = new Vector2(0f, 0f);
            camRect.anchoredPosition = new Vector2(safeLeft + 185f, safeBottom + 46f);
            camButton.onClick.AddListener(OnCameraTapped);
            FitButtonToLabel(camButton.gameObject, 120f, ButtonLabelPad);

            // 2026-12-06 (Jesse, build #180): the +/− camera zoom
            // buttons are GONE — removed entirely, no replacement.
            // (They were the build-42 pair above the drive panel,
            // ZOOM − (749,340) / ZOOM + (749,430).) The space above
            // the drive panel is now free; nothing else moves into it.

            // Build #439 (Jesse: "Change Task to Missions and
            // have don't have it open until the user presses
            // the Missions button"): label TASK -> MISSIONS,
            // same centre (950,338) and 84x80 rect. 14 pt
            // (WINGMEN pattern) so the longer label fits the
            // round fill without growing into USE / STEALTH.
            // The tracker panel starts closed; this button
            // opens it, pressing again closes it.
            Button missionsButton = CreateTapButton("MissionsButton", "MISSIONS", 64f);
            RectTransform missionsRect = missionsButton.GetComponent<RectTransform>();
            missionsRect.anchorMin = new Vector2(1f, 0f);
            missionsRect.anchorMax = new Vector2(1f, 0f);
            missionsRect.anchoredPosition = new Vector2(-(safeRight + 330f), safeBottom + 338f);
            missionsRect.sizeDelta = new Vector2(84f, 80f);
            Text missionsLabelText = missionsButton.GetComponentInChildren<Text>();
            if (missionsLabelText != null)
            {
                missionsLabelText.fontSize = 14;
            }
            missionsButton.onClick.AddListener(OnMissionsTapped);
            FitButtonToLabel(missionsButton.gameObject, 84f, ButtonLabelPad);
            SetRimColor(missionsButton.gameObject, RimGold);

            // v5: FLY — tap toggle, 64 px, right-edge column on its
            // own now (TASK + CAM moved left of the speed slider,
            // 2026-12-02 — they covered the tracker panel's Abandon
            // ✕ buttons). Tap = rise to hover altitude (~14 m);
            // tap again = land. The button recolors while flying
            // (Update polls IsFlying).
            // 2026-12-02 (Jesse): this column moved up (FLY centre
            // +380, TASK +470, CAM +560) so TARGET (top edge +330)
            // keeps its 10 px gap under FLY — see TARGET above.
            flyButton = CreateTapButton("FlyButton", "FLY", 64f);
            RectTransform flyRect = flyButton.GetComponent<RectTransform>();
            flyRect.anchorMin = new Vector2(1f, 0.5f);
            flyRect.anchorMax = new Vector2(1f, 0.5f);
            flyRect.anchoredPosition = new Vector2(-(safeRight + 68f), 70f);
            flyButton.onClick.AddListener(OnFlyTapped);
            FitButtonToLabel(flyButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(flyButton.gameObject, RimSkyBlue);

            // Build #373 (Jesse): DRIVE — manual drive mode, the
            // ground twin of FLY (land/surface, then the player
            // drives; never an autopilot trip). Same 64 px tap
            // button (84x80 after the BRAKE floor), same tap
            // pattern + click SFX, recolored while its
            // land/surface sequence runs (Update poll, like
            // AUTO). Position: canvas (750, 340) — the FLY column
            // itself is full (TARGET 10 px below FLY, the tracker
            // panel 48 px above it), so DRIVE sits at the foot of
            // the TASK / CAM column: 20 px left of TASK, 14 px left
            // of the speed slider, clear of the drive panel below
            // (+160) and of the self-destruct modal's NO button
            // (x 650–890, y 210–274) — see hud_layout_check.py.
            driveButton = CreateTapButton("DriveButton", "DRIVE", 64f);
            RectTransform driveRect = driveButton.GetComponent<RectTransform>();
            driveRect.anchorMin = new Vector2(1f, 0f);
            driveRect.anchorMax = new Vector2(1f, 0f);
            driveRect.anchoredPosition = new Vector2(-(safeRight + 174f), safeBottom + 430f);
            driveButton.onClick.AddListener(OnDriveTapped);
            FitButtonToLabel(driveButton.gameObject, 120f, ButtonLabelPad);
            SetRimColor(driveButton.gameObject, RimLime);

            // ---- PAUSE, top-right ----
            Button pauseButton = CreateTapButton("PauseButton", "II", 64f);
            RectTransform pauseRect = pauseButton.GetComponent<RectTransform>();
            pauseRect.anchorMin = new Vector2(1f, 1f);
            pauseRect.anchorMax = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-(safeRight + 48f), -(safeTop + 48f));
            pauseButton.onClick.AddListener(OnPauseTapped);

            // 2026-11-30 (Jesse): FREEZE — photo mode / action freeze,
            // top-right left of PAUSE (same row). 2026-12-01: the
            // label grows the button to a pill sized to the text
            // (FitButtonToLabel below) and the button recentres so
            // its right edge stays 16 px left of PAUSE (PAUSE spans
            // x right 16–80). Tap = PhotoMode.Enter() (timeScale 0,
            // camera live, free-look on).
            Button freezeButton = CreateTapButton("FreezeButton", "FREEZE", 80f);
            RectTransform freezeRect = freezeButton.GetComponent<RectTransform>();
            freezeRect.anchorMin = new Vector2(1f, 1f);
            freezeRect.anchorMax = new Vector2(1f, 1f);
            freezeRect.anchoredPosition = new Vector2(-(safeRight + 128f), -(safeTop + 48f));
            freezeButton.onClick.AddListener(OnFreezeTapped);
            FitButtonToLabel(freezeButton.gameObject, 90f, ButtonLabelPad);
            SetRimColor(freezeButton.gameObject, RimIceBlue);
            // Recentre on the grown width: right edge 16 px left of PAUSE.
            freezeRect.anchoredPosition = new Vector2(
                -(safeRight + 96f + freezeRect.sizeDelta.x * 0.5f),
                -(safeTop + 48f));

            // 2026-12-02 (Jesse): GALAXY MAP button — tap = open
            // the galaxy map (tap a homeworld to fly there).
            // Renamed from "MAP" (build 36) so the two map
            // buttons read apart. POSITION: same top row as
            // PAUSE / FREEZE — 2026-12-04 (build #97, Jesse):
            // the picker X buttons moved to the panels' top-left
            // corner, so the top row is now WORLD MAP / GALAXY
            // MAP / FREEZE / PAUSE (GALAXY MAP centre 1027,
            // 10 px left of FREEZE). Centre recentred on the
            // fitted width (the FREEZE pattern). SIZE: CreateTapButton's internal 18 pt
            // fit already grows both map buttons to the 120 cap,
            // so they are 120x80 strips (like HIDE BUTTONS) and
            // the 14 pt labels (90.3 / 86.3 px) fit the 112 px
            // strip fill with room; the 14 pt refit below is a
            // no-op on width today and guards the intent. NOT in
            // hideableButtons: it stays visible like DEST (the
            // Update poll gates it, so the hide can never fight
            // the poll's flag). See hud_layout_check.py.
            mapButton = CreateTapButton("MapButton", "GALAXY MAP", 64f);
            RectTransform mapRect = mapButton.GetComponent<RectTransform>();
            mapRect.anchorMin = new Vector2(1f, 1f);
            mapRect.anchorMax = new Vector2(1f, 1f);
            mapRect.anchoredPosition = new Vector2(-(safeRight + 253f), -(safeTop + 48f));
            Text mapLabelText = mapButton.GetComponentInChildren<Text>();
            if (mapLabelText != null)
            {
                mapLabelText.fontSize = 14;
            }
            FitButtonToLabel(mapButton.gameObject, 150f, 20f);
            SetRimColor(mapButton.gameObject, RimViolet);
            // Recentre on the fitted width: right edge 10 px left of FREEZE.
            mapRect.anchoredPosition = new Vector2(
                -(safeRight + 193f + mapRect.sizeDelta.x * 0.5f),
                -(safeTop + 48f));
            mapButton.onClick.AddListener(OnMapTapped);
            mapButton.gameObject.SetActive(false);

            // 2026-12-02 (Jesse): WORLD MAP button — tap = open
            // the world map (where you are in the current
            // homeworld). Position: same top row, 10 px left of
            // GALAXY MAP (2026-12-04, build #97, Jesse — video:
            // "10 pixels from the galaxy map button"), centre
            // recentred on the fitted widths (the FREEZE
            // pattern). Same 120x80
            // strip shape and 14 pt label as GALAXY MAP, same
            // poll gating, so HIDE BUTTONS and the hangar hide
            // it the same way.
            worldMapButton = CreateTapButton("WorldMapButton", "WORLD MAP", 64f);
            RectTransform worldMapRect = worldMapButton.GetComponent<RectTransform>();
            worldMapRect.anchorMin = new Vector2(1f, 1f);
            worldMapRect.anchorMax = new Vector2(1f, 1f);
            worldMapRect.anchoredPosition = new Vector2(-(safeRight + 383f), -(safeTop + 48f));
            Text worldMapLabelText = worldMapButton.GetComponentInChildren<Text>();
            if (worldMapLabelText != null)
            {
                worldMapLabelText.fontSize = 14;
            }
            FitButtonToLabel(worldMapButton.gameObject, 150f, 20f);
            SetRimColor(worldMapButton.gameObject, RimMapBlue);
            // Recentre on the fitted widths: right edge 10 px left of GALAXY MAP.
            worldMapRect.anchoredPosition = new Vector2(
                -(safeRight + 193f + mapRect.sizeDelta.x + 10f + worldMapRect.sizeDelta.x * 0.5f),
                -(safeTop + 48f));
            worldMapButton.onClick.AddListener(OnWorldMapTapped);
            worldMapButton.gameObject.SetActive(false);

            // 2026-12-02 (Jesse): HIDE BUTTONS toggle — tap = hide
            // every gameplay button except the joystick, FIRE, DEST
            // and this toggle; tap again = bring them all back. The
            // label shows the action ("HIDE BUTTONS" while shown,
            // "SHOW BUTTONS" while hidden). Position: upper-left,
            // right of DEST / DOCK (right edge +246) and below the
            // stats panel (bottom edge +612) — centre (safeLeft+340,
            // safeBottom+562), 130x80 as fitted to "SHOW BUTTONS"
            // (the wider label, 14 pt like the other long-label
            // buttons). Created with the wider label so the fit
            // never clips when the label swaps; the toggle itself is
            // never hidden, or the player could not bring the
            // buttons back.
            hideButtonsButton = CreateTapButton("HideButtonsButton", "SHOW BUTTONS", 64f);
            RectTransform hideButtonsRect = hideButtonsButton.GetComponent<RectTransform>();
            hideButtonsRect.anchorMin = new Vector2(0f, 0f);
            hideButtonsRect.anchorMax = new Vector2(0f, 0f);
            hideButtonsRect.anchoredPosition = new Vector2(safeLeft + 340f, safeBottom + 562f);
            Text hideButtonsLabelText = hideButtonsButton.GetComponentInChildren<Text>();
            if (hideButtonsLabelText != null)
            {
                // "SHOW BUTTONS" at the tap default 18 pt is ~147 px
                // wide — 14 pt fits it in the 130 px button.
                hideButtonsLabelText.fontSize = 14;
            }
            hideButtonsLabel = hideButtonsLabelText;
            FitButtonToLabel(hideButtonsButton.gameObject, 140f, ButtonLabelPad);
            hideButtonsButton.onClick.AddListener(OnHideButtonsTapped);

            // 2026-12-02 (Jesse): HIDE LABELS toggle — tap = hide
            // the word labels of every destination marker (icons
            // stay); tap again = bring the words back. The label
            // shows the action ("HIDE LABELS" while shown,
            // "SHOW LABELS" while hidden). Position: same row as
            // HIDE BUTTONS, 10 px to its right — centre
            // (safeLeft+474, safeBottom+562), 116.4x80 as fitted
            // to "SHOW LABELS" (the wider label, 14 pt like the
            // other long-label buttons). Created with the wider
            // label so the fit never clips when the label swaps.
            // Like every other gameplay button it hides with HIDE
            // BUTTONS (see hideableButtons below); the label state
            // itself is unaffected.
            hideLabelsButton = CreateTapButton("HideLabelsButton", "SHOW LABELS", 64f);
            RectTransform hideLabelsRect = hideLabelsButton.GetComponent<RectTransform>();
            hideLabelsRect.anchorMin = new Vector2(0f, 0f);
            hideLabelsRect.anchorMax = new Vector2(0f, 0f);
            hideLabelsRect.anchoredPosition = new Vector2(safeLeft + 474f, safeBottom + 562f);
            Text hideLabelsLabelText = hideLabelsButton.GetComponentInChildren<Text>();
            if (hideLabelsLabelText != null)
            {
                // "SHOW LABELS" at the tap default 18 pt is ~129 px
                // wide — 14 pt fits it in the 116.4 px button.
                hideLabelsLabelText.fontSize = 14;
            }
            hideLabelsLabel = hideLabelsLabelText;
            FitButtonToLabel(hideLabelsButton.gameObject, 140f, ButtonLabelPad);
            hideLabelsButton.onClick.AddListener(OnHideLabelsTapped);

            // 2026-12-05 (build #163, Jesse): SONAR toggle — tap
            // = hide the sonar scope box (dive-only panel); tap
            // again = show it. The label shows the action ("HIDE
            // SONAR" while shown, "SHOW SONAR" while hidden).
            // Position: top row with the other hide toggles —
            // centre (safeLeft+608, safeBottom+562), 113.2x80 as
            // fitted to "SHOW SONAR" (the wider label, 14 pt like
            // the other long-label toggles). The gap between HIDE
            // LABELS (right edge 532.2) and the tracker panel
            // (left edge 828) is the only free top-row strip: this
            // rect keeps 19.2 px clear of HIDE LABELS to the left
            // and 163.4 px clear of the tracker panel to the right,
            // and clears the DestPicker X modal (ends x 414) and
            // the GoF3 RightStick (top y 410) entirely. Created
            // with the short label so the first fit lands on the
            // round 84x80 floor, then sized to the wider label
            // ("SHOW SONAR") so the swap never clips — the same
            // two-step shape as HIDE BUTTONS. Build #414 (Jesse
            // 2026-12-18): the button is underwater-only — created
            // hidden, shown by the Update poll while diving (NOT
            // in hideableButtons; the poll gates HIDE BUTTONS).
            sonarButton = CreateTapButton("SonarButton", "SONAR", 64f);
            RectTransform sonarRect = sonarButton.GetComponent<RectTransform>();
            sonarRect.anchorMin = new Vector2(0f, 0f);
            sonarRect.anchorMax = new Vector2(0f, 0f);
            sonarRect.anchoredPosition = new Vector2(safeLeft + 608f, safeBottom + 562f);
            Text sonarLabelText = sonarButton.GetComponentInChildren<Text>();
            if (sonarLabelText != null)
            {
                // "SHOW SONAR" at the tap default 18 pt is ~125 px
                // wide — 14 pt fits it in the 113.2 px button.
                sonarLabelText.fontSize = 14;
                // Size to the wider label ("SHOW SONAR"), like HIDE
                // BUTTONS is sized to "SHOW BUTTONS" — the swap
                // never clips when the label changes.
                sonarLabelText.text = "SHOW SONAR";
            }
            sonarLabel = sonarLabelText;
            FitButtonToLabel(sonarButton.gameObject, 140f, ButtonLabelPad);
            sonarButton.onClick.AddListener(OnSonarTapped);
            UpdateSonarLabel();
            // Build #414: underwater-only — start hidden; the
            // Update poll shows it on the first diving frame.
            sonarButton.gameObject.SetActive(false);

            // 2026-12-08 (build #262, Jesse): WINGMEN — tap button
            // that opens the wingman command popup (the five GoF2
            // orders). Build #416 (Jesse): moved from the top-row
            // gap between SONAR and the tracker panel (746,562) to
            // directly below USE — centre (856,248), anchor (1,0),
            // anchoredPosition (-(safeRight+424), safeBottom+248),
            // 84x80, label "WINGMEN" at 14 pt (69.2 px in the
            // 73.9 px round fill, Liberation Sans via fontTools —
            // the same method as the other entries). 10 px gap
            // under USE (856,338); FISH moved left to (762,240)
            // to clear it (hud_layout_check.py proves the gaps).
            // Lime rim (the wingman / friendly-green colour, same
            // as the radar wingman dots). Hidden when the player
            // owns 0 wingmen — the
            // Update poll owns that (see UpdateWingmanButton),
            // NOT hideableButtons, so the hide can never fight
            // the poll. The sizeDelta reset below is the TURRET /
            // STEALTH pattern: CreateTapButton's internal fit grows
            // a single-word 18 pt label ("WINGMEN" cannot wrap),
            // so the size is pinned back to 84x80 before the
            // 14 pt fit, exactly as the layout check models it.
            wingmanButton = CreateTapButton("WingmanButton", "WINGMEN", 84f);
            wingmanButtonObj = wingmanButton.gameObject;
            RectTransform wingmanRect = wingmanButtonObj.GetComponent<RectTransform>();
            wingmanRect.anchorMin = new Vector2(1f, 0f);
            wingmanRect.anchorMax = new Vector2(1f, 0f);
            wingmanRect.anchoredPosition = new Vector2(-(safeRight + 424f), safeBottom + 248f);
            wingmanRect.sizeDelta = new Vector2(84f, 80f);
            Text wingmanLabelText = wingmanButtonObj.GetComponentInChildren<Text>();
            if (wingmanLabelText != null)
            {
                wingmanLabelText.fontSize = 14;
            }
            FitButtonToLabel(wingmanButtonObj, 84f, ButtonLabelPad);
            SetRimColor(wingmanButtonObj, RimLime);
            wingmanButton.onClick.AddListener(OnWingmanTapped);
            // Hidden until the Update poll sees owned wingmen —
            // a fresh save owns none, so the button starts off.
            wingmanButtonObj.SetActive(false);

            // 2026-12-05 (build #163, Jesse — correction of the
            // #156 SPEED button): RADAR toggle — tap = hide the
            // radar scope box; tap again = show it. The label
            // shows the action ("HIDE RADAR" while shown, "SHOW
            // RADAR" while hidden). Position: the #156 SPEED
            // spot, left side, directly above DOCK — centre
            // (safeLeft+187, safeBottom+250), 112.4x80 as fitted
            // to "SHOW RADAR" (the wider label, 14 pt like the
            // other long-label toggles). The only free 84x80+
            // spot on the left: the left column is packed with
            // 10 px gaps (DEST / AUTO / KAHDOR / LOCK /
            // joystick), and this rect keeps exactly 10 px clear
            // of DOCK below and of the GoF2 BRAKE / Space
            // Commander TARGET spot above, 12.8 px clear of the
            // joystick to the left and of the sonar / radar panel
            // to the right. Created with the short label so the
            // first fit lands on the round 84x80 floor, then
            // sized to the wider label ("SHOW RADAR") so the swap
            // never clips — the same two-step shape as HIDE
            // BUTTONS. The button itself stays visible so the
            // radar can always be brought back; it hides with
            // HIDE BUTTONS like every other gameplay button (see
            // hideableButtons below).
            radarButton = CreateTapButton("RadarButton", "RADAR", 64f);
            RectTransform radarRect = radarButton.GetComponent<RectTransform>();
            radarRect.anchorMin = new Vector2(0f, 0f);
            radarRect.anchorMax = new Vector2(0f, 0f);
            radarRect.anchoredPosition = new Vector2(safeLeft + 187f, safeBottom + 250f);
            Text radarLabelText = radarButton.GetComponentInChildren<Text>();
            if (radarLabelText != null)
            {
                // "SHOW RADAR" at the tap default 18 pt is ~124 px
                // wide — 14 pt fits it in the 112.4 px button.
                radarLabelText.fontSize = 14;
                // Size to the wider label ("SHOW RADAR"), like HIDE
                // BUTTONS is sized to "SHOW BUTTONS" — the swap
                // never clips when the label changes.
                radarLabelText.text = "SHOW RADAR";
            }
            radarLabel = radarLabelText;
            FitButtonToLabel(radarButton.gameObject, 140f, ButtonLabelPad);
            radarButton.onClick.AddListener(OnRadarTapped);
            UpdateRadarLabel();

            // 2026-12-02 (Jesse): KAHDOR button — tap = open the
            // Kahdor destination picker (a jump through the
            // portal needs the Khador Drive fitted; see the Update
            // poll below, which shows this button only while one
            // is). Position: same toggles row as HIDE BUTTONS /
            // HIDE LABELS — centre (safeLeft+726.75,
            // safeBottom+562), 84x80 as fitted (round: 84 is the
            // 84x80 floor, and "KAHDOR" at 14 pt is 59.9 px, which
            // fits the 0.88x84 round fill). Created with the
            // STEALTH shape (CreateTapButton + FitButtonToLabel to
            // 84f, then SetActive(false) — the poll shows it).
            // NOT in hideableButtons: the poll gates it with
            // !ButtonsHidden (same as STEALTH / BOOST).
            kahdorButton = CreateTapButton("KahdorButton", "KAHDOR\n0 CELLS", 64f);
            RectTransform kahdorRect = kahdorButton.GetComponent<RectTransform>();
            kahdorRect.anchorMin = new Vector2(0f, 0f);
            kahdorRect.anchorMax = new Vector2(0f, 0f);
            kahdorRect.anchoredPosition = new Vector2(safeLeft + 29f, safeBottom + 332f);
            Text kahdorLabelText = kahdorButton.GetComponentInChildren<Text>();
            if (kahdorLabelText != null)
            {
                kahdorLabelText.fontSize = 14;
            }
            kahdorLabel = kahdorLabelText;
            FitButtonToLabel(kahdorButton.gameObject, 84f, StripLabelPad);
            SetRimColor(kahdorButton.gameObject, RimViolet);
            kahdorButton.onClick.AddListener(OnKahdorTapped);
            kahdorButton.gameObject.SetActive(false);

            // 2026-12-04 (build #97, Jesse): EQUIP removed — the
            // button is gone (not in the reference image). The
            // in-flight loadout panel (LoadoutPanel.cs) is
            // untouched and still opens from the hangar's Equip tab.

            // 2026-11-30 (Jesse): SPEED SLIDER — GoF2-style throttle,
            // vertical on the right edge, LEFT of the STOP button (STOP
            // spans x right 228–308; the slider spans 330–370) and clear
            // of the BOOST / MISSILE column (x right 128–208) and the
            // right-edge button column (x right 16–80). Drag up = faster,
            // down = slower, bottom = stop; tapping the track jumps the
            // knob there. The track is 40x228, centred at
            // safeBottom+174 (y 60–288); the % label sits below it.
            // 2026-12-04 (build #97, Jesse): the track is 72 px
            // shorter — at 300 tall its top edge (360) blocked
            // row B's TASK, which needs to start at x +908 for the
            // four 84 px buttons to fit with 10 px gaps; at 228
            // the top edge (288) clears row B's bottom edge (298)
            // by 10 px. Same x position, same behaviour.
            // 2026-12-25 (Jesse): blue slide speed bar
            // transparent like the other buttons (their
            // fill alpha is 0.80). Track + blue fill are
            // 0.55 each, so the filled part composites to
            // ~0.80 over the scene — see-through, blue tint
            // and % label still readable. Knob 0.80.
            GameObject sliderTrackObj = new GameObject("SpeedSliderTrack");
            sliderTrackObj.transform.SetParent(canvasObj.transform, false);
            Image sliderTrackImage = sliderTrackObj.AddComponent<Image>();
            sliderTrackImage.color = new Color(0.08f, 0.08f, 0.10f, 0.55f);
            sliderTrackImage.raycastTarget = true;
            speedSliderTrackRect = sliderTrackObj.GetComponent<RectTransform>();
            speedSliderTrackRect.anchorMin = new Vector2(1f, 0f);
            speedSliderTrackRect.anchorMax = new Vector2(1f, 0f);
            speedSliderTrackRect.pivot = new Vector2(0.5f, 0.5f);
            speedSliderTrackRect.anchoredPosition = new Vector2(-(safeRight + 350f), safeBottom + 174f);
            speedSliderTrackRect.sizeDelta = new Vector2(SpeedSliderWidth, SpeedSliderHeight);
            SpeedSliderHandler sliderHandler = sliderTrackObj.AddComponent<SpeedSliderHandler>();
            sliderHandler.owner = this;
            sliderHandler.trackRect = speedSliderTrackRect;

            GameObject sliderFillObj = new GameObject("SpeedSliderFill");
            sliderFillObj.transform.SetParent(sliderTrackObj.transform, false);
            Image sliderFillImage = sliderFillObj.AddComponent<Image>();
            sliderFillImage.color = new Color(0.05f, 0.55f, 0.75f, 0.55f);
            sliderFillImage.raycastTarget = false;
            speedSliderFillRect = sliderFillObj.GetComponent<RectTransform>();
            speedSliderFillRect.anchorMin = new Vector2(0.5f, 0f);
            speedSliderFillRect.anchorMax = new Vector2(0.5f, 0f);
            speedSliderFillRect.pivot = new Vector2(0.5f, 0f);
            speedSliderFillRect.anchoredPosition = Vector2.zero;
            speedSliderFillRect.sizeDelta = new Vector2(SpeedSliderWidth, SpeedSliderHeight * SpeedSliderFraction);

            GameObject sliderKnobObj = new GameObject("SpeedSliderKnob");
            sliderKnobObj.transform.SetParent(sliderTrackObj.transform, false);
            Image sliderKnobImage = sliderKnobObj.AddComponent<Image>();
            sliderKnobImage.color = new Color(1f, 1f, 1f, 0.80f);
            sliderKnobImage.raycastTarget = false;
            speedSliderKnobRect = sliderKnobObj.GetComponent<RectTransform>();
            speedSliderKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            speedSliderKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            speedSliderKnobRect.pivot = new Vector2(0.5f, 0.5f);
            speedSliderKnobRect.sizeDelta = new Vector2(56f, 20f);
            speedSliderKnobRect.anchoredPosition = new Vector2(0f,
                -SpeedSliderHeight * 0.5f + SpeedSliderHeight * SpeedSliderFraction);

            GameObject sliderLabelObj = new GameObject("SpeedSliderLabel");
            sliderLabelObj.transform.SetParent(canvasObj.transform, false);
            Text sliderLabelText = sliderLabelObj.AddComponent<Text>();
            sliderLabelText.font = UiFont();
            sliderLabelText.fontSize = 16;
            sliderLabelText.color = Color.white;
            sliderLabelText.alignment = TextAnchor.MiddleCenter;
            sliderLabelText.text = Mathf.RoundToInt(SpeedSliderFraction * 100f) + "%";
            sliderLabelText.raycastTarget = false;
            RectTransform sliderLabelRect = sliderLabelText.rectTransform;
            sliderLabelRect.anchorMin = new Vector2(1f, 0f);
            sliderLabelRect.anchorMax = new Vector2(1f, 0f);
            sliderLabelRect.pivot = new Vector2(0.5f, 0.5f);
            sliderLabelRect.anchoredPosition = new Vector2(-(safeRight + 350f), safeBottom + 42f);
            sliderLabelRect.sizeDelta = new Vector2(64f, 24f);
            speedSliderLabel = sliderLabelText;
            lastSpeedSliderFraction = SpeedSliderFraction;

            // 2026-12-03 (build #82): the maneuver radials (4
            // mains' option grids + the tap-outside blocker) build
            // here, after every other canvas child, so the options
            // sit on top. A failure here must never kill the
            // pickers below (same per-modal try/catch pattern).
            try { BuildManeuverRadials(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                airRollAOptions = null;
                airRollBOptions = null;
                groundRollAOptions = null;
                groundRollBOptions = null;
                maneuverBlockerObj = null;
            }

            // 2026-12-02 (Jesse): each modal builds on its own —
            // a failure in one picker must never kill the others,
            // the hideableButtons list, or the label sync below
            // (a half-built UI hid the HIDE BUTTONS toggle's
            // effect and left DEST dead with no message). The
            // pickers rebuild on demand when first opened, so a
            // failed build here is recoverable, not fatal.
            try { BuildDestPicker(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                destPickerCanvasObj = null;
                destPickerObj = null;
                destPickerContent = null;
                destPickerScroll = null;
            }
            // 2026-12-08 (build #262, Jesse): the WINGMEN command
            // popup builds on its own, like the pickers above — a
            // failure here must never kill the hideableButtons list
            // or the label sync below. It rebuilds on demand when
            // first opened, so a failed build here is recoverable.
            try { BuildWingmanPopup(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                wingmanPopupCanvasObj = null;
                wingmanPopupObj = null;
                wingmanCountText = null;
                wingmanOrderText = null;
                wingmanGunText = null;
                wingmanFireAtWillButton = null;
                wingmanAttackTargetButton = null;
                wingmanSecureWaypointButton = null;
                wingmanGunButton = null;
                wingmanGunLabel = null;
            }
            try { BuildKahdorPicker(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                kahdorPickerObj = null;
                kahdorPickerContent = null;
            }
            try { BuildGalaxyMap(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                galaxyMapPicker = null;
                galaxyMapContent = null;
            }
            try { BuildSelfDestructDialog(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                selfDestructDialogObj = null;
            }

            // 2026-12-02 (Jesse): HIDE BUTTONS — the always-visible
            // gameplay buttons this toggle hides. Conditional ones
            // (DIVE / ASCEND / ROLL / STEALTH / BOOST) are NOT
            // listed: the Update poll gates them with !ButtonsHidden
            // instead, so the hide can never fight the poll's
            // change-detection flags (a forced SetActive here would
            // leave the flag stale and the button stuck hidden or
            // shown). 2026-12-02 (build #49): AUTO FIRE joins them
            // — the GoF3 preset hides it, so the poll gates it with
            // !ButtonsHidden AND the scheme (same convention). FIRE,
            // DEST, the joystick and the toggle itself stay visible
            // by design and are not listed either; the DEST picker
            // and self-destruct dialog are modals, not HUD buttons.
            hideableButtons.Add(lockButton.gameObject);
            hideableButtons.Add(autoButton.gameObject);
            hideableButtons.Add(dockButton.gameObject);
            hideableButtons.Add(brakeObj);
            hideableButtons.Add(stopButton.gameObject);
            hideableButtons.Add(selfDestructButton.gameObject);
            hideableButtons.Add(autoDockButton.gameObject);
            hideableButtons.Add(turretButton.gameObject);
            hideableButtons.Add(manualAimButton.gameObject);
            hideableButtons.Add(missileButton.gameObject);
            hideableButtons.Add(lookButton.gameObject);
            hideableButtons.Add(interactButton.gameObject);
            // 2026-12-05 (build #138 — Jesse: 360 buttons): 360 H
            // + 360 V hide with LOOK (gameplay HUD only — garage /
            // menu / photo mode / HIDE BUTTONS), exactly like LOOK.
            hideableButtons.Add(pan360HButton.gameObject);
            hideableButtons.Add(pan360VButton.gameObject);
            hideableButtons.Add(camButton.gameObject);
            // 2026-12-06 (Jesse, build #180): the +/− zoom buttons
            // are gone — nothing to hide here any more.
            hideableButtons.Add(missionsButton.gameObject);
            hideableButtons.Add(flyButton.gameObject);
            hideableButtons.Add(driveButton.gameObject);
            hideableButtons.Add(pauseButton.gameObject);
            hideableButtons.Add(freezeButton.gameObject);
            // 2026-12-02 (Jesse): the HIDE LABELS toggle hides
            // with the rest — it is a HUD button, not one of the
            // stay-visible three (joystick, FIRE, DEST) plus the
            // HIDE BUTTONS toggle. Its label state is independent
            // and is untouched by the hide.
            hideableButtons.Add(hideLabelsButton.gameObject);
            // 2026-12-05 (build #163, Jesse): the RADAR toggle
            // hides with the rest, like HIDE LABELS — its radar
            // state is independent and untouched by the hide.
            // Build #414: SONAR is NOT here — underwater-only,
            // owned by the Update poll (see above).
            hideableButtons.Add(radarButton.gameObject);
            // Apply the restored choice (Awake) so a restart opens
            // in the state the player left.
            ApplyButtonsHidden();
            UpdateHideButtonsLabel();
            UpdateHideLabelsLabel();
            UpdateRadarLabel();
            UpdateSonarLabel();
        }

        // 2026-11-30 (Jesse): GoF2-style destination picker popup
        // (the "Asteroid field / Kaamo Station / Jumpgate" popup in
        // Jesse's GoF2 screenshots). Layout (reference 1280x720):
        // a dim fullscreen blocker (tap outside = close) with a
        // centred 560x600 panel: title, X button, and a ScrollRect
        // of destination rows (GarageUI's ScrollRect + RectMask2D
        // pattern — the stencil Mask failed on Jesse's phone in
        // fix2, so no Mask is used anywhere here either). Rows are
        // built fresh on every open from TargetLockSystem's live
        // list, so stations added while playing show up. Built
        // hidden; OpenDestPicker shows it.
        /// <summary>Build 85: the touch canvas root — the KAHDOR
        /// picker, galaxy map and world map parent to it (no own
        /// canvas, see BuildDestPicker). The DEST picker has its
        /// own canvas since build #205. Null until BuildUI
        /// runs.</summary>
        public Transform TouchCanvasTransform
        {
            get { return canvasObj != null ? canvasObj.transform : null; }
        }

        /// <summary>Build 85: raise the touch canvas above the
        /// garage canvas (100) while a picker / map is open over
        /// the garage, so the garage panel cannot hide it (the
        /// KAHDOR picker, galaxy map and world map are
        /// touch-canvas children — see BuildDestPicker). The DEST
        /// picker no longer uses this (build #205: it has its own
        /// canvas). From the HUD the garage is closed and no raise
        /// is needed; the touch canvas is already the top gameplay
        /// canvas. Restored to 50 on close. The picker's own dim
        /// blocker is a later sibling on the same canvas, so it
        /// sits above the HUD buttons and eats their touches
        /// while the picker is open.</summary>
        public void SetTouchCanvasAboveGarage(bool above)
        {
            if (touchCanvas == null)
            {
                return;
            }
            touchCanvas.sortingOrder = above ? 120 : 50;
        }

        private void BuildDestPicker()
        {
            // 2026-12-07 (build #205, Jesse): the picker lives on
            // its OWN runtime canvas (sortingOrder 120) again —
            // the SaveSlotPicker shape (separate canvas GameObject,
            // Canvas + CanvasScaler 1280x720 / match 0.5 +
            // GraphicRaycaster, ScreenSpaceOverlay). Build 85
            // reverted it to a plain child of the touch canvas to
            // fix the "…unavailable" build failures, but that
            // shape broke the garage path completely: opening a
            // hangar calls HangarView.Show, which calls
            // MobileControls.SetVisible(false), which deactivates
            // the WHOLE touch canvas — so the picker, as its
            // child, could never show from any hangar, however
            // high the canvas was raised (the build-85 raise only
            // fixes sorting order, not a deactivated canvas).
            // Tapping garage DEST did nothing at all, with no
            // toast, because every guard in OpenDestPicker passed.
            // The own canvas is never deactivated by SetVisible,
            // so the picker survives the hangar; the touch canvas
            // stays inactive in the garage, so no gameplay control
            // can leak over the hangar. Build 85's correlation
            // claim (the own-canvas move itself broke the builds)
            // named no mechanism, and the identical shape works
            // today in SaveSlotPicker / LoadoutPanel / SkyRingCourse
            // — and if this build ever fails, the on-demand retry
            // in OpenDestPicker still reports "DEST unavailable"
            // instead of failing silently. The picker itself is
            // built hidden; OpenDestPicker shows it.
            GameObject canvasGO = new GameObject("DestPickerCanvas");
            canvasGO.transform.SetParent(transform, false);
            Canvas pickerCanvas = canvasGO.AddComponent<Canvas>();
            pickerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pickerCanvas.sortingOrder = 120;
            CanvasScaler pickerScaler = canvasGO.AddComponent<CanvasScaler>();
            pickerScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            pickerScaler.referenceResolution = new Vector2(1280f, 720f);
            pickerScaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            destPickerCanvasObj = canvasGO;
            try
            {
                destPickerObj = new GameObject("DestPicker");
                destPickerObj.transform.SetParent(canvasGO.transform, false);
                RectTransform pickerRect = destPickerObj.AddComponent<RectTransform>();
                pickerRect.anchorMin = Vector2.zero;
                pickerRect.anchorMax = Vector2.one;
                pickerRect.offsetMin = Vector2.zero;
                pickerRect.offsetMax = Vector2.zero;

                // Dim blocker: taps outside the panel close the popup.
                // It is a sibling UNDER the panel (added first), so
                // taps on the panel never reach it.
                TryBuildChrome("DestPicker blocker", () =>
                {
                    GameObject blockerObj = new GameObject("DestPickerBlocker");
                    blockerObj.transform.SetParent(destPickerObj.transform, false);
                    Image blockerImage = blockerObj.AddComponent<Image>();
                    blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
                    RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
                    blockerRect.anchorMin = Vector2.zero;
                    blockerRect.anchorMax = Vector2.one;
                    blockerRect.offsetMin = Vector2.zero;
                    blockerRect.offsetMax = Vector2.zero;
                    Button blockerButton = blockerObj.AddComponent<Button>();
                    blockerButton.onClick.AddListener(CloseDestPicker);
                });

                // Centred panel.
                GameObject panelObj = new GameObject("DestPickerPanel");
                panelObj.transform.SetParent(destPickerObj.transform, false);
                Image panelImage = panelObj.AddComponent<Image>();
                panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
                RectTransform panelRect = panelObj.GetComponent<RectTransform>();
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.sizeDelta = new Vector2(560f, 600f);
                panelRect.anchoredPosition = Vector2.zero;

                // Title.
                TryBuildChrome("DestPicker title", () =>
                {
                    Text titleText = CreateLabel(panelObj.transform, "SELECT DESTINATION", 22);
                    RectTransform titleRect = titleText.rectTransform;
                    titleRect.anchorMin = new Vector2(0f, 1f);
                    titleRect.anchorMax = new Vector2(1f, 1f);
                    titleRect.pivot = new Vector2(0.5f, 1f);
                    titleRect.anchoredPosition = new Vector2(0f, -14f);
                    titleRect.sizeDelta = new Vector2(0f, 36f);
                });

                // X button, top-LEFT of the panel (build 24: plain
                // builder — see CreatePickerCloseButton). 2026-12-04
                // (build #97, Jesse): moved from top-right — the top
                // row's WORLD MAP button now sits where the X was
                // (no button may cover any other button); the
                // title is centred, so the top-left corner is free.
                TryBuildChrome("DestPicker close button", () =>
                {
                    Button closeButton = CreatePickerCloseButton(panelObj.transform, "DestPickerClose");
                    RectTransform closeRect = closeButton.GetComponent<RectTransform>();
                    closeRect.anchorMin = new Vector2(0f, 1f);
                    closeRect.anchorMax = new Vector2(0f, 1f);
                    closeRect.pivot = new Vector2(0f, 1f);
                    closeRect.anchoredPosition = new Vector2(10f, -10f);
                    closeButton.onClick.AddListener(CloseDestPicker);
                });

                // Scrollable row list (GarageUI pattern).
                GameObject scrollObj = new GameObject("DestPickerScroll",
                    typeof(RectTransform), typeof(ScrollRect));
                scrollObj.transform.SetParent(panelObj.transform, false);
                RectTransform scrollRectT = scrollObj.GetComponent<RectTransform>();
                scrollRectT.anchorMin = new Vector2(0f, 0f);
                scrollRectT.anchorMax = new Vector2(1f, 1f);
                scrollRectT.offsetMin = new Vector2(10f, 10f);
                scrollRectT.offsetMax = new Vector2(-44f, -58f);
                ScrollRect scroll = scrollObj.GetComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;

                GameObject viewportObj = new GameObject("DestPickerViewport",
                    typeof(RectTransform));
                viewportObj.transform.SetParent(scrollObj.transform, false);
                RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
                viewportRect.anchorMin = Vector2.zero;
                viewportRect.anchorMax = Vector2.one;
                viewportRect.offsetMin = Vector2.zero;
                viewportRect.offsetMax = Vector2.zero;
                Image viewportImage = viewportObj.AddComponent<Image>();
                viewportImage.color = new Color(1f, 1f, 1f, 0f);
                viewportObj.AddComponent<RectMask2D>();

                GameObject contentObj = new GameObject("DestPickerContent",
                    typeof(RectTransform));
                contentObj.transform.SetParent(viewportObj.transform, false);
                RectTransform contentRect = contentObj.GetComponent<RectTransform>();
                contentRect.anchorMin = new Vector2(0f, 1f);
                contentRect.anchorMax = new Vector2(1f, 1f);
                contentRect.pivot = new Vector2(0.5f, 1f);
                contentRect.anchoredPosition = Vector2.zero;
                contentRect.sizeDelta = new Vector2(0f, 0f);
                VerticalLayoutGroup contentLayout = contentObj.AddComponent<VerticalLayoutGroup>();
                contentLayout.spacing = 8f;
                contentLayout.padding = new RectOffset(4, 4, 4, 4);
                contentLayout.childControlWidth = true;
                contentLayout.childControlHeight = true;
                contentLayout.childForceExpandWidth = true;
                contentLayout.childForceExpandHeight = false;
                ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                // 2026-12-08 (build #301 — Jesse: "The Dest button
                // menu should have the scrollbar just like the
                // kahdor drive menu"): the same fix as build #286
                // for the Khador popup, same geometry (panel
                // 560x600, same offsets). The list is long and
                // drag-to-scroll on the rows risks tapping a
                // destination Button and jumping by accident. A
                // 24 px gold thumb on a dark track sits in the
                // 34 px strip at the panel's right edge, in the
                // same vertical span as the scroll area (below
                // the title, clear of the top-left close button).
                // It is a sibling of the scroll area, not a child
                // of the viewport, so dragging it can never hit a
                // row. Wired to the ScrollRect and always visible;
                // the existing drag-to-scroll on the list still
                // works.
                GameObject scrollbarObj = new GameObject("DestPickerScrollbar",
                    typeof(RectTransform), typeof(Image), typeof(Scrollbar));
                scrollbarObj.transform.SetParent(panelObj.transform, false);
                RectTransform scrollbarRect = scrollbarObj.GetComponent<RectTransform>();
                scrollbarRect.anchorMin = new Vector2(1f, 0f);
                scrollbarRect.anchorMax = new Vector2(1f, 1f);
                scrollbarRect.pivot = new Vector2(1f, 0.5f);
                scrollbarRect.offsetMin = new Vector2(-34f, 10f);
                scrollbarRect.offsetMax = new Vector2(-10f, -58f);
                Image scrollbarImage = scrollbarObj.GetComponent<Image>();
                scrollbarImage.color = new Color(0.16f, 0.18f, 0.24f, 0.90f);
                Scrollbar scrollbar = scrollbarObj.GetComponent<Scrollbar>();
                scrollbar.direction = Scrollbar.Direction.BottomToTop;
                GameObject handleObj = new GameObject("DestPickerScrollbarHandle",
                    typeof(RectTransform), typeof(Image));
                handleObj.transform.SetParent(scrollbarObj.transform, false);
                RectTransform handleRect = handleObj.GetComponent<RectTransform>();
                handleRect.anchorMin = Vector2.zero;
                handleRect.anchorMax = Vector2.one;
                handleRect.offsetMin = Vector2.zero;
                handleRect.offsetMax = Vector2.zero;
                Image handleImage = handleObj.GetComponent<Image>();
                handleImage.color = new Color(0.85f, 0.68f, 0.25f, 1f);
                scrollbar.handleRect = handleRect;
                scrollbar.targetGraphic = handleImage;
                ColorBlock scrollbarColors = scrollbar.colors;
                scrollbarColors.normalColor = new Color(0.85f, 0.68f, 0.25f, 1f);
                scrollbarColors.highlightedColor = new Color(0.95f, 0.78f, 0.35f, 1f);
                scrollbarColors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
                scrollbarColors.disabledColor = new Color(0.40f, 0.42f, 0.48f, 0.80f);
                scrollbar.colors = scrollbarColors;

                scroll.viewport = viewportRect;
                scroll.content = contentRect;
                scroll.verticalScrollbar = scrollbar;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
                scroll.verticalScrollbarSpacing = 0f;
                destPickerScroll = scroll;
                destPickerContent = contentObj.transform;
                destPickerObj.SetActive(false);
            }
            catch (System.Exception)
            {
                // A half-built picker must not leave a stray
                // empty canvas behind (the on-demand retry
                // would stack another one). Destroy the canvas
                // — the picker is its child, so it goes too —
                // null the fields, and let the caller log it.
                if (destPickerCanvasObj != null)
                {
                    Destroy(destPickerCanvasObj);
                    destPickerCanvasObj = null;
                }
                destPickerObj = null;
                destPickerContent = null;
                destPickerScroll = null;
                throw;
            }
        }

        // 2026-12-08 (build #262, Jesse): WINGMEN command popup —
        // the same modal shape as the DEST picker (own runtime
        // canvas, dim fullscreen blocker, centred panel, title, X
        // — tap outside = close), but a GRID of tap buttons, not a
        // scrollable row list and not a nested options menu: the
        // five GoF2 orders as a 2x2 grid (the gun row shows only
        // the switch-to action for the other gun, so four buttons
        // are ever visible). Panel 440x350, centred but shifted
        // down 25 px: title + three live status lines (count /
        // order / guns) + the grid + a FORMATION row (build #263)
        // at the bottom. The panel is a modal like the DEST picker
        // — while it is open the dim blocker swallows every touch,
        // so no HUD button under it can be tapped (Jesse's rule: no
        // button may cover up any other button — the DEST picker
        // is the same shape, and the check script does not model
        // modal panels, only their X / dialog buttons). The panel
        // is the smallest that fits the grid + status lines + the
        // FORMATION row, and its top edge (y 510) clears the WINGMEN
        // button (bottom 522) by 12 px — the 350 height is balanced
        // by the 25 px downward shift, so the top edge does not
        // move. Built hidden; OpenWingmanPopup shows it. Own canvas
        // at sortingOrder 121 (DEST is 120), above the garage (100)
        // and the hangar view (110).
        private void BuildWingmanPopup()
        {
            GameObject canvasGO = new GameObject("WingmanPopupCanvas");
            canvasGO.transform.SetParent(transform, false);
            Canvas popupCanvas = canvasGO.AddComponent<Canvas>();
            popupCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            popupCanvas.sortingOrder = 121;
            CanvasScaler popupScaler = canvasGO.AddComponent<CanvasScaler>();
            popupScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            popupScaler.referenceResolution = new Vector2(1280f, 720f);
            popupScaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            wingmanPopupCanvasObj = canvasGO;
            try
            {
                wingmanPopupObj = new GameObject("WingmanPopup");
                wingmanPopupObj.transform.SetParent(canvasGO.transform, false);
                RectTransform popupRect = wingmanPopupObj.AddComponent<RectTransform>();
                popupRect.anchorMin = Vector2.zero;
                popupRect.anchorMax = Vector2.one;
                popupRect.offsetMin = Vector2.zero;
                popupRect.offsetMax = Vector2.zero;

                // Dim blocker: taps outside the panel close the popup.
                // It is a sibling UNDER the panel (added first), so
                // taps on the panel never reach it.
                TryBuildChrome("WingmanPopup blocker", () =>
                {
                    GameObject blockerObj = new GameObject("WingmanPopupBlocker");
                    blockerObj.transform.SetParent(wingmanPopupObj.transform, false);
                    Image blockerImage = blockerObj.AddComponent<Image>();
                    blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
                    RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
                    blockerRect.anchorMin = Vector2.zero;
                    blockerRect.anchorMax = Vector2.one;
                    blockerRect.offsetMin = Vector2.zero;
                    blockerRect.offsetMax = Vector2.zero;
                    Button blockerButton = blockerObj.AddComponent<Button>();
                    blockerButton.onClick.AddListener(CloseWingmanPopup);
                });

                // Centred panel, shifted down 25 px so the 350 height
                // keeps the top edge at y 510 (see the header comment).
                GameObject panelObj = new GameObject("WingmanPopupPanel");
                panelObj.transform.SetParent(wingmanPopupObj.transform, false);
                Image panelImage = panelObj.AddComponent<Image>();
                panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
                RectTransform panelRect = panelObj.GetComponent<RectTransform>();
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.sizeDelta = new Vector2(440f, 350f);
                panelRect.anchoredPosition = new Vector2(0f, -25f);

                // Title.
                TryBuildChrome("WingmanPopup title", () =>
                {
                    Text titleText = CreateLabel(panelObj.transform, "WINGMEN", 22);
                    RectTransform titleRect = titleText.rectTransform;
                    titleRect.anchorMin = new Vector2(0f, 1f);
                    titleRect.anchorMax = new Vector2(1f, 1f);
                    titleRect.pivot = new Vector2(0.5f, 1f);
                    titleRect.anchoredPosition = new Vector2(0f, -14f);
                    titleRect.sizeDelta = new Vector2(0f, 36f);
                });

                // X button, top-LEFT of the panel (the build #97
                // DEST picker rule: the top row's WORLD MAP button
                // sits where a top-right X would be).
                TryBuildChrome("WingmanPopup close button", () =>
                {
                    Button closeButton = CreatePickerCloseButton(panelObj.transform, "WingmanPopupClose");
                    RectTransform closeRect = closeButton.GetComponent<RectTransform>();
                    closeRect.anchorMin = new Vector2(0f, 1f);
                    closeRect.anchorMax = new Vector2(0f, 1f);
                    closeRect.pivot = new Vector2(0f, 1f);
                    closeRect.anchoredPosition = new Vector2(10f, -10f);
                    closeButton.onClick.AddListener(CloseWingmanPopup);
                });

                // Live status lines (refreshed on every open by
                // RefreshWingmanPopup): the live wingman count,
                // the current order, and the current gun.
                wingmanCountText = CreateLabel(panelObj.transform, "Wingmen: 0 / 100", 16);
                RectTransform countRect = wingmanCountText.rectTransform;
                countRect.anchorMin = new Vector2(0f, 1f);
                countRect.anchorMax = new Vector2(1f, 1f);
                countRect.pivot = new Vector2(0.5f, 1f);
                countRect.anchoredPosition = new Vector2(0f, -56f);
                countRect.sizeDelta = new Vector2(0f, 24f);
                wingmanOrderText = CreateLabel(panelObj.transform, "Order: Fire at will", 14);
                RectTransform orderRect = wingmanOrderText.rectTransform;
                orderRect.anchorMin = new Vector2(0f, 1f);
                orderRect.anchorMax = new Vector2(1f, 1f);
                orderRect.pivot = new Vector2(0.5f, 1f);
                orderRect.anchoredPosition = new Vector2(0f, -82f);
                orderRect.sizeDelta = new Vector2(0f, 22f);
                wingmanGunText = CreateLabel(panelObj.transform, "Guns: Laser", 14);
                RectTransform gunRect = wingmanGunText.rectTransform;
                gunRect.anchorMin = new Vector2(0f, 1f);
                gunRect.anchorMax = new Vector2(1f, 1f);
                gunRect.pivot = new Vector2(0.5f, 1f);
                gunRect.anchoredPosition = new Vector2(0f, -106f);
                gunRect.sizeDelta = new Vector2(0f, 22f);

                // Command grid, 2x2 (200x56 buttons, 10 px gaps;
                // the widest label, "Secure next waypoint" at
                // 14 pt = 133.9 px, fits the 192 px strip fill).
                // Row 1: the two attack orders; row 2: the
                // waypoint order + the gun toggle.
                wingmanFireAtWillButton = CreateWingmanCommandButton(
                    panelObj.transform, "WingmanCmdFireAtWill",
                    "Fire at will", new Vector2(-105f, -18f));
                wingmanFireAtWillButton.onClick.AddListener(
                    () => OnWingmanOrderTapped(WingmanOrder.FireAtWill));
                wingmanAttackTargetButton = CreateWingmanCommandButton(
                    panelObj.transform, "WingmanCmdAttackTarget",
                    "Attack my target", new Vector2(105f, -18f));
                wingmanAttackTargetButton.onClick.AddListener(
                    () => OnWingmanOrderTapped(WingmanOrder.AttackMyTarget));
                wingmanSecureWaypointButton = CreateWingmanCommandButton(
                    panelObj.transform, "WingmanCmdSecureWaypoint",
                    "Secure next waypoint", new Vector2(-105f, -84f));
                wingmanSecureWaypointButton.onClick.AddListener(
                    () => OnWingmanOrderTapped(WingmanOrder.SecureWaypoint));
                // The gun button is built with the Laser-side
                // label; RefreshWingmanPopup corrects it on every
                // open (only one gun command is ever shown).
                wingmanGunButton = CreateWingmanCommandButton(
                    panelObj.transform, "WingmanCmdGun",
                    "Use EMP blaster", new Vector2(105f, -84f));
                wingmanGunLabel = wingmanGunButton.GetComponentInChildren<Text>();
                wingmanGunButton.onClick.AddListener(OnWingmanGunTapped);

                // 2026-12-08 (build #263, Jesse): FORMATION row —
                // the 6th row of the WINGMEN popup (§4.1, the primary
                // proposal: no new HUD button). A full-width strip
                // (420x40) at the bottom of the panel; its label
                // shows the current formation ("FORMATION: ROUTE")
                // and tapping it opens the formation picker. The
                // grid's bottom row ends at -112 (relative to the
                // panel centre); the row runs -120 to -160, 8 px
                // below it, 15 px above the panel's bottom edge.
                wingmanFormationRowButton = CreateWingmanCommandButton(
                    panelObj.transform, "WingmanCmdFormation",
                    "FORMATION: ROUTE", new Vector2(0f, -140f));
                RectTransform formationRowRect =
                    wingmanFormationRowButton.GetComponent<RectTransform>();
                formationRowRect.sizeDelta = new Vector2(420f, 40f);
                wingmanFormationRowLabel =
                    wingmanFormationRowButton.GetComponentInChildren<Text>();
                wingmanFormationRowButton.onClick.AddListener(OnFormationRowTapped);

                wingmanPopupObj.SetActive(false);
            }
            catch (System.Exception)
            {
                // Same half-built cleanup as BuildDestPicker: no
                // stray empty canvas left behind.
                if (wingmanPopupCanvasObj != null)
                {
                    Destroy(wingmanPopupCanvasObj);
                    wingmanPopupCanvasObj = null;
                }
                wingmanPopupObj = null;
                wingmanCountText = null;
                wingmanOrderText = null;
                wingmanGunText = null;
                wingmanFireAtWillButton = null;
                wingmanAttackTargetButton = null;
                wingmanSecureWaypointButton = null;
                wingmanGunButton = null;
                wingmanGunLabel = null;
                wingmanFormationRowButton = null;
                wingmanFormationRowLabel = null;
                throw;
            }
        }

        /// <summary>Builds one command button for the WINGMEN popup
        /// grid — a 200x56 strip (the widest label, "Secure next
        /// waypoint" at 14 pt, is 133.9 px in the 192 px strip
        /// fill), dark idle fill, positioned panel-centre-relative
        /// by anchoredPosition. Not CreateTapButton: that builds
        /// square round canvas children, not panel grid strips.</summary>
        private Button CreateWingmanCommandButton(Transform parent, string name,
            string label, Vector2 anchoredPosition)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = WingmanCmdIdleColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = WingmanCmdIdleColor;
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(200f, 56f);
            rect.anchoredPosition = anchoredPosition;
            Text labelText = CreateLabel(go.transform, label, 14);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        // DEST tap: toggle the picker (same tap pattern as the
        // other tap buttons). No live player vehicle = a toast,
        // no popup — there is nothing to fly.
        private void OnDestTapped()
        {
            // 2026-12-04 (build 83): tap diagnostic — a logcat
            // line proves the tap reached the handler, so the next
            // device test can tell a dead tap from a failed open.
            Debug.Log("[MobileControls] DEST tapped");
            AudioManager.PlayClick();
            if (destPickerObj != null && destPickerObj.activeSelf)
            {
                CloseDestPicker();
                return;
            }
            OpenDestPicker();
        }

        // 2026-12-02 (Jesse): DEST button inside the hangar —
        // opens the SAME picker the HUD DEST button opens, from
        // the garage. The flag tells OnDestRowTapped to close
        // the garage before engaging; it is only set when the
        // picker actually opened, so a refused open (no live
        // vehicle) can never close the garage on a later HUD
        // row tap.
        public void OpenDestPickerFromGarage()
        {
            AudioManager.PlayClick();
            destPickerFromGarage = OpenDestPicker();
        }

        // Build #367: GarageUI.CloseGarage closes a picker left
        // open over the garage (programmatic close — the picker
        // blocker covers LEAVE/CLOSE) so it never strands over
        // gameplay. Closing is a cancel: stays wherever it was.
        public bool IsDestPickerOpen
        {
            get { return destPickerObj != null && destPickerObj.activeSelf; }
        }

        public void CloseDestPickerFromStation()
        {
            CloseDestPicker();
        }

        private bool OpenDestPicker()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle == null || vehicle.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return false;
            }
            if (destPickerObj == null || destPickerContent == null)
            {
                // 2026-12-02 (Jesse): self-heal — if BuildUI
                // failed to build the picker, build it on demand
                // instead of refusing silently. DEST must never do
                // nothing with no message. Destroy the canvas
                // root (build #205), not just the picker — the
                // picker is its child, so it goes too, and no
                // empty canvas is left behind to stack on the
                // rebuild.
                if (destPickerCanvasObj != null)
                {
                    Destroy(destPickerCanvasObj);
                    destPickerCanvasObj = null;
                    destPickerObj = null;
                    destPickerContent = null;
                    destPickerScroll = null;
                }
                else if (destPickerObj != null)
                {
                    Destroy(destPickerObj);
                    destPickerObj = null;
                    destPickerContent = null;
                }
                try { BuildDestPicker(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildDestPicker failed on demand: "
                        + e.GetType().Name + ": " + e.Message);
                    Debug.LogException(e);
                }
            }
            if (destPickerObj == null || destPickerContent == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("DEST unavailable", 1.5f);
                }
                return false;
            }
            // 2026-12-02 (Jesse): the Kahdor picker is the same
            // modal shape, one picker at a time — opening DEST
            // closes it (and OpenKahdorPicker closes DEST back).
            // Same for the galaxy map, the loadout panel and the
            // ring popup.
            // 2026-12-02 (build 24): the close-other-modals +
            // row-rebuild step runs guarded — a throw here (e.g.
            // the destination list) used to kill the open
            // silently, with no toast and no picker. It is now
            // logged and reported with the same toast.
            // 2026-12-04 (build 83): split the guard — each close
            // is guarded on its own (CloseStep), and a failed row
            // rebuild still opens the picker (possibly empty) so
            // the button visibly works and the failure is logged,
            // instead of the tap doing nothing at all.
            CloseStep(CloseKahdorPicker, "CloseKahdorPicker");
            CloseStep(CloseGalaxyMap, "CloseGalaxyMap");
            CloseStep(LoadoutPanel.HideIfOpen, "LoadoutPanel.HideIfOpen");
            CloseStep(SkyRingCourse.ClosePopup, "SkyRingCourse.ClosePopup");
            try
            {
                RebuildDestPickerRows(vehicle.transform.position);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] RebuildDestPickerRows failed: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("DEST unavailable", 1.5f);
                }
            }
            // 2026-12-07 (build #205): no canvas raise here any
            // more — the picker lives on its own canvas at 120
            // (see BuildDestPicker), above the garage (100) and
            // the hangar view (110), whether the touch canvas is
            // active or not. From the HUD no raise was ever needed.
            destPickerObj.SetActive(true);
            if (destPickerScroll != null)
            {
                destPickerScroll.verticalNormalizedPosition = 1f;
            }
            // 2026-12-04 (build 84): open-success line — the
            // next device test proves open-vs-fail in logcat.
            Debug.Log("[MobileControls] DEST picker opened");
            return true;
        }

        private void CloseDestPicker()
        {
            // 2026-12-02 (Jesse): a cancel (X / blocker tap)
            // clears the from-garage flag too — closing without
            // choosing changes nothing, and the next HUD DEST
            // row tap must not close a garage that isn't open.
            destPickerFromGarage = false;
            if (destPickerObj != null)
            {
                destPickerObj.SetActive(false);
            }
            // 2026-12-07 (build #205): no canvas restore here any
            // more — the picker has its own canvas (see
            // BuildDestPicker); closing it never touched the touch
            // canvas, so there is nothing to put back.
        }

        // 2026-11-30 (Jesse): SELF-DESTRUCT confirm dialog — the
        // same modal shape as the DEST picker (dim fullscreen
        // blocker + centred panel, built hidden, last in BuildUI so
        // it sits on top of every other control). Two steps, both
        // required: step 1 asks "Are you really sure you want to
        // destruct your ship?" (YES / NO); step 2 asks "This will
        // destroy your ship. Are you absolutely sure?" (YES, DESTRUCT
        // / CANCEL). Only the step-2 YES destroys the ship, through
        // the existing death path. Tapping outside the panel is a
        // cancel (same as the picker's blocker = close).
        private void BuildSelfDestructDialog()
        {
            selfDestructDialogObj = new GameObject("SelfDestructDialog");
            selfDestructDialogObj.transform.SetParent(canvasObj.transform, false);
            RectTransform dialogRect = selfDestructDialogObj.AddComponent<RectTransform>();
            dialogRect.anchorMin = Vector2.zero;
            dialogRect.anchorMax = Vector2.one;
            dialogRect.offsetMin = Vector2.zero;
            dialogRect.offsetMax = Vector2.zero;

            // Dim blocker: swallows every touch outside the panel,
            // so no stick / button / slider input reaches the game
            // while the dialog is open. It is a Button (added first,
            // under the panel) — that also keeps ChaseCamera's
            // touch-anywhere look from claiming the touch, the same
            // way the DEST picker blocker does.
            GameObject blockerObj = new GameObject("SelfDestructBlocker");
            blockerObj.transform.SetParent(selfDestructDialogObj.transform, false);
            Image blockerImage = blockerObj.AddComponent<Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
            RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            Button blockerButton = blockerObj.AddComponent<Button>();
            blockerButton.onClick.AddListener(OnSelfDestructCancel);

            // Centred panel.
            GameObject panelObj = new GameObject("SelfDestructPanel");
            panelObj.transform.SetParent(selfDestructDialogObj.transform, false);
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 340f);
            panelRect.anchoredPosition = Vector2.zero;

            // Title (red — this is the destructive action).
            Text titleText = CreateLabel(panelObj.transform, "SELF-DESTRUCT", 24);
            titleText.color = new Color(1f, 0.35f, 0.30f, 1f);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -14f);
            titleRect.sizeDelta = new Vector2(0f, 36f);

            // Question (text swaps between the two steps).
            selfDestructQuestionText = CreateLabel(panelObj.transform, "", 20);
            RectTransform questionRect = selfDestructQuestionText.rectTransform;
            questionRect.anchorMin = new Vector2(0.5f, 0.5f);
            questionRect.anchorMax = new Vector2(0.5f, 0.5f);
            questionRect.pivot = new Vector2(0.5f, 0.5f);
            questionRect.anchoredPosition = new Vector2(0f, 30f);
            questionRect.sizeDelta = new Vector2(520f, 120f);

            // YES / NO row (240x64 each, 30 px side margins).
            selfDestructYesButton = CreateDialogButton(panelObj.transform,
                "SelfDestructYes", "YES", SelfDestructActiveColor, 20);
            RectTransform yesRect = selfDestructYesButton.GetComponent<RectTransform>();
            yesRect.anchorMin = new Vector2(0.5f, 0f);
            yesRect.anchorMax = new Vector2(0.5f, 0f);
            yesRect.pivot = new Vector2(0.5f, 0.5f);
            yesRect.anchoredPosition = new Vector2(-130f, 52f);
            selfDestructYesButton.onClick.AddListener(OnSelfDestructYes);
            selfDestructYesLabel = selfDestructYesButton.GetComponentInChildren<Text>();

            Button noButton = CreateDialogButton(panelObj.transform,
                "SelfDestructNo", "NO", new Color(0.12f, 0.14f, 0.18f, 0.85f), 20);
            RectTransform noRect = noButton.GetComponent<RectTransform>();
            noRect.anchorMin = new Vector2(0.5f, 0f);
            noRect.anchorMax = new Vector2(0.5f, 0f);
            noRect.pivot = new Vector2(0.5f, 0.5f);
            noRect.anchoredPosition = new Vector2(130f, 52f);
            noButton.onClick.AddListener(OnSelfDestructCancel);
            selfDestructNoLabel = noButton.GetComponentInChildren<Text>();

            selfDestructStep = 0;
            selfDestructDialogObj.SetActive(false);
        }

        // Wide (240x64) dialog button — CreateTapButton is square,
        // and YES, DESTRUCT does not fit in a square.
        private Button CreateDialogButton(Transform parent, string name, string label, Color color, int fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240f, 64f);
            Text labelText = CreateLabel(go.transform, label, fontSize);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        // SELF-DESTRUCT tap: open the confirm dialog. Guards (the
        // button is unreachable in the garage / pause / photo mode /
        // main menu because this whole canvas hides there — these are
        // belt-and-braces for any path that opens the dialog while
        // the vehicle is gone or another modal owns the screen):
        // no live vehicle, ship already destroyed, garage open,
        // pause open, photo mode active, dialogue open, DEST picker
        // open, dialog already open.
        private void OnSelfDestructTapped()
        {
            AudioManager.PlayClick();
            if (selfDestructDialogObj != null && selfDestructDialogObj.activeSelf)
            {
                return;
            }
            if (destPickerObj != null && destPickerObj.activeSelf)
            {
                return;
            }
            // 2026-12-03 (build #82): a maneuver radial and the
            // self-destruct dialog are mutually exclusive (the
            // radial's bottom option row overlaps the dialog's
            // YES/NO buttons) — the radial's blocker normally
            // catches this tap first, but if a radial is somehow
            // open, close it and do not open the dialog (same
            // guard as the DEST picker above). The reverse holds
            // too: the dialog's full-screen dim swallows every
            // touch, so a radial cannot open while it is open.
            if (openRadial != RadialNone)
            {
                CloseManeuverRadial();
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }
            if (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
            {
                return;
            }
            if (PhotoMode.IsPhotoModeActive)
            {
                return;
            }
            if (DialogueUI.IsDialogueOpen)
            {
                return;
            }
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle == null || vehicle.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return;
            }
            OpenSelfDestructStep(1);
        }

        private void OpenSelfDestructStep(int step)
        {
            selfDestructStep = step;
            if (selfDestructQuestionText != null)
            {
                selfDestructQuestionText.text = step == 1
                    ? "Are you really sure you want to destruct your ship?"
                    : "This will destroy your ship. Are you absolutely sure?";
            }
            if (selfDestructYesLabel != null)
            {
                selfDestructYesLabel.text = step == 1 ? "YES" : "YES, DESTRUCT";
            }
            if (selfDestructNoLabel != null)
            {
                selfDestructNoLabel.text = step == 1 ? "NO" : "CANCEL";
            }
            // Clear any input already in flight — a stick held or a
            // FIRE / BRAKE / STOP / BOOST hold mid-press when the
            // dialog opens must not keep driving the ship while the
            // player reads it. New touches cannot reach the controls
            // at all: the fullscreen blocker sits on top of them.
            // The world itself stays live (no timeScale change) —
            // the DEST picker precedent, not the pause menu's: this
            // is a quick confirm, and pausing would tangle with the
            // death path's scaled 1.5 s beat (WaitForSeconds) and
            // with the pause menu's own timeScale ownership.
            ResetJoystick();
            FireHeld = false;
            BrakeHeld = false;
            SetStopLatched(false);
            BoostHeld = false;
            DiveHeld = false;
            AscendHeld = false;
            if (selfDestructDialogObj != null)
            {
                selfDestructDialogObj.SetActive(true);
            }
        }

        // YES: step 1 advances to the final confirm; step 2 is the
        // only path that destroys the ship.
        private void OnSelfDestructYes()
        {
            AudioManager.PlayClick();
            if (selfDestructStep == 1)
            {
                OpenSelfDestructStep(2);
                return;
            }
            if (selfDestructStep == 2)
            {
                ConfirmSelfDestruct();
            }
        }

        // NO / CANCEL / tap outside: abort cleanly — no penalty,
        // no state change, the game continues exactly as before.
        private void OnSelfDestructCancel()
        {
            AudioManager.PlayClick();
            CloseSelfDestructDialog();
        }

        private void CloseSelfDestructDialog()
        {
            selfDestructStep = 0;
            if (selfDestructDialogObj != null)
            {
                selfDestructDialogObj.SetActive(false);
            }
        }

        // The second YES. Disengage the autopilot first (a
        // self-destructing ship must not keep autopiloting through
        // the death beat), then destroy the ship through the EXISTING
        // death path — no duplicate death logic here:
        // VehicleHealth.ApplyDamage sets Destroyed, fires OnDestroyed,
        // and calls GameManager.RespawnPlayer() (explosion SFX, the
        // "Vehicle destroyed" toast, the 1.5 s beat, then the dock
        // autosave load; the nearest-garage respawn is the fallback
        // when there is no autosave yet — that fallback's 100 cr fee
        // is the existing death flow's, unchanged; the autosave path
        // itself charges nothing). Calling RespawnPlayer() directly
        // would be wrong: its autosave coroutine skips the reload
        // when the vehicle is not Destroyed.
        private void ConfirmSelfDestruct()
        {
            CloseSelfDestructDialog();
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle == null || vehicle.Health <= 0f)
            {
                return;
            }
            vehicle.DisengageAutopilot();
            VehicleHealth health = vehicle.GetComponent<VehicleHealth>();
            if (health == null || health.Destroyed)
            {
                return;
            }
            // Hull-only damage, bypassing the shield/armour pools:
            // ApplyDamage(MaxHealth) would be absorbed by a fitted
            // shield or armour and the vehicle would survive its
            // own self-destruct. Self-destruct must always destroy.
            health.BypassEmergencySystem = true;
            health.ApplyDamageToHull(health.MaxHealth);
        }

        /// <summary>Rebuilds the picker rows from the live
        /// destination list (nearest-first + Jumpgate last). Each
        /// row shows the name and the live distance; the row for
        /// the destination the autopilot is already flying to is
        /// tinted blue, like the AUTO button while engaged.</summary>
        private void RebuildDestPickerRows(Vector3 fromPos)
        {
            for (int i = destPickerContent.childCount - 1; i >= 0; i--)
            {
                Destroy(destPickerContent.GetChild(i).gameObject);
            }
            // 2026-12-04 (build 84): each list and each row is
            // guarded on its own — one bad destination (a mission
            // with a bad target, a station row that fails to build)
            // skips that row instead of emptying the whole picker.
            // A toast plus a working (even if partial) picker beats
            // a dead button.
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            string activeName = lockSystem != null && lockSystem.HasStationLock
                ? lockSystem.StationTargetName
                : null;
            try
            {
                List<TargetLockSystem.AutopilotDestination> destinations =
                    TargetLockSystem.GetAutopilotDestinations();
                for (int i = 0; i < destinations.Count; i++)
                {
                    try
                    {
                        AddDestPickerRow(destinations[i], fromPos, activeName);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[MobileControls] DEST row skipped: "
                            + e.GetType().Name + ": " + e.Message);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] DEST station list failed: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
            }
            // 2026-12-02 (build 32, Jesse): the active missions
            // list after the stations (nearest first) — same rows,
            // same tap, engaging the mission target through
            // EngageDestination's mission dispatch.
            try
            {
                List<TargetLockSystem.AutopilotDestination> missions =
                    TargetLockSystem.GetMissionDestinations();
                for (int i = 0; i < missions.Count; i++)
                {
                    try
                    {
                        AddDestPickerRow(missions[i], fromPos, activeName);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[MobileControls] DEST mission row skipped: "
                            + e.GetType().Name + ": " + e.Message);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] DEST mission list failed: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
            }
        }

        // One DEST picker row (station, gate or mission) — the
        // 2026-12-01 tap handler lives here so the row that took
        // pointer-down is the row that fires, however far the list
        // glided under the finger.
        private void AddDestPickerRow(TargetLockSystem.AutopilotDestination dest,
            Vector3 fromPos, string activeName)
        {
            // Build #391 (Jesse): a destination in another world is
            // tens/hundreds of km away only because worlds sit at
            // x-offsets in one shared space — that number is not a
            // flyable distance. Cross-world rows name the world;
            // same-world rows keep the live metres.
            string label = dest.World != GameManager.CurrentWorld
                ? dest.Name + " — " + GalaxyTravel.DisplayName(dest.World)
                : dest.Name + " — "
                    + Mathf.RoundToInt(Vector3.Distance(dest.Position, fromPos)).ToString("N0") + " m";
            GameObject rowObj = new GameObject("DestRow_" + dest.Name);
            rowObj.transform.SetParent(destPickerContent, false);
            Image rowImage = rowObj.AddComponent<Image>();
            bool isActive = activeName != null && activeName == dest.Name;
            // Build #528 (v520, Jesse): the VEX battle row is
            // purple like his target icon / radar contact, so
            // it reads at a glance in the DEST picker.
            bool isVexRow = dest.IsMission && dest.MissionId == "story_7";
            rowImage.color = isActive
                ? new Color(0.05f, 0.55f, 0.75f, 0.90f)
                : isVexRow
                ? new Color(0.35f, 0.12f, 0.50f, 0.90f)
                : new Color(0.12f, 0.14f, 0.18f, 0.85f);
            rowImage.raycastTarget = true;
            Button rowButton = rowObj.AddComponent<Button>();
            ColorBlock colors = rowButton.colors;
            colors.normalColor = rowImage.color;
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            rowButton.colors = colors;
            LayoutElement layout = rowObj.AddComponent<LayoutElement>();
            layout.preferredHeight = 56f;
            Text rowText = CreateLabel(rowObj.transform, label, 20);
            RectTransform rowTextRect = rowText.rectTransform;
            rowTextRect.anchorMin = Vector2.zero;
            rowTextRect.anchorMax = Vector2.one;
            rowTextRect.offsetMin = new Vector2(12f, 0f);
            rowTextRect.offsetMax = new Vector2(-12f, 0f);
            rowText.alignment = TextAnchor.MiddleLeft;
            // Capture per-row (a loop-variable closure would
            // send every row to the last destination).
            // 2026-12-01 (Jesse): DEST sometimes didn't work —
            // the rows live in a ScrollRect, and a tap that
            // moved the finger even slightly scrolled the list
            // under it, so pointer-up landed on another row (or
            // empty space) and the Button's click never fired.
            // The tap handler below fires on the row that took
            // pointer-down whenever the finger barely moved — a
            // tap, not a scroll — however far the list glided.
            // The Button stays for its pressed-state visuals
            // only (no onClick listener, so nothing double-fires).
            TargetLockSystem.AutopilotDestination captured = dest;
            DestRowTapHandler tapHandler = rowObj.AddComponent<DestRowTapHandler>();
            tapHandler.onTap = delegate { OnDestRowTapped(captured); };
        }

        // A picker row was tapped: engage the autopilot to that
        // destination (the same code path AUTO uses) and close the
        // popup. The lock system owns the toast ("AUTOPILOT — …").
        // 2026-11-30 (Jesse): the pick already called
        // EngageDestination — but the engagement was dropped on the
        // next VehicleController.Update by its "any player input
        // disengages" guard: the driving input that brought the
        // player to the picker (stick still deflected, BRAKE / STOP
        // still held) was never cleared, so the autopilot engaged
        // and instantly disengaged with "Autopilot off". 2026-12-01
        // (Jesse): the stale-clear below was only half the fix —
        // it cleared the STICK too (ResetJoystick), and the guard
        // then read the next drag event from the thumb still
        // steering as fresh input and dropped the autopilot anyway.
        // The guard now snapshots the input at engagement
        // (VehicleController.EngageAutopilot) and only disengages
        // on input that is NEW relative to it — so the joystick is
        // deliberately NOT reset here any more: its live deflection
        // is the baseline, and only releasing it and pushing again
        // counts as taking over. The button holds below are still
        // cleared (same block the self-destruct dialog uses on
        // open): a held button sends no new press event until it
        // is lifted and pressed again, so clearing them is safe
        // and the snapshot agrees with it. Closing the picker
        // without choosing changes nothing (this runs only on a row
        // tap); picking a new destination while en route re-engages
        // through EngageDestination, which overwrites the waypoint
        // list.
        private void OnDestRowTapped(TargetLockSystem.AutopilotDestination dest)
        {
            AudioManager.PlayClick();
            // 2026-12-02 (Jesse): DEST from inside the hangar —
            // the flag is read BEFORE CloseDestPicker clears it.
            // Close-then-engage is the only order that works:
            // EngageStation refuses while the garage is open
            // (TargetLockSystem.EngageStation toasts "Close the
            // garage first"), so engage-first would never engage
            // — and CloseGarage changes the vehicle's mode at the
            // sky station (ToggleFly, GarageUI.cs), so the route
            // must be planned from the post-leave position and
            // mode, exactly as a HUD DEST tap right after leaving
            // would see it. Nothing in CloseGarage disengages
            // autopilot (OnLeftGarage touches only the AUTODOCK
            // toggle; ToggleFly doesn't touch autopilot; the
            // canvas / hangar hide don't touch the vehicle), and
            // EngageAutopilot snapshots the input baseline at
            // engagement, so the leave itself can never count as
            // fresh disengaging input.
            bool fromGarage = destPickerFromGarage;
            CloseDestPicker();
            FireHeld = false;
            BrakeHeld = false;
            SetStopLatched(false);
            BoostHeld = false;
            DiveHeld = false;
            AscendHeld = false;
            // Build #367: same leave-first helper the map travel
            // and KAHDOR row tap use (CloseGarage LEAVE path).
            if (fromGarage)
            {
                LeaveGarageForTravel();
            }
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            if (lockSystem != null)
            {
                lockSystem.EngageDestination(dest);
            }
        }

        // 2026-12-02 (Jesse): KAHDOR destination picker — the
        // DEST picker's shape (dim blocker, centred panel,
        // title, X, scrollable rows), a plain child of the
        // touch canvas like DEST (build 85 revert — see
        // BuildDestPicker), listing the same live destinations
        // (TargetLockSystem.GetAutopilotDestinations — same rows,
        // filters and distances). A row tap opens the portal
        // and jumps instead of engaging the autopilot.
        // Cancel (X / tap outside) closes it with no jump.
        private void BuildKahdorPicker()
        {
            kahdorPickerObj = new GameObject("KahdorPicker");
            kahdorPickerObj.transform.SetParent(canvasObj.transform, false);
            RectTransform pickerRect = kahdorPickerObj.AddComponent<RectTransform>();
            pickerRect.anchorMin = Vector2.zero;
            pickerRect.anchorMax = Vector2.one;
            pickerRect.offsetMin = Vector2.zero;
            pickerRect.offsetMax = Vector2.zero;

            TryBuildChrome("KahdorPicker blocker", () =>
            {
                GameObject blockerObj = new GameObject("KahdorPickerBlocker");
                blockerObj.transform.SetParent(kahdorPickerObj.transform, false);
                Image blockerImage = blockerObj.AddComponent<Image>();
                blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
                RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
                blockerRect.anchorMin = Vector2.zero;
                blockerRect.anchorMax = Vector2.one;
                blockerRect.offsetMin = Vector2.zero;
                blockerRect.offsetMax = Vector2.zero;
                Button blockerButton = blockerObj.AddComponent<Button>();
                blockerButton.onClick.AddListener(CloseKahdorPicker);
            });

            GameObject panelObj = new GameObject("KahdorPickerPanel");
            panelObj.transform.SetParent(kahdorPickerObj.transform, false);
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 600f);
            panelRect.anchoredPosition = Vector2.zero;

            TryBuildChrome("KahdorPicker title", () =>
            {
                Text titleText = CreateLabel(panelObj.transform, "KAHDOR JUMP — CELLS: 0 (BY DISTANCE)", 22);
                kahdorPickerTitle = titleText;
                RectTransform titleRect = titleText.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.pivot = new Vector2(0.5f, 1f);
                titleRect.anchoredPosition = new Vector2(0f, -14f);
                titleRect.sizeDelta = new Vector2(0f, 36f);
            });

            TryBuildChrome("KahdorPicker close button", () =>
            {
                Button closeButton = CreatePickerCloseButton(panelObj.transform, "KahdorPickerClose");
                RectTransform closeRect = closeButton.GetComponent<RectTransform>();
                closeRect.anchorMin = new Vector2(0f, 1f);
                closeRect.anchorMax = new Vector2(0f, 1f);
                closeRect.pivot = new Vector2(0f, 1f);
                closeRect.anchoredPosition = new Vector2(10f, -10f);
                closeButton.onClick.AddListener(CloseKahdorPicker);
            });

            GameObject scrollObj = new GameObject("KahdorPickerScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(panelObj.transform, false);
            RectTransform scrollRectT = scrollObj.GetComponent<RectTransform>();
            scrollRectT.anchorMin = new Vector2(0f, 0f);
            scrollRectT.anchorMax = new Vector2(1f, 1f);
            scrollRectT.offsetMin = new Vector2(10f, 10f);
            // 2026-12-08 (build #286 — Jesse: visible scrollbar):
            // right edge inset 44 px to leave a 34 px strip for
            // the scrollbar (24 px bar + 10 px clear) so no row
            // text runs under it.
            scrollRectT.offsetMax = new Vector2(-44f, -58f);
            ScrollRect scroll = scrollObj.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewportObj = new GameObject("KahdorPickerViewport",
                typeof(RectTransform));
            viewportObj.transform.SetParent(scrollObj.transform, false);
            RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportObj.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportObj.AddComponent<RectMask2D>();

            GameObject contentObj = new GameObject("KahdorPickerContent",
                typeof(RectTransform));
            contentObj.transform.SetParent(viewportObj.transform, false);
            RectTransform contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentObj.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 2026-12-08 (build #286 — Jesse: "Any scroll bar on
            // the right hand side of the Kahdor Drive pop up menu
            // that way the user can scroll up and down without
            // accidentally tapping a location"): the list is long
            // (16 worlds x towns) and drag-to-scroll on the rows
            // risks tapping a destination Button and jumping by
            // accident. A 24 px gold thumb on a dark track sits
            // in the 34 px strip at the panel's right edge, in
            // the same vertical span as the scroll area (below
            // the title, clear of the top-left close button).
            // It is a sibling of the scroll area, not a child of
            // the viewport, so dragging it can never hit a row.
            // Wired to the ScrollRect and always visible; the
            // existing drag-to-scroll on the list still works.
            GameObject scrollbarObj = new GameObject("KahdorPickerScrollbar",
                typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            scrollbarObj.transform.SetParent(panelObj.transform, false);
            RectTransform scrollbarRect = scrollbarObj.GetComponent<RectTransform>();
            scrollbarRect.anchorMin = new Vector2(1f, 0f);
            scrollbarRect.anchorMax = new Vector2(1f, 1f);
            scrollbarRect.pivot = new Vector2(1f, 0.5f);
            scrollbarRect.offsetMin = new Vector2(-34f, 10f);
            scrollbarRect.offsetMax = new Vector2(-10f, -58f);
            Image scrollbarImage = scrollbarObj.GetComponent<Image>();
            scrollbarImage.color = new Color(0.16f, 0.18f, 0.24f, 0.90f);
            Scrollbar scrollbar = scrollbarObj.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            GameObject handleObj = new GameObject("KahdorPickerScrollbarHandle",
                typeof(RectTransform), typeof(Image));
            handleObj.transform.SetParent(scrollbarObj.transform, false);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            Image handleImage = handleObj.GetComponent<Image>();
            handleImage.color = new Color(0.85f, 0.68f, 0.25f, 1f);
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            ColorBlock scrollbarColors = scrollbar.colors;
            scrollbarColors.normalColor = new Color(0.85f, 0.68f, 0.25f, 1f);
            scrollbarColors.highlightedColor = new Color(0.95f, 0.78f, 0.35f, 1f);
            scrollbarColors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            scrollbarColors.disabledColor = new Color(0.40f, 0.42f, 0.48f, 0.80f);
            scrollbar.colors = scrollbarColors;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 0f;
            kahdorPickerScroll = scroll;
            kahdorPickerContent = contentObj.transform;
            // Build #404: rebind pooled rows as the list scrolls.
            scroll.onValueChanged.AddListener(
                delegate { RefreshKahdorRows(false); });
            kahdorPickerObj.SetActive(false);
            BuildKhadorConfirm();
            BuildRouteConfirm();
        }

        // Build #417 (Jesse): the Khador confirmation dialog —
        // dim blocker (tap outside = NO), centred 560x340
        // panel, destination + Energy Cell cost + cells
        // aboard, YES / NO side by side, disjoint. Same
        // chrome language as the Galaxy travel prompt.
        private void BuildKhadorConfirm()
        {
            if (khadorConfirmObj != null || canvasObj == null)
            {
                return;
            }
            khadorConfirmObj = new GameObject("KhadorConfirm");
            khadorConfirmObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rootRect =
                khadorConfirmObj.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            GameObject blockerObj = new GameObject("KhadorConfirmBlocker");
            blockerObj.transform.SetParent(khadorConfirmObj.transform, false);
            Image blockerImage = blockerObj.AddComponent<Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0.55f);
            RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            Button blockerButton = blockerObj.AddComponent<Button>();
            blockerButton.onClick.AddListener(OnKhadorConfirmNo);

            GameObject panelObj = new GameObject("KhadorConfirmPanel");
            panelObj.transform.SetParent(khadorConfirmObj.transform, false);
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.97f);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 340f);
            panelRect.anchoredPosition = Vector2.zero;

            Text titleText = CreateLabel(panelObj.transform,
                "KHADOR DRIVE", 24);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -16f);
            titleRect.sizeDelta = new Vector2(0f, 38f);
            titleText.alignment = TextAnchor.MiddleCenter;

            khadorConfirmText = CreateLabel(panelObj.transform, "", 21);
            RectTransform bodyRect = khadorConfirmText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = new Vector2(0f, -66f);
            bodyRect.sizeDelta = new Vector2(-48f, 168f);
            khadorConfirmText.alignment = TextAnchor.UpperCenter;

            Button yesButton = CreateGalaxyMapTextButton(
                panelObj.transform, "KhadorConfirmYes", "YES", 22,
                new Vector2(200f, 64f));
            RectTransform yesRect = yesButton.GetComponent<RectTransform>();
            yesRect.anchorMin = new Vector2(0.5f, 0f);
            yesRect.anchorMax = new Vector2(0.5f, 0f);
            yesRect.pivot = new Vector2(0.5f, 0f);
            yesRect.anchoredPosition = new Vector2(-115f, 24f);
            yesButton.onClick.AddListener(OnKhadorConfirmYes);
            khadorConfirmYesButton = yesButton;

            Button noButton = CreateGalaxyMapTextButton(
                panelObj.transform, "KhadorConfirmNo", "NO", 22,
                new Vector2(200f, 64f));
            RectTransform noRect = noButton.GetComponent<RectTransform>();
            noRect.anchorMin = new Vector2(0.5f, 0f);
            noRect.anchorMax = new Vector2(0.5f, 0f);
            noRect.pivot = new Vector2(0.5f, 0f);
            noRect.anchoredPosition = new Vector2(115f, 24f);
            noButton.onClick.AddListener(OnKhadorConfirmNo);
            khadorConfirmNoButton = noButton;

            khadorConfirmObj.SetActive(false);
        }

        // Build #417 (Jesse): ask before a Khador jump —
        // destination, exact Energy Cell cost and cells
        // aboard. YES runs onYes (the old proceed path); NO
        // dismisses only this dialog, so the picker/map
        // underneath stays open and a docked user stays
        // docked. If the dialog could not be built, fall
        // back to travelling as before rather than dead-ending
        // the drive.
        private void ShowKhadorConfirm(Transform parent,
            string destinationName, int cellCost,
            System.Action onYes)
        {
            if (khadorConfirmObj == null)
            {
                try { BuildKhadorConfirm(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildKhadorConfirm failed: "
                        + e.GetType().Name + ": " + e.Message);
                }
            }
            if (khadorConfirmObj == null || khadorConfirmText == null)
            {
                onYes();
                return;
            }
            khadorConfirmYes = onYes;
            SetKhadorConfirmButtons("YES", true);
            khadorConfirmText.text =
                "Travel to " + destinationName + "?\n\n"
                + "This will cost " + cellCost + " Energy Cell"
                + (cellCost == 1 ? "" : "s") + ".\n"
                + "You have " + KahdorJump.EnergyCellCount()
                + " Energy Cells aboard.\n\n"
                + "Are you sure you want to travel?";
            if (parent != null)
            {
                khadorConfirmObj.transform.SetParent(parent, false);
            }
            khadorConfirmObj.transform.SetAsLastSibling();
            khadorConfirmObj.SetActive(true);
        }

        // Build #428 (Jesse): YES label + NO visibility for
        // the shared Khador dialog (confirm vs message).
        private void SetKhadorConfirmButtons(string yesLabel,
            bool showNo)
        {
            if (khadorConfirmYesButton != null)
            {
                Text yesText = khadorConfirmYesButton
                    .GetComponentInChildren<Text>();
                if (yesText != null)
                {
                    yesText.text = yesLabel;
                }
                khadorConfirmYesButton.gameObject.SetActive(true);
            }
            if (khadorConfirmNoButton != null)
            {
                khadorConfirmNoButton.gameObject.SetActive(showNo);
            }
        }

        // Build #428 (Jesse — Galaxy Map Khador generally not
        // working): a refusal the player can actually SEE.
        // The old refusals were HUD toasts (canvas order 10)
        // behind the Galaxy Map / picker (touch canvas 50)
        // and the garage (100), so tapping Khador with too
        // few Energy Cells — or overfull cargo docked —
        // looked like nothing happened. This reuses the
        // Khador dialog (reparented last-sibling, on top of
        // whichever canvas opened it) with a single OK; the
        // map/picker stays open underneath and nothing
        // closes or leaves the garage.
        private void ShowKhadorMessage(Transform parent,
            string body)
        {
            if (khadorConfirmObj == null)
            {
                try { BuildKhadorConfirm(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildKhadorConfirm failed: "
                        + e.GetType().Name + ": " + e.Message);
                }
            }
            if (khadorConfirmObj == null || khadorConfirmText == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(body, 4f);
                }
                return;
            }
            khadorConfirmYes = null;
            SetKhadorConfirmButtons("OK", false);
            khadorConfirmText.text = body;
            if (parent != null)
            {
                khadorConfirmObj.transform.SetParent(parent, false);
            }
            khadorConfirmObj.transform.SetAsLastSibling();
            khadorConfirmObj.SetActive(true);
        }

        // Build #428 (Jesse): the shared in-place Khador
        // refusals — overfull cargo while docked (leaving
        // would be refused after the map closed) and not
        // enough Energy Cells. True = refused, message shown
        // in the dialog; the caller returns without closing
        // anything. No rule changes: same costs, same
        // overfull rule, just visible.
        private bool KhadorRefusedInPlace(Transform parent,
            TargetLockSystem.AutopilotDestination dest)
        {
            if (GarageUI.GarageOpen
                && EconomyManager.Instance != null
                && EconomyManager.Instance.CargoOverfullBy > 0)
            {
                ShowKhadorMessage(parent,
                    "Your cargo is overfull by "
                    + EconomyManager.Instance.CargoOverfullBy
                    + " t.\n\nYou cannot leave the hangar until "
                    + "your cargo is below full — sell or store "
                    + "cargo first, then use the Khador Drive.");
                return true;
            }
            if (!KahdorJump.HasEnergyCellsFor(dest))
            {
                // Jesse 2026-12-19: popup states the amount
                // needed, aboard, and still to get — Khador
                // works to near (cheap) systems and refused
                // far ones silently, which read as broken.
                int cellCost = KahdorJump.EnergyCellCostFor(dest);
                int cellsAboard = KahdorJump.EnergyCellCount();
                ShowKhadorMessage(parent,
                    "NOT ENOUGH ENERGY CELLS\n\nTravel to "
                    + dest.Name + " needs " + cellCost
                    + " Energy Cells.\nYou have " + cellsAboard
                    + " aboard — you need "
                    + (cellCost - cellsAboard)
                    + " more.\n\nBuy Energy Cells in Trading "
                    + "at any hangar.");
                return true;
            }
            return false;
        }

        private void HideKhadorConfirm()
        {
            khadorConfirmYes = null;
            if (khadorConfirmObj != null)
            {
                khadorConfirmObj.SetActive(false);
            }
        }

        private void OnKhadorConfirmYes()
        {
            AudioManager.PlayClick();
            System.Action onYes = khadorConfirmYes;
            HideKhadorConfirm();
            if (onYes != null)
            {
                onYes();
            }
        }

        private void OnKhadorConfirmNo()
        {
            AudioManager.PlayClick();
            HideKhadorConfirm();
        }

        // v550 (Jesse, 2026-12-25): the route confirmation
        // dialog — shown before any Galaxy Map normal-space
        // or jump-gate trip to another world, listing the
        // route first (systems passed through, jump gates
        // used; TargetLockSystem.BuildTravelRoutePreview).
        // TRAVEL runs the old proceed path exactly; CANCEL
        // (or a tap on the dim blocker) dismisses only this
        // dialog, so the map + travel prompt stay open,
        // nothing travels and a docked user stays docked.
        // Same chrome as the Khador confirmation, wider and
        // taller with a scrollable body (the Kahdor picker's
        // scroll + gold scrollbar pattern) because a long
        // gate route names many systems. If the dialog could
        // not be built, fall back to travelling as before
        // rather than dead-ending the trip (the Khador
        // confirmation's philosophy).
        private void BuildRouteConfirm()
        {
            if (routeConfirmObj != null || canvasObj == null)
            {
                return;
            }
            routeConfirmObj = new GameObject("RouteConfirm");
            routeConfirmObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rootRect =
                routeConfirmObj.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            GameObject blockerObj = new GameObject("RouteConfirmBlocker");
            blockerObj.transform.SetParent(routeConfirmObj.transform, false);
            Image blockerImage = blockerObj.AddComponent<Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0.55f);
            RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            Button blockerButton = blockerObj.AddComponent<Button>();
            blockerButton.onClick.AddListener(OnRouteConfirmNo);

            GameObject panelObj = new GameObject("RouteConfirmPanel");
            panelObj.transform.SetParent(routeConfirmObj.transform, false);
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.97f);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(880f, 620f);
            panelRect.anchoredPosition = Vector2.zero;

            routeConfirmTitle = CreateLabel(panelObj.transform,
                "ROUTE", 24);
            RectTransform titleRect = routeConfirmTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -16f);
            titleRect.sizeDelta = new Vector2(0f, 38f);
            routeConfirmTitle.alignment = TextAnchor.MiddleCenter;

            // Scrollable route body, clear of the title above
            // and the TRAVEL / CANCEL buttons below; the right
            // edge leaves a strip for the gold scrollbar so no
            // route text runs under it.
            GameObject scrollObj = new GameObject("RouteConfirmScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollObj.transform.SetParent(panelObj.transform, false);
            RectTransform scrollRectT = scrollObj.GetComponent<RectTransform>();
            scrollRectT.anchorMin = new Vector2(0f, 0f);
            scrollRectT.anchorMax = new Vector2(1f, 1f);
            scrollRectT.offsetMin = new Vector2(16f, 96f);
            scrollRectT.offsetMax = new Vector2(-52f, -64f);
            ScrollRect scroll = scrollObj.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            GameObject viewportObj = new GameObject("RouteConfirmViewport",
                typeof(RectTransform));
            viewportObj.transform.SetParent(scrollObj.transform, false);
            RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportObj.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportObj.AddComponent<RectMask2D>();

            GameObject contentObj = new GameObject("RouteConfirmContent",
                typeof(RectTransform));
            contentObj.transform.SetParent(viewportObj.transform, false);
            routeConfirmContentRect =
                contentObj.GetComponent<RectTransform>();
            routeConfirmContentRect.anchorMin = new Vector2(0f, 1f);
            routeConfirmContentRect.anchorMax = new Vector2(1f, 1f);
            routeConfirmContentRect.pivot = new Vector2(0.5f, 1f);
            routeConfirmContentRect.anchoredPosition = Vector2.zero;
            routeConfirmContentRect.sizeDelta = new Vector2(0f, 0f);

            routeConfirmText = CreateLabel(contentObj.transform, "", 19);
            RectTransform bodyRect = routeConfirmText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 1f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = new Vector2(0f, -8f);
            bodyRect.sizeDelta = new Vector2(-16f, 0f);
            routeConfirmText.alignment = TextAnchor.UpperLeft;

            GameObject scrollbarObj = new GameObject("RouteConfirmScrollbar",
                typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            scrollbarObj.transform.SetParent(panelObj.transform, false);
            RectTransform scrollbarRect = scrollbarObj.GetComponent<RectTransform>();
            scrollbarRect.anchorMin = new Vector2(1f, 0f);
            scrollbarRect.anchorMax = new Vector2(1f, 1f);
            scrollbarRect.pivot = new Vector2(1f, 0.5f);
            scrollbarRect.offsetMin = new Vector2(-44f, 96f);
            scrollbarRect.offsetMax = new Vector2(-16f, -64f);
            Image scrollbarImage = scrollbarObj.GetComponent<Image>();
            scrollbarImage.color = new Color(0.16f, 0.18f, 0.24f, 0.90f);
            Scrollbar scrollbar = scrollbarObj.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            GameObject handleObj = new GameObject("RouteConfirmScrollbarHandle",
                typeof(RectTransform), typeof(Image));
            handleObj.transform.SetParent(scrollbarObj.transform, false);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            Image handleImage = handleObj.GetComponent<Image>();
            handleImage.color = new Color(0.85f, 0.68f, 0.25f, 1f);
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            ColorBlock scrollbarColors = scrollbar.colors;
            scrollbarColors.normalColor = new Color(0.85f, 0.68f, 0.25f, 1f);
            scrollbarColors.highlightedColor = new Color(0.95f, 0.78f, 0.35f, 1f);
            scrollbarColors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            scrollbarColors.disabledColor = new Color(0.40f, 0.42f, 0.48f, 0.80f);
            scrollbar.colors = scrollbarColors;

            scroll.viewport = viewportRect;
            scroll.content = routeConfirmContentRect;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 0f;
            routeConfirmScroll = scroll;

            Button travelButton = CreateGalaxyMapTextButton(
                panelObj.transform, "RouteConfirmTravel", "TRAVEL", 22,
                new Vector2(240f, 64f));
            RectTransform travelRect =
                travelButton.GetComponent<RectTransform>();
            travelRect.anchorMin = new Vector2(0.5f, 0f);
            travelRect.anchorMax = new Vector2(0.5f, 0f);
            travelRect.pivot = new Vector2(0.5f, 0f);
            travelRect.anchoredPosition = new Vector2(-140f, 20f);
            ColorBlock travelColors = travelButton.colors;
            travelColors.normalColor = new Color(0.16f, 0.45f, 0.20f, 0.95f);
            travelColors.highlightedColor =
                new Color(0.22f, 0.58f, 0.26f, 0.95f);
            travelColors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            travelButton.colors = travelColors;
            Image travelImage = travelButton.GetComponent<Image>();
            if (travelImage != null)
            {
                travelImage.color = travelColors.normalColor;
            }
            travelButton.onClick.AddListener(OnRouteConfirmYes);
            routeConfirmTravelButton = travelButton;

            // 2026-12-25 (Jesse): AUTO TRAVEL, centre button
            // on gate routes (gold, like the starred gate
            // choice it takes for you). Hidden on normal-
            // space routes, where TRAVEL / CANCEL re-centre.
            Button autoButton = CreateGalaxyMapTextButton(
                panelObj.transform, "RouteConfirmAuto",
                "AUTO TRAVEL", 20, new Vector2(240f, 64f));
            RectTransform autoRect =
                autoButton.GetComponent<RectTransform>();
            autoRect.anchorMin = new Vector2(0.5f, 0f);
            autoRect.anchorMax = new Vector2(0.5f, 0f);
            autoRect.pivot = new Vector2(0.5f, 0f);
            autoRect.anchoredPosition = new Vector2(0f, 20f);
            ColorBlock autoColors = autoButton.colors;
            autoColors.normalColor =
                new Color(0.85f, 0.55f, 0.10f, 0.95f);
            autoColors.highlightedColor =
                new Color(0.95f, 0.68f, 0.20f, 0.95f);
            autoColors.pressedColor =
                new Color(0.70f, 0.42f, 0.08f, 0.90f);
            autoButton.colors = autoColors;
            Image autoImage = autoButton.GetComponent<Image>();
            if (autoImage != null)
            {
                autoImage.color = autoColors.normalColor;
            }
            autoButton.onClick.AddListener(OnRouteConfirmAuto);
            routeConfirmAutoButton = autoButton;

            Button cancelButton = CreateGalaxyMapTextButton(
                panelObj.transform, "RouteConfirmCancel", "CANCEL", 22,
                new Vector2(240f, 64f));
            RectTransform cancelRect =
                cancelButton.GetComponent<RectTransform>();
            cancelRect.anchorMin = new Vector2(0.5f, 0f);
            cancelRect.anchorMax = new Vector2(0.5f, 0f);
            cancelRect.pivot = new Vector2(0.5f, 0f);
            cancelRect.anchoredPosition = new Vector2(140f, 20f);
            cancelButton.onClick.AddListener(OnRouteConfirmNo);
            routeConfirmCancelButton = cancelButton;

            routeConfirmObj.SetActive(false);
        }

        // v550: ask before a normal-space / jump-gate Galaxy
        // Map trip, route listed. TRAVEL runs onYes (the old
        // proceed path); CANCEL dismisses only this dialog.
        private void ShowRouteConfirm(Transform parent,
            string title, string body, System.Action onYes,
            System.Action onAuto = null)
        {
            if (routeConfirmObj == null)
            {
                try { BuildRouteConfirm(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildRouteConfirm failed: "
                        + e.GetType().Name + ": " + e.Message);
                }
            }
            if (routeConfirmObj == null || routeConfirmText == null
                || routeConfirmTitle == null)
            {
                onYes();
                return;
            }
            routeConfirmYes = onYes;
            routeConfirmAuto = onAuto;
            // 2026-12-25 (Jesse): three buttons on a gate
            // route (TRAVEL / AUTO TRAVEL / CANCEL, disjoint
            // across the 880-wide panel); two re-centred on
            // a normal-space route.
            if (routeConfirmAutoButton != null)
            {
                routeConfirmAutoButton.gameObject.SetActive(
                    onAuto != null);
            }
            if (routeConfirmTravelButton != null)
            {
                routeConfirmTravelButton
                    .GetComponent<RectTransform>()
                    .anchoredPosition = new Vector2(
                        onAuto != null ? -280f : -140f, 20f);
            }
            if (routeConfirmCancelButton != null)
            {
                routeConfirmCancelButton
                    .GetComponent<RectTransform>()
                    .anchoredPosition = new Vector2(
                        onAuto != null ? 280f : 140f, 20f);
            }
            routeConfirmTitle.text = title;
            routeConfirmText.text = body;
            if (parent != null)
            {
                routeConfirmObj.transform.SetParent(parent, false);
            }
            routeConfirmObj.transform.SetAsLastSibling();
            routeConfirmObj.SetActive(true);
            // Size the scroll content to the wrapped route
            // text, then start scrolled to the top.
            Canvas.ForceUpdateCanvases();
            float bodyHeight = routeConfirmText.preferredHeight;
            RectTransform bodyRect = routeConfirmText.rectTransform;
            bodyRect.sizeDelta = new Vector2(-16f, bodyHeight);
            if (routeConfirmContentRect != null)
            {
                routeConfirmContentRect.sizeDelta =
                    new Vector2(0f, bodyHeight + 16f);
                routeConfirmContentRect.anchoredPosition = Vector2.zero;
            }
            if (routeConfirmScroll != null)
            {
                routeConfirmScroll.velocity = Vector2.zero;
                routeConfirmScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void HideRouteConfirm()
        {
            routeConfirmYes = null;
            routeConfirmAuto = null;
            if (routeConfirmObj != null)
            {
                routeConfirmObj.SetActive(false);
            }
        }

        private void OnRouteConfirmYes()
        {
            AudioManager.PlayClick();
            System.Action onYes = routeConfirmYes;
            HideRouteConfirm();
            if (onYes != null)
            {
                onYes();
            }
        }

        private void OnRouteConfirmNo()
        {
            AudioManager.PlayClick();
            HideRouteConfirm();
        }

        // 2026-12-25 (Jesse): AUTO TRAVEL — confirm the
        // route and let the ship take every gate on it
        // automatically to the destination.
        private void OnRouteConfirmAuto()
        {
            AudioManager.PlayClick();
            System.Action onAuto = routeConfirmAuto;
            HideRouteConfirm();
            if (onAuto != null)
            {
                onAuto();
            }
        }

        // KAHDOR tap: toggle the picker (same tap pattern as
        // DEST). While a jump is in progress the button is the
        // abort tap — the portal despawns and nothing teleports.
        // 2026-12-02 (Jesse): EQUIP tap — toggle the in-flight
        // loadout panel (fitted equipment + cargo pool, fit /
        // unequip while playing). Opening it closes the pickers
        // and the ring popup (one modal at a time); closing it is
        // just the toggle.
        // 2026-12-04 (build #97, Jesse): OnEquipTapped removed
        // with the EQUIP button (see the field note above).
        // The in-flight loadout panel (LoadoutPanel.cs) is
        // untouched and still opens from the hangar's Equip tab.

        // 2026-12-02 (Jesse): closes the DEST and Kahdor pickers
        // (and the self-destruct dialog, which is the same shape)
        // — the loadout panel and the ring course use it so only
        // one modal is ever open at a time.
        public void ClosePickers()
        {
            CloseDestPicker();
            CloseKahdorPicker();
            CloseGalaxyMap();
            CloseSelfDestructDialog();
        }

        // 2026-12-02 (Jesse): is any modal picker open — the
        // ring course uses it to hold its popup while one is.
        public bool IsPickerOpen()
        {
            return (destPickerObj != null && destPickerObj.activeSelf)
                || (kahdorPickerObj != null && kahdorPickerObj.activeSelf)
                || (galaxyMapPicker != null && galaxyMapPicker.activeSelf)
                || (WorldMapUI.IsCreated && WorldMapUI.Instance.IsOpen)
                || (selfDestructDialogObj != null && selfDestructDialogObj.activeSelf);
        }

        // 2026-12-04 (build 83 — Jesse: DEST / KAHDOR / WORLD MAP
        // / GALAXY MAP do nothing when tapped): run one
        // close-other-modals step guarded — a throw in a modal
        // close must never kill the picker being opened. The three
        // picker openers used to run all closes plus the row
        // rebuild in one try, so one bad step refused the open
        // with only a toast; now each close is guarded on its own
        // and the rebuild is guarded separately, so the picker
        // still opens.
        private static void CloseStep(System.Action step, string stepName)
        {
            try
            {
                step();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] " + stepName
                    + " failed while opening a picker: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
            }
        }

        private void OnKahdorTapped()
        {
            // 2026-12-04 (build 83): tap diagnostic — see
            // OnDestTapped.
            Debug.Log("[MobileControls] KAHDOR tapped");
            AudioManager.PlayClick();
            KahdorJump jump = KahdorJump.Instance;
            if (jump != null && jump.JumpInProgress)
            {
                jump.AbortJump();
                return;
            }
            if (kahdorPickerObj != null && kahdorPickerObj.activeSelf)
            {
                CloseKahdorPicker();
                return;
            }
            OpenKahdorPicker();
        }

        // Build #367 (Jesse): KAHDOR button on the station /
        // garage bottom bar — opens the SAME picker the HUD
        // KAHDOR button opens, from the garage. The flag tells
        // OnKahdorRowTapped to leave before jumping; it is only
        // set when the picker actually opened, so a refused open
        // can never leave the garage on a later HUD row tap.
        public void OpenKahdorPickerFromGarage()
        {
            AudioManager.PlayClick();
            kahdorPickerFromGarage = OpenKahdorPicker();
        }

        public bool IsKahdorPickerOpen
        {
            get { return kahdorPickerObj != null && kahdorPickerObj.activeSelf; }
        }

        public void CloseKahdorPickerFromStation()
        {
            CloseKahdorPicker();
        }

        private bool OpenKahdorPicker()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle == null || vehicle.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return false;
            }
            if (kahdorPickerObj == null || kahdorPickerContent == null)
            {
                // 2026-12-02 (Jesse): self-heal — same on-demand
                // rebuild as the DEST picker (see OpenDestPicker).
                if (kahdorPickerObj != null)
                {
                    Destroy(kahdorPickerObj);
                    kahdorPickerObj = null;
                    kahdorPickerContent = null;
                }
                try { BuildKahdorPicker(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildKahdorPicker failed on demand: "
                        + e.GetType().Name + ": " + e.Message);
                    Debug.LogException(e);
                }
            }
            if (kahdorPickerObj == null || kahdorPickerContent == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("KAHDOR unavailable", 1.5f);
                }
                return false;
            }
            // One picker at a time — opening KAHDOR closes DEST.
            // Same for the galaxy map, the loadout panel and the
            // ring popup. (Build 24: guarded like OpenDestPicker —
            // a throw here used to kill the open silently.)
            // 2026-12-04 (build 83): split the guard like
            // OpenDestPicker — each close on its own, and a failed
            // row rebuild still opens the picker.
            CloseStep(CloseDestPicker, "CloseDestPicker");
            CloseStep(CloseGalaxyMap, "CloseGalaxyMap");
            CloseStep(LoadoutPanel.HideIfOpen, "LoadoutPanel.HideIfOpen");
            CloseStep(SkyRingCourse.ClosePopup, "SkyRingCourse.ClosePopup");
            try
            {
                RebuildKahdorPickerRows(vehicle.transform.position);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] RebuildKahdorPickerRows failed: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("KAHDOR unavailable", 1.5f);
                }
            }
            // Build #416 (Jesse): title shows Energy Cells
            // aboard; each row shows its distance-priced cost.
            if (kahdorPickerTitle != null)
            {
                int cells = KahdorJump.EnergyCellCount();
                kahdorPickerTitle.text = "KAHDOR JUMP — CELLS: "
                    + cells + " (BY DISTANCE)";
                kahdorPickerTitle.color = cells > 0
                    ? Color.white
                    : new Color(1f, 0.45f, 0.40f, 1f);
            }
            kahdorPickerObj.SetActive(true);
            // Build #367 (Jesse): opened from the station/garage
            // bottom bar, the picker reparents to the garage
            // canvas while open — the touch canvas is hidden for
            // the whole garage visit (build #356), so a
            // touch-canvas child could never show. Same shape as
            // the station Galaxy Map (OpenGalaxyMapFromStation);
            // close returns it to the touch canvas. In flight it
            // stays a touch-canvas child as before.
            if (GarageUI.GarageOpen && GarageUI.Instance != null
                && GarageUI.Instance.GarageCanvasTransform != null)
            {
                kahdorPickerObj.transform.SetParent(
                    GarageUI.Instance.GarageCanvasTransform, false);
                kahdorPickerObj.transform.SetAsLastSibling();
                kahdorPickerParentedToGarage = true;
                // The touch canvas stays hidden at its normal
                // order — no flight HUD over the hangar.
                SetTouchCanvasAboveGarage(false);
            }
            else
            {
                if (kahdorPickerParentedToGarage && canvasObj != null)
                {
                    kahdorPickerObj.transform.SetParent(canvasObj.transform, false);
                }
                kahdorPickerParentedToGarage = false;
                SetTouchCanvasAboveGarage(false);
            }
            if (kahdorPickerScroll != null)
            {
                kahdorPickerScroll.verticalNormalizedPosition = 1f;
            }
            // 2026-12-04 (build 84): open-success line — the
            // next device test proves open-vs-fail in logcat.
            Debug.Log("[MobileControls] KAHDOR picker opened");
            return true;
        }

        private void CloseKahdorPicker()
        {
            HideKhadorConfirm();
            // Build #367: a cancel (X / blocker tap) clears the
            // from-garage flag too — closing without choosing
            // stays docked, and the next HUD KAHDOR row tap must
            // not leave a garage that isn't open.
            kahdorPickerFromGarage = false;
            if (kahdorPickerObj != null)
            {
                kahdorPickerObj.SetActive(false);
                // Build #367: back to the touch canvas (see
                // OpenKahdorPicker).
                if (kahdorPickerParentedToGarage && canvasObj != null)
                {
                    kahdorPickerObj.transform.SetParent(canvasObj.transform, false);
                }
            }
            kahdorPickerParentedToGarage = false;
            // 2026-12-04 (build 85): restore the touch canvas
            // (see SetTouchCanvasAboveGarage).
            SetTouchCanvasAboveGarage(false);
        }

        // 2026-12-02 (Jesse): galaxy map (build 19) — the DEST
        // picker's shape (dim blocker, centred panel, title, X),
        // a plain child of the touch canvas (build 85 revert —
        // see BuildDestPicker; DEST has its own canvas since
        // build #205). 2026-12-04 (build 96,
        // Jesse): drawn star map — two points, Terran +
        // Vossk, instead of the row list. Data-driven from
        // GalaxyTravel.Homeworlds (first = left, second =
        // right); the current world's point gets a gold halo +
        // "YOU ARE HERE". Tapping a point starts a FLOWN
        // autopilot trip there (ground gate → space → corridor
        // → destination pad), never a teleport. Cancel (X / tap
        // outside) closes it with no travel. All offline, all
        // local.
        // 2026-12-08 (build #257 — Jesse, settled 2026-12-08
        // 00:42 / 00:44 / 00:46 EST): the three systems on the
        // Galaxy Map. Astere holds Eden Prime, Vossk, Nivelian,
        // Midorian and Pirate (5 home worlds); Void holds the Void
        // Home Planet (1); Sol holds the Martian Home (1) — Mars
        // is in its OWN system, NOT Astere. The table mirrors the
        // canonical system definitions (GalaxyTravel.cs, owned by
        // the gate agent) for the map UI: if the gate agent's
        // shape differs, this table is the one place to rewire.
        // 2026-12-08 (build #260 — seven new systems, design
        // §2.2): TEN systems now, two rows of five (panel stays
        // 920x600). Top row y +130: Astere (−360), Void (−180),
        // Sol (0), Tjeya / Grey (+180), Lynx / Leonid (+360).
        // Bottom row y −130: Jinetali / Octopod (−360), Bobolian
        // (−180), Hydra / Ceti (0), Occular (+180), Old Ones
        // (+360). Tap targets are 150 wide on 180 spacing (30 px
        // gaps); labels are 170 wide on 180 spacing (10 px gaps)
        // — tight but non-overlapping. The seven new systems
        // fill the rest in offset order (top row then bottom row,
        // left to right). Positions are map-area coords (panel
        // 920x600, map area 900x532). Disc colours: Astere GOLD
        // (proposed — the existing corridor-line gold
        // 0.85/0.65/0.15; the system holds five worlds of
        // different colours, so it needs one neutral system
        // colour), Void pink (0.75/0.13/0.50), Sol Mars rust (the
        // Mars AccentColor); the seven single-world systems use
        // their world's colour (Octopod teal, Grey grey, Bobolian
        // violet, Ceti orange, Leonid gold, Occular lime, Old
        // Ones magenta).
        // 2026-12-08 (build #264 — Shima System, design §2.2):
        // ELEVEN systems now — the two-rows-of-five layout is
        // REPLACED by three rows of 4+4+3 (panel stays 920x600;
        // #260's two-row layout never shipped, so no map
        // positions exist to preserve). Top row y +170: Astere
        // (−270), Void System (−90), Sol (+90), Jinetali /
        // Octopod (+270). Middle row y 0: Tjeya / Grey (−270),
        // Bobolian (−90), Hydra / Ceti (+90), Lynx / Leonid
        // (+270). Bottom row y −170: Occular (−270), Old Ones
        // (−90), Shima / Kaamo (+90). Fit check: x span
        // −270..+270 plus 170-wide labels → −355..+355, inside
        // the panel's ±450; y: top-row disc top +192,
        // bottom-row label / here-line to about −240, inside
        // the map area's ±266. Tap targets are 150 wide on 180
        // spacing (30 px gaps); labels are 170 wide on 180
        // spacing (10 px gaps) — tight but non-overlapping, same
        // as the existing row's density. Systems sit in offset
        // order, left-to-right, top-to-bottom (Astere first —
        // it holds five worlds; Shima last — it holds the newest
        // world, offset +280,000). Shima's disc is dark red
        // (the Kaamo world's colour, design §7).
        // 2026-12-08 (build #266 — Aqua System, design §2.2):
        // TWELVE systems now — the 4+4+3 layout is REPLACED by
        // three rows of 4+4+4 (panel stays 920x600; #264's
        // 4+4+3 layout never shipped, so no map positions exist
        // to preserve — Aqua is new). Bottom row y −170 gains
        // Aqua / Water (+270), far right, next to Shima. The
        // fit check is unchanged (same x span, same y span).
        // Systems stay in offset order, left-to-right,
        // top-to-bottom (Astere first; Aqua last — it holds the
        // newest world, offset +300,000). Aqua's disc is water
        // blue ~201° (the Water World's colour, design §7).
        // 2026-12-09 (build #307 — Vossk / Nivelian / Midorian
        // Systems + Pirate copy in Shima, SPEC §4): FIFTEEN
        // systems now — the 4+4+4 layout is REPLACED by three
        // rows of 5+5+5 (panel stays 920x600; 180 spacing kept,
        // rows y +170 / 0 / -170, columns x -360 / -180 / 0 /
        // +180 / +360). Top: Astere, Void, Sol, Jinetali,
        // Tjeya. Middle: Bobolian, Hydra, Lynx, Occular, Old
        // Ones. Bottom: Shima, Aqua, Vossk System, Nivelian
        // System, Midorian System. Fit check (SPEC §4.2):
        // outer labels to +/-445 vs map-area edge +/-450 (5 px
        // margin); tap targets to +/-435 (15 px inside); top-row
        // halo top +227 vs map top +266 (39 px); bottom-row
        // "YOU ARE HERE" line bottom -256 vs map bottom -266
        // (10 px). Neighbouring tap targets keep 30 px gaps,
        // labels 10 px gaps — same density as the shipped
        // 4-wide rows. Shima holds TWO worlds now (Kaamo +
        // Pirate2), so its MemberLabel becomes "2 home worlds".
        // The three new systems use their source worlds'
        // canonical colours (Vossk green, Nivelian blue,
        // Midorian yellow).
        private struct GalaxySystemInfo
        {
            public string Name;
            public Color AccentColor;
            public Vector2 Position;
            public WorldId[] Worlds;
            public string MemberLabel;
        }

        private static readonly GalaxySystemInfo[] BaseGalaxySystems = new GalaxySystemInfo[]
        {
            // 2026-12-12 (build #378 - v370 Galaxy Map reorder, Jesse):
            // Sol, Astere, Midorian, Shima, Nivelian, Vossk, Jinetali,
            // Tjeya, Bobolian, Hydra, Lynx, Occular, Old Ones, Aqua, Void.
            // Display/order only; WorldIds unchanged. Sol first means
            // Terran resolves to Sol System in SystemFor/GalaxySystemIndexFor.
            new GalaxySystemInfo
            {
                Name = "Sol System",
                AccentColor = new Color(0.76f, 0.27f, 0.05f, 1f),
                Position = new Vector2(-337f, 192f),
                Worlds = new WorldId[] { WorldId.Mercury, WorldId.Venus, WorldId.Earth, WorldId.Mars, WorldId.Jupiter, WorldId.Saturn, WorldId.Uranus, WorldId.Neptune, WorldId.Pluto }, // build #383: Sol Earth separate; Terran=Eden Prime in Astere
                MemberLabel = "9 planets",
            },
            // 2026-12-08 (build #264): the three-row layout —
            // top row ends with Jinetali (Octopod), then the
            // middle row in offset order (Tjeya, Bobolian,
            // Hydra, Lynx), then the bottom row (Occular, Old
            // Ones, Shima). Index order here IS the offset
            // order now (top row, then middle, then bottom),
            // so the adjacency chain in RebuildGalaxySystemView
            // is sequential: 0—1—2—…—10.
            new GalaxySystemInfo
            {
                Name = "Outpost System",
                AccentColor = new Color(0.85f, 0.65f, 0.15f, 1f),
                Position = new Vector2(-112f, 192f),
                Worlds = new WorldId[] { WorldId.Terran, WorldId.Vossk, WorldId.Nivelian, WorldId.Midorian, WorldId.Pirate },
                MemberLabel = "5 home worlds",
            },
            new GalaxySystemInfo
            {
                Name = "Midorian System",
                AccentColor = new Color(1.00f, 0.85f, 0.20f, 1f),
                Position = new Vector2(112f, 192f),
                Worlds = new WorldId[] { WorldId.Midorian2 },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Shima System",
                AccentColor = new Color(0.48f, 0.05f, 0.08f, 1f),
                Position = new Vector2(337f, 192f),
                Worlds = new WorldId[] { WorldId.Kaamo, WorldId.Pirate2 },
                MemberLabel = "2 home worlds",
            },
            // 2026-12-08 (build #266 — Aqua System, design
            // §2.2): the 12th system — bottom row, far right
            // (+270, −170), completing the 4+4+4 layout. Its
            // single world is the Water World, in water blue.
            new GalaxySystemInfo
            {
                Name = "Nivelian System",
                AccentColor = new Color(0.30f, 0.60f, 1.00f, 1f),
                Position = new Vector2(-337f, 64f),
                Worlds = new WorldId[] { WorldId.Nivelian2 },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Vossk System",
                AccentColor = new Color(0.35f, 0.95f, 0.45f, 1f),
                Position = new Vector2(-112f, 64f),
                Worlds = new WorldId[] { WorldId.Vossk2 },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Jinetali System",
                AccentColor = new Color(0.09f, 0.71f, 0.77f, 1f),
                Position = new Vector2(112f, 64f),
                Worlds = new WorldId[] { WorldId.Octopod },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Tjeya System",
                AccentColor = new Color(0.50f, 0.50f, 0.50f, 1f),
                Position = new Vector2(337f, 64f),
                Worlds = new WorldId[] { WorldId.Grey },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Bobolian System",
                AccentColor = new Color(0.44f, 0.28f, 0.91f, 1f),
                Position = new Vector2(-337f, -64f),
                Worlds = new WorldId[] { WorldId.Bobolian },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Hydra System",
                AccentColor = new Color(1.00f, 0.55f, 0.10f, 1f),
                Position = new Vector2(-112f, -64f),
                Worlds = new WorldId[] { WorldId.Ceti },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Lynx System",
                AccentColor = new Color(0.90f, 0.72f, 0.00f, 1f),
                Position = new Vector2(112f, -64f),
                Worlds = new WorldId[] { WorldId.Leonid },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Occular System",
                AccentColor = new Color(0.56f, 0.83f, 0.00f, 1f),
                Position = new Vector2(337f, -64f),
                Worlds = new WorldId[] { WorldId.Occular },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Old Ones System",
                AccentColor = new Color(0.84f, 0.20f, 1.00f, 1f),
                Position = new Vector2(-337f, -192f),
                Worlds = new WorldId[] { WorldId.OldOnes },
                MemberLabel = "1 home world",
            },
            new GalaxySystemInfo
            {
                Name = "Aqua System",
                AccentColor = new Color(0.10f, 0.60f, 0.85f, 1f),
                Position = new Vector2(-112f, -192f),
                Worlds = new WorldId[] { WorldId.Water },
                MemberLabel = "1 home world",
            },
            // 2026-12-09 (build #307 — Vossk / Nivelian /
            // Midorian Systems, SPEC section 4): the 13th, 14th
            // and 15th systems — bottom row, completing the
            // 5+5+5 layout. Each holds one duplicate world, in
            // its source world's canonical colour.
            new GalaxySystemInfo
            {
                Name = "Void System",
                AccentColor = new Color(0.75f, 0.13f, 0.50f, 1f),
                Position = new Vector2(112f, -192f),
                Worlds = new WorldId[] { WorldId.Void },
                MemberLabel = "1 home world",
            },
            // 2026-12-12 (build #375 — Jesse): Sol lists all
            // nine planets in its detail view (GalaxyTravel.
            // SolPlanets).
            // 2026-12-12 (build #377 — Sol planet worlds): all
            // nine are homeworlds now, listed in planet order
            // so system lookup by world resolves every planet
            // resolves to Astere.
        };

        // 2026-12-15 (build #390 / v382 — Jesse: Dune system):
        // SIXTEEN systems now — the 5+5+5 layout becomes 4x4
        // (columns x -337/-112/+112/+337, rows y +192/+64/-64/
        // -192; system points compacted in AddGalaxySystemPoint
        // so tap targets keep gaps). Table order is unchanged
        // (Jesse's v370 reorder); Dune System appends after
        // Void System, bottom-right, holding all 24 Dune
        // planets from DuneData in WorldId order.
        private static readonly GalaxySystemInfo[] GalaxySystems = BuildGalaxySystems();

        private static GalaxySystemInfo[] BuildGalaxySystems()
        {
            // Build #402 (Jesse, 2026-12-18): 49 systems —
            // Sol, Astere, the 34 Galaxy on Fire 2 systems
            // between Astere and Midorian (Shima inside the
            // block on the existing Kaamo/Pirate2 worlds, old
            // duplicate Shima entry removed), then Midorian..
            // Void, Dune last. Built from GalaxyTravel.Systems
            // so the two tables can never drift; positions are
            // a 7x7 grid (x -384..+384 step 128, y +228..-228
            // step 76) in map order, compact points below.
            GalaxyTravel.SystemInfo[] systems = GalaxyTravel.Systems;
            GalaxySystemInfo[] all = new GalaxySystemInfo[systems.Length];
            for (int i = 0; i < systems.Length; i++)
            {
                int col = i % 7;
                int row = i / 7;
                int count = systems[i].Members.Length;
                all[i] = new GalaxySystemInfo
                {
                    Name = systems[i].Name,
                    AccentColor = systems[i].AccentColor,
                    Position = new Vector2(
                        -384f + col * 128f, 228f - row * 76f),
                    Worlds = systems[i].Members,
                    MemberLabel = systems[i].Name == "The Black Hole"
                        ? "1 space area — no station, no planet"
                        : count == 1 ? "1 planet"
                        : count + " planets",
                };
            }
            return all;
        }

        private static int GalaxySystemIndexFor(WorldId world)
        {
            // Build #383: every world is in exactly one
            // system (Earth in Sol, Terran/Eden Prime in
            // Astere) — plain membership lookup.
            for (int i = 0; i < GalaxySystems.Length; i++)
            {
                for (int j = 0; j < GalaxySystems[i].Worlds.Length; j++)
                {
                    if (GalaxySystems[i].Worlds[j] == world)
                    {
                        return i;
                    }
                }
            }
            return -1;
        }

        // Build #414 (Jesse 2026-12-18): visited planets /
        // systems on the Galaxy Map. A system counts visited
        // when any of its worlds has been visited; the counts
        // feed the category links and the detail header.
        private static int GalaxySystemVisitedWorlds(int index)
        {
            int visited = 0;
            WorldId[] worlds = GalaxySystems[index].Worlds;
            for (int i = 0; i < worlds.Length; i++)
            {
                if (GameManager.HasVisited(worlds[i]))
                {
                    visited++;
                }
            }
            return visited;
        }

        private static bool GalaxySystemVisited(int index)
        {
            return GalaxySystemVisitedWorlds(index) > 0;
        }

        // Build #403 (Jesse, 2026-12-18): Galaxy Map pages by
        // CATEGORY — "set it up by category. Like Galaxy on
        // Fire 2 systems, Dune system etc." Eight pages, every
        // one of the 49 systems exactly once, order inside a
        // category preserved: Home Systems (Sol, Astere,
        // Midorian, Nivelian, Vossk), Galaxy on Fire 2 by
        // faction (Terran 11, Vossk 8, Nivelian 5, Mido 5 —
        // Loma's pirate-run Mido counts as Mido — Other 5,
        // incl. Shima/Kaamo), GoF2 Alien Homeworlds (Jinetali..
        // Void), Dune System. Built by name/faction so a
        // future system lands on an "Other Systems" page
        // instead of vanishing or duplicating.
        private struct GalaxyMapPage
        {
            public string Title;
            public int[] Systems;
        }

        private static readonly GalaxyMapPage[] GalaxyMapPages =
            BuildGalaxyMapPages();

        private static int GalaxySystemIndexByName(string name)
        {
            for (int i = 0; i < GalaxySystems.Length; i++)
            {
                if (GalaxySystems[i].Name == name) return i;
            }
            return -1;
        }

        private static GalaxyMapPage[] BuildGalaxyMapPages()
        {
            System.Collections.Generic.List<GalaxyMapPage> pages =
                new System.Collections.Generic.List<GalaxyMapPage>();
            bool[] assigned = new bool[GalaxySystems.Length];
            System.Action<string, System.Collections.Generic.List<int>> addPage =
                delegate(string title, System.Collections.Generic.List<int> idx)
            {
                if (idx.Count == 0) return;
                foreach (int i in idx) assigned[i] = true;
                pages.Add(new GalaxyMapPage
                {
                    Title = title,
                    Systems = idx.ToArray(),
                });
            };
            System.Func<string[], System.Collections.Generic.List<int>> byNames =
                delegate(string[] names)
            {
                System.Collections.Generic.List<int> idx =
                    new System.Collections.Generic.List<int>();
                foreach (string name in names)
                {
                    int i = GalaxySystemIndexByName(name);
                    if (i >= 0 && !assigned[i]) idx.Add(i);
                }
                return idx;
            };
            addPage("Home Systems", byNames(new string[]
            {
                "Sol System", "Outpost System", "Midorian System",
                "Nivelian System", "Vossk System",
            }));
            // Build #406 (Jesse, 2026-12-18): "Organize the
            // Galaxy map from home system to Galaxy on Fire 1,
            // Galaxy on Fire 2, Galaxy on Fire 3, Deep, Dune
            // and so on." ExtraData holds the GoF1 quadrants,
            // Alliances and DEEP in one table, so its pages
            // build in two calls: GoF1 here, right after Home;
            // Alliances/DEEP after Neox (below). Categories
            // chunk 10/page, in ExtraData order within each
            // call.
            System.Action<bool> addExtraDataPages =
                delegate(bool galaxyOnFire1)
            {
                string curCat = null;
                System.Collections.Generic.List<int> idx =
                    new System.Collections.Generic.List<int>();
                int part = 1;
                System.Action flush = delegate
                {
                    if (curCat == null || idx.Count == 0) return;
                    addPage(curCat + " " + part, idx);
                    idx = new System.Collections.Generic.List<int>();
                };
                for (int i = 0; i < ExtraData.Systems.Length; i++)
                {
                    string cat = ExtraData.Systems[i].Category;
                    bool isGoF1 = cat.StartsWith(
                        "Galaxy on Fire 1");
                    if (isGoF1 != galaxyOnFire1) continue;
                    if (cat != curCat) { flush(); curCat = cat; part = 1; }
                    if (idx.Count >= 10) { flush(); part++; }
                    int gi = GalaxySystemIndexByName(ExtraData.Systems[i].Name);
                    if (gi >= 0 && !assigned[gi]) idx.Add(gi);
                }
                flush();
            };
            addExtraDataPages(true);
            string[] factions = new string[]
            {
                "Terran Federation", "Vossk Empire",
                "Nivelian Republic", "Mido Confederation", "Other",
            };
            string[] factionTitles = new string[]
            {
                "Galaxy on Fire 2 — Terran",
                "Galaxy on Fire 2 — Vossk",
                "Galaxy on Fire 2 — Nivelian",
                "Galaxy on Fire 2 — Mido",
                "Galaxy on Fire 2 — Other",
            };
            for (int f = 0; f < factions.Length; f++)
            {
                System.Collections.Generic.List<int> idx =
                    new System.Collections.Generic.List<int>();
                for (int i = 0; i < Gof2Data.Systems.Length; i++)
                {
                    string faction = Gof2Data.Systems[i].Faction;
                    bool match = factions[f] == "Mido Confederation"
                        ? faction.StartsWith("Mido Confederation")
                        : faction == factions[f];
                    if (!match) continue;
                    int gi = GalaxySystemIndexByName(
                        Gof2Data.Systems[i].Name);
                    if (gi >= 0 && !assigned[gi]) idx.Add(gi);
                }
                addPage(factionTitles[f], idx);
            }
            // Build #408 (Jesse, 2026-12-18): "Include the
            // Shima system as its own category on the main
            // Galaxy map page but also keep it where it
            // currently is now." Shima System category page
            // here, with the GoF2 block; the same system
            // index also stays listed on Galaxy on Fire 2
            // — Other above (assigned[] already true, so
            // the Other Systems sweep never duplicates it).
            int shimaIndex = GalaxySystemIndexByName(
                "Shima System");
            if (shimaIndex >= 0)
            {
                pages.Add(new GalaxyMapPage
                {
                    Title = "Shima System",
                    Systems = new int[] { shimaIndex },
                });
            }
            // Build #406 (Jesse, 2026-12-18): "All GoF2
            // categories should be together, same for other
            // categories." GoF2 Alien Homeworlds sits with the
            // Galaxy on Fire 2 faction pages, before Neox;
            // page order drives the main-page links and
            // PREV/NEXT, so every game stays contiguous:
            // Home, GoF1, GoF2, GoF3 Neox, Alliances, DEEP,
            // Dune.
            addPage("GoF2 Alien Homeworlds", byNames(new string[]
            {
                "Jinetali System", "Tjeya System",
                "Bobolian System", "Hydra System", "Lynx System",
                "Occular System", "Old Ones System",
                "Aqua System", "Void System",
            }));
            // v640 (Jesse): Void System gets its own category
            // page on the main Galaxy Map, and stays listed
            // where it currently is above (Shima pattern).
            int voidIndex = GalaxySystemIndexByName("Void System");
            if (voidIndex >= 0)
            {
                pages.Add(new GalaxyMapPage
                {
                    Title = "Void System",
                    Systems = new int[] { voidIndex },
                });
            }
            // v664 (Jesse): Valkyrie System (Her Jaza) and
            // Supernova System (Ginoya) each get their own
            // category page on the main Galaxy Map, ADDED —
            // both stay listed where they currently are on
            // their Galaxy on Fire 2 faction pages above
            // (Shima/Void pattern; adding, not moving).
            int valkyrieIndex = GalaxySystemIndexByName(
                "Her Jaza System");
            if (valkyrieIndex >= 0)
            {
                pages.Add(new GalaxyMapPage
                {
                    Title = "Valkyrie System",
                    Systems = new int[] { valkyrieIndex },
                });
            }
            int supernovaIndex = GalaxySystemIndexByName(
                "Ginoya System");
            if (supernovaIndex >= 0)
            {
                pages.Add(new GalaxyMapPage
                {
                    Title = "Supernova System",
                    Systems = new int[] { supernovaIndex },
                });
            }
            // Build #403 (Jesse, 2026-12-18): Galaxy on Fire 3
            // Neox gets its own category pages (standing rule:
            // systems from another game get their own Galaxy
            // Map category). 25 systems in map unlock order,
            // chunked 10/page so the 200x110 tap targets stay
            // readable (layout max 12/page; two pages would
            // need 13) — Neox 1/3 Trim (Anchorage..Thorn),
            // 2/3 Porros + Mkkt Bkkt hub (Rhea..Mkkt Bkkt
            // Club), 3/3 Rigant (Incident Ash..Rupture).
            int neoxPages = (NeoxData.Systems.Length + 9) / 10;
            for (int p = 0; p < neoxPages; p++)
            {
                System.Collections.Generic.List<int> idx =
                    new System.Collections.Generic.List<int>();
                for (int i = p * 10;
                     i < System.Math.Min((p + 1) * 10,
                         NeoxData.Systems.Length); i++)
                {
                    int gi = GalaxySystemIndexByName(
                        NeoxData.Systems[i].Name);
                    if (gi >= 0 && !assigned[gi]) idx.Add(gi);
                }
                addPage("Galaxy on Fire 3 — Neox " + (p + 1)
                    + "/" + neoxPages, idx);
            }
            // Build #406 (Jesse, 2026-12-18): Alliances / DEEP
            // (and any future non-GoF1 ExtraData category) sit
            // after Galaxy on Fire 3, before Dune — Alliances
            // placement is Jewel's call, its series spot.
            addExtraDataPages(false);
            addPage("Void Boss System", byNames(new string[]
            {
                "Void Boss System",
            }));
            // Build #516 (Jesse): The Black Hole — own region.
            addPage("The Black Hole", byNames(new string[]
            {
                "The Black Hole",
            }));
            addPage("Dune System", byNames(new string[]
            {
                "Dune System",
            }));
            // v599 (Jesse): Stranger system — own category page.
            addPage("Stranger System", byNames(new string[]
            {
                "Stranger System",
            }));
            System.Collections.Generic.List<int> rest =
                new System.Collections.Generic.List<int>();
            for (int i = 0; i < GalaxySystems.Length; i++)
            {
                if (!assigned[i]) rest.Add(i);
            }
            addPage("Other Systems", rest);
            return pages.ToArray();
        }

        private static int GalaxyMapPageForSystem(int systemIndex)
        {
            for (int p = 0; p < GalaxyMapPages.Length; p++)
            {
                foreach (int i in GalaxyMapPages[p].Systems)
                {
                    if (i == systemIndex) return p;
                }
            }
            return 0;
        }

        // Slot position on a category page: 4 columns, rows
        // centred, pitch 225x150 in map-area coords. Tap
        // targets 200x110 keep 25/40 px gaps; the bottom row
        // (centre -130, bottom -185) clears the reserved
        // page-control strip (map y -256..-212), so PREV /
        // NEXT / Key never cover a system (Dune included).
        private static Vector2 GalaxyPagePosition(int slot, int count)
        {
            int rows = (count + 3) / 4;
            int row = slot / 4;
            int col = slot % 4;
            int colsInRow = System.Math.Min(4, count - row * 4);
            float x = (col - (colsInRow - 1) * 0.5f) * 225f;
            float y = rows <= 1 ? 20f
                : rows == 2 ? 95f - row * 150f
                : 170f - row * 150f;
            return new Vector2(x, y);
        }

        // The map's name for a home world — Jesse's words:
        // "Martian Home" for the Sol destination (2026-12-08
        // 00:46 EST), "Void Home Planet" for the Void destination
        // (00:44 EST), "Nivelian Home World" / "Midorian Planet"
        // / "Pirate Home World" (00:32 / 00:35 EST), "Terran Outpost"
        // for Terran (build #259).
        private static string GalaxyMapWorldName(WorldId world)
        {
            if (world == WorldId.Mars) return "Martian Home";
            if (world == WorldId.Void) return "Void Home Planet";
            // Build #417 (Jesse): Void Boss map label is
            // "Void Outpost" — it fell through to the
            // "Terran Outpost" default before.
            if (world == WorldId.VoidBoss) return "Void Outpost";
            if (world == WorldId.BlackHole) return "The Black Hole";
            if (world == WorldId.StrangerThings) return "Stranger Things"; // v599
            if (world == WorldId.Vossk) return "Vossk Outpost";
            if (world == WorldId.Nivelian) return "Nivelian Outpost";
            if (world == WorldId.Midorian) return "Midorian Outpost";
            if (world == WorldId.Pirate) return "Pirate Outpost";
            // 2026-12-08 (build #260): the seven new worlds'
            // map names (the Homeworlds names — see
            // GalaxyTravel.cs).
            if (world == WorldId.Octopod) return "Octopod Home World";
            if (world == WorldId.Grey) return "Grey Home World";
            if (world == WorldId.Bobolian) return "Bobolian Home World";
            if (world == WorldId.Ceti) return "Ceti Home World";
            if (world == WorldId.Leonid) return "Leonid Home World";
            if (world == WorldId.Occular) return "Occular Home World";
            if (world == WorldId.OldOnes) return "Old Ones Home World";
            // 2026-12-08 (build #264): the Kaamo World's map
            // name (the Homeworlds name — see GalaxyTravel.cs).
            if (world == WorldId.Kaamo) return "Kaamo World";
            // 2026-12-08 (build #266): the Water World's map
            // name (the Homeworlds name — see GalaxyTravel.cs).
            if (world == WorldId.Water) return "Water World";
            // 2026-12-09 (build #307): the four duplicate
            // worlds' map names (the Homeworlds names — see
            // GalaxyTravel.cs). Jesse's spelling: "Vossk Home
            // World" (two words) / "Nivelian Home World" /
            // "Midorian Home World" / "Pirate Outpost".
            if (world == WorldId.Vossk2) return "Vossk Home World";
            if (world == WorldId.Nivelian2) return "Nivelian Home World";
            if (world == WorldId.Midorian2) return "Midorian Home World";
            if (world == WorldId.Pirate2) return "Pirate Outpost";
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // seven planets' map names (the SolPlanets names).
            if (world == WorldId.Mercury) return "Mercury";
            if (world == WorldId.Venus) return "Venus";
            if (world == WorldId.Jupiter) return "Jupiter";
            if (world == WorldId.Saturn) return "Saturn";
            if (world == WorldId.Uranus) return "Uranus";
            if (world == WorldId.Neptune) return "Neptune";
            if (world == WorldId.Pluto) return "Pluto";
            if (world == WorldId.Earth) return "Earth"; // build #383
            // build #390 (Dune system): Dune planet names.
            if (WorldData.IsGenericPlanetWorld(world)) return DuneData.NameFor(world); // build #402: Dune + GoF2 names
            return "Terran Outpost";
        }

        // The map's disc / label colour for a home world — the
        // Homeworlds AccentColor when the gate agent has added
        // the world there, else the world's own colour (Nivelian
        // blue / Midorian yellow / Pirate red are Jesse's sky /
        // space colours for the new worlds).
        private static Color GalaxyMapWorldAccent(WorldId world)
        {
            GalaxyTravel.HomeworldInfo[] worlds = GalaxyTravel.Homeworlds;
            for (int i = 0; i < worlds.Length; i++)
            {
                if (worlds[i].Id == world)
                {
                    return worlds[i].AccentColor;
                }
            }
            if (world == WorldId.Nivelian) return new Color(0.20f, 0.55f, 1.0f, 1f);
            if (world == WorldId.Midorian) return new Color(1.0f, 0.85f, 0.20f, 1f);
            if (world == WorldId.Pirate) return new Color(1.0f, 0.25f, 0.20f, 1f);
            // 2026-12-08 (build #260): the seven new worlds'
            // colours (the Homeworlds AccentColors, design §7).
            if (world == WorldId.Octopod) return new Color(0.09f, 0.71f, 0.77f, 1f);
            if (world == WorldId.Grey) return new Color(0.50f, 0.50f, 0.50f, 1f);
            if (world == WorldId.Bobolian) return new Color(0.44f, 0.28f, 0.91f, 1f);
            if (world == WorldId.Ceti) return new Color(1.00f, 0.55f, 0.10f, 1f);
            if (world == WorldId.Leonid) return new Color(0.90f, 0.72f, 0.00f, 1f);
            if (world == WorldId.Occular) return new Color(0.56f, 0.83f, 0.00f, 1f);
            if (world == WorldId.OldOnes) return new Color(0.84f, 0.20f, 1.00f, 1f);
            // 2026-12-08 (build #264): the Kaamo World's colour
            // (the Homeworlds AccentColor — dark red #7A0C14,
            // design §7).
            if (world == WorldId.Kaamo) return new Color(0.48f, 0.05f, 0.08f, 1f);
            // 2026-12-08 (build #266): the Water World's colour
            // (the Homeworlds AccentColor — water blue ~201°,
            // design §7).
            if (world == WorldId.Water) return new Color(0.10f, 0.60f, 0.85f, 1f);
            if (world == WorldId.Vossk) return new Color(0.15f, 0.70f, 0.30f, 1f);
            if (world == WorldId.Void) return new Color(0.75f, 0.13f, 0.50f, 1f);
            if (world == WorldId.Mars) return new Color(0.76f, 0.27f, 0.05f, 1f);
            return new Color(0.25f, 0.55f, 0.85f, 1f);
        }

        // Map-area position of a member world inside its system's
        // detail view, by system index + member index (GoF2-style:
        // planets on orbit rings around a central sun). Astere's
        // five worlds sit on two rings (r 145 / r 260) around the
        // sun at (0, +10); the single-world systems put their
        // world on one ring (r 180) around the sun at (0, 0).
        // Tap targets are 150 wide, so the Astere neighbours sit
        // 160+ apart — no overlap; labels are 170 wide, so the
        // outer labels span to +/-335, inside the +/-450 edge.
        private static Vector2 GalaxyWorldDetailPosition(int systemIndex, int worldIndex)
        {
            // Build #402: driven by member count / name, not
            // hardcoded indices (Astere stays 1; Dune is last;
            // Shima sits inside the GoF2 block). Astere and
            // Dune layouts unchanged; 1-5 member systems
            // (every GoF2 system) use orbit positions.
            GalaxySystemInfo system = GalaxySystems[systemIndex];
            if (systemIndex == 1) // Astere
            {
                if (worldIndex == 0) return new Vector2(-250f, 80f);
                if (worldIndex == 1) return new Vector2(-80f, 130f);
                if (worldIndex == 2) return new Vector2(80f, 130f);
                if (worldIndex == 3) return new Vector2(250f, 80f);
                return new Vector2(0f, -135f);
            }
            if (system.Name == "Dune System")
            {
                int col = worldIndex % 6;
                int row = worldIndex / 6;
                return new Vector2(-375f + col * 150f, 195f - row * 130f);
            }
            int count = system.Worlds.Length;
            if (count <= 1)
            {
                return new Vector2(180f, 0f);
            }
            if (count == 2)
            {
                // Kaamo stays at (180, 0) — UNCHANGED.
                return worldIndex == 0
                    ? new Vector2(180f, 0f) : new Vector2(-180f, 0f);
            }
            float angle = (90f - worldIndex * 360f / count)
                * Mathf.Deg2Rad;
            return new Vector2(
                Mathf.Cos(angle) * 260f, Mathf.Sin(angle) * 150f);
        }

        // The tracked mission's destination, for the GoF2 mission
        // markers: gold = next story mission, silver = next
        // freelance (MissionManager.TrackedMission + isStory —
        // the mission system exposes both, so no new API is
        // invented). False when nothing is tracked or the target
        // has no position (Vector3.zero = no target yet).
        private static bool TryTrackedMissionSystem(out int systemIndex, out WorldId world, out bool isStory)
        {
            systemIndex = -1;
            world = GameManager.CurrentWorld;
            isStory = false;
            MissionManager manager = MissionManager.Instance;
            if (manager == null || manager.TrackedMission == null)
            {
                return false;
            }
            MissionInstance mission = manager.TrackedMission;
            Vector3 target = mission.TargetPosition();
            if (target == Vector3.zero)
            {
                return false;
            }
            world = WorldData.WorldForX(target.x);
            systemIndex = GalaxySystemIndexFor(world);
            isStory = mission.isStory;
            return systemIndex >= 0;
        }

        // Jesse 2026-12-25: current mission destinations show
        // up on the Galaxy Map -- EVERY active mission (story /
        // campaign + board), not only the tracked one, at every
        // map level (region tile, system point, planet point)
        // and named in the top banner. Destination world = the
        // world holding the mission's current target position
        // (campaign: the current travel leg / objective world;
        // delivery: the destination town's world), the same
        // resolution TryTrackedMissionSystem already used.
        // Cached per frame: one map rebuild asks per point.
        private static Dictionary<WorldId, bool>
            s_galaxyMissionDestinations;
        private static int s_galaxyMissionDestinationsFrame = -1;

        private static Dictionary<WorldId, bool>
            GalaxyMissionDestinationWorlds()
        {
            if (s_galaxyMissionDestinations != null
                && s_galaxyMissionDestinationsFrame
                    == Time.frameCount)
            {
                return s_galaxyMissionDestinations;
            }
            Dictionary<WorldId, bool> worlds =
                new Dictionary<WorldId, bool>();
            MissionManager manager = MissionManager.Instance;
            if (manager != null && manager.ActiveMissions != null)
            {
                foreach (MissionInstance mission
                    in manager.ActiveMissions)
                {
                    if (mission == null)
                    {
                        continue;
                    }
                    Vector3 target = mission.TargetPosition();
                    if (target == Vector3.zero)
                    {
                        continue;
                    }
                    WorldId world = WorldData.WorldForX(target.x);
                    bool existing;
                    if (!worlds.TryGetValue(world, out existing)
                        || mission.isStory)
                    {
                        worlds[world] = mission.isStory;
                    }
                }
            }
            s_galaxyMissionDestinations = worlds;
            s_galaxyMissionDestinationsFrame = Time.frameCount;
            return worlds;
        }

        private static bool GalaxyMissionDestinationForSystem(
            int systemIndex, out bool isStory)
        {
            isStory = false;
            bool found = false;
            foreach (KeyValuePair<WorldId, bool> pair
                in GalaxyMissionDestinationWorlds())
            {
                if (GalaxySystemIndexFor(pair.Key) == systemIndex)
                {
                    found = true;
                    if (pair.Value)
                    {
                        isStory = true;
                    }
                }
            }
            return found;
        }

        private static string GalaxyMissionDestinationLabel()
        {
            Dictionary<WorldId, bool> worlds =
                GalaxyMissionDestinationWorlds();
            if (worlds.Count == 0)
            {
                return string.Empty;
            }
            string label = "\u25c6 MISSION: ";
            bool first = true;
            foreach (KeyValuePair<WorldId, bool> pair in worlds)
            {
                if (!first)
                {
                    label += " \u2022 ";
                }
                label += GalaxyMapWorldName(pair.Key);
                first = false;
            }
            return label;
        }

        // Build #442 (Jesse 2026-12-20): "Add a shadow to
        // the text to make it easier to read." A dark drop
        // shadow behind every Galaxy Map label and button
        // caption, so the original-size text stands out
        // against the starfield and the panel. Galaxy Map
        // only — the shared CreateLabel is untouched.
        private static void AddGalaxyMapTextShadow(Text text)
        {
            if (text == null)
            {
                return;
            }
            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 1f);
            shadow.effectDistance = new Vector2(2f, -2f);
            shadow.useGraphicAlpha = true;
            // Jesse 2026-12-26: brighter Galaxy Map text --
            // a dark outline as well as the shadow, so every
            // label stands out against the planet images and
            // the starfield behind them.
            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
            outline.effectDistance = new Vector2(1.25f, -1.25f);
            outline.useGraphicAlpha = true;
        }

        private static Text CreateGalaxyMapLabel(
            Transform parent, string content, int fontSize)
        {
            Text text = CreateLabel(parent, content, fontSize);
            AddGalaxyMapTextShadow(text);
            return text;
        }

        // Jesse 2026-12-26: "Make all of the planet images
        // and text on the galaxy map brighter so they're
        // easier to see." Planet / system discs and their
        // name labels used the raw accent colour, halved
        // when unvisited -- dark accents (dark red, purple,
        // grey) nearly vanished against the starfield. This
        // lifts every accent to a bright, vivid version of
        // itself (peak channel scaled up, plus a white lift);
        // unvisited points stay slightly less bright than
        // visited / current ones so the visited distinction
        // (and its VISITED label) still reads, but nothing
        // is half-dim any more.
        private static Color BrightGalaxyAccent(
            Color color, bool visitedOrCurrent)
        {
            float peak = Mathf.Max(color.r,
                Mathf.Max(color.g, color.b));
            float scale = peak > 0.01f
                ? Mathf.Min(1.55f, 1.05f / peak) : 1.55f;
            float dim = visitedOrCurrent ? 1f : 0.85f;
            return new Color(
                Mathf.Min(1f, color.r * scale + 0.16f) * dim,
                Mathf.Min(1f, color.g * scale + 0.16f) * dim,
                Mathf.Min(1f, color.b * scale + 0.16f) * dim,
                1f);
        }


        // v638 (Jesse approved 2026-12-30): galaxy-map faction
        // colours -- Vossk green, Nivelian blue, Terran yellow,
        // Pirate red -- for region-button galaxy backgrounds
        // and system/planet name text.
        private static bool GalaxyFactionColor(string factionOrTitle, out Color color)
        {
            color = Color.white;
            if (string.IsNullOrEmpty(factionOrTitle)) return false;
            if (factionOrTitle.Contains("Vossk"))
            { color = new Color(0.35f, 0.95f, 0.45f, 1f); return true; }
            if (factionOrTitle.Contains("Nivelian"))
            { color = new Color(0.35f, 0.65f, 1.00f, 1f); return true; }
            if (factionOrTitle.Contains("Terran"))
            { color = new Color(1.00f, 0.85f, 0.20f, 1f); return true; }
            if (factionOrTitle.Contains("Pirate")
                || factionOrTitle.ToLowerInvariant().Contains("pirate"))
            { color = new Color(1.00f, 0.30f, 0.25f, 1f); return true; }
            return false;
        }

        private static bool GalaxySystemFactionColor(
            GalaxySystemInfo system, out Color color)
        {
            if (GalaxyFactionColor(system.Name, out color)) return true;
            if (system.Name == "Sol System")
            { color = new Color(1.00f, 0.85f, 0.20f, 1f); return true; }
            for (int i = 0; i < Gof2Data.Systems.Length; i++)
            {
                if (Gof2Data.Systems[i].Name == system.Name)
                    return GalaxyFactionColor(
                        Gof2Data.Systems[i].Faction, out color);
            }
            color = Color.white;
            return false;
        }

        private static bool GalaxyWorldFactionColor(
            WorldId world, out Color color)
        {
            if (world == WorldId.Vossk || world == WorldId.Vossk2)
            { color = new Color(0.35f, 0.95f, 0.45f, 1f); return true; }
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
            { color = new Color(0.35f, 0.65f, 1.00f, 1f); return true; }
            if (world == WorldId.Terran || world == WorldId.Earth)
            { color = new Color(1.00f, 0.85f, 0.20f, 1f); return true; }
            if (world == WorldId.Pirate || world == WorldId.Pirate2)
            { color = new Color(1.00f, 0.30f, 0.25f, 1f); return true; }
            return GalaxyFactionColor(Gof2Data.FactionFor(world), out color);
        }

        // A dark labelled button for the Galaxy Map chrome (BACK /
        // Back / Key) — the close button's colours (see
        // CreatePickerCloseButton) with a text label instead of an
        // "X". The caller anchors and positions it.
        private Button CreateGalaxyMapTextButton(Transform parent, string name, string label, int fontSize, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.18f, 0.90f);
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.14f, 0.18f, 0.90f);
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            Text labelText = CreateGalaxyMapLabel(go.transform, label, fontSize);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        private void BuildGalaxyMap()
        {
            galaxyMapPicker = new GameObject("GalaxyMap");
            galaxyMapPicker.transform.SetParent(canvasObj.transform, false);
            RectTransform mapRect = galaxyMapPicker.AddComponent<RectTransform>();
            mapRect.anchorMin = Vector2.zero;
            mapRect.anchorMax = Vector2.one;
            mapRect.offsetMin = Vector2.zero;
            mapRect.offsetMax = Vector2.zero;

            // Dim blocker: taps outside the panel close the map.
            TryBuildChrome("GalaxyMap blocker", () =>
            {
                GameObject blockerObj = new GameObject("GalaxyMapBlocker");
                blockerObj.transform.SetParent(galaxyMapPicker.transform, false);
                Image blockerImage = blockerObj.AddComponent<Image>();
                blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
                RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
                blockerRect.anchorMin = Vector2.zero;
                blockerRect.anchorMax = Vector2.one;
                blockerRect.offsetMin = Vector2.zero;
                blockerRect.offsetMax = Vector2.zero;
                Button blockerButton = blockerObj.AddComponent<Button>();
                blockerButton.onClick.AddListener(CloseGalaxyMap);
            });

            // Centred panel.
            // 2026-12-06 (build #186 — Martian Prime): widened
            // 560 -> 920 so the fourth homeworld fits the straight
            // row at +360 (labels span to +445; the old 560 panel
            // would have clipped Mars off its right edge). The
            // panel is centred, so the extra width spreads evenly.
            GameObject panelObj = new GameObject("GalaxyMapPanel");
            panelObj.transform.SetParent(galaxyMapPicker.transform, false);
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(920f, 600f);
            panelRect.anchoredPosition = Vector2.zero;
            panelImage.color = new Color(0.02f, 0.03f, 0.06f, 1f);

            // Build #526 (Jesse): space / galaxy backgrounds
            // as the panel's FIRST children — title, chrome,
            // star map, points and legend all draw over
            // them. Opaque, raycast off, stretched to the
            // whole panel. Space shows on the main page and
            // every subcategory screen; the galaxy shows on
            // the planet screen (UpdateGalaxyMapChrome).
            TryBuildChrome("GalaxyMap backgrounds", () =>
            {
                galaxySpaceBackground = CreateGalaxyBackground(
                    panelObj.transform, "GalaxySpaceBackground",
                    GalaxySpaceBackgroundSprite());
                galaxyGalaxyBackground = CreateGalaxyBackground(
                    panelObj.transform, "GalaxyGalaxyBackground",
                    GalaxyBackgroundSprite());
                galaxySpaceBackground.gameObject.SetActive(true);
                galaxyGalaxyBackground.gameObject.SetActive(false);
            });

            // Title.
            TryBuildChrome("GalaxyMap title", () =>
            {
                Text titleText = CreateGalaxyMapLabel(panelObj.transform, "EXPLORE GALAXY", 22); // build #516 regions
                RectTransform titleRect = titleText.rectTransform;
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.pivot = new Vector2(0.5f, 1f);
                titleRect.anchoredPosition = new Vector2(0f, -14f);
                titleRect.sizeDelta = new Vector2(0f, 36f);
            });

            // X button, top-LEFT of the panel (build 24: plain
            // builder — see CreatePickerCloseButton). 2026-12-04
            // (build #97, Jesse): moved from top-right, same
            // reason as the DEST / Kahdor pickers — the top
            // row's WORLD MAP button now sits where the X was.
            // 2026-12-08 (build #257): the system view keeps this
            // X; the system detail view hides it and shows BACK in
            // its place (plus a second X top-right) — see
            // UpdateGalaxyMapChrome.
            TryBuildChrome("GalaxyMap close button", () =>
            {
                galaxyCloseButton = CreatePickerCloseButton(panelObj.transform, "GalaxyMapClose");
                AddGalaxyMapTextShadow(
                    galaxyCloseButton.GetComponentInChildren<Text>());
                RectTransform closeRect = galaxyCloseButton.GetComponent<RectTransform>();
                closeRect.anchorMin = new Vector2(0f, 1f);
                closeRect.anchorMax = new Vector2(0f, 1f);
                closeRect.pivot = new Vector2(0f, 1f);
                closeRect.anchoredPosition = new Vector2(10f, -10f);
                galaxyCloseButton.onClick.AddListener(CloseGalaxyMap);
            });

            // 2026-12-08 (build #257 — GoF2-style detail view):
            // BACK top-left (where the X sits — it returns to the
            // system view), a second X top-right (the X still
            // closes the map), the top-left info panel (system
            // name in its accent colour + member count, where
            // GoF2 shows faction / security — Groundfire has no
            // security ratings, so no rating line), Back
            // bottom-left and Key bottom-right (GoF2's chrome).
            // All hidden until the detail view opens — Key shows
            // in both views. Built here, toggled by
            // UpdateGalaxyMapChrome; each guarded on its own so
            // one failed button never kills the map.
            TryBuildChrome("GalaxyMap detail BACK button", () =>
            {
                galaxyBackTopButton = CreateGalaxyMapTextButton(panelObj.transform, "GalaxyMapBackTop", "BACK", 16, new Vector2(110f, 44f));
                RectTransform backRect = galaxyBackTopButton.GetComponent<RectTransform>();
                backRect.anchorMin = new Vector2(0f, 1f);
                backRect.anchorMax = new Vector2(0f, 1f);
                backRect.pivot = new Vector2(0f, 1f);
                backRect.anchoredPosition = new Vector2(10f, -10f);
                galaxyBackTopButton.onClick.AddListener(OnGalaxyBackTapped);
                galaxyBackTopButton.gameObject.SetActive(false);
            });
            TryBuildChrome("GalaxyMap detail close button", () =>
            {
                galaxyDetailCloseButton = CreatePickerCloseButton(panelObj.transform, "GalaxyMapDetailClose");
                AddGalaxyMapTextShadow(
                    galaxyDetailCloseButton.GetComponentInChildren<Text>());
                RectTransform detailCloseRect = galaxyDetailCloseButton.GetComponent<RectTransform>();
                detailCloseRect.anchorMin = new Vector2(1f, 1f);
                detailCloseRect.anchorMax = new Vector2(1f, 1f);
                detailCloseRect.pivot = new Vector2(1f, 1f);
                detailCloseRect.anchoredPosition = new Vector2(-10f, -10f);
                galaxyDetailCloseButton.onClick.AddListener(CloseGalaxyMap);
                galaxyDetailCloseButton.gameObject.SetActive(false);
            });
            TryBuildChrome("GalaxyMap info panel", () =>
            {
                galaxyInfoPanel = new GameObject("GalaxyMapInfoPanel");
                galaxyInfoPanel.transform.SetParent(panelObj.transform, false);
                RectTransform infoRect = galaxyInfoPanel.AddComponent<RectTransform>();
                infoRect.anchorMin = new Vector2(0f, 1f);
                infoRect.anchorMax = new Vector2(0f, 1f);
                infoRect.pivot = new Vector2(0f, 1f);
                infoRect.anchoredPosition = new Vector2(10f, -64f);
                infoRect.sizeDelta = new Vector2(300f, 56f);
                galaxyInfoNameText = CreateGalaxyMapLabel(galaxyInfoPanel.transform, "", 18);
                RectTransform infoNameRect = galaxyInfoNameText.rectTransform;
                infoNameRect.anchorMin = new Vector2(0f, 1f);
                infoNameRect.anchorMax = new Vector2(0f, 1f);
                infoNameRect.pivot = new Vector2(0f, 1f);
                infoNameRect.anchoredPosition = new Vector2(0f, -4f);
                infoNameRect.sizeDelta = new Vector2(300f, 26f);
                galaxyInfoNameText.alignment = TextAnchor.MiddleLeft;
                galaxyInfoCountText = CreateGalaxyMapLabel(galaxyInfoPanel.transform, "", 13);
                RectTransform infoCountRect = galaxyInfoCountText.rectTransform;
                infoCountRect.anchorMin = new Vector2(0f, 1f);
                infoCountRect.anchorMax = new Vector2(0f, 1f);
                infoCountRect.pivot = new Vector2(0f, 1f);
                infoCountRect.anchoredPosition = new Vector2(0f, -30f);
                infoCountRect.sizeDelta = new Vector2(300f, 20f);
                galaxyInfoCountText.alignment = TextAnchor.MiddleLeft;
                galaxyInfoCountText.color = new Color(1f, 0.98f, 0.92f, 1f);
                galaxyInfoPanel.SetActive(false);
            });
            TryBuildChrome("GalaxyMap detail Back button", () =>
            {
                galaxyBackBottomButton = CreateGalaxyMapTextButton(panelObj.transform, "GalaxyMapBackBottom", "Back", 16, new Vector2(100f, 44f));
                RectTransform backBottomRect = galaxyBackBottomButton.GetComponent<RectTransform>();
                backBottomRect.anchorMin = new Vector2(0f, 0f);
                backBottomRect.anchorMax = new Vector2(0f, 0f);
                backBottomRect.pivot = new Vector2(0f, 0f);
                backBottomRect.anchoredPosition = new Vector2(10f, 10f);
                galaxyBackBottomButton.onClick.AddListener(OnGalaxyBackTapped);
                galaxyBackBottomButton.gameObject.SetActive(false);
            });
            TryBuildChrome("GalaxyMap Key button", () =>
            {
                galaxyKeyButton = CreateGalaxyMapTextButton(panelObj.transform, "GalaxyMapKey", "Key", 16, new Vector2(80f, 44f));
                RectTransform keyRect = galaxyKeyButton.GetComponent<RectTransform>();
                keyRect.anchorMin = new Vector2(1f, 0f);
                keyRect.anchorMax = new Vector2(1f, 0f);
                keyRect.pivot = new Vector2(1f, 0f);
                keyRect.anchoredPosition = new Vector2(-10f, 10f);
                galaxyKeyButton.onClick.AddListener(OnGalaxyKeyTapped);
            });
            // Build #403: page controls in the reserved bottom
            // strip — PREV bottom-left, category + page
            // indicator centred, NEXT left of Key. Panel 920
            // wide: PREV 10..130, indicator 250..670,
            // NEXT 700..820, Key 830..910 — nothing overlaps.
            // Hidden in the detail view (Back sits bottom-left
            // there); toggled by UpdateGalaxyMapChrome.
            TryBuildChrome("GalaxyMap PREV page button", () =>
            {
                galaxyPrevPageButton = CreateGalaxyMapTextButton(panelObj.transform, "GalaxyMapPrevPage", "< PREV", 16, new Vector2(120f, 44f));
                RectTransform prevRect = galaxyPrevPageButton.GetComponent<RectTransform>();
                prevRect.anchorMin = new Vector2(0f, 0f);
                prevRect.anchorMax = new Vector2(0f, 0f);
                prevRect.pivot = new Vector2(0f, 0f);
                prevRect.anchoredPosition = new Vector2(10f, 10f);
                galaxyPrevPageButton.onClick.AddListener(OnGalaxyPrevPageTapped);
            });
            TryBuildChrome("GalaxyMap NEXT page button", () =>
            {
                galaxyNextPageButton = CreateGalaxyMapTextButton(panelObj.transform, "GalaxyMapNextPage", "NEXT >", 16, new Vector2(120f, 44f));
                RectTransform nextRect = galaxyNextPageButton.GetComponent<RectTransform>();
                nextRect.anchorMin = new Vector2(1f, 0f);
                nextRect.anchorMax = new Vector2(1f, 0f);
                nextRect.pivot = new Vector2(1f, 0f);
                nextRect.anchoredPosition = new Vector2(-100f, 10f);
                galaxyNextPageButton.onClick.AddListener(OnGalaxyNextPageTapped);
            });
            TryBuildChrome("GalaxyMap page indicator", () =>
            {
                galaxyPageIndicatorText = CreateGalaxyMapLabel(panelObj.transform, "", 15);
                RectTransform indRect = galaxyPageIndicatorText.rectTransform;
                indRect.anchorMin = new Vector2(0.5f, 0f);
                indRect.anchorMax = new Vector2(0.5f, 0f);
                indRect.pivot = new Vector2(0.5f, 0f);
                indRect.anchoredPosition = new Vector2(0f, 16f);
                indRect.sizeDelta = new Vector2(420f, 32f);
                galaxyPageIndicatorText.alignment = TextAnchor.MiddleCenter;
                galaxyPageIndicatorText.color = new Color(1f, 0.98f, 0.92f, 1f);
            });
            TryBuildChrome("GalaxyMap category title", () =>
            {
                galaxyPageTitleText = CreateGalaxyMapLabel(panelObj.transform, "", 18);
                RectTransform catRect = galaxyPageTitleText.rectTransform;
                catRect.anchorMin = new Vector2(0.5f, 1f);
                catRect.anchorMax = new Vector2(0.5f, 1f);
                catRect.pivot = new Vector2(0.5f, 1f);
                catRect.anchoredPosition = new Vector2(0f, -52f);
                catRect.sizeDelta = new Vector2(980f, 34f);
                galaxyPageTitleText.alignment = TextAnchor.MiddleCenter;
                galaxyPageTitleText.color = new Color(0.95f, 0.75f, 0.20f, 1f);
                galaxyPageTitleText.fontStyle = FontStyle.Bold;
                Outline titleOutline =
                    galaxyPageTitleText.gameObject
                        .AddComponent<Outline>();
                titleOutline.effectColor =
                    new Color(0f, 0f, 0f, 0.95f);
                titleOutline.effectDistance =
                    new Vector2(2f, -2f);
            });
            TryBuildChrome("GalaxyMap legend panel", () =>
            {
                galaxyLegendPanel = new GameObject("GalaxyMapLegend");
                galaxyLegendPanel.transform.SetParent(panelObj.transform, false);
                Image legendImage = galaxyLegendPanel.AddComponent<Image>();
                legendImage.color = new Color(0.05f, 0.06f, 0.09f, 0.97f);
                RectTransform legendRect = galaxyLegendPanel.GetComponent<RectTransform>();
                legendRect.anchorMin = new Vector2(0.5f, 0.5f);
                legendRect.anchorMax = new Vector2(0.5f, 0.5f);
                legendRect.pivot = new Vector2(0.5f, 0.5f);
                legendRect.sizeDelta = new Vector2(560f, 330f); // build #414: room for the VISITED line
                legendRect.anchoredPosition = Vector2.zero;
                string[] legendLines = new string[]
                {
                    "Tap a system, then tap a home world to choose how to travel",
                    "Gold diamond — selected / mission system",
                    "Gold ring + diamond on a planet in space — that planet has the jumpgate",
                    "Gold halo — YOU ARE HERE",
                    "Green VISITED — planet / system already visited (dim = not yet)",
                    "\u25c6 MISSION — current mission destination (gold story, silver freelance)",
                    "Main page \u25c6 MISSION — region holding a mission destination",
                    "< PREV / NEXT > — switch category pages",
                    "Main page — tap a category to open its subpage",
                };
                for (int i = 0; i < legendLines.Length; i++)
                {
                    Text lineText = CreateGalaxyMapLabel(galaxyLegendPanel.transform, legendLines[i], 14);
                    RectTransform lineRect = lineText.rectTransform;
                    lineRect.anchorMin = new Vector2(0f, 1f);
                    lineRect.anchorMax = new Vector2(1f, 1f);
                    lineRect.pivot = new Vector2(0f, 1f);
                    lineRect.anchoredPosition = new Vector2(14f, -14f - i * 32f); // build #414: 9 lines
                    lineRect.sizeDelta = new Vector2(-28f, 30f);
                    lineText.alignment = TextAnchor.MiddleLeft;
                }
                galaxyLegendPanel.SetActive(false);
            });

            // 2026-12-04 (build 96, Jesse): drawn star map — one
            // tappable point per homeworld, instead of the row
            // list. 2026-12-08 (build #257 — Jesse: three systems,
            // two-tap flow): the top level shows one tappable
            // point per SYSTEM (2026-12-08, build #260: TEN
            // systems — Astere / Void / Sol / Tjeya / Lynx /
            // Jinetali / Bobolian / Hydra / Occular / Old Ones;
            // 2026-12-08, build #264: ELEVEN systems — Shima /
            // Kaamo joins them; 2026-12-08, build #266: TWELVE
            // systems — Aqua / Water joins them),
            // and tapping a system opens its home worlds inside
            // the same panel (GoF2-style). The map area below the title is
            // a starfield with the system-connection lines + the
            // points. The starfield is built once; the lines +
            // points are rebuilt on open (so YOU ARE HERE, the
            // yellow route line and the mission markers follow
            // the current world / trip / tracked mission).
            GameObject mapAreaObj = new GameObject("GalaxyMapStarMap",
                typeof(RectTransform));
            mapAreaObj.transform.SetParent(panelObj.transform, false);
            RectTransform mapAreaRect = mapAreaObj.GetComponent<RectTransform>();
            mapAreaRect.anchorMin = new Vector2(0f, 0f);
            mapAreaRect.anchorMax = new Vector2(1f, 1f);
            mapAreaRect.offsetMin = new Vector2(10f, 10f);
            mapAreaRect.offsetMax = new Vector2(-10f, -58f);

            GameObject starsObj = new GameObject("GalaxyMapStars",
                typeof(RectTransform));
            starsObj.transform.SetParent(mapAreaObj.transform, false);
            RectTransform starsRect = starsObj.GetComponent<RectTransform>();
            starsRect.anchorMin = Vector2.zero;
            starsRect.anchorMax = Vector2.one;
            starsRect.offsetMin = Vector2.zero;
            starsRect.offsetMax = Vector2.zero;
            BuildGalaxyMapStars(starsObj.transform,
                panelRect.sizeDelta.x - 20f, panelRect.sizeDelta.y - 68f);

            GameObject pointsObj = new GameObject("GalaxyMapPoints",
                typeof(RectTransform));
            pointsObj.transform.SetParent(mapAreaObj.transform, false);
            RectTransform pointsRect = pointsObj.GetComponent<RectTransform>();
            pointsRect.anchorMin = Vector2.zero;
            pointsRect.anchorMax = Vector2.one;
            pointsRect.offsetMin = Vector2.zero;
            pointsRect.offsetMax = Vector2.zero;

            galaxyMapContent = pointsObj.transform;

            // 2026-12-08 (build #295 — Jesse: Galaxy Map travel
            // modes): the travel-mode prompt. Built once, hidden
            // until a world point is tapped. Root is a full-screen
            // child of the picker, AFTER the panel, so it draws on
            // top of the map: a dim blocker (a tap outside the
            // panel is "No thanks") and a centred 520x340 panel
            // with the destination title and four buttons — the
            // three travel modes plus "No thanks". Each button is
            // a CreateGalaxyMapTextButton (the BACK / Key style:
            // dark, gold press), 440x56 at 18pt. Guarded on its
            // own (TryBuildChrome) so a prompt failure never
            // kills the map — a world tap with no prompt falls
            // back to the old single-tap trip (see
            // OnGalaxyWorldPointTapped).
            TryBuildChrome("GalaxyMap travel prompt", () =>
            {
                galaxyTravelPrompt = new GameObject("GalaxyTravelPrompt");
                galaxyTravelPrompt.transform.SetParent(galaxyMapPicker.transform, false);
                RectTransform promptRect = galaxyTravelPrompt.AddComponent<RectTransform>();
                promptRect.anchorMin = Vector2.zero;
                promptRect.anchorMax = Vector2.one;
                promptRect.offsetMin = Vector2.zero;
                promptRect.offsetMax = Vector2.zero;

                GameObject promptBlockerObj = new GameObject("GalaxyTravelPromptBlocker");
                promptBlockerObj.transform.SetParent(galaxyTravelPrompt.transform, false);
                Image promptBlockerImage = promptBlockerObj.AddComponent<Image>();
                promptBlockerImage.color = new Color(0f, 0f, 0f, 0.45f);
                RectTransform promptBlockerRect = promptBlockerObj.GetComponent<RectTransform>();
                promptBlockerRect.anchorMin = Vector2.zero;
                promptBlockerRect.anchorMax = Vector2.one;
                promptBlockerRect.offsetMin = Vector2.zero;
                promptBlockerRect.offsetMax = Vector2.zero;
                Button promptBlockerButton = promptBlockerObj.AddComponent<Button>();
                promptBlockerButton.onClick.AddListener(OnGalaxyTravelNoThanks);

                GameObject promptPanelObj = new GameObject("GalaxyTravelPromptPanel");
                promptPanelObj.transform.SetParent(galaxyTravelPrompt.transform, false);
                Image promptPanelImage = promptPanelObj.AddComponent<Image>();
                promptPanelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
                RectTransform promptPanelRect = promptPanelObj.GetComponent<RectTransform>();
                promptPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
                promptPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
                promptPanelRect.pivot = new Vector2(0.5f, 0.5f);
                promptPanelRect.sizeDelta = new Vector2(560f, 500f);
                promptPanelRect.anchoredPosition = Vector2.zero;

                galaxyTravelPromptTitle = CreateGalaxyMapLabel(promptPanelObj.transform, "Travel to…?", 22);
                RectTransform promptTitleRect = galaxyTravelPromptTitle.rectTransform;
                promptTitleRect.anchorMin = new Vector2(0f, 1f);
                promptTitleRect.anchorMax = new Vector2(1f, 1f);
                promptTitleRect.pivot = new Vector2(0.5f, 1f);
                promptTitleRect.anchoredPosition = new Vector2(0f, -12f);
                promptTitleRect.sizeDelta = new Vector2(0f, 36f);
                galaxyTravelPromptTitle.alignment = TextAnchor.MiddleCenter;

                // Build #417 (Jesse): sub-destination grid —
                // where on/above the tapped planet the trip
                // ends. Selected cell gold, others dark.
                Text subLabel = CreateGalaxyMapLabel(promptPanelObj.transform,
                    "Destination:", 16);
                RectTransform subLabelRect = subLabel.rectTransform;
                subLabelRect.anchorMin = new Vector2(0f, 1f);
                subLabelRect.anchorMax = new Vector2(1f, 1f);
                subLabelRect.pivot = new Vector2(0.5f, 1f);
                subLabelRect.anchoredPosition = new Vector2(0f, -50f);
                subLabelRect.sizeDelta = new Vector2(0f, 28f);
                subLabel.alignment = TextAnchor.MiddleCenter;
                string[] subNames =
                {
                    "Planet — Ground", "Planet — Sky",
                    "Space Area", "Space Station"
                };
                for (int i = 0; i < 4; i++)
                {
                    int capturedSub = i;
                    Button subButton = CreateGalaxyMapTextButton(
                        promptPanelObj.transform,
                        "GalaxySubDestination" + i, subNames[i], 17,
                        new Vector2(252f, 52f));
                    RectTransform subRect =
                        subButton.GetComponent<RectTransform>();
                    subRect.anchorMin = new Vector2(0.5f, 1f);
                    subRect.anchorMax = new Vector2(0.5f, 1f);
                    subRect.pivot = new Vector2(0.5f, 1f);
                    subRect.anchoredPosition = new Vector2(
                        i % 2 == 0 ? -130f : 130f,
                        i < 2 ? -84f : -144f);
                    subButton.onClick.AddListener(delegate
                    {
                        OnGalaxySubDestinationTapped(capturedSub);
                    });
                    galaxySubDestinationButtons[i] = subButton;
                }

                Button normalSpaceButton = CreateGalaxyMapTextButton(promptPanelObj.transform,
                    "GalaxyTravelNormalSpace", "Fly through normal space", 18, new Vector2(440f, 56f));
                RectTransform normalSpaceRect = normalSpaceButton.GetComponent<RectTransform>();
                normalSpaceRect.anchorMin = new Vector2(0.5f, 1f);
                normalSpaceRect.anchorMax = new Vector2(0.5f, 1f);
                normalSpaceRect.pivot = new Vector2(0.5f, 1f);
                normalSpaceRect.anchoredPosition = new Vector2(0f, -212f);
                normalSpaceButton.onClick.AddListener(OnGalaxyTravelNormalSpace);

                Button gatesButton = CreateGalaxyMapTextButton(promptPanelObj.transform,
                    "GalaxyTravelGates", "Use jump gates", 18, new Vector2(440f, 56f));
                RectTransform gatesRect = gatesButton.GetComponent<RectTransform>();
                gatesRect.anchorMin = new Vector2(0.5f, 1f);
                gatesRect.anchorMax = new Vector2(0.5f, 1f);
                gatesRect.pivot = new Vector2(0.5f, 1f);
                gatesRect.anchoredPosition = new Vector2(0f, -280f);
                gatesButton.onClick.AddListener(OnGalaxyTravelGates);

                Button khadorButton = CreateGalaxyMapTextButton(promptPanelObj.transform,
                    "GalaxyTravelKhador", "Use the Khador Drive", 18, new Vector2(440f, 56f));
                RectTransform khadorRect = khadorButton.GetComponent<RectTransform>();
                khadorRect.anchorMin = new Vector2(0.5f, 1f);
                khadorRect.anchorMax = new Vector2(0.5f, 1f);
                khadorRect.pivot = new Vector2(0.5f, 1f);
                khadorRect.anchoredPosition = new Vector2(0f, -348f);
                khadorButton.onClick.AddListener(OnGalaxyTravelKhador);
                galaxyTravelKhadorLabel =
                    khadorButton.GetComponentInChildren<Text>();

                Button noThanksButton = CreateGalaxyMapTextButton(promptPanelObj.transform,
                    "GalaxyTravelNoThanks", "No thanks", 18, new Vector2(440f, 56f));
                RectTransform noThanksRect = noThanksButton.GetComponent<RectTransform>();
                noThanksRect.anchorMin = new Vector2(0.5f, 1f);
                noThanksRect.anchorMax = new Vector2(0.5f, 1f);
                noThanksRect.pivot = new Vector2(0.5f, 1f);
                noThanksRect.anchoredPosition = new Vector2(0f, -416f);
                noThanksButton.onClick.AddListener(OnGalaxyTravelNoThanks);

                galaxyTravelPrompt.SetActive(false);
            });

            galaxyMapPicker.SetActive(false);
        }

        // MAP tap: toggle the galaxy map (same tap pattern as
        // DEST). No live player vehicle = a toast, no popup —
        // there is nothing to fly.
        private void OnMapTapped()
        {
            // 2026-12-04 (build 83): tap diagnostic — see
            // OnDestTapped.
            Debug.Log("[MobileControls] GALAXY MAP tapped");
            AudioManager.PlayClick();
            if (galaxyMapPicker != null && galaxyMapPicker.activeSelf)
            {
                CloseGalaxyMap();
                return;
            }
            OpenGalaxyMap();
        }

        // WORLD MAP tap: toggle the world map (same tap pattern
        // as the galaxy map). One modal at a time — opening it
        // closes the galaxy map, and the galaxy map closes it.
        // No vehicle check: the map still shows the towns with
        // the arrow hidden (Open handles a missing vehicle), and
        // the button only shows in gameplay anyway. A failed
        // build toasts "WORLD MAP unavailable" instead of doing
        // nothing — the build-24 lesson from the MAP button.
        private void OnWorldMapTapped()
        {
            // 2026-12-04 (build 83): tap diagnostic — see
            // OnDestTapped.
            Debug.Log("[MobileControls] WORLD MAP tapped");
            AudioManager.PlayClick();
            if (WorldMapUI.IsCreated && WorldMapUI.Instance.IsOpen)
            {
                WorldMapUI.Instance.Close();
                return;
            }
            CloseStep(CloseGalaxyMap, "CloseGalaxyMap");
            if (!WorldMapUI.Instance.Open())
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("WORLD MAP unavailable", 1.5f);
                }
            }
        }

        private bool OpenGalaxyMap()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            if (vehicle == null || vehicle.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("NO VEHICLE", 1.5f);
                }
                return false;
            }
            if (galaxyMapPicker == null || galaxyMapContent == null)
            {
                // 2026-12-02 (Jesse): self-heal — same on-demand
                // rebuild as the DEST picker (see OpenDestPicker).
                // MAP must never do nothing with no message.
                if (galaxyMapPicker != null)
                {
                    Destroy(galaxyMapPicker);
                    galaxyMapPicker = null;
                    galaxyMapContent = null;
                }
                try { BuildGalaxyMap(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] BuildGalaxyMap failed on demand: "
                        + e.GetType().Name + ": " + e.Message);
                    Debug.LogException(e);
                }
            }
            if (galaxyMapPicker == null || galaxyMapContent == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("GALAXY MAP unavailable", 1.5f);
                }
                return false;
            }
            // One modal at a time — opening the map closes the
            // pickers, the world map, the loadout panel and the
            // ring popup. (Build 24: guarded like
            // OpenDestPicker — a throw here used to kill the open
            // silently.)
            // 2026-12-04 (build 83): split the guard like
            // OpenDestPicker — each close on its own, and a failed
            // row rebuild still opens the map.
            CloseStep(CloseDestPicker, "CloseDestPicker");
            CloseStep(CloseKahdorPicker, "CloseKahdorPicker");
            CloseStep(CloseWorldMap, "CloseWorldMap");
            CloseStep(LoadoutPanel.HideIfOpen, "LoadoutPanel.HideIfOpen");
            CloseStep(SkyRingCourse.ClosePopup, "SkyRingCourse.ClosePopup");
            // 2026-12-08 (build #257): every open starts at the
            // top-level system view, with no selection and the
            // legend closed — a detail view never survives a
            // close + reopen.
            galaxySelectedSystem = -1;
            galaxyLastTappedSystem = -1;
            // Build #404 (Jesse): open on the MAIN page
            // linking every category subpage; the current
            // system's category is marked YOU ARE HERE.
            galaxyOnMainPage = true;
            galaxyMapPage = GalaxyMapPageForSystem(
                GalaxySystemIndexFor(GameManager.CurrentWorld));
            galaxySelectedWorld = -1;
            HideGalaxyLegend();
            HideGalaxyTravelPrompt();
            try
            {
                RebuildGalaxyMapPoints();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] RebuildGalaxyMapPoints failed: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("GALAXY MAP unavailable", 1.5f);
                }
            }
            // 2026-12-04 (build 85): touch-canvas child — raise
            // over the garage (see SetTouchCanvasAboveGarage).
            SetTouchCanvasAboveGarage(GarageUI.GarageOpen);
            galaxyMapPicker.SetActive(true);
            // 2026-12-04 (build 84): open-success line — the
            // next device test proves open-vs-fail in logcat.
            Debug.Log("[MobileControls] GALAXY MAP opened");
            return true;
        }

        /// <summary>Build #357 (Jesse): station-menu Map shows
        /// the GALAXY MAP. Same map as the HUD button, reparented
        /// to the garage canvas while open (the touch canvas is
        /// hidden for the whole garage visit, so a touch-canvas
        /// child could never show). Close (X / blocker / travel /
        /// garage close) returns it to the touch canvas and the
        /// station menu is underneath, unchanged.</summary>
        public bool OpenGalaxyMapFromStation()
        {
            if (galaxyMapPicker != null && galaxyMapPicker.activeSelf)
            {
                return true;
            }
            if (!OpenGalaxyMap())
            {
                return false;
            }
            if (GarageUI.GarageOpen && GarageUI.Instance != null
                && GarageUI.Instance.GarageCanvasTransform != null
                && galaxyMapPicker != null)
            {
                galaxyMapPicker.transform.SetParent(
                    GarageUI.Instance.GarageCanvasTransform, false);
                galaxyMapPicker.transform.SetAsLastSibling();
                galaxyMapParentedToGarage = true;
                // The touch canvas stays hidden at its normal
                // order — no flight HUD over the hangar.
                SetTouchCanvasAboveGarage(false);
            }
            return true;
        }

        public bool IsGalaxyMapOpen
        {
            get { return galaxyMapPicker != null && galaxyMapPicker.activeSelf; }
        }

        /// <summary>Build #526 (Jesse): mission-board MAP
        /// button — show the Explore Galaxy map at the
        /// mission's location (its system's planet screen,
        /// mission world highlighted) with the normal travel
        /// prompt up: fly through normal space / use jump
        /// gates / use the Khador Drive, same channels as
        /// tapping the planet. "No thanks" leaves the map
        /// open at the location. Works from the hangar
        /// mission tab (garage-canvas reparent, leave-first
        /// travel) and in flight.</summary>
        public bool OpenGalaxyMapAtMission(WorldId world)
        {
            if (!OpenGalaxyMapFromStation())
            {
                return false;
            }
            int system = GalaxySystemIndexFor(world);
            if (system >= 0)
            {
                galaxyOnMainPage = false;
                galaxyMapPage = GalaxyMapPageForSystem(system);
                galaxySelectedSystem = system;
                galaxyLastTappedSystem = system;
                galaxySelectedWorld = (int)world;
            }
            try
            {
                RebuildGalaxyMapPoints();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] mission map rebuild failed: "
                    + e.GetType().Name + ": " + e.Message);
            }
            ShowGalaxyTravelPrompt(world);
            return true;
        }

        public void CloseGalaxyMapFromStation()
        {
            CloseGalaxyMap();
        }

        private void CloseGalaxyMap()
        {
            // 2026-12-08 (build #295): a closing map takes its
            // travel prompt with it — the prompt is a child of
            // the picker, but hiding it here keeps the state
            // explicit for every close path (garage / pause /
            // photo mode close the map directly).
            HideGalaxyTravelPrompt();
            HideKhadorConfirm();
            HideRouteConfirm();
            if (galaxyMapPicker != null)
            {
                galaxyMapPicker.SetActive(false);
                // Build #357: back to the touch canvas (see
                // OpenGalaxyMapFromStation).
                if (galaxyMapParentedToGarage && canvasObj != null)
                {
                    galaxyMapPicker.transform.SetParent(canvasObj.transform, false);
                }
            }
            galaxyMapParentedToGarage = false;
            // 2026-12-04 (build 85): restore the touch canvas
            // (see SetTouchCanvasAboveGarage).
            SetTouchCanvasAboveGarage(false);
            // One modal at a time — every CloseGalaxyMap call
            // site (garage/pause/photo mode, the pickers, the
            // ring course) closes the world map too, so the two
            // maps can never sit open together or over a menu.
            CloseWorldMap();
        }

        private void CloseWorldMap()
        {
            if (WorldMapUI.IsCreated)
            {
                WorldMapUI.Instance.Close();
            }
        }

        private void RebuildGalaxyMapPoints()
        {
            for (int i = galaxyMapContent.childCount - 1; i >= 0; i--)
            {
                Destroy(galaxyMapContent.GetChild(i).gameObject);
            }
            WorldId current = GameManager.CurrentWorld;
            if (galaxySelectedSystem < 0 && galaxyOnMainPage)
            {
                RebuildGalaxyMainView(current);
            }
            else if (galaxySelectedSystem < 0)
            {
                RebuildGalaxySystemView(current);
            }
            else
            {
                OpenSystemDetail(galaxySelectedSystem, current);
            }
            UpdateGalaxyMapChrome();
        }

        // Build #404 (Jesse, 2026-12-18): MAIN Galaxy Map
        // page — one big tappable link per category subpage
        // (Home, GoF1 quadrants, GoF2 factions + Alien
        // Homeworlds, GoF3 Neox, Alliances, DEEP, Dune, and
        // any future category the
        // page builder adds — the links come straight from
        // GalaxyMapPages, so new categories appear here
        // automatically). Each link reads the category
        // title + system count; the category holding the
        // current system is marked YOU ARE HERE and tinted
        // gold. Tap a link to open that subpage; BACK on a
        // subpage returns here.
        private static readonly System.Collections.Generic.Dictionary<string, Sprite>
            s_galaxyRegionSprites =
                new System.Collections.Generic.Dictionary<string, Sprite>();


        // Build #526 (Jesse): full-panel Explore Galaxy
        // backgrounds, procedural + cached like the region
        // images (no downloaded art, no new credit owed).
        // Space = deep starfield with faint nebula wisps
        // (main + subcategory screens). Galaxy = a bright
        // inclined spiral galaxy (planet screen).
        private static Sprite s_galaxySpaceBackgroundSprite;
        private static Sprite s_galaxyGalaxyBackgroundSprite;

        private static Image CreateGalaxyBackground(
            Transform parent, string name, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            image.preserveAspect = false;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        private static Sprite GalaxySpaceBackgroundSprite()
        {
            if (s_galaxySpaceBackgroundSprite != null)
            {
                return s_galaxySpaceBackgroundSprite;
            }
            const int w = 512;
            const int h = 334;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "GalaxySpaceBackground";
            System.Random rng = new System.Random(5261);
            // Faint nebula wisps: a few soft colour blobs.
            float[] bx = new float[7];
            float[] by = new float[7];
            float[] br = new float[7];
            Color[] bc = new Color[]
            {
                new Color(0.10f, 0.22f, 0.55f),
                new Color(0.05f, 0.35f, 0.45f),
                new Color(0.30f, 0.12f, 0.50f),
                new Color(0.08f, 0.18f, 0.50f),
                new Color(0.40f, 0.16f, 0.35f),
                new Color(0.05f, 0.30f, 0.38f),
                new Color(0.16f, 0.14f, 0.48f),
            };
            for (int i = 0; i < bx.Length; i++)
            {
                bx[i] = (float)rng.NextDouble();
                by[i] = (float)rng.NextDouble();
                br[i] = 0.16f + (float)rng.NextDouble() * 0.26f;
            }
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float v = (float)y / h;
                    Color col = Color.Lerp(
                        new Color(0.008f, 0.012f, 0.035f),
                        new Color(0.020f, 0.030f, 0.075f), v);
                    for (int i = 0; i < bx.Length; i++)
                    {
                        float dx = (u - bx[i]) * 1.53f;
                        float dy = v - by[i];
                        float d2 = (dx * dx + dy * dy)
                            / (br[i] * br[i]);
                        col += bc[i] * (Mathf.Exp(-d2 * 2.2f) * 0.35f);
                    }
                    col.a = 1f;
                    px[y * w + x] = col;
                }
            }
            for (int i = 0; i < 900; i++)
            {
                int x = rng.Next(w);
                int y = rng.Next(h);
                float b = 0.25f + (float)rng.NextDouble() * 0.75f;
                Color star = rng.NextDouble() < 0.18
                    ? new Color(b, b * 0.88f, b * 0.70f, 1f)
                    : rng.NextDouble() < 0.30
                        ? new Color(b * 0.75f, b * 0.85f, b, 1f)
                        : new Color(b, b, b, 1f);
                px[y * w + x] = star;
                if (b > 0.92f && x + 1 < w && x > 0
                    && y + 1 < h && y > 0)
                {
                    Color glow = star * 0.45f;
                    glow.a = 1f;
                    px[y * w + x + 1] = glow;
                    px[y * w + x - 1] = glow;
                    px[(y + 1) * w + x] = glow;
                    px[(y - 1) * w + x] = glow;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            s_galaxySpaceBackgroundSprite = Sprite.Create(tex,
                new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f));
            return s_galaxySpaceBackgroundSprite;
        }

        private static Sprite GalaxyBackgroundSprite()
        {
            if (s_galaxyGalaxyBackgroundSprite != null)
            {
                return s_galaxyGalaxyBackgroundSprite;
            }
            const int w = 512;
            const int h = 334;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "GalaxyGalaxyBackground";
            System.Random rng = new System.Random(5262);
            float cx = w * 0.50f;
            float cy = h * 0.52f;
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Inclined disk: squash Y, tilt the disk.
                    float dx = (x - cx) / (w * 0.46f);
                    float dy = (y - cy) / (h * 0.46f);
                    float tx = dx * 0.94f - dy * 0.34f;
                    float ty = (dx * 0.34f + dy * 0.94f) * 1.55f;
                    float r = Mathf.Sqrt(tx * tx + ty * ty);
                    float theta = Mathf.Atan2(ty, tx);
                    // Two logarithmic spiral arms.
                    float armPhase = 2f * theta
                        - 5.2f * Mathf.Log(r + 0.055f);
                    float arms = Mathf.Pow(
                        0.5f + 0.5f * Mathf.Cos(armPhase), 2.6f);
                    float disk = Mathf.Exp(-r * 2.35f);
                    float core = Mathf.Exp(-r * r * 16f);
                    float bulge = Mathf.Exp(-r * r * 3.2f);
                    Color col = new Color(0.006f, 0.010f, 0.030f);
                    // Blue-white arms, warm core.
                    col += new Color(0.45f, 0.60f, 1.00f)
                        * (disk * arms * 1.05f);
                    col += new Color(0.85f, 0.78f, 0.95f)
                        * (disk * 0.16f);
                    col += new Color(1.00f, 0.82f, 0.55f)
                        * (bulge * 0.55f + core * 1.15f);
                    // Dust lane on the arms' inner edge.
                    float dust = Mathf.Pow(
                        0.5f + 0.5f * Mathf.Cos(armPhase + 0.85f),
                        6f) * disk;
                    col *= 1f - dust * 0.45f;
                    col.a = 1f;
                    px[y * w + x] = col;
                }
            }
            for (int i = 0; i < 1100; i++)
            {
                int x = rng.Next(w);
                int y = rng.Next(h);
                float b = 0.25f + (float)rng.NextDouble() * 0.75f;
                Color star = rng.NextDouble() < 0.22
                    ? new Color(b, b * 0.88f, b * 0.70f, 1f)
                    : new Color(b * 0.85f, b * 0.90f, b, 1f);
                Color old = px[y * w + x];
                px[y * w + x] = new Color(
                    Mathf.Min(1f, old.r + star.r),
                    Mathf.Min(1f, old.g + star.g),
                    Mathf.Min(1f, old.b + star.b), 1f);
                if (b > 0.94f && x + 1 < w && x > 0
                    && y + 1 < h && y > 0)
                {
                    Color glow = star * 0.40f;
                    glow.a = 1f;
                    px[y * w + x + 1] = glow;
                    px[y * w + x - 1] = glow;
                    px[(y + 1) * w + x] = glow;
                    px[(y - 1) * w + x] = glow;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            s_galaxyGalaxyBackgroundSprite = Sprite.Create(tex,
                new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f));
            return s_galaxyGalaxyBackgroundSprite;
        }

        // Build #516: procedural galaxy image per region
        // (current category), tinted by its first system's
        // accent; deterministic per title, cached. No
        // downloaded art, so no new credit is owed.
        private static Sprite GalaxyRegionSprite(GalaxyMapPage region)
        {
            Sprite cached;
            if (s_galaxyRegionSprites.TryGetValue(region.Title, out cached))
            {
                return cached;
            }
            Color accent = region.Systems.Length > 0
                ? GalaxySystems[region.Systems[0]].AccentColor
                : new Color(0.4f, 0.6f, 1f, 1f);
            if (region.Title == "The Black Hole")
            {
                accent = new Color(1f, 0.62f, 0.18f, 1f);
            }
            Color factionAccent;
            if (GalaxyFactionColor(region.Title, out factionAccent))
            {
                accent = factionAccent;
            }
            const int w = 256;
            const int h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "GalaxyRegion_" + region.Title;
            int seed = 17;
            foreach (char c in region.Title) seed = seed * 31 + c;
            System.Random rng = new System.Random(seed);
            float cx = w * (0.32f + (float)rng.NextDouble() * 0.36f);
            float cy = h * (0.38f + (float)rng.NextDouble() * 0.24f);
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / (w * 0.42f);
                    float dy = (y - cy) / (h * 0.62f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float nebula = Mathf.Exp(-r * r * 2.6f);
                    float band = Mathf.Exp(-Mathf.Abs(dy - dx * 0.35f) * 3.2f)
                        * Mathf.Exp(-r * 1.4f);
                    Color col = new Color(0.015f, 0.02f, 0.05f, 1f);
                    col += accent * (nebula * 0.55f + band * 0.35f);
                    col += new Color(1f, 0.92f, 0.75f, 0f)
                        * Mathf.Exp(-r * r * 14f) * 0.9f;
                    if (region.Title == "The Black Hole")
                    {
                        // Dark core inside the bright disk ring.
                        float ring = Mathf.Exp(
                            -Mathf.Pow(r - 0.34f, 2f) * 55f);
                        col += new Color(1f, 0.72f, 0.3f, 0f) * ring;
                        if (r < 0.24f) col = Color.black;
                    }
                    col.a = 0.96f;
                    px[y * w + x] = col;
                }
            }
            for (int i = 0; i < 260; i++)
            {
                int x = rng.Next(w);
                int y = rng.Next(h);
                float b = 0.35f + (float)rng.NextDouble() * 0.65f;
                px[y * w + x] = new Color(b, b, b, 1f);
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex,
                new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f));
            s_galaxyRegionSprites[region.Title] = sprite;
            return sprite;
        }

        private void RebuildGalaxyMainView(WorldId current)
        {
            int currentSystem = GalaxySystemIndexFor(current);
            int currentPage = GalaxyMapPageForSystem(
                currentSystem);
            int count = GalaxyMapPages.Length;
            int dunePage = GalaxyMainDunePage();
            for (int p = 0; p < count; p++)
            {
                try
                {
                    int page = p;
                    GalaxyMapPage category = GalaxyMapPages[p];
                    // Build #408: a system listed on two
                    // pages (Shima) marks both YOU ARE HERE.
                    bool here = p == currentPage
                        || System.Array.IndexOf(
                            category.Systems, currentSystem) >= 0;
                    // Jesse 2026-12-25: a region holding a
                    // current mission destination is marked
                    // on the main page too.
                    bool missionHere = false;
                    foreach (KeyValuePair<WorldId, bool> pair
                        in GalaxyMissionDestinationWorlds())
                    {
                        if (System.Array.IndexOf(category.Systems,
                                GalaxySystemIndexFor(pair.Key)) >= 0)
                        {
                            missionHere = true;
                            break;
                        }
                    }
                    // Build #414: visited-system count per
                    // category, on the link's second line.
                    int visitedSystems = 0;
                    foreach (int sys in category.Systems)
                    {
                        if (GalaxySystemVisited(sys))
                        {
                            visitedSystems++;
                        }
                    }
                    string label = (here
                            ? "\u2605 YOU ARE HERE \u2605\n" : "")
                        + category.Title
                        + (missionHere ? "  \u25c6 MISSION" : "")
                        + "\n"
                        + category.Systems.Length
                        + (category.Systems.Length == 1
                            ? " system" : " systems")
                        + "  •  " + visitedSystems + " visited";
                    Button link = CreateGalaxyMapTextButton(
                        galaxyMapContent,
                        "GalaxyMainLink" + p, label,
                        count > 18 ? 13 : 17,
                        GalaxyMainLinkSize(count, dunePage >= 0));
                    RectTransform linkRect =
                        link.GetComponent<RectTransform>();
                    linkRect.anchorMin = new Vector2(0.5f, 0.5f);
                    linkRect.anchorMax = new Vector2(0.5f, 0.5f);
                    linkRect.pivot = new Vector2(0.5f, 0.5f);
                    linkRect.anchoredPosition =
                        GalaxyMainLinkPosition(p, count, dunePage);
                    // Build #516 (Jesse): Explore Galaxy —
                    // regions are the current categories, each
                    // link is a galaxy image for that region;
                    // tapping the image opens the region.
                    Image regionImage = link.GetComponent<Image>();
                    regionImage.sprite = GalaxyRegionSprite(category);
                    // Jesse 2026-12-26: region galaxy images
                    // brightened past white (HDR tint), so
                    // every tile image pops off the panel.
                    regionImage.color = here
                        ? new Color(1.35f, 1.18f, 0.70f, 1f)
                        : new Color(1.35f, 1.35f, 1.35f, 1f);
                    ColorBlock linkColors = link.colors;
                    linkColors.normalColor = regionImage.color;
                    linkColors.highlightedColor =
                        new Color(1.55f, 1.55f, 1.55f, 1f);
                    linkColors.pressedColor =
                        new Color(0.85f, 0.55f, 0.10f, 1f);
                    link.colors = linkColors;
                    if (here)
                    {
                        Outline linkOutline =
                            link.gameObject
                                .AddComponent<Outline>();
                        linkOutline.effectColor =
                            new Color(0.95f, 0.75f, 0.20f, 1f);
                        linkOutline.effectDistance =
                            new Vector2(3f, -3f);
                        Text linkText =
                            link.GetComponentInChildren<Text>();
                        if (linkText != null)
                        {
                            linkText.fontStyle = FontStyle.Bold;
                            linkText.color =
                                new Color(1f, 0.90f, 0.35f, 1f);
                        }
                    }
                    else if (missionHere)
                    {
                        // Mission region (not the current one):
                        // cyan outline + bold cyan caption, so
                        // it cannot be confused with the gold
                        // YOU ARE HERE tile.
                        Outline missionOutline =
                            link.gameObject
                                .AddComponent<Outline>();
                        missionOutline.effectColor =
                            new Color(0.20f, 0.90f, 1f, 1f);
                        missionOutline.effectDistance =
                            new Vector2(3f, -3f);
                        Text missionText =
                            link.GetComponentInChildren<Text>();
                        if (missionText != null)
                        {
                            missionText.fontStyle = FontStyle.Bold;
                            missionText.color =
                                new Color(0.65f, 1f, 1f, 1f);
                        }
                    }
                    else
                    {
                        Text tileText =
                            link.GetComponentInChildren<Text>();
                        if (tileText != null)
                        {
                            tileText.fontStyle = FontStyle.Bold;
                            tileText.color = Color.white;
                        }
                    }
                    link.onClick.AddListener(delegate
                    {
                        OnGalaxyCategoryLinkTapped(page);
                    });
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] GALAXY MAP main link skipped: "
                        + e.GetType().Name + ": " + e.Message);
                }
            }
        }

        // Main-page link layout: two columns up to 12
        // categories, three narrower columns beyond that so
        // future categories still fit without covering each
        // other or the chrome. Build #406 (Jesse,
        // 2026-12-18): "Put Dune back in the center at the
        // bottom of the galaxy map" — the Dune System link
        // is reserved its own bottom row, horizontally
        // centred, whatever the category count (before, it
        // was centred only when the last grid row happened
        // to hold it alone). Every other category keeps its
        // series order in the grid above; page order and
        // PREV/NEXT are untouched.
        private static int GalaxyMainDunePage()
        {
            for (int p = 0; p < GalaxyMapPages.Length; p++)
            {
                if (GalaxyMapPages[p].Title == "Dune System")
                    return p;
            }
            return -1;
        }

        private static int GalaxyMainLinkColumns(int count)
        {
            return count <= 12 ? 2 : 3;
        }

        private static int GalaxyMainLinkRows(
            int count, bool hasDune)
        {
            int cols = GalaxyMainLinkColumns(count);
            int gridCount = hasDune ? count - 1 : count;
            int gridRows = (gridCount + cols - 1) / cols;
            return hasDune ? gridRows + 1 : gridRows;
        }

        private static Vector2 GalaxyMainLinkSize(
            int count, bool hasDune)
        {
            int cols = GalaxyMainLinkColumns(count);
            int rows = GalaxyMainLinkRows(count, hasDune);
            float width = cols == 2 ? 400f : 270f;
            float height = Mathf.Min(60f, 432f / rows - 12f);
            return new Vector2(width, height);
        }

        private static Vector2 GalaxyMainLinkPosition(
            int slot, int count, int dunePage)
        {
            int cols = GalaxyMainLinkColumns(count);
            int rows = GalaxyMainLinkRows(count, dunePage >= 0);
            float pitchX = cols == 2 ? 430f : 290f;
            float pitchY = GalaxyMainLinkSize(
                count, dunePage >= 0).y + 12f;
            float y;
            if (slot == dunePage)
            {
                // Dune: centre of the bottom row.
                y = ((rows - 1) * 0.5f - (rows - 1)) * pitchY;
                return new Vector2(0f, y);
            }
            int displaySlot = slot
                - (dunePage >= 0 && slot > dunePage ? 1 : 0);
            int gridCount = dunePage >= 0 ? count - 1 : count;
            int row = displaySlot / cols;
            int col = displaySlot % cols;
            int colsInRow = System.Math.Min(cols,
                gridCount - row * cols);
            float x = (col - (colsInRow - 1) * 0.5f) * pitchX;
            y = ((rows - 1) * 0.5f - row) * pitchY;
            return new Vector2(x, y);
        }

        // Main-page category link: open that subpage.
        private void OnGalaxyCategoryLinkTapped(int page)
        {
            AudioManager.PlayClick();
            galaxyMapPage = Mathf.Clamp(page, 0,
                GalaxyMapPages.Length - 1);
            galaxyOnMainPage = false;
            galaxySelectedSystem = -1;
            HideGalaxyTravelPrompt();
            RebuildGalaxyMapPoints();
        }

        // Top level (build #257): the three system points +
        // the three system-connection lines (the jumpgate
        // network, GoF2-style). 2026-12-08 (build #260): TEN
        // system points + NINE system-connection lines — the
        // ADJACENCY CHAIN only (design §2.2, in offset order:
        // Astere—Void—Sol—Jinetali—Tjeya—Bobolian—Hydra—Lynx—
        // Occular—Old Ones), as thin white/grey lines, plus the
        // bright YELLOW route line to the selected system. The
        // GalaxySystems table is in MAP row order (top row,
        // then middle row, then bottom row), which IS the offset
        // order now, so the chain indices ARE sequential:
        // Astere 0, Void 1, Sol 2, Jinetali 3, Tjeya 4,
        // Bobolian 5, Hydra 6, Lynx 7, Occular 8, Old Ones 9,
        // Shima 10, Aqua 11, Vossk System 12, Nivelian System 13,
        // Midorian System 14. Each point / line is guarded on its own
        // (see RebuildDestPickerRows) — one bad point skips
        // that point instead of emptying the map.
        // 2026-12-08 (build #264): ELEVEN system points + TEN
        // system-connection lines — the chain gains Old
        // Ones—Shima.
        // 2026-12-08 (build #266): TWELVE system points +
        // ELEVEN system-connection lines — the chain gains
        // Shima—Aqua.
        // 2026-12-09 (build #307): FIFTEEN system points +
        // FOURTEEN system-connection lines — the chain gains
        // Aqua—Vossk System—Nivelian System—Midorian System.
        private void RebuildGalaxySystemView(WorldId current)
        {
            int currentSystem = GalaxySystemIndexFor(current);
            // The yellow route line (GoF2's bright yellow route
            // line): the line from the current system to the
            // system the player last tapped, the system holding
            // the armed galaxy trip's destination, or the system
            // holding the tracked mission — the rest draw the
            // existing faint gold. Several yellow lines can show
            // at once (one per route); each is a route.
            bool[] routeTarget = new bool[GalaxySystems.Length];
            if (galaxyLastTappedSystem >= 0)
            {
                routeTarget[galaxyLastTappedSystem] = true;
            }
            WorldId? tripTarget = TargetLockSystem.ActiveGalaxyTripTarget;
            if (tripTarget.HasValue)
            {
                int tripSystem = GalaxySystemIndexFor(tripTarget.Value);
                if (tripSystem >= 0)
                {
                    routeTarget[tripSystem] = true;
                }
            }
            int trackedMissionSystem;
            WorldId trackedMissionWorld;
            bool trackedMissionIsStory;
            if (TryTrackedMissionSystem(out trackedMissionSystem, out trackedMissionWorld, out trackedMissionIsStory))
            {
                routeTarget[trackedMissionSystem] = true;
            }
            // 2026-12-08 (build #260): the adjacency chain —
            // 9 lines in offset order (see the comment on
            // RebuildGalaxySystemView for the index mapping).
            // The fully-connected graph has 45 system pairs —
            // drawing all of them is visual noise, so only the
            // chain draws (the gate graph itself stays fully
            // connected; every world still gates to every other
            // world).
            // 2026-12-08 (build #264): the adjacency chain —
            // 10 lines in offset order (Astere—Void—Sol—
            // Jinetali—Tjeya—Bobolian—Hydra—Lynx—Occular—Old
            // Ones—Shima). The table is in offset order now, so
            // the chain is sequential indices 0—1—…—10. The
            // fully-connected graph has 55 system pairs.
            // 2026-12-08 (build #266): the adjacency chain —
            // 11 lines in offset order (Astere—Void—Sol—
            // Jinetali—Tjeya—Bobolian—Hydra—Lynx—Occular—Old
            // Ones—Shima—Aqua). The chain is sequential indices
            // 0—1—…—11. The fully-connected graph has 66 system
            // pairs.
            // 2026-12-09 (build #307): the adjacency chain —
            // 14 lines in offset order (Astere—Void—Sol—
            // Jinetali—Tjeya—Bobolian—Hydra—Lynx—Occular—Old
            // Ones—Shima—Aqua—Vossk System—Nivelian System—
            // Midorian System). The chain is sequential indices
            // 0—1—…—14. The fully-connected graph has 105 system
            // pairs (15x14/2).
            // Build #403: category pages — only this page's
            // systems draw, at page positions; connection
            // lines join neighbours ON THIS PAGE only (a route
            // to another page is omitted cleanly, the yellow
            // line returns when both systems share a page).
            galaxyMapPage = Mathf.Clamp(galaxyMapPage, 0,
                GalaxyMapPages.Length - 1);
            int[] pageSystems = GalaxyMapPages[galaxyMapPage].Systems;
            for (int slot = 0; slot + 1 < pageSystems.Length; slot++)
            {
                int a = pageSystems[slot];
                int b = pageSystems[slot + 1];
                try
                {
                    // Build #404 (Jesse): no yellow route line;
                    // faint connection lines + gold diamond stay.
                    AddGalaxySystemLine(
                        GalaxyPagePosition(slot, pageSystems.Length),
                        GalaxyPagePosition(slot + 1, pageSystems.Length),
                        false);
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] GALAXY MAP line skipped: "
                        + e.GetType().Name + ": " + e.Message);
                }
            }
            for (int slot = 0; slot < pageSystems.Length; slot++)
            {
                try
                {
                    AddGalaxySystemPoint(pageSystems[slot], current,
                        currentSystem,
                        GalaxyPagePosition(slot, pageSystems.Length));
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[MobileControls] GALAXY MAP system point skipped: "
                        + e.GetType().Name + ": " + e.Message);
                }
            }
        }

        // Second tap (build #257): a system's worlds inside the
        // same panel (GoF2-style — a central sun disc, the member
        // worlds as planet points on orbit rings around it, each
        // in its world colour with its name label). Astere shows
        // 5 worlds, Void 1 (Void Home Planet), Sol 1 (Martian
        // Home). 2026-12-08 (build #260): the seven new systems
        // show 1 world each the same way (their single home
        // world on the r 180 orbit ring around the sun — the
        // generic single-world branch below, no new code).
        // 2026-12-08 (build #264): Shima shows the Kaamo World
        // alone the same way (generic branch — checked, no
        // change needed for the 11th system).
        // 2026-12-08 (build #266): Aqua shows the Water World
        // alone the same way (generic branch — checked, no
        // change needed for the 12th system).
        // The info panel reads the system name + member
        // count here; the chrome (BACK / X / Back / Key) is
        // toggled by UpdateGalaxyMapChrome.
        private void OpenSystemDetail(int systemIndex, WorldId current)
        {
            GalaxySystemInfo system = GalaxySystems[systemIndex];
            if (galaxyInfoNameText != null)
            {
                galaxyInfoNameText.text = system.Name;
                Color detailFactionColor;
                galaxyInfoNameText.color =
                    GalaxySystemFactionColor(system, out detailFactionColor)
                        ? detailFactionColor : system.AccentColor;
            }
            if (galaxyInfoCountText != null)
            {
                // Build #414: how much of this system has been
                // visited, beside the planet count.
                galaxyInfoCountText.text = system.MemberLabel
                    + "  •  " + GalaxySystemVisitedWorlds(systemIndex)
                    + "/" + system.Worlds.Length + " visited";
            }
            Vector2 sunPos = systemIndex == 1 ? // Astere (v370 reorder)
                 new Vector2(0f, 10f) : Vector2.zero;
            // build #390 (Dune system): the 6x4 planet grid
            // fills the panel — no central sun or orbit ring.
            bool duneDetail = system.Name == "Dune System"; // build #402: Dune is system 48 of 49
            try
            {
                if (!duneDetail)
                {
                    AddGalaxySun(sunPos);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] GALAXY MAP sun skipped: "
                    + e.GetType().Name + ": " + e.Message);
            }
            try
            {
                if (duneDetail)
                {
                    // No orbit ring behind the Dune grid.
                }
                else if (systemIndex == 1) // Astere (v370 reorder)
                {
                    AddGalaxyOrbitRing(sunPos, 145f);
                    AddGalaxyOrbitRing(sunPos, 260f);
                }
                else
                {
                    AddGalaxyOrbitRing(sunPos, 180f);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] GALAXY MAP orbit ring skipped: "
                    + e.GetType().Name + ": " + e.Message);
            }
            if (systemIndex == 0) // Sol (v370 reorder: index 0)
            {
                // 2026-12-12 (build #375 — Jesse): Sol System
                // detail lists all nine planets in solar
                // order, two rows around the sun: Mercury,
                // Venus, Earth [Terran Home World], Mars
                // [Martian Home], Jupiter on top; Saturn,
                // Uranus, Neptune, Pluto below. Tap targets
                // 150 wide at 180 spacing (30 px gaps, same
                // as the system view); labels 170 wide span
                // to +/-445, inside the +/-450 map edge.
                Vector2[] solPositions = new Vector2[]
                {
                    new Vector2(-360f, 120f), new Vector2(-180f, 120f),
                    new Vector2(0f, 120f), new Vector2(180f, 120f),
                    new Vector2(360f, 120f), new Vector2(-270f, -120f),
                    new Vector2(-90f, -120f), new Vector2(90f, -120f),
                    new Vector2(270f, -120f),
                };
                for (int i = 0; i < GalaxyTravel.SolPlanets.Length; i++)
                {
                    try
                    {
                        AddGalaxySolPlanetPoint(i, solPositions[i], current);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[MobileControls] GALAXY MAP Sol planet point skipped: "
                            + e.GetType().Name + ": " + e.Message);
                    }
                }
            }
            else
            {
                for (int i = 0; i < system.Worlds.Length; i++)
                {
                    try
                    {
                        AddGalaxyWorldPoint(system.Worlds[i], GalaxyWorldDetailPosition(systemIndex, i), current, duneDetail);
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[MobileControls] GALAXY MAP world point skipped: "
                            + e.GetType().Name + ": " + e.Message);
                    }
                }
            }
        }

        // The detail-view chrome: system view shows the X
        // top-left; the detail view shows BACK top-left (where
        // the X sits), a second X top-right, the info panel and
        // Back bottom-left. Key shows in both views. The legend
        // never survives a rebuild — Key re-opens it. Every
        // toggle is null-guarded: a failed chrome build (see
        // BuildGalaxyMap) leaves the field null, and the map
        // must still open without it.

        // Jesse 2026-12-25: always show on the Galaxy Map
        // what region the user is in — every screen (main
        // regions page, category subpage and system/planet
        // detail), not just the YOU ARE HERE link/halo.
        // Region = the GalaxyMapPages category holding the
        // current world's system; a system with its own
        // named region page reports that page instead of
        // a shared category it also sits in.
        private static string GalaxyCurrentRegionLabel()
        {
            int systemIndex = GalaxySystemIndexFor(
                GameManager.CurrentWorld);
            if (systemIndex < 0
                || systemIndex >= GalaxySystems.Length)
            {
                return "\u2605 YOU ARE HERE: Unknown region \u2605";
            }
            int page = GalaxyMapPageForSystem(systemIndex);
            for (int p = 0; p < GalaxyMapPages.Length; p++)
            {
                if (GalaxyMapPages[p].Title
                    == GalaxySystems[systemIndex].Name)
                {
                    page = p;
                    break;
                }
            }
            // 2026-12-25 (Jesse): Explore Galaxy must
            // show where you are — region, system AND
            // planet, starred, on every map screen.
            return "\u2605 YOU ARE HERE: "
                + GalaxyMapPages[page].Title
                + "  •  "
                + GalaxySystems[systemIndex].Name
                + "  •  "
                + GalaxyMapWorldName(GameManager.CurrentWorld)
                + " \u2605";
        }

        private void UpdateGalaxyMapChrome()
        {
            bool detail = galaxySelectedSystem >= 0;
            // Build #404: three levels — main page (X
            // top-left), category subpage (BACK top-left to
            // the main page, X top-right), system detail
            // (BACK top + bottom, X top-right).
            bool main = !detail && galaxyOnMainPage;
            if (galaxyCloseButton != null)
            {
                galaxyCloseButton.gameObject.SetActive(main);
            }
            if (galaxyBackTopButton != null)
            {
                galaxyBackTopButton.gameObject.SetActive(!main);
            }
            if (galaxyDetailCloseButton != null)
            {
                galaxyDetailCloseButton.gameObject.SetActive(!main);
            }
            if (galaxyInfoPanel != null)
            {
                galaxyInfoPanel.SetActive(detail);
            }
            if (galaxyBackBottomButton != null)
            {
                galaxyBackBottomButton.gameObject.SetActive(detail);
            }
            // Build #403: page controls only on the system
            // view; indicator reads category + Page x / y.
            // Build #404: hidden on the main page (the
            // links replace them); PREV / NEXT still page
            // categories on a subpage.
            galaxyMapPage = Mathf.Clamp(galaxyMapPage, 0,
                GalaxyMapPages.Length - 1);
            if (galaxyPrevPageButton != null)
            {
                galaxyPrevPageButton.gameObject.SetActive(
                    !detail && !main);
                galaxyPrevPageButton.interactable = galaxyMapPage > 0;
            }
            if (galaxyNextPageButton != null)
            {
                galaxyNextPageButton.gameObject.SetActive(
                    !detail && !main);
                galaxyNextPageButton.interactable =
                    galaxyMapPage < GalaxyMapPages.Length - 1;
            }
            if (galaxyPageIndicatorText != null)
            {
                galaxyPageIndicatorText.gameObject.SetActive(true);
                galaxyPageIndicatorText.text = detail
                    ? "Viewing: "
                        + GalaxySystems[galaxySelectedSystem].Name
                    : main
                    ? "Explore Galaxy  •  "
                        + GalaxyMapPages.Length + " regions"
                    : GalaxyMapPages[galaxyMapPage].Title
                        + "  •  Page " + (galaxyMapPage + 1)
                        + " / " + GalaxyMapPages.Length;
            }
            if (galaxyPageTitleText != null)
            {
                // Jesse 2026-12-25: current-region banner on
                // EVERY Galaxy Map screen (the viewed
                // category/page stays in the bottom
                // indicator; the viewed system stays in the
                // detail info panel).
                galaxyPageTitleText.gameObject.SetActive(true);
                string regionLabel = GalaxyCurrentRegionLabel();
                string missionLabel =
                    GalaxyMissionDestinationLabel();
                if (missionLabel.Length > 0)
                {
                    regionLabel += "  " + missionLabel;
                }
                galaxyPageTitleText.fontSize =
                    regionLabel.Length > 92 ? 14
                    : regionLabel.Length > 64 ? 17 : 21;
                galaxyPageTitleText.text = regionLabel;
            }
            // Build #526 (Jesse): planet screen gets the
            // galaxy background; main + subcategory screens
            // get the space background.
            if (galaxySpaceBackground != null)
            {
                galaxySpaceBackground.gameObject.SetActive(!detail);
            }
            if (galaxyGalaxyBackground != null)
            {
                galaxyGalaxyBackground.gameObject.SetActive(detail);
            }
            HideGalaxyLegend();
        }

        private void HideGalaxyLegend()
        {
            if (galaxyLegendPanel != null)
            {
                galaxyLegendPanel.SetActive(false);
            }
        }

        // BACK (top-left or bottom-left): back to the system
        // view. The last-tapped system is kept, so the system
        // view still shows its square highlight + yellow route
        // line when the player returns.
        private void OnGalaxyBackTapped()
        {
            AudioManager.PlayClick();
            // 2026-12-08 (build #295): BACK to the system view
            // dismisses the travel prompt too — the prompt is
            // about a world in this detail view.
            HideGalaxyTravelPrompt();
            if (galaxySelectedSystem >= 0)
            {
                // Detail -> its category subpage.
                galaxySelectedSystem = -1;
            }
            else
            {
                // Build #404: category subpage -> main page.
                galaxyOnMainPage = true;
            }
            RebuildGalaxyMapPoints();
        }

        // Build #403: PREV / NEXT switch category pages
        // (clamped at the ends; the buttons disable there).
        private void OnGalaxyPrevPageTapped()
        {
            AudioManager.PlayClick();
            if (galaxyMapPage > 0)
            {
                galaxyMapPage--;
                RebuildGalaxyMapPoints();
            }
        }

        private void OnGalaxyNextPageTapped()
        {
            AudioManager.PlayClick();
            if (galaxyMapPage < GalaxyMapPages.Length - 1)
            {
                galaxyMapPage++;
                RebuildGalaxyMapPoints();
            }
        }

        // Key (bottom-right): toggle the legend.
        private void OnGalaxyKeyTapped()
        {
            AudioManager.PlayClick();
            if (galaxyLegendPanel != null)
            {
                galaxyLegendPanel.SetActive(!galaxyLegendPanel.activeSelf);
            }
        }

        // One-off starfield + corridor line for the galaxy map:
        // deterministic (seeded) so the stars never jump between
        // opens. Built once in BuildGalaxyMap, never rebuilt.
        private void BuildGalaxyMapStars(Transform parent, float width, float height)
        {
            System.Random rng = new System.Random(96);
            for (int i = 0; i < 36; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * (width * 0.5f - 8f);
                float y = (float)(rng.NextDouble() * 2.0 - 1.0) * (height * 0.5f - 8f);
                float size = 2f + (float)rng.NextDouble() * 2f;
                float alpha = 0.25f + (float)rng.NextDouble() * 0.35f;
                GameObject starObj = new GameObject("Star");
                starObj.transform.SetParent(parent, false);
                Image starImage = starObj.AddComponent<Image>();
                starImage.sprite = GoF2RoundButtonStyle.Centre;
                starImage.color = new Color(1f, 1f, 1f, alpha);
                starImage.raycastTarget = false;
                RectTransform starRect = starObj.GetComponent<RectTransform>();
                starRect.anchorMin = new Vector2(0.5f, 0.5f);
                starRect.anchorMax = new Vector2(0.5f, 0.5f);
                starRect.pivot = new Vector2(0.5f, 0.5f);
                starRect.sizeDelta = new Vector2(size, size);
                starRect.anchoredPosition = new Vector2(x, y);
            }
            // 2026-12-08 (build #257): the old single corridor
            // line (Terran -> Vossk -> Void -> Mars, 540 long,
            // centred +90) is GONE — the row no longer exists.
            // 2026-12-08 (build #260): the nine-line adjacency
            // chain (Astere—Void—Sol—Jinetali—Tjeya—Bobolian—
            // Hydra—Lynx—Occular—Old Ones) is built per open in
            // RebuildGalaxySystemView (AddGalaxySystemLine), so
            // the yellow route line follows the current
            // selection / trip / tracked mission. The starfield
            // itself is still built once here, never rebuilt.
            // 2026-12-08 (build #264): the chain is ten lines
            // (Old Ones—Shima joins it).
        }

        // One system-connection line (the jumpgate network,
        // GoF2-style): a thin straight line between two system
        // points, drawn under the points. Thin white/grey by
        // default (2026-12-08, build #260 — the adjacency
        // chain); the route to the selected / trip-destination /
        // mission system draws bright yellow (GoF2's bright
        // yellow route line), 1 px thicker. Built per open (see
        // RebuildGalaxySystemView) — never built once, because
        // the yellow state follows the live selection / trip.
        private void AddGalaxySystemLine(Vector2 from, Vector2 to, bool yellow)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            GameObject lineObj = new GameObject("SystemLine");
            lineObj.transform.SetParent(galaxyMapContent, false);
            Image lineImage = lineObj.AddComponent<Image>();
            lineImage.color = yellow
                ? new Color(1f, 0.85f, 0.1f, 0.95f)
                : new Color(0.95f, 0.95f, 0.95f, 0.65f);
            lineImage.raycastTarget = false;
            RectTransform lineRect = lineObj.GetComponent<RectTransform>();
            lineRect.anchorMin = new Vector2(0.5f, 0.5f);
            lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.sizeDelta = new Vector2(length, yellow ? 3f : 2f);
            lineRect.anchoredPosition = (from + to) * 0.5f;
            lineRect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // The detail view's central sun: a pale gold disc with a
        // faint glow behind it (GoF2's bright central sun, in 2D).
        private void AddGalaxySun(Vector2 pos)
        {
            GameObject glowObj = new GameObject("SunGlow");
            glowObj.transform.SetParent(galaxyMapContent, false);
            Image glowImage = glowObj.AddComponent<Image>();
            glowImage.sprite = GoF2RoundButtonStyle.Centre;
            glowImage.color = new Color(1f, 0.92f, 0.65f, 0.38f);
            glowImage.raycastTarget = false;
            RectTransform glowRect = glowObj.GetComponent<RectTransform>();
            glowRect.anchorMin = new Vector2(0.5f, 0.5f);
            glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            glowRect.pivot = new Vector2(0.5f, 0.5f);
            glowRect.sizeDelta = new Vector2(84f, 84f);
            glowRect.anchoredPosition = pos;
            GameObject sunObj = new GameObject("Sun");
            sunObj.transform.SetParent(galaxyMapContent, false);
            Image sunImage = sunObj.AddComponent<Image>();
            sunImage.sprite = GoF2RoundButtonStyle.Centre;
            sunImage.color = new Color(1f, 0.9f, 0.6f, 1f);
            sunImage.raycastTarget = false;
            RectTransform sunRect = sunObj.GetComponent<RectTransform>();
            sunRect.anchorMin = new Vector2(0.5f, 0.5f);
            sunRect.anchorMax = new Vector2(0.5f, 0.5f);
            sunRect.pivot = new Vector2(0.5f, 0.5f);
            sunRect.sizeDelta = new Vector2(64f, 64f);
            sunRect.anchoredPosition = pos;
        }

        // One orbit ring (GoF2's pale-blue orbit rings, in 2D):
        // 48 small dots on a circle — a dotted ring reads as an
        // orbit without a ring sprite (the UI kit has none).
        private void AddGalaxyOrbitRing(Vector2 centre, float radius)
        {
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float a = (float)i / segments * 360f * Mathf.Deg2Rad;
                Vector2 p = centre + new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                GameObject dotObj = new GameObject("OrbitDot");
                dotObj.transform.SetParent(galaxyMapContent, false);
                Image dotImage = dotObj.AddComponent<Image>();
                dotImage.sprite = GoF2RoundButtonStyle.Centre;
                dotImage.color = new Color(0.75f, 0.9f, 1f, 0.85f);
                dotImage.raycastTarget = false;
                RectTransform dotRect = dotObj.GetComponent<RectTransform>();
                dotRect.anchorMin = new Vector2(0.5f, 0.5f);
                dotRect.anchorMax = new Vector2(0.5f, 0.5f);
                dotRect.pivot = new Vector2(0.5f, 0.5f);
                dotRect.sizeDelta = new Vector2(3f, 3f);
                dotRect.anchoredPosition = p;
            }
        }

        // GoF2's mission marker: a gold ship symbol marks the
        // next story-mission destination, silver the next
        // freelance one. No ship sprite exists in the UI kit, so
        // the marker is a small gold / silver diamond above the
        // point's disc (the legend names it "marker", not "ship").
        // Jesse 2026-12-25: the words beside the diamond, so a
        // mission destination reads as one at a glance (gold =
        // story, silver = freelance, matching the diamond).
        private void AddGalaxyMissionLabel(Transform parent,
            bool isStory, Vector2 position, int fontSize = 14)
        {
            Text missionText = CreateGalaxyMapLabel(
                parent, "\u25c6 MISSION", fontSize);
            missionText.color = isStory
                ? new Color(1f, 0.84f, 0f, 1f)
                : new Color(0.85f, 0.90f, 0.95f, 1f);
            missionText.fontStyle = FontStyle.Bold;
            missionText.alignment = TextAnchor.MiddleCenter;
            RectTransform missionRect =
                missionText.rectTransform;
            missionRect.anchorMin = new Vector2(0.5f, 0.5f);
            missionRect.anchorMax = new Vector2(0.5f, 0.5f);
            missionRect.pivot = new Vector2(0.5f, 0.5f);
            missionRect.sizeDelta = new Vector2(200f, 18f);
            missionRect.anchoredPosition = position;
        }

        private void AddGalaxyMissionMarker(Transform pointObj, bool isStory)
        {
            GameObject markerObj = new GameObject("MissionMarker");
            markerObj.transform.SetParent(pointObj, false);
            Image markerImage = markerObj.AddComponent<Image>();
            markerImage.color = isStory
                ? new Color(1f, 0.84f, 0f, 1f)
                : new Color(0.8f, 0.8f, 0.85f, 1f);
            markerImage.raycastTarget = false;
            RectTransform markerRect = markerObj.GetComponent<RectTransform>();
            markerRect.anchorMin = new Vector2(0.5f, 0.5f);
            markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            markerRect.pivot = new Vector2(0.5f, 0.5f);
            markerRect.sizeDelta = new Vector2(16f, 16f);
            markerRect.anchoredPosition = new Vector2(34f, 56f);
            markerRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        // One system point on the top level (build #257): the
        // existing point pattern — 150x150 tap target, 44 px
        // disc in the system's accent, name label 18pt in the
        // accent, gold halo + "YOU ARE HERE" on the system
        // holding the current world — plus a sub-label with the
        // member count, GoF2's translucent square highlight box
        // around the star of the last-tapped system, and the
        // mission marker when the tracked mission sits in this
        // system.
        private void AddGalaxySystemPoint(int index, WorldId current, int currentSystem, Vector2 pagePosition)
        {
            GalaxySystemInfo system = GalaxySystems[index];
            bool isCurrent = index == currentSystem;
            // Build #414: visited systems keep full accent +
            // VISITED label; unvisited dim to half accent.
            bool visited = GalaxySystemVisited(index);
            Color accent = BrightGalaxyAccent(
                system.AccentColor, visited || isCurrent);
            GameObject pointObj = new GameObject("GalaxySystemPoint_" + system.Name.Replace(" ", ""));
            pointObj.transform.SetParent(galaxyMapContent, false);
            // Tap target: a generous invisible square over the
            // disc + labels, so a thumb tap anywhere on the
            // point opens the system. DestRowTapHandler is the
            // rows' tap (tap, not scroll) — the same behaviour
            // here, with no scroll to fight.
            Image hitImage = pointObj.AddComponent<Image>();
            hitImage.color = new Color(1f, 1f, 1f, 0f);
            hitImage.raycastTarget = true;
            RectTransform pointRect = pointObj.GetComponent<RectTransform>();
            pointRect.anchorMin = new Vector2(0.5f, 0.5f);
            pointRect.anchorMax = new Vector2(0.5f, 0.5f);
            pointRect.pivot = new Vector2(0.5f, 0.5f);
            pointRect.sizeDelta = new Vector2(200f, 110f); // build #403: category page tap target
            pointRect.anchoredPosition = pagePosition; // build #403
            // Current system: gold halo behind the disc.
            if (isCurrent)
            {
                GameObject haloObj = new GameObject("Halo");
                haloObj.transform.SetParent(pointObj.transform, false);
                Image haloImage = haloObj.AddComponent<Image>();
                haloImage.sprite = GoF2RoundButtonStyle.Centre;
                haloImage.color = new Color(0.85f, 0.65f, 0.15f, 1f);
                haloImage.raycastTarget = false;
                RectTransform haloRect = haloObj.GetComponent<RectTransform>();
                haloRect.anchorMin = new Vector2(0.5f, 0.5f);
                haloRect.anchorMax = new Vector2(0.5f, 0.5f);
                haloRect.pivot = new Vector2(0.5f, 0.5f);
                haloRect.sizeDelta = new Vector2(56f, 56f);
                haloRect.anchoredPosition = new Vector2(0f, 34f);
            }
            // The selected system also gets GoF2's translucent
            // square highlight box around its star, in addition
            // to the gold halo for YOU ARE HERE.
            if (index == galaxyLastTappedSystem)
            {
                GameObject boxObj = new GameObject("SelectedBox");
                boxObj.transform.SetParent(pointObj.transform, false);
                Image boxImage = boxObj.AddComponent<Image>();
                boxImage.color = new Color(0.85f, 0.65f, 0.15f, 0.18f);
                boxImage.raycastTarget = false;
                RectTransform boxRect = boxObj.GetComponent<RectTransform>();
                boxRect.anchorMin = new Vector2(0.5f, 0.5f);
                boxRect.anchorMax = new Vector2(0.5f, 0.5f);
                boxRect.pivot = new Vector2(0.5f, 0.5f);
                boxRect.sizeDelta = new Vector2(60f, 60f);
                boxRect.anchoredPosition = new Vector2(0f, 34f);
            }
            // The disc itself, in the system's accent colour.
            GameObject discObj = new GameObject("Disc");
            discObj.transform.SetParent(pointObj.transform, false);
            Image discImage = discObj.AddComponent<Image>();
            discImage.sprite = GoF2RoundButtonStyle.Centre;
            discImage.color = accent; // build #414: dim if unvisited
            discImage.raycastTarget = false;
            RectTransform discRect = discObj.GetComponent<RectTransform>();
            discRect.anchorMin = new Vector2(0.5f, 0.5f);
            discRect.anchorMax = new Vector2(0.5f, 0.5f);
            discRect.pivot = new Vector2(0.5f, 0.5f);
            discRect.sizeDelta = new Vector2(40f, 40f);
            discRect.anchoredPosition = new Vector2(0f, 34f);
            // Mission marker + label when a current mission's
            // destination sits in this system (gold = story,
            // silver = freelance) -- every active mission, not
            // only the tracked one (Jesse 2026-12-25).
            bool missionIsStory;
            if (GalaxyMissionDestinationForSystem(
                    index, out missionIsStory))
            {
                AddGalaxyMissionMarker(pointObj.transform, missionIsStory);
                AddGalaxyMissionLabel(pointObj.transform,
                    missionIsStory, new Vector2(0f, -60f));
            }
            // Name under the disc; member count under that;
            // "YOU ARE HERE" under that on the current system.
            Text nameText = CreateGalaxyMapLabel(pointObj.transform, system.Name, 17);
            Color systemFactionColor;
            nameText.color = GalaxySystemFactionColor(system, out systemFactionColor)
                ? systemFactionColor
                : Color.Lerp(accent, Color.white, 0.30f);
            nameText.fontStyle = FontStyle.Bold;
            nameText.alignment = TextAnchor.MiddleCenter;
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0.5f, 0.5f);
            nameRect.anchorMax = new Vector2(0.5f, 0.5f);
            nameRect.pivot = new Vector2(0.5f, 0.5f);
            nameRect.sizeDelta = new Vector2(200f, 22f);
            nameRect.anchoredPosition = new Vector2(0f, -2f);
            Text countText = CreateGalaxyMapLabel(pointObj.transform, system.MemberLabel, 13);
            countText.color = new Color(1f, 0.98f, 0.92f, 1f);
            countText.fontStyle = FontStyle.Bold;
            countText.alignment = TextAnchor.MiddleCenter;
            RectTransform countRect = countText.rectTransform;
            countRect.anchorMin = new Vector2(0.5f, 0.5f);
            countRect.anchorMax = new Vector2(0.5f, 0.5f);
            countRect.pivot = new Vector2(0.5f, 0.5f);
            countRect.sizeDelta = new Vector2(200f, 16f);
            countRect.anchoredPosition = new Vector2(0f, -24f);
            if (isCurrent)
            {
                Text hereText = CreateGalaxyMapLabel(pointObj.transform, "\u2605 YOU ARE HERE \u2605", 14);
                hereText.color = new Color(1f, 0.85f, 0.25f, 1f);
                hereText.fontStyle = FontStyle.Bold;
                hereText.alignment = TextAnchor.MiddleCenter;
                RectTransform hereRect = hereText.rectTransform;
                hereRect.anchorMin = new Vector2(0.5f, 0.5f);
                hereRect.anchorMax = new Vector2(0.5f, 0.5f);
                hereRect.pivot = new Vector2(0.5f, 0.5f);
                hereRect.sizeDelta = new Vector2(200f, 14f);
                hereRect.anchoredPosition = new Vector2(0f, -42f);
            }
            else if (visited)
            {
                // Build #414: VISITED in the YOU ARE HERE slot.
                Text visitedText = CreateGalaxyMapLabel(pointObj.transform, "VISITED", 12);
                visitedText.color = new Color(0.55f, 1f, 0.55f, 1f);
                visitedText.fontStyle = FontStyle.Bold;
                visitedText.alignment = TextAnchor.MiddleCenter;
                RectTransform visitedRect = visitedText.rectTransform;
                visitedRect.anchorMin = new Vector2(0.5f, 0.5f);
                visitedRect.anchorMax = new Vector2(0.5f, 0.5f);
                visitedRect.pivot = new Vector2(0.5f, 0.5f);
                visitedRect.sizeDelta = new Vector2(200f, 14f);
                visitedRect.anchoredPosition = new Vector2(0f, -42f);
            }
            // Capture per-point (a loop-variable closure would
            // send every point to the last system).
            int captured = index;
            DestRowTapHandler tapHandler = pointObj.AddComponent<DestRowTapHandler>();
            tapHandler.onTap = delegate { OnSystemPointTapped(captured); };
        }

        // One home-world point inside a system detail view
        // (build #257): the same point pattern as the system
        // points — 44 px disc in the world's colour, name label
        // 18pt in the accent, gold halo + "YOU ARE HERE" on the
        // current world — plus GoF2's orange rounded-square
        // highlight on the tapped / selected world and the
        // mission marker when the tracked mission sits on this
        // world. The orange highlight shows on the tapped world
        // while the travel-mode prompt is open (build #295:
        // tapping a world opens the prompt and rebuilds the
        // points, so the highlight marks which world the choice
        // is for — before #295 the single tap travelled at once
        // and the map closed before the highlight could show).
        // 2026-12-12 (build #375 — Jesse: Sol System
        // planets): one planet point in the Sol detail view —
        // the world-point pattern (150x150 tap target, 44 px
        // disc in the planet's colour, name label under it,
        // gold halo + "YOU ARE HERE" on Earth / Mars when
        // that world is current, orange highlight on the
        // tapped planet). Long names (Earth [Terran Home
        // World]) drop to 13pt so they fit the 170 px label.
        private void AddGalaxySolPlanetPoint(int index, Vector2 pos, WorldId current)
        {
            GalaxyTravel.SolPlanetInfo planet = GalaxyTravel.SolPlanets[index];
            // 2026-12-12 (build #377 — Sol planet worlds):
            // every planet is its own homeworld, so current is
            // a plain world match (Earth Terran, Mars, and the
            // seven new worlds alike).
            bool isCurrent = planet.World == current; // build #383: plain world match (Earth separate from Eden Prime)
            // Build #414: visited planets full accent + VISITED
            // label; unvisited dim to half accent.
            bool visited = GameManager.HasVisited(planet.World);
            Color accent = BrightGalaxyAccent(
                planet.AccentColor, visited || isCurrent);
            GameObject pointObj = new GameObject("GalaxySolPoint_" + index);
            pointObj.transform.SetParent(galaxyMapContent, false);
            Image hitImage = pointObj.AddComponent<Image>();
            hitImage.color = new Color(1f, 1f, 1f, 0f);
            hitImage.raycastTarget = true;
            RectTransform pointRect = pointObj.GetComponent<RectTransform>();
            pointRect.anchorMin = new Vector2(0.5f, 0.5f);
            pointRect.anchorMax = new Vector2(0.5f, 0.5f);
            pointRect.pivot = new Vector2(0.5f, 0.5f);
            pointRect.sizeDelta = new Vector2(150f, 150f);
            pointRect.anchoredPosition = pos;
            if (isCurrent)
            {
                GameObject haloObj = new GameObject("Halo");
                haloObj.transform.SetParent(pointObj.transform, false);
                Image haloImage = haloObj.AddComponent<Image>();
                haloImage.sprite = GoF2RoundButtonStyle.Centre;
                haloImage.color = new Color(0.85f, 0.65f, 0.15f, 1f);
                haloImage.raycastTarget = false;
                RectTransform haloRect = haloObj.GetComponent<RectTransform>();
                haloRect.anchorMin = new Vector2(0.5f, 0.5f);
                haloRect.anchorMax = new Vector2(0.5f, 0.5f);
                haloRect.pivot = new Vector2(0.5f, 0.5f);
                haloRect.sizeDelta = new Vector2(58f, 58f);
                haloRect.anchoredPosition = new Vector2(0f, 28f);
            }
            if (index == galaxySelectedSolPlanet)
            {
                GameObject boxObj = new GameObject("SelectedBox");
                boxObj.transform.SetParent(pointObj.transform, false);
                Image boxImage = boxObj.AddComponent<Image>();
                boxImage.color = new Color(1f, 0.55f, 0.1f, 0.25f);
                boxImage.raycastTarget = false;
                RectTransform boxRect = boxObj.GetComponent<RectTransform>();
                boxRect.anchorMin = new Vector2(0.5f, 0.5f);
                boxRect.anchorMax = new Vector2(0.5f, 0.5f);
                boxRect.pivot = new Vector2(0.5f, 0.5f);
                boxRect.sizeDelta = new Vector2(64f, 64f);
                boxRect.anchoredPosition = new Vector2(0f, 28f);
            }
            GameObject discObj = new GameObject("Disc");
            discObj.transform.SetParent(pointObj.transform, false);
            Image discImage = discObj.AddComponent<Image>();
            discImage.sprite = GoF2RoundButtonStyle.Centre;
            discImage.color = accent; // build #414: dim if unvisited
            discImage.raycastTarget = false;
            RectTransform discRect = discObj.GetComponent<RectTransform>();
            discRect.anchorMin = new Vector2(0.5f, 0.5f);
            discRect.anchorMax = new Vector2(0.5f, 0.5f);
            discRect.pivot = new Vector2(0.5f, 0.5f);
            discRect.sizeDelta = new Vector2(44f, 44f);
            discRect.anchoredPosition = new Vector2(0f, 28f);
            bool missionIsStory;
            if (GalaxyMissionDestinationWorlds().TryGetValue(
                    planet.World, out missionIsStory))
            {
                AddGalaxyMissionMarker(pointObj.transform, missionIsStory);
                AddGalaxyMissionLabel(pointObj.transform,
                    missionIsStory, new Vector2(0f, -72f));
            }
            Text nameText = CreateGalaxyMapLabel(pointObj.transform, planet.Name,
                planet.Name.Length > 18 ? 13 : 18);
            Color solFactionColor;
            nameText.color = GalaxyWorldFactionColor(planet.World, out solFactionColor)
                ? solFactionColor
                : Color.Lerp(accent, Color.white, 0.30f);
            nameText.fontStyle = FontStyle.Bold;
            nameText.alignment = TextAnchor.MiddleCenter;
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0.5f, 0.5f);
            nameRect.anchorMax = new Vector2(0.5f, 0.5f);
            nameRect.pivot = new Vector2(0.5f, 0.5f);
            nameRect.sizeDelta = new Vector2(170f, 26f);
            nameRect.anchoredPosition = new Vector2(0f, -28f);
            if (isCurrent)
            {
                Text hereText = CreateGalaxyMapLabel(pointObj.transform, "\u2605 YOU ARE HERE \u2605", 15);
                hereText.color = new Color(1f, 0.85f, 0.25f, 1f);
                hereText.fontStyle = FontStyle.Bold;
                hereText.alignment = TextAnchor.MiddleCenter;
                RectTransform hereRect = hereText.rectTransform;
                hereRect.anchorMin = new Vector2(0.5f, 0.5f);
                hereRect.anchorMax = new Vector2(0.5f, 0.5f);
                hereRect.pivot = new Vector2(0.5f, 0.5f);
                hereRect.sizeDelta = new Vector2(170f, 20f);
                hereRect.anchoredPosition = new Vector2(0f, -52f);
            }
            else if (visited)
            {
                // Build #414: VISITED in the YOU ARE HERE slot.
                Text visitedText = CreateGalaxyMapLabel(pointObj.transform, "VISITED", 13);
                visitedText.color = new Color(0.55f, 1f, 0.55f, 1f);
                visitedText.fontStyle = FontStyle.Bold;
                visitedText.alignment = TextAnchor.MiddleCenter;
                RectTransform visitedRect = visitedText.rectTransform;
                visitedRect.anchorMin = new Vector2(0.5f, 0.5f);
                visitedRect.anchorMax = new Vector2(0.5f, 0.5f);
                visitedRect.pivot = new Vector2(0.5f, 0.5f);
                visitedRect.sizeDelta = new Vector2(170f, 20f);
                visitedRect.anchoredPosition = new Vector2(0f, -52f);
            }
            int captured = index;
            DestRowTapHandler tapHandler = pointObj.AddComponent<DestRowTapHandler>();
            tapHandler.onTap = delegate { OnGalaxySolPlanetTapped(captured); };
        }

        // A Sol planet point was tapped (build #375): Earth /
        // Mars while already there closes the map, like a
        // world point; anything else opens the travel-mode
        // prompt for the planet.
        private void OnGalaxySolPlanetTapped(int index)
        {
            AudioManager.PlayClick();
            galaxySelectedSolPlanet = index;
            GalaxyTravel.SolPlanetInfo planet = GalaxyTravel.SolPlanets[index];
            // 2026-12-12 (build #377 — Sol planet worlds):
            // tapping the planet the player is on closes the
            // map; any other planet opens the travel prompt
            // for its own world (fly / gates / Khador).
            RebuildGalaxyMapPoints();
            ShowGalaxyTravelPrompt(planet.World, index);
        }

        private void AddGalaxyWorldPoint(WorldId world, Vector2 pos, WorldId current, bool compact = false)
        {
            bool isCurrent = world == current; // build #383: plain world match
            // Build #414: visited worlds full accent + VISITED
            // label; unvisited dim to half accent.
            bool visited = GameManager.HasVisited(world);
            Color fullAccent = GalaxyMapWorldAccent(world);
            Color accent = BrightGalaxyAccent(
                fullAccent, visited || isCurrent);
            GameObject pointObj = new GameObject("GalaxyPoint_" + world);
            pointObj.transform.SetParent(galaxyMapContent, false);
            Image hitImage = pointObj.AddComponent<Image>();
            hitImage.color = new Color(1f, 1f, 1f, 0f);
            hitImage.raycastTarget = true;
            RectTransform pointRect = pointObj.GetComponent<RectTransform>();
            pointRect.anchorMin = new Vector2(0.5f, 0.5f);
            pointRect.anchorMax = new Vector2(0.5f, 0.5f);
            pointRect.pivot = new Vector2(0.5f, 0.5f);
            pointRect.sizeDelta = compact ? new Vector2(144f, 122f) : new Vector2(150f, 150f); // build #390: Dune grid
            pointRect.anchoredPosition = pos;
            if (isCurrent)
            {
                GameObject haloObj = new GameObject("Halo");
                haloObj.transform.SetParent(pointObj.transform, false);
                Image haloImage = haloObj.AddComponent<Image>();
                haloImage.sprite = GoF2RoundButtonStyle.Centre;
                haloImage.color = new Color(0.85f, 0.65f, 0.15f, 1f);
                haloImage.raycastTarget = false;
                RectTransform haloRect = haloObj.GetComponent<RectTransform>();
                haloRect.anchorMin = new Vector2(0.5f, 0.5f);
                haloRect.anchorMax = new Vector2(0.5f, 0.5f);
                haloRect.pivot = new Vector2(0.5f, 0.5f);
                haloRect.sizeDelta = compact ? new Vector2(44f, 44f) : new Vector2(58f, 58f);
                haloRect.anchoredPosition = new Vector2(0f, 28f);
            }
            // The selected world gets GoF2's orange
            // rounded-square highlight (a plain translucent
            // square — the UI kit has no rounded-square sprite).
            if ((int)world == galaxySelectedWorld)
            {
                GameObject boxObj = new GameObject("SelectedBox");
                boxObj.transform.SetParent(pointObj.transform, false);
                Image boxImage = boxObj.AddComponent<Image>();
                boxImage.color = new Color(1f, 0.55f, 0.1f, 0.25f);
                boxImage.raycastTarget = false;
                RectTransform boxRect = boxObj.GetComponent<RectTransform>();
                boxRect.anchorMin = new Vector2(0.5f, 0.5f);
                boxRect.anchorMax = new Vector2(0.5f, 0.5f);
                boxRect.pivot = new Vector2(0.5f, 0.5f);
                boxRect.sizeDelta = compact ? new Vector2(48f, 48f) : new Vector2(64f, 64f);
                boxRect.anchoredPosition = new Vector2(0f, 28f);
            }
            GameObject discObj = new GameObject("Disc");
            discObj.transform.SetParent(pointObj.transform, false);
            Image discImage = discObj.AddComponent<Image>();
            discImage.sprite = GoF2RoundButtonStyle.Centre;
            discImage.color = accent;
            discImage.raycastTarget = false;
            RectTransform discRect = discObj.GetComponent<RectTransform>();
            discRect.anchorMin = new Vector2(0.5f, 0.5f);
            discRect.anchorMax = new Vector2(0.5f, 0.5f);
            discRect.pivot = new Vector2(0.5f, 0.5f);
            discRect.sizeDelta = compact ? new Vector2(32f, 32f) : new Vector2(44f, 44f);
            discRect.anchoredPosition = new Vector2(0f, 28f);
            bool missionIsStory;
            if (GalaxyMissionDestinationWorlds().TryGetValue(
                    world, out missionIsStory))
            {
                AddGalaxyMissionMarker(pointObj.transform, missionIsStory);
                AddGalaxyMissionLabel(pointObj.transform,
                    missionIsStory,
                    new Vector2(0f, compact ? -54f : -72f),
                    compact ? 12 : 14);
            }
            // Name under the disc; "YOU ARE HERE" under that
            // on the current world.
            Text nameText = CreateGalaxyMapLabel(pointObj.transform, GalaxyMapWorldName(world), compact ? 13 : 18);
            Color worldFactionColor;
            nameText.color = GalaxyWorldFactionColor(world, out worldFactionColor)
                ? worldFactionColor
                : Color.Lerp(accent, Color.white, 0.30f);
            nameText.fontStyle = FontStyle.Bold;
            nameText.alignment = TextAnchor.MiddleCenter;
            RectTransform nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0.5f, 0.5f);
            nameRect.anchorMax = new Vector2(0.5f, 0.5f);
            nameRect.pivot = new Vector2(0.5f, 0.5f);
            nameRect.sizeDelta = compact ? new Vector2(146f, 22f) : new Vector2(170f, 26f);
            nameRect.anchoredPosition = new Vector2(0f, compact ? -14f : -28f);
            if (isCurrent)
            {
                Text hereText = CreateGalaxyMapLabel(pointObj.transform, "\u2605 YOU ARE HERE \u2605", compact ? 13 : 15);
                hereText.color = new Color(1f, 0.85f, 0.25f, 1f);
                hereText.fontStyle = FontStyle.Bold;
                hereText.alignment = TextAnchor.MiddleCenter;
                RectTransform hereRect = hereText.rectTransform;
                hereRect.anchorMin = new Vector2(0.5f, 0.5f);
                hereRect.anchorMax = new Vector2(0.5f, 0.5f);
                hereRect.pivot = new Vector2(0.5f, 0.5f);
                hereRect.sizeDelta = compact ? new Vector2(146f, 18f) : new Vector2(170f, 20f);
                hereRect.anchoredPosition = new Vector2(0f, compact ? -36f : -52f);
            }
            else if (visited)
            {
                // Build #414: VISITED in the YOU ARE HERE slot.
                Text visitedText = CreateGalaxyMapLabel(pointObj.transform, "VISITED", compact ? 11 : 13);
                visitedText.color = new Color(0.55f, 1f, 0.55f, 1f);
                visitedText.fontStyle = FontStyle.Bold;
                visitedText.alignment = TextAnchor.MiddleCenter;
                RectTransform visitedRect = visitedText.rectTransform;
                visitedRect.anchorMin = new Vector2(0.5f, 0.5f);
                visitedRect.anchorMax = new Vector2(0.5f, 0.5f);
                visitedRect.pivot = new Vector2(0.5f, 0.5f);
                visitedRect.sizeDelta = compact ? new Vector2(146f, 18f) : new Vector2(170f, 20f);
                visitedRect.anchoredPosition = new Vector2(0f, compact ? -36f : -52f);
            }
            // Capture per-point (a loop-variable closure would
            // send every point to the last homeworld).
            WorldId captured = world;
            DestRowTapHandler tapHandler = pointObj.AddComponent<DestRowTapHandler>();
            tapHandler.onTap = delegate { OnGalaxyWorldPointTapped(captured); };
        }

        // A system point was tapped: open its detail view inside
        // the same panel (GoF2-style — tap system, then tap the
        // home world). The map stays open; BACK returns to the
        // system view. The tapped system is remembered for the
        // square highlight + yellow route line on the system view.
        private void OnSystemPointTapped(int systemIndex)
        {
            AudioManager.PlayClick();
            galaxyLastTappedSystem = systemIndex;
            galaxySelectedSystem = systemIndex;
            HideGalaxyLegend();
            RebuildGalaxyMapPoints();
        }

        // A home-world point was tapped. Tapping the current
        // world just closes the map, as before. Tapping another
        // world opens the travel-mode prompt instead of
        // travelling at once (build #295, Jesse): the map stays
        // open behind the prompt, the points rebuild so the
        // orange selected-world highlight shows which world the
        // choice is for, and the player picks a mode — or "No
        // thanks", which dismisses the prompt and leaves the map
        // open. The lock system owns the guards and the toasts
        // for every mode (see the travel handlers below).
        private void OnGalaxyWorldPointTapped(WorldId world)
        {
            AudioManager.PlayClick();
            galaxySelectedWorld = (int)world;
            // Build #417 (Jesse): current planet opens the
            // prompt too — sub destination (ground/sky/space/
            // station) is a local trip from here.
            RebuildGalaxyMapPoints();
            ShowGalaxyTravelPrompt(world);
        }

        // Show the travel-mode prompt for a tapped world (the
        // map stays open behind it). The title names the
        // destination; the four buttons are wired in
        // BuildGalaxyMap. If the prompt failed to build, fall
        // back to the old single-tap trip (close the map, fly
        // through normal space) instead of doing nothing.
        private void ShowGalaxyTravelPrompt(WorldId world)
        {
            ShowGalaxyTravelPrompt(world, -1);
        }

        private void ShowGalaxyTravelPrompt(WorldId world, int solPlanet)
        {
            galaxyTravelPromptWorld = world;
            galaxyTravelPromptSolPlanet = solPlanet;
            // Build #417: default Planet Ground; Void Boss has
            // no planet, so default its station and disable
            // the planet cells in Refresh below.
            galaxySubDestination = world == WorldId.VoidBoss
                ? TargetLockSystem.GalaxySubDestination.SpaceStation
                : world == WorldId.BlackHole
                    ? TargetLockSystem.GalaxySubDestination.SpaceArea
                    : TargetLockSystem.GalaxySubDestination.PlanetGround;
            RefreshGalaxySubDestinationButtons();
            RefreshGalaxyKhadorButtonLabel();
            if (galaxyTravelPromptTitle != null)
            {
                // 2026-12-12 (build #375): a Sol planet prompt
                // names the planet ("Travel to Earth [Terran
                // Home World]?" / "Travel to Pluto?").
                galaxyTravelPromptTitle.text = VoidBoss.AwaitingGateChoice
                    && GameManager.CurrentWorld == WorldId.VoidBoss
                    && world != WorldId.VoidBoss
                    ? "Build your jump gate to "
                        + GalaxyTravel.DisplayName(world)
                        + "? It builds automatically from the boss ship's parts."
                    : "Travel to "
                    + (solPlanet >= 0
                        ? GalaxyTravel.SolPlanets[solPlanet].Name
                        : GalaxyTravel.DisplayName(world)) + "?";
            }
            if (galaxyTravelPrompt == null)
            {
                CloseGalaxyMap();
                LeaveGarageForTravel();
                ClearGalaxyTravelHeldInput();
                TargetLockSystem lockSystem = TargetLockSystem.Instance;
                if (lockSystem != null)
                {
                    if (solPlanet >= 0)
                    {
                        lockSystem.BeginSolPlanetTravel(solPlanet, 0, galaxySubDestination);
                    }
                    else
                    {
                        lockSystem.BeginGalaxyTravel(world, galaxySubDestination);
                    }
                }
                return;
            }
            galaxyTravelPrompt.SetActive(true);
        }

        // Dismiss the travel-mode prompt without travelling
        // and without closing the map — the player can pick
        // another world, go BACK, or close the map. Also the
        // prompt blocker's tap (a tap outside the panel is the
        // same as "No thanks").
        private void HideGalaxyTravelPrompt()
        {
            if (galaxyTravelPrompt != null)
            {
                galaxyTravelPrompt.SetActive(false);
            }
        }

        // Build #417 (Jesse): sub-destination pick in the
        // travel prompt. Gold = selected.
        private void OnGalaxySubDestinationTapped(int sub)
        {
            AudioManager.PlayClick();
            galaxySubDestination =
                (TargetLockSystem.GalaxySubDestination)sub;
            RefreshGalaxySubDestinationButtons();
            RefreshGalaxyKhadorButtonLabel();
        }

        // Build #428 (Jesse): the prompt's Khador button
        // states its price before the tap — exact Energy
        // Cell cost for the picked sub-destination and the
        // cells aboard (the button used to show no cost, and
        // the refusal toast hid behind the map). The Void
        // Boss gate-build choice is free and says so.
        private void RefreshGalaxyKhadorButtonLabel()
        {
            if (galaxyTravelKhadorLabel == null)
            {
                return;
            }
            if (VoidBoss.AwaitingGateChoice
                && GameManager.CurrentWorld == WorldId.VoidBoss
                && galaxyTravelPromptWorld != WorldId.VoidBoss)
            {
                galaxyTravelKhadorLabel.text =
                    "Build jump gate (no Energy Cells)";
                return;
            }
            TargetLockSystem.AutopilotDestination dest =
                TargetLockSystem.KhadorDestinationFor(
                    galaxyTravelPromptWorld, galaxySubDestination);
            galaxyTravelKhadorLabel.text =
                "Use Khador Drive — "
                + KahdorJump.EnergyCellCostFor(dest)
                + " cells, have "
                + KahdorJump.EnergyCellCount();
        }

        private void RefreshGalaxySubDestinationButtons()
        {
            bool noPlanet = galaxyTravelPromptWorld == WorldId.VoidBoss;
            bool spaceOnly = galaxyTravelPromptWorld == WorldId.BlackHole;
            for (int i = 0; i < galaxySubDestinationButtons.Length; i++)
            {
                Button b = galaxySubDestinationButtons[i];
                if (b == null)
                {
                    continue;
                }
                b.interactable = !(noPlanet && i < 2)
                    && !(spaceOnly && i != 2);
                ColorBlock colors = b.colors;
                colors.normalColor =
                    i == (int)galaxySubDestination
                        ? new Color(0.85f, 0.55f, 0.10f, 0.95f)
                        : new Color(0.12f, 0.14f, 0.18f, 0.90f);
                b.colors = colors;
            }
        }

        // Build #366 (Jesse): map travel chosen from a station
        // or garage leaves first, then travels. Build #367
        // (Jesse): the station/garage bottom-bar DEST and
        // KAHDOR pickers use the same leave-first step.
        // CloseGarage is the LEAVE button's own path — undock, hangar/station
        // UI closed, flight HUD restored, re-dock suppressed —
        // so the vehicle is back in flight before the travel
        // action starts and the trip guards (which refused
        // with "Close the hangar first" while docked) pass.
        // No-op in flight, so HUD-map travel is unchanged.
        private void LeaveGarageForTravel()
        {
            if (GarageUI.GarageOpen && GarageUI.Instance != null)
            {
                GarageUI.Instance.CloseGarage();
            }
        }

        // A travel mode was picked: hide the prompt, close the
        // map, leave the station/garage if docked (build
        // #366), clear held input, then start that mode's
        // travel.
        // The held-input clear is the DEST row tap's (see
        // OnDestRowTapped): a held button sends no new press
        // event until lifted, so clearing them is safe and the
        // autopilot's engagement snapshot agrees with it. The
        // lock system owns the guards and the toasts for every
        // mode (no vehicle, underground, same world, already
        // travelling, lazy world build) — a refused mode
        // closes the map and toasts (now visible: the vehicle
        // has already left, and can re-dock), exactly like the
        // old single tap did.
        private void OnGalaxyTravelNormalSpace()
        {
            AudioManager.PlayClick();
            WorldId world = galaxyTravelPromptWorld;
            if (VoidBoss.AwaitingGateChoice
                && GameManager.CurrentWorld == WorldId.VoidBoss
                && world != WorldId.VoidBoss)
            {
                HideGalaxyTravelPrompt();
                CloseGalaxyMap();
                VoidBoss.BuildGateTo(world);
                return;
            }
            // v550 (Jesse, 2026-12-25): show the route first
            // and confirm before travelling — planet-to-planet
            // / system-to-system without the Khador Drive
            // always previews the systems passed through and
            // the jump gates used. Same-world local trips are
            // unchanged; the Void Boss system is Khador-only,
            // so its refusal stays immediate. World / sub /
            // Sol planet are captured at tap time.
            TargetLockSystem.GalaxySubDestination sub =
                galaxySubDestination;
            int solPlanet = galaxyTravelPromptSolPlanet;
            if (!ShowRouteConfirmIfNeeded(world, sub, solPlanet, false,
                delegate
                {
                    ProceedGalaxyTravelNormalSpace(world, sub, solPlanet);
                }))
            {
                ProceedGalaxyTravelNormalSpace(world, sub, solPlanet);
            }
        }

        private void ProceedGalaxyTravelNormalSpace(WorldId world,
            TargetLockSystem.GalaxySubDestination sub, int solPlanet)
        {
            HideGalaxyTravelPrompt();
            CloseGalaxyMap();
            LeaveGarageForTravel();
            ClearGalaxyTravelHeldInput();
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            if (lockSystem != null)
            {
                if (solPlanet >= 0)
                {
                    lockSystem.BeginSolPlanetTravel(solPlanet, 0, sub);
                }
                else
                {
                    lockSystem.BeginGalaxyTravel(world, sub);
                }
            }
        }

        private void OnGalaxyTravelGates()
        {
            AudioManager.PlayClick();
            WorldId world = galaxyTravelPromptWorld;
            if (VoidBoss.AwaitingGateChoice
                && GameManager.CurrentWorld == WorldId.VoidBoss
                && world != WorldId.VoidBoss)
            {
                HideGalaxyTravelPrompt();
                CloseGalaxyMap();
                VoidBoss.BuildGateTo(world);
                return;
            }
            // v550 (Jesse, 2026-12-25): route preview +
            // confirmation before travelling, as in
            // OnGalaxyTravelNormalSpace above.
            TargetLockSystem.GalaxySubDestination sub =
                galaxySubDestination;
            int solPlanet = galaxyTravelPromptSolPlanet;
            if (!ShowRouteConfirmIfNeeded(world, sub, solPlanet, true,
                delegate
                {
                    ProceedGalaxyTravelGates(world, sub, solPlanet,
                        false);
                },
                delegate
                {
                    ProceedGalaxyTravelGates(world, sub, solPlanet,
                        true);
                }))
            {
                ProceedGalaxyTravelGates(world, sub, solPlanet,
                    false);
            }
        }

        private void ProceedGalaxyTravelGates(WorldId world,
            TargetLockSystem.GalaxySubDestination sub, int solPlanet,
            bool autoTravel)
        {
            HideGalaxyTravelPrompt();
            CloseGalaxyMap();
            LeaveGarageForTravel();
            ClearGalaxyTravelHeldInput();
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            if (lockSystem != null)
            {
                if (solPlanet >= 0)
                {
                    lockSystem.BeginSolPlanetTravel(solPlanet, 1,
                        sub, autoTravel);
                }
                else
                {
                    lockSystem.BeginGateTrip(world, sub, autoTravel);
                }
            }
        }

        // v550 (Jesse, 2026-12-25): the route confirmation
        // gate for the two non-Khador Galaxy Map modes.
        // True = the dialog is showing (TRAVEL runs onYes,
        // CANCEL leaves the map + prompt open and nothing
        // travels); false = no confirmation needed (same-
        // world local trip, or the Khador-only Void Boss
        // system either way) and the caller proceeds at
        // once. A route-text failure also returns false —
        // travelling as before beats dead-ending the trip.
        private bool ShowRouteConfirmIfNeeded(WorldId world,
            TargetLockSystem.GalaxySubDestination sub,
            int solPlanet, bool useGates, System.Action onYes,
            System.Action onAuto = null)
        {
            WorldId target = solPlanet >= 0
                ? GalaxyTravel.SolPlanets[solPlanet].World : world;
            if (target == GameManager.CurrentWorld
                || target == WorldId.VoidBoss
                || GameManager.CurrentWorld == WorldId.VoidBoss)
            {
                return false;
            }
            string body;
            try
            {
                body = TargetLockSystem.BuildTravelRoutePreview(
                    target, useGates, sub);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] BuildTravelRoutePreview failed: "
                    + e.GetType().Name + ": " + e.Message);
                return false;
            }
            string title = "ROUTE TO "
                + (solPlanet >= 0
                    ? GalaxyTravel.SolPlanets[solPlanet].Name
                    : GalaxyTravel.DisplayName(world))
                + (useGates ? " — JUMP GATES" : " — NORMAL SPACE");
            if (useGates && onAuto != null)
            {
                // 2026-12-25 (Jesse): name the choice the
                // buttons offer, at the end of the route.
                body += "\n\nTRAVEL — fly the route and choose "
                    + "at every jumpgate yourself."
                    + "\nAUTO TRAVEL — the ship takes every "
                    + "gate on this route automatically, all "
                    + "the way to your destination.";
            }
            Transform routeParent = galaxyMapPicker != null
                ? galaxyMapPicker.transform.parent : null;
            ShowRouteConfirm(routeParent, title, body, onYes,
                useGates ? onAuto : null);
            return true;
        }

        private void OnGalaxyTravelKhador()
        {
            AudioManager.PlayClick();
            WorldId world = galaxyTravelPromptWorld;
            if (VoidBoss.AwaitingGateChoice
                && GameManager.CurrentWorld == WorldId.VoidBoss
                && world != WorldId.VoidBoss)
            {
                // Gate-build choice: not Khador travel, no
                // Energy Cells — no confirmation.
                HideGalaxyTravelPrompt();
                CloseGalaxyMap();
                VoidBoss.BuildGateTo(world);
                return;
            }
            // Build #417 (Jesse): confirm the Energy Cell cost
            // before the map closes or a garage is left — NO
            // leaves the prompt/map open. Not enough cells
            // refuses in place, like the picker row.
            TargetLockSystem.GalaxySubDestination sub =
                galaxySubDestination;
            int solPlanet = galaxyTravelPromptSolPlanet;
            TargetLockSystem.AutopilotDestination dest =
                TargetLockSystem.KhadorDestinationFor(world, sub);
            // Build #428 (Jesse): refusals show in the dialog
            // on top of the map, in place — the old toast hid
            // behind it (see KhadorRefusedInPlace).
            Transform khadorParent = galaxyMapPicker != null
                ? galaxyMapPicker.transform.parent : null;
            if (KhadorRefusedInPlace(khadorParent, dest))
            {
                return;
            }
            ShowKhadorConfirm(
                khadorParent,
                dest.Name,
                KahdorJump.EnergyCellCostFor(dest),
                delegate
                {
                    ProceedGalaxyTravelKhador(world, sub, solPlanet);
                });
        }

        private void ProceedGalaxyTravelKhador(WorldId world,
            TargetLockSystem.GalaxySubDestination sub, int solPlanet)
        {
            HideGalaxyTravelPrompt();
            CloseGalaxyMap();
            LeaveGarageForTravel();
            ClearGalaxyTravelHeldInput();
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            if (lockSystem != null)
            {
                if (solPlanet >= 0)
                {
                    lockSystem.BeginSolPlanetTravel(solPlanet, 2, sub);
                }
                else
                {
                    lockSystem.BeginKhadorTrip(world, sub);
                }
            }
            else
            {
                // Build #428 (Jesse): no lock system must not
                // silently swallow the confirmed trip (map
                // already closed) — jump directly, same
                // destination the confirmation quoted.
                KahdorJump.Ensure();
                if (KahdorJump.Instance != null)
                {
                    KahdorJump.Instance.BeginJump(
                        TargetLockSystem.KhadorDestinationFor(
                            world, sub));
                }
            }
        }

        // "No thanks" (build #295, Jesse's follow-up): dismiss
        // the prompt, travel nothing, leave the map open.
        private void OnGalaxyTravelNoThanks()
        {
            AudioManager.PlayClick();
            HideGalaxyTravelPrompt();
        }

        private void ClearGalaxyTravelHeldInput()
        {
            FireHeld = false;
            BrakeHeld = false;
            SetStopLatched(false);
            BoostHeld = false;
            DiveHeld = false;
            AscendHeld = false;
        }


        private void RebuildKahdorPickerRows(Vector3 fromPos)
        {
            // Build #404: virtualized — store the destinations,
            // size the content to the full list, bind only the
            // pooled visible rows. Every destination stays
            // reachable by scrolling; open cost no longer scales
            // with the 466-world row count.
            kahdorFromPos = fromPos;
            kahdorDestinations = null;
            kahdorFirstRow = -1;
            try
            {
                kahdorDestinations =
                    TargetLockSystem.GetKahdorDestinations();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] KAHDOR list failed: "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
                kahdorDestinations =
                    new List<TargetLockSystem.AutopilotDestination>();
            }
            EnsureKahdorRowPool();
            RectTransform contentRect =
                kahdorPickerContent as RectTransform;
            if (contentRect != null)
            {
                VerticalLayoutGroup layout =
                    kahdorPickerContent.GetComponent<VerticalLayoutGroup>();
                if (layout != null)
                {
                    layout.enabled = false;
                }
                ContentSizeFitter fitter =
                    kahdorPickerContent.GetComponent<ContentSizeFitter>();
                if (fitter != null)
                {
                    fitter.enabled = false;
                }
                contentRect.sizeDelta = new Vector2(0f,
                    8f + kahdorDestinations.Count * KahdorRowStride);
                contentRect.anchoredPosition = Vector2.zero;
            }
            if (kahdorPickerScroll != null)
            {
                kahdorPickerScroll.velocity = Vector2.zero;
            }
            RefreshKahdorRows(true);
        }

        private void EnsureKahdorRowPool()
        {
            // Drop any legacy per-destination rows once.
            for (int i = kahdorPickerContent.childCount - 1; i >= 0; i--)
            {
                GameObject child =
                    kahdorPickerContent.GetChild(i).gameObject;
                if (!kahdorRowPool.Contains(child))
                {
                    Destroy(child);
                }
            }
            while (kahdorRowPool.Count < KahdorRowPoolSize)
            {
                GameObject rowObj = new GameObject(
                    "KahdorRowPool_" + kahdorRowPool.Count);
                rowObj.transform.SetParent(kahdorPickerContent, false);
                RectTransform rowRect =
                    rowObj.AddComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.pivot = new Vector2(0.5f, 1f);
                Image rowImage = rowObj.AddComponent<Image>();
                rowImage.color = new Color(0.12f, 0.14f, 0.18f, 0.85f);
                rowImage.raycastTarget = true;
                Button rowButton = rowObj.AddComponent<Button>();
                ColorBlock colors = rowButton.colors;
                colors.normalColor = rowImage.color;
                colors.highlightedColor =
                    new Color(0.25f, 0.28f, 0.34f, 0.85f);
                colors.pressedColor =
                    new Color(0.85f, 0.55f, 0.10f, 0.90f);
                rowButton.colors = colors;
                Text rowText = CreateLabel(rowObj.transform, "", 20);
                RectTransform rowTextRect = rowText.rectTransform;
                rowTextRect.anchorMin = Vector2.zero;
                rowTextRect.anchorMax = Vector2.one;
                rowTextRect.offsetMin = new Vector2(12f, 0f);
                rowTextRect.offsetMax = new Vector2(-12f, 0f);
                rowText.alignment = TextAnchor.MiddleLeft;
                DestRowTapHandler tapHandler =
                    rowObj.AddComponent<DestRowTapHandler>();
                kahdorRowPool.Add(rowObj);
                kahdorRowPoolText.Add(rowText);
                kahdorRowPoolTap.Add(tapHandler);
            }
        }

        private void RefreshKahdorRows(bool force)
        {
            if (kahdorDestinations == null
                || kahdorPickerContent == null
                || kahdorRowPool.Count == 0)
            {
                return;
            }
            RectTransform contentRect =
                kahdorPickerContent as RectTransform;
            float scrollTop = contentRect != null
                ? contentRect.anchoredPosition.y : 0f;
            int count = kahdorDestinations.Count;
            int first = Mathf.Clamp(
                Mathf.FloorToInt((scrollTop - 4f) / KahdorRowStride) - 2,
                0, Mathf.Max(0, count - KahdorRowPoolSize));
            if (!force && first == kahdorFirstRow)
            {
                return;
            }
            kahdorFirstRow = first;
            for (int slot = 0; slot < kahdorRowPool.Count; slot++)
            {
                int index = first + slot;
                GameObject rowObj = kahdorRowPool[slot];
                if (index >= count)
                {
                    rowObj.SetActive(false);
                    continue;
                }
                rowObj.SetActive(true);
                RectTransform rowRect =
                    rowObj.GetComponent<RectTransform>();
                float y = 4f + index * KahdorRowStride;
                rowRect.offsetMin = new Vector2(4f, -(y + KahdorRowHeight));
                rowRect.offsetMax = new Vector2(-4f, -y);
                TargetLockSystem.AutopilotDestination dest =
                    kahdorDestinations[index];
                // Build #416 (Jesse): each row shows its
                // distance-priced Energy Cell cost, red when
                // the cells aboard cannot pay it.
                int cellCost = KahdorJump.EnergyCellCostFor(
                    dest, kahdorFromPos);
                kahdorRowPoolText[slot].text =
                    (dest.World != GameManager.CurrentWorld
                        ? dest.Name + " — "
                            + GalaxyTravel.DisplayName(dest.World)
                        : dest.Name + " — "
                            + Mathf.RoundToInt(Vector3.Distance(
                                dest.Position, kahdorFromPos))
                                .ToString("N0") + " m")
                    + " · " + cellCost
                    + (cellCost == 1 ? " CELL" : " CELLS");
                kahdorRowPoolText[slot].color =
                    KahdorJump.EnergyCellCount() >= cellCost
                        ? Color.white
                        : new Color(1f, 0.45f, 0.40f, 1f);
                TargetLockSystem.AutopilotDestination captured = dest;
                kahdorRowPoolTap[slot].onTap =
                    delegate { OnKahdorRowTapped(captured); };
            }
        }

        // A Kahdor row was tapped: close the popup, clear stale
        // held input (same block OnDestRowTapped uses — held input
        // would fight the flight's external input on the next
        // frame), and open the portal to that destination. The
        // jump toasts its own arrival ("Arrived — …"). Closing
        // the picker without choosing changes nothing (this runs
        // only on a row tap).
        // Build #367 (Jesse): picked from the station/garage
        // bottom bar, leave first (CloseGarage LEAVE path — the
        // flag is read BEFORE CloseKahdorPicker clears it), then
        // jump. A refused jump (already in progress) toasts with
        // the HUD back up, and the user can re-dock.
        private void OnKahdorRowTapped(TargetLockSystem.AutopilotDestination dest)
        {
            AudioManager.PlayClick();
            // Build #416 (Jesse): not enough Energy Cells for
            // this distance, no jump — refuse in place: the
            // picker stays open and a garage pick does NOT
            // leave the garage, so Energy Cells can be bought
            // in Trading right there (every hangar stocks them).
            // Build #428 (Jesse): visible in-place refusals,
            // same as the Galaxy Map (see KhadorRefusedInPlace).
            Transform khadorParent = kahdorPickerObj != null
                ? kahdorPickerObj.transform.parent : null;
            if (KhadorRefusedInPlace(khadorParent, dest))
            {
                return;
            }
            // Build #417 (Jesse): confirm the Energy Cell cost
            // before the picker closes or a garage is left —
            // NO leaves everything exactly as it was.
            TargetLockSystem.AutopilotDestination capturedDest = dest;
            ShowKhadorConfirm(
                khadorParent,
                dest.Name
                    + (dest.World != GameManager.CurrentWorld
                        ? " — " + GalaxyTravel.DisplayName(dest.World)
                        : ""),
                KahdorJump.EnergyCellCostFor(dest),
                delegate { ProceedKahdorRowTapped(capturedDest); });
        }

        private void ProceedKahdorRowTapped(
            TargetLockSystem.AutopilotDestination dest)
        {
            bool fromGarage = kahdorPickerFromGarage;
            CloseKahdorPicker();
            FireHeld = false;
            BrakeHeld = false;
            SetStopLatched(false);
            BoostHeld = false;
            DiveHeld = false;
            AscendHeld = false;
            if (fromGarage)
            {
                LeaveGarageForTravel();
            }
            KahdorJump.Ensure();
            if (KahdorJump.Instance != null)
            {
                KahdorJump.Instance.BeginJump(dest);
            }
        }

        // 2026-12-01 (Jesse): DOCK tap — dock at a hangar
        // (TargetLockSystem.DockNearestGarage). Closes the DEST
        // picker first (same as AUTO: a picker left open would
        // offer a second, stale choice) and clears stale held
        // input (same block OnDestRowTapped uses: held input
        // would kill the fresh autopilot engagement the next
        // frame through the "any input disengages" guard).
        private void OnDockTapped()
        {
            AudioManager.PlayClick();
            CloseDestPicker();
            CloseKahdorPicker();
            FireHeld = false;
            BrakeHeld = false;
            SetStopLatched(false);
            BoostHeld = false;
            DiveHeld = false;
            AscendHeld = false;
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            // 2026-12-04 (build #93 — Jesse: DOCK should drive to
            // the hangar opening): a grounded driver gets the
            // doorway route below; anything else (flying, diving,
            // space, underground) keeps the old DockNearestGarage
            // path, unchanged.
            if (TryDockDriveToNearestGarage())
            {
                return;
            }
            if (lockSystem != null)
            {
                lockSystem.DockNearestGarage();
            }
        }

        /// <summary>
        /// 2026-12-04 (build #93 — Jesse: DOCK should drive to the
        /// hangar opening): the driving DOCK path. Grounded on land
        /// in the current world only — flying, diving, space and
        /// underground return false and keep DockNearestGarage's
        /// own routing. Picks the nearest drive-to garage (a land
        /// town in this world, on the land rect — the rig, sky and
        /// water stations are not drivable, so they never qualify),
        /// then either docks right there if the vehicle is already
        /// inside its zone and down on the pad, or engages the
        /// existing grounded autopilot on [doorway approach point,
        /// pad] so the drive goes around to the opening and straight
        /// through it. The arrival stamp + IsReadyToDock open the
        /// garage on arrival, exactly like an autopilot arrival —
        /// an explicit DOCK tap docks regardless of the AUTODOCK
        /// toggle. True when this path handled the tap (engaged or
        /// docked); false when it does not apply, so the caller
        /// falls back to DockNearestGarage.
        /// </summary>
        private bool TryDockDriveToNearestGarage()
        {
            if (GameManager.Instance == null)
            {
                return false;
            }
            VehicleController controller = GameManager.Instance.PlayerVehicle;
            if (controller == null || controller.Health <= 0f)
            {
                return false;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return false;
            }
            if (controller.IsFlying || controller.IsDiving
                || JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return false;
            }
            Vector3 myPos = controller.transform.position;
            GarageZone nearest = null;
            float nearestDist = float.MaxValue;
            GarageZone[] zones = FindObjectsByType<GarageZone>(FindObjectsSortMode.None);
            for (int i = 0; i < zones.Length; i++)
            {
                GarageZone zone = zones[i];
                if (zone == null || !zone.IsDriveToGarage)
                {
                    continue;
                }
                Vector3 pos = zone.transform.position;
                if (WorldData.WorldForX(pos.x) != GameManager.CurrentWorld)
                {
                    continue;
                }
                if (OceanBuilder.IsOutsideLandRect(pos))
                {
                    continue;
                }
                float d = Vector3.Distance(pos, myPos);
                if (d < nearestDist)
                {
                    nearestDist = d;
                    nearest = zone;
                }
            }
            if (nearest == null)
            {
                return false;
            }
            // In place: the nearest garage's dock radius already
            // contains the vehicle, and it is down on the pad
            // (IsReadyToDock — the same gate ShouldAutoDock uses,
            // so DOCK never opens the garage mid-air). Dock right
            // there, the same as DockNearestGarage's in-place branch.
            // Build #398: in-place reach follows hull size.
            if (nearestDist <= nearest.CaptureRadiusFor(controller)
                && controller.IsReadyToDock)
            {
                // Build #363: only toast DOCKED when DockNow
                // actually docked (it can refuse, e.g. the
                // first-time Kaamo dock lock).
                if (nearest.DockNow() && HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("DOCKED — " + nearest.Town, 2f);
                }
                return true;
            }
            Vector3[] waypoints = new Vector3[]
            {
                nearest.DockApproachPoint(),
                nearest.transform.position
            };
            controller.EngageAutopilot(waypoints,
                nearest.CaptureRadiusFor(controller), -1, true, true);
            if (!controller.IsAutopilotActive)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return false;
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("DOCKING — " + nearest.Town, 1.5f);
            }
            return true;
        }

        // 2026-11-30 (Jesse): FREEZE tap — photo mode / action freeze
        // (GoF2-style). PhotoMode guards the entry (not over the pause
        // menu / garage / dialogue / main menu, needs a player vehicle).
        private void OnFreezeTapped()
        {
            AudioManager.PlayClick();
            PhotoMode.Instance.Enter();
        }

        // 2026-12-01 (Jesse): buttons must contain their labels —
        // screenshot 212: AUTODOCK / SELF DESTRUCT / FREEZE /
        // TARGET / MISSILE text spilled past the disc / strip.
        // Root cause: the label is one word wider than its
        // fixed-size button, and the round centre sprite's visible
        // disc is only 0.88x the button size (the outer 12% is the
        // steel ring), so even a label that "fits" the rect touches
        // the ring. FitButtonToLabel measures the label's real
        // preferred width with the runtime font and widens the
        // button to fit it — the text is never shrunk to force a
        // fit. Growth is horizontal only (height never changes, so
        // no vertical layout moves); a square button that grows
        // wider than tall swaps to the GoF2 strip pair (same style
        // family). maxWidth is the column's hard cap: the widest
        // the button may grow while keeping ~10 px clear of its
        // neighbours. If the label still needs more than the cap,
        // the button stops at the cap and warns — an overlap is
        // never shipped silently.
        // 2026-12-02 (Jesse): every gameplay button is at least
        // BRAKE-sized. BRAKE as built is 83.8 px wide (its 20 pt
        // label is 67.8 px, +16 pad) x 80 px tall, so the floor is
        // 84x80 — a button is never smaller than BRAKE in either
        // dimension, and a button whose label needs more keeps
        // growing past the floor (the floor is a minimum, not a
        // cap; the label-fit cap is raised to at least the floor).
        // The floor also fixes the height, so the old wide strips
        // (AUTO FIRE 90x36, TARGET 72x36, SELF-DESTRUCT 80x64
        // ...) are ~square now — the style follows the final
        // shape: a real pill only when clearly wider than tall
        // (1.3x), otherwise the round pair (the 2:1 strip sprite
        // would squash at 84x80 — elliptical corners, ring
        // thicker top/bottom than sides).
        private const float ButtonLabelPad = 16f;
        private const float StripLabelPad = 12f;
        private const float MinButtonWidth = 84f;
        private const float MinButtonHeight = 80f;

        private static void FitButtonToLabel(GameObject buttonRoot, float maxWidth, float padX)
        {
            if (buttonRoot == null)
            {
                return;
            }
            Text label = buttonRoot.GetComponentInChildren<Text>();
            RectTransform rect = buttonRoot.GetComponent<RectTransform>();
            if (label == null || rect == null)
            {
                return;
            }
            float textW = label.preferredWidth;
            if (textW <= 0f)
            {
                return;
            }
            // The floor beats the cap: a label-fit cap below the
            // BRAKE size (DEST / DOCK / TARGET cap 76) must not
            // hold a button under the minimum.
            float cap = Mathf.Max(maxWidth, MinButtonWidth);
            bool isStrip = rect.sizeDelta.x > rect.sizeDelta.y + 0.5f;
            float fillW = isStrip ? rect.sizeDelta.x - 8f : rect.sizeDelta.x * 0.88f;
            float need = textW + padX;
            float newW = rect.sizeDelta.x;
            if (need > fillW)
            {
                // Grow only, never shrink: a button that already
                // fits stays exactly as built (shrinking the width
                // of a round button would stretch its disc into an
                // ellipse). maxWidth caps the growth.
                newW = Mathf.Min(need, cap);
            }
            newW = Mathf.Max(newW, MinButtonWidth);
            float newH = Mathf.Max(rect.sizeDelta.y, MinButtonHeight);
            if (newW != rect.sizeDelta.x || newH != rect.sizeDelta.y)
            {
                rect.sizeDelta = new Vector2(newW, newH);
            }
            // Style follows the final shape, not the build-time
            // one: a strip button that the floor made ~square
            // goes back to the round pair.
            bool finalStrip = newW > newH * 1.3f;
            if (finalStrip)
            {
                GoF2RoundButtonStyle.SetStrip(buttonRoot);
            }
            else
            {
                GoF2RoundButtonStyle.SetRound(buttonRoot);
            }
            fillW = finalStrip ? newW - 8f : newW * 0.88f;
            if (textW > fillW - 4f)
            {
                Debug.LogWarning("[MobileControls] Button '" + buttonRoot.name
                    + "' label '" + label.text + "' is " + textW.ToString("F1")
                    + " px wide in a " + newW.ToString("F1")
                    + " px button (cap " + cap.ToString("F1")
                    + " px) — text touches the ring; neighbours leave no room to grow it further.");
            }
        }

        private GameObject CreateHoldButton(string name, string label, float size,
            Color color, int fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(canvasObj.transform, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            // 2026-12-01 (Jesse): GoF2-style round button — tinted
            // centre + baked-steel ring child (GoF2RoundButtonStyle).
            image.sprite = GoF2RoundButtonStyle.Centre;
            GoF2RoundButtonStyle.AddRing(go);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            Text labelText = CreateLabel(go.transform, label, fontSize);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            FitButtonToLabel(go, 120f, ButtonLabelPad);
            schemeStyledButtons.Add(go); // v581 scheme styles
            return go;
        }

        private Button CreateTapButton(string name, string label, float size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(canvasObj.transform, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.18f, 0.80f);
            // 2026-12-01 (Jesse): GoF2-style round button — tinted
            // centre + baked-steel ring child (GoF2RoundButtonStyle).
            // The ColorBlock tints still drive states; the ring stays steel.
            image.sprite = GoF2RoundButtonStyle.Centre;
            GoF2RoundButtonStyle.AddRing(go);
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            Text labelText = CreateLabel(go.transform, label, 18);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            FitButtonToLabel(go, 120f, ButtonLabelPad);
            schemeStyledButtons.Add(go); // v581 scheme styles
            return button;
        }

        // 2026-12-04 (build #97, Jesse): creative button looks —
        // every gameplay button keeps its dark semi-transparent
        // fill but gets its own coloured rim, so each button
        // reads at a glance (spec: layout_v2.md, approved
        // preview hud_new_layout_preview.png). The rim is the
        // baked-steel ring child (GoF2RoundButtonStyle.AddRing)
        // tinted by its Image colour — the steel gradient
        // multiplied by the rim colour reads as that colour.
        // The centre fill and every state recolour are untouched
        // (ColorBlock targets the root Image only). STOP is a
        // red octagon and SELF DESTRUCT gets a yellow/black
        // hazard ring instead — both sprites are built
        // procedurally here, same pattern as
        // GoF2RoundButtonStyle (Texture2D -> Sprite, cached, no
        // art assets). Rim colours (Unity, 0..1):
        private static readonly Color RimGold = new Color(1.00f, 0.78f, 0.24f);
        private static readonly Color RimCyan = new Color(0.31f, 0.78f, 1.00f);
        private static readonly Color RimViolet = new Color(0.67f, 0.39f, 1.00f);
        private static readonly Color RimRed = new Color(1.00f, 0.35f, 0.35f);
        private static readonly Color RimTeal = new Color(0.24f, 0.78f, 0.67f);
        private static readonly Color RimLightBlue = new Color(0.55f, 0.71f, 1.00f);
        private static readonly Color RimAmber = new Color(1.00f, 0.67f, 0.24f);
        private static readonly Color RimOrange = new Color(1.00f, 0.55f, 0.16f);
        private static readonly Color RimSlate = new Color(0.59f, 0.63f, 0.71f);
        private static readonly Color RimLime = new Color(0.43f, 0.86f, 0.35f);
        private static readonly Color RimSkyBlue = new Color(0.35f, 0.71f, 1.00f);
        private static readonly Color RimIndigo = new Color(0.55f, 0.43f, 1.00f);
        private static readonly Color RimRedOrange = new Color(1.00f, 0.43f, 0.20f);
        private static readonly Color RimTealBright = new Color(0.24f, 0.82f, 0.78f);
        private static readonly Color RimOrangeRed = new Color(1.00f, 0.47f, 0.24f);
        private static readonly Color RimMapBlue = new Color(0.35f, 0.63f, 1.00f);
        private static readonly Color RimIceBlue = new Color(0.55f, 0.86f, 1.00f);

        /// <summary>Tints a button's baked-steel ring child to a
        /// rim colour. The ring is a separate child Image
        /// ("Ring"), so the button's fill colour and ColorBlock
        /// states are untouched. The fit swaps the ring sprite,
        /// not its colour, so this holds wherever it is called
        /// after the button is built — call it right after the
        /// button's FitButtonToLabel for clarity.</summary>
        private static void SetRimColor(GameObject buttonRoot, Color rim)
        {
            if (buttonRoot == null)
            {
                return;
            }
            Transform ringTransform = buttonRoot.transform.Find("Ring");
            if (ringTransform == null)
            {
                return;
            }
            Image ringImage = ringTransform.GetComponent<Image>();
            if (ringImage != null)
            {
                ringImage.color = rim;
            }
        }

        private static Sprite whitePixelSprite;

        private static Sprite WhitePixelSprite()
        {
            if (whitePixelSprite != null)
            {
                return whitePixelSprite;
            }
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSave;
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return whitePixelSprite;
        }

        /// <summary>Adds four crosshair tick bars (N/E/S/W) on a
        /// button's ring, in the rim colour — the LOCK / TARGET
        /// look. Each tick is a thin bar centred on the ring at
        /// the edge midpoint; raycastTarget is false so touches
        /// still hit the button.</summary>
        private static void AddCrosshairTicks(GameObject buttonRoot, Color tickColor)
        {
            if (buttonRoot == null)
            {
                return;
            }
            Sprite pixel = WhitePixelSprite();
            Vector2[] anchors =
            {
                new Vector2(0.5f, 1f), new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0f), new Vector2(0f, 0.5f),
            };
            Vector2[] sizes =
            {
                new Vector2(4f, 12f), new Vector2(12f, 4f),
                new Vector2(4f, 12f), new Vector2(12f, 4f),
            };
            for (int i = 0; i < 4; i++)
            {
                GameObject tickObj = new GameObject("CrosshairTick");
                tickObj.transform.SetParent(buttonRoot.transform, false);
                Image tickImage = tickObj.AddComponent<Image>();
                tickImage.sprite = pixel;
                tickImage.color = tickColor;
                tickImage.raycastTarget = false;
                RectTransform tickRect = tickObj.GetComponent<RectTransform>();
                tickRect.anchorMin = anchors[i];
                tickRect.anchorMax = anchors[i];
                tickRect.anchoredPosition = Vector2.zero;
                tickRect.sizeDelta = sizes[i];
            }
        }

        /// <summary>Regular-octagon metric, flat top/bottom
        /// (stop-sign orientation): vertices at 22.5 + k*45
        /// degrees. Returns s in [0, 1] on the octagon (1 =
        /// edge), measured against the apothem, so the same
        /// radial math as the round buttons applies with
        /// r = s * 0.5 (the octagon's outer edge is r = 0.5,
        /// like the disc's).</summary>
        private static float OctagonMetric(float dx, float dy)
        {
            float apothem = 0.5f * 0.9238795f; // cos(22.5 deg) * R
            float max = 0f;
            for (int k = 0; k < 8; k++)
            {
                float a = (22.5f + k * 45f) * Mathf.Deg2Rad;
                float dot = dx * Mathf.Cos(a) + dy * Mathf.Sin(a);
                if (dot > max)
                {
                    max = dot;
                }
            }
            return max / apothem;
        }

        private static Texture2D NewStyleTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.DontSave;
            return tex;
        }

        /// <summary>Octagon centre (luminance, like
        /// GoF2RoundButtonStyle's round Centre): radial glow +
        /// gloss inside the octagon, transparent outside. The
        /// button's Image colour supplies the fill (STOP's red).</summary>
        private static Texture2D BuildOctagonCentre()
        {
            int s = 256;
            Texture2D tex = NewStyleTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                float py = y + 0.5f;
                float t = py / s; // 0 bottom, 1 top
                for (int x = 0; x < s; x++)
                {
                    float pix = x + 0.5f;
                    float dx = (pix - c) / c;
                    float dy = (py - c) / c;
                    float r = OctagonMetric(dx, dy) * 0.5f;
                    if (r > 0.44f)
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((0.44f - r) / 0.012f);
                    float g = Mathf.Max(1f - (r / 0.44f) * (r / 0.44f), 0f);
                    float lum = Mathf.Lerp(0.42f, 0.80f, g);
                    lum += 0.16f * Mathf.SmoothStep(0.55f, 1f, t);
                    lum = Mathf.Clamp01(lum);
                    px[y * s + x] = new Color(lum, lum, lum, 0.85f * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Octagon ring (white, like a stop sign's
        /// border): a white band on the octagon's edge, with a
        /// slight top-bright gradient so it reads as a rim.</summary>
        private static Texture2D BuildOctagonRing()
        {
            int s = 256;
            Texture2D tex = NewStyleTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                float py = y + 0.5f;
                float t = py / s;
                for (int x = 0; x < s; x++)
                {
                    float pix = x + 0.5f;
                    float dx = (pix - c) / c;
                    float dy = (py - c) / c;
                    float r = OctagonMetric(dx, dy) * 0.5f;
                    if (r > 0.5f || r < 0.44f - 0.012f)
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((0.5f - r) / 0.012f);
                    float band = Mathf.SmoothStep(0.44f - 0.012f, 0.44f + 0.004f, r)
                        * (1f - Mathf.SmoothStep(0.5f - 0.008f, 0.5f, r));
                    Color col = Color.Lerp(new Color(0.82f, 0.85f, 0.90f), Color.white, t);
                    px[y * s + x] = new Color(col.r, col.g, col.b, band * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Hazard ring (SELF DESTRUCT): 16 angular
        /// segments alternating safety yellow and black, on the
        /// round ring band. The ring child keeps its white
        /// colour — the texture carries the colours.</summary>
        private static Texture2D BuildHazardRing()
        {
            int s = 256;
            Texture2D tex = NewStyleTexture(s, s);
            Color[] px = new Color[s * s];
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                float py = y + 0.5f;
                for (int x = 0; x < s; x++)
                {
                    float pix = x + 0.5f;
                    float dx = (pix - c) / c;
                    float dy = (py - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.5f || r < 0.44f - 0.012f)
                    {
                        px[y * s + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float aa = Mathf.Clamp01((0.5f - r) / 0.012f);
                    float band = Mathf.SmoothStep(0.44f - 0.012f, 0.44f + 0.004f, r)
                        * (1f - Mathf.SmoothStep(0.5f - 0.008f, 0.5f, r));
                    float angle = Mathf.Atan2(dy, dx);
                    int seg = Mathf.FloorToInt((angle + Mathf.PI) / (Mathf.PI * 2f / 16f));
                    Color col = (seg % 2 == 0)
                        ? new Color(1f, 0.80f, 0f)
                        : new Color(0.05f, 0.05f, 0.05f);
                    px[y * s + x] = new Color(col.r, col.g, col.b, band * aa);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Sprite octagonCentreSprite;
        private static Sprite octagonRingSprite;
        private static Sprite hazardRingSprite;

        private static Sprite OctagonCentreSprite()
        {
            if (octagonCentreSprite == null)
            {
                Texture2D tex = BuildOctagonCentre();
                octagonCentreSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            return octagonCentreSprite;
        }

        private static Sprite OctagonRingSprite()
        {
            if (octagonRingSprite == null)
            {
                Texture2D tex = BuildOctagonRing();
                octagonRingSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            return octagonRingSprite;
        }

        private static Sprite HazardRingSprite()
        {
            if (hazardRingSprite == null)
            {
                Texture2D tex = BuildHazardRing();
                hazardRingSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            }
            return hazardRingSprite;
        }

        /// <summary>Turns a round tap button into the red STOP
        /// octagon: the centre sprite becomes an octagon disc
        /// (the button's Image colour — StopIdle/Active red —
        /// supplies the red fill, same as the round Centre) and
        /// the ring child becomes a white octagon outline. Call
        /// AFTER the button's final FitButtonToLabel — the fit
        /// swaps sprites by shape and would undo this.</summary>
        private static void SetOctagonStop(GameObject buttonRoot)
        {
            if (buttonRoot == null)
            {
                return;
            }
            Image centreImage = buttonRoot.GetComponent<Image>();
            if (centreImage != null)
            {
                centreImage.sprite = OctagonCentreSprite();
            }
            Transform ringTransform = buttonRoot.transform.Find("Ring");
            if (ringTransform != null)
            {
                Image ringImage = ringTransform.GetComponent<Image>();
                if (ringImage != null)
                {
                    ringImage.sprite = OctagonRingSprite();
                    ringImage.color = Color.white;
                }
            }
        }

        /// <summary>Swaps a button's steel ring for the
        /// yellow/black segmented hazard ring (SELF DESTRUCT).
        /// Call AFTER the button's final FitButtonToLabel.</summary>
        private static void SetHazardRing(GameObject buttonRoot)
        {
            if (buttonRoot == null)
            {
                return;
            }
            Transform ringTransform = buttonRoot.transform.Find("Ring");
            if (ringTransform == null)
            {
                return;
            }
            Image ringImage = ringTransform.GetComponent<Image>();
            if (ringImage != null)
            {
                ringImage.sprite = HazardRingSprite();
                ringImage.color = Color.white;
            }
        }

        // 2026-12-03 (build #82 — Jesse: aerobatic + ground-stunt
        // radials): one option in a radial grid. Label widths were
        // measured with Liberation Sans = Arial metrics (the same
        // method hud_layout_check.py uses): every option fits its
        // fixed 96x80 button (round fill 84.5 px, rule textW <=
        // fill - 4 = 80.5 px). Two-line labels split long names
        // (CUBAN/EIGHT, HAMMER/HEAD, FALLING/LEAF, ROCKFORD/TURN,
        // TWO-WHEEL/SKIING, WALL OF/DEATH, FIREWALL/RUNS,
        // KNIFE/EDGE, IMMEL/MANN, BOOTLEG/TURN); CORKSCREW is
        // 10pt single-line (79.3 px at 12pt), CONTROLLED
        // ROLLOVERS 10pt two-line (82.0 px at 12pt),
        // TWO-WHEEL SKIING 11pt two-line (74.7 px at 12pt).
        private struct ManeuverOptionDef
        {
            public string Label;
            public int FontSize;
            public float Cx;
            public float Cy;
            public SpecialManeuver Kind;
        }

        // 2026-12-03 (build #82): builds the six radial option
        // grids + the tap-outside blocker. Called once at the end
        // of BuildUI (after every other canvas child, so the
        // options sit on top). Options start hidden; the blocker
        // is built FIRST so the options (built after) sit above
        // it and stay tappable. The mains are built earlier, so
        // the blocker covers them while a radial is open — a tap
        // on a main then closes the radial through the blocker,
        // which is exactly what "tap main again" does.
        // 2026-12-05 (build #134 — Jesse: space stunts): the
        // SPACE STUNT A / B grids are built here like the others,
        // but their mains live in build #135 (the one shared
        // stunt pair) — these grids are opened through the
        // public OpenSpaceStuntRadialA / OpenSpaceStuntRadialB
        // methods, not by any button in this build.
        private void BuildManeuverRadials()
        {
            BuildManeuverBlocker();
            airRollAOptions = BuildManeuverOptionGrid(RadialAirA, new ManeuverOptionDef[]
            {
                // AIR ROLL A — the roll family (4x2 grid, rows
                // cy 340/250, columns cx 304/410/516/622,
                // centre (463,295); 10 px gaps). The grid sits
                // 69 px right of the main's column: the GoF2
                // scheme moves BRAKE to (204,340) and a left
                // column at 235 would cover it — 304 puts the
                // left edge at 256, 10 px clear of BRAKE's right
                // edge (246).
                new ManeuverOptionDef { Label = "BARREL", FontSize = 12, Cx = 304f, Cy = 340f, Kind = SpecialManeuver.Barrel },
                new ManeuverOptionDef { Label = "AILERON", FontSize = 12, Cx = 410f, Cy = 340f, Kind = SpecialManeuver.Aileron },
                new ManeuverOptionDef { Label = "RUADE", FontSize = 12, Cx = 516f, Cy = 340f, Kind = SpecialManeuver.Ruade },
                new ManeuverOptionDef { Label = "CORKSCREW", FontSize = 10, Cx = 622f, Cy = 340f, Kind = SpecialManeuver.Corkscrew },
                new ManeuverOptionDef { Label = "SNAP ROLL", FontSize = 12, Cx = 304f, Cy = 250f, Kind = SpecialManeuver.SnapRoll },
                new ManeuverOptionDef { Label = "KNIFE\nEDGE", FontSize = 12, Cx = 410f, Cy = 250f, Kind = SpecialManeuver.KnifeEdge },
                new ManeuverOptionDef { Label = "SPIN", FontSize = 12, Cx = 516f, Cy = 250f, Kind = SpecialManeuver.Spin },
                new ManeuverOptionDef { Label = "LOMCEVAK", FontSize = 12, Cx = 622f, Cy = 250f, Kind = SpecialManeuver.Lomcevak },
            });
            airRollBOptions = BuildManeuverOptionGrid(RadialAirB, new ManeuverOptionDef[]
            {
                // AIR ROLL B — loops, turns & stalls (4x2 grid,
                // rows cy 340/250, columns cx 331/437/543/649,
                // centre (490,295); 10 px gaps).
                new ManeuverOptionDef { Label = "LOOP", FontSize = 12, Cx = 331f, Cy = 340f, Kind = SpecialManeuver.Loop },
                new ManeuverOptionDef { Label = "CUBAN\nEIGHT", FontSize = 12, Cx = 437f, Cy = 340f, Kind = SpecialManeuver.CubanEight },
                new ManeuverOptionDef { Label = "HAMMER\nHEAD", FontSize = 12, Cx = 543f, Cy = 340f, Kind = SpecialManeuver.Hammerhead },
                new ManeuverOptionDef { Label = "IMMEL\nMANN", FontSize = 12, Cx = 649f, Cy = 340f, Kind = SpecialManeuver.Immelmann },
                new ManeuverOptionDef { Label = "SPLIT S", FontSize = 12, Cx = 331f, Cy = 250f, Kind = SpecialManeuver.SplitS },
                new ManeuverOptionDef { Label = "FALLING\nLEAF", FontSize = 12, Cx = 437f, Cy = 250f, Kind = SpecialManeuver.FallingLeaf },
                new ManeuverOptionDef { Label = "TAILSLIDE", FontSize = 12, Cx = 543f, Cy = 250f, Kind = SpecialManeuver.Tailslide },
                new ManeuverOptionDef { Label = "U-TURN", FontSize = 12, Cx = 649f, Cy = 250f, Kind = SpecialManeuver.UTurn },
            });
            groundRollAOptions = BuildManeuverOptionGrid(RadialGroundA, new ManeuverOptionDef[]
            {
                // GROUND ROLL A — Turns and Slides (3+2: top row
                // cy 340 cx 304/410/516, bottom row cy 250 cx
                // 357/463; 10 px gaps). Shifted 90 px right of
                // the first design (214/320/426, 267/373) for
                // the same GoF2 BRAKE reason as AIR ROLL A (see
                // above) — DRIFTING at 214 would have covered
                // BRAKE at (204,340); 304 puts its left edge at
                // 256, 10 px clear.
                new ManeuverOptionDef { Label = "DRIFTING", FontSize = 12, Cx = 304f, Cy = 340f, Kind = SpecialManeuver.Drifting },
                new ManeuverOptionDef { Label = "DONUTS", FontSize = 12, Cx = 410f, Cy = 340f, Kind = SpecialManeuver.Donuts },
                new ManeuverOptionDef { Label = "J-TURN", FontSize = 12, Cx = 516f, Cy = 340f, Kind = SpecialManeuver.JTurn },
                new ManeuverOptionDef { Label = "ROCKFORD\nTURN", FontSize = 12, Cx = 357f, Cy = 250f, Kind = SpecialManeuver.RockfordTurn },
                new ManeuverOptionDef { Label = "BOOTLEG\nTURN", FontSize = 12, Cx = 463f, Cy = 250f, Kind = SpecialManeuver.BootlegTurn },
            });
            groundRollBOptions = BuildManeuverOptionGrid(RadialGroundB, new ManeuverOptionDef[]
            {
                // GROUND ROLL B — Balance and Specialty (3+2:
                // top row cy 340 cx 354/460/566, bottom row cy
                // 250 cx 407/513; 10 px gaps).
                new ManeuverOptionDef { Label = "TWO-WHEEL\nSKIING", FontSize = 11, Cx = 354f, Cy = 340f, Kind = SpecialManeuver.TwoWheelSkiing },
                new ManeuverOptionDef { Label = "WHEELIES", FontSize = 12, Cx = 460f, Cy = 340f, Kind = SpecialManeuver.Wheelies },
                new ManeuverOptionDef { Label = "FIREWALL\nRUNS", FontSize = 12, Cx = 566f, Cy = 340f, Kind = SpecialManeuver.FirewallRuns },
                new ManeuverOptionDef { Label = "WALL OF\nDEATH", FontSize = 12, Cx = 407f, Cy = 250f, Kind = SpecialManeuver.WallOfDeath },
                new ManeuverOptionDef { Label = "CONTROLLED\nROLLOVERS", FontSize = 10, Cx = 513f, Cy = 250f, Kind = SpecialManeuver.ControlledRollovers },
            });
            spaceRollAOptions = BuildManeuverOptionGrid(RadialSpaceA, new ManeuverOptionDef[]
            {
                // SPACE STUNT A — orbital mechanics (4x1 row,
                // cy 340, columns cx 304/410/516/622 — the AIR
                // ROLL A top row; the grids are modal, so the
                // radar-panel overlap while open is exempt, the
                // same as every other radial). Order matches
                // SpaceAOptionKinds above (the verifier checks).
                new ManeuverOptionDef { Label = "GRAVITY\nSLINGSHOT", FontSize = 12, Cx = 304f, Cy = 340f, Kind = SpecialManeuver.GravitySlingshot },
                new ManeuverOptionDef { Label = "RETRO\nFLIP-BURN", FontSize = 12, Cx = 410f, Cy = 340f, Kind = SpecialManeuver.RetrogradeFlipBurn },
                new ManeuverOptionDef { Label = "AEROBRAKE", FontSize = 12, Cx = 516f, Cy = 340f, Kind = SpecialManeuver.Aerobrake },
                new ManeuverOptionDef { Label = "DIVE TO\nORBIT", FontSize = 12, Cx = 622f, Cy = 340f, Kind = SpecialManeuver.DiveToOrbit },
            });
            spaceRollBOptions = BuildManeuverOptionGrid(RadialSpaceB, new ManeuverOptionDef[]
            {
                // SPACE STUNT B — zero-G handling (4x1 row,
                // cy 340, columns cx 331/437/543/649 — the AIR
                // ROLL B top row; build #158 adds U-TURN at
                // cx 649, the row's free fourth column).
                // Order matches SpaceBOptionKinds above.
                new ManeuverOptionDef { Label = "ZERO-G\nBARREL", FontSize = 12, Cx = 331f, Cy = 340f, Kind = SpecialManeuver.ZeroGBarrelRoll },
                new ManeuverOptionDef { Label = "SNAP TURN", FontSize = 12, Cx = 437f, Cy = 340f, Kind = SpecialManeuver.SnapTurn },
                new ManeuverOptionDef { Label = "BOOST\nDRIFT", FontSize = 12, Cx = 543f, Cy = 340f, Kind = SpecialManeuver.BoostDrift },
                new ManeuverOptionDef { Label = "U-TURN", FontSize = 12, Cx = 649f, Cy = 340f, Kind = SpecialManeuver.SpaceUTurn },
            });
            waterRollAOptions = BuildManeuverOptionGrid(RadialWaterA, new ManeuverOptionDef[]
            {
                // WATER STUNT A — surface and entry (3x1 row,
                // cy 430, columns cx 410/516/622). The row sits
                // 10 px above the sonar scope panel (ends y 380)
                // and 22 px right of ASCEND (ends x 340) — the
                // only free row while diving, since the air /
                // ground / space grids at cy 340/250 sit on the
                // sonar panel. The row continues the DIVE /
                // ASCEND row (same cy 430) to the right. Order
                // matches WaterAOptionKinds above (the verifier
                // checks). HYDROPLANE is 11pt: 82.7 px at 12pt
                // is over the 80.5 px ring limit, 75.8 px at
                // 11pt fits.
                new ManeuverOptionDef { Label = "HYDROPLANE", FontSize = 11, Cx = 410f, Cy = 430f, Kind = SpecialManeuver.Hydroplane },
                new ManeuverOptionDef { Label = "PLUNGE", FontSize = 12, Cx = 516f, Cy = 430f, Kind = SpecialManeuver.Plunge },
                new ManeuverOptionDef { Label = "NOSE DIVE", FontSize = 12, Cx = 622f, Cy = 430f, Kind = SpecialManeuver.NoseDive },
            });
            waterRollBOptions = BuildManeuverOptionGrid(RadialWaterB, new ManeuverOptionDef[]
            {
                // WATER STUNT B — submerged (3x1 row, cy 430,
                // columns cx 410/516/622 — the same row as A;
                // the grids are modal, only one is open at a
                // time). Order matches WaterBOptionKinds above.
                // BOTTOM DRIVE and BALLAST BLOW are two-line
                // (91.3 / 91.4 px single-line at 12pt is over
                // the limit; the wider lines are 51.3 / 52.7 px).
                new ManeuverOptionDef { Label = "BOTTOM\nDRIVE", FontSize = 12, Cx = 410f, Cy = 430f, Kind = SpecialManeuver.BottomDrive },
                new ManeuverOptionDef { Label = "BREACH", FontSize = 12, Cx = 516f, Cy = 430f, Kind = SpecialManeuver.Breach },
                new ManeuverOptionDef { Label = "BALLAST\nBLOW", FontSize = 12, Cx = 622f, Cy = 430f, Kind = SpecialManeuver.BallastBlow },
            });
        }

        private Button[] BuildManeuverOptionGrid(int radial, ManeuverOptionDef[] defs)
        {
            Button[] options = new Button[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                ManeuverOptionDef def = defs[i];
                options[i] = CreateManeuverOptionButton(radial, def);
            }
            return options;
        }

        // 2026-12-03 (build #82): one radial option button —
        // fixed 96x80 (never grown: growing one would break the
        // grid), same GoF2 round style as the mains, label at the
        // def's font size. A label that overflows logs a warning
        // (same shape as FitButtonToLabel's) instead of growing
        // the button.
        private Button CreateManeuverOptionButton(int radial, ManeuverOptionDef def)
        {
            string name = "ManeuverOption_" + radial + "_" + def.Kind.ToString();
            GameObject go = new GameObject(name);
            go.transform.SetParent(canvasObj.transform, false);
            Image image = go.AddComponent<Image>();
            image.color = RollIdleColor;
            image.sprite = GoF2RoundButtonStyle.Centre;
            GoF2RoundButtonStyle.AddRing(go);
            GoF2RoundButtonStyle.SetRound(go);
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = RollIdleColor;
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(96f, 80f);
            // Centre at the def's (cx, cy) in layout-script
            // coordinates (safe-area insets included — the same
            // helper the scheme buttons use).
            SetSchemeButtonPosition(rect, 1f, 0f, def.Cx, def.Cy);
            Text labelText = CreateLabel(go.transform, def.Label, def.FontSize);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            float textW = labelText.preferredWidth;
            if (textW > 80.5f)
            {
                Debug.LogWarning("[MobileControls] Maneuver option '" + def.Label
                    + "' is " + textW.ToString("F1")
                    + " px wide in a 96 px button (limit 80.5 px) — text touches the ring.");
            }
            SpecialManeuver captured = def.Kind;
            button.onClick.AddListener(delegate { OnManeuverOptionTapped(captured); });
            schemeStyledButtons.Add(go); // v581 scheme styles
            go.SetActive(false);
            return button;
        }

        // 2026-12-03 (build #82): the tap-outside catcher — four
        // transparent buttons tiling the screen EXCEPT the main
        // joystick ring (x 21-199, y 21-199), so the stick keeps
        // steering while a radial is open (a full-screen blocker
        // would raycast-block joystick drags). In tilt schemes
        // the stick is hidden, so the hole is just dead space
        // there; the main button always closes the radial. Not
        // modelled by hud_layout_check.py (same as the DEST
        // picker's dim — it is a modal catcher, not a button).
        private void BuildManeuverBlocker()
        {
            maneuverBlockerObj = new GameObject("ManeuverBlocker");
            maneuverBlockerObj.transform.SetParent(canvasObj.transform, false);
            BuildManeuverBlockerRect(739.5f, 360f, 1081f, 720f); // right panel
            BuildManeuverBlockerRect(99.5f, 459.5f, 199f, 521f); // top-left
            BuildManeuverBlockerRect(10.5f, 99.5f, 21f, 199f); // left strip
            BuildManeuverBlockerRect(99.5f, 10.5f, 199f, 21f); // bottom strip
            maneuverBlockerObj.SetActive(false);
        }

        private void BuildManeuverBlockerRect(float cx, float cy, float w, float h)
        {
            GameObject go = new GameObject("ManeuverBlockerRect");
            go.transform.SetParent(maneuverBlockerObj.transform, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0f, 0f, 0f, 0f);
            colors.highlightedColor = new Color(0f, 0f, 0f, 0f);
            colors.pressedColor = new Color(0f, 0f, 0f, 0f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(w, h);
            SetSchemeButtonPosition(rect, 1f, 0f, cx, cy);
            button.onClick.AddListener(OnManeuverBlockerTapped);
        }

        private void OnManeuverBlockerTapped()
        {
            AudioManager.PlayClick();
            CloseManeuverRadial();
        }

        // 2026-12-02 (build 24 — the DEST/KAHDOR/MAP
        // "…unavailable" bug, build 19): all three pickers
        // failed to build with the same toast, in BuildUI and
        // on the on-demand retry. Build 24 blamed the X button
        // (CreateTapButton → FitButtonToLabel reading
        // Text.preferredWidth + GoF2RoundButtonStyle baking
        // textures) and built the picker X buttons plain — but
        // the bug survived build 24, and the build-83/84
        // hardening (this TryBuildChrome guard, per-row guards,
        // open-even-on-rebuild-failure) did not fix it either,
        // so the X-button theory is DISPROVEN. 2026-12-04
        // (build 85): the regression was blamed on the build-23
        // own-canvas move itself — the pickers worked as plain
        // children of the touch canvas on 2026-12-01 and broke
        // when moved to their own runtime canvases (see
        // BuildDestPicker). That blame named no mechanism, and
        // the identical shape works today in SaveSlotPicker /
        // LoadoutPanel / SkyRingCourse; build #205 restores the
        // DEST picker's own canvas (build 85's touch-canvas
        // revert is what broke the garage path — see
        // BuildDestPicker). The picker X buttons stay plain (no
        // measuring, no baked style) — that part of the build-24
        // change was harmless and is kept.
        // 2026-12-04 (build 84): each picker chrome piece
        // (blocker, title, X button) builds in its own guard —
        // a failure in one piece must not kill the whole picker.
        // The picker still opens (rows work, the other dismiss
        // paths still close it) and the failure is logged,
        // instead of the tap showing "X unavailable" with no
        // picker. The core (panel / scroll / content) is not
        // guarded — it is the minimum a picker needs, and if
        // it fails there is nothing to show.
        private void TryBuildChrome(string what, System.Action build)
        {
            try
            {
                build();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MobileControls] picker chrome failed (" + what + "): "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
            }
        }

        private Button CreatePickerCloseButton(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.18f, 0.90f);
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.12f, 0.14f, 0.18f, 0.90f);
            colors.highlightedColor = new Color(0.25f, 0.28f, 0.34f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(44f, 44f);
            Text labelText = CreateLabel(go.transform, "X", 18);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateLabel(Transform parent, string content, int fontSize)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = UiFont();
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>
        /// 2026-11-30 (Jesse): touch-anywhere look — while free-look is
        /// on, the camera claims every non-button touch. 2026-12-02
        /// (Jesse, build 42): the joystick is the one exception — it
        /// still steers in look mode (drive while looking); ChaseCamera
        /// excludes stick drags from the orbit, so steering never
        /// fights it. Swipe-to-dodge and manual aim stay suppressed
        /// in look mode (their Update gates below) — a flick or an
        /// aim drag there is an orbit, not a dodge / aim.
        /// </summary>
        internal bool IsFreeLookOn()
        {
            if (cachedCamera == null)
            {
                cachedCamera = FindFirstObjectByType<ChaseCamera>();
            }
            return cachedCamera != null && cachedCamera.FreeLookEnabled;
        }

        /// <summary>Joystick pointer handling (down / drag / up).
        /// Internal (not private) so ChaseCamera can tell stick drags
        /// apart from the rest of the UI for its touch-anywhere rule
        /// (same reason HoldButtonHandler is internal). 2026-12-02
        /// (Jesse, build 42): the stick steers while free-look is on
        /// (drive while looking) — the old IsFreeLookOn gates here
        /// are gone; ChaseCamera excludes stick drags from the orbit
        /// instead, so steering never fights the camera.</summary>
        internal class JoystickHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public MobileControls owner;
            public RectTransform ringRect;
            // 2026-12-02 (build #49): GoF3's second stick reuses
            // this handler — same drag math, different owner call.
            public bool isRightStick;

            public void OnPointerDown(PointerEventData eventData)
            {
                if (!isRightStick && owner != null)
                {
                    owner.OnJoystickDown();
                }
                OnDrag(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (owner == null || ringRect == null)
                {
                    return;
                }
                Vector2 localPoint;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    ringRect, eventData.position, eventData.pressEventCamera, out localPoint))
                {
                    return;
                }
                if (isRightStick)
                {
                    owner.OnRightStickDrag(localPoint, ringRect.sizeDelta.x * 0.5f);
                }
                else
                {
                    owner.OnJoystickDrag(localPoint, ringRect.sizeDelta.x * 0.5f);
                }
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (owner != null)
                {
                    if (isRightStick)
                    {
                        owner.OnRightStickReleased();
                    }
                    else
                    {
                        owner.OnJoystickReleased();
                    }
                }
            }
        }

        /// <summary>Hold button: reports press/release (FIRE / BRAKE).
        /// Internal (not private) so ChaseCamera can tell hold buttons
        /// apart from the rest of the UI for its touch-anywhere rule.
        /// 2026-11-30 (Jesse): STOP did not work while flying or
        /// diving — root cause was the old IPointerExitHandler: it
        /// cancelled the hold the moment the thumb drifted off the
        /// button's rect, and the vehicle resumed its auto-cruise
        /// (0.6 fly / 0.4 dive) at once. On the ground there is no
        /// auto-cruise, so the same cancel was invisible there. A
        /// hold now lasts until the finger lifts (pointer up), even
        /// if the thumb drifts off the button — the joystick already
        /// works this way (no exit handler, IDragHandler instead).
        /// Pointer up still reaches this object (it took the
        /// pointer down), so the hold always ends on lift.</summary>
        internal class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action<bool> onHoldChanged;

            public void OnPointerDown(PointerEventData eventData)
            {
                if (onHoldChanged != null)
                {
                    onHoldChanged(true);
                }
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (onHoldChanged != null)
                {
                    onHoldChanged(false);
                }
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): a tap on a DEST picker row. The
        /// rows live in a ScrollRect, and Unity's Button click only
        /// fires when pointer-up lands on the same row — a tap that
        /// moved the finger even slightly scrolled the list under
        /// it, so the click never fired and DEST "sometimes didn't
        /// work" (worse while the list was still gliding from a
        /// fling). Pointer-up is always delivered to the object
        /// that took pointer-down, so this records the down
        /// position and fires on up whenever the finger barely
        /// moved — a tap, not a scroll — however far the list
        /// glided underneath. A real scroll (finger moved past the
        /// threshold) fires nothing.
        /// </summary>
        private class DestRowTapHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action onTap;
            private Vector2 downPosition;
            private bool down;

            /// <summary>Screen-space movement that still counts
            // as a tap (a thumb tap drifts a few pixels; a scroll
            // moves far more).</summary>
            private const float TapMaxMovementPx = 24f;

            public void OnPointerDown(PointerEventData eventData)
            {
                downPosition = eventData.position;
                down = true;
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (!down)
                {
                    return;
                }
                down = false;
                if (onTap != null
                    && Vector2.Distance(downPosition, eventData.position) <= TapMaxMovementPx)
                {
                    onTap();
                }
            }
        }

        // 2026-11-30 (Jesse): GoF2-style speed slider drag handler.
        // Attached to the slider track; a pointer down or drag anywhere
        // on the track (or on the knob — the knob is a child of the
        // track and does not raycast) maps the pointer's Y onto the
        // 0..1 fraction and reports it to
        // MobileControls.OnSpeedSliderChanged. Top of the track = 1.0
        // (full speed), bottom = 0 (stop). Nothing here reads the value
        // — the VehicleController polls it every frame via
        // InputProvider.SpeedSliderFraction.
        internal class SpeedSliderHandler : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            public MobileControls owner;
            public RectTransform trackRect;

            public void OnPointerDown(PointerEventData eventData)
            {
                UpdateFromPointer(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                UpdateFromPointer(eventData);
            }

            private void UpdateFromPointer(PointerEventData eventData)
            {
                if (owner == null || trackRect == null)
                {
                    return;
                }
                Vector2 localPoint;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(trackRect, eventData.position, eventData.pressEventCamera, out localPoint))
                {
                    return;
                }
                float halfHeight = trackRect.rect.height * 0.5f;
                float fraction = (localPoint.y + halfHeight) / trackRect.rect.height;
                owner.OnSpeedSliderChanged(fraction);
            }
        }
    }
}
