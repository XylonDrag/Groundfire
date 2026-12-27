// Groundfire — touch-first input abstraction (DESIGN.md §10, §13).
// Unity 6 retarget (2026-11-27): NEW INPUT SYSTEM ONLY. No legacy
// Input.GetAxis / Input.GetKey / Input.GetMouseButton anywhere in this file.
// Touch is the PRIMARY path; the keyboard/mouse path exists ONLY as an
// editor-testing convenience, wrapped in #if UNITY_EDITOR and implemented
// with the new APIs (Keyboard.current, Mouse.current), so an Android build
// has no keyboard path at all.
//
// CONTRACT WITH MobileControls (W4): InputProvider READS the state that
// MobileControls writes — it never holds touch state itself:
//   MobileControls.Instance.JoystickSteer    (-1..1, dead zone 0.15 applied
//                                             by MobileControls)
//   MobileControls.Instance.JoystickThrottle (-1..1; up = throttle, down =
//                                             brake-reverse)
//   MobileControls.Instance.BrakeHeld        (BRAKE button held)
//   MobileControls.Instance.FireHeld         (FIRE button held, or AUTO FIRE latched on — 2026-12-01)
//   (v4: there is NO JoystickBrake any more — stick-down used to count
//   as Brake, which zeroed targetSpeed past -0.5 and made reverse
//   unreachable. Stick-down is now brake-then-reverse, decided in
//   VehicleController from the throttle value and the current speed;
//   InputProvider.Brake is the BRAKE button only.)
//   MobileControls.Instance.ConsumeInteractPressed() (edge: INTERACT tapped,
//                                             cleared on read)
//   MobileControls.Instance.ConsumePausePressed()    (edge: PAUSE tapped,
//                                             cleared on read)
//   (v5) MobileControls.Instance.BoostHeld           (BOOST button held)
//   (v5) MobileControls.Instance.ConsumeFlyPressed() (edge: FLY tapped,
//                                             cleared on read)
//   (2026-11-30) MobileControls.Instance.DiveHeld / AscendHeld
//                                             (DIVE / ASCEND buttons held)
//   (2026-12-11) MobileControls.Instance.AltitudeUpHeld /
//                AltitudeDownHeld (flight-pair buttons held —
//                PITCH UP / PITCH DOWN in the sky, ALT UP / ALT
//                DOWN in space since build #342; raw holds,
//                VehicleController routes by environment)
//   (2026-12-01) MobileControls.Instance.ConsumeRollPressed()
//                                             (edge: ROLL tapped)
//   (2026-12-01) MobileControls.Instance.ConsumeStealthPressed()
//                                             (edge: STEALTH tapped)
//   (2026-11-30) MobileControls.Instance.SpeedSliderFraction
//                                             (GoF2-style speed slider:
//                                             0..1 of top speed, one
//                                             value per mode — fly 0.6,
//                                             dive 0.4, ground 1.0 —
//                                             each remembered across
//                                             mode changes)
// The IsCreated guard matters: MobileControls.Instance auto-creates its
// GameObject when missing, so InputProvider must not touch .Instance until
// the scene's MobileControls has run Awake (IsCreated is true from then on).
// Gameplay code NEVER reads input or MobileControls directly — only this class.
//
// Edge-triggered *Pressed flags are consumed once per frame by the reader:
// the first read in a frame returns true and clears the flag, so a second
// reader in the same frame sees false. (Keyboard.current.<key>.
// wasPressedThisFrame stays true for the whole frame, so the frame guard
// below is what enforces single-consume for the editor path too.)
using UnityEngine;
using UnityEngine.InputSystem;

namespace Groundfire
{
    public static class InputProvider
    {
        // True on Android or when a touchscreen device is present. In the
        // Unity editor on a PC this is false, so the editor-only keyboard
        // path below applies.
        public static bool UsingTouch
        {
            get { return Application.platform == RuntimePlatform.Android || Touchscreen.current != null; }
        }

