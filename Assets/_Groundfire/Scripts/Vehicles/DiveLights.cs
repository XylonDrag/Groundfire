using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// 2026-11-30 (Jesse): dive lights, like Deep Odyssey's submarine
    /// searchlight — a forward spotlight plus a small near-field fill
    /// light, mounted at the player vehicle's nose, on ONLY while the
    /// player is diving so they can see in the dark water.
    ///
    /// Self-contained on purpose: the tree has other agents editing
    /// VehicleController / GameManager / GarageUI / Economy / GameData
    /// right now, so this file touches NONE of them. It reads only
    /// public state (GameManager.Instance.PlayerVehicle,
    /// VehicleController.IsDiving) and hooks itself up at runtime via
    /// RuntimeInitializeOnLoadMethod — no scene edit, no one-line
    /// hookup needed anywhere else.
    ///
    /// Tuning (against the underwater fog: dark blue, 0–55 m, so
    /// anything past ~55 m is fog colour no matter what):
    ///   Spot: warm white, intensity 8, range 60 m, 50 deg cone with
    ///         a 30 deg hot core — bright enough to punch through the
    ///         fog out to its edge, then fading into fog, not a hard cut.
    ///   Fill: same colour, intensity 2, range 14 m — lights the
    ///         seabed / station pad right under the nose.
    /// One spot + one point, no shadows, no per-frame allocations
    /// (Update only reads properties and compares references; the
    /// rig is rebuilt only when the player vehicle changes, e.g. on
    /// vehicle swap or load).
    ///
    /// The Deep research report (~/workspace/deep_ref/DEEP_OCEAN_DESIGN.md)
    /// had NOT landed when this was written, so no Deep-specific light
    /// numbers were used — cone/range/colour are this game's own
    /// tuning and can be adjusted once the report lands.
    /// </summary>
    public class DiveLights : MonoBehaviour
    {
        // Spot (searchlight) tuning.
        private static readonly Color LightColour = new Color(1.0f, 0.96f, 0.88f);
        private const float SpotIntensity = 8f;
        private const float SpotRange = 60f;
        private const float SpotAngle = 50f;
        private const float SpotInnerAngle = 30f;

        // Fill (near-field) tuning.
        private const float FillIntensity = 2f;
        private const float FillRange = 14f;

        // How far ahead of the nose the spot housing sits.
        private const float NoseClearance = 0.25f;

        // Fallback collider (same numbers VehicleBuilder uses when a
        // vehicle def has no collider of its own).
        private static readonly Vector3 FallbackColliderCenter = new Vector3(0f, 0.65f, 0f);
        private static readonly Vector3 FallbackColliderSize = new Vector3(1.9f, 1.3f, 4.3f);

        private Transform attachedVehicle;
        private GameObject rig;
        private Light spot;
        private Light fill;
        private bool lightsOn;

        /// <summary>
        /// Zero-edit hookup: creates the one persistent DiveLights
        /// object after the first scene loads. Idempotent — a second
        /// call (domain reload, scene re-entry) finds the existing
        /// component and does nothing.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<DiveLights>() != null)
            {
                return;
            }

            GameObject go = new GameObject("DiveLights");
            DontDestroyOnLoad(go);
            go.AddComponent<DiveLights>();
        }

        private void Update()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController player = gameManager != null ? gameManager.PlayerVehicle : null;

            if (player == null)
            {
                SetLights(false);
                return;
            }

            if (player.transform != attachedVehicle || rig == null)
            {
                Attach(player);
            }

            SetLights(player.IsDiving);
        }

        private void SetLights(bool on)
        {
            if (on == lightsOn)
            {
                return;
            }

            lightsOn = on;
            if (spot != null)
            {
                spot.enabled = on;
            }
            if (fill != null)
            {
                fill.enabled = on;
            }
        }

        /// <summary>
        /// (Re)builds the light rig under the given player vehicle.
        /// The rig is a child of the vehicle, so it follows heading
        /// and pitch, and is destroyed with the vehicle on swap/load
        /// (Update then rebuilds it on the new one).
        /// </summary>
        private void Attach(VehicleController player)
        {
            if (rig != null)
            {
                Destroy(rig);
            }
            spot = null;
            fill = null;
            lightsOn = false;
            attachedVehicle = player.transform;

            // Nose position from the vehicle's root collider (the
            // same BoxCollider the controller's push-out uses).
            BoxCollider box = player.GetComponent<BoxCollider>();
            if (box == null)
            {
                box = player.GetComponentInChildren<BoxCollider>();
            }
            Vector3 centre = box != null ? box.center : FallbackColliderCenter;
            Vector3 size = box != null ? box.size : FallbackColliderSize;

            float noseZ = centre.z + size.z * 0.5f + NoseClearance;
            // Searchlight height: near the roofline at the front.
            float mountY = centre.y + size.y * 0.3f;

            rig = new GameObject("DiveLightRig");
            rig.transform.SetParent(player.transform, false);

            GameObject spotObject = new GameObject("DiveSpotlight");
            spotObject.transform.SetParent(rig.transform, false);
            spotObject.transform.localPosition = new Vector3(0f, mountY, noseZ);
            // Identity rotation: a Unity spotlight shines along its
            // transform's +Z, which is the vehicle's nose (+Z) here.
            spot = spotObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = LightColour;
            spot.intensity = SpotIntensity;
            spot.range = SpotRange;
            spot.spotAngle = SpotAngle;
            spot.innerSpotAngle = SpotInnerAngle;
            spot.shadows = LightShadows.None;
            spot.enabled = false;

            GameObject fillObject = new GameObject("DiveFillLight");
            fillObject.transform.SetParent(rig.transform, false);
            fillObject.transform.localPosition = new Vector3(0f, centre.y, centre.z + size.z * 0.25f);
            fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = LightColour;
            fill.intensity = FillIntensity;
            fill.range = FillRange;
            fill.shadows = LightShadows.None;
            fill.enabled = false;
        }
    }
}
