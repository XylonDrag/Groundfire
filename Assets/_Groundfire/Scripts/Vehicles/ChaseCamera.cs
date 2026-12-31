using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Groundfire
{
    /// <summary>
    /// Chase camera (DESIGN.md §2): 9 m behind / 3.5 m above the vehicle
    /// (far distance), smoothed follow (position lerp 6/s, look lerp 8/s),
    /// FOV 60 → 72 with speed. Build #445 (v437, Jesse video): when
    /// higher terrain sits behind/under the camera the camera pulls
    /// in toward the vehicle instead of being hoisted to terrain
    /// + 1.2 m (which zoomed way out) — see KeepCameraOnVehicle. The touch CAM button cycles camera modes via
    /// NextCameraMode() (called by MobileControls — this component
    /// never references MobileControls or any touch UI itself):
    /// ChaseFar (9 m) → ChaseNear (6 m) → Cockpit (driver's seat) →
    /// HighRear (high behind the ship, screenshot 197) → VeryFar
    /// (18 m behind / 7 m above, screenshot 223) → ChaseFar.
    /// Cockpit view sits at the per-vehicle seat position
    /// (CockpitSeatOffset — measured from the builder's geometry, with
    /// a collider proxy for mod vehicles) and looks forward from the
    /// pilot's seat. 2026-12-01 (Jesse, screenshot 197): the old
    /// cockpit view read as an external shot — the seat was inside
    /// the hull but the hull itself was never hidden, so nose/spine
    /// parts ahead of the seat blocked the view, and CAM silently did
    /// nothing while LOOK (free-look) was on. Both fixed: in cockpit
    /// mode the player vehicle's own opaque hull renderers are hidden
    /// (transparent effects — dive beams, flames, glass — stay), so
    /// the view out is clear, and CAM now turns free-look off first
    /// and then cycles, so it always moves. 2026-12-04 (build #113 —
    /// Jesse: cockpit view should be a first-person view): hiding
    /// the WHOLE hull was the defect — with no vehicle visible the
    /// seat reads as a floating camera, not a pilot's seat. Now only
    /// the renderers that actually block the forward view from the
    /// seat are hidden (double-sided hull interior, or mesh geometry
    /// ahead of the seat above the eye); the nose/hood/dash below the
    /// sight line stays visible, so the player sees the world from
    /// the pilot's seat with the vehicle's nose ahead of them. The old external view is
    /// NOT lost — it is its own mode now (HighRear, 10 m behind /
    /// 6 m above, looking down at the ship).
    /// Android is the sole target: there is no mouse orbit on device.
    /// Right-mouse orbit (±60°) exists ONLY as an editor-testing
    /// convenience, wrapped in #if UNITY_EDITOR and implemented with the
    /// New Input System (Mouse.current) — no legacy Input calls anywhere
    /// in W2 (Unity 6 LTS + URP + New Input System retarget, 2026-11-27).
    ///
    /// FREE-LOOK (2026-11-29, Jesse): the LOOK button in MobileControls
    /// toggles FreeLookEnabled. While on, the camera orbits the vehicle
    /// — drag orbits (yaw + pitch), pinch zooms the distance through
    /// the FULL range (2026-12-01, Jesse: all the way in to just
    /// outside the hull, all the way out to 30 m — the old 6–9 m
    /// pinch range barely moved) — and keeps looking at the vehicle.
    /// 2026-11-30 (Jesse): touch ANYWHERE in look mode — a drag
    /// starting anywhere on screen orbits except when it began
    /// on a real Button (tap/hold controls still work). 2026-12-02
    /// (Jesse, build 42): the joystick still STEERS while free-look
    /// is on — drive while looking. A drag starting on the stick
    /// steers the vehicle and is excluded from the orbit
    /// (TouchBeganOnButton), so steering never fights the camera.
    /// Turning free-look off returns to the camera mode it was in
    /// before (free-look never changes distanceIndex, IsCockpit,
    /// IsHighRear or IsVeryFar). 2026-12-01 (Jesse):
    /// CAM turns free-look off first and then cycles, so it always
    /// moves (it used to be a silent no-op while free-look was on).
    ///
    /// ZOOM BUTTONS (2026-12-02, Jesse, build 42): +/− HUD buttons
    /// step the camera distance 1 m per tap (AdjustZoom) — "+" =
    /// farther out, "−" = closer in. In the chase modes the step
    /// moves a session-only offset on top of the mode's base
    /// distance (9 / 6 / 10 / 18 m); the offset travels across CAM
    /// mode changes and resets when the game restarts. In free-look
    /// the buttons move the same freeLookDistance the pinch moves.
    /// Clamped to the free-look range (just outside the hull ..
    /// 30 m); in cockpit mode there is no distance, so the buttons
    /// do nothing there.
    /// Pitch is clamped 5°–80° on the ground and
    /// −80°–80° while flying (2026-11-29: Jesse asked to look UNDER
    /// the vehicle in fly mode — the camera may drop below the
    /// vehicle and look up at its underside; Y is still clamped to
    /// terrain + 1.2 m, so it never goes under the ground, and landing
    /// while pitched down clamps the pitch back up to 5°). In cockpit
    /// mode LOOK becomes a look-around from the seat instead: drag
    /// turns the view (yaw ±120°, pitch −60°–+60°), pinch does
    /// nothing. Touch input is read directly from Touchscreen.current
    /// here (same direct-device-read pattern as the editor Mouse.current
    /// block below); InputProvider exposes no drag/pinch, and free-look
    /// is camera-only input, so nothing was added there. Editor
    /// convenience while free-look is on: left-mouse drag orbits,
    /// scroll wheel zooms (left mouse is also Fire in the editor
    /// InputProvider path — editor-only overlap, harmless on device).
    ///
    /// PHOTO MODE (2026-11-30): PhotoMode freezes the action
    /// (Time.timeScale = 0) and forces free-look on. LateUpdate runs
    /// on unscaled time while a photo session is active, so the orbit
    /// keeps working with the world frozen.
    /// </summary>
    // Build #394: run after OceanBuilder/DayNight fog writes so the
    // hull-aware fog offset below is the last word each frame.
    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        public const float FarDistance = 9f;
        public const float FarHeight = 3.5f;
        public const float NearDistance = 6f;
        public const float NearHeight = 2.6f;

        [SerializeField] private Transform target;

        private Camera cam;
        private VehicleController targetVehicle;
        private Vector3 lookPoint;
        // Build #406: camera smoothing in target-relative space
        // (see patch_labelflood406.py — absolute lerp quantizes
        // to ~1 m steps at far-offset worlds like Deep/Kappa).
        private Vector3 smoothedCamOffset;
        private Vector3 smoothedLookOffset;
        private bool camOffsetInitialised;
        private bool lookInitialised;
        private int distanceIndex;
        private float orbitYaw;

        // 2026-11-29: camera modes, cycled by the CAM button
        // (MobileControls → NextCameraMode): ChaseFar (9 m) →
        // ChaseNear (6 m) → Cockpit (driver's seat) → HighRear (high
        // behind the ship, screenshot 197) → VeryFar (18 m behind /
        // 7 m above, screenshot 223) → ChaseFar.
        public enum CameraMode { ChaseFar, ChaseNear, Cockpit, HighRear, VeryFar }

        /// <summary>True while the camera is in cockpit mode.</summary>
        public bool IsCockpit { get; private set; }

        /// <summary>True while the camera is in high-rear mode.</summary>
        public bool IsHighRear { get; private set; }

        /// <summary>True while the camera is in very-far mode.</summary>
        public bool IsVeryFar { get; private set; }

        public CameraMode Mode
        {
            get
            {
                if (IsCockpit)
                {
                    return CameraMode.Cockpit;
                }
                if (IsHighRear)
                {
                    return CameraMode.HighRear;
                }
                if (IsVeryFar)
                {
                    return CameraMode.VeryFar;
                }
                return distanceIndex == 0 ? CameraMode.ChaseFar : CameraMode.ChaseNear;
            }
        }

        // Free-look (2026-11-29): orbit state. Yaw is the absolute angle
        // of the camera offset around the vehicle (0 = directly behind,
        // + = camera towards the vehicle's left side); pitch is the
        // camera's angle above the horizontal; distance is the orbit
        // radius, clamped to the existing near/far limits.
        public bool FreeLookEnabled { get; private set; }

        // Build #417 (Jesse): REAR view — look behind the ship.
        // An overlay on the current mode, not a mode itself:
        // the camera sits ahead of the ship looking back past
        // it; turning it off (the FRONT tap) restores exactly
        // the front view that was active. CAM / LOOK / 360 pan
        // turn it off first, like free-look.
        public bool RearViewEnabled { get; private set; }
        public const float FreeLookMinPitch = 5f;
        public const float FreeLookMaxPitch = 80f;
        // 2026-11-29 (Jesse): while flying, the camera may drop below
        // the vehicle and look up at its underside — pitch to −80°.
        // The ground clamp in ComputeFreeLookDesiredPosition keeps the
        // camera above the terrain.
        public const float FreeLookMinPitchFlying = -80f;
        // 2026-11-29: cockpit look-around (LOOK while in cockpit mode)
        // — drag turns the view from the seat: yaw ±120° (check both
        // sides), pitch −60° (down at the dash) to +60° (up at the sky).
        public const float CockpitLookMinYaw = -120f;
        public const float CockpitLookMaxYaw = 120f;
        public const float CockpitLookMinPitch = -60f;
        public const float CockpitLookMaxPitch = 60f;
        // 2026-12-14 (Jesse v376): LOOK drag barely responded —
        // lots of swiping to move the camera. 0.25°/px doubled
        // to 0.5°/px (a half-screen swipe now orbits ~180°+
        // instead of needing repeated swipes), free-look camera
        // follow rates raised below, and drags starting on plain
        // tap Buttons now orbit (see TouchBeganOnButton).
        private const float OrbitDegreesPerPixel = 0.5f;
        // Build #386 (Jesse: LOOK should also work by slowly
        // dragging): sensitivity curve on per-frame drag size.
        // Slow drag (<=2 px/frame) = 0.18 deg/px fine control,
        // fast swipe (>=40 px/frame) = 0.65 deg/px orbit,
        // smoothstep between. No deadzone/threshold: every
        // sub-pixel delta applies, slow drags accumulate.
        private static float OrbitSensitivity(Vector2 deltaPixels)
        {
            float mag = deltaPixels.magnitude;
            float t = Mathf.Clamp01((mag - 2f) / 38f);
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(0.18f, 0.65f, t);
        }
        // 2026-12-01 (Jesse): LOOK pinch covers the FULL zoom range —
        // 0.05 m per pixel of pinch spread (the old 0.02 over the old
        // 6–9 m range barely moved). The range itself is
        // FreeLookDistanceRange(): in to just outside the hull, out
        // to FreeLookMaxDistance.
        private const float PinchDistancePerPixel = 0.05f;
        // 2026-12-01 (Jesse): high-rear external view (screenshot
        // 197) — 10 m behind, 6 m above, looking down at the ship.
        public const float HighRearDistance = 10f;
        public const float HighRearHeight = 6f;
        // 2026-12-02 (Jesse, screenshot 223): "Very Far" — the wide
        // high chase framing from the screenshot, pulled back to
        // twice ChaseFar: 18 m behind / 7 m above, the same ~21°
        // pitch as ChaseFar (7/18 ≈ 3.5/9) so the framing shape
        // matches, just farther out — the vehicle reads half the
        // size and far more terrain/markers fill the frame. The step
        // from ChaseFar (9 m / 3.5 m) is +9 m / +3.5 m, three times
        // the ChaseNear → ChaseFar step (+3 m / +0.9 m), so it is
        // unmistakably farther, and 18 m is inside the 30 m
        // free-look range, so LOOK pinch seeding stays in range.
        public const float VeryFarDistance = 18f;
        public const float VeryFarHeight = 7f;
        // 2026-12-01 (Jesse): LOOK pinch outer limit — all the way out.
        public const float FreeLookMaxDistance = 30f;
        // 2026-12-02 (Jesse, build 42): +/− zoom buttons — one tap
        // steps the camera distance this far. 1 m ≈ a 20 px pinch
        // (PinchDistancePerPixel 0.05), a "little at a time" step.
        public const float ZoomStep = 1f;
        // Session-only zoom offset on top of the mode's base chase
        // distance (0 = the mode's own framing). It travels across
        // CAM mode changes and resets when the game restarts — it is
        // never written to PlayerPrefs.
        private float zoomOffset;
        private float freeLookYaw;
        private float freeLookPitch = 25f;
        private float freeLookDistance = FarDistance;
        // 2026-12-05 (build #138 — Jesse: 360 buttons): the camera
        // pan state. A pan is camera-only: the vehicle keeps its
        // course and the player keeps control; the pan rotates the
        // chase offset a full 360° and returns to the chase camera.
        // Horizontal (360 H) rotates about world up
        // (counter-clockwise viewed from above — the camera passes
        // the vehicle's left side first); vertical (360 V) rotates
        // about the vehicle's horizontal right axis (over the top
        // first, then underneath). Both run Pan360Duration (3.0 s).
        public const float Pan360Duration = 3.0f;
        private bool pan360Active;
        // 2026-12-25 (Jesse): station-departure framing was
        // active last frame (restore chase smoothing after).
        private bool departureViewWasActive;
        private bool pan360Vertical;
        private float pan360Angle;
        // 2026-12-06 (build #179 — Jesse: in space the vehicle must
        // stay centred through a 360 pan): during a space pan the
        // look settles fast and the camera tracks the orbit tightly
        // (both 30/s instead of 8/s and 6/s) — see LateUpdate.
        public const float Pan360SpaceLookRate = 30f;
        public const float Pan360SpacePositionRate = 30f;
        // 2026-12-03 (build #82 — Jesse: the camera should
        // maneuver with the ship during each roll): the blend
        // (0 = level chase, 1 = rolled with the ship) eases
        // 0→1 while an air maneuver runs and back to 0 after
        // (0.35 s each way) — see LateUpdate.
        private float maneuverCamBlend;
        // Build #416 (Jesse): Liberator camera follow +
        // fast return to the ship when it is destroyed.
        private bool wasGuidingLiberator;
        // Build #456 (Jesse): NO separate inset camera while
        // guiding the Liberator (the build #417 picture-in-
        // picture ship inset is removed). The main camera
        // rides behind the Liberator mesh, and the user
        // vehicle stays visible in that same main view, so
        // steering the Liberator back toward the user shows
        // the user vehicle just like an NPC.
        private float cameraReturnBoostUntil;
        // Build #417 (Jesse): boost hyperspace — blend 0..1
        // while boosting; widens FOV past the normal scope,
        // pulls the external camera back and streams streak
        // lines behind the ship. Boost out: eases to normal.
        private float boostBlend;
        private LineRenderer[] boostLines;
        private Material boostLineMaterial;
        // Build #389 (Jesse v380 video: ID4 fills the screen,
        // camera inside the hull): chase framing scales with
        // the vehicle's bounding radius. The fixed 9 m far
        // distance sat inside a 15 m-wide fighter (tail 7.5 m
        // behind centre) and inside the 30 m City Destroyer
        // disc entirely. HullFramingScale() is 1 for a
        // standard ~6.85 m ship (bounding radius <= 4 m, so
        // every existing framing is byte-identical) and grows
        // in proportion for larger hulls, user-scaled models
        // included (root lossy scale is in the bounds).
        private Transform hullScaleTarget;
        private Vector3 hullScaleLossy;
        private float hullFramingScale = 1f;
        private float hullRadius;
        private float hullHeight;
        // Build #389: scenery-roll blend. worldRollCam used to
        // snap the camera rigidly to the ship frame the frame
        // pitch input started — from a chase position trailing
        // v/6 behind (metres at cruise) straight to the rigid
        // offset, a visible jump into the hull, and the same
        // jump back on release. The roll frame now blends in
        // and out over 0.35 s (pitch is near level at both
        // ends, so the slerp never crosses a singularity);
        // at blend 1 the camera is rigid exactly as before —
        // ship upright, scenery rolls around it.
        private float worldRollBlend;
        // Touch tracking: only touches that BEGIN on empty screen (not
        // on UI) may orbit/pinch. IDs are TouchControl touchIds.
        private int orbitTouchId = -1;
        private Vector2 lastOrbitPos;
        private int pinchTouchIdA = -1;
        private int pinchTouchIdB = -1;
        private float lastPinchDistance;

        // 2026-12-01 (Jesse, screenshot 197): cockpit view hides the
        // player vehicle's own opaque hull renderers so the pilot sees
        // out, not the inside of their own ship. Only renderers this
        // code disabled are ever re-enabled (hiddenByCockpit) — other
        // systems' renderer toggles are never touched. Transparent
        // effects (dive beams, flames, glass) stay visible.
        // 2026-12-04 (build #113 — Jesse: cockpit view should be a
        // first-person view): the whole-hull hide was the defect —
        // with no vehicle visible at all the seat reads as a floating
        // camera, not a pilot's seat. Now only the renderers that
        // actually block the forward view from the seat are hidden
        // (cockpitBlockingRenderers, computed once per vehicle); the
        // nose/hood/dash below the sight line stays visible, so the
        // player sees the world from the pilot's seat with the
        // vehicle's nose ahead of them.
        private List<Renderer> ownShipRenderers;
        private List<Renderer> hiddenByCockpit;
        private Transform ownShipRoot;
        private bool ownShipHidden;
        private HashSet<Renderer> cockpitBlockingRenderers;

        private float CurrentDistance
        {
            get { return (distanceIndex == 0 ? FarDistance : NearDistance) * HullFramingScale(); }
        }

        private float CurrentHeight
        {
            get
            {
                float h = (distanceIndex == 0 ? FarHeight : NearHeight) * HullFramingScale();
                // Build #394: wide flat hulls (City Destroyer disc)
                // framed 186 m up looking 80 m over the hull — terrain
                // read as a fogged strip. Cap height by hull radius.
                if (hullRadius > 20f)
                    h = Mathf.Min(h, Mathf.Max(10f, hullRadius * 0.45f));
                return h;
            }
        }

        private float LookHeight()
        {
            float h = 1.5f * HullFramingScale();
            if (hullRadius > 20f)
                h = Mathf.Min(h, hullHeight * 0.75f + 2f);
            return h;
        }

        /// <summary>
        /// Build #389: framing scale from the target's hull
        /// bounds — half the BoxCollider diagonal in world
        /// metres (root lossy scale applied, so Model Settings
        /// scale counts), over the 4 m reference radius of a
        /// standard ship, floored at 1 (small vehicles keep
        /// today's framing exactly) and capped at 300. The cap
        /// was 6 in the first #389 cut — build #389 follow-up
        /// (381, Jesse: City Destroyer scale 10x = 300 m disc,
        /// bounding radius ~212 m, framing scale ~53) raised it
        /// so the chase camera frames the whole saucer
        /// (~478 m back) instead of sitting inside it at the
        /// old 54 m cap. Hulls under ~48 m bounding radius are
        /// unaffected (their scale was already under 6... the
        /// 30 m City Destroyer was 5.31); only genuinely huge
        /// hulls / 4x user-scaled giants frame farther now,
        /// which is the point. Build #390 (382, Jesse: City
        /// Destroyer 5x again = 1500 m disc, bounding radius
        /// ~1061 m, framing scale ~265) raised the cap 60 ->
        /// 300 so ChaseFar sits ~2388 m back framing the
        /// whole saucer instead of inside it at the old
        /// 540 m cap. Hulls under ~240 m bounding radius are
        /// unaffected. No collider -> 1. Cached per target +
        /// lossy scale.
        /// </summary>
        private float HullFramingScale()
        {
            if (target == null)
            {
                return 1f;
            }
            if (hullScaleTarget == target
                && hullScaleLossy == target.lossyScale)
            {
                return hullFramingScale;
            }
            hullScaleTarget = target;
            hullScaleLossy = target.lossyScale;
            hullFramingScale = 1f;
            hullRadius = 0f;
            hullHeight = 0f;
            BoxCollider box = target.GetComponent<BoxCollider>();
            if (box != null)
            {
                Vector3 worldSize = Vector3.Scale(box.size,
                    new Vector3(Mathf.Abs(target.lossyScale.x),
                        Mathf.Abs(target.lossyScale.y),
                        Mathf.Abs(target.lossyScale.z)));
                float radius = worldSize.magnitude * 0.5f;
                hullRadius = radius;
                hullHeight = worldSize.y;
                hullFramingScale = Mathf.Clamp(radius / 4f, 1f, 1500f);
            }
            return hullFramingScale;
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            WorldData.OnOriginShifted += OnOriginShifted407;
            if (cam == null)
            {
                cam = gameObject.AddComponent<Camera>();
            }
            distanceIndex = 0;
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            lookPoint.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


        private void LateUpdate()
        {
            if (target == null
                || (GameManager.Instance != null
                    && GameManager.Instance.PlayerVehicle != null
                    && targetVehicle
                        != GameManager.Instance.PlayerVehicle))
            {
                AcquireTarget();
            }
            if (target == null || cam == null)
            {
                // 2026-12-05 (build #138): no vehicle, no pan — a
                // pan left running with no target would never
                // finish (its angle only advances while a target
                // exists to orbit), so cancel it at once.
                pan360Active = false;
                return;
            }

            float dt = PhotoMode.IsPhotoModeActive
                ? Time.unscaledDeltaTime
                : Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            // Build #416 (Jesse): Liberator guidance — the
            // camera follows the missile rigidly (at GoF2
            // missile speed any lerp trails metres behind):
            // 8 m behind it, 2.4 m above its up, looking
            // ahead along its flight direction, GoF2-style.
            // When the missile is destroyed the normal chase
            // branch below resumes with a boosted return
            // rate, so the camera comes back to the ship.
            Missile guided = Missile.GuidedMissile;
            if (guided != null)
            {
                if (!wasGuidingLiberator)
                {
                    // Build #456 (Jesse): the user vehicle
                    // stays visible in the main view while
                    // guiding — even launched from cockpit
                    // mode, which hides hull renderers — so
                    // steering the Liberator back toward the
                    // user shows it like any NPC. Normal
                    // visibility re-applies when guidance
                    // ends. No separate inset camera.
                    RestoreOwnShipRenderers();
                }
                wasGuidingLiberator = true;
                Vector3 mPos = guided.transform.position;
                Vector3 mDir = guided.FlightDirection;
                Vector3 mUp = guided.FlightUp;
                transform.position = mPos - mDir * 8f + mUp * 2.4f;
                transform.LookAt(mPos + mDir * 18f, mUp);
                cam.nearClipPlane = 0.5f;
                cam.farClipPlane = Mathf.Max(
                    JumpGateSystem.IsInSpace ? 6000f : 2200f,
                    HullFramingScale() * 22f);
                return;
            }
            if (wasGuidingLiberator)
            {
                wasGuidingLiberator = false;
                cameraReturnBoostUntil = Time.time + 1.2f;
                camOffsetInitialised = false;
                lookInitialised = false;
            }

            // 2026-12-25 (Jesse): show the user's ship leaving
            // the station — while the departure sequence runs
            // (VehicleController.BeginStationDeparture), the
            // camera sits off to the side, framing ship and
            // station together as the ship flies out to just
            // outside the hull, then hands back to the chase
            // camera (return boost, like the Liberator view).
            // The hull is restored even from cockpit mode, so
            // the ship itself is what is shown leaving.
            // 2026-12-26 (Jesse): the old framing pulled farther
            // away as the ship departed (up to 300 m) and kept
            // looking mostly at the station, so the vehicle
            // itself was tiny / easy to lose against the hull.
            // This is now a side-tracking departure shot: it
            // starts wide enough to clear and show the station,
            // dollies in and shifts its look onto the vehicle
            // as it emerges, then holds just outside the hull
            // (VehicleController's departure hold) before the
            // normal chase view returns below.
            if (targetVehicle != null
                && targetVehicle.IsStationDeparting)
            {
                if (!departureViewWasActive)
                {
                    RestoreOwnShipRenderers();
                }
                departureViewWasActive = true;
                Vector3 shipPos = target.position;
                Vector3 centre = targetVehicle.StationDepartureCentre;
                Vector3 exit = targetVehicle.StationDepartureExit;
                Vector3 dir = targetVehicle.StationDepartureDirection;
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                if (side.sqrMagnitude < 0.01f)
                {
                    side = Vector3.right;
                }
                side.Normalize();
                float progress =
                    targetVehicle.StationDepartureProgress;
                float eased = progress * progress
                    * (3f - 2f * progress);
                float exitSpan = Vector3.Distance(centre, exit);
                float startDist = Mathf.Clamp(
                    exitSpan + 30f, 120f, 300f);
                float endDist = Mathf.Clamp(
                    Mathf.Max(exitSpan * 0.62f,
                        68f * HullFramingScale()),
                    68f, 240f);
                float camDist = Mathf.Lerp(
                    startDist, endDist, eased);
                Vector3 look = Vector3.Lerp(centre, shipPos,
                    Mathf.Lerp(0.30f, 0.78f, eased));
                transform.position = look + side * camDist
                    + Vector3.up * (camDist * 0.26f)
                    - dir * (camDist * 0.18f);
                transform.LookAt(look, Vector3.up);
                // A slightly tighter lens than chase view makes
                // the departing vehicle readable against the
                // station; the normal FOV path below eases it
                // back when the departure shot ends.
                cam.fieldOfView = Mathf.Lerp(
                    cam.fieldOfView, 52f,
                    1f - Mathf.Exp(-5f * dt));
                cam.nearClipPlane = 0.5f;
                cam.farClipPlane = Mathf.Max(6000f, camDist * 4f);
                return;
            }
            if (departureViewWasActive)
            {
                departureViewWasActive = false;
                cameraReturnBoostUntil = Time.time + 1.2f;
                camOffsetInitialised = false;
                lookInitialised = false;
            }

            // Build #417 (Jesse): boost hyperspace blend.
            bool boostingNow = targetVehicle != null
                && targetVehicle.IsBoosting && !IsGarageOpen();
            boostBlend = Mathf.MoveTowards(boostBlend,
                boostingNow ? 1f : 0f,
                dt / (boostingNow ? 0.45f : 0.6f));
            UpdateBoostHyperspaceLines();

            // 2026-12-03 (build #82 — Jesse: the camera should
            // maneuver with the ship during each roll): while an
            // air maneuver runs (barrel roll included), the blend
            // eases 0→1 (0.35 s) and back to 0 after — the chase /
            // high-rear offset follows the ship's full forward
            // and the look-up follows the ship's up (see below).
            // Free-look stays player-owned (blend 0); ground
            // maneuvers never move the camera (air only).
            // 2026-12-10 (build #334): the same blend while the
            // player flies steeply pitched — a manual vertical
            // loop follows the ship's orientation through the
            // loop, instead of the camera sitting level while
            // the ship goes over it.
            // Build #384 (Jesse, v375): manual steep pitch no
            // longer drags the camera through the loop — that
            // flip read as the ship dropping. Barrel rolls and
            // air maneuvers keep the follow; a manual pitch
            // loop keeps the camera level behind the heading
            // (HeadingForward anchors below).
            bool maneuverCam = targetVehicle != null && !FreeLookEnabled
                && !RearViewEnabled
                && (targetVehicle.IsBarrelRolling || targetVehicle.IsAirManeuverRunning);
            maneuverCamBlend = Mathf.MoveTowards(maneuverCamBlend,
                maneuverCam ? 1f : 0f, dt / 0.35f);
            // Build #385 (Jesse 2026-12-14): in SPACE a 360 roll
            // rolls space with the ship — the camera locks to
            // the ship's up axis exactly (no 0.35 s blend lag,
            // offset/look along ship up, position snapped to
            // the roll orbit), so the ship stays upright in
            // frame and the world spins around it. Atmosphere
            // keeps the eased blend; free-look / pan stay
            // player-owned. Pitch position hold untouched
            // (manual pitch never sets maneuverCam).
            // Build #385 (Jesse): scenery rolls with the ship
            // — space barrel roll AND pitch loops (sky PITCH
            // buttons, space stick loop) lock the camera to
            // ship up/forward exactly, ship upright in frame,
            // world rotates around it. Space flight behaviour
            // itself is v376 (stick loop 45°/s, ALT pair).
            bool pitchLoopCam = targetVehicle != null && !FreeLookEnabled
                && !RearViewEnabled
                && targetVehicle.IsPitchLooping && !pan360Active;
            // Build #390 (382, GoF2 reference): in manual space
            // flight the camera is ALWAYS locked behind the ship
            // frame (offset along -nose + ship up, look up =
            // ship up), not only while pitch is held — ship
            // upright low-centre, scenery pitches/rolls around
            // it, release keeps the new heading with no camera
            // swing back to a world-level frame.
            bool gof2SpaceCam = targetVehicle != null && !FreeLookEnabled
                && !RearViewEnabled
                && targetVehicle.IsManualAttitudeFlight && !pan360Active;
            bool worldRollCam = ((maneuverCam && JumpGateSystem.IsInSpace)
                || pitchLoopCam || gof2SpaceCam) && !pan360Active;
            // Build #389: blend the roll frame in/out (0.35 s)
            // instead of snapping — see worldRollBlend. At
            // blend 1 rollUp is the ship's up exactly.
            worldRollBlend = Mathf.MoveTowards(worldRollBlend,
                worldRollCam ? 1f : 0f, dt / 0.35f);
            // Build #392: frame up excludes the visual lean
            // (CameraFrameUp), or the camera cancels the tilt.
            Vector3 frameUp = targetVehicle != null
                ? targetVehicle.CameraFrameUp : target.up;
            Vector3 rollUp = worldRollBlend >= 1f ? frameUp
                : worldRollBlend <= 0f ? Vector3.up
                : Vector3.Slerp(Vector3.up, frameUp, worldRollBlend).normalized;
            float hullScale = HullFramingScale();

            // 2026-12-01 (Jesse): cockpit mode hides the player
            // vehicle's own opaque hull so the pilot sees out.
            UpdateOwnShipVisibility();

            Vector3 desiredPos;
            Vector3 desiredLook;
            // 2026-12-05 (build #138 — Jesse: 360 buttons): the
            // pan owns the camera while it runs — it overrides
            // every mode, including cockpit (the orbit leaves the
            // seat for the external chase framing and returns to
            // the seat when the pan ends). The angle advances a
            // constant 360° / Pan360Duration; at 360° the pan
            // ends and this frame falls through to the normal
            // branch, so the camera is back on the chase framing
            // exactly where the pan started. The offset is the
            // CURRENT chase framing (mode distance/height plus
            // the +/− zoom offset), rotated by the pan angle
            // around the vehicle — so the pan follows the vehicle
            // as it turns and never jumps. Horizontal rotates
            // about world up (counter-clockwise from above);
            // vertical rotates about the vehicle's horizontal
            // right axis (over the top first, then underneath).
            // The ground clamp lifts the loop off the terrain
            // while driving (the underneath pass becomes a low
            // skim, never under the ground); the mine ceiling
            // clamp applies too (the shared clamp below is
            // skipped in cockpit mode, so it is repeated here —
            // the pan is an external orbit even from the seat).
            if (pan360Active)
            {
                pan360Angle += 360f * dt / Pan360Duration;
                if (pan360Angle >= 360f)
                {
                    pan360Active = false;
                }
            }
            if (pan360Active)
            {
                Vector3 flatForward = target.forward;
                flatForward.y = 0f;
                if (flatForward.sqrMagnitude < 0.001f)
                {
                    flatForward = Vector3.forward;
                }
                flatForward.Normalize();
                float panDistance = CurrentDistance;
                float panHeight = CurrentHeight;
                if (IsVeryFar)
                {
                    panDistance = VeryFarDistance * hullScale;
                    panHeight = VeryFarHeight * hullScale;
                }
                else if (IsHighRear)
                {
                    panDistance = HighRearDistance * hullScale;
                    panHeight = HighRearHeight * hullScale;
                }
                ApplyZoom(ref panDistance, ref panHeight);
                Vector3 chaseOffset = -flatForward * panDistance + Vector3.up * panHeight;
                Vector3 panAxis = pan360Vertical
                    ? Vector3.Cross(Vector3.up, flatForward)
                    : Vector3.up;
                Vector3 panOffset = Quaternion.AngleAxis(pan360Angle, panAxis) * chaseOffset;
                desiredPos = target.position + panOffset;
                desiredPos = KeepCameraOnVehicle(desiredPos);
                if (MineGateway.IsUnderground)
                {
                    desiredPos.y = Mathf.Min(desiredPos.y, UndergroundMine.CeilingY - 1f);
                }
                desiredLook = target.position + Vector3.up * LookHeight();
                // 2026-12-06 (build #179 — Jesse: in space the
                // vehicle must stay centred through a 360 pan):
                // the pan look has no forward lead (unlike the
                // chase branch's +4 m), so at space cruise/max
                // speed the look point trailed the vehicle by
                // v/8 (up to 12.5 m boosted) and the vehicle slid
                // to the frame edge or off-screen mid-pan
                // (measured in the build-179 sim: 26 deg at
                // 35 m/s, 78 deg at 58 m/s, 142 deg at 100 m/s).
                // Lead the look point by the vehicle's velocity
                // times the look filter's exact discrete lag for
                // this frame's dt, so the lag cancels and the
                // look point lands on the vehicle centre. The
                // lead uses Pan360SpaceLookRate — the same rate
                // the shared look lerp below uses during a space
                // pan — so the two can never disagree. Space
                // only (IsInSpace); without a VehicleController
                // there is no velocity to lead by, so the pan
                // behaves exactly as before.
                if (JumpGateSystem.IsInSpace && targetVehicle != null)
                {
                    float spaceLookK = 1f - Mathf.Exp(-Pan360SpaceLookRate * dt);
                    float spaceLookLead = dt * (1f - spaceLookK) / spaceLookK;
                    desiredLook += targetVehicle.Velocity * spaceLookLead;
                }
            }
            else if (RearViewEnabled)
            {
                // Build #417 (Jesse): REAR view — the camera sits
                // AHEAD of the ship at the current mode's framing
                // distance/height (cockpit has no external
                // framing, so it uses ChaseFar) and looks back
                // past the ship, so what is behind the ship
                // fills the view. The shared smoothing below
                // swings the camera around the ship on toggle.
                float rearDistance;
                float rearHeight;
                if (IsVeryFar)
                {
                    rearDistance = VeryFarDistance * hullScale;
                    rearHeight = VeryFarHeight * hullScale;
                }
                else if (IsHighRear)
                {
                    rearDistance = HighRearDistance * hullScale;
                    rearHeight = HighRearHeight * hullScale;
                }
                else if (IsCockpit)
                {
                    rearDistance = FarDistance * hullScale;
                    rearHeight = FarHeight * hullScale;
                }
                else
                {
                    rearDistance = CurrentDistance;
                    rearHeight = CurrentHeight;
                }
                ApplyZoom(ref rearDistance, ref rearHeight);
                Vector3 rearForward = RearViewForward();
                desiredPos = target.position
                    + rearForward * rearDistance
                    + rollUp * rearHeight;
                if (!JumpGateSystem.IsInSpace)
                {
                    desiredPos = KeepCameraOnVehicle(desiredPos);
                }
                desiredLook = target.position
                    + rollUp * LookHeight()
                    - rearForward * (4f * hullScale);
            }
            else if (IsCockpit)
            {
                // Cockpit view owns the camera: it sits at the driver's
                // seat and looks forward through the windshield. LOOK
                // turns it into a look-around from the seat (yaw/pitch
                // offsets from the vehicle's forward); with LOOK off it
                // looks straight ahead. Works driving and flying.
                if (FreeLookEnabled)
                {
                    HandleFreeLookInput();
                }
                desiredPos = CockpitSeatWorldPosition();
                desiredLook = desiredPos + CockpitViewDirection() * 10f;
            }
            else if (FreeLookEnabled)
            {
                // Free-look owns the camera: orbit around the vehicle.
                // The chase path (including the editor right-mouse orbit)
                // is skipped entirely while free-look is on. Landing
                // while pitched down (fly under-look) clamps the pitch
                // back up to the 5° ground floor.
                HandleFreeLookInput();
                if (!IsFlyingNow())
                {
                    freeLookPitch = Mathf.Max(freeLookPitch, FreeLookMinPitch);
                }
                desiredPos = ComputeFreeLookDesiredPosition();
                desiredLook = target.position + Vector3.up * LookHeight();
            }
            else if (IsHighRear || IsVeryFar)
            {
                // 2026-12-01 (Jesse): high rear external view
                // (screenshot 197) — high behind the ship looking down
                // at it. Fixed offset, no orbit; LOOK orbits from here
                // like the chase views (the free-look branch above wins
                // while it is on). 2026-12-02 (Jesse, screenshot 223):
                // VeryFar shares this branch — same fixed-offset shape,
                // pulled back to 18 m / 7 m.
                float rearDistance = (IsVeryFar ? VeryFarDistance : HighRearDistance) * hullScale;
                float rearHeight = (IsVeryFar ? VeryFarHeight : HighRearHeight) * hullScale;
                // 2026-12-02 (Jesse, build 42): +/− zoom offset.
                ApplyZoom(ref rearDistance, ref rearHeight);
                // Build #384: anchor to flat HEADING forward in
                // flight — flattening ship forward flips sign on
                // the inverted loop segment and swung the camera
                // to the ship's front. Ground keeps ship forward.
                // Build #390: manual space anchors to the nose
                // (full 3D), so the camera stays behind the ship
                // through pitch/inversion; other flight keeps
                // flat HeadingForward.
                Vector3 targetForward = targetVehicle != null
                    && targetVehicle.IsManualAttitudeFlight
                    ? targetVehicle.NoseForward
                    : targetVehicle != null && targetVehicle.IsFlying
                    ? targetVehicle.HeadingForward
                    : target.forward;
                if (targetVehicle == null || !targetVehicle.IsManualAttitudeFlight)
                {
                    targetForward.y = 0f;
                }
                if (targetForward.sqrMagnitude < 0.001f)
                {
                    targetForward = Vector3.forward;
                }
                targetForward.Normalize();
                // 2026-12-03 (build #82): while an air maneuver
                // runs, the offset follows the ship's full forward
                // (pitched), not the flattened one — the camera
                // travels with the ship through the loop instead
                // of sitting level while the ship goes over it.
                // A pure roll never changes forward, so rolls move
                // only the up vector (see LookAt below).
                targetForward = BlendedRollForward(targetForward);
                desiredPos = target.position
                    - targetForward * rearDistance
                    + rollUp * rearHeight;
                if (worldRollBlend <= 0f)
                {
                    desiredPos = KeepCameraOnVehicle(desiredPos);
                }
                desiredLook = target.position + rollUp * LookHeight();
            }
            else
            {
#if UNITY_EDITOR
                // Editor-only convenience (New Input System): hold Right Mouse
                // to orbit ±60°. An Android build has no mouse path
                // (InputProvider is touch-only there), so this block is
                // compiled out on device. Mouse.current can be null when no
                // mouse is attached; delta is pixels moved this frame.
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.rightButton.isPressed)
                {
                    orbitYaw += mouse.delta.x.ReadValue() * 0.2f;
                    orbitYaw = Mathf.Clamp(orbitYaw, -60f, 60f);
                }
                else
                {
                    orbitYaw = Mathf.MoveTowards(orbitYaw, 0f, 60f * dt);
                }
#endif

                // Build #384: anchor to flat HEADING forward in
                // flight — flattening ship forward flips sign on
                // the inverted loop segment and swung the camera
                // to the ship's front. Ground keeps ship forward.
                // Build #390: manual space anchors to the nose
                // (full 3D), so the camera stays behind the ship
                // through pitch/inversion; other flight keeps
                // flat HeadingForward.
                Vector3 targetForward = targetVehicle != null
                    && targetVehicle.IsManualAttitudeFlight
                    ? targetVehicle.NoseForward
                    : targetVehicle != null && targetVehicle.IsFlying
                    ? targetVehicle.HeadingForward
                    : target.forward;
                if (targetVehicle == null || !targetVehicle.IsManualAttitudeFlight)
                {
                    targetForward.y = 0f;
                }
                if (targetForward.sqrMagnitude < 0.001f)
                {
                    targetForward = Vector3.forward;
                }
                targetForward.Normalize();
                // 2026-12-03 (build #82): same follow as the
                // high-rear branch above — the offset follows the
                // ship's full forward while an air maneuver runs.
                targetForward = BlendedRollForward(targetForward);
                Quaternion orbit = Quaternion.AngleAxis(orbitYaw, Vector3.up);
                Vector3 offsetDir = orbit * -targetForward;
                // 2026-12-02 (Jesse, build 42): +/− zoom offset.
                float chaseDistance = CurrentDistance;
                float chaseHeight = CurrentHeight;
                ApplyZoom(ref chaseDistance, ref chaseHeight);
                desiredPos = target.position
                    + offsetDir * chaseDistance
                    + rollUp * chaseHeight;

                if (worldRollBlend <= 0f)
                {
                    desiredPos = KeepCameraOnVehicle(desiredPos);
                }

                // Build #389: the 4 m look lead fades out as
                // the roll frame locks in, so the ship sits
                // centred while the scenery rolls around it
                // instead of riding off-centre through the loop.
                desiredLook = target.position + rollUp * LookHeight()
                    + targetForward * (4f * hullScale * (1f - worldRollBlend));
            }

            // 2026-12-03 (build #68 — Jesse: fly in the mines): the
            // chase / high-rear / free-look camera sits 2.6–7 m
            // above the vehicle, so a flyer at the top of the mine
            // fly band (-490) would push it through the ceiling slab
            // (-488) and the screen would show rock from above
            // instead of the tunnel. Clamp it to 1 m under the slab
            // while underground — driving never reaches the ceiling
            // (camera ~-496.5), so the clamp only ever bites while
            // flying. Cockpit is exempt: the camera sits at the
            // seat, inside the hull.
            // Build #417 (Jesse): boosting pulls the external
            // camera back beyond its normal scope; boost out
            // the blend returns it to normal. Cockpit,
            // free-look and the 360 pan keep their framing.
            if (boostBlend > 0.001f && !FreeLookEnabled
                && !pan360Active && (!IsCockpit || RearViewEnabled))
            {
                desiredPos = target.position
                    + (desiredPos - target.position)
                    * (1f + 0.35f * boostBlend);
            }
            if ((!IsCockpit || RearViewEnabled) && MineGateway.IsUnderground)
            {
                desiredPos.y = Mathf.Min(desiredPos.y, UndergroundMine.CeilingY - 1f);
            }

            // 2026-12-06 (build #179 — Jesse: in space the vehicle
            // must stay centred through a 360 pan): during a space
            // pan the camera tracks the orbit tightly (30/s) and
            // the look settles fast (30/s) — with the 6/s position
            // lerp the camera trailed the fast-moving orbit point
            // by ~v/6 and ended up inside the vehicle (measured:
            // 0.5 m at 58 m/s, vertical pan, mid-loop) or 20 m out.
            // In atmosphere (IsInSpace false) both rates stay
            // exactly as before (6/s, 8/s).
            bool pan360SpaceCentre = pan360Active
                && JumpGateSystem.IsInSpace && targetVehicle != null;
            // 2026-12-07 (build #235 — Jesse: the cockpit view is
            // still not first person, it shows behind the ship): the
            // cockpit camera is the pilot's eyes, so it must sit
            // EXACTLY at the seat every frame. The shared 6/s
            // position lerp trails a moving target by v/6, so at
            // flight speed the camera fell behind the seat, behind
            // the engines, and looked forward at the exhaust flames
            // instead of out of the windshield (Specter at 43%
            // speed: 3.3 m behind the seat, camera z -5.2 against
            // engines at -2.6; at full speed 7.7 m behind, back at
            // the chase distance). The #216 seat itself was right —
            // the camera never reached it while the ship moved.
            // Snap position + look point in cockpit mode (the pan
            // overrides cockpit, so it keeps its own smoothing, as
            // do chase / high-rear / free-look). A first-person
            // camera has no trailing to smooth.
            bool cockpitSnap = ((IsCockpit && !pan360Active
                    && !RearViewEnabled)
                || worldRollBlend >= 1f) && !RearViewEnabled;
            if (cockpitSnap)
            {
                transform.position = desiredPos;
                lookPoint = desiredLook;
                lookInitialised = true;
                smoothedCamOffset = desiredPos - target.position;
                smoothedLookOffset = desiredLook - target.position;
                camOffsetInitialised = true;
            }
            else
            {
                // Free-look drag must track the finger: the shared
                // 6/s chase lerp made LOOK feel unresponsive even
                // when the orbit angle had moved (Jesse 2026-12-14).
                float posRate = pan360SpaceCentre ? Pan360SpacePositionRate
                    : FreeLookEnabled ? 20f
                    : Time.time < cameraReturnBoostUntil ? 14f
                    : worldRollBlend > 0f ? 20f : 6f;
                float posK = 1f - Mathf.Exp(-posRate * dt);
                if (!camOffsetInitialised)
                {
                    smoothedCamOffset = transform.position - target.position;
                    smoothedLookOffset = lookPoint - target.position;
                    camOffsetInitialised = true;
                }
                smoothedCamOffset = Vector3.Lerp(smoothedCamOffset,
                    desiredPos - target.position, posK);
                transform.position = target.position + smoothedCamOffset;

                if (!lookInitialised)
                {
                    lookPoint = desiredLook;
                    smoothedLookOffset = desiredLook - target.position;
                    lookInitialised = true;
                }
                float lookRate = pan360SpaceCentre ? Pan360SpaceLookRate
                    : FreeLookEnabled ? 24f
                    : worldRollBlend > 0f ? 24f : 8f;
                float lookK = 1f - Mathf.Exp(-lookRate * dt);
                smoothedLookOffset = Vector3.Lerp(smoothedLookOffset,
                    desiredLook - target.position, lookK);
                lookPoint = target.position + smoothedLookOffset;
            }
            // 2026-12-03 (build #82 — Jesse: the camera should
            // maneuver with the ship during each roll): while an
            // air maneuver runs, the camera's up blends from world
            // up to the ship's up, so the horizon tilts and spins
            // with the ship instead of staying level while the
            // ship rolls. Same in cockpit (its seat/view already
            // follow the ship — only the up was level). Slerp is
            // degenerate for exactly-opposite vectors (an inverted
            // ship mid Split S / at a loop top): the blend snaps
            // to 0 or 1 there instead of easing through the
            // singularity — a one-frame step in an edge case
            // beats a NaN up vector. The blend eases back to 0
            // after the maneuver, so the camera never sticks
            // rolled.
            Vector3 camUp = Vector3.up;
            if (worldRollBlend > 0f && !FreeLookEnabled && !pan360Active
                && !RearViewEnabled)
            {
                camUp = rollUp;
            }
            else if (maneuverCamBlend > 0f && !RearViewEnabled)
            {
                float upBlend = maneuverCamBlend;
                if (Vector3.Dot(Vector3.up, frameUp) < -0.999f)
                {
                    upBlend = maneuverCamBlend > 0.5f ? 1f : 0f;
                }
                camUp = Vector3.Slerp(Vector3.up, frameUp, upBlend);
            }
            transform.LookAt(lookPoint, camUp);

            float speedRatio = 0f;
            if (targetVehicle != null && targetVehicle.Data != null && targetVehicle.Data.TopSpeed > 0.1f)
            {
                speedRatio = Mathf.Clamp01(Mathf.Abs(targetVehicle.Speed) / targetVehicle.Data.TopSpeed);
            }
            // Build #385 flicker: near 0.3 / far 3000 gave
            // poor depth precision (z-fight shimmer on dense
            // distant city geometry). Chase views sit metres
            // from the ship, so near 1.2 is safe there and
            // quadruples depth precision; cockpit keeps 0.1.
            // Build #394 (Jesse: City Destroyer trouble rendering
            // anything): hull-aware clip + fog. The 7500 m disc's
            // chase camera sits ~12 km out — far past fog end
            // (1300 m), so ship/terrain/buildings rendered as
            // solid fog colour; only HUD labels showed.
            // Offset fog by camera distance so the world around the
            // SHIP fogs exactly as it does for a normal hull; scale
            // near with distance for depth precision (far already
            // scales with hull framing below). Garage skip.
            if (!IsGarageOpen())
            {
                float camDist = Vector3.Distance(transform.position, target.position);
                // Build #403 (Jesse: flickering shards in the sky
                // at Io Ombak, offset +1,040,000 m): float spacing
                // there is ~6 cm and near 1.2 / far 3000 left too
                // little depth precision — ocean/terrain/building
                // surfaces z-fought into blue shards. Chase views
                // sit metres from the ship, so near 2.5 at normal
                // framing is safe and roughly doubles precision;
                // cockpit unchanged.
                cam.nearClipPlane = IsCockpit && !pan360Active
                    && !RearViewEnabled ? 0.1f
                    : Mathf.Clamp(camDist * 0.05f, 3.5f, 100f);
                if (RenderSettings.fog && !JumpGateSystem.IsInSpace
                    && !MineGateway.IsUnderground && camDist > 40f)
                {
                    float fogOffset = camDist - 10f;
                    RenderSettings.fogStartDistance =
                        DayNightCycle.CurrentFogStart + fogOffset;
                    RenderSettings.fogEndDistance =
                        DayNightCycle.CurrentFogEnd + fogOffset;
                }
            }
            // Build #390 (382): a 1500 m City Destroyer frames
            // from ~2.4 km and its far rim sits ~3.3 km out —
            // past the default 3000 m far plane, which would
            // clip the saucer. Far plane scales with hull
            // framing (floor 3000 = today's value for every
            // normal ship; ~5830 for the Destroyer). Depth
            // precision cost lands only while flying the giant.
            // Build #391 (Jesse: black sky sectors on planets):
            // the 3000 m floor also undercut ApplySpaceRendering's
            // 6000 m space far plane every frame, clipping the
            // nebula shell's far cap in space (black disc, Jesse
            // 2026-12-15). Floor stays 6000 in space / 3000 on the
            // ground; the shells themselves are now camera-centred
            // at 2500/2300 m, current-world only, and hidden on
            // the ground (SpaceEnvironment.UpdateBackdropShells +
            // GroundVisibility), so no far plane can clip them
            // into a disc for any hull, City Destroyer included.
            // Build #404 flicker: ground far 3000 -> 2200
            // (fog ends ~1300, so nothing readable is clipped;
            // depth precision at million-metre world offsets
            // improves, ocean/terrain z-fight shards reduce).
            // Space far unchanged — backdrop/mining intact.
            cam.farClipPlane = Mathf.Max(
                JumpGateSystem.IsInSpace ? 6000f : 2200f,
                HullFramingScale() * 22f);
            float targetFov = Mathf.Lerp(60f, 72f, speedRatio)
                + 24f * boostBlend;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-4f * dt));
        }

        /// <summary>
        /// Touch CAM button hook (DESIGN.md §2/§11): cycles camera mode
        /// ChaseFar → ChaseNear → Cockpit → HighRear → VeryFar →
        /// ChaseFar. Called by MobileControls. 2026-12-01 (Jesse,
        /// screenshot 197): CAM used to be a silent no-op while
        /// free-look was on, so a tap with LOOK on did nothing at
        /// all — CAM now turns free-look off first and then cycles,
        /// so it always moves (the LOOK button recolors from the
        /// camera poll, so it follows). Entering cockpit mode from
        /// ChaseNear; leaving VeryFar returns to ChaseFar.
        /// 2026-12-02 (Jesse, screenshot 223): VeryFar appended
        /// after HighRear — the existing order is untouched.
        /// </summary>
        // Build #417 (Jesse): hyperspace streak lines behind
        // the ship while boosting. 48 lines in an annulus
        // around the hull (ship frame, scaled by hull
        // framing), each cycling fore -> aft so they stream
        // past the ship and behind it; alpha follows the
        // boost blend and they hide at blend 0 (camera back
        // to normal). Deterministic per-line offsets.
        private void UpdateBoostHyperspaceLines()
        {
            if (boostBlend <= 0.001f || target == null)
            {
                if (boostLines != null)
                {
                    for (int i = 0; i < boostLines.Length; i++)
                    {
                        if (boostLines[i] != null)
                            boostLines[i].enabled = false;
                    }
                }
                return;
            }
            if (boostLines == null)
            {
                boostLineMaterial = new Material(
                    Shader.Find("Sprites/Default"));
                boostLines = new LineRenderer[48];
                for (int i = 0; i < boostLines.Length; i++)
                {
                    GameObject go = new GameObject(
                        "BoostHyperspaceLine" + i);
                    LineRenderer lr = go.AddComponent<LineRenderer>();
                    lr.material = boostLineMaterial;
                    lr.positionCount = 2;
                    lr.useWorldSpace = true;
                    lr.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
                    lr.receiveShadows = false;
                    boostLines[i] = lr;
                }
            }
            float hull = HullFramingScale();
            Vector3 fwd = targetVehicle != null
                ? targetVehicle.NoseForward : target.forward;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 up = target.up;
            if (Mathf.Abs(Vector3.Dot(fwd, up)) > 0.95f)
                up = Vector3.up;
            Vector3 right = Vector3.Cross(up, fwd).normalized;
            up = Vector3.Cross(fwd, right);
            Color col = new Color(0.65f, 0.85f, 1f,
                1f * boostBlend);
            for (int i = 0; i < boostLines.Length; i++)
            {
                float a = i * 2.39996f; // golden-angle spread
                float radius = hull * (2.2f
                    + 4.8f * ((i * 37 % 17) / 16f));
                Vector3 side = right * (Mathf.Cos(a) * radius)
                    + up * (Mathf.Sin(a) * radius);
                float phase = Mathf.Repeat(
                    Time.time * 1.6f + i * 0.61803f, 1f);
                float z = Mathf.Lerp(14f, -34f, phase) * hull;
                float len = (10f + 18f * boostBlend) * hull; // v640 stronger hyperspace
                Vector3 head = target.position + side + fwd * z;
                LineRenderer lr = boostLines[i];
                lr.enabled = true;
                lr.startWidth = 0.09f * hull;
                lr.endWidth = 0.025f * hull;
                lr.startColor = col;
                lr.endColor = new Color(col.r, col.g, col.b, 0f);
                lr.SetPosition(0, head);
                lr.SetPosition(1, head - fwd * len);
            }
        }

        public void NextCameraMode()
        {
            if (RearViewEnabled)
            {
                SetRearView(false);
            }
            if (FreeLookEnabled)
            {
                SetFreeLook(false);
            }
            if (IsCockpit)
            {
                IsCockpit = false;
                IsHighRear = true;
            }
            else if (IsHighRear)
            {
                IsHighRear = false;
                IsVeryFar = true;
            }
            else if (IsVeryFar)
            {
                IsVeryFar = false;
                distanceIndex = 0;
            }
            else if (distanceIndex == 0)
            {
                distanceIndex = 1;
            }
            else
            {
                IsCockpit = true;
            }
        }

        /// <summary>
        /// 2026-12-02 (build #49): jump straight to the HighRear
        /// view — the GoF2 preset's REAR button (Galaxy on Fire 2
        /// has a rear-view button attached to FIRE). Same state
        /// NextCameraMode lands in from Cockpit (free-look off,
        /// HighRear on, the rest off); CAM still cycles from there.
        /// </summary>
        public void SetHighRearView()
        {
            if (RearViewEnabled)
            {
                SetRearView(false);
            }
            if (FreeLookEnabled)
            {
                SetFreeLook(false);
            }
            IsCockpit = false;
            IsVeryFar = false;
            IsHighRear = true;
            distanceIndex = 0;
        }

        /// <summary>
        /// Build #417 (Jesse): REAR / FRONT toggle. On: look
        /// behind the ship (camera ahead, looking back past it;
        /// free-look and any 360 pan turn off first so nothing
        /// fights it). Off: back to the default front view —
        /// the camera mode underneath was never changed, so the
        /// exact front framing that was active returns.
        /// </summary>
        public void SetRearView(bool enabled)
        {
            if (enabled == RearViewEnabled)
            {
                return;
            }
            if (enabled)
            {
                if (FreeLookEnabled)
                {
                    SetFreeLook(false);
                }
                CancelPan360();
            }
            RearViewEnabled = enabled;
        }

        public void ToggleRearView()
        {
            SetRearView(!RearViewEnabled);
        }

        // Build #417: the forward the REAR camera anchors to —
        // same anchor rules as the chase branches (manual space
        // flight: full nose; other flight: flat heading; ground:
        // ship forward), so the rear view stays behind-the-ship
        // through pitch and inversion instead of flipping.
        private Vector3 RearViewForward()
        {
            Vector3 forward = targetVehicle != null
                    && targetVehicle.IsManualAttitudeFlight
                ? targetVehicle.NoseForward
                : targetVehicle != null && targetVehicle.IsFlying
                ? targetVehicle.HeadingForward
                : target.forward;
            if (targetVehicle == null
                || !targetVehicle.IsManualAttitudeFlight)
            {
                forward.y = 0f;
            }
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = Vector3.forward;
            }
            forward.Normalize();
            return forward;
        }

        /// <summary>
        /// Free-look toggle (LOOK button, MobileControls). Turning it on
        /// seeds the orbit from the camera's current offset so the view
        /// does not jump; turning it off returns to the normal chase
        /// camera in the near/far mode it was in before (distanceIndex
        /// is never changed by free-look). In cockpit mode free-look
        /// starts facing straight ahead (yaw/pitch 0) — it is a
        /// look-around from the seat, not an orbit.
        /// </summary>
        public void SetFreeLook(bool enabled)
        {
            if (enabled == FreeLookEnabled)
            {
                return;
            }
            if (enabled && RearViewEnabled)
            {
                SetRearView(false);
            }
            FreeLookEnabled = enabled;
            orbitTouchId = -1;
            pinchTouchIdA = -1;
            pinchTouchIdB = -1;
            lastPinchDistance = 0f;
            if (!enabled || target == null)
            {
                return;
            }
            if (IsCockpit)
            {
                freeLookYaw = 0f;
                freeLookPitch = 0f;
                return;
            }
            Vector3 toCam = transform.position - target.position;
            float dist = toCam.magnitude;
            float minDist, maxDist;
            FreeLookDistanceRange(out minDist, out maxDist);
            freeLookDistance = Mathf.Clamp(dist, minDist, maxDist);
            if (dist > 0.01f)
            {
                Vector3 flat = toCam;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.001f)
                {
                    Vector3 fwd = target.forward;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.001f)
                    {
                        fwd = Vector3.forward;
                    }
                    else
                    {
                        fwd.Normalize();
                    }
                    freeLookYaw = Vector3.SignedAngle(-fwd, flat.normalized, Vector3.up);
                }
                freeLookPitch = Mathf.Clamp(
                    Mathf.Asin(Mathf.Clamp(toCam.y / dist, -1f, 1f)) * Mathf.Rad2Deg,
                    CurrentMinPitch, FreeLookMaxPitch);
            }
        }

        /// <summary>
        /// True while a 360 pan is running.
        /// </summary>
        public bool IsPan360Active { get { return pan360Active; } }

        /// <summary>
        /// True while the running pan is the vertical one (360 V);
        /// false while it is the horizontal one (360 H).
        /// </summary>
        public bool IsPan360Vertical { get { return pan360Vertical; } }

        /// <summary>
        /// 2026-12-05 (build #138 — Jesse: 360 buttons): tap the
        /// 360 H / 360 V button. Tapping a pan that is not running
        /// starts it; tapping the SAME pan again cancels it at once
        /// (back to the chase camera); tapping the OTHER pan
        /// switches to it from the camera's current position.
        /// Starting a pan turns free-look off first (same as CAM),
        /// so LOOK and a pan never fight over the camera.
        /// </summary>
        public void TogglePan360(bool vertical)
        {
            if (pan360Active && pan360Vertical == vertical)
            {
                CancelPan360();
                return;
            }
            StartPan360(vertical);
        }

        /// <summary>
        /// Start a 360 pan (horizontal unless vertical). The pan
        /// is seeded from the camera's current chase framing each
        /// frame (see LateUpdate), so starting it never jumps the
        /// view — and in cockpit mode it leaves the seat for the
        /// external orbit and returns to the seat at the end.
        /// </summary>
        public void StartPan360(bool vertical)
        {
            if (RearViewEnabled)
            {
                SetRearView(false);
            }
            if (FreeLookEnabled)
            {
                SetFreeLook(false);
            }
            pan360Vertical = vertical;
            pan360Angle = 0f;
            pan360Active = true;
        }

        /// <summary>
        /// Cancel the running pan at once — the next LateUpdate
        /// falls through to the normal camera branch.
        /// </summary>
        public void CancelPan360()
        {
            pan360Active = false;
        }

        /// <summary>
        /// Free-look orbit: drag delta in screen pixels. Chase mode:
        /// drag right moves the camera towards the vehicle's right side
        /// (the scene appears to rotate left); drag up raises the
        /// camera. Pitch is clamped 5°–80° on the ground, −80°–80°
        /// while flying (under-vehicle look). Cockpit mode: drag turns
        /// the view from the seat instead (drag right = look right,
        /// drag up = look up; yaw ±120°, pitch −60°–+60°).
        /// Public so the headless repro can drive it without a device.
        /// </summary>
        public void ApplyOrbitDelta(Vector2 deltaPixels)
        {
            float sensitivity = OrbitSensitivity(deltaPixels);
            if (IsCockpit)
            {
                freeLookYaw = Mathf.Clamp(
                    freeLookYaw + deltaPixels.x * sensitivity,
                    CockpitLookMinYaw, CockpitLookMaxYaw);
                freeLookPitch = Mathf.Clamp(
                    freeLookPitch + deltaPixels.y * sensitivity,
                    CockpitLookMinPitch, CockpitLookMaxPitch);
                return;
            }
            freeLookYaw -= deltaPixels.x * sensitivity;
            freeLookPitch = Mathf.Clamp(
                freeLookPitch + deltaPixels.y * sensitivity,
                CurrentMinPitch, FreeLookMaxPitch);
        }

        /// <summary>
        /// Free-look zoom: change in pinch distance in screen pixels.
        /// Positive = fingers spreading = zoom in (distance shrinks).
        /// 2026-12-01 (Jesse): the FULL range — all the way in to
        /// just outside the hull, all the way out to
        /// FreeLookMaxDistance (30 m). The old clamp to the chase
        /// near (6 m) / far (9 m) limits made a pinch barely move.
        /// In cockpit look-around there is no camera distance, so a
        /// pinch there still does nothing (the orbit view is where
        /// pinch zooms). Public so the headless repro can drive it
        /// without a device.
        /// </summary>
        public void ApplyPinchDelta(float pinchDeltaPixels)
        {
            float minDist, maxDist;
            FreeLookDistanceRange(out minDist, out maxDist);
            // Build #389: pinch step scales with hull framing
            // so a big ship's wider range pinches at the same
            // relative rate as a standard ship's.
            freeLookDistance = Mathf.Clamp(
                freeLookDistance - pinchDeltaPixels * PinchDistancePerPixel * HullFramingScale(),
                minDist, maxDist);
        }

        /// <summary>
        /// 2026-12-02 (Jesse, build 42): +/− zoom buttons — step the
        /// camera distance a little at a time (delta &gt; 0 = farther
        /// out, delta &lt; 0 = closer in; one tap passes ZoomStep).
        /// In cockpit mode there is no distance, so this does
        /// nothing (no toast, no error). In free-look it moves the
        /// same freeLookDistance the pinch moves, so buttons and
        /// pinch agree. In the chase modes it moves the session-only
        /// zoomOffset on top of the mode's base distance — the
        /// offset travels across CAM mode changes and resets when
        /// the game restarts. Clamped to the free-look range (just
        /// outside the hull .. FreeLookMaxDistance); a tap already
        /// at a limit does nothing (no snap). Public so
        /// MobileControls can drive it from the +/− buttons.
        /// </summary>
        public void AdjustZoom(float deltaMetres)
        {
            if (IsCockpit && !RearViewEnabled)
            {
                return;
            }
            float minDist, maxDist;
            FreeLookDistanceRange(out minDist, out maxDist);
            // Build #389: +/- step scales with hull framing
            // (1 m on a standard ship, proportionally more on
            // a big hull whose framing sits farther out).
            deltaMetres *= HullFramingScale();
            if (FreeLookEnabled)
            {
                freeLookDistance = Mathf.Clamp(
                    freeLookDistance + deltaMetres, minDist, maxDist);
                return;
            }
            float baseDist = BaseChaseDistance();
            // Start from the CLAMPED effective distance, not the raw
            // base + offset: after a CAM mode change the stored
            // offset can put the raw value past a limit (e.g. zoomed
            // fully out in Near, then VeryFar), and starting raw
            // would strand the offset — the first tap the other way
            // would collapse it silently, or a fully-zoomed-in offset
            // would never let the user zoom back out. The clamped
            // start keeps every tap worth exactly 1 m, and a tap
            // already at a limit lands on the same offset (a no-op).
            // Never closer than the mode's own default framing or
            // the hull limit, whichever is nearer — a user-scaled
            // giant whose hull limit sits past its base distance
            // simply cannot zoom in (no snap outwards).
            float lo = Mathf.Min(minDist, baseDist);
            float effective = ClampChaseDistance(baseDist);
            float next = Mathf.Clamp(effective + deltaMetres, lo, maxDist);
            zoomOffset = next - baseDist;
        }

        /// <summary>
        /// Base chase distance for the current mode (the distance the
        /// +/− zoom offset sits on top of).
        /// </summary>
        private float BaseChaseDistance()
        {
            if (RearViewEnabled && IsCockpit)
            {
                return FarDistance * HullFramingScale();
            }
            if (IsVeryFar)
            {
                return VeryFarDistance * HullFramingScale();
            }
            if (IsHighRear)
            {
                return HighRearDistance * HullFramingScale();
            }
            return CurrentDistance;
        }

        /// <summary>
        /// The +/− zoom offset applied to a mode's base chase
        /// distance: the clamped effective distance. With no offset
        /// the base is returned exactly — the mode's own framing
        /// never changes for a vehicle whose hull limit sits past
        /// its base distance. Otherwise the distance clamps to the
        /// free-look range, with the nearer-of-base-or-hull floor
        /// (see AdjustZoom). Shared by ApplyZoom and AdjustZoom so
        /// the two can never disagree about the current distance.
        /// </summary>
        private float ClampChaseDistance(float baseDist)
        {
            if (Mathf.Approximately(zoomOffset, 0f))
            {
                return baseDist;
            }
            float minDist, maxDist;
            FreeLookDistanceRange(out minDist, out maxDist);
            return Mathf.Clamp(
                baseDist + zoomOffset, Mathf.Min(minDist, baseDist), maxDist);
        }

        /// <summary>
        /// Applies the +/− zoom offset to a chase distance/height
        /// pair, in place. The height scales in proportion so the
        /// camera's pitch angle stays the same (the framing pulls
        /// straight back or pushes straight in).
        /// </summary>
        private void ApplyZoom(ref float distance, ref float height)
        {
            if (Mathf.Approximately(zoomOffset, 0f) || distance <= 0.001f)
            {
                return;
            }
            float clamped = ClampChaseDistance(distance);
            height = height * (clamped / distance);
            distance = clamped;
        }

        /// <summary>
        /// Full pinch-zoom range for LOOK (2026-12-01, Jesse): all the
        /// way in to just outside the hull, all the way out to 30 m.
        /// The inner limit follows the vehicle's own length — the root
        /// BoxCollider matches the mesh in every family, so half its
        /// Z size plus 1.5 m keeps the camera out of the hull at full
        /// zoom-in; without a collider it falls back to 2.5 m. The
        /// root lossy scale is applied so a user-scaled model (Model
        /// Settings scale) zooms to its real world size.
        /// </summary>
        private void FreeLookDistanceRange(out float min, out float max)
        {
            // Build #389: range follows hull bounds — the old
            // 15 m inner cap sat on the City Destroyer's rim
            // and the 30 m outer cap was inside its scaled
            // chase framing. Standard ships unchanged
            // (scale 1: min as before, max 30 m).
            float scale = HullFramingScale();
            max = Mathf.Max(FreeLookMaxDistance, FarDistance * scale * 1.5f);
            min = 2.5f;
            BoxCollider box = target != null ? target.GetComponent<BoxCollider>() : null;
            if (box != null)
            {
                float halfLen = box.size.z * 0.5f * Mathf.Abs(target.lossyScale.z);
                min = Mathf.Clamp(halfLen + 1.5f, 2.5f, 15f * scale);
            }
            if (max < min + 1f)
            {
                max = min + 1f;
            }
        }

        /// <summary>
        /// Build #389: chase offset forward blended between
        /// the flat heading (level chase / maneuver blend)
        /// and the ship's full forward (scenery-roll frame).
        /// Blend changes only near level (pitch input start /
        /// release settle / maneuver start-end), where the
        /// two forwards are never opposite, so the slerp is
        /// always well-defined; at blend 1 it is the ship's
        /// forward exactly.
        /// </summary>
        private Vector3 BlendedRollForward(Vector3 headingForward)
        {
            // Build #392: in manual attitude flight the frame
            // forward is the clean nose (NoseForward, no visual
            // pitch lean); target.forward includes the lean and
            // cancelled the up/down tilt on screen.
            Vector3 frameForward = targetVehicle != null
                && targetVehicle.IsManualAttitudeFlight
                ? targetVehicle.NoseForward : target.forward;
            if (worldRollBlend >= 1f)
            {
                return frameForward;
            }
            Vector3 baseForward = Vector3.Slerp(headingForward,
                frameForward, maneuverCamBlend);
            if (worldRollBlend <= 0f)
            {
                return baseForward;
            }
            return Vector3.Slerp(baseForward, frameForward,
                worldRollBlend).normalized;
        }

        /// <summary>
        /// Free-look pitch floor: 5° on the ground (the camera never
        /// goes under the vehicle), −80° while flying (under-vehicle
        /// look — the camera may drop below the vehicle and look up at
        /// its underside; the ground clamp keeps it above terrain).
        /// </summary>
        private float CurrentMinPitch
        {
            get { return IsFlyingNow() ? FreeLookMinPitchFlying : FreeLookMinPitch; }
        }

        private bool IsFlyingNow()
        {
            return targetVehicle != null && targetVehicle.IsFlying;
        }

        /// <summary>
        /// 2026-12-01 (Jesse, screenshot 197): cockpit view hides the
        /// player vehicle's own opaque hull renderers so the pilot sees
        /// out, not the inside of their own ship (nose/spine parts
        /// ahead of the seat used to block the view). Runs every frame:
        /// the renderer cache refreshes when the target changes
        /// (vehicle switch / respawn), and only renderers this code
        /// disabled are ever re-enabled (hiddenByCockpit) — other
        /// systems' renderer toggles are never touched. The hide is
        /// suppressed while the garage is open (HangarView shows the
        /// same vehicle) and in photo mode (the orbit must show the
        /// ship); leaving either re-applies it. Transparent effects
        /// (dive beams, flames, glass) stay visible.
        /// 2026-12-04 (build #113 — Jesse: cockpit view should be a
        /// first-person view): hiding the WHOLE hull was the defect —
        /// with no vehicle visible at all the seat reads as a floating
        /// camera, not a pilot's seat. Now only the renderers that
        /// actually block the forward view from the seat are hidden
        /// (CockpitRendererBlocksView: double-sided hull interior,
        /// or mesh geometry ahead of the seat above the eye inside
        /// the forward view frustum). The nose/hood/dash below the
        /// sight line stays visible, so the player sees the world
        /// from the pilot's seat with the vehicle's nose ahead of
        /// them. Measured on the real meshes: the Tumbler body has
        /// 0 blocking vertices from its seat (nose tops out 0.12 m
        /// below the eye) and the 1989 Batmobile body has 0 either
        /// (nose tops out 0.14 m below the eye) — both stay visible.
        /// </summary>
        private void UpdateOwnShipVisibility()
        {
            // Refresh the cache when the target changes.
            if (target != ownShipRoot)
            {
                ownShipRoot = target;
                hiddenByCockpit = null;
                ownShipRenderers = null;
                cockpitBlockingRenderers = null;
                if (target != null)
                {
                    ownShipRenderers = new List<Renderer>(
                        target.GetComponentsInChildren<Renderer>(true));
                    cockpitBlockingRenderers = ComputeCockpitBlockingRenderers();
                }
                // Force re-apply of the current want-state below.
                ownShipHidden = false;
            }
            // 2026-12-05 (build #138): never hide the hull while
            // a pan runs — the pan is an external orbit even from
            // the cockpit seat, and an invisible vehicle would
            // make the orbit show empty sky.
            bool wantHidden = IsCockpit && !pan360Active && !RearViewEnabled && !IsGarageOpen() && !PhotoMode.IsPhotoModeActive;
            if (wantHidden == ownShipHidden && hiddenByCockpit != null)
            {
                return;
            }
            if (wantHidden)
            {
                // The blocking set is computed on target change; if
                // it is somehow missing (a renderer added after the
                // cache refresh), compute it now rather than hiding
                // nothing or everything.
                if (cockpitBlockingRenderers == null && ownShipRenderers != null)
                {
                    cockpitBlockingRenderers = ComputeCockpitBlockingRenderers();
                }
                hiddenByCockpit = new List<Renderer>();
                if (ownShipRenderers != null)
                {
                    for (int i = 0; i < ownShipRenderers.Count; i++)
                    {
                        Renderer r = ownShipRenderers[i];
                        if (r == null || !r.enabled || IsEffectRenderer(r))
                        {
                            continue;
                        }
                        // Build #113: hide only the renderers that
                        // actually block the forward view from the
                        // seat. Everything else — the nose, hood and
                        // dash below the sight line — stays visible,
                        // so the view reads as first-person.
                        if (cockpitBlockingRenderers == null
                            || !cockpitBlockingRenderers.Contains(r))
                        {
                            continue;
                        }
                        r.enabled = false;
                        hiddenByCockpit.Add(r);
                    }
                }
            }
            else
            {
                if (hiddenByCockpit != null)
                {
                    for (int i = 0; i < hiddenByCockpit.Count; i++)
                    {
                        Renderer r = hiddenByCockpit[i];
                        if (r != null)
                        {
                            r.enabled = true;
                        }
                    }
                    hiddenByCockpit = null;
                }
            }
            ownShipHidden = wantHidden;
        }

        /// <summary>
        /// Build #113: the renderers whose geometry actually blocks
        /// the pilot's forward view from the seat, computed once per
        /// vehicle (on target change). A renderer blocks when
        /// CockpitRendererBlocksView says so; effect renderers
        /// (transparent) and disabled renderers are never candidates
        /// — the per-frame hide only ever touches this set, and the
        /// re-show path only ever re-enables what this set hid.
        /// </summary>
        private HashSet<Renderer> ComputeCockpitBlockingRenderers()
        {
            HashSet<Renderer> blocking = new HashSet<Renderer>();
            if (ownShipRenderers == null)
            {
                return blocking;
            }
            Vector3 seatLocal = CockpitSeatOffset();
            for (int i = 0; i < ownShipRenderers.Count; i++)
            {
                Renderer r = ownShipRenderers[i];
                if (r == null || !r.enabled || IsEffectRenderer(r))
                {
                    continue;
                }
                if (CockpitRendererBlocksView(r, seatLocal))
                {
                    blocking.Add(r);
                }
            }
            return blocking;
        }

        /// <summary>
        /// Build #113: true when this renderer would block the
        /// pilot's forward view from the seat, so it must be hidden
        /// in cockpit mode. Two ways to block: (a) any of its
        /// materials is double-sided (URP Lit _Cull == Off, set from
        /// the glTF doubleSided flag in build #63) — from the seat
        /// the hull interior is rendered, so it would fill the view;
        /// (b) its mesh has a vertex ahead of the seat and above the
        /// eye inside the forward view frustum (a tall nose, fin or
        /// canopy frame). A single-sided mesh whose geometry ahead of
        /// the seat stays below the eye (the usual nose/hood) does
        /// NOT block, so it stays visible and the view reads as
        /// first-person. Renderers with no testable mesh fall back to
        /// hidden (the old whole-hull behaviour) — a MeshRenderer
        /// with no MeshFilter renders nothing anyway, so hiding it
        /// is harmless.
        /// </summary>
        private bool CockpitRendererBlocksView(Renderer r, Vector3 seatLocal)
        {
            if (r == null)
            {
                return false;
            }
            if (IsDoubleSidedRenderer(r))
            {
                return true;
            }
            MeshFilter filter = r.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null)
            {
                return true;
            }
            Vector3[] verts = mesh.vertices;
            if (verts == null || verts.Length == 0)
            {
                return true;
            }
            // Mesh-local vertices into vehicle-root-local space (the
            // seat offset is root-local, so the test is pitch- and
            // scale-invariant — the root's world scale cancels).
            Matrix4x4 meshToRoot = target.worldToLocalMatrix
                * filter.transform.localToWorldMatrix;
            // Bound the cost on huge meshes (1989 Batmobile 195k
            // verts): sample at most ~8000 vertices. A blocking part
            // (canopy roof, fin) spans many vertices, so sampling
            // cannot miss one.
            int stride = Mathf.Max(1, verts.Length / 8000);
            float cosLimit = Mathf.Cos(40f * Mathf.Deg2Rad);
            for (int i = 0; i < verts.Length; i += stride)
            {
                Vector3 lv = meshToRoot.MultiplyPoint3x4(verts[i]);
                if (lv.z <= seatLocal.z + 0.05f)
                {
                    continue;
                }
                if (lv.y <= seatLocal.y)
                {
                    continue;
                }
                Vector3 dir = lv - seatLocal;
                if (dir.sqrMagnitude < 0.0001f)
                {
                    continue;
                }
                if (Vector3.Dot(dir.normalized, Vector3.forward) >= cosLimit)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Build #113: true when any material on the renderer is
        /// double-sided (URP Lit _Cull == Off). Materials without a
        /// _Cull property use URP's Cull Back default, so they read
        /// as single-sided.
        /// </summary>
        private static bool IsDoubleSidedRenderer(Renderer r)
        {
            Material[] mats = r.sharedMaterials;
            if (mats == null)
            {
                return false;
            }
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m != null && m.HasProperty("_Cull")
                    && m.GetInt("_Cull") == (int)UnityEngine.Rendering.CullMode.Off)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Re-show every renderer hidden for cockpit view. Called by
        /// HangarView when the garage opens: it disables this component,
        /// so the per-frame visibility update stops running — without
        /// this, docking in cockpit mode would leave the ship invisible
        /// in the hangar (the hangar shows the live player vehicle).
        /// On close the component re-enables and LateUpdate re-applies
        /// the hide if the player is still in cockpit mode.
        /// </summary>
        public void RestoreOwnShipRenderers()
        {
            if (hiddenByCockpit != null)
            {
                for (int i = 0; i < hiddenByCockpit.Count; i++)
                {
                    Renderer r = hiddenByCockpit[i];
                    if (r != null)
                    {
                        r.enabled = true;
                    }
                }
                hiddenByCockpit = null;
            }
            ownShipHidden = false;
            ownShipRenderers = null;
            cockpitBlockingRenderers = null;
            ownShipRoot = null;
        }

        /// <summary>
        /// True for renderers that are visual effects, not hull: any
        /// material on the transparent queue (renderQueue 3000+) —
        /// dive-light beams, exhaust flames, glow quads, glass. Those
        /// stay visible in cockpit view.
        /// </summary>
        private static bool IsEffectRenderer(Renderer r)
        {
            Material[] mats = r.sharedMaterials;
            if (mats == null)
            {
                return false;
            }
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m != null && m.renderQueue >= 3000)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsGarageOpen()
        {
            return GarageUI.Instance != null && GarageUI.Instance.IsOpen;
        }

        /// <summary>
        /// Driver's-seat world position (vehicle-local seat offset
        /// through the vehicle transform, so it follows the vehicle's
        /// pitch — terrain slope on the ground, stick pitch in the air.
        /// </summary>
        private Vector3 CockpitSeatWorldPosition()
        {
            return target.TransformPoint(CockpitSeatOffset());
        }

        /// <summary>
        /// Cockpit view direction: the vehicle's forward, plus the
        /// free-look yaw/pitch offsets (LOOK on) applied in the
        /// vehicle's local frame so the view follows the vehicle's
        /// pitch (terrain on the ground, stick pitch in the air —
        /// pitch up and the cockpit view looks up at the sky).
        /// With LOOK off the view is straight ahead.
        /// </summary>
        private Vector3 CockpitViewDirection()
        {
            if (!FreeLookEnabled)
            {
                return target.forward;
            }
            Quaternion localLook = Quaternion.Euler(-freeLookPitch, freeLookYaw, 0f);
            return (target.rotation * localLook) * Vector3.forward;
        }

        /// <summary>
        /// Driver's-seat offset in the vehicle's local space (nose +Z,
        /// up +Y). Per-vehicle values measured from the builder's own
        /// geometry (collider + body parts): Batmobile (0, 1.00, 0.50)
        /// — canopy is mid-body, 1.339 m tall, collider centre y 0.67;
        /// DeLorean (0, 0.95, 0.30) — 1.219 m tall, collider centre y
        /// 0.65; Duster (0, 1.25, 0.20) — inside the glass canopy cube
        /// (0, 1.3, −0.3); Bulwark (0, 1.50, 1.40) — inside the cab
        /// cube; Mammoth (0, 1.90, 2.00) — inside the cab cube. Mod /
        /// unknown vehicles use the root BoxCollider proxy: upper part
        /// of the box, a little forward of centre. Build #216
        /// (2026-12-07): the proxy put the eye above the hull, outside
        /// it, or behind the engines on 174 vehicles — each now has a
        /// measured seat from its own mesh (see the cases below; audit
        /// in ~/workspace/gof2_ground/build216/). 2026-12-01 (Jesse):
        /// the seat alone was not enough — nose/spine parts ahead of
        /// it blocked the view — so in cockpit mode the vehicle's own
        /// opaque hull renderers are hidden too (UpdateOwnShipVisibility;
        /// transparent effects stay), and the seat only sets the eye
        /// point.
        /// </summary>
        private Vector3 CockpitSeatOffset()
        {
            if (targetVehicle != null && targetVehicle.Data != null)
            {
                switch (targetVehicle.Data.Id)
                {
                    case VehicleId.Batmobile:
                        return new Vector3(0f, 1.00f, 0.50f);
                    case VehicleId.DeLorean:
                        return new Vector3(0f, 0.95f, 0.30f);
                    case VehicleId.Duster:
                        return new Vector3(0f, 1.25f, 0.20f);
                    case VehicleId.Bulwark:
                        return new Vector3(0f, 1.50f, 1.40f);
                    case VehicleId.Mammoth:
                        return new Vector3(0f, 1.90f, 2.00f);
// Build #216 (2026-12-07): measured cockpit seats. The BoxCollider
// proxy (0, c.y + s.y*0.25, c.z + s.z*0.18) put the eye above the
// hull, outside it, or behind the engines on these vehicles; each
// seat below was measured from the vehicle's own mesh (highest
// centreline hull-top in the front half of the body, eye 0.08 m
// below the crown, forward of the engine mounts). Submarines use
// the collider tube (their Deep OBJs are fragmented M3G ribbons,
// not closed hulls): eye just under the tube top, 0.5 m forward
// of amidships. Audit: ~/workspace/gof2_ground/build216/
            // --- gof2 ---
            case VehicleId.Gof2Aegir: return new Vector3(0f, 1.26f, -1.20f);
            case VehicleId.Gof2Amboss: return new Vector3(0f, 4.09f, 0.50f);
            case VehicleId.Gof2Azov: return new Vector3(0f, 1.40f, 0.20f);
            case VehicleId.Gof2BergerCrossSpecial: return new Vector3(0f, 2.46f, -0.50f);
            case VehicleId.Gof2BergerCrossXT: return new Vector3(0f, 2.46f, -0.60f);
            case VehicleId.Gof2BlueFyre: return new Vector3(0f, 1.50f, 0.10f);
            case VehicleId.Gof2Dace: return new Vector3(0f, 0.98f, 0.30f);
            case VehicleId.Gof2Darkzov: return new Vector3(0f, 1.24f, 0.20f);
            case VehicleId.Gof2Furious: return new Vector3(0f, 1.04f, 0.20f);
            case VehicleId.Gof2Ghost: return new Vector3(0f, 1.48f, -1.40f);
            case VehicleId.Gof2Groza: return new Vector3(0f, 1.06f, 0.30f);
            case VehicleId.Gof2GrozaMkII: return new Vector3(0f, 1.55f, 0.00f);
            case VehicleId.Gof2Gryphon: return new Vector3(0f, 0.47f, 1.57f);
            case VehicleId.Gof2Hiro: return new Vector3(0f, 1.18f, -0.30f);
            case VehicleId.Gof2Inflict: return new Vector3(0f, 0.97f, 0.00f);
            case VehicleId.Gof2Kinzer: return new Vector3(0f, 0.95f, -1.10f);
            case VehicleId.Gof2KinzerRS: return new Vector3(0f, 1.17f, -1.00f);
            case VehicleId.Gof2Nemesis: return new Vector3(0f, 0.97f, -0.80f);
            case VehicleId.Gof2Phantom: return new Vector3(0f, 1.97f, -0.10f);
            case VehicleId.Gof2PhantomXT: return new Vector3(0f, 1.70f, -0.10f);
            case VehicleId.Gof2Salvhn: return new Vector3(0f, 0.75f, 0.80f);
            case VehicleId.Gof2Scimitar: return new Vector3(0f, 1.52f, -0.80f);
            case VehicleId.Gof2Specter: return new Vector3(0f, 1.04f, -1.90f);
            case VehicleId.Gof2Type43: return new Vector3(0f, 1.56f, -1.70f);
            case VehicleId.Gof2Velasco: return new Vector3(0f, 1.11f, 0.30f);
            case VehicleId.Gof2VoidX: return new Vector3(0f, 0.86f, -1.80f);
            case VehicleId.Gof2VolNoor: return new Vector3(0f, 0.82f, -0.80f);
            case VehicleId.Gof2Wraith: return new Vector3(0f, 0.92f, -1.50f);
            // --- gof3 ---
            case VehicleId.Gof3Inouac600: return new Vector3(0f, 1.48f, 0.61f);
            case VehicleId.Gof3Inouac601: return new Vector3(0f, 1.23f, 0.08f);
            case VehicleId.Gof3Nivelian201: return new Vector3(0f, 1.01f, -0.32f);
            case VehicleId.Gof3Nivelian201Blackred: return new Vector3(0f, 1.01f, -0.32f);
            case VehicleId.Gof3Nivelian201Gold: return new Vector3(0f, 1.01f, -0.32f);
            case VehicleId.Gof3Nivelian201Grgath: return new Vector3(0f, 1.01f, -0.32f);
            case VehicleId.Gof3Nivelian205: return new Vector3(0f, 1.13f, -1.01f);
            case VehicleId.Gof3Nivelian205Gold: return new Vector3(0f, 1.13f, -1.01f);
            case VehicleId.Gof3Nivelian206: return new Vector3(0f, 0.87f, -0.01f);
            case VehicleId.Gof3Nivelian206Gold: return new Vector3(0f, 0.87f, -0.01f);
            case VehicleId.Gof3Nivelian206Moornta2: return new Vector3(0f, 0.87f, -0.01f);
            case VehicleId.Gof3Nivelian207: return new Vector3(0f, 1.80f, -1.16f);
            case VehicleId.Gof3Nivelian207Gold: return new Vector3(0f, 1.80f, -1.16f);
            case VehicleId.Gof3Nivelian208: return new Vector3(0f, 0.67f, -0.56f);
            case VehicleId.Gof3Nivelian208Gold: return new Vector3(0f, 0.67f, -0.56f);
            case VehicleId.Gof3Nivelian208Mkktbkkt: return new Vector3(0f, 0.67f, -0.56f);
            case VehicleId.Gof3Nivelian208Sutoeshii: return new Vector3(0f, 0.67f, -0.56f);
            case VehicleId.Gof3Nivelian209: return new Vector3(0f, 1.47f, -0.32f);
            case VehicleId.Gof3Nivelian209Gold: return new Vector3(0f, 1.47f, -0.32f);
            case VehicleId.Gof3Nivelian210: return new Vector3(0f, 1.08f, -1.75f);
            case VehicleId.Gof3Nivelian210Gold: return new Vector3(0f, 1.08f, -1.75f);
            case VehicleId.Gof3Nivelian220: return new Vector3(0f, 2.37f, -1.28f);
            case VehicleId.Gof3Nivelian221: return new Vector3(0f, 3.29f, -1.42f);
            case VehicleId.Gof3Nivelian222: return new Vector3(0f, 1.94f, -1.17f);
            case VehicleId.Gof3Nivelian222Gold: return new Vector3(0f, 1.94f, -1.17f);
            case VehicleId.Gof3Nivelian222KhadorE2017s03: return new Vector3(0f, 1.94f, -1.17f);
            case VehicleId.Gof3Terran000: return new Vector3(0f, 1.04f, 0.10f);
            case VehicleId.Gof3Terran000Gold: return new Vector3(0f, 1.04f, 0.10f);
            case VehicleId.Gof3Terran000Grgath: return new Vector3(0f, 1.04f, 0.10f);
            case VehicleId.Gof3Terran000Red: return new Vector3(0f, 1.04f, 0.10f);
            case VehicleId.Gof3Terran001: return new Vector3(0f, 1.05f, 0.11f);
            case VehicleId.Gof3Terran001Gold: return new Vector3(0f, 1.05f, 0.11f);
            case VehicleId.Gof3Terran001Grgath: return new Vector3(0f, 1.05f, 0.11f);
            case VehicleId.Gof3Terran004: return new Vector3(0f, 1.07f, 0.34f);
            case VehicleId.Gof3Terran004Acheron2: return new Vector3(0f, 1.07f, 0.34f);
            case VehicleId.Gof3Terran004Gold: return new Vector3(0f, 1.07f, 0.34f);
            case VehicleId.Gof3Terran005: return new Vector3(0f, 0.88f, 0.11f);
            case VehicleId.Gof3Terran005Gold: return new Vector3(0f, 0.88f, 0.11f);
            case VehicleId.Gof3Terran008: return new Vector3(0f, 0.72f, 0.32f);
            case VehicleId.Gof3Terran008Goldgorgon: return new Vector3(0f, 0.72f, 0.32f);
            case VehicleId.Gof3Terran009: return new Vector3(0f, 2.43f, 0.12f);
            case VehicleId.Gof3Terran009Gold: return new Vector3(0f, 2.43f, 0.12f);
            case VehicleId.Gof3Vossk100: return new Vector3(0f, 1.34f, -0.23f);
            case VehicleId.Gof3Vossk100Gold: return new Vector3(0f, 1.34f, -0.23f);
            case VehicleId.Gof3Vossk101: return new Vector3(0f, 1.67f, -0.46f);
            case VehicleId.Gof3Vossk101Gold: return new Vector3(0f, 1.67f, -0.46f);
            case VehicleId.Gof3Vossk102: return new Vector3(0f, 0.74f, -0.30f);
            case VehicleId.Gof3Vossk102Greyshadow: return new Vector3(0f, 0.74f, -0.30f);
            case VehicleId.Gof3Vossk108: return new Vector3(0f, 1.41f, -0.78f);
            case VehicleId.Gof3Vossk108Gold: return new Vector3(0f, 1.41f, -0.78f);
            case VehicleId.Gof3Vossk108Mardk2: return new Vector3(0f, 1.41f, -0.78f);
            // --- sc ---
            case VehicleId.SCBlackSwan: return new Vector3(0f, 1.29f, 0.30f);
            case VehicleId.SCBrutus: return new Vector3(0f, 2.02f, 0.00f);
            case VehicleId.SCEagle: return new Vector3(0f, 1.63f, 0.65f);
            case VehicleId.SCExecutor: return new Vector3(0f, 1.72f, 0.50f);
            case VehicleId.SCExecutorEmber: return new Vector3(0f, 1.72f, 0.50f);
            case VehicleId.SCExecutorSlate: return new Vector3(0f, 1.72f, 0.50f);
            case VehicleId.SCGidorah: return new Vector3(0f, 1.58f, 1.75f);
            case VehicleId.SCGodzilla: return new Vector3(0f, 1.71f, 1.55f);
            case VehicleId.SCGodzillaSolar: return new Vector3(0f, 1.71f, 1.55f);
            case VehicleId.SCGodzillaVerdant: return new Vector3(0f, 1.71f, 1.55f);
            case VehicleId.SCHawk: return new Vector3(0f, 1.03f, 0.15f);
            case VehicleId.SCHornet: return new Vector3(0f, 1.39f, -0.05f);
            case VehicleId.SCManta: return new Vector3(0f, 1.55f, 0.20f);
            case VehicleId.SCMech: return new Vector3(0f, 4.68f, 4.85f);
            case VehicleId.SCMule: return new Vector3(0f, 2.15f, 3.30f);
            case VehicleId.SCMuleSlate: return new Vector3(0f, 2.15f, 3.30f);
            case VehicleId.SCQuad: return new Vector3(0f, 4.33f, 1.00f);
            case VehicleId.SCQuadAzure: return new Vector3(0f, 4.33f, 1.00f);
            case VehicleId.SCQuadCrimson: return new Vector3(0f, 4.33f, 1.00f);
            case VehicleId.SCQuadGold: return new Vector3(0f, 4.33f, 1.00f);
            case VehicleId.SCQuadJade: return new Vector3(0f, 4.33f, 1.00f);
            case VehicleId.SCRex: return new Vector3(0f, 2.22f, 0.10f);
            case VehicleId.SCRodan: return new Vector3(0f, 2.04f, 0.25f);
            case VehicleId.SCRodanCopper: return new Vector3(0f, 2.04f, 0.25f);
            case VehicleId.SCRodanSolar: return new Vector3(0f, 2.04f, 0.25f);
            case VehicleId.SCViper: return new Vector3(0f, 1.10f, 0.20f);
            case VehicleId.SCVulture: return new Vector3(0f, 1.50f, 0.15f);
            case VehicleId.SCVultureEmber: return new Vector3(0f, 1.50f, 0.15f);
            case VehicleId.SCVultureGhost: return new Vector3(0f, 1.50f, 0.15f);
            case VehicleId.SCVultureJade: return new Vector3(0f, 1.50f, 0.15f);
            case VehicleId.SCVultureShadow: return new Vector3(0f, 1.50f, 0.15f);
            // --- cd2 ---
            case VehicleId.CD2BlueIndustrialTruck: return new Vector3(0f, 3.41f, 0.06f);
            case VehicleId.CD2DiabloTruck: return new Vector3(0f, 3.88f, 0.18f);
            case VehicleId.CD2EnergyCar: return new Vector3(0f, 2.60f, 0.06f);
            case VehicleId.CD2GreenBuggy: return new Vector3(0f, 1.93f, 0.14f);
            case VehicleId.CD2IcecreamVan: return new Vector3(0f, 3.06f, 1.64f);
            case VehicleId.CD2Jeep: return new Vector3(0f, 3.01f, 0.33f);
            case VehicleId.CD2MonsterTruck: return new Vector3(0f, 3.88f, 0.28f);
            case VehicleId.CD2MuscleHazard: return new Vector3(0f, 1.41f, -0.02f);
            case VehicleId.CD2NewsVan: return new Vector3(0f, 3.54f, 1.07f);
            case VehicleId.CD2Pimpmobile: return new Vector3(0f, 1.67f, 1.58f);
            case VehicleId.CD2PoliceCar: return new Vector3(0f, 1.54f, 0.07f);
            case VehicleId.CD2RallyCar: return new Vector3(0f, 1.65f, 0.07f);
            case VehicleId.CD2RedBuggy: return new Vector3(0f, 1.93f, 0.14f);
            case VehicleId.CD2RedIndustrialTruck: return new Vector3(0f, 3.41f, 0.06f);
            case VehicleId.CD2RustyTruck: return new Vector3(0f, 3.88f, 0.38f);
            case VehicleId.CD2Snowplow: return new Vector3(0f, 2.96f, 0.13f);
            case VehicleId.CD2Tank: return new Vector3(0f, 2.48f, -0.02f);
            case VehicleId.CD2TankFastfire: return new Vector3(0f, 3.39f, -0.05f);
            case VehicleId.CD2TankLight: return new Vector3(0f, 2.34f, 0.13f);
            case VehicleId.CD2TankRegular: return new Vector3(0f, 2.53f, 0.07f);
            case VehicleId.CD2TankSmasher: return new Vector3(0f, 4.16f, 0.27f);
            case VehicleId.CD2Taxi: return new Vector3(0f, 1.88f, 0.07f);
            // --- imported ---
            case VehicleId.CyberpunkCar: return new Vector3(0f, 1.50f, 0.10f);
            case VehicleId.CyberpunkHovercar: return new Vector3(0f, 1.69f, 0.20f);
            case VehicleId.FlyingCar: return new Vector3(0f, 1.20f, -0.20f);
            case VehicleId.Fury: return new Vector3(0f, 0.92f, -0.60f);
            case VehicleId.Groza: return new Vector3(0f, 2.36f, 1.10f);
            case VehicleId.Gryphon: return new Vector3(0f, 0.73f, 2.00f);
            case VehicleId.Hawk: return new Vector3(0f, 1.93f, 0.00f);
            case VehicleId.MercHovercar: return new Vector3(0f, 1.21f, 0.05f);
            case VehicleId.MoonRover: return new Vector3(0f, 4.00f, 0.90f);
            case VehicleId.Phantom: return new Vector3(0f, 1.62f, -0.10f);
            case VehicleId.PoliceCar: return new Vector3(0f, 0.84f, 1.80f);
            case VehicleId.SciFiCar: return new Vector3(0f, 0.95f, 0.00f);
            case VehicleId.VolNoor: return new Vector3(0f, 0.97f, -0.80f);
            case VehicleId.Ward: return new Vector3(0f, 1.51f, 1.60f);
            case VehicleId.Wraith: return new Vector3(0f, 0.91f, -1.60f);
            // --- jesse ---
            case VehicleId.Batwing1989: return new Vector3(0f, 1.44f, 0.20f);
            case VehicleId.BatwingArkhamAsylum: return new Vector3(0f, 1.12f, 0.00f);
            case VehicleId.BatwingArkhamKnight: return new Vector3(0f, 1.09f, 0.30f);
            case VehicleId.BatwingBatplane1985: return new Vector3(0f, 0.59f, 0.80f);
            case VehicleId.BatwingFlash: return new Vector3(0f, 0.85f, 0.00f);
            case VehicleId.BatwingForever: return new Vector3(0f, 0.70f, 0.10f);
            case VehicleId.BatwingShadowbot: return new Vector3(0f, 1.42f, 0.10f);
            case VehicleId.BatwingTAS: return new Vector3(0f, 0.62f, 0.00f);
            case VehicleId.InnerspaceXForm: return new Vector3(0f, 1.54f, 0.20f);
            case VehicleId.ShadowShip: return new Vector3(0f, 2.60f, 1.20f);
            case VehicleId.StarFury: return new Vector3(0f, 3.14f, 1.50f);
            case VehicleId.VoidCommandShip: return new Vector3(0f, 1.61f, 2.20f);
            case VehicleId.VoidNecro: return new Vector3(0f, 1.76f, -1.20f);
            // 2026-12-08 build #267: the 33 missing Babylon 5 ships.
            case VehicleId.BlueStarScout: return new Vector3(0f, 0.71f, 1.20f);
            case VehicleId.NarnFrazi: return new Vector3(0f, 0.53f, 1.20f);
            case VehicleId.MinbariNial: return new Vector3(0f, 3.81f, 1.20f);
            case VehicleId.ShadowVessel: return new Vector3(0f, 0.52f, 1.20f);
            case VehicleId.MinbariSharlin: return new Vector3(0f, 7.97f, 1.20f);
            case VehicleId.VorlonTransport: return new Vector3(0f, 1.03f, 1.20f);
            case VehicleId.VorlonDreadnaught: return new Vector3(0f, 0.77f, 1.20f);
            case VehicleId.VorlonPlanetKiller: return new Vector3(0f, 1.22f, 1.20f);
            case VehicleId.NarnBinTak: return new Vector3(0f, 0.62f, 1.20f);
            case VehicleId.Zephyr109: return new Vector3(0f, 0.39f, 1.20f);
            case VehicleId.Liandra: return new Vector3(0f, 0.54f, 1.20f);
            case VehicleId.VorlonLightning: return new Vector3(0f, 1.60f, 1.20f);
            case VehicleId.Whitestar: return new Vector3(0f, 1.33f, 1.20f);
            case VehicleId.CentauriSentri: return new Vector3(0f, 7.45f, 1.20f);
            case VehicleId.Excalibur: return new Vector3(0f, 0.71f, 1.20f);
            case VehicleId.SoulHunter: return new Vector3(0f, 3.95f, 1.20f);
            case VehicleId.AuroraStarfury: return new Vector3(0f, 2.97f, 1.20f);
            case VehicleId.BadgerStarfury: return new Vector3(0f, 3.03f, 1.20f);
            case VehicleId.ThunderboltStarfury: return new Vector3(0f, 1.74f, 1.20f);
            case VehicleId.DraziSunHawk: return new Vector3(0f, 0.65f, 1.20f);
            case VehicleId.VreeXorr: return new Vector3(0f, 1.11f, 1.20f);
            case VehicleId.AuroraStarfuryV2: return new Vector3(0f, 2.82f, 1.20f);
            case VehicleId.TestStarFury: return new Vector3(0f, 3.13f, 1.20f);
            case VehicleId.DilgarCruiser: return new Vector3(0f, 1.56f, 1.20f);
            case VehicleId.StribeCruiser: return new Vector3(0f, 2.24f, 1.20f);
            case VehicleId.TechnomageShip: return new Vector3(0f, 1.33f, 1.20f);
            case VehicleId.Lintira: return new Vector3(0f, 4.03f, 1.20f);
            case VehicleId.MinbariGlider: return new Vector3(0f, 4.88f, 1.20f);
            case VehicleId.GQuan: return new Vector3(0f, 0.57f, 1.20f);
            case VehicleId.TLoth: return new Vector3(0f, 1.54f, 1.20f);
            case VehicleId.Spitfire: return new Vector3(0f, 1.31f, 1.20f);
            case VehicleId.ShadowScout: return new Vector3(0f, 3.62f, 1.20f);
            case VehicleId.Tinashi: return new Vector3(0f, 1.13f, 1.20f);
            // --- sub ---
            case VehicleId.SubAquarius: return new Vector3(0f, 1.97f, 0.50f);
            case VehicleId.SubDagon: return new Vector3(0f, 1.39f, 0.50f);
            case VehicleId.SubHyperion: return new Vector3(0f, 0.89f, 0.50f);
            case VehicleId.SubIno: return new Vector3(0f, 1.48f, 0.50f);
            case VehicleId.SubLir: return new Vector3(0f, 1.03f, 0.50f);
            case VehicleId.SubNymphe: return new Vector3(0f, 0.93f, 0.50f);
            case VehicleId.SubOkeanos: return new Vector3(0f, 1.54f, 0.50f);
            case VehicleId.SubPontos: return new Vector3(0f, 2.44f, 0.50f);
            case VehicleId.SubTriops: return new Vector3(0f, 1.53f, 0.50f);
            // --- driveships2 ---
            case VehicleId.VoidCarrierV2: return new Vector3(0f, 2.88f, 1.55f);
            // --- tumbler ---
            case VehicleId.Batpod: return new Vector3(0f, 0.55f, -0.20f);
            case VehicleId.Tumbler: return new Vector3(0f, 1.34f, -0.21f);
            case VehicleId.RoboCopCar: return new Vector3(0f, 1.55f, -0.21f);
            // 2026-12-11 build #364: Iron Man (1.98 m tall prone suit).
            case VehicleId.IronMan: return new Vector3(0f, 1.50f, 0.20f);
            // 2026-12-13 build #382 (v374): Ornithopter
            // (3.60 m tall, 12 m long) — proposed offset.
            case VehicleId.Ornithopter: return new Vector3(0f, 2.70f, 0.50f);
            // 2026-12-13 build #383 (v375): Ecto-1 (roof 2.44 m,
            // 6.85 m long) — proposed offset.
            case VehicleId.Ecto1: return new Vector3(0f, 2.60f, -0.20f);
            // 2026-12-14 build #384 (v376): Cybertruck (roof
            // 2.20 m, 6.85 m long) — proposed offset.
            case VehicleId.Cybertruck: return new Vector3(0f, 2.35f, -0.20f);
            case VehicleId.MysteryMachine: return new Vector3(0f, 4.54f, -0.20f);
            case VehicleId.JurassicJeep: return new Vector3(0f, 3.85f, -0.20f);
            case VehicleId.JurassicExplorer: return new Vector3(0f, 2.96f, -0.20f);
            case VehicleId.HummerH2Limo: return new Vector3(0f, 2.14f, -0.20f);
            case VehicleId.HummerH2: return new Vector3(0f, 2.95f, -0.20f);
            case VehicleId.CybertruckVariant: return new Vector3(0f, 2.35f, -0.20f);
            case VehicleId.GadgetMobile1: return new Vector3(0f, 3.38f, -0.20f);
            case VehicleId.GadgetMobile2: return new Vector3(0f, 2.16f, -0.20f);
            case VehicleId.AlienFighterID4: return new Vector3(0f, 5.14f, 0.20f); // #388 mesh rotated 180 Y
            // Build #389 (381): 10x hull — offset x10 with it.
            // Build #390 (382): 5x again — offset x5 more.
            case VehicleId.CityDestroyerID4: return new Vector3(0f, 1125.00f, -50.00f);
            // Build #389 (v381): 36 m harvester, dome top ~12 m.
            case VehicleId.DuneHarvester: return new Vector3(0f, 13.50f, -2.00f);
            case VehicleId.N8FlyingCar: return new Vector3(0f, 2.40f, -0.20f);
            case VehicleId.MenInBlackFlyingCar: return new Vector3(0f, 2.80f, -0.20f);
            case VehicleId.ArmageddonShuttle: return new Vector3(0f, 8.50f, -1.00f);
            case VehicleId.EnterpriseNCC1701: return new Vector3(0f, 40.00f, -5.00f);
            // Build #445 (v437): X-Wing T-65B, 4.09 m tall
            // S-foil span — proposed offset (Jewel's call).
            case VehicleId.XWingT65B: return new Vector3(0f, 3.60f, -0.50f);
            // Build #445 (v437): TIE Fighter, 8.35 m tall
            // panels — proposed offset (Jewel's call).
            case VehicleId.TieFighter: return new Vector3(0f, 5.60f, -0.50f);
            case VehicleId.TumblerRigged: return new Vector3(0f, 1.67f, 0.20f);
            case VehicleId.TumblerTracks: return new Vector3(0f, 0.84f, 1.49f);
                }
            }
            BoxCollider box = target != null ? target.GetComponent<BoxCollider>() : null;
            if (box != null)
            {
                Vector3 c = box.center;
                Vector3 s = box.size;
                return new Vector3(0f, c.y + s.y * 0.25f, c.z + s.z * 0.18f);
            }
            return new Vector3(0f, 1.0f, 0.3f);
        }

        /// <summary>
        /// Ground floor under the camera: the tunnel floor while the
        /// player is underground, the surface terrain height
        /// everywhere else. TerrainGenerator.SampleHeight knows
        /// nothing about the mine — using it underground pins the
        /// camera to the surface (ground + 1.2 m) while the vehicle
        /// sits at -500 m, so the camera stares straight down at
        /// featureless sand 500 m above the vehicle (mine dock bug,
        /// 2026-11-30: uniform tan screen at Mine Central). The
        /// underground height is MineGateway.UndergroundHeightAt,
        /// the same function VehicleController drives on down here.
        /// </summary>
        private static float CameraGroundHeight(float x, float z)
        {
            if (MineGateway.IsUnderground)
            {
                return MineGateway.UndergroundHeightAt(x, z);
            }
            return TerrainGenerator.SampleHeight(x, z);
        }

        /// <summary>
        /// Build #445 (v437, Jesse video 2026-12-20): when a
        /// vehicle drives or flies under higher elevation the
        /// camera stays on the vehicle instead of zooming way
        /// out. The old ground clamp lifted the camera to
        /// terrain + 1.2 m at the CAMERA's XZ — with a slope
        /// behind the vehicle that hoisted it metres above its
        /// normal height, looking down at a tiny vehicle. Now,
        /// if the terrain at the desired camera position is
        /// higher than the camera, the camera pulls IN toward
        /// the vehicle along its horizontal offset (height
        /// above the vehicle unchanged) to the last point
        /// before the terrain rises into it, so the framing
        /// distance only ever shrinks, never grows. A floor
        /// keeps it outside the hull; if even that point is
        /// inside the slope, any lift is capped at the normal
        /// height above the vehicle, never above it.
        /// Below-vehicle desired positions (360 pan underneath
        /// pass, low free-look) keep the old skim lift, capped
        /// at vehicle height + 1.2 m so they cannot hoist
        /// either.
        /// </summary>
        private Vector3 KeepCameraOnVehicle(Vector3 desiredPos)
        {
            if (target == null)
            {
                return desiredPos;
            }
            float groundY = CameraGroundHeight(desiredPos.x, desiredPos.z);
            if (desiredPos.y >= groundY + 1.2f)
            {
                return desiredPos;
            }
            Vector3 anchor = target.position;
            if (desiredPos.y < anchor.y)
            {
                // Pan-underneath / low free-look skim: lift to
                // the terrain, but never above the vehicle.
                desiredPos.y = Mathf.Min(
                    Mathf.Max(desiredPos.y, groundY + 1.2f),
                    anchor.y + 1.2f);
                return desiredPos;
            }
            Vector3 flatOffset = desiredPos - anchor;
            flatOffset.y = 0f;
            float fullDistance = flatOffset.magnitude;
            if (fullDistance > 0.01f)
            {
                // Scan outward from the vehicle and stop before
                // the first sample where the terrain rises to
                // the camera height, so the line of sight from
                // the vehicle to the camera stays clear of the
                // slope (a clear dip beyond a ridge is not used).
                const int Steps = 24;
                float clearT = 0f;
                float blockedT = 1f;
                bool blocked = false;
                for (int i = 1; i <= Steps; i++)
                {
                    float t = i / (float)Steps;
                    Vector3 p = anchor + flatOffset * t;
                    if (CameraGroundHeight(p.x, p.z) + 1.2f > desiredPos.y)
                    {
                        blockedT = t;
                        blocked = true;
                        break;
                    }
                    clearT = t;
                }
                if (blocked)
                {
                    // Refine the edge so the pull-in moves
                    // smoothly instead of in 1/24 steps.
                    for (int i = 0; i < 8; i++)
                    {
                        float midT = (clearT + blockedT) * 0.5f;
                        Vector3 p = anchor + flatOffset * midT;
                        if (CameraGroundHeight(p.x, p.z) + 1.2f
                            > desiredPos.y)
                        {
                            blockedT = midT;
                        }
                        else
                        {
                            clearT = midT;
                        }
                    }
                    // Floor: stay outside the hull (Jewel's
                    // call — 2.5 m for a standard ship, scaled
                    // with the hull framing).
                    float minT = Mathf.Min(1f,
                        2.5f * HullFramingScale() / fullDistance);
                    float pullT = Mathf.Max(clearT, minT);
                    desiredPos.x = anchor.x + flatOffset.x * pullT;
                    desiredPos.z = anchor.z + flatOffset.z * pullT;
                }
            }
            // Still inside the slope (floor reached, or terrain
            // at the vehicle itself is above the camera): lift
            // only up to the normal height above the vehicle —
            // never the old unbounded terrain + 1.2 m hoist.
            groundY = CameraGroundHeight(desiredPos.x, desiredPos.z);
            if (desiredPos.y < groundY + 1.2f)
            {
                float heightCap = anchor.y + Mathf.Max(1.2f,
                    desiredPos.y - anchor.y);
                desiredPos.y = Mathf.Min(groundY + 1.2f, heightCap);
            }
            return desiredPos;
        }

        private Vector3 ComputeFreeLookDesiredPosition()
        {
            Vector3 targetForward = target.forward;
            targetForward.y = 0f;
            if (targetForward.sqrMagnitude < 0.001f)
            {
                targetForward = Vector3.forward;
            }
            targetForward.Normalize();
            Quaternion yawRot = Quaternion.AngleAxis(freeLookYaw, Vector3.up);
            Vector3 flatDir = yawRot * -targetForward;
            Vector3 offsetDir = flatDir * Mathf.Cos(freeLookPitch * Mathf.Deg2Rad)
                + Vector3.up * Mathf.Sin(freeLookPitch * Mathf.Deg2Rad);
            // Build #389: keep the orbit outside the current
            // hull even after a vehicle switch mid-LOOK.
            float minDist, maxDist;
            FreeLookDistanceRange(out minDist, out maxDist);
            freeLookDistance = Mathf.Clamp(freeLookDistance, minDist, maxDist);
            Vector3 desiredPos = target.position + offsetDir * freeLookDistance;
            return KeepCameraOnVehicle(desiredPos);
        }

        private void HandleFreeLookInput()
        {
            HandleFreeLookTouch();
#if UNITY_EDITOR
            // Editor-only convenience while free-look is on: left-mouse
            // drag orbits, scroll wheel zooms (wheel up = zoom in).
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.isPressed)
                {
                    ApplyOrbitDelta(mouse.delta.ReadValue());
                }
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f)
                {
                    ApplyPinchDelta(wheel * 2f);
                }
            }
