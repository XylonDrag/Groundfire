using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Garage hangar view (2026-11-29, Jesse): when the player enters
    /// a garage, their current vehicle is shown standing inside the
    /// sci-fi hangar (Galaxy on Fire 2 style), with the garage tab UI
    /// over it and a LEAVE button to exit the hangar.
    ///
    /// How it works:
    /// - The hangar GLB (Resources/Hangar/sci-fi_hanger_81_sz16.glb,
    ///   stored as .glb.bytes so Unity imports it as a TextAsset)
    ///   is loaded once through RuntimeGlbLoader.LoadGlbParts — one
    ///   mesh per part, each with its own material. The parts path
    ///   is what understands KHR_materials_pbrSpecularGlossiness,
    ///   which carries ALL of this file's colour data (its
    ///   pbrMetallicRoughness is empty — the single-mesh path would
    ///   ship it grey). The giant Background backdrop plane is
    ///   skipped by node name.
    /// - The hangar comes to the vehicle, NOT the other way round:
    ///   the player vehicle is NEVER moved. GameManager.SaveGame
    ///   stores the vehicle position, and GarageZone saves right
    ///   after OpenGarage — teleporting the vehicle into a remote
    ///   hangar would save the hangar position as the player's
    ///   position. Show() places the hangar root at the vehicle's
    ///   position and heading, floor under its tyres.
    /// - The MAIN camera is reused: the ChaseCamera component is
    ///   disabled and the camera is driven to a front-right
    ///   three-quarter framing of the vehicle, viewport rect set to
    ///   the left half of the screen (the garage panel covers the
    ///   right half). On Hide() the chase camera is re-enabled and
    ///   lerps back to the chase view on its own; the viewport
    ///   returns to full screen.
    /// - HUD + touch controls are hidden while shown (the garage dim
    ///   is transparent over the hangar area, so they would otherwise
    ///   show through the hangar view); their prior visibility is
    ///   restored on Hide(). A free-look orbit is turned off on
    ///   entry so the LOOK toggle state is clean on exit.
    /// - While shown, LateUpdate tracks the live player vehicle: a
    ///   SWITCH in the garage respawns it at the same spot, and the
    ///   hangar root + camera framing follow it.
    /// - 2026-11-30 (Jesse): GoF2-style hangar — a two-finger drag
    ///   (right-drag with a mouse) PANS the camera around inside
    ///   the hangar, clamped so it stays inside the shell; and
    ///   3–4 other ships park in bays around the featured one
    ///   (the player's other owned vehicles first, garage
    ///   vehicles as fillers), built as static display models
    ///   with no gameplay components.
    /// - 2026-11-30 (Jesse): GoF2-style showroom lighting in
    ///   every hangar — a strong overhead key spot on the featured
    ///   vehicle, a cool rim spot from behind, and two warm fills,
    ///   tinted per environment (Ground / Sky / Space / Underwater)
    ///   on every Show. The rig is parented to the hangar root, so
    ///   it follows whatever is featured with no per-vehicle code.
    /// - 2026-11-30 (Jesse): spin the VEHICLE in the hangar, like
    ///   a showroom turntable — a drag that starts ON the featured
    ///   vehicle rotates the vehicle itself in yaw, and a SPIN
    ///   button (bottom-left of the hangar half, tap to toggle)
    ///   auto-rotates it. The spin is visual-only: the live
    ///   vehicle's heading is never changed in the controller, so
    ///   leaving the hangar restores its exact world facing.
    /// - 2026-11-30 (Jesse): preview windows behind the featured
    ///   vehicle — live views of the landscape outside the hangar:
    ///   a big screen exactly over the back-wall window opening
    ///   and a smaller one above the front doors, fed by low-res
    ///   cameras just outside the walls rendering the real world
    ///   at that garage, so every environment shows its own
    ///   landscape, flyers, animals and traffic. The GLB's own
    ///   50%-grey window glass is skipped (it would dim the
    ///   screens). The screen behind the vehicle refreshes at
    ///   5 Hz, the other at 1 Hz; nothing renders while the
    ///   garage is closed.
    ///
    /// If the hangar fails to load, Show() returns false and the
    /// garage opens exactly as before (GarageUI keeps the dim up in
    /// that case) — a missing hangar never breaks the garage.
    /// </summary>
    public class HangarView : MonoBehaviour
    {
        public const string HangarResourcePath = "Hangar/sci-fi_hanger_81_sz16.glb";

        /// <summary>Garage panel covers the right half; the hangar
        /// camera renders the left half.</summary>
        public const float HangarViewportWidth = 0.5f;

        /// <summary>Showroom framing FOV (chase uses 60–72).</summary>
        public const float HangarFov = 50f;

        // The loader (RuntimeGlbLoader) applies the GLB's full node
        // chain — including the root nodes' `matrix` transforms —
        // and outputs metres (scale 1). Measured from the file:
        // net node scale is 0.7509 (the x100 node scale is cancelled
        // by the 0.01 matrix on the "Sci-Fi Hanger.fbx" node and the
        // 0.7509 matrix on the "Sketchfab_model" root), so the built
        // mesh is ALREADY in metres: interior ~24.7 m wide (X
        // +/-12.33) x ~28.3 m long (Z +/-14.14), floor top at
        // -4.02 m, ceiling ~8.15 m above the floor. Do NOT scale the
        // model by 0.01 here — that was the original bug: it shrank
        // the hangar to a 0.25 m dollhouse around the car's tyres
        // (the floor offset self-corrected, so only the size was
        // wrong). The Batmobile (5.69 m) and the Mammoth (7.5 m)
        // both fit with clear space around them.
        // Fallback floor-top (metres) if no Floor part is found —
        // the measured value from the shipped file.
        private const float FallbackFloorTop = -4.02f;

        public bool IsShown { get; private set; }

        /// <summary>
        /// 2026-11-29 jump gate (Jesse: same hangar GLB for every
        /// garage, but the view outside must reflect the environment
        /// — in space the player sees ships flying by outside):
        /// which world the garage's hangar sits in. The hangar model
        /// is the SAME everywhere; this only records the environment
        /// so the outside view (traffic, sky, water) can key off it.
        /// Set by the dock zone on trigger enter, before the garage
        /// opens; Hide() resets to Ground. The Sky / Underwater
        /// values belong to the ocean agent's stations — call
        /// SetEnvironment, do not redefine this enum.
        /// 2026-11-30 (Jesse: underground mine): Underground belongs
        /// to the mine stations (MineStations) — the hangar GLB is
        /// the same everywhere, but the showroom lighting tints
        /// amber for the mine lamps and the preview-window cameras
        /// render tunnel rock, not sky. A NEW value, not Ground:
        /// Ground would be a lie 500 m down (and the window view
        /// would be expected to show the desert), while Underground
        /// lets the lighting + any later per-environment logic key
        /// off the mine. The only consumers are the lighting switch
        /// below (explicit case) and the parked-filler ternary
        /// (Underground != Underwater, so land fillers — correct).
        /// </summary>
        public enum HangarEnvironment { Ground, Sky, Space, Underwater, Underground }

        public static HangarEnvironment CurrentEnvironment { get; private set; } = HangarEnvironment.Ground;

        public static void SetEnvironment(HangarEnvironment env)
        {
            CurrentEnvironment = env;
        }

        private GameObject hangarRoot;
        private Transform hangarModel;
        private bool hangarBuilt;
        private bool hangarFailed;
        // 2026-11-30 (Jesse): GoF2-style showroom lighting — a
        // strong overhead key spot on the featured vehicle, a cool
        // rim spot from behind, and the two warm fills. All four
        // lights are children of the hangar root, which PlaceHangar
        // puts at the featured vehicle's position and heading, so
        // the rig follows whatever is featured (owned vehicle,
        // unowned preview, spun vehicle) with no per-vehicle code.
        // URP per-object additional-light limit is 4
        // (GroundfireURPAsset m_AdditionalLightsPerObjectLimit) —
        // this rig is exactly 4, so every object in the hangar gets
        // all of them. Do NOT add a fifth light expecting it to
        // work: it would be silently dropped for some objects.
        // Cached so ApplyEnvironmentLighting can tint the whole rig
        // by hangar environment on every Show.
        private Light[] fillLights;
        private Light keySpotLight;
        private Light rimSpotLight;

        /// <summary>Key spot: height above the floor (ceiling is
        /// ~8.15 m), 70° cone, range 16 m, intensity 12. Pool
        /// radius 4.55 m at vehicle height — covers the longest
        /// vehicle (Mammoth 7.5 m, half-length 3.75 m) — and
        /// 5.25 m at the floor, so the parked bays (8 m out) stay
        /// outside the bright pool and read dimmer than the
        /// featured vehicle.</summary>
        private const float KeySpotHeight = 7.5f;
        private const float KeySpotAngle = 70f;
        private const float KeySpotRange = 16f;
        private const float KeySpotIntensity = 12f;

        /// <summary>Rim spot: high behind the vehicle, aimed at
        /// its centre (0, 1, 0), 40° cone, range 18 m, intensity 8.
        /// The whole featured vehicle sits 6–11° off the cone axis
        /// (inside); all four parked bays sit 25–55° off it
        /// (outside), so the rim light separates the featured
        /// vehicle from the dark bay without lighting the bays.</summary>
        private static readonly Vector3 RimSpotLocalPos = new Vector3(0f, 6.5f, -11f);
        private static readonly Vector3 RimSpotLocalTarget = new Vector3(0f, 1f, 0f);
        private const float RimSpotAngle = 40f;
        private const float RimSpotRange = 18f;
        private const float RimSpotIntensity = 8f;

        private Camera mainCamera;
        private ChaseCamera chaseCamera;
        private Rect savedViewport = new Rect(0f, 0f, 1f, 1f);
        private Transform shownVehicle;
        private bool savedHudVisible = true;
        private bool savedControlsVisible = true;
        private bool cameraSnapped;

        // 2026-11-29 (Jesse): hangar orbit — drag on the hangar
        // (left) half of the screen to rotate the camera around the
        // vehicle. Yaw offset in degrees from the default
        // front-right three-quarter framing; full 360° orbit, the
        // distance and height never change. Reset on every Show().
        private float orbitYawOffset;
        private int orbitTouchId = -1;
        private float orbitLastX;
        private bool orbitMouseDragging;

        /// <summary>Orbit speed: degrees of yaw per pixel dragged.</summary>
        private const float OrbitDegreesPerPixel = 0.25f;

        // 2026-11-30 (Jesse): hangar pan — move the camera's look
        // target around inside the hangar. panOffset is hangar-local
        // metres (x = right, y = forward/+Z of the hangar frame),
        // clamped so the target never leaves the floor. The camera
        // position itself is clamped separately in FramingWithPan so
        // it can never end up under the floor or outside the walls.
        private Vector2 panOffset;
        private int panTouchA = -1;
        private int panTouchB = -1;
        private Vector2 panLastMid;
        private bool panMouseDragging;
        private Vector2 panLastMouse;

        /// <summary>Pan target clamp (hangar-local metres). Interior
        /// is ~24.7 m wide (X +/-12.33) x ~28.3 m long (Z +/-14.14).</summary>
        private const float PanMaxX = 8f;
        private const float PanMaxZ = 9f;

        /// <summary>Camera position clamp (hangar-local metres):
        /// inside the walls, above the floor, below the ceiling
        /// (~8.15 m above the floor).</summary>
        private const float PanCameraMaxX = 11f;
        private const float PanCameraMaxZ = 13f;
        private const float PanCameraMinY = 0.8f;
        private const float PanCameraMaxY = 7.5f;

        // 2026-11-30 (Jesse): hangar vehicle spin — rotate the
        // FEATURED vehicle itself, showroom-turntable style. The
        // spin turns the visual Body child (and the preview model,
        // when one is shown), NOT the vehicle root: the root's
        // rotation is re-asserted every frame by
        // VehicleController, so a root spin never showed on the
        // phone. The Body is the only thing the player sees, and
        // nothing else writes its local rotation — so the spin
        // always lands. Base local yaw is captured at Show() /
        // switch, so a vehicle whose Body is pre-rotated keeps its
        // facing. The controller's internal heading is never
        // touched, so Hide() restores the exact world facing and
        // the save (position only, no rotation) is never involved.
        // Reset on every Show() and on every vehicle switch, like
        // the pan. The parked display ships never spin — only the
        // featured vehicle.
        private float spinYawOffset;
        private float snapshotYaw;
        private Transform spinBody;
        private Vector3 spinBodyBaseEuler;
        private Vector3 framingForward = Vector3.forward;
        private int spinTouchId = -1;
        private float spinLastX;
        private bool spinMouseDragging;
        private bool spinAutoActive;
        private GameObject spinCanvasGO;
        private GameObject spinButtonGO;
        private Text spinButtonLabel;
        private Image spinButtonImage;

        /// <summary>Spin speed: degrees of vehicle yaw per pixel
        /// dragged (same feel as the orbit).</summary>
        private const float SpinDegreesPerPixel = 0.25f;

        /// <summary>Auto-spin speed: degrees per second while the
        /// SPIN button toggle is on.</summary>
        private const float SpinAutoDegreesPerSecond = 30f;

        // 2026-11-30 (Jesse): preview windows — a live view of the
        // landscape outside the hangar, behind the featured vehicle.
        // The GLB's own back-wall glass is a 50%-grey pane on a solid
        // wall (the Sketchfab scene showed a painted Backdrop through
        // it, and the Backdrop is skipped), so it can never show the
        // real landscape. Instead the glass is skipped in EnsureBuilt
        // and two live screens take its place: a big one exactly over
        // the back-wall window opening (20.1 x 4.5 m, framed by the
        // model's own chrome trim) and a smaller one above the front
        // doors, so a window stays behind the featured vehicle from
        // both halves of the camera's orbit. Each screen is fed by a
        // low-res camera sitting just outside the hangar wall, looking
        // out at the REAL world at that garage — desert, forest,
        // savanna, jungle, winter, mountains, underwater, sky, space
        // or the moon — including the flyers, animals, traffic ships
        // and submersibles that are actually out there (no staged
        // populations: the cameras render the live scene). The
        // cameras render on a timer (5 Hz for the screen behind the
        // vehicle, 1 Hz for the other), never every frame, and only
        // while the hangar is shown.
        private const int WindowTextureWidth = 640;
        private const int WindowTextureHeight = 360;
        private const float WindowRefreshInterval = 0.2f;

        // Back screen: exactly over the GLB's own window opening
        // (20.1 x 4.5 m at local y 1.77..6.27, z -14.03), grown by
        // 0.2 m a side so the opening stays covered at oblique
        // angles. The model's chrome trim protrudes in front of it
        // and frames it like a real window. Front screen: above
        // the hangar doors (doors top out at y 1.34), so a window
        // stays behind the vehicle from the back half of the orbit
        // too. At near-exact side angles a screen is hidden
        // (UpdateWindowScreenEdgeOnVisibility) instead of
        // collapsing to a thin bright bar in front of the ship.
        private static readonly Vector3 BackWindowScreenSize = new Vector3(20.5f, 4.9f, 1f);
        private static readonly Vector3 BackWindowScreenPos = new Vector3(0f, 4.02f, -13.95f);
        private static readonly Vector3 BackWindowFrameSize = new Vector3(21.3f, 5.7f, 1f);
        private static readonly Vector3 BackWindowFramePos = new Vector3(0f, 4.02f, -13.98f);
        private static readonly Vector3 FrontWindowScreenSize = new Vector3(15f, 3.5f, 1f);
        private static readonly Vector3 FrontWindowScreenPos = new Vector3(0f, 3.75f, 13.85f);
        private static readonly Vector3 FrontWindowFrameSize = new Vector3(15.8f, 4.3f, 1f);
        private static readonly Vector3 FrontWindowFramePos = new Vector3(0f, 3.75f, 13.88f);

        private Camera backWindowCamera;
        private Camera frontWindowCamera;
        private RenderTexture backWindowRT;
        private RenderTexture frontWindowRT;
        private GameObject backWindowScreenGO;
        private GameObject backWindowFrameGO;
        private GameObject frontWindowScreenGO;
        private GameObject frontWindowFrameGO;
        // 2026-12-01 (Jesse): a screen seen nearly edge-on
        // collapses to a thin bright bar (the pale-cyan slab in
        // the Canopy screenshot) that reads as hangar
        // architecture blocking the ship. A screen that
        // foreshortened shows nothing readable, so it (and its
        // frame) are hidden while |dot(camera forward, screen
        // normal)| is under this. 0.15 = ~8.6 deg off edge-on.
        private const float WindowEdgeOnHideDot = 0.15f;
        private float windowRefreshTimer;
        private int windowRefreshTick;
        private bool windowsBuilt;

        /// <summary>
        /// 2026-12-01 (Jesse): the frame in which each window camera
        /// was enabled for a refresh (-1 = not enabled). The cameras
        /// are rendered by the pipeline for exactly one frame (see
        /// RequestWindowRender) and switched off again the next
        /// LateUpdate, so the 5 Hz / 1 Hz throttle survives without
        /// a second full-rate scene render.
        /// </summary>
        private int backWindowEnabledFrame = -1;
        private int frontWindowEnabledFrame = -1;

        // 2026-11-30 (Jesse): GoF2-style parked ships — bays around
        // the featured vehicle. Front bays sit ahead of it (the
        // default camera looks from the front-right, so they frame
        // the shot); rear bays sit behind it. Yaws are small angles
        // off facing +Z so the row reads as parked, not paraded.
        // A 7.5 m Mammoth in any bay stays inside the shell
        // (x to +/-9.9, z to +/-10.9).
        private const int ParkedBayCount = 4;
        private static readonly Vector3[] ParkedBayLocalPos = new Vector3[]
        {
            new Vector3(-8f, 0f, 6.5f),
            new Vector3(8f, 0f, 6.5f),
            new Vector3(-8f, 0f, -7f),
            new Vector3(8f, 0f, -7f),
        };
        private static readonly float[] ParkedBayLocalYaw = new float[] { 14f, -14f, -10f, 10f };

        /// <summary>Filler bays when the player owns fewer than 4
        /// other parkable vehicles: stock garage vehicles, in a
        /// fixed order so the hangar reads the same every visit.</summary>
        private static readonly VehicleId[] ParkedFillerIds = new VehicleId[]
        {
            VehicleId.Duster, VehicleId.Bulwark, VehicleId.Mammoth, VehicleId.DeLorean,
        };

        /// <summary>Filler bays at the underwater station: the Deep
        /// submarines, not land vehicles.</summary>
        private static readonly VehicleId[] ParkedFillerSubIds = new VehicleId[]
        {
            VehicleId.SubIno, VehicleId.SubOkeanos, VehicleId.SubTriops, VehicleId.SubDagon,
        };

        private readonly List<GameObject> parkedRoots = new List<GameObject>();

        // 2026-11-30 (Jesse): try-before-you-buy hangar preview —
        // tapping an unowned vehicle shows THAT vehicle featured in
        // the hangar without buying it. The preview is a display-only
        // build (BuildDisplayVehicle / BuildDisplayModVehicle: no
        // gameplay components, colliders off), parented to the live
        // vehicle at local origin so it stands exactly where the
        // featured vehicle stands and follows the hangar spin
        // (ApplySpin rotates the live vehicle; the preview rides
        // along). The live vehicle's own renderers are hidden while
        // it lasts — its colliders stay live, which is what makes
        // SpinHit claim a drag starting on the preview model.
        // Nothing is purchased, equipped or saved: CurrentVehicle,
        // OwnedVehicles and the save file are untouched, and the
        // preview can never be driven — CloseGarage, buying or
        // switching all clear it first.
        private GameObject previewRoot;
        private readonly List<Renderer> hiddenLiveRenderers = new List<Renderer>();

        /// <summary>Built-in vehicle currently previewed, if any.</summary>
        public VehicleId? PreviewVehicleId { get; private set; }

        /// <summary>Mod vehicle currently previewed, if any.</summary>
        public string PreviewModId { get; private set; }

        /// <summary>True while a preview model is the featured vehicle.</summary>
        public bool IsPreviewing { get { return previewRoot != null; } }

        /// <summary>
        /// What the camera sizes its framing from: the preview model
        /// while one is shown (its own collider sizes the shot, so a
        /// 7.5 m Mammoth preview is not framed at Batmobile
        /// distance), else the live player vehicle. Same position
        /// either way — the preview is parented to the live vehicle
        /// at local origin.
        /// </summary>
        private Transform FeaturedTransform
        {
            get { return previewRoot != null ? previewRoot.transform : shownVehicle; }
        }

        /// <summary>
        /// Shows the hangar around the given vehicle (the player's
        /// live vehicle). Returns false when the hangar or the camera
        /// is unavailable — the caller opens the garage without the
        /// hangar view in that case.
        /// </summary>
        public bool Show(Transform vehicle)
        {
            if (vehicle == null)
            {
                Debug.LogWarning("[HangarView] Show called with no vehicle.");
                return false;
            }
            // 2026-11-30 preview: never carry a stale preview into a
            // fresh hangar visit (Hide clears it, but be safe).
            ClearPreview();
            EnsureBuilt();
            if (!hangarBuilt)
            {
                return false;
            }
            if (chaseCamera == null)
            {
                chaseCamera = FindFirstObjectByType<ChaseCamera>();
            }
            if (chaseCamera != null)
            {
                mainCamera = chaseCamera.GetComponent<Camera>();
            }
            if (mainCamera == null)
            {
                Debug.LogWarning("[HangarView] No main camera (ChaseCamera) found.");
                return false;
            }

            savedViewport = mainCamera.rect;
            savedHudVisible = HUD.IsCreated && HUD.Instance.IsHUDVisible;
            savedControlsVisible = MobileControls.IsCreated && MobileControls.Instance.IsVisible;

            if (chaseCamera.FreeLookEnabled)
            {
                chaseCamera.SetFreeLook(false);
            }

            PlaceHangar(vehicle);
            ApplyEnvironmentLighting();
            hangarRoot.SetActive(true);

            chaseCamera.enabled = false;
            mainCamera.rect = new Rect(0f, 0f, HangarViewportWidth, 1f);
            mainCamera.fieldOfView = HangarFov;

            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(false);
            }
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(false);
            }

            shownVehicle = vehicle;
            cameraSnapped = false;
            orbitYawOffset = 0f;
            orbitTouchId = -1;
            orbitMouseDragging = false;
            panOffset = Vector2.zero;
            panTouchA = -1;
            panTouchB = -1;
            panMouseDragging = false;
            // 2026-11-30 vehicle spin: the spin starts from the
            // vehicle's true heading, and the camera frames from
            // that heading — not the live forward, or the camera
            // would swing around with the vehicle and no spin
            // would be visible.
            spinYawOffset = 0f;
            spinTouchId = -1;
            spinMouseDragging = false;
            spinAutoActive = false;
            snapshotYaw = vehicle.eulerAngles.y;
            ResolveSpinBody();
            framingForward = vehicle.forward;
            framingForward.y = 0f;
            if (framingForward.sqrMagnitude < 0.001f)
            {
                framingForward = Vector3.forward;
            }
            else
            {
                framingForward.Normalize();
            }
            EnsureSpinButton();
            if (spinCanvasGO != null)
            {
                UpdateSpinButtonVisual();
                spinCanvasGO.SetActive(true);
            }
            IsShown = true;
            RefreshParkedShips();
            SnapCameraToVehicle();
            RefreshWindowViews();
            return true;
        }

        /// <summary>
        /// Exits the hangar: hides it, restores the chase camera
        /// (which lerps back on its own), the full viewport, and the
        /// HUD / touch controls. Safe to call when not shown.
        /// </summary>
        public void Hide()
        {
            if (!IsShown)
            {
                return;
            }
            IsShown = false;
            // 2026-11-30 preview: drop the preview model and show
            // the live vehicle again before the chase camera takes
            // over (IsShown is already false, so this skips the
            // parked-ship refresh / camera snap).
            ClearPreview();
            DestroyParkedShips();
            panTouchA = -1;
            panTouchB = -1;
            panMouseDragging = false;
            // 2026-11-30 vehicle spin: the spin is visual-only —
            // restore the vehicle's true heading before the chase
            // camera takes over, so leaving the hangar never
            // changes the vehicle's facing in the world.
            spinTouchId = -1;
            spinMouseDragging = false;
            spinAutoActive = false;
            RestoreVehicleYaw();
            if (spinCanvasGO != null)
            {
                spinCanvasGO.SetActive(false);
            }
            // 2026-11-29 jump gate: the hangar environment resets to
            // Ground when the garage closes (the dock zone sets it
            // again on the next entry).
            CurrentEnvironment = HangarEnvironment.Ground;
            shownVehicle = null;
            // 2026-12-01 (Jesse): the preview-window cameras are
            // switched off outright on close, so one enabled for a
            // refresh can never keep rendering every frame after the
            // garage is gone (hangarRoot going inactive would stop
            // them too; this is the explicit half).
            if (backWindowCamera != null)
            {
                backWindowCamera.enabled = false;
            }
            backWindowEnabledFrame = -1;
            if (frontWindowCamera != null)
            {
                frontWindowCamera.enabled = false;
            }
            frontWindowEnabledFrame = -1;
            if (hangarRoot != null)
            {
                hangarRoot.SetActive(false);
            }
            if (mainCamera != null)
            {
                mainCamera.rect = savedViewport;
            }
            if (chaseCamera != null)
            {
                chaseCamera.enabled = true;
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(savedHudVisible);
            }
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(savedControlsVisible);
            }
        }

        /// <summary>
        /// Frames the camera on the shown vehicle right now (no
        /// smoothing). Used by Show() and by the headless repro.
        /// </summary>
        public void SnapCameraToVehicle()
        {
            if (!IsShown || mainCamera == null || shownVehicle == null)
            {
                return;
            }
            Vector3 cameraPos;
            Vector3 lookAt;
            FramingWithPan(out cameraPos, out lookAt);
            mainCamera.transform.position = cameraPos;
            mainCamera.transform.LookAt(lookAt);
            cameraSnapped = true;
        }

        private void LateUpdate()
        {
            if (!IsShown || mainCamera == null)
            {
                return;
            }
            // Follow the LIVE player vehicle: a SWITCH in the garage
            // respawns it at the same spot, and the hangar + camera
            // follow the new instance.
            Transform current = shownVehicle;
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                current = GameManager.Instance.PlayerVehicle.transform;
            }
            if (current != null && current != shownVehicle)
            {
                // 2026-11-30 vehicle spin: the old vehicle leaves
                // with its true heading restored (it is being
                // replaced, but never leave a spun transform
                // behind), and the spin restarts from the new
                // vehicle's heading.
                spinTouchId = -1;
                spinMouseDragging = false;
                spinAutoActive = false;
                RestoreVehicleYaw();
                shownVehicle = current;
                spinYawOffset = 0f;
                snapshotYaw = shownVehicle.eulerAngles.y;
                ResolveSpinBody();
                framingForward = shownVehicle.forward;
                framingForward.y = 0f;
                if (framingForward.sqrMagnitude < 0.001f)
                {
                    framingForward = Vector3.forward;
                }
                else
                {
                    framingForward.Normalize();
                }
                UpdateSpinButtonVisual();
                PlaceHangar(shownVehicle);
                RefreshParkedShips();
                cameraSnapped = false;
            }
            // 2026-11-30 preview: the preview is parented to the
            // live vehicle — if that vehicle was respawned or
            // destroyed under us (a switch that did not go through
            // the garage actions), the preview is stale: drop it
            // and show the real vehicle again.
            if (previewRoot != null
                && (shownVehicle == null || previewRoot.transform.parent != shownVehicle))
            {
                ClearPreview();
            }
            if (shownVehicle == null)
            {
                return;
            }
            UpdateOrbitDrag();
            UpdatePanDrag();
            UpdateSpinDrag();
            ApplySpin();
            UpdateWindowViews();
            Vector3 cameraPos;
            Vector3 lookAt;
            FramingWithPan(out cameraPos, out lookAt);
            if (!cameraSnapped)
            {
                mainCamera.transform.position = cameraPos;
                mainCamera.transform.LookAt(lookAt);
                cameraSnapped = true;
                UpdateWindowScreenEdgeOnVisibility();
                return;
            }
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, cameraPos, k);
            mainCamera.transform.LookAt(lookAt);
            UpdateWindowScreenEdgeOnVisibility();
        }

        /// <summary>
        /// 2026-11-29 (Jesse): drag-to-orbit while the hangar is
        /// shown. Only touches that START on the hangar (left) half
        /// of the screen orbit — the garage panel covers the right
        /// half, and its buttons (incl. LEAVE) must never orbit.
        /// Touch on the phone; mouse in the editor. A drag that
        /// starts on the panel is ignored entirely.
        /// </summary>
        private void UpdateOrbitDrag()
        {
            float hangarEdgeX = Screen.width * HangarViewportWidth;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (orbitTouchId < 0)
                    {
                        if (touch.phase == TouchPhase.Began
                            && touch.position.x < hangarEdgeX
                            && !TouchBeganOnSpinButton(touch.position))
                        {
                            // 2026-11-30 vehicle spin: a drag that
                            // starts ON the featured vehicle spins
                            // the vehicle itself, not the camera.
                            // Only the first finger can spin — a
                            // second finger is the pan gesture.
                            if (spinTouchId < 0 && Input.touchCount == 1
                                && SpinHit(touch.position))
                            {
                                spinTouchId = touch.fingerId;
                                spinLastX = touch.position.x;
                                SetSpinAutoActive(false);
                            }
                            else
                            {
                                orbitTouchId = touch.fingerId;
                                orbitLastX = touch.position.x;
                            }
                        }
                    }
                    else if (touch.fingerId == orbitTouchId)
                    {
                        if (touch.phase == TouchPhase.Moved)
                        {
                            orbitYawOffset += (touch.position.x - orbitLastX) * OrbitDegreesPerPixel;
                            orbitLastX = touch.position.x;
                        }
                        else if (touch.phase == TouchPhase.Ended
                            || touch.phase == TouchPhase.Canceled)
                        {
                            orbitTouchId = -1;
                        }
                    }
                }
                return;
            }
            if (Input.GetMouseButtonDown(0) && Input.mousePosition.x < hangarEdgeX
                && !TouchBeganOnSpinButton(Input.mousePosition))
            {
                // 2026-11-30 vehicle spin: a left-drag starting ON
                // the featured vehicle spins it; starting anywhere
                // else orbits the camera as before.
                if (SpinHit(Input.mousePosition))
                {
                    spinMouseDragging = true;
                    spinLastX = Input.mousePosition.x;
                    SetSpinAutoActive(false);
                }
                else
                {
                    orbitMouseDragging = true;
                    orbitLastX = Input.mousePosition.x;
                }
            }
            else if (Input.GetMouseButton(0) && orbitMouseDragging)
            {
                orbitYawOffset += (Input.mousePosition.x - orbitLastX) * OrbitDegreesPerPixel;
                orbitLastX = Input.mousePosition.x;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                orbitMouseDragging = false;
                spinMouseDragging = false;
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): hangar pan — two-finger drag moves
        /// the camera's look target around the hangar floor (mouse:
        /// right-drag). One-finger drag stays orbit, and a second
        /// finger cancels any orbit in progress. Both pan touches
        /// must start on the hangar half — the garage panel's
        /// buttons must never pan. The target moves with the
        /// finger's screen direction, projected onto the floor.
        /// </summary>
        private void UpdatePanDrag()
        {
            float hangarEdgeX = Screen.width * HangarViewportWidth;
            if (Input.touchCount >= 2)
            {
                if (panTouchA < 0)
                {
                    Touch t0 = Input.GetTouch(0);
                    Touch t1 = Input.GetTouch(1);
                    if ((t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
                        && t0.position.x < hangarEdgeX && t1.position.x < hangarEdgeX)
                    {
                        panTouchA = t0.fingerId;
                        panTouchB = t1.fingerId;
                        panLastMid = (t0.position + t1.position) * 0.5f;
                        // A second finger ends the orbit drag — the
                        // camera pans now, it does not also yaw.
                        orbitTouchId = -1;
                        // 2026-11-30 vehicle spin: the pan takes
                        // over from a spin drag too.
                        spinTouchId = -1;
                        spinMouseDragging = false;
                    }
                }
                else
                {
                    Touch ta;
                    Touch tb;
                    if (TryGetTouch(panTouchA, out ta) && TryGetTouch(panTouchB, out tb))
                    {
                        Vector2 mid = (ta.position + tb.position) * 0.5f;
                        if (ta.phase == TouchPhase.Moved || tb.phase == TouchPhase.Moved)
                        {
                            PanByScreenDelta(mid - panLastMid);
                        }
                        panLastMid = mid;
                        if (ta.phase == TouchPhase.Ended || ta.phase == TouchPhase.Canceled
                            || tb.phase == TouchPhase.Ended || tb.phase == TouchPhase.Canceled)
                        {
                            panTouchA = -1;
                            panTouchB = -1;
                        }
                    }
                    else
                    {
                        panTouchA = -1;
                        panTouchB = -1;
                    }
                }
                return;
            }
            if (panTouchA >= 0)
            {
                panTouchA = -1;
                panTouchB = -1;
            }
            if (Input.GetMouseButtonDown(1) && Input.mousePosition.x < hangarEdgeX)
            {
                panMouseDragging = true;
                panLastMouse = Input.mousePosition;
            }
            else if (Input.GetMouseButton(1) && panMouseDragging)
            {
                Vector2 mouse = Input.mousePosition;
                PanByScreenDelta(mouse - panLastMouse);
                panLastMouse = mouse;
            }
            else if (Input.GetMouseButtonUp(1))
            {
                panMouseDragging = false;
            }
        }

        private bool TryGetTouch(int fingerId, out Touch touch)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.fingerId == fingerId)
                {
                    touch = t;
                    return true;
                }
            }
            touch = default(Touch);
            return false;
        }

        /// <summary>
        /// Moves the pan target by a screen-space drag delta: right
        /// is the camera's ground-projected right, up is its
        /// ground-projected forward. Scale follows the framing
        /// distance (~0.02 m/px at Batmobile range), clamped to the
        /// floor bounds.
        /// </summary>
        private void PanByScreenDelta(Vector2 deltaPx)
        {
            if (mainCamera == null || FeaturedTransform == null || hangarRoot == null)
            {
                return;
            }
            float dist = FramingDistance(VehicleLength(FeaturedTransform));
            float metresPerPixel = dist * 0.0022f;
            Vector3 camRight = mainCamera.transform.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude < 0.001f)
            {
                camRight = Vector3.right;
            }
            else
            {
                camRight.Normalize();
            }
            Vector3 camFwd = mainCamera.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude < 0.001f)
            {
                camFwd = Vector3.forward;
            }
            else
            {
                camFwd.Normalize();
            }
            Vector3 worldDelta = (camRight * deltaPx.x + camFwd * deltaPx.y) * metresPerPixel;
            Vector3 localDelta = hangarRoot.transform.InverseTransformDirection(worldDelta);
            panOffset.x = Mathf.Clamp(panOffset.x + localDelta.x, -PanMaxX, PanMaxX);
            panOffset.y = Mathf.Clamp(panOffset.y + localDelta.z, -PanMaxZ, PanMaxZ);
        }

        // ------------------------------------------------------------------
        // Vehicle spin (2026-11-30, Jesse — showroom turntable)
        // ------------------------------------------------------------------

        /// <summary>
        /// Drives a claimed spin drag: horizontal movement rotates
        /// the featured vehicle in yaw. Touch and mouse share the
        /// claim made in UpdateOrbitDrag. A drag that starts on the
        /// SPIN button never reaches here (it is excluded at claim
        /// time — the button owns that press).
        /// </summary>
        private void UpdateSpinDrag()
        {
            if (spinTouchId >= 0)
            {
                Touch touch;
                if (!TryGetTouch(spinTouchId, out touch))
                {
                    spinTouchId = -1;
                    return;
                }
                if (touch.phase == TouchPhase.Moved)
                {
                    spinYawOffset += (touch.position.x - spinLastX) * SpinDegreesPerPixel;
                    spinLastX = touch.position.x;
                }
                else if (touch.phase == TouchPhase.Ended
                    || touch.phase == TouchPhase.Canceled)
                {
                    spinTouchId = -1;
                }
                return;
            }
            if (spinMouseDragging)
            {
                if (Input.GetMouseButton(0))
                {
                    spinYawOffset += (Input.mousePosition.x - spinLastX) * SpinDegreesPerPixel;
                    spinLastX = Input.mousePosition.x;
                }
                else
                {
                    spinMouseDragging = false;
                }
            }
        }

        /// <summary>
        /// Resolves the spin target for the shown vehicle: the
        /// "Body" child that carries the visible mesh, plus its
        /// base local yaw (kept, so a pre-rotated Body holds its
        /// facing). Called at Show() and on every vehicle switch.
        /// Null when the vehicle has no Body child — ApplySpin
        /// then falls back to spinning the root.
        /// </summary>
        private void ResolveSpinBody()
        {
            spinBody = null;
            spinBodyBaseEuler = Vector3.zero;
            if (shownVehicle == null)
            {
                return;
            }
            Transform body = shownVehicle.Find("Body");
            if (body != null)
            {
                spinBody = body;
                spinBodyBaseEuler = body.localEulerAngles;
            }
        }

        /// <summary>
        /// Applies the spin to the featured vehicle's VISIBLE
        /// mesh. Runs in LateUpdate. The spin turns the Body
        /// child's local yaw (or the preview model, when one is
        /// shown — the live Body's renderers are hidden then), so
        /// it can never be undone by VehicleController re-asserting
        /// the root's heading for the frame. The controller's
        /// heading, and therefore the world facing on exit, is
        /// never changed. Falls back to the root when a vehicle
        /// has no Body child.
        /// </summary>
        private void ApplySpin()
        {
            if (shownVehicle == null)
            {
                return;
            }
            if (spinAutoActive)
            {
                spinYawOffset += SpinAutoDegreesPerSecond * Time.deltaTime;
            }
            // Preview shown: spin the preview model (parented at
            // local origin, base rotation identity) instead of the
            // hidden live Body.
            if (previewRoot != null)
            {
                previewRoot.transform.localRotation =
                    Quaternion.Euler(0f, spinYawOffset, 0f);
                return;
            }
            if (spinBody != null)
            {
                spinBody.localRotation = Quaternion.Euler(
                    spinBodyBaseEuler.x,
                    spinBodyBaseEuler.y + spinYawOffset,
                    spinBodyBaseEuler.z);
                return;
            }
            Vector3 e = shownVehicle.eulerAngles;
            shownVehicle.rotation = Quaternion.Euler(e.x, snapshotYaw + spinYawOffset, e.z);
        }

        /// <summary>
        /// Restores the shown vehicle's true heading (the snapshot
        /// taken at Show() / vehicle switch) and re-syncs the
        /// controller's internal heading to it, so the vehicle
        /// leaves the hangar facing exactly the way it entered.
        /// Safe when the vehicle is already gone (destroyed
        /// objects compare null).
        /// </summary>
        private void RestoreVehicleYaw()
        {
            if (shownVehicle == null)
            {
                return;
            }
            Vector3 e = shownVehicle.eulerAngles;
            shownVehicle.rotation = Quaternion.Euler(e.x, snapshotYaw, e.z);
            VehicleController controller = shownVehicle.GetComponent<VehicleController>();
            if (controller != null)
            {
                controller.SyncHeading();
            }
            // 2026-11-30 spin fix: the spin lives on the Body
            // child (and the preview model) — put both back to
            // their base rotation so no spun transform is left
            // behind.
            if (previewRoot != null)
            {
                previewRoot.transform.localRotation = Quaternion.identity;
            }
            if (spinBody != null)
            {
                spinBody.localRotation = Quaternion.Euler(spinBodyBaseEuler);
            }
        }

        /// <summary>
        /// True when a screen point lands on the featured vehicle:
        /// the nearest physics hit along the camera ray belongs to
        /// the vehicle or one of its children. The parked display
        /// ships have their colliders disabled, so they can never
        /// claim a spin; a drag starting on empty floor or a parked
        /// ship orbits the camera instead.
        /// </summary>
        private bool SpinHit(Vector2 screenPosition)
        {
            if (mainCamera == null || shownVehicle == null)
            {
                return false;
            }
            Ray ray = mainCamera.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 100f);
            float nearest = float.MaxValue;
            Transform nearestHit = null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance < nearest)
                {
                    nearest = hits[i].distance;
                    nearestHit = hits[i].transform;
                }
            }
            if (nearestHit == null)
            {
                return false;
            }
            return nearestHit == shownVehicle || nearestHit.IsChildOf(shownVehicle);
        }

        /// <summary>
        /// True when a touch / click began on the SPIN button, so
        /// the orbit and spin drags never claim that press. Same
        /// EventSystem.RaycastAll pattern as ChaseCamera's
        /// TouchBeganOnButton — the garage dim is an Image, not a
        /// Button, so it never matches here.
        /// </summary>
        private bool TouchBeganOnSpinButton(Vector2 screenPosition)
        {
            if (spinButtonGO == null)
            {
                return false;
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
                if (go == spinButtonGO || go.transform.IsChildOf(spinButtonGO.transform))
                {
                    return true;
                }
            }
            return false;
        }

        private void SetSpinAutoActive(bool active)
        {
            if (spinAutoActive == active)
            {
                return;
            }
            spinAutoActive = active;
            UpdateSpinButtonVisual();
        }

        private void UpdateSpinButtonVisual()
        {
            if (spinButtonLabel != null)
            {
                spinButtonLabel.text = spinAutoActive ? "SPINNING" : "SPIN";
            }
            if (spinButtonImage != null)
            {
                spinButtonImage.color = spinAutoActive
                    ? new Color(0.05f, 0.45f, 0.55f, 1f)
                    : new Color(0.08f, 0.30f, 0.38f, 1f);
            }
        }

        /// <summary>
        /// Builds the SPIN button (tap to toggle slow auto-spin) on
        /// its own overlay canvas, bottom-left inside the hangar
        /// half of the screen. The canvas sits above the garage
        /// canvas (sortingOrder 110 vs 100): the garage's full-screen
        /// dim blocks touches even at alpha 0, so a lower canvas
        /// could never receive the tap. The button is shown only
        /// while the hangar is shown.
        /// </summary>
        private void EnsureSpinButton()
        {
            if (spinCanvasGO != null)
            {
                return;
            }
            spinCanvasGO = new GameObject("HangarSpinCanvas");
            Canvas canvas = spinCanvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            CanvasScaler scaler = spinCanvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            spinCanvasGO.AddComponent<GraphicRaycaster>();

            spinButtonGO = new GameObject("SpinButton");
            spinButtonGO.transform.SetParent(spinCanvasGO.transform, false);
            spinButtonImage = spinButtonGO.AddComponent<Image>();
            spinButtonImage.color = new Color(0.08f, 0.30f, 0.38f, 1f);
            Button button = spinButtonGO.AddComponent<Button>();
            button.onClick.AddListener(() => SetSpinAutoActive(!spinAutoActive));

            GameObject labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(spinButtonGO.transform, false);
            spinButtonLabel = labelGO.AddComponent<Text>();
            spinButtonLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            spinButtonLabel.fontSize = 20;
            spinButtonLabel.color = Color.white;
            spinButtonLabel.alignment = TextAnchor.MiddleCenter;
            spinButtonLabel.text = "SPIN";
            spinButtonLabel.raycastTarget = false;
            RectTransform labelRect = spinButtonLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            // Bottom-left of the hangar half, clear of the notch /
            // gesture bar (same safe-area conversion as
            // MobileControls) and clear of the garage panel, which
            // covers the right half.
            RectTransform buttonRect = spinButtonGO.GetComponent<RectTransform>();
            buttonRect.anchorMin = Vector2.zero;
            buttonRect.anchorMax = Vector2.zero;
            float safeLeft = Screen.safeArea.xMin / Screen.width * 1280f;
            float safeBottom = Screen.safeArea.yMin / Screen.height * 720f;
            buttonRect.anchoredPosition = new Vector2(safeLeft + 16f, safeBottom + 16f);
            buttonRect.sizeDelta = new Vector2(132f, 56f);

            spinCanvasGO.SetActive(false);
        }

        /// <summary>
        /// Orbit framing plus the pan offset: the look target and
        /// the camera both shift by the pan, then the camera
        /// position is clamped in hangar-local space so it can
        /// never end up under the floor or outside the walls.
        /// </summary>
        private void FramingWithPan(out Vector3 cameraPos, out Vector3 lookAt)
        {
            // 2026-11-30 vehicle spin: the camera frames from the
            // heading captured at Show() (framingForward), NOT the
            // live vehicle forward — the vehicle spins under a
            // fixed camera, showroom-turntable style. Framing from
            // the live forward would swing the camera around with
            // the vehicle and no spin would be visible.
            FramingForForward(shownVehicle.position, framingForward,
                VehicleLength(FeaturedTransform), orbitYawOffset, out cameraPos, out lookAt);
            if (hangarRoot == null)
            {
                return;
            }
            Vector3 worldPan = hangarRoot.transform.TransformDirection(
                new Vector3(panOffset.x, 0f, panOffset.y));
            cameraPos += worldPan;
            lookAt += worldPan;
            Vector3 local = hangarRoot.transform.InverseTransformPoint(cameraPos);
            local.x = Mathf.Clamp(local.x, -PanCameraMaxX, PanCameraMaxX);
            local.y = Mathf.Clamp(local.y, PanCameraMinY, PanCameraMaxY);
            local.z = Mathf.Clamp(local.z, -PanCameraMaxZ, PanCameraMaxZ);
            cameraPos = hangarRoot.transform.TransformPoint(local);
        }

        // ------------------------------------------------------------------
        // Hangar preview (2026-11-30, Jesse — try before you buy)
        // ------------------------------------------------------------------

        /// <summary>
        /// Shows an unowned built-in vehicle as the featured vehicle.
        /// Returns false when the hangar is not shown or the build
        /// fails — the caller reports that to the player.
        /// </summary>
        public bool ShowPreview(VehicleId id)
        {
            GameObject go = null;
            try
            {
                go = VehicleBuilder.BuildDisplayVehicle(id);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HangarView] Preview build failed for " + id + ": " + e.Message);
                return false;
            }
            if (go == null)
            {
                return false;
            }
            return ShowPreviewRoot(go, id, null);
        }

        /// <summary>
        /// Shows an unowned mod vehicle as the featured vehicle.
        /// Returns false when the hangar is not shown or the build
        /// fails.
        /// </summary>
        public bool ShowPreviewMod(ModVehicleDef def)
        {
            if (def == null)
            {
                return false;
            }
            GameObject go = null;
            try
            {
                go = VehicleBuilder.BuildDisplayModVehicle(def);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HangarView] Preview build failed for mod " + def.Id + ": " + e.Message);
                return false;
            }
            if (go == null)
            {
                return false;
            }
            return ShowPreviewRoot(go, null, def.Id);
        }

        /// <summary>
        /// Clears any preview: destroys the preview model, shows the
        /// live vehicle again, and rebuilds the parked bays (the
        /// previewed vehicle may belong in one). Safe when no preview
        /// is active.
        /// </summary>
        public void ClearPreview()
        {
            if (previewRoot != null)
            {
                Destroy(previewRoot);
                previewRoot = null;
            }
            for (int i = 0; i < hiddenLiveRenderers.Count; i++)
            {
                Renderer r = hiddenLiveRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            hiddenLiveRenderers.Clear();
            PreviewVehicleId = null;
            PreviewModId = null;
            if (!IsShown)
            {
                return;
            }
            RefreshParkedShips();
            SnapCameraToVehicle();
        }

        private bool ShowPreviewRoot(GameObject go, VehicleId? builtInId, string modId)
        {
            if (!IsShown || shownVehicle == null)
            {
                Destroy(go);
                return false;
            }
            ClearPreview();
            // Hide the live vehicle — renderers only, never the
            // GameObject: its controller, heading and colliders stay
            // live, so the spin, the save and the world facing are
            // untouched. Collected BEFORE parenting the preview, so
            // the preview's own renderers stay visible. Only
            // renderers that were on are recorded, so restoring
            // them never switches on a flame that was off.
            hiddenLiveRenderers.Clear();
            Renderer[] live = shownVehicle.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < live.Length; i++)
            {
                if (live[i] != null && live[i].enabled)
                {
                    hiddenLiveRenderers.Add(live[i]);
                    live[i].enabled = false;
                }
            }
            go.name = "Preview_" + (builtInId.HasValue ? builtInId.Value.ToString() : "Mod_" + modId);
            go.transform.SetParent(shownVehicle, false);
            go.transform.localPosition = Vector3.zero;
            // 2026-11-30 spin fix: the preview joins the turntable
            // at the live vehicle's current spun angle instead of
            // snapping back to zero.
            go.transform.localRotation = Quaternion.Euler(0f, spinYawOffset, 0f);
            previewRoot = go;
            PreviewVehicleId = builtInId;
            PreviewModId = modId;
            RefreshParkedShips();
            SnapCameraToVehicle();
            return true;
        }

        // ------------------------------------------------------------------
        // Parked ships (2026-11-30, Jesse — GoF2 style)
        // ------------------------------------------------------------------

        /// <summary>
        /// Rebuilds the parked set: destroys the old display models
        /// and parks the current pick around the featured vehicle.
        /// Called on Show() and whenever the featured vehicle
        /// changes (a SWITCH respawns it — the old featured one
        /// joins the parked set if it fits). Safe when not shown.
        /// </summary>
        private void RefreshParkedShips()
        {
            DestroyParkedShips();
            if (!IsShown || hangarRoot == null)
            {
                return;
            }
            VehicleId featured = VehicleId.Batmobile;
            if (GameManager.Instance != null)
            {
                featured = GameManager.Instance.CurrentVehicle;
            }
            List<VehicleId> ids = ChooseParkedIds(featured, PreviewVehicleId);
            for (int i = 0; i < ids.Count && i < ParkedBayCount; i++)
            {
                GameObject go = null;
                try
                {
                    go = VehicleBuilder.BuildDisplayVehicle(ids[i]);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[HangarView] Parked ship build failed for "
                        + ids[i] + " (skipped): " + e.Message);
                    continue;
                }
                if (go == null)
                {
                    continue;
                }
                go.name = "Parked_" + ids[i].ToString();
                go.transform.SetParent(hangarRoot.transform, false);
                go.transform.localPosition = ParkedBayLocalPos[i];
                go.transform.localRotation = Quaternion.Euler(0f, ParkedBayLocalYaw[i], 0f);
                parkedRoots.Add(go);
            }
        }

        private void DestroyParkedShips()
        {
            for (int i = 0; i < parkedRoots.Count; i++)
            {
                if (parkedRoots[i] != null)
                {
                    Destroy(parkedRoots[i]);
                }
            }
            parkedRoots.Clear();
        }

        /// <summary>
        /// Which ships park, in bay order: the player's other owned
        /// vehicles first, then garage-vehicle fillers until the
        /// bays are full. Owned submarines only park at the
        /// underwater station (a sub hull in the Dusthaven garage
        /// would read as a bug); owned land vehicles park anywhere.
        /// Fillers follow the location too — subs at the water
        /// station, land vehicles everywhere else. excludeId is the
        /// vehicle currently previewed as featured: it must never
        /// also appear in a bay while it is centre stage.
        /// </summary>
        private static List<VehicleId> ChooseParkedIds(VehicleId featured, VehicleId? excludeId)
        {
            List<VehicleId> result = new List<VehicleId>();
            if (GameManager.Instance != null && GameManager.Instance.OwnedVehicles != null)
            {
                foreach (VehicleSaveData entry in GameManager.Instance.OwnedVehicles)
                {
                    if (entry == null || entry.id == featured || entry.id == excludeId)
                    {
                        continue;
                    }
                    if (!IsParkable(entry.id) || result.Contains(entry.id))
                    {
                        continue;
                    }
                    result.Add(entry.id);
                    if (result.Count >= ParkedBayCount)
                    {
                        return result;
                    }
                }
            }
            VehicleId[] fillers = CurrentEnvironment == HangarEnvironment.Underwater
                ? ParkedFillerSubIds
                : ParkedFillerIds;
            foreach (VehicleId id in fillers)
            {
                if (result.Count >= ParkedBayCount)
                {
                    break;
                }
                if (id == featured || id == excludeId || result.Contains(id) || !IsParkable(id))
                {
                    continue;
                }
                result.Add(id);
            }
            return result;
        }

        private static bool IsParkable(VehicleId id)
        {
            // Deep submarines are VehicleId 204–214. They park only
            // at the underwater station — never in a land garage.
            int n = (int)id;
            if (n >= 204 && n <= 214)
            {
                return CurrentEnvironment == HangarEnvironment.Underwater;
            }
            return true;
        }

        private void PlaceHangar(Transform vehicle)
        {
            hangarRoot.transform.position = vehicle.position;
            hangarRoot.transform.rotation = Quaternion.Euler(0f, vehicle.eulerAngles.y, 0f);
        }

        // ------------------------------------------------------------------
        // Framing
        // ------------------------------------------------------------------

        /// <summary>
        /// Vehicle length in metres, from the root BoxCollider the
        /// builder adds (Batmobile 5.7, Duster 4.3, Bulwark 4.5,
        /// DeLorean 4.3, Mammoth 7.5, mod vehicles from their def).
        /// </summary>
        public static float VehicleLength(Transform vehicle)
        {
            if (vehicle == null)
            {
                return 5.7f;
            }
            BoxCollider box = vehicle.GetComponent<BoxCollider>();
            if (box != null && box.size.z > 0.5f)
            {
                return box.size.z;
            }
            return 5.7f;
        }

        /// <summary>Camera distance for a vehicle of this length:
        /// 1.55x the length, clamped to the 8.5–12.5 m showroom range.
        /// Batmobile 5.7 m -> 8.8 m; Mammoth 7.5 m -> 11.6 m.</summary>
        public static float FramingDistance(float vehicleLength)
        {
            return Mathf.Clamp(vehicleLength * 1.55f, 8.5f, 12.5f);
        }

        /// <summary>
        /// Front-right three-quarter showroom framing: camera ahead
        /// of the nose, off to the vehicle's right, looking back at
        /// its centre (y +0.8 m). The nose points at the camera, the
        /// hangar doors sit behind the vehicle. This is the default
        /// (yaw offset 0) — see the overload for the drag-to-orbit
        /// framing.
        /// </summary>
        public static void FramingFor(Transform vehicle, out Vector3 cameraPos, out Vector3 lookAt)
        {
            FramingFor(vehicle, 0f, out cameraPos, out lookAt);
        }

        /// <summary>
        /// 2026-11-29 (Jesse): hangar orbit framing — the same
        /// three-quarter shot, rotated `yawOffsetDeg` around the
        /// vehicle (drag-to-orbit; 0 = the default framing above).
        /// Distance and height never change, so the framing is
        /// byte-identical at offset 0.
        /// </summary>
        public static void FramingFor(Transform vehicle, float yawOffsetDeg, out Vector3 cameraPos, out Vector3 lookAt)
        {
            Vector3 fwd = vehicle.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f)
            {
                fwd = Vector3.forward;
            }
            else
            {
                fwd.Normalize();
            }
            FramingForForward(vehicle.position, fwd, VehicleLength(vehicle),
                yawOffsetDeg, out cameraPos, out lookAt);
        }

        /// <summary>
        /// Framing core with an explicit forward: same shot as
        /// FramingFor, but the camera frames from the given
        /// heading instead of the vehicle's live forward — the
        /// hangar uses this with the heading captured at Show()
        /// so a spinning vehicle turns under a fixed camera.
        /// </summary>
        private static void FramingForForward(Vector3 vehiclePosition, Vector3 forward,
            float vehicleLength, float yawOffsetDeg, out Vector3 cameraPos, out Vector3 lookAt)
        {
            float dist = FramingDistance(vehicleLength);
            Vector3 fwd = forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 horiz = fwd * (dist * 0.82f) + right * (dist * 0.45f);
            if (yawOffsetDeg != 0f)
            {
                horiz = Quaternion.AngleAxis(yawOffsetDeg, Vector3.up) * horiz;
            }
            cameraPos = vehiclePosition
                + horiz
                + Vector3.up * (dist * 0.32f);
            lookAt = vehiclePosition + Vector3.up * 0.8f;
        }

        // ------------------------------------------------------------------
        // Hangar construction (once, lazy)
        // ------------------------------------------------------------------

        private void EnsureBuilt()
        {
            if (hangarBuilt || hangarFailed)
            {
                return;
            }
            TextAsset glb = Resources.Load<TextAsset>(HangarResourcePath);
            if (glb == null || glb.bytes == null || glb.bytes.Length == 0)
            {
                Debug.LogError("[HangarView] Hangar GLB not found at Resources/" + HangarResourcePath + ".glb.bytes");
                hangarFailed = true;
                return;
            }
            List<GlbPart> parts = RuntimeGlbLoader.LoadGlbParts(glb.bytes, null, "Background");
            if (parts == null || parts.Count == 0)
            {
                Debug.LogError("[HangarView] Hangar GLB loaded no parts.");
                hangarFailed = true;
                return;
            }

            hangarRoot = new GameObject("HangarView");
            // Play-mode only: DontDestroyOnLoad throws in edit-mode
            // batchmode (the headless repro), and the garage never
            // changes scene at runtime anyway.
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(hangarRoot);
            }

            hangarModel = new GameObject("HangarModel").transform;
            hangarModel.SetParent(hangarRoot.transform, false);
            // No extra scale: the loader already outputs metres.

            // Floor top (metres, loader space) is the vehicle's
            // ground plane: the model's y offset puts it at local
            // y = 0. The floor slab is ~0.11 m thick; using its TOP
            // (bounds.max.y) keeps the tyres on the floor instead of
            // sunk into it.
            float floorTop = FallbackFloorTop;
            bool foundFloor = false;
            for (int i = 0; i < parts.Count; i++)
            {
                GlbPart part = parts[i];
                if (part == null || part.Mesh == null || part.Name == null)
                {
                    continue;
                }
                if (part.Name.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    floorTop = part.Mesh.bounds.max.y;
                    foundFloor = true;
                }
            }
            if (!foundFloor)
            {
                Debug.LogWarning("[HangarView] No Floor part found; using measured floor top "
                    + FallbackFloorTop + " m.");
            }
            hangarModel.localPosition = new Vector3(0f, -floorTop, 0f);

            int built = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                GlbPart part = parts[i];
                if (part == null || part.Mesh == null)
                {
                    continue;
                }
                // 2026-11-30 preview windows: the GLB's own back-wall
                // glass is a 50%-grey pane (diffuse alpha 0.5) on a
                // solid wall — it would blend grey over the live
                // screen behind it, so it is skipped and the screen
                // takes its exact opening (grown 0.2 m a side, with
                // a dark border quad behind it, so no gap shows at
                // oblique angles even if the wall has a hole there).
                if (part.Name != null
                    && part.Name.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }
                GameObject go = new GameObject(part.Name ?? "HangarPart");
                go.transform.SetParent(hangarModel, false);
                MeshFilter filter = go.AddComponent<MeshFilter>();
                filter.mesh = part.Mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = BuildHangarMaterial(part.Material, part.Name);
                // The sun lights the interior through the walls (no
                // shadow casting), so the hangar never goes dark; the
                // floor receives the vehicle's shadow to ground it.
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = part.Name != null
                    && part.Name.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0;
                built++;
            }
            AddFillLights();
            BuildPreviewWindows();
            hangarRoot.SetActive(false);
            hangarBuilt = true;
            Debug.Log("[HangarView] Built " + built + " parts, floor top "
                + floorTop.ToString("F2") + " m" + (foundFloor ? "" : " (fallback)") + ".");
        }

        private void AddFillLights()
        {
            // The full showroom rig (GoF2 hangar look, 2026-11-30):
            // a strong overhead key spot on the featured vehicle,
            // a cool rim spot from behind it, and the two warm
            // point fills high inside the hangar. The hangar's own
            // light strips are emissive FLOOR strips (orange), not
            // ceiling lights, so without these the car would rely
            // on the sun alone — and the sun dims at night while
            // this rig stays constant, so the hangar reads clearly
            // in every environment at any time of day. No shadows
            // on the spots: the floor already receives the
            // vehicle's sun shadow to ground it, and a shadow map
            // per spot would cost a render each. 4 lights total —
            // exactly the URP per-object limit (see the field
            // comment above).
            // 2026-11-29: cached so ApplyEnvironmentLighting can
            // tint them by environment (cool blue at the underwater
            // station).
            GameObject keyGO = new GameObject("HangarKeySpot");
            keyGO.transform.SetParent(hangarRoot.transform, false);
            keyGO.transform.localPosition = new Vector3(0f, KeySpotHeight, 0f);
            // Spotlights shine along +Z; pitch 90° aims it
            // straight down at the featured vehicle.
            keyGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            keySpotLight = keyGO.AddComponent<Light>();
            keySpotLight.type = LightType.Spot;
            keySpotLight.color = new Color(1f, 0.96f, 0.88f);
            keySpotLight.intensity = KeySpotIntensity;
            keySpotLight.range = KeySpotRange;
            keySpotLight.spotAngle = KeySpotAngle;

            GameObject rimGO = new GameObject("HangarRimSpot");
            rimGO.transform.SetParent(hangarRoot.transform, false);
            rimGO.transform.localPosition = RimSpotLocalPos;
            rimGO.transform.localRotation = Quaternion.LookRotation(
                (RimSpotLocalTarget - RimSpotLocalPos).normalized);
            rimSpotLight = rimGO.AddComponent<Light>();
            rimSpotLight.type = LightType.Spot;
            rimSpotLight.color = new Color(0.45f, 0.65f, 1f);
            rimSpotLight.intensity = RimSpotIntensity;
            rimSpotLight.range = RimSpotRange;
            rimSpotLight.spotAngle = RimSpotAngle;

            fillLights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject lightGO = new GameObject(i == 0 ? "HangarFillLightL" : "HangarFillLightR");
                lightGO.transform.SetParent(hangarRoot.transform, false);
                lightGO.transform.localPosition = new Vector3(i == 0 ? -6f : 6f, 7f, 0f);
                Light light = lightGO.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.95f, 0.85f);
                light.intensity = 2f;
                light.range = 26f;
                fillLights[i] = light;
            }
        }

        /// <summary>
        /// 2026-11-30: showroom-rig tint by hangar environment —
        /// the key, rim, and fill lights all shift together so each
        /// garage reads as its own place while the featured vehicle
        /// stays the brightest thing in the bay. Ground: warm key +
        /// warm fills, cool rim. Sky: cooler, brighter, high-altitude
        /// daylight. Space (and the moon pad, which re-asserts
        /// Space): cold blue-white station light. Underwater: cyan,
        /// the water outside is blue and the sun is dim a kilometre
        /// down. Applied on every Show so no tint ever leaks between
        /// locations. Intensities stay constant across environments —
        /// only the colour moves, so the featured vehicle is lit
        /// just as strongly everywhere.
        /// </summary>
        private void ApplyEnvironmentLighting()
        {
            Color keyTint;
            Color fillTint;
            Color rimTint;
            switch (CurrentEnvironment)
            {
                case HangarEnvironment.Sky:
                    keyTint = new Color(0.95f, 0.98f, 1f);
                    fillTint = new Color(0.9f, 0.95f, 1f);
                    rimTint = new Color(0.6f, 0.8f, 1f);
                    break;
                case HangarEnvironment.Space:
                    keyTint = new Color(0.85f, 0.92f, 1f);
                    fillTint = new Color(0.7f, 0.8f, 1f);
                    rimTint = new Color(0.35f, 0.55f, 1f);
                    break;
                case HangarEnvironment.Underwater:
                    keyTint = new Color(0.75f, 0.9f, 1f);
                    fillTint = new Color(0.55f, 0.75f, 1f);
                    rimTint = new Color(0.4f, 0.8f, 1f);
                    break;
                case HangarEnvironment.Underground:
                    // 2026-11-30 mine: amber lamp light, the same
                    // amber as the gateway beacons and the station
                    // lamps — warm key + warm fills, amber rim, so
                    // the mine hangar reads as lit by lamps, not by
                    // daylight. Intensities unchanged (see the method
                    // doc) — only the colour moves.
                    keyTint = new Color(1f, 0.72f, 0.35f);
                    fillTint = new Color(1f, 0.62f, 0.30f);
                    rimTint = new Color(1f, 0.55f, 0.15f);
                    break;
                default: // Ground
                    keyTint = new Color(1f, 0.96f, 0.88f);
                    fillTint = new Color(1f, 0.95f, 0.85f);
                    rimTint = new Color(0.45f, 0.65f, 1f);
                    break;
            }
            if (keySpotLight != null)
            {
                keySpotLight.color = keyTint;
            }
            if (rimSpotLight != null)
            {
                rimSpotLight.color = rimTint;
            }
            if (fillLights == null)
            {
                return;
            }
            foreach (Light light in fillLights)
            {
                if (light != null)
                {
                    light.color = fillTint;
                }
            }
        }

        // ------------------------------------------------------------------
        // Preview windows (2026-11-30, Jesse — live landscape behind
        // the featured vehicle, per environment)
        // ------------------------------------------------------------------

        /// <summary>
        /// Builds the two live screens + their cameras (once, in
        /// EnsureBuilt, as children of the hangar root so they move
        /// with PlaceHangar and hide with the hangar). The cameras
        /// sit just outside the walls, looking out at the real
        /// world — the landscape, flyers, animals, traffic ships
        /// and submersibles that are actually at that garage come
        /// along with the render; nothing is staged for the window.
        /// </summary>
        private void BuildPreviewWindows()
        {
            if (windowsBuilt || hangarRoot == null)
            {
                return;
            }
            backWindowRT = CreateWindowTexture("HangarWindowBackRT");
            frontWindowRT = CreateWindowTexture("HangarWindowFrontRT");
            backWindowCamera = CreateWindowCamera("HangarWindowCameraBack",
                new Vector3(0f, 4.5f, -16.6f), Quaternion.Euler(-12f, 180f, 0f), backWindowRT);
            frontWindowCamera = CreateWindowCamera("HangarWindowCameraFront",
                new Vector3(0f, 4.5f, 16.6f), Quaternion.Euler(-12f, 0f, 0f), frontWindowRT);
            backWindowScreenGO = CreateWindowScreen("HangarWindowBack", BackWindowScreenSize, BackWindowScreenPos, 0f, backWindowRT);
            backWindowFrameGO = CreateWindowScreen("HangarWindowBackFrame", BackWindowFrameSize, BackWindowFramePos, 0f, null);
            frontWindowScreenGO = CreateWindowScreen("HangarWindowFront", FrontWindowScreenSize, FrontWindowScreenPos, 180f, frontWindowRT);
            frontWindowFrameGO = CreateWindowScreen("HangarWindowFrontFrame", FrontWindowFrameSize, FrontWindowFramePos, 180f, null);
            windowsBuilt = true;
        }

        private static RenderTexture CreateWindowTexture(string name)
        {
            RenderTexture rt = new RenderTexture(WindowTextureWidth, WindowTextureHeight, 24, RenderTextureFormat.ARGB32);
            rt.name = name;
            rt.antiAliasing = 1;
            rt.useMipMap = false;
            rt.autoGenerateMips = false;
            rt.Create();
            return rt;
        }

        private Camera CreateWindowCamera(string name, Vector3 localPos, Quaternion localRot, RenderTexture rt)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(hangarRoot.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            Camera cam = go.AddComponent<Camera>();
            // 2026-12-01 (Jesse): starts disabled — it is enabled for
            // exactly one frame per refresh (see RequestWindowRender)
            // so the pipeline renders it into its RenderTexture.
            // The original manual cam.Render() on a never-enabled
            // camera left the textures black on the phone, so the
            // screens read as flat dark wall and the preview window
            // never showed; pipeline rendering is the supported path.
            cam.enabled = false;
            // 60 degrees vertical, tilted 12 degrees up: the frame
            // holds ground (animals, terrain, water) at the bottom
            // and sky (flyers, traffic) at the top in every
            // environment.
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = mainCamera != null ? mainCamera.farClipPlane : 1000f;
            // Everything except the UI layer (5). The garage and
            // spin canvases are ScreenSpaceOverlay and are never
            // rendered by a scene camera anyway.
            cam.cullingMask = ~(1 << 5);
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.targetTexture = rt;
            return cam;
        }

        /// <summary>
        /// One screen (rt != null, URP Unlit showing the live view)
        /// or its dark frame border (rt == null, a larger charcoal
        /// quad 0.03 m behind the screen). The quad faces into the
        /// room (yaw 0 on the back wall, 180 on the front wall).
        /// The screen's UVs are flipped when the platform stores
        /// render textures top-first, or the live view would show
        /// upside down. No collider: a collider here could claim a
        /// spin-drag raycast (SpinHit takes the nearest hit).
        /// </summary>
        private GameObject CreateWindowScreen(string name, Vector3 size, Vector3 localPos, float yawDeg, RenderTexture rt)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(hangarRoot.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
            MeshFilter filter = go.GetComponent<MeshFilter>();
            if (rt != null && filter != null && filter.mesh != null && SystemInfo.graphicsUVStartsAtTop)
            {
                Mesh mesh = Instantiate(filter.mesh);
                Vector2[] uvs = mesh.uv;
                for (int i = 0; i < uvs.Length; i++)
                {
                    uvs[i].y = 1f - uvs[i].y;
                }
                mesh.uv = uvs;
                filter.mesh = mesh;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = VehicleBuilder.FindLitShader();
            }
            Material mat = new Material(shader);
            if (rt != null)
            {
                mat.SetTexture("_BaseMap", rt);
                mat.SetColor("_BaseColor", Color.white);
            }
            else
            {
                mat.SetColor("_BaseColor", new Color(0.07f, 0.07f, 0.08f));
            }
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): hides a preview screen (and its
        /// frame) while it is nearly edge-on to the main camera.
        /// A flat screen on a wall collapses to a thin bright
        /// bar at near-exact side angles — the pale-cyan slab
        /// that blocked the ship in the Canopy screenshot — and
        /// shows nothing readable that foreshortened, so hiding
        /// it loses nothing. Runs after the camera is placed so
        /// the camera forward is current. Both screens are
        /// checked; the one behind the vehicle is the one that
        /// usually goes edge-on as the camera orbits.
        /// </summary>
        private void UpdateWindowScreenEdgeOnVisibility()
        {
            if (mainCamera == null)
            {
                return;
            }
            Vector3 camForward = mainCamera.transform.forward;
            SetWindowScreenVisible(backWindowScreenGO, backWindowFrameGO, camForward);
            SetWindowScreenVisible(frontWindowScreenGO, frontWindowFrameGO, camForward);
        }

        private void SetWindowScreenVisible(GameObject screenGO, GameObject frameGO, Vector3 camForward)
        {
            if (screenGO == null)
            {
                return;
            }
            float facing = Mathf.Abs(Vector3.Dot(camForward, screenGO.transform.forward));
            bool visible = facing >= WindowEdgeOnHideDot;
            if (screenGO.activeSelf != visible)
            {
                screenGO.SetActive(visible);
            }
            if (frameGO != null && frameGO.activeSelf != visible)
            {
                frameGO.SetActive(visible);
            }
        }

        /// <summary>
        /// Renders both window views right now (Show, so neither
        /// screen starts black): copies the main camera's far plane
        /// to the window cameras first, so the space dock's planet
        /// and the moon's plain stay in frame. Enables both cameras
        /// for the Show frame's render pass (see RequestWindowRender);
        /// UpdateWindowViews switches them off again next frame.
        /// </summary>
        private void RefreshWindowViews()
        {
            if (!windowsBuilt)
            {
                return;
            }
            if (mainCamera != null)
            {
                if (backWindowCamera != null)
                {
                    backWindowCamera.farClipPlane = mainCamera.farClipPlane;
                }
                if (frontWindowCamera != null)
                {
                    frontWindowCamera.farClipPlane = mainCamera.farClipPlane;
                }
            }
            windowRefreshTimer = 0f;
            windowRefreshTick = 0;
            RequestWindowRender(backWindowCamera, ref backWindowEnabledFrame);
            RequestWindowRender(frontWindowCamera, ref frontWindowEnabledFrame);
        }

        /// <summary>
        /// Throttled live refresh (LateUpdate, only while shown):
        /// the screen behind the vehicle re-renders at 5 Hz, the
        /// other one at 1 Hz. The landscape barely moves between
        /// frames, and the day/night cycle is 300 s — 5 Hz keeps
        /// flyers, traffic and the light current without a second
        /// full-rate scene render. A camera enabled for a refresh is
        /// switched off again here once its frame has rendered (see
        /// DisableRenderedWindowCamera), so each refresh costs
        /// exactly one render.
        /// </summary>
        private void UpdateWindowViews()
        {
            if (!windowsBuilt || !IsShown)
            {
                return;
            }
            DisableRenderedWindowCamera(backWindowCamera, ref backWindowEnabledFrame);
            DisableRenderedWindowCamera(frontWindowCamera, ref frontWindowEnabledFrame);
            windowRefreshTimer += Time.deltaTime;
            if (windowRefreshTimer < WindowRefreshInterval)
            {
                return;
            }
            windowRefreshTimer = 0f;
            windowRefreshTick++;
            bool backActive = IsBackWindowActive();
            if (backActive)
            {
                RequestWindowRender(backWindowCamera, ref backWindowEnabledFrame);
            }
            else
            {
                RequestWindowRender(frontWindowCamera, ref frontWindowEnabledFrame);
            }
            if (windowRefreshTick % 5 == 0)
            {
                if (backActive)
                {
                    RequestWindowRender(frontWindowCamera, ref frontWindowEnabledFrame);
                }
                else
                {
                    RequestWindowRender(backWindowCamera, ref backWindowEnabledFrame);
                }
            }
        }

        /// <summary>
        /// Which screen sits behind the featured vehicle right now:
        /// the main camera on the front (+Z) half of the hangar
        /// looks at the back (-Z) screen, and vice versa.
        /// </summary>
        private bool IsBackWindowActive()
        {
            if (mainCamera == null || hangarRoot == null)
            {
                return true;
            }
            Vector3 localCam = hangarRoot.transform.InverseTransformPoint(mainCamera.transform.position);
            return localCam.z >= 0f;
        }

        /// <summary>
        /// 2026-12-01 (Jesse): asks the pipeline to render one window
        /// camera into its RenderTexture. The camera is enabled for
        /// exactly this frame's render pass (LateUpdate runs before
        /// the render pass, so a camera enabled here renders once
        /// before DisableRenderedWindowCamera switches it off in the
        /// next LateUpdate) and the frame is recorded so the disable
        /// never lands in the same frame it was enabled. This replaces
        /// the manual cam.Render() on a never-enabled camera, which
        /// left the textures black on the phone — the screens read as
        /// flat dark wall and the preview window never showed. The
        /// manual call was the only Camera.Render() in the project,
        /// with no in-project proof it worked under this URP build.
        /// </summary>
        private static void RequestWindowRender(Camera cam, ref int enabledFrame)
        {
            if (cam == null || cam.targetTexture == null)
            {
                return;
            }
            cam.enabled = true;
            enabledFrame = Time.frameCount;
        }

        /// <summary>
        /// Switches a window camera off again once its refresh frame
        /// has rendered (frameCount has advanced past the frame it was
        /// enabled in). A camera enabled this same frame is left
        /// alone — it has not rendered yet.
        /// </summary>
        private static void DisableRenderedWindowCamera(Camera cam, ref int enabledFrame)
        {
            if (cam != null && cam.enabled && enabledFrame >= 0
                && Time.frameCount > enabledFrame)
            {
                cam.enabled = false;
                enabledFrame = -1;
            }
        }

        /// <summary>
        /// URP Lit material from a resolved GLB material: base colour
        /// + base map, normal map, metallic/smoothness, emissive
        /// (the orange floor light strips), transparent setup for
        /// BLEND parts (LightGlassCover — the Window glass is
        /// skipped in EnsureBuilt, the live screen takes its
        /// opening), and cull-off for
        /// double-sided parts (the walls are viewed from inside).
        /// The Floor is lifted from its authored pure-black metal
        /// (diffuse 0, metallic 0.76, smoothness 1.0) to a dark
        /// charcoal semi-gloss: a black metal has no diffuse
        /// component, so with no reflection probe / envmap on the
        /// phone it renders as a black void and the black Batmobile
        /// sinks into it. The lift keeps it dark and glossy while
        /// letting the fill lights model the floor.
        /// </summary>
        private static Material BuildHangarMaterial(GlbMaterial g, string partName)
        {
            Shader shader = VehicleBuilder.FindLitShader();
            if (shader == null)
            {
                Debug.LogError("[HangarView] No usable shader found (URP Lit/Unlit missing).");
                return null;
            }
            Color baseColor = g != null ? g.BaseColor : Color.white;
            float metallic = g != null ? g.Metallic : 0f;
            float smoothness = g != null ? g.Smoothness : 0.5f;
            if (partName != null && partName.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                baseColor = new Color(0.18f, 0.18f, 0.18f);
                metallic = 0.3f;
                smoothness = 0.7f;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", baseColor);
            if (g != null && g.BaseMap != null)
            {
                mat.SetTexture("_BaseMap", g.BaseMap);
            }
            if (g != null && g.NormalMap != null)
            {
                mat.SetTexture("_BumpMap", g.NormalMap);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", g.NormalScale);
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (g != null && g.Emissive.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", g.Emissive);
                if (g.EmissiveMap != null)
                {
                    mat.SetTexture("_EmissionMap", g.EmissiveMap);
                }
            }
            if (g != null && g.Transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            if (g != null && g.DoubleSided)
            {
                mat.SetInt("_CullMode", (int)UnityEngine.Rendering.CullMode.Off);
            }
            return mat;
        }
    }
}
