using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Touch controls (W4, DESIGN.md §13) — the PRIMARY input path.
    /// Singleton, builds its own touch Canvas IN CODE (sorting order 50,
    /// above the HUD's 10), safe-area aware, landscape phone layout:
    /// fixed bottom-left virtual joystick (ring ~140 px, knob ~60 px,
    /// dead zone 0.15; up = throttle, down = brake-reverse, left/right =
    /// steer), bottom-right FIRE (hold, ~90 px) + BRAKE (hold, ~80 px) +
    /// BOOST (hold, ~80 px, above BRAKE — v6, moved from above FIRE
    /// because that spot overlapped the FLY button on Jesse's phone) +
    /// MISSILE (tap, ~80 px, above BOOST — 2026-11-29, lock-on
    /// missiles), right-edge INTERACT / CAM / MISSIONS / FLY (tap, v5), PAUSE
    /// top-right. (2026-11-30) LOCK + AUTO — tap toggles stacked above
    /// the joystick on the left edge: LOCK cycles the NPC target lock,
    /// AUTO cycles the station lock and engages the autopilot; both
    /// recolor while their lock holds (same pattern as FLY / LOOK).
    /// (2026-11-30) DIVE + ASCEND — hold buttons stacked above AUTO
    /// on the same left column: straight vertical movement while
    /// diving, at the dive cruise speed (DIVE = down, ASCEND = up).
    /// Hidden unless the player vehicle is diving (polled in Update,
    /// same pattern as the FLY recolor) — on the ground or in the air
    /// they do not exist. Editor keys X / C live in InputProvider.
    /// (2026-11-29) While flying, the joystick's vertical
    /// axis is pitch (push up = climb, pull down = descend, 2–400 m);
    /// the old left-edge pitch UP / DOWN buttons are gone.
    /// (2026-11-29) LOOK — tap toggle, right-edge column above USE:
    /// turns ChaseCamera free-look on/off (drag to orbit, pinch to
    /// zoom); the button recolors while free-look is on, same pattern
    /// as FLY. While free-look is on, CAM does nothing (the guard is
    /// in ChaseCamera.NextCameraMode). CAM cycles ChaseFar → ChaseNear
    /// → Cockpit → ChaseFar (2026-11-29). BOOST is a charge meter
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
    ///   bool   FireHeld          (FIRE held)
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

        /// <summary>InputProvider reads: -1 (left) .. 1 (right).</summary>
        public float JoystickSteer { get; private set; }

        /// <summary>InputProvider reads: +1 full throttle (up) .. -1 reverse (down).</summary>
        public float JoystickThrottle { get; private set; }

        /// <summary>InputProvider reads: FIRE button held.</summary>
        public bool FireHeld { get; private set; }

        /// <summary>InputProvider reads: BRAKE button held.</summary>
        public bool BrakeHeld { get; private set; }

        /// <summary>v5: InputProvider reads: BOOST button held.</summary>
        public bool BoostHeld { get; private set; }

        /// <summary>2026-11-30 (Jesse): InputProvider reads: DIVE
        /// button held — straight down while diving.</summary>
        public bool DiveHeld { get; private set; }

        /// <summary>2026-11-30 (Jesse): InputProvider reads: ASCEND
        /// button held — straight up while diving.</summary>
        public bool AscendHeld { get; private set; }

        public bool IsVisible { get; private set; }

        // Edge-triggered flags: set on tap, cleared when InputProvider
        // consumes them. Never read directly by gameplay code.
        private bool interactPressed;
        private bool pausePressed;
        // v5: FLY tap edge (same pattern as INTERACT/PAUSE).
        private bool flyPressed;
        // 2026-11-29: MISSILE tap edge — lock-on missile fire
        // (VehicleMissileSystem reads it via InputProvider).
        private bool missilePressed;
        // 2026-11-30: LOCK / AUTO tap edges — target lock cycle
        // (LOCK) and station lock + autopilot (AUTO), both read by
        // TargetLockSystem via InputProvider.
        private bool lockPressed;
        private bool autoPressed;

        private GameObject canvasObj;
        private RectTransform joystickRingRect;
        private RectTransform joystickKnobRect;
        private ChaseCamera cachedCamera;
        // v5: FLY button, recolored while flying (polled from the
        // player vehicle's IsFlying — the toggle itself lives in
        // VehicleController, read via InputProvider.FlyPressed).
        private Button flyButton;
        private bool flyButtonFlying;
        // 2026-11-29: LOOK button, recolored while ChaseCamera
        // free-look is on (polled from the camera, same pattern as FLY).
        private Button lookButton;
        private bool lookButtonActive;
        // 2026-11-30: LOCK / AUTO buttons, recolored while their
        // lock holds (polled from TargetLockSystem, same pattern
        // as FLY / LOOK).
        private Button lockButton;
        private bool lockButtonActive;
        private Button autoButton;
        private bool autoButtonActive;
        private static readonly Color LockIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color LockActiveColor = new Color(0.85f, 0.20f, 0.12f, 0.90f);
        private static readonly Color AutoIdleColor = new Color(0.12f, 0.14f, 0.18f, 0.80f);
        private static readonly Color AutoActiveColor = new Color(0.05f, 0.55f, 0.75f, 0.90f);
        // 2026-11-30: DIVE / ASCEND buttons (hold, dive-only) —
        // hidden unless the player vehicle is diving (Update poll).
        private GameObject diveButtonObj;
        private GameObject ascendButtonObj;
        private bool diveButtonsVisible;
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
            BuildUI();
            SetVisible(false);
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
            if (!IsVisible)
            {
                return;
            }
            if (flyButton != null)
            {
                UpdateFlyButton();
            }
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
            if (lockButton != null)
            {
                bool locked = TargetLockSystem.Instance != null
                    && TargetLockSystem.Instance.HasNpcLock;
                if (locked != lockButtonActive)
                {
                    UpdateLockButton(locked);
                }
            }
            if (autoButton != null)
            {
                bool autoActive = TargetLockSystem.Instance != null
                    && TargetLockSystem.Instance.HasStationLock;
                if (autoActive != autoButtonActive)
                {
                    UpdateAutoButton(autoActive);
                }
            }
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
                bool diving = vehicle != null && vehicle.IsDiving;
                if (diving != diveButtonsVisible)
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
            if (boostBarObj != null)
            {
                UpdateBoostBar();
            }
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
                FireHeld = false;
                BrakeHeld = false;
                BoostHeld = false;
                // 2026-11-30: DIVE / ASCEND hold state resets with
                // the rest (see the Update poll — a hidden button
                // must never leave a stuck hold behind).
                DiveHeld = false;
                AscendHeld = false;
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

        private void OnFlyTapped()
        {
            flyPressed = true;
            AudioManager.PlayClick();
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
            lockPressed = true;
            AudioManager.PlayClick();
        }

        // 2026-11-30: AUTO tap — cycles the station lock and
        // engages the autopilot (TargetLockSystem; past the last
        // station disengages).
        private void OnAutoTapped()
        {
            autoPressed = true;
            AudioManager.PlayClick();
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
                // While free-look is on this is a no-op (guarded in
                // ChaseCamera.NextCameraMode): CAM does nothing
                // until LOOK is tapped off.
                ChaseCamera.CameraMode before = cachedCamera.Mode;
                cachedCamera.NextCameraMode();
                if (cachedCamera.Mode != before && HUD.IsCreated)
                {
                    string modeName = cachedCamera.Mode == ChaseCamera.CameraMode.Cockpit
                        ? "Cockpit view"
                        : cachedCamera.Mode == ChaseCamera.CameraMode.ChaseNear
                            ? "Camera: Near"
                            : "Camera: Far";
                    HUD.Instance.ShowMessage(modeName, 1.5f);
                }
            }
        }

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

        internal void OnJoystickDrag(Vector2 localPoint, float radius)
        {
            Vector2 value = localPoint / radius;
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
                joystickKnobRect.anchoredPosition = value * (radius - 30f);
            }
        }

        internal void OnJoystickReleased()
        {
            ResetJoystick();
        }

        internal void OnFireChanged(bool held)
        {
            FireHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
        }

        internal void OnBrakeChanged(bool held)
        {
            BrakeHeld = held;
            if (held)
            {
                AudioManager.PlayClick();
            }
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

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("TouchCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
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

            // ---- Virtual joystick, bottom-left (fixed) ----
            GameObject ringObj = new GameObject("JoystickRing");
            ringObj.transform.SetParent(canvasObj.transform, false);
            Image ringImage = ringObj.AddComponent<Image>();
            ringImage.color = new Color(1f, 1f, 1f, 0.18f);
            ringImage.raycastTarget = true;
            joystickRingRect = ringObj.GetComponent<RectTransform>();
            joystickRingRect.anchorMin = new Vector2(0f, 0f);
            joystickRingRect.anchorMax = new Vector2(0f, 0f);
            joystickRingRect.pivot = new Vector2(0.5f, 0.5f);
            joystickRingRect.anchoredPosition = new Vector2(safeLeft + 110f, safeBottom + 110f);
            joystickRingRect.sizeDelta = new Vector2(140f, 140f);
            JoystickHandler joystick = ringObj.AddComponent<JoystickHandler>();
            joystick.owner = this;
            joystick.ringRect = joystickRingRect;

            GameObject knobObj = new GameObject("JoystickKnob");
            knobObj.transform.SetParent(ringObj.transform, false);
            Image knobImage = knobObj.AddComponent<Image>();
            knobImage.color = new Color(1f, 1f, 1f, 0.45f);
            knobImage.raycastTarget = false;
            joystickKnobRect = knobObj.GetComponent<RectTransform>();
            joystickKnobRect.anchorMin = new Vector2(0.5f, 0.5f);
            joystickKnobRect.anchorMax = new Vector2(0.5f, 0.5f);
            joystickKnobRect.sizeDelta = new Vector2(60f, 60f);
            joystickKnobRect.anchoredPosition = Vector2.zero;

            // 2026-11-30: LOCK + AUTO (tap, 64 px), stacked above
            // the joystick on the left edge — the left thumb owns
            // them, same as the stick. Joystick top edge is
            // safeBottom+180; LOCK spans +218..+282, AUTO +298..+362,
            // clear of the stick and of the top-left stats panel.
            // LOCK cycles the NPC target lock (nearest first, past
            // the last clears — red while a lock holds); AUTO cycles
            // the station lock and engages the autopilot (blue while
            // engaged). Editor keys T / Y live in InputProvider.
            lockButton = CreateTapButton("LockButton", "LOCK", 64f);
            RectTransform lockRect = lockButton.GetComponent<RectTransform>();
            lockRect.anchorMin = new Vector2(0f, 0f);
            lockRect.anchorMax = new Vector2(0f, 0f);
            lockRect.anchoredPosition = new Vector2(safeLeft + 110f, safeBottom + 250f);
            lockButton.onClick.AddListener(OnLockTapped);

            autoButton = CreateTapButton("AutoButton", "AUTO", 64f);
            RectTransform autoRect = autoButton.GetComponent<RectTransform>();
            autoRect.anchorMin = new Vector2(0f, 0f);
            autoRect.anchorMax = new Vector2(0f, 0f);
            autoRect.anchoredPosition = new Vector2(safeLeft + 110f, safeBottom + 330f);
            autoButton.onClick.AddListener(OnAutoTapped);

            // 2026-11-30 (Jesse): DIVE + ASCEND (hold, 64 px),
            // stacked above AUTO on the same left column — the left
            // thumb owns them, same as the stick. AUTO spans
            // safeBottom+298..+362; DIVE spans +372..+436, ASCEND
            // +446..+510 (10 px gaps), clear of the top-left stats
            // panel (bottom edge safeBottom+612). DIVE = straight
            // down, ASCEND = straight up, both at the dive cruise
            // speed, both dive-only: they start hidden and the
            // Update poll shows them only while the player vehicle
            // is diving. Editor keys X / C live in InputProvider.
            diveButtonObj = CreateHoldButton("DiveButton", "DIVE", 64f,
                new Color(0.05f, 0.35f, 0.65f, 0.85f), 18);
            RectTransform diveRect = diveButtonObj.GetComponent<RectTransform>();
            diveRect.anchorMin = new Vector2(0f, 0f);
            diveRect.anchorMax = new Vector2(0f, 0f);
            diveRect.anchoredPosition = new Vector2(safeLeft + 110f, safeBottom + 404f);
            HoldButtonHandler diveHold = diveButtonObj.AddComponent<HoldButtonHandler>();
            diveHold.onHoldChanged = OnDiveChanged;
            diveButtonObj.SetActive(false);

            ascendButtonObj = CreateHoldButton("AscendButton", "ASCEND", 64f,
                new Color(0.05f, 0.65f, 0.55f, 0.85f), 16);
            RectTransform ascendRect = ascendButtonObj.GetComponent<RectTransform>();
            ascendRect.anchorMin = new Vector2(0f, 0f);
            ascendRect.anchorMax = new Vector2(0f, 0f);
            ascendRect.anchoredPosition = new Vector2(safeLeft + 110f, safeBottom + 478f);
            HoldButtonHandler ascendHold = ascendButtonObj.AddComponent<HoldButtonHandler>();
            ascendHold.onHoldChanged = OnAscendChanged;
            ascendButtonObj.SetActive(false);

            // ---- FIRE (hold, ~90 px) + BRAKE (hold, ~80 px), bottom-right ----
            GameObject fireObj = CreateHoldButton("FireButton", "FIRE", 90f,
                new Color(0.85f, 0.20f, 0.12f, 0.85f), 22);
            RectTransform fireRect = fireObj.GetComponent<RectTransform>();
            fireRect.anchorMin = new Vector2(1f, 0f);
            fireRect.anchorMax = new Vector2(1f, 0f);
            fireRect.anchoredPosition = new Vector2(-(safeRight + 70f), safeBottom + 105f);
            HoldButtonHandler fireHold = fireObj.AddComponent<HoldButtonHandler>();
            fireHold.onHoldChanged = OnFireChanged;

            GameObject brakeObj = CreateHoldButton("BrakeButton", "BRAKE", 80f,
                new Color(0.95f, 0.65f, 0.10f, 0.85f), 20);
            RectTransform brakeRect = brakeObj.GetComponent<RectTransform>();
            brakeRect.anchorMin = new Vector2(1f, 0f);
            brakeRect.anchorMax = new Vector2(1f, 0f);
            brakeRect.anchoredPosition = new Vector2(-(safeRight + 180f), safeBottom + 95f);
            HoldButtonHandler brakeHold = brakeObj.AddComponent<HoldButtonHandler>();
            brakeHold.onHoldChanged = OnBrakeChanged;

            // v5: BOOST — hold button, ~80 px. Held = top speed x1.75,
            // acceleration x1.5. (Fuel drain x3 was here until
            // 2026-11-29: fuel never runs out now.)
            // v6 MOVED: it used to sit above FIRE (-(safeRight + 70),
            // safeBottom + 205), which put it directly behind the FLY
            // button on Jesse's phone — BOOST spanned x right 30–110 /
            // y 165–245 while FLY spans x right 16–80 / y 198–262, an
            // overlap of x 30–80 / y 198–245. It now sits above BRAKE
            // (x right 140–220), clear of the whole FLY column and of
            // FIRE/BRAKE below it (30 px gap to BRAKE's top edge).
            GameObject boostObj = CreateHoldButton("BoostButton", "BOOST", 80f,
                new Color(0.45f, 0.25f, 0.75f, 0.85f), 20);
            RectTransform boostRect = boostObj.GetComponent<RectTransform>();
            boostRect.anchorMin = new Vector2(1f, 0f);
            boostRect.anchorMax = new Vector2(1f, 0f);
            boostRect.anchoredPosition = new Vector2(-(safeRight + 180f), safeBottom + 205f);
            HoldButtonHandler boostHold = boostObj.AddComponent<HoldButtonHandler>();
            boostHold.onHoldChanged = OnBoostChanged;
            boostButtonImage = boostObj.GetComponent<Image>();

            // 2026-11-29: MISSILE — tap button, ~80 px, directly above
            // BOOST in the same column (x right 140–220, y 265–345
            // from the bottom). Clear of the FLY column (x right
            // 16–80) and of the tracker panel (top-right), same
            // reasoning as the BOOST v6 move. One tap = one homing
            // missile at the locked target (2 s cooldown, no ammo).
            Button missileButton = CreateTapButton("MissileButton", "MISSILE", 80f);
            RectTransform missileRect = missileButton.GetComponent<RectTransform>();
            missileRect.anchorMin = new Vector2(1f, 0f);
            missileRect.anchorMax = new Vector2(1f, 0f);
            missileRect.anchoredPosition = new Vector2(-(safeRight + 180f), safeBottom + 305f);
            missileButton.onClick.AddListener(OnMissileTapped);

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
            boostBarRect.anchoredPosition = new Vector2(-(safeRight + 180f), safeBottom + 153f);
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

            // ---- Right edge: INTERACT / CAM / MISSIONS (tap buttons, 64 px) ----
            // 2026-11-29: LOOK sits ABOVE USE in this column (y +190):
            // 16 px gap above USE's top edge (+142) and ~58 px below
            // PAUSE's bottom edge (+280); clear of FIRE/BRAKE/BOOST
            // (bottom-right, y <= 245 from the bottom) and of the
            // joystick (bottom-left).
            Button lookButton = CreateTapButton("LookButton", "LOOK", 64f);
            RectTransform lookRect = lookButton.GetComponent<RectTransform>();
            lookRect.anchorMin = new Vector2(1f, 0.5f);
            lookRect.anchorMax = new Vector2(1f, 0.5f);
            lookRect.anchoredPosition = new Vector2(-(safeRight + 48f), 190f);
            lookButton.onClick.AddListener(OnLookTapped);
            this.lookButton = lookButton;

            Button interactButton = CreateTapButton("InteractButton", "USE", 64f);
            RectTransform interactRect = interactButton.GetComponent<RectTransform>();
            interactRect.anchorMin = new Vector2(1f, 0.5f);
            interactRect.anchorMax = new Vector2(1f, 0.5f);
            interactRect.anchoredPosition = new Vector2(-(safeRight + 48f), 110f);
            interactButton.onClick.AddListener(OnInteractTapped);

            Button camButton = CreateTapButton("CamButton", "CAM", 64f);
            RectTransform camRect = camButton.GetComponent<RectTransform>();
            camRect.anchorMin = new Vector2(1f, 0.5f);
            camRect.anchorMax = new Vector2(1f, 0.5f);
            camRect.anchoredPosition = new Vector2(-(safeRight + 48f), 30f);
            camButton.onClick.AddListener(OnCameraTapped);

            Button missionsButton = CreateTapButton("MissionsButton", "TASK", 64f);
            RectTransform missionsRect = missionsButton.GetComponent<RectTransform>();
            missionsRect.anchorMin = new Vector2(1f, 0.5f);
            missionsRect.anchorMax = new Vector2(1f, 0.5f);
            missionsRect.anchoredPosition = new Vector2(-(safeRight + 48f), -50f);
            missionsButton.onClick.AddListener(OnMissionsTapped);

            // v5: FLY — tap toggle, 64 px, right-edge column below TASK.
            // Tap = rise to hover altitude (~14 m); tap again = land.
            // The button recolors while flying (Update polls IsFlying).
            flyButton = CreateTapButton("FlyButton", "FLY", 64f);
            RectTransform flyRect = flyButton.GetComponent<RectTransform>();
            flyRect.anchorMin = new Vector2(1f, 0.5f);
            flyRect.anchorMax = new Vector2(1f, 0.5f);
            flyRect.anchoredPosition = new Vector2(-(safeRight + 48f), -130f);
            flyButton.onClick.AddListener(OnFlyTapped);

            // ---- PAUSE, top-right ----
            Button pauseButton = CreateTapButton("PauseButton", "II", 64f);
            RectTransform pauseRect = pauseButton.GetComponent<RectTransform>();
            pauseRect.anchorMin = new Vector2(1f, 1f);
            pauseRect.anchorMax = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-(safeRight + 48f), -(safeTop + 48f));
            pauseButton.onClick.AddListener(OnPauseTapped);
        }

        private GameObject CreateHoldButton(string name, string label, float size,
            Color color, int fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(canvasObj.transform, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size, size);
            Text labelText = CreateLabel(go.transform, label, fontSize);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return go;
        }

        private Button CreateTapButton(string name, string label, float size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(canvasObj.transform, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.18f, 0.80f);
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

        /// <summary>Joystick pointer handling (down / drag / up).</summary>
        private class JoystickHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public MobileControls owner;
            public RectTransform ringRect;

            public void OnPointerDown(PointerEventData eventData)
            {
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
                owner.OnJoystickDrag(localPoint, ringRect.sizeDelta.x * 0.5f);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (owner != null)
                {
                    owner.OnJoystickReleased();
                }
            }
        }

        /// <summary>Hold button: reports press/release (FIRE / BRAKE).</summary>
        private class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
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

            public void OnPointerExit(PointerEventData eventData)
            {
                if (onHoldChanged != null)
                {
                    onHoldChanged(false);
                }
            }
        }
    }
}
