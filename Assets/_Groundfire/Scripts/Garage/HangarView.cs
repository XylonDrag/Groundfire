using System;
using System.Collections.Generic;
using UnityEngine;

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
        /// </summary>
        public enum HangarEnvironment { Ground, Sky, Space, Underwater }

        public static HangarEnvironment CurrentEnvironment { get; private set; } = HangarEnvironment.Ground;

        public static void SetEnvironment(HangarEnvironment env)
        {
            CurrentEnvironment = env;
        }

        private GameObject hangarRoot;
        private Transform hangarModel;
        private bool hangarBuilt;
        private bool hangarFailed;
        // 2026-11-29: cached fill lights (ApplyEnvironmentLighting
        // tints them by the hangar environment on every Show).
        private Light[] fillLights;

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
            IsShown = true;
            SnapCameraToVehicle();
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
            // 2026-11-29 jump gate: the hangar environment resets to
            // Ground when the garage closes (the dock zone sets it
            // again on the next entry).
            CurrentEnvironment = HangarEnvironment.Ground;
            shownVehicle = null;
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
            FramingFor(shownVehicle, orbitYawOffset, out cameraPos, out lookAt);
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
                shownVehicle = current;
                PlaceHangar(shownVehicle);
                cameraSnapped = false;
            }
            if (shownVehicle == null)
            {
                return;
            }
            UpdateOrbitDrag();
            Vector3 cameraPos;
            Vector3 lookAt;
            FramingFor(shownVehicle, orbitYawOffset, out cameraPos, out lookAt);
            if (!cameraSnapped)
            {
                mainCamera.transform.position = cameraPos;
                mainCamera.transform.LookAt(lookAt);
                cameraSnapped = true;
                return;
            }
            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, cameraPos, k);
            mainCamera.transform.LookAt(lookAt);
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
                            && touch.position.x < hangarEdgeX)
                        {
                            orbitTouchId = touch.fingerId;
                            orbitLastX = touch.position.x;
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
            if (Input.GetMouseButtonDown(0) && Input.mousePosition.x < hangarEdgeX)
            {
                orbitMouseDragging = true;
                orbitLastX = Input.mousePosition.x;
            }
            else if (Input.GetMouseButton(0) && orbitMouseDragging)
            {
                orbitYawOffset += (Input.mousePosition.x - orbitLastX) * OrbitDegreesPerPixel;
                orbitLastX = Input.mousePosition.x;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                orbitMouseDragging = false;
            }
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
            float dist = FramingDistance(VehicleLength(vehicle));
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
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 horiz = fwd * (dist * 0.82f) + right * (dist * 0.45f);
            if (yawOffsetDeg != 0f)
            {
                horiz = Quaternion.AngleAxis(yawOffsetDeg, Vector3.up) * horiz;
            }
            cameraPos = vehicle.position
                + horiz
                + Vector3.up * (dist * 0.32f);
            lookAt = vehicle.position + Vector3.up * 0.8f;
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
            hangarRoot.SetActive(false);
            hangarBuilt = true;
            Debug.Log("[HangarView] Built " + built + " parts, floor top "
                + floorTop.ToString("F2") + " m" + (foundFloor ? "" : " (fallback)") + ".");
        }

        private void AddFillLights()
        {
            // Two warm point lights high inside the hangar so the
            // vehicle reads clearly. The hangar's own light strips
            // are emissive FLOOR strips (orange), not ceiling lights,
            // so without these the car would rely on the sun alone.
            // Intensity ~2 matches the scene sun (1.1).
            // 2026-11-29: cached so ApplyEnvironmentLighting can tint
            // them (cool blue at the underwater station).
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
        /// 2026-11-29: fill-light tint by hangar environment — cool
        /// blue at the underwater station (the water outside is blue
        /// and the sun is dim a kilometre down), warm everywhere
        /// else. Applied on every Show so no tint ever leaks between
        /// locations.
        /// </summary>
        private void ApplyEnvironmentLighting()
        {
            if (fillLights == null)
            {
                return;
            }
            Color tint = CurrentEnvironment == HangarEnvironment.Underwater
                ? new Color(0.55f, 0.75f, 1f)
                : new Color(1f, 0.95f, 0.85f);
            foreach (Light light in fillLights)
            {
                if (light != null)
                {
                    light.color = tint;
                }
            }
        }

        /// <summary>
        /// URP Lit material from a resolved GLB material: base colour
        /// + base map, normal map, metallic/smoothness, emissive
        /// (the orange floor light strips), transparent setup for
        /// BLEND parts (Window, LightGlassCover), and cull-off for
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