        private static int interactConsumedFrame = -1;
        private static int fishConsumedFrame = -1;
        private static int pauseConsumedFrame = -1;
        // v5: FLY tap edge frame guard (same pattern as Interact/Pause).
        private static int flyConsumedFrame = -1;
        // 2026-11-29: MISSILE tap edge frame guard (same pattern).
        private static int missileConsumedFrame = -1;
        // 2026-11-30: LOCK / AUTO tap edge frame guards (same pattern).
        private static int lockConsumedFrame = -1;
        private static int autoConsumedFrame = -1;
        // 2026-12-01: ROLL / STEALTH tap edge frame guards (same pattern).
        private static int rollConsumedFrame = -1;
        private static int stealthConsumedFrame = -1;
        // 2026-12-03 (build #82): maneuver-request edge frame guard
        // (same pattern — ManeuverRequested carries the kind, so one
        // edge serves all 26 maneuvers).
        private static int maneuverConsumedFrame = -1;
        // 2026-12-01: AUTO FIRE editor toggle (G key) — the editor
        // side of the touch AUTO FIRE button. State + frame guard
        // so the toggle fires once per frame even if Fire is read
        // twice (same pattern as the *Pressed edges above).
        private static bool autoFireOnEditor;
        private static int autoFireToggleFrame = -1;
        // 2026-12-01: TURRET editor toggle (U key) — the editor
        // side of the touch TURRET button. No state lives here: U
        // flips VehicleTurretSystem.TurretEnabled directly (the
        // single source of truth); the frame guard keeps one press
        // to one flip even if Fire is read twice in a frame. U is
        // free — T is the LOCK key, R is ROLL; no other key in this
        // file uses U. No on-screen indicator in the editor (same
        // as the other editor keys — the touch button is the
        // visible state).
        private static int turretToggleFrame = -1;
        private static int manualAimToggleFrame = -1;
        // 2026-11-30: speed slider editor fallback (no slider UI in
        // the editor — [ / ] nudge it ±0.05; default 0.6 = fly cruise).
        // Guarded so the field only exists in editor builds, where it
        // is read; otherwise the check compiler (no UNITY_EDITOR
        // symbol) would warn CS0414 "assigned but never used".
#if UNITY_EDITOR
        private static float editorSpeedSlider = 0.6f;
#endif

        private static MobileControls TouchControls
        {
            get { return MobileControls.IsCreated ? MobileControls.Instance : null; }
        }

        public static float Steer
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null ? Mathf.Clamp(controls.JoystickSteer, -1f, 1f) : 0f;
                }
#if UNITY_EDITOR
                // EDITOR-ONLY convenience: A/D or Left/Right arrows.
                Keyboard keyboard = Keyboard.current;
                if (keyboard == null)
                {
                    return 0f;
                }
                float steer = 0f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    steer -= 1f;
                }
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    steer += 1f;
                }
                return steer;
#else
                return 0f;
#endif
            }
        }

        public static float Throttle
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null ? Mathf.Clamp(controls.JoystickThrottle, -1f, 1f) : 0f;
                }
#if UNITY_EDITOR
                // EDITOR-ONLY convenience: W/S or Up/Down arrows.
                Keyboard keyboard = Keyboard.current;
                if (keyboard == null)
                {
                    return 0f;
                }
                float throttle = 0f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    throttle += 1f;
                }
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    throttle -= 1f;
                }
                return throttle;
#else
                return 0f;
#endif
            }
        }

        /// <summary>v581: calibrated gyro tilt is driving
        /// (manual GYROSCOPE in any scheme, or a tilt scheme).
        /// Touch only; editor keyboard never reports gyro.</summary>
        public static bool GyroSteeringActive
        {
            get
            {
                if (!UsingTouch) return false;
                MobileControls controls = TouchControls;
                return controls != null && controls.GyroSteeringActive;
            }
        }

        /// <summary>v581: gyro sky pitch, -1..1, + = climb
        /// (tilt back climbs, tilt forward descends, level =
        /// 0; see MobileControls.GyroSkyPitch). Read by
        /// VehicleController's sky pitch block only — ground
        /// throttle / space / dive keep Throttle.</summary>
        public static float GyroSkyPitch
        {
            get
            {
                if (!UsingTouch) return 0f;
                MobileControls controls = TouchControls;
                return controls != null
                    ? Mathf.Clamp(controls.GyroSkyPitch, -1f, 1f) : 0f;
            }
        }

        /// <summary>2026-11-30 (Jesse): GoF2-style speed slider — 0..1
        /// fraction of top speed. Touch: MobileControls owns the value
        /// (one per mode — fly 0.6, dive 0.4, ground 1.0 by default,
        /// each remembered across mode changes). Editor-only: [ / ]
        /// nudge it ±0.05 (there is no slider UI in the editor); the
        /// editor value starts at the fly cruise, 0.6. Read once per
        /// frame by the player VehicleController only — NPCs / raiders
        /// never read it, so the key-nudge side effect below fires at
        /// most once per frame.</summary>
        public static float SpeedSliderFraction
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null ? Mathf.Clamp01(controls.SpeedSliderFraction) : 0.6f;
                }
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.leftBracketKey.wasPressedThisFrame)
                    {
                        editorSpeedSlider = Mathf.Clamp01(editorSpeedSlider - 0.05f);
                    }
                    if (keyboard.rightBracketKey.wasPressedThisFrame)
                    {
                        editorSpeedSlider = Mathf.Clamp01(editorSpeedSlider + 0.05f);
                    }
                }
                return editorSpeedSlider;