#endif
        }

        /// <summary>
        /// Device touch for free-look (New Input System, touch-only).
        /// One finger orbits; a second finger pinches to zoom.
        /// 2026-11-30 (Jesse): touch ANYWHERE in look mode — a touch
        /// is only refused if it BEGAN on a real Button (tap/hold
        /// controls still work: LOOK, CAM, FLY, FIRE, ...). Drags
        /// starting on HUD panels or empty screen orbit the camera
        /// — no dead zones. 2026-12-02 (Jesse, build 42): a drag
        /// starting on the joystick steers the vehicle instead (drive
        /// while looking) — it is excluded from the orbit below, so
        /// steering never fights the camera. While pinching, orbit
        /// deltas are ignored; when the pinch ends, the surviving
        /// finger resumes orbiting from its current position (no jump).
        /// </summary>
        private void HandleFreeLookTouch()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null)
            {
                return;
            }
            EventSystem eventSystem = EventSystem.current;
            foreach (TouchControl touch in touchscreen.touches)
            {
                int id = touch.touchId.ReadValue();
                TouchPhase phase = touch.phase.ReadValue();
                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    if (id == orbitTouchId)
                    {
                        orbitTouchId = -1;
                    }
                    if (id == pinchTouchIdA)
                    {
                        pinchTouchIdA = -1;
                    }
                    if (id == pinchTouchIdB)
                    {
                        pinchTouchIdB = -1;
                    }
                    if (pinchTouchIdA < 0 || pinchTouchIdB < 0)
                    {
                        lastPinchDistance = 0f;
                        if (orbitTouchId >= 0)
                        {
                            lastOrbitPos = TouchPosition(touchscreen, orbitTouchId);
                        }
                    }
                    continue;
                }
                if (phase == TouchPhase.Began)
                {
                    // Only real buttons keep their own behaviour; a
                    // drag starting anywhere else orbits the camera.
                    if (TouchBeganOnButton(eventSystem, touch.position.ReadValue()))
                    {
                        continue;
                    }
                    if (orbitTouchId < 0)
                    {
                        orbitTouchId = id;
                        lastOrbitPos = touch.position.ReadValue();
                    }
                    else if (pinchTouchIdA < 0)
                    {
                        // Second finger: the orbit finger becomes pinch A.
                        pinchTouchIdA = orbitTouchId;
                        pinchTouchIdB = id;
                        lastPinchDistance = Vector2.Distance(
                            touch.position.ReadValue(),
                            TouchPosition(touchscreen, pinchTouchIdA));
                    }
                    continue;
                }
                if (pinchTouchIdA >= 0 && pinchTouchIdB >= 0)
                {
                    if (id == pinchTouchIdA || id == pinchTouchIdB)
                    {
                        float d = Vector2.Distance(
                            TouchPosition(touchscreen, pinchTouchIdA),
                            TouchPosition(touchscreen, pinchTouchIdB));
                        if (lastPinchDistance > 0f)
                        {
                            ApplyPinchDelta(d - lastPinchDistance);
                        }
                        lastPinchDistance = d;
                    }
                }
                else if (id == orbitTouchId && phase == TouchPhase.Moved)
                {
                    Vector2 pos = touch.position.ReadValue();
                    ApplyOrbitDelta(pos - lastOrbitPos);
                    lastOrbitPos = pos;
                }
            }
        }

        /// <summary>
        /// Touch-anywhere rule (2026-11-30): true when the touch began
        /// on a tap Button, a hold button (MobileControls
        /// .HoldButtonHandler) or the speed slider (MobileControls
        /// .SpeedSliderHandler) — those keep their own behaviour in
        /// look mode. Everything else (HUD panels, empty screen) is
        /// free for the camera orbit. 2026-12-02 (Jesse, build 42):
        /// a drag starting on the joystick ring steers the vehicle
        /// (drive while looking), so it is excluded too — the ring's
        /// JoystickHandler is not a Button, so the raycast alone
        /// would miss it (same reason MobileControls'
        /// TouchBeganOnControl checks the ring rect).
        /// GetComponentInParent covers the knob child as well (its
        /// raycastTarget is false, so the ring itself is normally
        /// what the raycast hits). RaycastAll is used instead of
        /// IsPointerOverGameObject so the check can tell buttons
        /// apart from the rest of the UI.
        /// </summary>
        private static bool TouchBeganOnButton(EventSystem eventSystem, Vector2 screenPosition)
        {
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
                // Plain tap Buttons do NOT block the orbit
                // (2026-12-14, Jesse: LOOK barely responded). The
                // HUD is dense with tap buttons, so most swipes
                // began on one and were dead touches. A tap still
                // clicks (no drag = no orbit); a drag orbits and
                // Unity cancels the click on release outside.
                // Hold buttons / slider / joystick below still
                // keep their own behaviour.
                if (go.GetComponent<MobileControls.HoldButtonHandler>() != null)
                {
                    return true;
                }
                if (go.GetComponent<MobileControls.SpeedSliderHandler>() != null)
                {
                    return true;
                }
                if (go.GetComponentInParent<MobileControls.JoystickHandler>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        private static Vector2 TouchPosition(Touchscreen touchscreen, int touchId)
        {
            foreach (TouchControl touch in touchscreen.touches)
            {
                if (touch.touchId.ReadValue() == touchId)
                {
                    return touch.position.ReadValue();
                }
            }
            return Vector2.zero;
        }

        public void SetTarget(VehicleController vehicle)
        {
            targetVehicle = vehicle;
            target = vehicle != null ? vehicle.transform : null;
            lookInitialised = false;
        }

        public void SetTarget(Transform vehicleTransform)
        {
            target = vehicleTransform;
            targetVehicle = vehicleTransform != null
                ? vehicleTransform.GetComponent<VehicleController>()
                : null;
            lookInitialised = false;
        }

        private void AcquireTarget()
        {
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                SetTarget(GameManager.Instance.PlayerVehicle);
            }
        }
    }
}
