using UnityEngine;
using UnityEngine.Rendering;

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
    /// 2026-12-01 (Jesse: "I don't see the lights underwater") —
    /// diagnosis, proven from the files, not guessed:
    ///   (1) The real spot + fill are additional lights, and the URP
    ///       asset has them switched off entirely:
    ///       GroundfireURPAsset.asset has
    ///       m_AdditionalLightsRenderingMode = 0 (Disabled; PerVertex
    ///       = 1, PerPixel = 2). The main directional sun is the only
    ///       light URP shades. The DiveLights code path is sound —
    ///       Bootstrap → Update polls PlayerVehicle + IsDiving →
    ///       Attach → SetLights toggles spot.enabled — the lights DO
    ///       turn on, the renderer just never shades them. Flipping
    ///       that one asset setting to Per Pixel is what makes the
    ///       real lights illuminate anything; it is an asset change,
    ///       deliberately NOT done here (this file is code-only).
    ///       The same setting also silences the hangar lights and the
    ///       mine's follow-lights — they are equally dark until the
    ///       flip. Their intensities are corrected below anyway, so
    ///       they are right the moment the flip happens.
    ///   (2) A Unity spotlight has no visible cone by itself — it
    ///       only lights surfaces. In open water there is nothing
    ///       ahead of the ship for 55+ m, so even with working lights
    ///       the player would see nothing COMING FROM the ship. That
    ///       is why this file now also builds a visible beam: two
    ///       translucent additive cones (outer = the spot's 50 deg
    ///       cone, inner = its 30 deg hot core) plus a glowing lamp
    ///       sphere at the nose. The beam/glow are URP Unlit
    ///       geometry, so they render whether or not additional
    ///       lights are enabled — they are what the player actually
    ///       sees from the front of the ship.
    ///   (3) The old intensities were far too low for URP's
    ///       inverse-square falloff (~1/d^2): intensity 8 at 30 m is
    ///       ~0.009 — invisible even with additional lights on. A
    ///       60 m searchlight needs intensity in the hundreds.
    ///
    /// 2026-12-05 (Jesse: "the headlights are just a bright blob
    /// underwater" — build #132) — the blob is the BEAM CONES, not
    /// the lamp glows (the 0.22 m glows are a few pixels on screen;
    /// the Dec-1 pair change never touched the disc). Proven from
    /// the files + his screenshot: the cones use additive blending
    /// (SrcBlend One, DstBlend One), and with Src = One the source
    /// RGB is added at FULL strength no matter what its alpha is —
    /// so the gradient texture's alpha fade (1 at the lamp, 0 at
    /// the tip) does NOTHING. The cones render at full warm-white
    /// brightness along their whole 45 m length, and the outer
    /// cone's tip ring (21 m radius, 45 m ahead) subtends ~21 deg
    /// half-angle from the chase camera — a solid white disc a
    /// third of the screen wide, white centre (inner cone, 12 m
    /// tip) with a blue rim (outer cone edge). Fix: SrcBlend
    /// SrcAlpha, so the contribution is tint x alpha and the
    /// gradient finally attenuates — the beam is a soft shaft,
    /// brightest at the lamp, nothing at the tip, and the disc is
    /// gone. The lamp glow alpha drops 0.7 -> 0.4 for the same
    /// reason (a little translucent, not a solid ball). The spots
    /// go 500 -> 1500 cd each: at 30 m that is 1.67 lux instead of
    /// 0.56, so surfaces ahead read clearly lit instead of
    /// marginal against the ambient. Note the Dec-1 header above
    /// is out of date on one point: GroundfireURPAsset.asset now
    /// has m_AdditionalLightsRenderingMode = 2 (Per Pixel) and
    /// GraphicsSettings points at it (guid c0528477...), so the
    /// spots DO shade — no asset flip is needed for the lights to
    /// illuminate; the blob was purely the beam blend.
    ///
    /// 2026-12-01 (Jesse: "change all underwater headlights from
    /// one headlight to two headlights") — his screenshots show the
    /// single central lamp as one huge white ball washing out the
    /// screen. The rig is now a mirrored pair: two spots, two beam
    /// pairs and two lamp glows, offset left/right of the nose
    /// centreline by a quarter of the vehicle's width (0.35 m
    /// floor). Each lamp keeps the old single lamp's intensity,
    /// range, angle and colour — two lights, not a brightness
    /// change. The old single 0.35 m glow is gone, replaced by two
    /// 0.22 m glows at the two lamp positions, so the chase camera
    /// reads two distinct lights instead of one central ball.
    ///
    /// Tuning (against the underwater fog: dark blue, 0–55 m, so
    /// anything past ~55 m is fog colour no matter what):
    ///   Spots: TWO, mirrored — warm white, intensity 500 each,
    ///         range 60 m, 50 deg cone with a 30 deg hot core —
    ///         light the seabed / station / creatures ahead once
    ///         the URP asset flip lands. Offset ±lampX from the
    ///         centreline (a quarter of the vehicle width, 0.35 m
    ///         floor).
    ///   Fill: same colour, intensity 40, range 14 m — lights the
    ///         seabed / station pad right under the nose. Still a
    ///         single central fill; it is near-field light, not a
    ///         headlight.
    ///   Beams: one outer + inner cone pair per lamp (45 m long,
    ///         ends inside the fog so the tip fades into the murk
    ///         instead of cutting off), outer cone 50 deg /
    ///         alpha 0.10, inner cone 30 deg / alpha 0.16, fading
    ///         to nothing at the tip via a procedural gradient
    ///         texture.
    ///   Glows: two 0.22 m radius lamp spheres, one at each lamp,
    ///         alpha 0.7.
    /// Two spots + one point fill, no shadows, no per-frame allocations
    /// (Update only reads properties and compares references; the
    /// rig is rebuilt only when the player vehicle changes, e.g. on
    /// vehicle swap or load; the beam meshes/materials are built once
    /// and shared across rebuilds).
    ///
    /// 2026-12-10 (Jesse: "have the underwater headlights auto
    /// attach to the front of the vehicle, where the headlights
    /// actually are, if a vehicle mesh has no headlights, guess"
    /// — build #329) — the lamps used to sit at the BoxCollider's
    /// front face + 0.25 m, at centre + 30% of the collider height
    /// ("near the roofline"). On the RoboCop Car that put them at
    /// y = 1.68 m (roof height) and z = 2.65 m, while the headlights
    /// are at y = 0.80 m, z = 2.15-2.40 m — so the beam and the two
    /// lamp glows floated ahead of and above the nose (Jesse's
    /// 2026-12-10 screenshot, diving at 9 m). The anchor is now
    /// per-vehicle:
    ///   (1) the vehicle's PRIMARY hardpoints, when usable as
    ///       headlights — a front mount (z > 0, no further ahead
    ///       than the nose face + 0.25 m, within the hull vertically
    ///       and laterally) gives the lamps' lateral position and
    ///       height (the nose guns sit where the headlights are on
    ///       the measured cars: RoboCop ±0.55 m, 0.80 m; Batmobile
    ///       ±0.55 m, 0.89 m; Tumbler ±0.55 m, 0.75 m). The lamp Z
    ///       still comes from the nose face, so a muzzle recessed
    ///       behind the bumper does not bury the glow inside the
    ///       body.
    ///   (2) otherwise the GUESS: front face of the hull bounds at
    ///       40% of the hull height above the hull bottom, lamps a
    ///       quarter of the hull width apart each side (0.35 m
    ///       floor) — the same rule, now measured from the bottom
    ///       instead of the centre, so it lands at headlight height
    ///       instead of the roofline. (RoboCop guess: 0.84 m vs the
    ///       real 0.80 m; Batmobile guess: 0.54 m vs the real 0.89 m
    ///       — the mount path is used whenever it exists, so the
    ///       guess only covers vehicles with no usable front mount.)
    ///   The nose face comes from the root BoxCollider (VehicleBuilder
    ///   sets it per-vehicle from the mesh footprint), and the lamp
    ///   clearance ahead of it drops 0.25 m -> 0.10 m so the glow
    ///   hugs the nose instead of floating ahead of it. The fill
    ///   light is unchanged (near-field, not a headlight). Mounts
    ///   that fail validation (the Mammoth fallback primaries at
    ///   (±0.7, 1.2, 3.85) on a car shorter than ~7 m, a tank's
    ///   barrel-tip muzzle ahead of its hull) fall through to the
    ///   guess — nothing can float a lamp off the vehicle.
    ///   The RoboCop Car's mesh has a single shared material (no
    ///   separate emissive headlight marker to find), so no
    ///   material scan is done — the mount / geometry path covers
    ///   it.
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
        // Build #132: 500 -> 1500 cd each — URP inverse-square
        // (lux = I/d^2): at 30 m 1.67 lux instead of 0.56, so
        // surfaces ahead read clearly lit.
        private const float SpotIntensity = 700f; // #404 softer
        private const float SpotRange = 60f;
        private const float SpotAngle = 50f;
        private const float SpotInnerAngle = 30f;

        // Fill (near-field) tuning.
        private const float FillIntensity = 160f; // #404 hull fill
        private const float FillRange = 22f; // #404

        // How far ahead of the nose face the spot housings sit.
        // Build #329: 0.25 -> 0.10 m — the nose now comes from the
        // true front face, so the lamp glow hugs the nose instead
        // of floating ahead of it (the 0.22 m glow overlaps the
        // nose face by 0.12 m: attached, not adrift).
        private const float NoseClearance = 0.10f;

        // Headlight pair (2026-12-01): each lamp sits this far off
        // the nose centreline — a quarter of the vehicle's width,
        // with a 0.35 m floor so narrow vehicles still read as two
        // distinct lights from the chase camera.
        private const float LampOffsetFraction = 0.25f;
        private const float LampOffsetMin = 0.35f;

        // Guess height (build #329): when no usable primary mount
        // exists, the lamps sit this far up the hull, measured from
        // the hull BOTTOM — headlight height, not the roofline the
        // old centre + 30% rule gave (RoboCop guess: 0.84 m vs the
        // real 0.80 m; a ship's nose light lands just below centre).
        private const float HeadlightHeightFraction = 0.40f;

        // A primary mount counts as a headlight only when it is
        // plausibly at the front of THIS vehicle: in front of the
        // centre, no further ahead than the nose face + this, within
        // the hull vertically ± this, and no wider than the hull +
        // this. Rejects the Mammoth fallback primaries (±0.7, 1.2,
        // 3.85) on any car shorter than ~7 m, and a tank's
        // barrel-tip muzzle ahead of its hull.
        private const float MountForwardTolerance = 0.25f;
        private const float MountVerticalTolerance = 0.25f;
        private const float MountLateralTolerance = 0.50f;

        // Visible beam (Unlit geometry — renders even though the
        // URP asset has additional lights disabled; see the header).
        // 45 m long so the tip fades inside the 55 m fog, not past it.
        private const float BeamLength = 60f; // #404 fog end 95
        private const int BeamSegments = 20;
        private const float BeamBaseRadius = 0.3f;
        private const float BeamOuterAlpha = 0.05f; // #404 softer cone
        private const float BeamInnerAlpha = 0.08f; // #404 softer cone
        private const float GlowRadius = 0.22f;
        // Build #132: 0.7 -> 0.4 — a soft translucent lamp glow,
        // not a solid white ball.
        private const float GlowAlpha = 0.22f; // #404

        // Fallback collider (same numbers VehicleBuilder uses when a
        // vehicle def has no collider of its own).
        private static readonly Vector3 FallbackColliderCenter = new Vector3(0f, 0.65f, 0f);
        private static readonly Vector3 FallbackColliderSize = new Vector3(1.9f, 1.3f, 4.3f);

        private Transform attachedVehicle;
        private GameObject rig;
        private Light spotLeft;
        private Light spotRight;
        private Light fill;
        private MeshRenderer beamOuterLeftRenderer;
        private MeshRenderer beamOuterRightRenderer;
        private MeshRenderer beamInnerLeftRenderer;
        private MeshRenderer beamInnerRightRenderer;
        private MeshRenderer glowLeftRenderer;
        private MeshRenderer glowRightRenderer;
        private bool lightsOn;

        // Shared beam assets — built once, reused across rig
        // rebuilds (vehicle swap / load). Not destroyed with the rig.
        private Mesh beamOuterMesh;
        private Mesh beamInnerMesh;
        private Material beamOuterMaterial;
        private Material beamInnerMaterial;
        private Material glowMaterial;
        private Texture2D beamGradient;
        private bool beamAssetsReady;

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
            if (spotLeft != null)
            {
                spotLeft.enabled = on;
            }
            if (spotRight != null)
            {
                spotRight.enabled = on;
            }
            if (fill != null)
            {
                fill.enabled = on;
            }
            if (beamOuterLeftRenderer != null)
            {
                beamOuterLeftRenderer.enabled = on;
            }
            if (beamOuterRightRenderer != null)
            {
                beamOuterRightRenderer.enabled = on;
            }
            if (beamInnerLeftRenderer != null)
            {
                beamInnerLeftRenderer.enabled = on;
            }
            if (beamInnerRightRenderer != null)
            {
                beamInnerRightRenderer.enabled = on;
            }
            if (glowLeftRenderer != null)
            {
                glowLeftRenderer.enabled = on;
            }
            if (glowRightRenderer != null)
            {
                glowRightRenderer.enabled = on;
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
            spotLeft = null;
            spotRight = null;
            fill = null;
            beamOuterLeftRenderer = null;
            beamOuterRightRenderer = null;
            beamInnerLeftRenderer = null;
            beamInnerRightRenderer = null;
            glowLeftRenderer = null;
            glowRightRenderer = null;
            lightsOn = false;
            attachedVehicle = player.transform;

            // Headlight anchor (build #329): the lamps sit at the
            // vehicle's actual headlights, not at a fixed offset
            // from the collider. The hull bounds come from the
            // vehicle's root collider (the same BoxCollider the
            // controller's push-out uses; VehicleBuilder sets it
            // per-vehicle from the mesh footprint, so it IS the
            // hull's front / width / height).
            BoxCollider box = player.GetComponent<BoxCollider>();
            if (box == null)
            {
                box = player.GetComponentInChildren<BoxCollider>();
            }
            Vector3 centre = box != null ? box.center : FallbackColliderCenter;
            Vector3 size = box != null ? box.size : FallbackColliderSize;

            float minY = centre.y - size.y * 0.5f;
            float maxY = centre.y + size.y * 0.5f;
            float noseZ = centre.z + size.z * 0.5f;
            float halfWidth = size.x * 0.5f;
            float lampZ = noseZ + NoseClearance;

            // (1) Primary hardpoints, when usable as headlights:
            // the nose guns sit where the headlights are. (2) Else
            // the guess: front face at 40% of the hull height above
            // the hull bottom, lamps a quarter of the hull width
            // apart each side (0.35 m floor so narrow vehicles still
            // read as two lights).
            float lampXLeft;
            float lampXRight;
            float mountY;
            VehicleId? vehicleId = player.Data != null
                ? player.Data.Id
                : (VehicleId?)null;
            if (vehicleId.HasValue && TryLampPositionsFromPrimaries(
                    vehicleId.Value, minY, maxY, noseZ, halfWidth,
                    out lampXLeft, out lampXRight, out mountY))
            {
                // Mounts give X and Y; Z is the nose face, so a
                // muzzle recessed behind the bumper does not bury
                // the glow inside the body.
            }
            else
            {
                float lampX = Mathf.Max(size.x * LampOffsetFraction, LampOffsetMin);
                lampXLeft = -lampX;
                lampXRight = lampX;
                mountY = minY + size.y * HeadlightHeightFraction;
            }

            rig = new GameObject("DiveLightRig");
            rig.transform.SetParent(player.transform, false);

            spotLeft = AddSpotlight("DiveSpotlightLeft", lampXLeft, mountY, lampZ);
            spotRight = AddSpotlight("DiveSpotlightRight", lampXRight, mountY, lampZ);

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

            // Visible beams + lamp glows: Unlit geometry, so the player
            // sees the lights coming from the front of the ship even
            // though the URP asset currently disables additional
            // lights (see the header). Built once and shared across
            // rig rebuilds; the renderers start disabled and are
            // toggled with the lights in SetLights.
            EnsureBeamAssets();
            if (beamAssetsReady)
            {
                beamOuterLeftRenderer = AddBeamCone("DiveBeamOuterLeft", beamOuterMesh, beamOuterMaterial, lampXLeft, mountY, lampZ);
                beamOuterRightRenderer = AddBeamCone("DiveBeamOuterRight", beamOuterMesh, beamOuterMaterial, lampXRight, mountY, lampZ);
                beamInnerLeftRenderer = AddBeamCone("DiveBeamInnerLeft", beamInnerMesh, beamInnerMaterial, lampXLeft, mountY, lampZ);
                beamInnerRightRenderer = AddBeamCone("DiveBeamInnerRight", beamInnerMesh, beamInnerMaterial, lampXRight, mountY, lampZ);
                glowLeftRenderer = AddLampGlow("DiveLampGlowLeft", lampXLeft, mountY, lampZ);
                glowRightRenderer = AddLampGlow("DiveLampGlowRight", lampXRight, mountY, lampZ);
            }
        }

        /// <summary>
        /// Headlight anchor from the vehicle's primary hardpoints
        /// (build #329). The nose guns sit where the headlights are
        /// on the measured cars (RoboCop ±0.55 m, 0.80 m; Batmobile
        /// ±0.55 m, 0.89 m; Tumbler ±0.55 m, 0.75 m), so a usable
        /// front mount gives the lamps' lateral position and height
        /// directly. A mount is usable only when it is plausibly at
        /// the front of THIS vehicle (see IsUsablePrimaryMount) —
        /// that rejects the Mammoth fallback primaries (±0.7, 1.2,
        /// 3.85) on any car shorter than ~7 m and a tank's
        /// barrel-tip muzzle ahead of its hull; those fall through
        /// to the geometry guess in Attach. Returns the two lamp X
        /// offsets (left negative, right positive) and their shared
        /// height; the lamp Z is the nose face, set by the caller.
        /// A single centreline mount is mirrored across X; a pair
        /// is levelled to their average height so the beams stay
        /// parallel. The spread never goes narrower than the
        /// quarter-width rule, so a centreline mount still reads
        /// as two distinct lights. Never throws: a bad hardpoint
        /// set degrades to the guess.
        /// </summary>
        private static bool TryLampPositionsFromPrimaries(
            VehicleId id, float minY, float maxY, float noseZ, float halfWidth,
            out float lampXLeft, out float lampXRight, out float mountY)
        {
            lampXLeft = 0f;
            lampXRight = 0f;
            mountY = 0f;
            HardpointSet hp;
            try
            {
                hp = Hardpoints.ForVehicle(id);
            }
            catch (System.Exception)
            {
                return false;
            }
            if (hp == null || hp.PrimaryMounts == null || hp.PrimaryMounts.Length == 0)
            {
                return false;
            }
            Vector3 widest = Vector3.zero;
            bool haveWidest = false;
            foreach (Vector3 m in hp.PrimaryMounts)
            {
                if (!IsUsablePrimaryMount(m, minY, maxY, noseZ, halfWidth))
                {
                    continue;
                }
                if (!haveWidest || Mathf.Abs(m.x) > Mathf.Abs(widest.x))
                {
                    widest = m;
                    haveWidest = true;
                }
            }
            if (!haveWidest)
            {
                return false;
            }
            Vector3 opposite = Vector3.zero;
            bool haveOpposite = false;
            if (Mathf.Abs(widest.x) > 0.01f)
            {
                foreach (Vector3 m in hp.PrimaryMounts)
                {
                    if (!IsUsablePrimaryMount(m, minY, maxY, noseZ, halfWidth))
                    {
                        continue;
                    }
                    if (Mathf.Sign(m.x) != Mathf.Sign(widest.x))
                    {
                        opposite = m;
                        haveOpposite = true;
                        break;
                    }
                }
            }
            // Lateral spread. A real pair keeps each mount's own
            // offset (the guns ARE the headlights: RoboCop ±0.55 m,
            // not the quarter-width ±0.53 m), floored at
            // LampOffsetMin so a very narrow pair still reads as two
            // lights. A single centreline mount mirrors out to the
            // quarter-width rule instead (halfWidth * 2 is the full
            // width, so * LampOffsetFraction is the usual lampX).
            if (haveOpposite)
            {
                // The opposite mount may sit at a different |x|; use
                // the wider of the two so the pair stays symmetric.
                float spread = Mathf.Max(
                    Mathf.Abs(widest.x), Mathf.Abs(opposite.x), LampOffsetMin);
                lampXLeft = -spread;
                lampXRight = spread;
                mountY = (widest.y + opposite.y) * 0.5f;
            }
            else
            {
                float spread = Mathf.Max(
                    Mathf.Abs(widest.x),
                    halfWidth * 2f * LampOffsetFraction,
                    LampOffsetMin);
                lampXLeft = -spread;
                lampXRight = spread;
                mountY = widest.y;
            }
            return true;
        }

        /// <summary>
        /// One primary mount is usable as a headlight when it sits
        /// at the front of this vehicle: in front of the centre,
        /// no further ahead than the nose face + tolerance, within
        /// the hull vertically ± tolerance, and no wider than the
        /// hull + tolerance. Finite components only.
        /// </summary>
        private static bool IsUsablePrimaryMount(
            Vector3 m, float minY, float maxY, float noseZ, float halfWidth)
        {
            if (!float.IsFinite(m.x) || !float.IsFinite(m.y) || !float.IsFinite(m.z))
            {
                return false;
            }
            if (m.z <= 0f || m.z > noseZ + MountForwardTolerance)
            {
                return false;
            }
            if (m.y < minY - MountVerticalTolerance || m.y > maxY + MountVerticalTolerance)
            {
                return false;
            }
            if (Mathf.Abs(m.x) > halfWidth + MountLateralTolerance)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// One searchlight of the mirrored pair. Identity rotation:
        /// a Unity spotlight shines along its transform's +Z, which
        /// is the vehicle's nose (+Z) here. Starts disabled;
        /// SetLights toggles it.
        /// </summary>
        private Light AddSpotlight(string name, float x, float mountY, float noseZ)
        {
            GameObject spotObject = new GameObject(name);
            spotObject.transform.SetParent(rig.transform, false);
            spotObject.transform.localPosition = new Vector3(x, mountY, noseZ);
            Light spot = spotObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = LightColour;
            spot.intensity = SpotIntensity;
            spot.range = SpotRange;
            spot.spotAngle = SpotAngle;
            spot.innerSpotAngle = SpotInnerAngle;
            spot.shadows = LightShadows.None;
            spot.enabled = false;
            return spot;
        }

        /// <summary>
        /// Builds the shared beam meshes/materials once. The gradient
        /// texture fades the beam to nothing at its tip; the two cones
        /// match the spot's outer cone (50 deg) and hot core (30 deg).
        /// </summary>
        private void EnsureBeamAssets()
        {
            if (beamAssetsReady)
            {
                return;
            }

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null)
            {
                unlit = VehicleBuilder.FindLitShader();
            }
            if (unlit == null)
            {
                Debug.LogError("[DiveLights] No usable shader found (URP Lit/Unlit missing) — no visible beam.");
                return;
            }

            beamGradient = BuildBeamGradient();
            float outerTip = BeamLength * Mathf.Tan(SpotAngle * 0.5f * Mathf.Deg2Rad);
            float innerTip = BeamLength * Mathf.Tan(SpotInnerAngle * 0.5f * Mathf.Deg2Rad);
            beamOuterMesh = BuildBeamMesh(BeamLength, BeamBaseRadius, outerTip, BeamSegments);
            beamInnerMesh = BuildBeamMesh(BeamLength, BeamBaseRadius, innerTip, BeamSegments);
            beamOuterMaterial = MakeBeamMaterial(unlit, LightColour, BeamOuterAlpha, beamGradient);
            beamInnerMaterial = MakeBeamMaterial(unlit, LightColour, BeamInnerAlpha, beamGradient);
            glowMaterial = MakeBeamMaterial(unlit, LightColour, GlowAlpha, null);
            beamAssetsReady = beamOuterMesh != null && beamInnerMesh != null
                && beamOuterMaterial != null && beamInnerMaterial != null && glowMaterial != null;
        }

        /// <summary>
        /// 1x64 white gradient, alpha 1 at the lamp end (v = 0)
        /// fading to 0 at the tip (v = 1), so the beam dies out
        /// along its length instead of cutting off.
        /// </summary>
        private static Texture2D BuildBeamGradient()
        {
            const int height = 64;
            Texture2D tex = new Texture2D(1, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[height];
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                float a = Mathf.Pow(1f - t, 1.5f);
                pixels[y] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>
        /// Truncated cone (frustum) along +Z from the origin: base
        /// ring at z = 0, tip ring at z = length. UV.v is 0 at the
        /// base and 1 at the tip, so the gradient texture fades the
        /// beam along its length. Winding is counter-clockwise seen
        /// from outside (front faces outward); the material is cull-
        /// off anyway, so the cone also reads from inside it.
        /// </summary>
        private static Mesh BuildBeamMesh(float length, float baseRadius, float tipRadius, int segments)
        {
            int cols = segments + 1;
            Vector3[] verts = new Vector3[cols * 2];
            Vector3[] norms = new Vector3[cols * 2];
            Vector2[] uvs = new Vector2[cols * 2];
            for (int i = 0; i < cols; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                float u = (float)i / segments;
                verts[i] = new Vector3(c * baseRadius, s * baseRadius, 0f);
                verts[cols + i] = new Vector3(c * tipRadius, s * tipRadius, length);
                norms[i] = new Vector3(c, s, 0f);
                norms[cols + i] = new Vector3(c, s, 0f);
                uvs[i] = new Vector2(u, 0f);
                uvs[cols + i] = new Vector2(u, 1f);
            }
            int[] tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                int b0 = i;
                int b1 = i + 1;
                int t0 = cols + i;
                int t1 = cols + i + 1;
                int t = i * 6;
                tris[t] = b0;
                tris[t + 1] = b1;
                tris[t + 2] = t1;
                tris[t + 3] = b0;
                tris[t + 4] = t1;
                tris[t + 5] = t0;
            }
            Mesh mesh = new Mesh();
            mesh.name = "DiveLightBeam";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Additive transparent URP Unlit material: the beam/glow add
        /// their warm colour onto the dark water instead of covering
        /// it, so they read as light, not as solid geometry. Same
        /// property recipe as the tree's other runtime Unlit materials
        /// (JumpGateSystem.MakeTransparentUnlit), with _Blend 2 =
        /// Additive instead of 0 = Alpha.
        ///
        /// Build #132: _SrcBlend is SrcAlpha, NOT One. With (One,
        /// One) the source RGB is added at full strength whatever
        /// its alpha is, so the gradient texture's fade to nothing
        /// at the tip did nothing and the 45 m cones rendered as a
        /// solid white disc a third of the screen wide (Jesse's
        /// 2026-12-05 screenshot). With (SrcAlpha, One) the
        /// contribution is tint x alpha, so the beam is brightest
        /// at the lamp and nothing at the tip — a soft translucent
        /// shaft. The glow spheres share this material, so their
        /// 0.4 alpha is real now too.
        /// </summary>
        private static Material MakeBeamMaterial(Shader shader, Color tint, float alpha, Texture2D gradient)
        {
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, alpha));
            if (gradient != null)
            {
                mat.SetTexture("_BaseMap", gradient);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_Cull", (int)CullMode.Off);
            mat.SetFloat("_CullMode", 0f);
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        /// <summary>
        /// One beam cone at one lamp's position, extending forward
        /// (+Z) from the nose. Starts disabled; SetLights toggles it.
        /// </summary>
        private MeshRenderer AddBeamCone(string name, Mesh mesh, Material material, float x, float mountY, float noseZ)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(rig.transform, false);
            go.transform.localPosition = new Vector3(x, mountY, noseZ);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            return renderer;
        }

        /// <summary>
        /// Glowing lamp sphere at one lamp of the pair — the visible
        /// source its beam comes from. Starts disabled; SetLights
        /// toggles it.
        /// </summary>
        private MeshRenderer AddLampGlow(string name, float x, float mountY, float noseZ)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(rig.transform, false);
            go.transform.localPosition = new Vector3(x, mountY, noseZ);
            go.transform.localScale = Vector3.one * (GlowRadius * 2f);
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = glowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            return renderer;
        }
    }
}