#else
                return 0.6f;
#endif
            }
        }

        /// <summary>True while the BRAKE button is held. Stick-down is NOT
        /// a brake here any more (v4): VehicleController treats stick-down
        /// as brake-then-reverse (brake while moving forward, reverse once
        /// stopped), so it reads the throttle value directly. Previously
        /// this OR-ed in JoystickBrake (stick past -0.5), which zeroed
        /// targetSpeed and made reverse unreachable.</summary>
        public static bool Brake
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.BrakeHeld;
                }
#if UNITY_EDITOR
                // EDITOR-ONLY convenience: Space.
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.spaceKey.isPressed;
#else
                return false;
#endif
            }
        }

        /// <summary>2026-11-30 (Jesse): True while the STOP latch
        /// is on. One STOP tap latches it — full stop in every mode
        /// (VehicleController): standstill on the ground, hover in
        /// place in the air, hold still at depth while diving — and
        /// in space, which shares the fly path. The latch clears on
        /// any move / boost input or a second STOP tap
        /// (VehicleController clears it; MobileControls owns the
        /// flag). Editor-only convenience: B — free, no other key
        /// in this file uses it.</summary>
        public static bool Stop
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.StopLatched;
                }
#if UNITY_EDITOR
                // EDITOR-ONLY convenience: B.
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.bKey.isPressed;
#else
                return false;
#endif
            }
        }

        public static bool Fire
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.FireHeld;
                }
#if UNITY_EDITOR
                // EDITOR-ONLY convenience: Left Mouse or F to hold-fire,
                // G toggles auto-fire — the editor side of the touch
                // AUTO FIRE button (2026-12-01, Jesse): primaries keep
                // firing hands-off. G is free; no other key in this
                // file uses it. No on-screen indicator in the editor
                // (same as the other editor keys — the touch button
                // is the visible state).
                Mouse mouse = Mouse.current;
                bool mouseFire = mouse != null && mouse.leftButton.isPressed;
                Keyboard keyboard = Keyboard.current;
                bool keyFire = keyboard != null && keyboard.fKey.isPressed;
                if (Time.frameCount != autoFireToggleFrame)
                {
                    autoFireToggleFrame = Time.frameCount;
                    if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
                    {
                        autoFireOnEditor = !autoFireOnEditor;
                    }
                }
                // 2026-12-01 (Jesse): U toggles the turret — the
                // editor side of the touch TURRET button (same
                // frame-guard pattern as G above).
                if (Time.frameCount != turretToggleFrame)
                {
                    turretToggleFrame = Time.frameCount;
                    if (keyboard != null && keyboard.uKey.wasPressedThisFrame)
                    {
                        VehicleTurretSystem.TurretEnabled = !VehicleTurretSystem.TurretEnabled;
                    }
                }
                // 2026-12-01 (Jesse): A toggles manual aim — the
                // editor side of the touch TARGET button (same
                // frame-guard pattern as G / U above). M is already
                // the editor missile key (MissilePressed), so A it
                // is — mnemonic for Aim.
                if (Time.frameCount != manualAimToggleFrame)
                {
                    manualAimToggleFrame = Time.frameCount;
                    if (keyboard != null && keyboard.aKey.wasPressedThisFrame)
                    {
                        MobileControls.ToggleManualAimFromEditor();
                    }
                }
                return mouseFire || keyFire || autoFireOnEditor;
#else
                return false;
#endif
            }
        }

        /// <summary>2026-12-07 (build #223, Jesse): True while
        /// the secondary-fire button is held — the hold twin of
        /// the MISSILE tap. Touch: MobileControls.SecondaryFireHeld.
        /// Editor-only convenience: N (free; F is primary fire,
        /// M is the missile tap). A hold, not a consumed press —
        /// VehicleMissileSystem reads it every frame and its 2 s
        /// cooldown paces the launches. Read by
        /// VehicleMissileSystem only; the primaries never see it
        /// (they read Fire, above).</summary>
        public static bool SecondaryFire
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.SecondaryFireHeld;
                }
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.nKey.isPressed;
#else
                return false;
#endif
            }
        }

        public static bool InteractPressed
        {
            get
            {
                if (Time.frameCount == interactConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeInteractPressed();
                    }
                }
#if UNITY_EDITOR
                // EDITOR-ONLY convenience: E.
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.eKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    interactConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        /// <summary>2026-12-11 (build #349, Jesse): FISH button
        /// tapped (edge, single-consume — same pattern as
        /// InteractPressed). OceanFishing is the only reader, so a
        /// FISH tap can never trigger garage/dialogue/mining USE
        /// actions. No editor key (F is primary fire; E/USE still
        /// fishes in the editor).</summary>
        public static bool FishPressed
        {
            get
            {
                if (Time.frameCount == fishConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeFishPressed();
                    }
                }
                if (pressed)
                {
                    fishConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        public static bool PausePressed
        {
            get
            {
                if (Time.frameCount == pauseConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumePausePressed();
                    }
                }
#if UNITY_EDITOR
                // EDITOR-ONLY convenience: Escape.
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    pauseConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        /// <summary>Editor-only: PageUp climbs while flying. (The
        /// touch UP/DOWN buttons were removed 2026-11-29 — pitch is
        /// the move stick's vertical axis on touch; these keys stay
        /// as the editor alternative.)</summary>
        public static bool ClimbHeld
        {
            get
            {
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.pageUpKey.isPressed;
#else
                return false;
#endif
            }
        }

        /// <summary>Editor-only: PageDown descends while flying
        /// (same note as ClimbHeld).</summary>
        public static bool DescendHeld
        {
            get
            {
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.pageDownKey.isPressed;
#else
                return false;
#endif
            }
        }

        /// <summary>2026-11-30 (Jesse): True while the DIVE button
        /// is held. Dive-only: drives the vehicle straight down at
        /// the dive cruise speed (VehicleController). Editor-only
        /// convenience: X — free, no other key in this file uses it.</summary>
        public static bool DiveHeld
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.DiveHeld;
                }
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.xKey.isPressed;
#else
                return false;
#endif
            }
        }

        /// <summary>2026-11-30 (Jesse): True while the ASCEND
        /// button is held. Dive-only: drives the vehicle straight
        /// up at the dive cruise speed, stopping at the surface
        /// (VehicleController). Editor-only convenience: C — free,
        /// no other key in this file uses it.</summary>
        public static bool AscendHeld
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.AscendHeld;
                }
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.cKey.isPressed;
#else
                return false;
#endif
            }
        }

        /// <summary>Build #496 (Jesse): True while the ASCEND
        /// button itself is held — AscendHeld without DRIVE's
        /// automated surfacing hold (MobileControls
        /// .AscendButtonHeld). VehicleController's underwater
        /// double-tap depth-level detection reads this, so a
        /// DRIVE ascent starting right after a manual ASCEND tap
        /// is never mistaken for the second tap and consumed.
        /// Editor: C, same as AscendHeld.</summary>
        public static bool AscendButtonHeld
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.AscendButtonHeld;
                }
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.cKey.isPressed;
#else
                return false;
#endif
            }
        }

        /// <summary>2026-12-11 (build #337, Jesse): True while the
        /// upper flight-pair button is held. Build #342: PITCH UP
        /// in the sky (continuous 360° vertical pitch), ALT UP in
        /// space (straight vertical climb) — VehicleController
        /// routes the raw hold by environment. NOT ClimbHeld,
        /// which is the editor PageUp pitch input. Touch only; no
        /// editor key (PageUp / PageDown stay stick pitch).</summary>
        public static bool AltitudeUpHeld
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.AltitudeUpHeld;
                }
                return false;
            }
        }

        /// <summary>2026-12-11 (build #337, Jesse): True while the
        /// lower flight-pair button is held — PITCH DOWN in the
        /// sky, ALT DOWN in space (same note as
        /// AltitudeUpHeld).</summary>
        public static bool AltitudeDownHeld
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.AltitudeDownHeld;
                }
                return false;
            }
        }

        /// <summary>v5: True while the BOOST button is held. Editor-only
        /// convenience: Left Shift.</summary>
        public static bool BoostHeld
        {
            get
            {
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    return controls != null && controls.BoostHeld;
                }
#if UNITY_EDITOR
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.leftShiftKey.isPressed;
#else
                return false;
#endif
            }
        }

        /// <summary>v5: True once in the frame the FLY button was tapped
        /// (edge, single-consume — same pattern as InteractPressed /
        /// PausePressed). Editor-only convenience: V.</summary>
        public static bool FlyPressed
        {
            get
            {
                if (Time.frameCount == flyConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeFlyPressed();
                    }
                }
#if UNITY_EDITOR
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.vKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    flyConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        /// <summary>2026-11-29: True once in the frame the MISSILE
        /// button was tapped (edge, single-consume — same pattern as
        /// FlyPressed). Editor-only convenience: M. Read by
        /// VehicleMissileSystem; no lock = no fire.</summary>
        public static bool MissilePressed
        {
            get
            {
                if (Time.frameCount == missileConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeMissilePressed();
                    }
                }
#if UNITY_EDITOR
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.mKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    missileConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        /// <summary>2026-11-30: True once in the frame the LOCK
        /// button was tapped (edge, single-consume — same pattern as
        /// MissilePressed). Editor-only convenience: T. Read by
        /// TargetLockSystem; cycles the NPC lock nearest-first.</summary>
        public static bool LockPressed
        {
            get
            {
                if (Time.frameCount == lockConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeLockPressed();
                    }
                }
#if UNITY_EDITOR
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.tKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    lockConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        /// <summary>2026-11-30: True once in the frame the AUTO
        /// button was tapped (edge, single-consume — same pattern as
        /// LockPressed). Editor-only convenience: Y. Read by
        /// TargetLockSystem; cycles the station lock and engages
        /// the autopilot.</summary>
        public static bool AutoPressed
        {
            get
            {
                if (Time.frameCount == autoConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeAutoPressed();
                    }
                }
#if UNITY_EDITOR
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.yKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    autoConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        /// <summary>2026-12-01: True once in the frame the ROLL
        /// button was tapped (edge, single-consume — same pattern as
        /// FlyPressed). Editor-only convenience: R. Read by
        /// VehicleController; TryStartBarrelRoll gates on flying.</summary>
        public static bool RollPressed
        {
            get
            {
                if (Time.frameCount == rollConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeRollPressed();
                    }
                }
#if UNITY_EDITOR
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.rKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    rollConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }

        /// <summary>2026-12-03 (build #82 — Jesse: aerobatic +
        /// ground-stunt radials): the maneuver the player picked in
        /// a radial (None = no pick this frame). Edge,
        /// single-consume — same pattern as RollPressed, but it
        /// carries the kind (SpecialManeuver) instead of a bool, so
        /// one edge serves all 26 maneuvers. Read by
        /// VehicleController next to RollPressed; TryStartManeuver
        /// gates on mode. No editor key: the radials are the only
        /// source (R still fires the plain barrel roll).</summary>
        public static SpecialManeuver ManeuverRequested
        {
            get
            {
                if (Time.frameCount == maneuverConsumedFrame)
                {
                    return SpecialManeuver.None;
                }
                SpecialManeuver kind = SpecialManeuver.None;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        kind = controls.ConsumeManeuverRequest();
                    }
                }
                maneuverConsumedFrame = Time.frameCount;
                return kind;
            }
        }

        /// <summary>2026-12-01: True once in the frame the STEALTH
        /// button was tapped (edge, single-consume — same pattern as
        /// FlyPressed). Editor-only convenience: H (hide). Read by
        /// VehicleController; TryActivateCloak gates on a fitted
        /// cloak device.</summary>
        public static bool StealthPressed
        {
            get
            {
                if (Time.frameCount == stealthConsumedFrame)
                {
                    return false;
                }
                bool pressed = false;
                if (UsingTouch)
                {
                    MobileControls controls = TouchControls;
                    if (controls != null)
                    {
                        pressed = controls.ConsumeStealthPressed();
                    }
                }
#if UNITY_EDITOR
                if (!pressed)
                {
                    Keyboard keyboard = Keyboard.current;
                    pressed = keyboard != null && keyboard.hKey.wasPressedThisFrame;
                }
#endif
                if (pressed)
                {
                    stealthConsumedFrame = Time.frameCount;
                }
                return pressed;
            }
        }
    }
}
