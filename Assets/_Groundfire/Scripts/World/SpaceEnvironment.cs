using System;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Space environment (2026-11-29, Jesse): "an all new space
    /// environment looking very much like Galaxy on Fire 2 with a
    /// space station that they can dock at that acts as a garage and
    /// showing the planet beneath it."
    ///
    /// All code-built (no external assets), in the same scene, 8 km
    /// east of the ground world (see JumpGateSystem for why):
    ///   - Star shell: ~700 code-built quad stars on a 2300 m shell
    ///     around the station (3 brightness tiers) — still covers
    ///     the bigger 2000x2000 box, whose far corner is 1414 m out.
    ///   - Planet: UV-sphere radius 2200 m centred at
    ///     (8000, -2600, 0) — surface 400 m below the station — with
    ///     a procedural ocean/continent/cloud texture and a faint
    ///     atmosphere haze shell (radius 2260 m).
    ///   - Space station: code-built structure at (8000, 250, 0)
    ///     — 140 m spine, central hub, 2 dock arms, 4 solar arrays,
    ///     emissive window strips. 2026-12-06 (build #187 — Jesse):
    ///     the coded dock pad disc that used to cap the station
    ///     is gone — ships dock at the CENTRE of the station
    ///     itself (the station root), no round docking mesh.
    ///   - Dock = garage: a GarageZone at the station centre
    ///     (Town = Dusthaven — any town works, the garage UI is
    ///     identical everywhere; the uniform roster applies, same
    ///     as the town garages). The zone is at (-1550, 250, 550),
    ///     radius 25 m.
    ///   - Return jump gate: (-1300, 250, 370), yaw -54 deg (faces
    ///     the station), built by JumpGateSystem.BuildGate.
    ///     (2026-12-07, build #251: the station and the gate
    ///     moved by Δ = (−9550, +550) — above the land now.)
    ///   - Traffic: 40 code-built ships on straight passes through
    ///     a 2000 m box around the station (see SpaceTraffic) — the
    ///     ships the player sees flying by outside the hangar.
    ///     (2026-11-30, Jesse: 5x neutral population — was 8.)
    ///   - Asteroid belt (2026-11-30, Jesse: asteroids in space):
    ///     24 cratered rocks (see SpaceAsteroids) in a belt around
    ///     the station, 300-900 m out, slow tumble. The rock model
    ///     is Mint's "Rocky Space Asteroid", CC0 — NO asteroid mesh
    ///     exists in the workspace GoF2 extractions (7,624 .aem
    ///     files searched: ships, stations, planets only), so this
    ///     is a downloaded model, not a GoF2 extraction. Each rock
    ///     has a SphereCollider, so the controller's push-out treats
    ///     it like a ground rock (pushed out + slowed + thud, NO
    ///     damage — there is no collision-damage path anywhere in
    ///     the game). Credited in CreditsUI.cs.
    ///   - Space creatures (2026-11-30, Jesse: space creatures):
    ///     3 space whales + 5 void jellyfish (see SpaceCreatures),
    ///     drifting in slow circles around the station. Real 3D
    ///     models (whale by Quaternius, CC0; jellyfish by Poly by
    ///     Google, CC-BY 3.0), same neutral construction as the
    ///     ambient creatures — no colliders, no health, no AI, never
    ///     in GetLiveNpcs(). Credited in CreditsUI.cs.
    ///
    /// HANGAR (Jesse 2026-11-29 ~14:26): the station garage uses the
    /// SAME sci-fi hangar GLB as every other garage (HangarView.cs
    /// loads it from Resources) — NO new hangar interior was built
    /// here. The outside view is the difference: the traffic ships
    /// fly past the station on paths that cross the pad's sight
    /// lines, and the starfield + planet are the backdrop. When the
    /// player is near the pad, StationDockEnvironment sets
    /// HangarView.CurrentEnvironment = Space (HangarView.Hide
    /// resets it to Ground).
    ///
    /// Everything here is built at scene start and costs nothing
    /// on the ground: the whole zone is 8 km out, past the ground
    /// camera's far plane (1000 m) and fog range, so it is never
    /// drawn or visited while driving.
    ///
    /// VOID SPACE (2026-12-05, build #148 — Void homeworld):
    /// the same zone mirrored at +40,000 m X (centre 48000, box
    /// 47000–49000, Y band 60–500), built lazily by
    /// SpaceEnvironment.EnsureVoid: star shell, planet (lava
    /// seas / dark magenta land, build #148), the Void space
    /// station (Vossk station mesh re-skinned pink — no GoF2
    /// Void station mesh exists in-tree), the return gate
    /// (39221, 250, -5 — build #200: pulled back in from #189's
    /// (49250, 250, -900) so the trigger sits inside the box;
    /// the old (48250, 250, -180) sat inside the 700 m crown
    /// disc; build #251 moved it by Δ = (−9550, +550)), the
    /// Void inter-world ring (39250, 250, 150, yaw 270°), and
    /// the dock zone + hangar environment on the pad. The Vossk
    /// end of the pair (the east ring at 19250, 250, 950,
    /// yaw 90°) builds with the Vossk world (2026-12-05
    /// (build #145 — Void homeworld)). Deliberately absent: no
    /// moon, no space traffic, no asteroids, no space creatures.
    /// </summary>
    public class SpaceEnvironment : MonoBehaviour
    {
        public static readonly Vector3 PlanetCenter = new Vector3(JumpGateSystem.SpaceCenterX, -2600f, JumpGateSystem.SpaceCenterZ);
        public const float PlanetRadius = 2200f;
        public const float AtmosphereRadius = 2260f;
        // Build #391 follow-up (Jesse: black disc in space):
        // backdrop radii sit inside the smallest far plane the
        // game writes (3000 m ground floor; 6000 m in space), so
        // a camera-centred shell can never be far-plane clipped
        // into a disc — for a normal ship or the 7500 m City
        // Destroyer (far ~29 km) alike. Was 3500 / 3800 m, which
        // the old 3000 m ChaseCamera floor clipped mid-cap.
        public const float StarShellRadius = 2300f;

        // 2026-12-06 (build #198 — Jesse): each world's space wears
        // the background of its jumpgate image — a procedural
        // nebula shell, one per world, just outside the star shell.
        // Build #391 follow-up: radius 3800 -> 2500 m (see
        // StarShellRadius) and the follow test below is now the
        // SHIP's distance to its station, not the camera's — a
        // City Destroyer chase camera sits ~11.9 km behind the
        // ship, past the old camera test, which snapped the shell
        // back to the station and left the camera outside it
        // looking at a clipped disc. Only the current world's
        // shells are ever active (the Destroyer's ~29 km far plane
        // would otherwise show neighbouring worlds' shells 20 km
        // away as discs); mid-corridor every shell is off and the
        // corridor stars keep their sparse-on-black look.
        public const float NebulaShellRadius = 2500f;
        public const float NebulaFollowRadius = 6000f;

        // --- moon (2026-11-30, Jesse: landable moon in space) ---
        // Fixed layout shared with the moon station / rover agents:
        // centre (-800, 0, 1200) — 750 m east, 650 m north of the
        // space station — radius 350 m, so the top of the moon is
        // y = 350, inside the space Y band (60–500). The station
        // pad (sibling agent's) sits at (-800, 350, 1200), the top
        // point of the moon.
        // 2026-12-07 (build #251): the whole space layer moved
        // rigidly by (-9550, +550) — the old centre was
        // (8750, 0, 650) and the old pad (8750, 350, 650). The
        // offsets from the station (+750, +650) are unchanged.
        public static readonly Vector3 MoonCentre = new Vector3(JumpGateSystem.SpaceCenterX + 750f, 0f, JumpGateSystem.SpaceCenterZ + 650f);
        public const float MoonRadius = 350f;
        public const float MoonTopY = 350f;

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the Vossk
        // moon sits at the same +20,000 m X offset as everything
        // else in the Vossk world — centre (19200, 0, 1200), same
        // radius, same terrain (same craters, same relief: the two
        // moons are identical rock, 20 km apart). The planet is
        // mirrored the same way. The two moons are 20 km apart, so
        // the nearer centre is unambiguous for any position in
        // either space zone — the moon helpers below route by
        // nearest centre instead of taking a world.
        // 2026-12-07 (build #251): the old Vossk moon centre was
        // (28750, 0, 650) — the whole space layer moved rigidly by
        // (-9550, +550).
        public static Vector3 MoonCentreFor(WorldId world)
        {
            return MoonCentre + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        public static Vector3 PlanetCenterFor(WorldId world)
        {
            return PlanetCenter + new Vector3(WorldData.WorldOffsetFor(world), 0f, 0f);
        }

        /// <summary>The centre of whichever moon (Terran or Vossk) is nearer to (x, z).</summary>
        public static Vector3 NearestMoonCentre(float x, float z)
        {
            float dTerran = (x - MoonCentre.x) * (x - MoonCentre.x) + (z - MoonCentre.z) * (z - MoonCentre.z);
            Vector3 vossk = MoonCentreFor(WorldId.Vossk);
            float dVossk = (x - vossk.x) * (x - vossk.x) + (z - vossk.z) * (z - vossk.z);
            return dVossk < dTerran ? vossk : MoonCentre;
        }
        // Landing plain: the flattened top, flat at y = 350 out to
        // 150 m from the top point. The sphere blends back in over
        // 150–250 m (smoothstep), so there is no cliff at the plain
        // edge — driving off the plain is a smooth slope down the
        // moon's shoulder.
        public const float MoonPlainRadius = 150f;
        public const float MoonBlendRadius = 250f;
        // Moon terrain (2026-11-30, Jesse: moon terrain + craters):
        // the plain is real terrain now, not a billiard table —
        // gentle value-noise relief (same style as
        // TerrainGenerator.RawHeight: layered sines + 2-octave value
        // noise, deterministic integer hash) plus real crater bowls
        // with raised rims. Relief + craters fade to exactly 0 over
        // 200–250 m, so the surface joins the bare sphere at the
        // blend radius with no step. The station pad stays flat:
        // terrain is forced to 0 within 40 m of the pad centre,
        // blending out to 55 m; the parked lander spot (135 m east
        // of the centre) is likewise flat within 15 m, blending to
        // 25 m. No crater rim reaches either flat area (checked
        // against the table below).
        public const float MoonPadFlatRadius = 40f;
        public const float MoonPadBlendRadius = 55f;
        // Parked lander spot, moon-local (135 m east of the top
        // point — the same spot MoonLander parks its lander).
        public const float MoonLanderLocalX = 135f;
        public const float MoonLanderLocalZ = 0f;
        public const float MoonLanderFlatRadius = 15f;
        public const float MoonLanderBlendRadius = 25f;
        // Relief + craters fade out over this band so the terrain
        // meets the bare sphere exactly at MoonBlendRadius.
        public const float MoonTerrainFadeStart = 200f;
        // Spherical wrap (2026-11-30, Jesse: "loop the terrain on
        // the moon that way there is no driving off — you'll just
        // start back at the beginning point or wherever the center
        // is"). The drivable surface is a heightfield, so it only
        // covers the top cap down to the limb (d = MoonRadius) —
        // past the limb there is no y(x, z) to drive on, the sphere
        // curves underneath. Instead of falling off, crossing the
        // limb wraps the vehicle back to the landing plain (see
        // TryWrapMoonLimb). TryMoonHeight stays true for a band
        // past the limb (MoonLimbBand) so GroundHeight.At never
        // falls through to the ground-terrain noise for a moon
        // position — pitch/roll samples just past the limb read
        // the limb height (0) instead of a noise spike — and the
        // fly floor over the band is the space floor, unchanged.
        // The wrap return point is moon-local (0, -60): 60 m south
        // of the pad centre — on the plain, 45 m clear of the pad
        // disc edge, 44 m clear of the nearest solar array, on the
        // opposite side from the beacon column at local (0, +120).
        public const float MoonLimbBand = 50f;
        public const float MoonWrapReturnLocalX = 0f;
        public const float MoonWrapReturnLocalZ = -60f;

        /// <summary>
        /// Real craters (moon-local x/z, radius, bowl depth).
        /// 9 on the plain, 4 on the shoulder — all deterministic,
        /// all clear of the pad flat (rim edge ≥ 55 m from the
        /// centre) and of the lander spot (rim edge ≥ 15 m from
        /// (135, 0)). Depth ≈ 0.35 × radius; the rim rises
        /// 0.18 × depth just outside the bowl.
        /// </summary>
        private struct MoonCrater
        {
            public float x;
            public float z;
            public float radius;
            public float depth;
            public MoonCrater(float x, float z, float radius, float depth)
            {
                this.x = x;
                this.z = z;
                this.radius = radius;
                this.depth = depth;
            }
        }

        private static readonly MoonCrater[] MoonCraters = new MoonCrater[]
        {
            // Plain craters (d ≤ 150 m from the top point).
            new MoonCrater(-85f, 40f, 12f, 4.2f),
            new MoonCrater(70f, -75f, 10f, 3.5f),
            new MoonCrater(-30f, -95f, 9f, 3.2f),
            new MoonCrater(95f, 55f, 8f, 2.8f),
            new MoonCrater(-115f, -35f, 11f, 3.8f),
            new MoonCrater(30f, 105f, 7f, 2.4f),
            new MoonCrater(-55f, 75f, 8f, 2.8f),
            new MoonCrater(120f, -30f, 7f, 2.4f),
            new MoonCrater(10f, -125f, 9f, 3.0f),
            // Shoulder craters (d 150–250 m; the edge fade shallows
            // the outer ones — they sit on the sphere slope).
            new MoonCrater(-180f, 60f, 14f, 4.5f),
            new MoonCrater(160f, 140f, 12f, 4.0f),
            new MoonCrater(60f, -210f, 15f, 5.0f),
            new MoonCrater(-40f, 225f, 10f, 3.2f),
        };

        /// <summary>
        /// Moon surface height from horizontal distance to the top
        /// point (the moon's vertical axis): the bare radial
        /// profile — flat 350 m on the plain, smoothstep blend to
        /// the sphere over 150–250 m, bare sphere beyond. This is
        /// the BASE the terrain sits on; the drivable surface is
        /// MoonSurfaceY, which adds MoonTerrainOffset. Call only
        /// with d &lt;= MoonRadius.
        /// </summary>
        public static float MoonSurfaceYFromDistance(float d)
        {
            if (d <= MoonPlainRadius)
            {
                return MoonTopY;
            }
            float sphereY = Mathf.Sqrt(Mathf.Max(0f, MoonRadius * MoonRadius - d * d));
            if (d >= MoonBlendRadius)
            {
                return sphereY;
            }
            float t = (d - MoonPlainRadius) / (MoonBlendRadius - MoonPlainRadius);
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(MoonTopY, sphereY, t);
        }

        /// <summary>
        /// Moon surface height at world (x, z) — the single source
        /// of truth for the drivable surface: base profile +
        /// terrain (relief + craters). The mesh (BuildMoon), the
        /// ground-height hook (GroundHeight.At via TryMoonHeight)
        /// and the moon NPCs (NpcAI moon mode, which samples this
        /// instead of the ground terrain) all read this function,
        /// so what you drive on is what you see. Inside the disc (d &lt;=
        /// MoonRadius) this is the real surface; past the limb it
        /// returns 0 (the bare sphere's y at the limb — the
        /// terrain offset is already 0 out there), which is the
        /// value TryMoonHeight reports for its limb band.
        /// </summary>
        public static float MoonSurfaceY(float x, float z)
        {
            Vector3 c = NearestMoonCentre(x, z);
            return MoonSurfaceYLocal(x - c.x, z - c.z);
        }

        /// <summary>
        /// Same as MoonSurfaceY, in moon-local coordinates (x/z
        /// offsets from the top point) — the form the mesh builder
        /// uses, since its vertices are already local.
        /// </summary>
        public static float MoonSurfaceYLocal(float lx, float lz)
        {
            float d = Mathf.Sqrt(lx * lx + lz * lz);
            return MoonSurfaceYFromDistance(d) + MoonTerrainOffset(lx, lz, d);
        }

        /// <summary>
        /// Terrain offset over the base profile: gentle relief (two
        /// octaves of the same value noise the planet/moon textures
        /// use, ±1.6 m, plus a low sine swell, ±0.8 m — about
        /// ±2.4 m total) and the crater bowls + rims. Fades to
        /// exactly 0 over 200–250 m, and is forced to 0 inside the
        /// pad flat and the lander flat, so the pad stays flush and
        /// the lander sits level.
        /// </summary>
        private static float MoonTerrainOffset(float lx, float lz, float d)
        {
            if (d >= MoonBlendRadius)
            {
                return 0f;
            }
            // Relief: broad undulation + finer roughness.
            float relief = 2.0f * (Noise2(lx * 0.0067f, lz * 0.0067f) - 0.5f)
                + 1.2f * (Noise2(lx * 0.018f + 11.7f, lz * 0.018f + 4.3f) - 0.5f)
                + 0.8f * Mathf.Sin(lx * 0.02f + 1.3f) * Mathf.Cos(lz * 0.017f + 0.6f);
            // Craters: bowl inside the rim, raised rim outside it.
            float craters = 0f;
            for (int i = 0; i < MoonCraters.Length; i++)
            {
                MoonCrater c = MoonCraters[i];
                float dx = lx - c.x;
                float dz = lz - c.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                float s = dist / c.radius;
                if (s < 1f)
                {
                    // Bowl: full depth at the centre, 0 at the rim,
                    // flat tangent at both ends (cos profile).
                    craters -= c.depth * (0.5f + 0.5f * Mathf.Cos(Mathf.PI * s));
                }
                else if (s < 1.6f)
                {
                    // Raised rim: peaks at s = 1.3, back to 0 at 1.6.
                    craters += c.depth * 0.18f * Mathf.Sin(Mathf.PI * (s - 1f) / 0.6f);
                }
            }
            float offset = relief + craters;
            // Pad flat: 0 within 40 m of the pad centre, blending
            // out to 55 m. Lander flat: same, 15 m / 25 m around
            // the parked lander spot.
            offset *= SmoothStep(MoonPadFlatRadius, MoonPadBlendRadius, d);
            float ldx = lx - MoonLanderLocalX;
            float ldz = lz - MoonLanderLocalZ;
            float landerD = Mathf.Sqrt(ldx * ldx + ldz * ldz);
            offset *= SmoothStep(MoonLanderFlatRadius, MoonLanderBlendRadius, landerD);
            // Edge fade: full terrain to 200 m, exactly 0 at 250 m
            // so the surface joins the bare sphere with no step.
            offset *= 1f - SmoothStep(MoonTerrainFadeStart, MoonBlendRadius, d);
            return offset;
        }

        private static float SmoothStep(float edge0, float edge1, float v)
        {
            float t = Mathf.Clamp01((v - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// True when (x, z) is over the moon disc, with the top
        /// surface height in moonY — plus the limb band (see the
        /// spherical-wrap note at MoonLimbBand): true out to
        /// MoonRadius + MoonLimbBand, where moonY is the limb
        /// height (0), so GroundHeight.At never falls through to
        /// the ground-terrain noise for any moon position, and the
        /// fly-floor callers keep their space floor out there.
        /// GroundHeight.At calls this first, so FollowGround drives
        /// on the moon; the space fly floor in VehicleController
        /// calls it too, so a low flyer is lifted over the surface
        /// instead of clipping through the rock. The height is
        /// MoonSurfaceY — the full terrain (relief + craters), not
        /// just the base profile.
        /// </summary>
        public static bool TryMoonHeight(float x, float z, out float moonY)
        {
            Vector3 c = NearestMoonCentre(x, z);
            float dx = x - c.x;
            float dz = z - c.z;
            float d2 = dx * dx + dz * dz;
            float outer = MoonRadius + MoonLimbBand;
            if (d2 > outer * outer)
            {
                moonY = 0f;
                return false;
            }
            moonY = MoonSurfaceY(x, z);
            return true;
        }

        /// <summary>
        /// Spherical wrap (2026-11-30, Jesse: loop the moon
        /// terrain so there is no driving off). THE WRAP RULE:
        /// a vehicle driving on the moon (ground mode, in space)
        /// whose horizontal distance from the moon's vertical axis
        /// reaches the limb (d &gt;= MoonRadius, 350 m) reappears
        /// on the landing plain at moon-local (0, -60) — 60 m
        /// south of the station pad centre — at the exact terrain
        /// height there, with its heading and speed unchanged and
        /// still driving (ground mode, no takeoff, no brake). The
        /// player drives off the edge and comes back around to the
        /// start, ready to drive again — the same direction they
        /// were going, from the centre area. No upper distance
        /// bound: ground mode in space only exists on the moon
        /// (FLY-off is gated to the landing plain), so anything
        /// past the limb in ground mode belongs back at the plain.
        /// Returns false (wrappedPos = pos) inside the disc.
        /// The caller (VehicleController) runs this after the
        /// movement step and before FollowGround, and clears
        /// groundSnapped so the vehicle snaps onto the plain the
        /// same frame instead of lerping up from the limb height.
        /// Flying/diving vehicles never wrap — the sky above the
        /// moon is open space, and the fly floor already keeps a
        /// low flyer out of the rock.
        /// </summary>
        public static bool TryWrapMoonLimb(Vector3 pos, out Vector3 wrappedPos)
        {
            Vector3 c = NearestMoonCentre(pos.x, pos.z);
            float dx = pos.x - c.x;
            float dz = pos.z - c.z;
            float d2 = dx * dx + dz * dz;
            if (d2 < MoonRadius * MoonRadius)
            {
                wrappedPos = pos;
                return false;
            }
            float rx = c.x + MoonWrapReturnLocalX;
            float rz = c.z + MoonWrapReturnLocalZ;
            wrappedPos = new Vector3(rx, MoonSurfaceY(rx, rz), rz);
            return true;
        }

        /// <summary>
        /// True when the position is over the flat landing plain
        /// (within 150 m of the top point). The landing gate in
        /// VehicleController.ToggleFly: FLY-off in space is allowed
        /// only here — everywhere else in space there is still no
        /// landing.
        /// </summary>
        public static bool IsOverMoonLandingPlain(Vector3 pos)
        {
            Vector3 c = NearestMoonCentre(pos.x, pos.z);
            float dx = pos.x - c.x;
            float dz = pos.z - c.z;
            return dx * dx + dz * dz <= MoonPlainRadius * MoonPlainRadius;
        }

        private static SpaceEnvironment instance;

        private System.Collections.Generic.List<Material> returnGateDiscMats =
            new System.Collections.Generic.List<Material>();

        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // each disc\'s world, in the same order as returnGateDiscMats
        // — the pulse colour is cyan in Terran, accent green in Vossk.
        private System.Collections.Generic.List<WorldId> returnGateDiscWorlds =
            new System.Collections.Generic.List<WorldId>();

        // 2026-12-02 (galaxy map, build 20 — inter-world gate):
        // the inter-world rings' discs, pulsed in Update with
        // the same recipe as the return gates' (own material
        // instances, not the shared cache).
        private System.Collections.Generic.List<Material> interWorldGateDiscMats =
            new System.Collections.Generic.List<Material>();

        // 2026-12-02 (galaxy map, build 21): same, for the inter-world rings.
        private System.Collections.Generic.List<WorldId> interWorldGateDiscWorlds =
            new System.Collections.Generic.List<WorldId>();

        // 2026-12-15 (build #390 / v382 — Dune system): every
        // inter-world ring built by this instance, keyed by
        // ordered pair (from << 32 | to). BuildDune builds both
        // directions for pairs involving its world, so existing
        // worlds gain their Dune rings lazily; this set stops a
        // second Dune build (or a retry) duplicating a ring.
        // Existing builds call each ordered pair once, so their
        // behaviour is unchanged. Instance field, not static:
        // a scene reload rebuilds the rings from scratch.
        private readonly System.Collections.Generic.HashSet<long> interWorldGatesBuilt =
            new System.Collections.Generic.HashSet<long>();

        // 2026-12-15 (build #390 / v382 — Dune system): the
        // name suffix every per-world space root already uses —
        // "" for Terran, the enum name for every other world.
        // Replacing the long ternaries with this preserves every
        // existing name exactly and gives each Dune world its
        // own unique roots (StarShellArrakis, PlanetCaladan,
        // SpaceStationGiediPrime, JumpGateSpaceIx, ...).
        private static string WorldSuffix(WorldId world)
        {
            return world == WorldId.Terran ? "" : world.ToString();
        }

        // 2026-12-06 (build #198 — Jesse): the per-world nebula
        // shells (parallel lists — the shell transform and its
        // station, so Update can follow / snap back per shell).
        // Build #391 follow-up: star shells tracked the same way,
        // both with their world, so UpdateBackdropShells can keep
        // exactly one world's backdrop active, camera-centred.
        private System.Collections.Generic.List<Transform> nebulaShells =
            new System.Collections.Generic.List<Transform>();
        private System.Collections.Generic.List<Vector3> nebulaStations =
            new System.Collections.Generic.List<Vector3>();
        private System.Collections.Generic.List<WorldId> nebulaWorlds =
            new System.Collections.Generic.List<WorldId>();
        private System.Collections.Generic.List<Transform> starShells =
            new System.Collections.Generic.List<Transform>();
        private System.Collections.Generic.List<WorldId> starWorlds =
            new System.Collections.Generic.List<WorldId>();
        // Backdrop clones of the shared emissive star materials
        // (Background queue / no depth write) — the shared
        // originals must not be mutated.
        private System.Collections.Generic.Dictionary<Material, Material> backdropStarMats =
            new System.Collections.Generic.Dictionary<Material, Material>();
        private Camera cachedNebulaCam;
        // Build #427 (Jesse v415 video: space choppy, land fine):
        // the active backdrop pair, cached so UpdateBackdropShells
        // (Update + LateUpdate) does not scan every shell built so
        // far twice a frame. Full scan only on world/show change
        // or every 120 frames (self-heal, see UpdateBackdropShells).
        private Transform activeNebulaShell;
        private Transform activeStarShell;
        private WorldId backdropAppliedWorld;
        private bool backdropAppliedShow;
        private bool backdropAppliedValid;
        private int backdropAppliedFrame = -100000;
        // Build #417 (Jesse): relevant 4K wrap background per
        // space area (Resources/SpaceBackgrounds/<theme>),
        // cached by theme — see SpaceBackgroundThemeFor.
        private System.Collections.Generic.Dictionary<string, Texture2D>
            spaceBackgroundCache =
            new System.Collections.Generic.Dictionary<string, Texture2D>();
        // Build #416 (Jesse): Ginoya supernova sun — his yellow-
        // sun image as a backdrop billboard + ember field, only
        // in Ginoya space (see UpdateGinoyaSupernova).
        private Transform ginoyaSupernovaRoot;
        private Transform ginoyaSupernovaSun;
        private Material ginoyaEmberMat;

        // --- neighboring planets (build #379 / v371 piece 1,
        // Jesse 2026-12-12) ---
        // Every multi-planet system's other planets hang in this
        // world's space sky as distant labelled bodies (see
        // BuildNeighborPlanets / UpdateNeighborPlanets below).
        // The bodies sit NeighborDistance from the station —
        // outside the 2000x2000 space box (half extent 1000, far
        // corner 1414 m out), inside the 6000 m space far plane
        // from every point in the box (the backdrop shells are
        // camera-centred Background-queue now, build #391, so
        // the discs paint over them wherever they sit)
        // (worst case 3050 + 1414 + radius < 6000). No colliders:
        // a neighbor is a destination you lock and travel to,
        // never a surface, and the space clamp keeps the player
        // 1600+ m short of the nearest body anyway.
        public const float NeighborDistance = 3050f;
        // Build #385 (Jesse 2026-12-14): every planet visible
        // from space sits at ALT 300 — neighbor disc CENTRES
        // are pinned to this altitude in every system/world
        // (was elevations 7-26 degrees, centres up to ~1600 m
        // up). Azimuth spread and NeighborDistance unchanged;
        // planet-lock / approach read Center, so they follow.
        public const float NeighborAltitude = 300f;
        // Build #392 (Jesse 2026-12-15): "Increase the font
        // for the planets viewable in space five times so
        // the user can actually read them." Label glyph
        // height at the disc: fontSize 160 x characterSize
        // 12 / 10 = 192 m, 5.05x the old 64 x 6 / 10 = 38 m,
        // with glyphs rasterised 2.5x larger so the bigger
        // text stays crisp instead of stretching the 64 px
        // atlas. Labels are distance-compensated in
        // UpdateNeighborPlanets (apparent size holds at this
        // station view), and long names in crowded skies
        // wrap / fit-scale to the neighbour spacing arc in
        // BuildNeighborPlanets, so adjacent labels never
        // collide. World-space text renders under the
        // ScreenSpaceOverlay HUD canvases — a label can
        // never cover a button.
        private const int NeighborLabelFontSize = 160;
        private const float NeighborLabelCharacterSize = 12f;
        private const float NeighborLabelHeight =
            NeighborLabelFontSize * NeighborLabelCharacterSize / 10f;
        // Clear gap between disc top and label bottom at
        // station-view scale (the old 55 m centre offset
        // minus the old 19 m half-height, kept).
        private const float NeighborLabelGap = 36f;
        // Build #406 (Jesse): jumpgate symbol outer radius as
        // a fraction of the disc radius — centred on the disc
        // face, big enough to read at station distance,
        // small enough to leave the planet visible around it.
        private const float GateMarkerRadiusFraction = 0.38f;
        // Crosshair lock-on time before USE travel arms — a
        // planet merely crossing the crosshair in a turn never
        // steals a USE press meant for a rock or a dock.
        private const float NeighborLockArmSeconds = 0.6f;
        // Prompt refresh, AsteroidMining's ShowPrompt pattern
        // (same text re-toasted on this cadence while locked).
        private const float NeighborPromptRepeatSeconds = 1.0f;
        // 2026-12-13 (build 372, Jesse video v371): reacquiring
        // the same planet within this window keeps the original
        // lock start, so a brief break while turning does not
        // restart the 0.6 s arm ("locking..." forever).
        private const float NeighborReacquireGraceSeconds = 2.0f;

        private sealed class NeighborBody
        {
            public WorldId Host;
            public WorldId World;
            public string Name;
            public string SystemName;
            public Vector3 Center;
            public float Radius;
            public TextMesh Label;
            // Build #381 / v373 piece B: the disc parts, so the
            // planet-approach flight can grow the whole body
            // (disc + atmosphere + Saturn ring + label offset)
            // as the ship closes on it, and restore it exactly
            // on cancel / arrival. Ring is Saturn-only (null
            // for every other neighbor).
            public Transform BodyTransform;
            public Transform AtmoTransform;
            public Transform RingTransform;
            // Build #406 (Jesse): the gold jumpgate symbol
            // centred on this disc when this planet holds its
            // system's one jumpgate (null otherwise), GoF2-style.
            public Transform GateMarkerTransform;
            public bool IsGatePlanet;
            // Build #391 / v383 (Jesse): the planet BENEATH this
            // world's space zone (Host == World == current world,
            // Center = PlanetCenterFor, Radius = PlanetRadius).
            // Its disc is the BuildPlanet sphere, not a neighbor
            // body, so the transforms/label stay null and disc
            // scaling is a no-op; locking it and pressing USE
            // flies straight down and loads the sky instead of
            // travelling to another world's space.
            public bool IsHomePlanet;
            // Build #392 (Jesse): 5x planet-label bookkeeping.
            // LabelHalfHeight is the unscaled half-height of
            // the (possibly two-line) label block;
            // LabelFitScale is the build-time wrap/fit factor
            // for crowded skies (1 unless the name would
            // collide with its neighbours); LabelScale is the
            // live combined scale (fit x distance
            // compensation); DiscScale mirrors the approach
            // disc growth so the label offset can ride the
            // growing disc at its compensated size.
            public float LabelHalfHeight;
            public float LabelFitScale = 1f;
            public float LabelScale = 1f;
            public float DiscScale = 1f;
        }

        private static int s_groundReapplyFrame = -100000;
        private readonly System.Collections.Generic.List<NeighborBody> neighborBodies =
            new System.Collections.Generic.List<NeighborBody>();
        private readonly System.Collections.Generic.Dictionary<WorldId, GameObject> neighborRoots =
            new System.Collections.Generic.Dictionary<WorldId, GameObject>();
        // Build #427: current host's neighbor bodies, cached —
        // the per-frame label/marker/lock loops used to walk every
        // body of every host built and skip by Host. Rebuilt when
        // the host changes or bodies are added. Root toggling is
        // cached the same way (120-frame self-heal).
        private readonly System.Collections.Generic.List<NeighborBody> currentNeighborBodies =
            new System.Collections.Generic.List<NeighborBody>();
        private WorldId neighborCacheWorld;
        private int neighborCacheCount = -1;
        private WorldId neighborRootAppliedWorld;
        private bool neighborRootAppliedInSpace;
        private bool neighborRootAppliedValid;
        private int neighborRootAppliedFrame = -100000;
        private readonly System.Collections.Generic.HashSet<WorldId> neighborHostsBuilt =
            new System.Collections.Generic.HashSet<WorldId>();
        // One textured material + one atmosphere material per
        // neighbor WORLD, shared by every host sky that shows it
        // (15 distinct neighbor worlds in all) — the 512x256
        // procedural planet texture is generated once per world,
        // not once per body (94 bodies if every world builds).
        // Both caches start empty and fill at build time; no
        // static initializer reads another static, so there is
        // no initialization-order hazard.
        private static readonly System.Collections.Generic.Dictionary<WorldId, Material> s_neighborMaterials =
            new System.Collections.Generic.Dictionary<WorldId, Material>();
        private static readonly System.Collections.Generic.Dictionary<WorldId, Material> s_neighborAtmoMaterials =
            new System.Collections.Generic.Dictionary<WorldId, Material>();
        private Mesh neighborSphereMesh;
        private NeighborBody lockedNeighbor;
        private float neighborLockSince;
        // Build 372: LOCK-button planet lock (sticky, no
        // crosshair needed) + reacquire grace memory.
        private bool buttonLockedNeighbor;
        private NeighborBody lastNeighborBody;
        private float lastNeighborLockSince;
        private float lastNeighborLostTime = -100f;
        private string neighborPrompt;
        private float neighborPromptTime;
        // Build #381 / v373 piece B: after an approach cancel /
        // arrival, the lock prompt stays quiet this long so the
        // cancel / welcome toast is readable (the crosshair may
        // still be on a planet and would re-toast at once).
        private float neighborPromptSuppressUntil;

        // --- planet approach flight (build #381 / v373 piece B,
        // Jesse 2026-12-13: "USE on locked planet must NOT use
        // jumpgate — ship flies straight toward planet, then
        // destination planet space loads") ---
        // USE on an armed neighbor lock no longer engages the
        // inter-world gate row. Instead: Align (autopilot turns
        // the nose onto the disc at cruise) -> Approach
        // (autopilot accelerates straight at the disc while the
        // disc grows) -> Loading (JumpGateSystem loads the
        // destination world's space behind the loading screen,
        // arrival free-flying at its space-arrival point, never
        // at a ring). The ship itself stays inside this world's
        // space box / Y band the whole time — the disc centre
        // sits 3050 m out and up to ~1600 m up, far outside the
        // box the flight clamps enforce, so the closing distance
        // is flown as far as the box allows and the disc's growth
        // carries the rest of the approach read. Cancel any time
        // before Loading: fresh stick / BRAKE / STOP / FLY /
        // DRIVE / manual-aim input drops the autopilot (the
        // controller's FreshAutopilotInput), DEST / KAHDOR /
        // galaxy-map / world-map opening cancels here, and any
        // other autopilot engagement (AUTO, a DEST row, a galaxy
        // trip) supersedes it — every path restores the disc and
        // leaves the ship free-flying where it is, inside the
        // box. Once Loading starts the trip is committed (the
        // loading screen owns the screen; the destination build
        // may already be running).
        private enum PlanetApproachPhase { None, Align, Approach, Loading }
        private PlanetApproachPhase planetApproachPhase = PlanetApproachPhase.None;
        private NeighborBody planetApproachBody;
        // Build #391 / v383: DEST/Khador descent-first routes —
        // run once the sky has loaded (FinishPlanetApproach),
        // dropped on any cancel, so a cancelled descent never
        // resumes a route the player abandoned.
        private System.Action planetApproachOnArrived;
        private WorldId planetApproachFrom;
        private Vector3 planetApproachWaypoint;
        private float planetApproachPhaseTime;
        private float planetApproachDuration;
        private float planetApproachPeakSpeed;
        private const float PlanetApproachAlignAngle = 10f;
        private const float PlanetApproachAlignTimeout = 4f;
        private const float PlanetApproachMaxTravel = 1200f;
        private const float PlanetApproachMinDuration = 3.2f;
        private const float PlanetApproachMaxDuration = 6.5f;
        private const float PlanetApproachMaxPeakSpeed = 240f;
        // Disc growth at the end of the approach: angular size
        // of closing ~74% of the initial distance
        // (1 / (1 - 0.74) ~= 3.85x), so the planet fills the
        // view before the destination space loads.
        private const float PlanetApproachCloseFraction = 0.74f;

        /// <summary>The neighbor planet currently crosshair-
        /// locked in this world's space, if any — for HUD /
        /// future button work to read without owning the lock.</summary>
        public static WorldId? LockedNeighborPlanet
        {
            get
            {
                return instance != null && instance.lockedNeighbor != null
                    ? (WorldId?)instance.lockedNeighbor.World
                    : null;
            }
        }

        /// <summary>Build #381 / v373 piece B: true while a
        /// planet approach flight (align / approach / loading)
        /// is running. JumpGateSystem reads this to suppress
        /// ring triggers the straight approach line may cross —
        /// the flight must never fire a jump gate.</summary>
        public static bool PlanetApproachActive
        {
            get
            {
                return instance != null
                    && instance.planetApproachPhase != PlanetApproachPhase.None;
            }
        }

        /// <summary>Build 372 (Jesse): true while a neighbor
        /// planet is held by the LOCK button cycle.</summary>
        public static bool NeighborButtonLockActive
        {
            get
            {
                return instance != null && instance.buttonLockedNeighbor
                    && instance.lockedNeighbor != null;
            }
        }

        /// <summary>Build 372 (Jesse, v371 video): LOCK button
        /// cycles neighbor planets after NPCs/gate (called by
        /// TargetLockSystem.CycleNpcLock). First press locks the
        /// planet nearest the camera forward; each next press
        /// advances; past the last, clears and returns false.
        /// A button lock is sticky — UpdateNeighborPlanets holds
        /// it without crosshair aim until LOCK cycles past it,
        /// USE travels, or the player leaves space. False when
        /// not in space / this sky has no neighbors.</summary>
        public static bool CycleNeighborLockFromButton()
        {
            if (instance == null || !JumpGateSystem.IsInSpace)
            {
                return false;
            }
            // Build #381 / v373 piece B: LOCK never cycles the
            // planet out from under a running approach flight.
            // Returning true consumes the press (the cycle stops
            // here instead of falling through to NPCs / gate).
            if (instance.planetApproachPhase != PlanetApproachPhase.None)
            {
                return true;
            }
            return instance.CycleNeighborLockFromButtonInternal();
        }

        private bool CycleNeighborLockFromButtonInternal()
        {
            WorldId current = GameManager.CurrentWorld;
            System.Collections.Generic.List<NeighborBody> here =
                new System.Collections.Generic.List<NeighborBody>();
            for (int i = 0; i < neighborBodies.Count; i++)
            {
                if (neighborBodies[i].Host == current)
                {
                    here.Add(neighborBodies[i]);
                }
            }
            if (here.Count == 0)
            {
                return false;
            }
            if (buttonLockedNeighbor && lockedNeighbor != null)
            {
                int idx = here.IndexOf(lockedNeighbor);
                if (idx < 0 || idx + 1 >= here.Count)
                {
                    SetNeighborLock(null);
                    if (HUD.IsCreated)
                    {
                        HUD.Instance.ShowMessage("LOCK CLEARED", 1.5f);
                    }
                    return false;
                }
                SetNeighborLock(here[idx + 1], true);
                return true;
            }
            // First press: planet nearest where the camera looks.
            NeighborBody best = here[0];
            Camera cam = Camera.main;
            if (cam != null)
            {
                float bestAngle = float.MaxValue;
                for (int i = 0; i < here.Count; i++)
                {
                    float angle = Vector3.Angle(cam.transform.forward,
                        here[i].Center - cam.transform.position);
                    if (angle < bestAngle)
                    {
                        bestAngle = angle;
                        best = here[i];
                    }
                }
            }
            SetNeighborLock(best, true);
            return true;
        }

        /// <summary>Build 372: drop a LOCK-button planet lock
        /// (an NPC/gate lock took its place in the cycle).</summary>
        public static void ClearNeighborButtonLock()
        {
            if (instance != null && instance.buttonLockedNeighbor)
            {
                instance.SetNeighborLock(null);
            }
        }

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("SpaceEnvironment");
            instance = go.AddComponent<SpaceEnvironment>();
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): the whole
        // Vossk space zone — second star shell, planet, moon,
        // station, return gate and dock zone — built lazily by
        // VosskWorld.EnsureBuilt (build 3 wires it behind the first
        // travel). Every builder takes a WorldId and reads the For()
        // positions; the Terran calls below pass Terran explicitly,
        // so Terran startup is unchanged. The sub-populations
        // (traffic, asteroids, creatures, dock environment) build
        // themselves the same way.
        private static bool s_vosskBuilt;

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureVossk called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVossk();
            s_vosskBuilt = true;
        }

        private void BuildVossk()
        {
            BuildStarShell(WorldId.Vossk);
            BuildNebulaShell(WorldId.Vossk);
            BuildPlanet(WorldId.Vossk);
            BuildMoon(WorldId.Vossk);
            BuildStation(WorldId.Vossk);
            BuildReturnGate(WorldId.Vossk);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Terran);
            // 2026-12-05 (build #145 — Void homeworld): Vossk's
            // SECOND inter-world ring — the east-facing ring for
            // the Vossk<->Void link (19250, 250, 950). It builds
            // with the Vossk world like the first ring, so a
            // player who reaches Vossk before ever travelling
            // finds both rings in place.
            // 2026-12-07 (build #251): the ring moved by
            // Δ = (−9550, +550) with the space layer.
            BuildInterWorldGate(WorldId.Vossk, WorldId.Void);
            // 2026-12-06 (build #186 — Martian Prime): Vossk's
            // THIRD inter-world ring — the east-facing ring for
            // the Vossk<->Mars link (19250, 250, 1450), same
            // shape as the second ring. The fully connected
            // six-pair gate graph (Jesse 2026-12-06) is complete
            // once all three Mars pairs land.
            // 2026-12-07 (build #251): the ring moved by
            // Δ = (−9550, +550) with the space layer (its z was
            // +900, not +1200 as an older comment said — the
            // #200 fix moved the third rings from +1200 to +900).
            BuildInterWorldGate(WorldId.Vossk, WorldId.Mars);
            // 2026-12-08 (build #257): Vossk's FOURTH, FIFTH and
            // SIXTH inter-world rings — the east-facing rings for
            // the Vossk<->Nivelian, Vossk<->Midorian and
            // Vossk<->Pirate links, same shape as the third ring.
            // They build with the Vossk world like the first three
            // rings, so a player who reaches Vossk before ever
            // travelling finds all six rings in place.
            BuildInterWorldGate(WorldId.Vossk, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Pirate);
            // 2026-12-08 (build #260): Vossk's SEVENTH through
            // THIRTEENTH inter-world rings — the rings for the
            // Vossk<->Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones links, same shape as the earlier
            // rings. They build with the Vossk world like the
            // first rings, so a player who reaches Vossk before
            // ever travelling finds all thirteen rings in place.
            BuildInterWorldGate(WorldId.Vossk, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Grey);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Occular);
            BuildInterWorldGate(WorldId.Vossk, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Vossk<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Vossk, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Vossk, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Vossk, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Venus);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Vossk, WorldId.Earth);
            BuildDockZone(WorldId.Vossk);
            SpaceTraffic.EnsureVossk();
            SpaceAsteroids.EnsureVossk();
            SpaceCreatures.EnsureVossk();
            StationDockEnvironment.EnsureVossk();
        }

        // 2026-12-05 (build #148 — Void homeworld): the whole
        // Void space zone — star shell, planet, station, return
        // gate, the Void inter-world rings (39250, facing west)
        // and dock zone — built lazily by VoidWorld.EnsureBuilt
        // (same shape as EnsureVossk, called from the same step
        // position in the Void step list).
        //
        // What Void space CONTAINS: the Void space station
        // (Vossk station mesh re-skinned pink — no GoF2 Void
        // station mesh exists in-tree, see BuildStation), the
        // return gate (39221, 250, -5), the Void rings of the
        // Vossk<->Void pair (39250, 250, 150, yaw 270°) and
        // the Terran<->Void pair (39250, 250, 950, yaw 270°,
        // build #172), the pink planet below, and the dock zone
        // / hangar environment on the pad. The Vossk end of
        // pair B (the east ring at 19250, 250, 950, yaw 90°)
        // already builds with the Vossk world (BuildVossk,
        // 2026-12-05 (build #145 — Void homeworld)) — it is
        // NOT rebuilt here.
        //
        // DELIBERATELY OMITTED (per spec / task): no moon (no
        // BuildMoon, no moon station/lander/rovers), no space
        // traffic (no SpaceTraffic), no asteroids (no
        // SpaceAsteroids — and no AsteroidMining second
        // instance; the Terran manager scans by distance), no
        // space creatures (no SpaceCreatures). Corridor stars
        // for the 29000..47000 gap land in build #151
        // (BuildCorridorStars builds both gaps) — they are
        // world-independent, built once at startup, not here.
        private static bool s_voidBuilt;

        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureVoid called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVoid();
            s_voidBuilt = true;
        }

        private static bool s_voidBossBuilt;

        /// <summary>Build #416 (Jesse): Void Boss system — star
        /// shell + nebula + the Void station copy + dock zone.
        /// NO planet, NO gates, NO traffic.</summary>
        public static void EnsureVoidBoss()
        {
            if (s_voidBossBuilt) return;
            if (instance == null)
            {
                Ensure();
            }
            instance.BuildStarShell(WorldId.VoidBoss);
            instance.BuildNebulaShell(WorldId.VoidBoss);
            instance.BuildStation(WorldId.VoidBoss);
            instance.BuildDockZone(WorldId.VoidBoss);
            s_voidBossBuilt = true;
        }

        private static bool s_blackHoleBuilt;

        /// <summary>Build #516 (Jesse): The Black Hole — star
        /// shell + nebula + its system jumpgate only. NO
        /// planet, NO station, NO dock zone, NO return gate.
        /// The hole mesh + fighters are BlackHoleArea's.</summary>
        public static void EnsureBlackHole()
        {
            if (s_blackHoleBuilt) return;
            if (instance == null)
            {
                Ensure();
            }
            instance.BuildStarShell(WorldId.BlackHole);
            instance.BuildNebulaShell(WorldId.BlackHole);
            instance.BuildSystemGate(WorldId.BlackHole);
            s_blackHoleBuilt = true;
        }

        private void BuildVoid()
        {
            BuildStarShell(WorldId.Void);
            BuildNebulaShell(WorldId.Void);
            BuildPlanet(WorldId.Void);
            BuildStation(WorldId.Void);
            BuildReturnGate(WorldId.Void);
            BuildSystemGate(WorldId.Void); // build #403 system gate
            BuildInterWorldGate(WorldId.Void, WorldId.Vossk);
            // 2026-12-06 (build #172 — Terran<->Void pair):
            // Void's SECOND inter-world ring — the east-facing
            // ring for the direct Terran<->Void link (39250,
            // 250, 950), same shape as the Vossk second ring.
            // 2026-12-07 (build #251): the ring moved by
            // Δ = (−9550, +550) with the space layer.
            BuildInterWorldGate(WorldId.Void, WorldId.Terran);
            // 2026-12-06 (build #186 — Martian Prime): Void's
            // THIRD inter-world ring — the east-facing ring for
            // the Void<->Mars link (39250, 250, 1450), same
            // shape as the second ring.
            // 2026-12-07 (build #251): the ring moved by
            // Δ = (−9550, +550) with the space layer (its z was
            // +900, not +1200 as an older comment said).
            BuildInterWorldGate(WorldId.Void, WorldId.Mars);
            // 2026-12-08 (build #257): Void's FOURTH, FIFTH and
            // SIXTH inter-world rings — the east-facing rings for
            // the Void<->Nivelian, Void<->Midorian and
            // Void<->Pirate links, same shape as the third ring.
            BuildInterWorldGate(WorldId.Void, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Void, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Void, WorldId.Pirate);
            // 2026-12-08 (build #260): Void's SEVENTH through
            // THIRTEENTH inter-world rings — the rings for the
            // Void<->Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones links, same shape as the earlier
            // rings. They build with the Void world like the
            // first rings, so a player who reaches Void before
            // ever travelling finds all thirteen rings in place.
            BuildInterWorldGate(WorldId.Void, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Void, WorldId.Grey);
            BuildInterWorldGate(WorldId.Void, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Void, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Void, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Void, WorldId.Occular);
            BuildInterWorldGate(WorldId.Void, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Void, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Void<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Void, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Void, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Void, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Void, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Void, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Void, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Void, WorldId.Venus);
            BuildInterWorldGate(WorldId.Void, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Void, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Void, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Void, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Void, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Void, WorldId.Earth);
            BuildDockZone(WorldId.Void);
            StationDockEnvironment.EnsureVoid();
        }

        // 2026-12-06 (build #186 — Martian Prime): the whole
        // Mars space zone — star shell, planet, station, return
        // gate, the three Mars inter-world rings (59250, facing
        // west) and dock zone — built lazily by MarsWorld.
        // EnsureBuilt (same shape as EnsureVoid, called from the
        // same step position in the Mars step list).
        //
        // What Mars space CONTAINS: the Mars space station (the
        // Decimus mesh — build #258, Jesse: a different Terran
        // station from GoF2, NOT Binon; see BuildStation), the
        // the Mars rings of the Terran<->Mars pair (59250, 250,
        // 150, yaw 270°), the Vossk<->Mars pair (59250, 250,
        // 950, yaw 270°) and the Void<->Mars pair (59250, 250,
        // 1450, yaw 270°), the rust planet below, space traffic
        // + asteroids (Terran template — Mars space is alive
        // like Terran's, not empty like Void's), and the dock
        // zone / hangar environment on the pad.
        //
        // DELIBERATELY OMITTED (per spec / task): no moon (no
        // BuildMoon, no moon station/lander/rovers — Mars has
        // no moon), no space creatures (no SpaceCreatures —
        // the brief names no Mars wildlife, same reasoning as
        // Void build #151; land animals on Mars are a follow-up
        // if Jesse wants them). Corridor stars for the
        // 49000..67000 gap land in BuildCorridorStars (built
        // once at startup, world-independent) — see below.
        private static bool s_marsBuilt;

        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureMars called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMars();
            s_marsBuilt = true;
        }

        private void BuildMars()
        {
            BuildStarShell(WorldId.Mars);
            BuildNebulaShell(WorldId.Mars);
            BuildPlanet(WorldId.Mars);
            BuildStation(WorldId.Mars);
            BuildReturnGate(WorldId.Mars);
            BuildInterWorldGate(WorldId.Mars, WorldId.Terran);
            BuildInterWorldGate(WorldId.Mars, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Mars, WorldId.Void);
            // 2026-12-08 (build #257): Mars's three NEW rings —
            // the west-facing rings for the Mars<->Nivelian,
            // Mars<->Midorian and Mars<->Pirate links, same shape
            // as the third ring. The fully connected 42-pair gate
            // graph is complete once all three new worlds land
            // their own ends of these pairs (BuildNivelian /
            // BuildMidorian / BuildPirate).
            BuildInterWorldGate(WorldId.Mars, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Mars, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Mars, WorldId.Pirate);
            // 2026-12-08 (build #260): Mars's SEVENTH through
            // THIRTEENTH inter-world rings — the rings for the
            // Mars<->Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones links, same shape as the earlier
            // rings. They build with the Mars world like the
            // first rings, so a player who reaches Mars before
            // ever travelling finds all thirteen rings in place.
            BuildInterWorldGate(WorldId.Mars, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Mars, WorldId.Grey);
            BuildInterWorldGate(WorldId.Mars, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Mars, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Mars, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Mars, WorldId.Occular);
            BuildInterWorldGate(WorldId.Mars, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Mars, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Mars<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Mars, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Mars, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Mars, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Mars, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Mars, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Mars, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Mars, WorldId.Venus);
            BuildInterWorldGate(WorldId.Mars, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Mars, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Mars, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Mars, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Mars, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Mars, WorldId.Earth);
            BuildDockZone(WorldId.Mars);
            // 2026-12-12 (build #375 — Jesse): the Sol System
            // planets in Mars (Sol) space.
            BuildSolPlanets();
            SpaceTraffic.EnsureMars();
            SpaceAsteroids.EnsureMars();
            StationDockEnvironment.EnsureMars();
        }

        // 2026-12-08 (build #257): the three new worlds' space
        // zones — star shell, nebula shell, planet, station,
        // return gate, the six inter-world rings each, dock zone —
        // built lazily by NivelianWorld / MidorianWorld /
        // PirateWorld.EnsureBuilt (same shape as EnsureMars, called
        // from the same step position in each world's step list).
        //
        // What each new world's space CONTAINS: its space station
        // (Nehébru for Nivelian, Var Hastra for Midorian, the
        // pirate outpost for Pirate — see BuildStation), the return
        // gate, that world's six rings (one per other world), the
        // planet below in its own palette, space traffic +
        // asteroids (Terran template — the new worlds' space is
        // alive like Terran's, not empty like Void's), and the dock
        // zone / hangar environment on the pad.
        //
        // DELIBERATELY OMITTED (per spec / task): no moon (no
        // BuildMoon, no moon station/lander/rovers — no new world
        // has a moon), no space creatures (no SpaceCreatures — the
        // brief names no new-world wildlife, same reasoning as
        // Mars build #186). Corridor stars for the three new gaps
        // land in BuildCorridorStars (built once at startup,
        // world-independent) — see below.
        private static bool s_nivelianBuilt;

        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureNivelian called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildNivelian();
            s_nivelianBuilt = true;
        }

        private void BuildNivelian()
        {
            BuildStarShell(WorldId.Nivelian);
            BuildNebulaShell(WorldId.Nivelian);
            BuildPlanet(WorldId.Nivelian);
            BuildStation(WorldId.Nivelian);
            BuildReturnGate(WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Terran);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Void);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Mars);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Pirate);
            // 2026-12-08 (build #260): Nivelian's SEVENTH through
            // THIRTEENTH inter-world rings — the rings for the
            // Nivelian<->Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones links, same shape as the earlier
            // rings. They build with the Nivelian world like the
            // first rings, so a player who reaches Nivelian before
            // ever travelling finds all thirteen rings in place.
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Grey);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Occular);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Nivelian<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Venus);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Nivelian, WorldId.Earth);
            BuildDockZone(WorldId.Nivelian);
            SpaceTraffic.EnsureNivelian();
            SpaceAsteroids.EnsureNivelian();
            StationDockEnvironment.EnsureNivelian();
        }

        private static bool s_midorianBuilt;

        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureMidorian called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMidorian();
            s_midorianBuilt = true;
        }

        private void BuildMidorian()
        {
            BuildStarShell(WorldId.Midorian);
            BuildNebulaShell(WorldId.Midorian);
            BuildPlanet(WorldId.Midorian);
            BuildStation(WorldId.Midorian);
            BuildReturnGate(WorldId.Midorian);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Terran);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Void);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Mars);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Pirate);
            // 2026-12-08 (build #260): Midorian's SEVENTH through
            // THIRTEENTH inter-world rings — the rings for the
            // Midorian<->Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones links, same shape as the earlier
            // rings. They build with the Midorian world like the
            // first rings, so a player who reaches Midorian before
            // ever travelling finds all thirteen rings in place.
            BuildInterWorldGate(WorldId.Midorian, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Grey);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Occular);
            BuildInterWorldGate(WorldId.Midorian, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Midorian<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Midorian, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Midorian, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Midorian, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Venus);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Midorian, WorldId.Earth);
            BuildDockZone(WorldId.Midorian);
            SpaceTraffic.EnsureMidorian();
            SpaceAsteroids.EnsureMidorian();
            StationDockEnvironment.EnsureMidorian();
        }

        private static bool s_pirateBuilt;

        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsurePirate called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildPirate();
            s_pirateBuilt = true;
        }

        private void BuildPirate()
        {
            BuildStarShell(WorldId.Pirate);
            BuildNebulaShell(WorldId.Pirate);
            BuildPlanet(WorldId.Pirate);
            BuildStation(WorldId.Pirate);
            BuildReturnGate(WorldId.Pirate);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Terran);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Void);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Mars);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Midorian);
            // 2026-12-08 (build #260): Pirate's SEVENTH through
            // THIRTEENTH inter-world rings — the rings for the
            // Pirate<->Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones links, same shape as the earlier
            // rings. They build with the Pirate world like the
            // first rings, so a player who reaches Pirate before
            // ever travelling finds all thirteen rings in place.
            BuildInterWorldGate(WorldId.Pirate, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Grey);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Occular);
            BuildInterWorldGate(WorldId.Pirate, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Pirate<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Pirate, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Pirate, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Pirate, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Venus);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Pirate, WorldId.Earth);
            BuildDockZone(WorldId.Pirate);
            SpaceTraffic.EnsurePirate();
            SpaceAsteroids.EnsurePirate();
            StationDockEnvironment.EnsurePirate();
        }

        // 2026-12-08 (build #260): the Octopod world's space zone -
        // star shell, nebula shell, planet, Emisto station (GoF2
        // station 006 terran, build #265), return gate, the thirteen
        // inter-world rings (one per other world), dock zone, space
        // traffic + asteroids (Terran template). DELIBERATELY
        // OMITTED: no moon, no space creatures — same as #257.
        private static bool s_octopodBuilt;

        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureOctopod called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildOctopod();
            s_octopodBuilt = true;
        }

        private void BuildOctopod()
        {
            BuildStarShell(WorldId.Octopod);
            BuildNebulaShell(WorldId.Octopod);
            BuildPlanet(WorldId.Octopod);
            BuildStation(WorldId.Octopod);
            BuildReturnGate(WorldId.Octopod);
            BuildSystemGate(WorldId.Octopod); // build #403 system gate
            BuildInterWorldGate(WorldId.Octopod, WorldId.Terran);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Void);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Mars);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Grey);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Occular);
            BuildInterWorldGate(WorldId.Octopod, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Octopod<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Octopod, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Octopod, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Octopod, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Venus);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Octopod, WorldId.Earth);
            BuildDockZone(WorldId.Octopod);
            SpaceTraffic.EnsureOctopod();
            SpaceAsteroids.EnsureOctopod();
            StationDockEnvironment.EnsureOctopod();
        }

        // 2026-12-08 (build #260): the Grey world's space zone -
        // star shell, nebula shell, planet, Taygete station (GoF2
        // station 008 terran, build #265), return gate, the thirteen
        // inter-world rings (one per other world), dock zone, space
        // traffic + asteroids (Terran template). DELIBERATELY
        // OMITTED: no moon, no space creatures — same as #257.
        private static bool s_greyBuilt;

        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureGrey called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildGrey();
            s_greyBuilt = true;
        }

        private void BuildGrey()
        {
            BuildStarShell(WorldId.Grey);
            BuildNebulaShell(WorldId.Grey);
            BuildPlanet(WorldId.Grey);
            BuildStation(WorldId.Grey);
            BuildReturnGate(WorldId.Grey);
            BuildSystemGate(WorldId.Grey); // build #403 system gate
            BuildInterWorldGate(WorldId.Grey, WorldId.Terran);
            BuildInterWorldGate(WorldId.Grey, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Grey, WorldId.Void);
            BuildInterWorldGate(WorldId.Grey, WorldId.Mars);
            BuildInterWorldGate(WorldId.Grey, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Grey, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Grey, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Grey, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Grey, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Grey, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Grey, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Grey, WorldId.Occular);
            BuildInterWorldGate(WorldId.Grey, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Grey, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Grey<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Grey, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Grey, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Grey, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Grey, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Grey, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Grey, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Grey, WorldId.Venus);
            BuildInterWorldGate(WorldId.Grey, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Grey, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Grey, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Grey, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Grey, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Grey, WorldId.Earth);
            BuildDockZone(WorldId.Grey);
            SpaceTraffic.EnsureGrey();
            SpaceAsteroids.EnsureGrey();
            StationDockEnvironment.EnsureGrey();
        }

        // 2026-12-08 (build #260): the Bobolian world's space zone -
        // star shell, nebula shell, planet, station 037 terran
        // (GoF2, build #265), return gate, the thirteen
        // inter-world rings (one per other world), dock zone, space
        // traffic + asteroids (Terran template). DELIBERATELY
        // OMITTED: no moon, no space creatures — same as #257.
        private static bool s_bobolianBuilt;

        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureBobolian called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildBobolian();
            s_bobolianBuilt = true;
        }

        private void BuildBobolian()
        {
            BuildStarShell(WorldId.Bobolian);
            BuildNebulaShell(WorldId.Bobolian);
            BuildPlanet(WorldId.Bobolian);
            BuildStation(WorldId.Bobolian);
            BuildReturnGate(WorldId.Bobolian);
            BuildSystemGate(WorldId.Bobolian); // build #403 system gate
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Terran);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Void);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Mars);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Grey);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Occular);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Bobolian<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Venus);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Bobolian, WorldId.Earth);
            BuildDockZone(WorldId.Bobolian);
            SpaceTraffic.EnsureBobolian();
            SpaceAsteroids.EnsureBobolian();
            StationDockEnvironment.EnsureBobolian();
        }

        // 2026-12-08 (build #260): the Ceti world's space zone -
        // star shell, nebula shell, planet, NASA ISS station
        // (downloaded, public domain, build #265), return gate, the thirteen
        // inter-world rings (one per other world), dock zone, space
        // traffic + asteroids (Terran template). DELIBERATELY
        // OMITTED: no moon, no space creatures — same as #257.
        private static bool s_cetiBuilt;

        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureCeti called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildCeti();
            s_cetiBuilt = true;
        }

        private void BuildCeti()
        {
            BuildStarShell(WorldId.Ceti);
            BuildNebulaShell(WorldId.Ceti);
            BuildPlanet(WorldId.Ceti);
            BuildStation(WorldId.Ceti);
            BuildReturnGate(WorldId.Ceti);
            BuildSystemGate(WorldId.Ceti); // build #403 system gate
            BuildInterWorldGate(WorldId.Ceti, WorldId.Terran);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Void);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Mars);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Grey);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Occular);
            BuildInterWorldGate(WorldId.Ceti, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Ceti<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Ceti, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Ceti, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Ceti, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Venus);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Ceti, WorldId.Earth);
            BuildDockZone(WorldId.Ceti);
            SpaceTraffic.EnsureCeti();
            SpaceAsteroids.EnsureCeti();
            StationDockEnvironment.EnsureCeti();
        }

        // 2026-12-08 (build #260): the Leonid world's space zone -
        // star shell, nebula shell, planet, station 010 terran
        // (GoF2, build #265), return gate, the thirteen
        // inter-world rings (one per other world), dock zone, space
        // traffic + asteroids (Terran template). DELIBERATELY
        // OMITTED: no moon, no space creatures — same as #257.
        private static bool s_leonidBuilt;

        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureLeonid called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildLeonid();
            s_leonidBuilt = true;
        }

        private void BuildLeonid()
        {
            BuildStarShell(WorldId.Leonid);
            BuildNebulaShell(WorldId.Leonid);
            BuildPlanet(WorldId.Leonid);
            BuildStation(WorldId.Leonid);
            BuildReturnGate(WorldId.Leonid);
            BuildSystemGate(WorldId.Leonid); // build #403 system gate
            BuildInterWorldGate(WorldId.Leonid, WorldId.Terran);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Void);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Mars);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Grey);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Occular);
            BuildInterWorldGate(WorldId.Leonid, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Leonid<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Leonid, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Leonid, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Leonid, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Venus);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Leonid, WorldId.Earth);
            BuildDockZone(WorldId.Leonid);
            SpaceTraffic.EnsureLeonid();
            SpaceAsteroids.EnsureLeonid();
            StationDockEnvironment.EnsureLeonid();
        }

        // 2026-12-08 (build #260): the Occular world's space zone -
        // star shell, nebula shell, planet, station 035 terran
        // (GoF2, build #265), return gate, the thirteen
        // inter-world rings (one per other world), dock zone, space
        // traffic + asteroids (Terran template). DELIBERATELY
        // OMITTED: no moon, no space creatures — same as #257.
        private static bool s_occularBuilt;

        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureOccular called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildOccular();
            s_occularBuilt = true;
        }

        private void BuildOccular()
        {
            BuildStarShell(WorldId.Occular);
            BuildNebulaShell(WorldId.Occular);
            BuildPlanet(WorldId.Occular);
            BuildStation(WorldId.Occular);
            BuildReturnGate(WorldId.Occular);
            BuildSystemGate(WorldId.Occular); // build #403 system gate
            BuildInterWorldGate(WorldId.Occular, WorldId.Terran);
            BuildInterWorldGate(WorldId.Occular, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Occular, WorldId.Void);
            BuildInterWorldGate(WorldId.Occular, WorldId.Mars);
            BuildInterWorldGate(WorldId.Occular, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Occular, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Occular, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Occular, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Occular, WorldId.Grey);
            BuildInterWorldGate(WorldId.Occular, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Occular, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Occular, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Occular, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Occular, WorldId.Kaamo);
            // 2026-12-08 (build #266): the Occular<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.Occular, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Occular, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Occular, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Occular, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Occular, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Occular, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Occular, WorldId.Venus);
            BuildInterWorldGate(WorldId.Occular, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Occular, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Occular, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Occular, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Occular, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Occular, WorldId.Earth);
            BuildDockZone(WorldId.Occular);
            SpaceTraffic.EnsureOccular();
            SpaceAsteroids.EnsureOccular();
            StationDockEnvironment.EnsureOccular();
        }

        // 2026-12-08 (build #260): the OldOnes world's space zone -
        // star shell, nebula shell, planet, station 036 terran
        // (GoF2, build #265), return gate, the thirteen
        // inter-world rings (one per other world), dock zone, space
        // traffic + asteroids (Terran template). DELIBERATELY
        // OMITTED: no moon, no space creatures — same as #257.
        private static bool s_oldOnesBuilt;

        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureOldOnes called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildOldOnes();
            s_oldOnesBuilt = true;
        }

        private void BuildOldOnes()
        {
            BuildStarShell(WorldId.OldOnes);
            BuildNebulaShell(WorldId.OldOnes);
            BuildPlanet(WorldId.OldOnes);
            BuildStation(WorldId.OldOnes);
            BuildReturnGate(WorldId.OldOnes);
            BuildSystemGate(WorldId.OldOnes); // build #403 system gate
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Terran);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Vossk);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Void);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Mars);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Midorian);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Pirate);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Octopod);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Grey);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Ceti);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Leonid);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Occular);
            // 2026-12-08 (Kaamo ring fix): the OldOnes->Kaamo ring.
            // BuildOldOnes never got one in #264 (only Kaamo->OldOnes
            // existed), so Old Ones had 14 rings instead of 15.
            // Slot is pair-table driven (slot 13, X-1000, z 550),
            // so no existing ring moves.
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Kaamo);
            // 2026-12-08 (build #266): the OldOnes<->Water ring (slot 15).
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Mercury);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Venus);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Saturn);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Uranus);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Neptune);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Pluto);
            BuildInterWorldGate(WorldId.OldOnes, WorldId.Earth);
            BuildDockZone(WorldId.OldOnes);
            SpaceTraffic.EnsureOldOnes();
            SpaceAsteroids.EnsureOldOnes();
            StationDockEnvironment.EnsureOldOnes();
        }

        // 2026-12-08 (build #264): the Kaamo world's space zone —
        // star shell, nebula shell, planet, Kaamo Club station
        // (see BuildStation — the real GoF2 Kaamo Club mesh,
        // base + emissive only, no lights_add), return gate, the
        // nineteen inter-world rings (one per other world), dock
        // zone, space traffic + asteroids (Terran template).
        // DELIBERATELY OMITTED: no moon, no space creatures —
        // same as #257/#260.
        private static bool s_kaamoBuilt;

        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureKaamo called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildKaamo();
            s_kaamoBuilt = true;
        }

        private void BuildKaamo()
        {
            BuildStarShell(WorldId.Kaamo);
            BuildNebulaShell(WorldId.Kaamo);
            BuildPlanet(WorldId.Kaamo);
            BuildStation(WorldId.Kaamo);
            BuildReturnGate(WorldId.Kaamo);
            BuildSystemGate(WorldId.Kaamo); // Shima gate planet
            BuildDockZone(WorldId.Kaamo);
            SpaceTraffic.EnsureKaamo();
            SpaceAsteroids.EnsureKaamo();
            StationDockEnvironment.EnsureKaamo();
        }

        // 2026-12-08 (build #266): the Water World's space zone —
        // star shell, nebula shell, planet, Coppolite station
        // (see BuildStation — the real GoF2 station_009_terran
        // mesh, base + emissive + lights_add, staged by Worker E),
        // return gate, the nineteen inter-world rings (one per other
        // world — slot 15 at column D, z 1150, design §3), dock
        // zone, space traffic + asteroids (Terran template).
        // DELIBERATELY OMITTED: no moon, no space creatures —
        // same as #257/#260/#264.
        private static bool s_waterBuilt;

        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureWater called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildWater();
            s_waterBuilt = true;
        }

        private void BuildWater()
        {
            BuildStarShell(WorldId.Water);
            BuildNebulaShell(WorldId.Water);
            BuildPlanet(WorldId.Water);
            BuildStation(WorldId.Water);
            BuildReturnGate(WorldId.Water);
            BuildSystemGate(WorldId.Water); // build #403 system gate
            BuildInterWorldGate(WorldId.Water, WorldId.Terran);
            BuildInterWorldGate(WorldId.Water, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Water, WorldId.Void);
            BuildInterWorldGate(WorldId.Water, WorldId.Mars);
            BuildInterWorldGate(WorldId.Water, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Water, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Water, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Water, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Water, WorldId.Grey);
            BuildInterWorldGate(WorldId.Water, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Water, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Water, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Water, WorldId.Occular);
            BuildInterWorldGate(WorldId.Water, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Water, WorldId.Kaamo);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Water, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Water, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Water, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Water, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Water, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Water, WorldId.Venus);
            BuildInterWorldGate(WorldId.Water, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Water, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Water, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Water, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Water, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Water, WorldId.Earth);
            BuildDockZone(WorldId.Water);
            SpaceTraffic.EnsureWater();
            SpaceAsteroids.EnsureWater();
            StationDockEnvironment.EnsureWater();
        }

        // 2026-12-09 (build #307): the Vossk2 world's space zone —
        // star shell, nebula shell, planet, the Vossk station mesh
        // (see BuildStation — same theme as the source world, no new mesh),
        // return gate, the nineteen inter-world rings (one per other world —
        // slots 16-19 at column D, design §3), dock zone, space traffic +
        // asteroids (Terran template). DELIBERATELY OMITTED: no moon, no
        // space creatures — same as #257/#260/#264/#266.
        private static bool s_vossk2Built;

        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureVossk2 called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVossk2();
            s_vossk2Built = true;
        }

        private void BuildVossk2()
        {
            BuildStarShell(WorldId.Vossk2);
            BuildNebulaShell(WorldId.Vossk2);
            BuildPlanet(WorldId.Vossk2);
            BuildStation(WorldId.Vossk2);
            BuildReturnGate(WorldId.Vossk2);
            BuildSystemGate(WorldId.Vossk2); // build #403 system gate
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Terran);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Void);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Mars);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Grey);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Occular);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Water);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Venus);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Vossk2, WorldId.Earth);
            BuildDockZone(WorldId.Vossk2);
            SpaceTraffic.EnsureVossk2();
            SpaceAsteroids.EnsureVossk2();
            StationDockEnvironment.EnsureVossk2();
        }
        // 2026-12-09 (build #307): the Nivelian2 world's space zone —
        // star shell, nebula shell, planet, the Nivelian station mesh
        // (see BuildStation — same theme as the source world, no new mesh),
        // return gate, the nineteen inter-world rings (one per other world —
        // slots 16-19 at column D, design §3), dock zone, space traffic +
        // asteroids (Terran template). DELIBERATELY OMITTED: no moon, no
        // space creatures — same as #257/#260/#264/#266.
        private static bool s_nivelian2Built;

        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureNivelian2 called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildNivelian2();
            s_nivelian2Built = true;
        }

        private void BuildNivelian2()
        {
            BuildStarShell(WorldId.Nivelian2);
            BuildNebulaShell(WorldId.Nivelian2);
            BuildPlanet(WorldId.Nivelian2);
            BuildStation(WorldId.Nivelian2);
            BuildReturnGate(WorldId.Nivelian2);
            BuildSystemGate(WorldId.Nivelian2); // build #403 system gate
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Terran);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Void);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Mars);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Grey);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Occular);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Water);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Venus);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Nivelian2, WorldId.Earth);
            BuildDockZone(WorldId.Nivelian2);
            SpaceTraffic.EnsureNivelian2();
            SpaceAsteroids.EnsureNivelian2();
            StationDockEnvironment.EnsureNivelian2();
        }
        // 2026-12-09 (build #307): the Midorian2 world's space zone —
        // star shell, nebula shell, planet, the Midorian station mesh
        // (see BuildStation — same theme as the source world, no new mesh),
        // return gate, the nineteen inter-world rings (one per other world —
        // slots 16-19 at column D, design §3), dock zone, space traffic +
        // asteroids (Terran template). DELIBERATELY OMITTED: no moon, no
        // space creatures — same as #257/#260/#264/#266.
        private static bool s_midorian2Built;

        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureMidorian2 called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMidorian2();
            s_midorian2Built = true;
        }

        private void BuildMidorian2()
        {
            BuildStarShell(WorldId.Midorian2);
            BuildNebulaShell(WorldId.Midorian2);
            BuildPlanet(WorldId.Midorian2);
            BuildStation(WorldId.Midorian2);
            BuildReturnGate(WorldId.Midorian2);
            BuildSystemGate(WorldId.Midorian2); // build #403 system gate
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Terran);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Void);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Mars);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Grey);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Occular);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Water);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Venus);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Midorian2, WorldId.Earth);
            BuildDockZone(WorldId.Midorian2);
            SpaceTraffic.EnsureMidorian2();
            SpaceAsteroids.EnsureMidorian2();
            StationDockEnvironment.EnsureMidorian2();
        }
        // 2026-12-09 (build #307): the Pirate2 world's space zone —
        // star shell, nebula shell, planet, the Pirate station mesh
        // (see BuildStation — same theme as the source world, no new mesh),
        // return gate, the nineteen inter-world rings (one per other world —
        // slots 16-19 at column D, design §3), dock zone, space traffic +
        // asteroids (Terran template). DELIBERATELY OMITTED: no moon, no
        // space creatures — same as #257/#260/#264/#266.
        private static bool s_pirate2Built;

        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsurePirate2 called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildPirate2();
            s_pirate2Built = true;
        }

        private void BuildPirate2()
        {
            BuildStarShell(WorldId.Pirate2);
            BuildNebulaShell(WorldId.Pirate2);
            BuildPlanet(WorldId.Pirate2);
            BuildStation(WorldId.Pirate2);
            BuildReturnGate(WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Terran);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Void);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Mars);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Grey);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Occular);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Water);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Midorian2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Venus);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Pirate2, WorldId.Earth);
            BuildDockZone(WorldId.Pirate2);
            SpaceTraffic.EnsurePirate2();
            SpaceAsteroids.EnsurePirate2();
            StationDockEnvironment.EnsurePirate2();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury
        // world's space zone — star shell, nebula shell, planet
        // (themed palette), station (GreyStation mesh
        // reused, see BuildStation), return gate, the twenty-six
        // inter-world rings (one per other world), dock zone (town =
        // Caloris, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_mercuryBuilt;

        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureMercury called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildMercury();
            s_mercuryBuilt = true;
        }

        private void BuildMercury()
        {
            BuildStarShell(WorldId.Mercury);
            BuildNebulaShell(WorldId.Mercury);
            BuildPlanet(WorldId.Mercury);
            BuildStation(WorldId.Mercury);
            BuildReturnGate(WorldId.Mercury);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Terran);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Void);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Mars);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Grey);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Occular);
            BuildInterWorldGate(WorldId.Mercury, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Water);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Venus);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Mercury, WorldId.Earth);
            BuildDockZone(WorldId.Mercury);
            SpaceTraffic.EnsureMercury();
            SpaceAsteroids.EnsureMercury();
            StationDockEnvironment.EnsureMercury();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus
        // world's space zone — star shell, nebula shell, planet
        // (themed palette), station (MidorianStation mesh
        // reused, see BuildStation), return gate, the twenty-six
        // inter-world rings (one per other world), dock zone (town =
        // Aphrodite, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_venusBuilt;

        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureVenus called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildVenus();
            s_venusBuilt = true;
        }

        private void BuildVenus()
        {
            BuildStarShell(WorldId.Venus);
            BuildNebulaShell(WorldId.Venus);
            BuildPlanet(WorldId.Venus);
            BuildStation(WorldId.Venus);
            BuildReturnGate(WorldId.Venus);
            BuildInterWorldGate(WorldId.Venus, WorldId.Terran);
            BuildInterWorldGate(WorldId.Venus, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Venus, WorldId.Void);
            BuildInterWorldGate(WorldId.Venus, WorldId.Mars);
            BuildInterWorldGate(WorldId.Venus, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Venus, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Venus, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Venus, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Venus, WorldId.Grey);
            BuildInterWorldGate(WorldId.Venus, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Venus, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Venus, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Venus, WorldId.Occular);
            BuildInterWorldGate(WorldId.Venus, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Venus, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Venus, WorldId.Water);
            BuildInterWorldGate(WorldId.Venus, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Venus, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Venus, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Venus, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Venus, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Venus, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Venus, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Venus, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Venus, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Venus, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Venus, WorldId.Earth);
            BuildDockZone(WorldId.Venus);
            SpaceTraffic.EnsureVenus();
            SpaceAsteroids.EnsureVenus();
            StationDockEnvironment.EnsureVenus();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter
        // world's space zone — star shell, nebula shell, planet
        // (themed palette), station (BobolianStation mesh
        // reused, see BuildStation), return gate, the twenty-six
        // inter-world rings (one per other world), dock zone (town =
        // Io, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_jupiterBuilt;

        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureJupiter called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildJupiter();
            s_jupiterBuilt = true;
        }

        private void BuildJupiter()
        {
            BuildStarShell(WorldId.Jupiter);
            BuildNebulaShell(WorldId.Jupiter);
            BuildPlanet(WorldId.Jupiter);
            BuildStation(WorldId.Jupiter);
            BuildReturnGate(WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Terran);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Void);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Mars);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Grey);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Occular);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Water);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Venus);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Jupiter, WorldId.Earth);
            BuildDockZone(WorldId.Jupiter);
            SpaceTraffic.EnsureJupiter();
            SpaceAsteroids.EnsureJupiter();
            StationDockEnvironment.EnsureJupiter();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn
        // world's space zone — star shell, nebula shell, planet
        // (themed palette, with its ring), station (LeonidStation mesh
        // reused, see BuildStation), return gate, the twenty-six
        // inter-world rings (one per other world), dock zone (town =
        // Titan, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_saturnBuilt;

        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureSaturn called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildSaturn();
            s_saturnBuilt = true;
        }

        private void BuildSaturn()
        {
            BuildStarShell(WorldId.Saturn);
            BuildNebulaShell(WorldId.Saturn);
            BuildPlanet(WorldId.Saturn);
            BuildStation(WorldId.Saturn);
            BuildReturnGate(WorldId.Saturn);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Terran);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Void);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Mars);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Grey);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Occular);
            BuildInterWorldGate(WorldId.Saturn, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Water);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Venus);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Saturn, WorldId.Earth);
            BuildDockZone(WorldId.Saturn);
            SpaceTraffic.EnsureSaturn();
            SpaceAsteroids.EnsureSaturn();
            StationDockEnvironment.EnsureSaturn();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus
        // world's space zone — star shell, nebula shell, planet
        // (themed palette), station (NivelianStation mesh
        // reused, see BuildStation), return gate, the twenty-six
        // inter-world rings (one per other world), dock zone (town =
        // Titania, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_uranusBuilt;

        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureUranus called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildUranus();
            s_uranusBuilt = true;
        }

        private void BuildUranus()
        {
            BuildStarShell(WorldId.Uranus);
            BuildNebulaShell(WorldId.Uranus);
            BuildPlanet(WorldId.Uranus);
            BuildStation(WorldId.Uranus);
            BuildReturnGate(WorldId.Uranus);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Terran);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Void);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Mars);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Grey);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Occular);
            BuildInterWorldGate(WorldId.Uranus, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Water);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Venus);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Uranus, WorldId.Earth);
            BuildDockZone(WorldId.Uranus);
            SpaceTraffic.EnsureUranus();
            SpaceAsteroids.EnsureUranus();
            StationDockEnvironment.EnsureUranus();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune
        // world's space zone — star shell, nebula shell, planet
        // (themed palette), station (CetiStation mesh
        // reused, see BuildStation), return gate, the twenty-six
        // inter-world rings (one per other world), dock zone (town =
        // Triton, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_neptuneBuilt;

        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureNeptune called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildNeptune();
            s_neptuneBuilt = true;
        }

        private void BuildNeptune()
        {
            BuildStarShell(WorldId.Neptune);
            BuildNebulaShell(WorldId.Neptune);
            BuildPlanet(WorldId.Neptune);
            BuildStation(WorldId.Neptune);
            BuildReturnGate(WorldId.Neptune);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Terran);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Void);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Mars);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Grey);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Occular);
            BuildInterWorldGate(WorldId.Neptune, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Water);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Venus);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Neptune, WorldId.Earth);
            BuildDockZone(WorldId.Neptune);
            SpaceTraffic.EnsureNeptune();
            SpaceAsteroids.EnsureNeptune();
            StationDockEnvironment.EnsureNeptune();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto
        // world's space zone — star shell, nebula shell, planet
        // (themed palette), station (OccularStation mesh
        // reused, see BuildStation), return gate, the twenty-six
        // inter-world rings (one per other world), dock zone (town =
        // Charon, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_plutoBuilt;

        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsurePluto called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildPluto();
            s_plutoBuilt = true;
        }

        private void BuildPluto()
        {
            BuildStarShell(WorldId.Pluto);
            BuildNebulaShell(WorldId.Pluto);
            BuildPlanet(WorldId.Pluto);
            BuildStation(WorldId.Pluto);
            BuildReturnGate(WorldId.Pluto);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Terran);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Void);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Mars);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Grey);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Occular);
            BuildInterWorldGate(WorldId.Pluto, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Water);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Venus);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Pluto, WorldId.Earth);
            BuildDockZone(WorldId.Pluto);
            SpaceTraffic.EnsurePluto();
            SpaceAsteroids.EnsurePluto();
            StationDockEnvironment.EnsurePluto();
        }
        // 2026-12-13 (build #383 — Earth separate world): the Earth
        // world's space zone — star shell, nebula shell, planet
        // (Terran palette — Earth takes every Terran default:
        // nebula, planet texture, BinonStation mesh), return
        // gate, the twenty-seven
        // inter-world rings (one per other world), dock zone (town =
        // EarthDusthaven, the first ground town), space traffic + asteroids
        // (Terran template). DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Kaamo.
        private static bool s_earthBuilt;

        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureEarth called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildEarth();
            s_earthBuilt = true;
        }

        private void BuildEarth()
        {
            BuildStarShell(WorldId.Earth);
            BuildNebulaShell(WorldId.Earth);
            BuildPlanet(WorldId.Earth);
            BuildStation(WorldId.Earth);
            BuildReturnGate(WorldId.Earth);
            BuildSystemGate(WorldId.Earth); // build #403 system gate
            BuildInterWorldGate(WorldId.Earth, WorldId.Terran);
            BuildInterWorldGate(WorldId.Earth, WorldId.Vossk);
            BuildInterWorldGate(WorldId.Earth, WorldId.Void);
            BuildInterWorldGate(WorldId.Earth, WorldId.Mars);
            BuildInterWorldGate(WorldId.Earth, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Earth, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Earth, WorldId.Pirate);
            BuildInterWorldGate(WorldId.Earth, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Earth, WorldId.Grey);
            BuildInterWorldGate(WorldId.Earth, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Earth, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Earth, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Earth, WorldId.Occular);
            BuildInterWorldGate(WorldId.Earth, WorldId.OldOnes);
            BuildInterWorldGate(WorldId.Earth, WorldId.Kaamo);
            BuildInterWorldGate(WorldId.Earth, WorldId.Water);
            BuildInterWorldGate(WorldId.Earth, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Earth, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Earth, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Earth, WorldId.Pirate2);
            BuildInterWorldGate(WorldId.Earth, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Earth, WorldId.Venus);
            BuildInterWorldGate(WorldId.Earth, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Earth, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Earth, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Earth, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Earth, WorldId.Pluto);
            BuildDockZone(WorldId.Earth);
            SpaceTraffic.EnsureEarth();
            SpaceAsteroids.EnsureEarth();
            StationDockEnvironment.EnsureEarth();
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one
        // generic space build for all 24 Dune worlds, following
        // the Pluto/Earth pattern — star shell, nebula shell
        // (accent palette), planet (accent texture; neighbor
        // planets build inside BuildPlanet — 23 Dune neighbors
        // at ALT 300 once GalaxyTravel adds the Dune system),
        // station (reused non-Kaamo mesh, accent materials),
        // return gate, inter-world rings, dock zone (town =
        // slot-0 ground town), traffic + asteroids + dock
        // environment. DELIBERATELY OMITTED: no moon, no space
        // creatures — same as Pluto/Earth/Kaamo.
        private static readonly System.Collections.Generic.HashSet<WorldId> s_duneBuilt =
            new System.Collections.Generic.HashSet<WorldId>();

        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt.Contains(world))
            {
                return;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureDune called before Ensure — building the Terran environment first.");
                Ensure();
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            instance.BuildDune(world);
            s_duneBuilt.Add(world);
        }

        // v666 (Jesse: Valkyrie stuck loading): async twin of
        // EnsureDune — same parts in the same order as
        // BuildDune, one part per frame with a sub-label, so
        // the battlestation/planet/background first loads never
        // block one frame for the whole Space step. Keep the
        // part list in step with BuildDune below.
        public static System.Collections.IEnumerator EnsureDuneAsync(
            WorldId world, System.Action<string> progress)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt.Contains(world))
            {
                yield break;
            }
            if (instance == null)
            {
                Debug.LogWarning("[SpaceEnvironment] EnsureDuneAsync called before Ensure — building the Terran environment first.");
                Ensure();
            }
            string[] labels = new string[]
            {
                "Space — Stars", "Space — Nebula", "Space — Planet",
                "Space — Station", "Space — Gates", "Space — Dock",
                "Space — Traffic", "Space — Asteroids",
            };
            for (int part = 0; part < labels.Length; part++)
            {
                if (progress != null) progress(labels[part]);
                yield return null;
                switch (part)
                {
                    case 0: instance.BuildStarShell(world); break;
                    case 1: instance.BuildNebulaShell(world); break;
                    case 2: instance.BuildPlanet(world); break;
                    case 3:
                        if (world != WorldId.StrangerThings)
                        {
                            instance.BuildStation(world);
                        }
                        break;
                    case 4:
                        instance.BuildReturnGate(world);
                        if (JumpGateSystem.IsSystemGateWorld(world))
                        {
                            instance.BuildSystemGate(world);
                        }
                        break;
                    case 5:
                        if (world != WorldId.StrangerThings)
                        {
                            instance.BuildDockZone(world);
                        }
                        break;
                    case 6: SpaceTraffic.EnsureDune(world); break;
                    case 7:
                        SpaceAsteroids.EnsureDune(world);
                        if (world != WorldId.StrangerThings)
                        {
                            StationDockEnvironment.EnsureDune(world);
                        }
                        break;
                }
                yield return null;
            }
            s_duneBuilt.Add(world);
        }

        private void BuildDune(WorldId world)
        {
            BuildStarShell(world);
            BuildNebulaShell(world);
            BuildPlanet(world);
            // v600 (Jesse, 2026-12-28): no space station in
            // the Stranger System — planet, gates, traffic
            // and asteroids only; dock on the planet.
            if (world != WorldId.StrangerThings)
            {
                BuildStation(world);
            }
            BuildReturnGate(world);
            // Both directions for every pair involving this
            // Dune world: this world's 51 outbound rings, plus
            // every other world's ring back to it — so existing
            // worlds (whose hardcoded ring lists end at Earth)
            // gain their Dune rings lazily when the Dune world
            // first builds, even if that world's own space has
            // not built yet (the ring stands at its normal
            // coordinates; GroundVisibility's InterWorldGate
            // prefix covers it). BuildInterWorldGate dedups by
            // ordered pair, so a pair shared with an earlier
            // Dune build is never built twice.
            // Build #402 (GoF2 systems): a GoF2 planet gets
            // physical rings to the 52 pre-existing worlds plus
            // its same-system siblings (and those worlds gain
            // their ring back lazily, as Dune worlds did).
            // 185 rings per world will not fit the space box /
            // frame budget, so GoF2-to-GoF2 pairs in different
            // systems travel by Galaxy Map / Khador / DEST /
            // planet-lock instead — jumpgate reorganization is
            // Jesse's held discussion after this build. Dune
            // worlds keep their full 51-ring behaviour.
            // Build #403 (Jesse): ONE jumpgate per GoF2 system,
            // at the original gate planet; other GoF2 planets
            // get no inter-system ring (Galaxy Map / Khador /
            // DEST / planet-lock / fly to the gate planet).
            // Dune worlds keep their rings, except pair rings
            // into GoF2 planets, which no longer stand.
            // Build #403: exactly one system gate, at the gate
            // planet only (Arrakis / GoF2 gate planet); every
            // other generic planet gets no inter-system ring.
            if (JumpGateSystem.IsSystemGateWorld(world))
            {
                BuildSystemGate(world);
            }
            if (world != WorldId.StrangerThings)
            {
                BuildDockZone(world);
            }
            SpaceTraffic.EnsureDune(world);
            SpaceAsteroids.EnsureDune(world);
            if (world != WorldId.StrangerThings)
            {
                StationDockEnvironment.EnsureDune(world);
            }
        }
        private void Awake()
        {
            instance = this;
            BuildStarShell(WorldId.Terran);
            WorldData.OnOriginShifted += OnOriginShifted407;
            BuildNebulaShell(WorldId.Terran);
            // 2026-12-02 (galaxy map, build 19): sparse stars
            // along the corridor, so the 18,000 m between the two
            // space boxes is not a featureless black stretch (the
            // plan's §4c choice). World-independent — built once
            // at startup, like the Terran shell.
            BuildCorridorStars();
            BuildPlanet(WorldId.Terran);
            BuildMoon(WorldId.Terran);
            BuildStation(WorldId.Terran);
            BuildReturnGate(WorldId.Terran);
            BuildSystemGate(WorldId.Terran); // build #403 system gate
            BuildInterWorldGate(WorldId.Terran, WorldId.Vossk);
            // 2026-12-06 (build #172 — Terran<->Void pair):
            // Terran's SECOND inter-world ring — the east-facing
            // ring for the direct Terran<->Void link (-750, 250,
            // 950). It exists from startup like the first ring,
            // so a player who reaches Terran space before ever
            // travelling finds both rings in place.
            // 2026-12-07 (build #251): the ring moved by
            // Δ = (−9550, +550) with the space layer.
            BuildInterWorldGate(WorldId.Terran, WorldId.Void);
            // 2026-12-06 (build #186 — Martian Prime): Terran's
            // THIRD inter-world ring — the east-facing ring for
            // the Terran<->Mars link (-750, 250, 1450), same
            // shape as the second ring.
            // 2026-12-07 (build #251): the ring moved by
            // Δ = (−9550, +550) with the space layer (its z was
            // +900, not +1200 as an older comment said).
            BuildInterWorldGate(WorldId.Terran, WorldId.Mars);
            // 2026-12-08 (build #257): Terran's FOURTH, FIFTH and
            // SIXTH inter-world rings — the east-facing rings for
            // the Terran<->Nivelian, Terran<->Midorian and
            // Terran<->Pirate links, in the second X column
            // (SpaceCenterX+200, slots 3-5). They exist from startup
            // like the first three rings, so a player who reaches
            // Terran space before ever travelling finds all six
            // rings in place.
            BuildInterWorldGate(WorldId.Terran, WorldId.Nivelian);
            BuildInterWorldGate(WorldId.Terran, WorldId.Midorian);
            BuildInterWorldGate(WorldId.Terran, WorldId.Pirate);
            // 2026-12-08 (build #260): Terran's SEVENTH through
            // THIRTEENTH inter-world rings — the rings for the
            // Terran<->Octopod / Grey / Bobolian / Ceti / Leonid /
            // Occular / Old Ones links, same shape as the earlier
            // rings. They build with the Terran world like the
            // first rings, so a player who reaches Terran before
            // ever travelling finds all thirteen rings in place.
            BuildInterWorldGate(WorldId.Terran, WorldId.Octopod);
            BuildInterWorldGate(WorldId.Terran, WorldId.Grey);
            BuildInterWorldGate(WorldId.Terran, WorldId.Bobolian);
            BuildInterWorldGate(WorldId.Terran, WorldId.Ceti);
            BuildInterWorldGate(WorldId.Terran, WorldId.Leonid);
            BuildInterWorldGate(WorldId.Terran, WorldId.Occular);
            BuildInterWorldGate(WorldId.Terran, WorldId.OldOnes);
            // 2026-12-08 (build #264): Terran's FOURTEENTH
            // inter-world ring — the ring for the Terran<->Kaamo
            // link, same shape as the earlier rings.
            BuildInterWorldGate(WorldId.Terran, WorldId.Kaamo);
            // 2026-12-08 (build #266): Terran's FIFTEENTH
            // inter-world ring — the ring for the Terran<->Water
            // link, same shape as the earlier rings.
            BuildInterWorldGate(WorldId.Terran, WorldId.Water);
            // 2026-12-09 (build #307): the four copies' rings (slots 16-19).
            BuildInterWorldGate(WorldId.Terran, WorldId.Vossk2);
            BuildInterWorldGate(WorldId.Terran, WorldId.Nivelian2);
            BuildInterWorldGate(WorldId.Terran, WorldId.Midorian2);
            BuildInterWorldGate(WorldId.Terran, WorldId.Pirate2);
            // 2026-12-12 (build #377 — Sol planet worlds): rings to the seven Sol planets.
            BuildInterWorldGate(WorldId.Terran, WorldId.Mercury);
            BuildInterWorldGate(WorldId.Terran, WorldId.Venus);
            BuildInterWorldGate(WorldId.Terran, WorldId.Jupiter);
            BuildInterWorldGate(WorldId.Terran, WorldId.Saturn);
            BuildInterWorldGate(WorldId.Terran, WorldId.Uranus);
            BuildInterWorldGate(WorldId.Terran, WorldId.Neptune);
            BuildInterWorldGate(WorldId.Terran, WorldId.Pluto);
            BuildInterWorldGate(WorldId.Terran, WorldId.Earth);
            BuildDockZone(WorldId.Terran);
            gameObject.AddComponent<SpaceTraffic>();
            gameObject.AddComponent<SpaceAsteroids>();
            // 2026-12-02 (Jesse): GoF2-style asteroid drilling — the
            // manager owns the USE edge and the ore banking; the
            // rocks themselves carry class/ore/HP (Asteroid).
            gameObject.AddComponent<AsteroidMining>();
            gameObject.AddComponent<SpaceCreatures>();
            gameObject.AddComponent<StationDockEnvironment>();
            // 2026-12-08 (build #281): the player starts on the ground, so the space side
            // (moon, belt, station, gates) must start hidden. Before this fix they were
            // visible from the first frame of a fresh session, floating above the land.
            GroundVisibility.Reapply();
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            for (int i = 0; i < neighborBodies.Count; i++)
            {
                neighborBodies[i].Center.x += deltaX;
            }
            for (int i = 0; i < nebulaStations.Count; i++)
            {
                Vector3 s = nebulaStations[i];
                s.x += deltaX;
                nebulaStations[i] = s;
            }
            planetApproachWaypoint.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
            if (instance == this)
            {
                instance = null;
            }
        }

        // --- stars ---

        private void BuildStarShell(WorldId world)
        {
            GameObject shell = new GameObject("StarShell" + WorldSuffix(world));
            shell.transform.SetParent(transform, false);
            shell.transform.position = JumpGateSystem.StationPositionFor(world);
            starShells.Add(shell.transform);
            starWorlds.Add(world);
            // Build #404 flicker: never active-by-default on
            // the ground — UpdateBackdropShells shows it in
            // space; a late-built shell must not paint facets
            // over the planet sky for a frame (or until the
            // next funnel, if the owner was dead).
            shell.SetActive(JumpGateSystem.IsInSpace
                && GameManager.CurrentWorld == world);
            System.Random rng = new System.Random(4242);
            // 3 tiers: bright (150, size 16–22 m), medium (250, 10–15 m),
            // dim (300, 6–9 m). Each tier is one combined mesh with one
            // emissive material (glow:false — full-bright always).
            BuildStarTier(shell.transform, rng, 150, 16f, 22f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "StarsBright");
            BuildStarTier(shell.transform, rng, 250, 10f, 15f,
                WorldMaterials.GetEmissive(new Color(1.5f, 1.6f, 1.8f), false), "StarsMedium");
            BuildStarTier(shell.transform, rng, 300, 6f, 9f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "StarsDim");
        }

        private void BuildStarTier(Transform parent, System.Random rng, int count, float minSize, float maxSize, Material mat, string name)
        {
            Vector3[] verts = new Vector3[count * 4];
            Vector3[] norms = new Vector3[count * 4];
            int[] tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                // Random direction on the sphere (uniform).
                Vector3 dir;
                do
                {
                    dir = new Vector3(
                        (float)rng.NextDouble() * 2f - 1f,
                        (float)rng.NextDouble() * 2f - 1f,
                        (float)rng.NextDouble() * 2f - 1f);
                } while (dir.sqrMagnitude > 1f || dir.sqrMagnitude < 0.01f);
                dir.Normalize();
                Vector3 centre = dir * StarShellRadius;
                // Quad facing the shell centre (visible from inside).
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                if (right.sqrMagnitude < 0.01f)
                {
                    right = Vector3.right;
                }
                right.Normalize();
                Vector3 up = Vector3.Cross(dir, right).normalized;
                // Build #391 follow-up: quad size scales with the
                // shell radius (3500 -> 2300 m) so stars keep the
                // same angular size they had at the old radius.
                float half = ((float)rng.NextDouble() * (maxSize - minSize) + minSize) * 0.5f
                    * (StarShellRadius / 3500f);
                int v = i * 4;
                verts[v] = centre - right * half - up * half;
                verts[v + 1] = centre + right * half - up * half;
                verts[v + 2] = centre + right * half + up * half;
                verts[v + 3] = centre - right * half + up * half;
                for (int k = 0; k < 4; k++)
                {
                    norms[v + k] = -dir;
                }
                int t = i * 6;
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = BackdropStarMaterial(mat);
        }

        // Build #391 follow-up: stars are backdrop, not geometry.
        // The shared emissive material is opaque-queue with depth
        // write, so a star quad could paint over a hull farther
        // than the shell (the City Destroyer sits ~11.9 km behind
        // its chase camera, well past the 2300 m shell). Clone it
        // into the Background queue just after the nebula shell
        // (1000), ZWrite 0 / ZTest Always: every real object —
        // ship, station, planet disc, NPC — paints over the stars
        // wherever it is. Cached per source material; the shared
        // originals are never mutated.
        private Material BackdropStarMaterial(Material source)
        {
            if (source == null)
            {
                return null;
            }
            Material clone;
            if (backdropStarMats.TryGetValue(source, out clone))
            {
                return clone;
            }
            clone = new Material(source);
            clone.SetInt("_ZWrite", 0);
            clone.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            clone.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Background + 10;
            backdropStarMats.Add(source, clone);
            return clone;
        }

        // --- nebula shell (2026-12-06, build #198 — Jesse): each
        // world's space wears the BACKGROUND of its jumpgate image.
        // The four 4K gate images were measured (sky regions only —
        // the ring masked out, and the desert foreground masked out
        // for Terran / Vossk / Void; the Mars image is all space).
        // For every world the sky's luminance percentiles land on
        // the same five colours — 10th / 50th / 70th / 90th / 98th:
        //   Terran floor (0,7,18)   base (5,24,44)   mid (10,33,61)   bright (19,51,90)   hot (33,78,126)
        //   Vossk  floor (6,13,16)  base (16,33,34)  mid (23,45,44)   bright (36,68,62)   hot (59,103,86)
        //   Void   floor (8,7,18)   base (26,18,40)  mid (41,27,54)   bright (73,44,84)   hot (128,76,124)
        //   Mars   floor (27,9,6)   base (74,26,18)  mid (100,38,26)  bright (149,61,40)  hot (195,92,65)
        // (e.g. Terran luminance: p10 6, p50 21, p70 30, p90 47,
        // p98 71 — the floor/base/mid/bright/hot luminances are
        // 7 / 21 / 30 / 47 / 73.) So one ramp shape serves all four
        // worlds and only the palette changes: the noise field's
        // own percentiles (p10 0.306, p50 0.483, p70 0.562, p90
        // 0.675, p98 0.772, measured on the 512x256 grid) are the
        // gradient stops. The nebula character follows from the
        // palettes: Terran a blue wash with sparse clouds, Vossk a
        // green wash with broad clouds, Void a pink nebula over
        // dark purple space, Mars a rust-orange haze that fills
        // most of the sky (its floor alone is brighter than
        // Terran's mid).
        private struct NebulaPalette
        {
            public Color floorCol;
            public Color baseCol;
            public Color mid;
            public Color bright;
            public Color hot;
        }

        private static NebulaPalette NebulaPaletteFor(WorldId world)
        {
            NebulaPalette p = new NebulaPalette();
            if (world == WorldId.Vossk || world == WorldId.Vossk2)
            {
                p.floorCol = new Color(0.02f, 0.05f, 0.06f);
                p.baseCol = new Color(0.06f, 0.13f, 0.13f);
                p.mid = new Color(0.09f, 0.18f, 0.17f);
                p.bright = new Color(0.14f, 0.27f, 0.24f);
                p.hot = new Color(0.23f, 0.40f, 0.34f);
            }
            else if (world == WorldId.Void)
            {
                p.floorCol = new Color(0.03f, 0.03f, 0.07f);
                p.baseCol = new Color(0.10f, 0.07f, 0.16f);
                p.mid = new Color(0.16f, 0.11f, 0.21f);
                p.bright = new Color(0.29f, 0.17f, 0.33f);
                p.hot = new Color(0.50f, 0.30f, 0.49f);
            }
            else if (world == WorldId.Mars)
            {
                p.floorCol = new Color(0.11f, 0.04f, 0.02f);
                p.baseCol = new Color(0.29f, 0.10f, 0.07f);
                p.mid = new Color(0.39f, 0.15f, 0.10f);
                p.bright = new Color(0.58f, 0.24f, 0.16f);
                p.hot = new Color(0.76f, 0.36f, 0.25f);
            }
            // 2026-12-08 (build #257): the three new worlds —
            // measured from the v1 4k jumpgate images (sky regions
            // only, the ring annulus masked out, same p10 / p50 /
            // p70 / p90 / p98 luminance-percentile recipe as the
            // four older worlds): Nivelian deep blue, Midorian gold,
            // Pirate dark red. The 0-255 measured values: Nivelian
            // floor (1,6,18) base (6,25,49) mid (12,36,68) bright
            // (21,75,157) hot (91,160,234); Midorian floor (18,10,2)
            // base (52,36,4) mid (85,59,4) bright (172,130,17) hot
            // (249,218,85); Pirate floor (8,0,0) base (34,4,3) mid
            // (54,8,8) bright (129,22,21) hot (237,83,68).
            else if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
            {
                p.floorCol = new Color(0.00f, 0.02f, 0.07f);
                p.baseCol = new Color(0.02f, 0.10f, 0.19f);
                p.mid = new Color(0.05f, 0.14f, 0.27f);
                p.bright = new Color(0.08f, 0.29f, 0.62f);
                p.hot = new Color(0.36f, 0.63f, 0.92f);
            }
            else if (world == WorldId.Midorian || world == WorldId.Midorian2)
            {
                p.floorCol = new Color(0.07f, 0.04f, 0.01f);
                p.baseCol = new Color(0.20f, 0.14f, 0.02f);
                p.mid = new Color(0.33f, 0.23f, 0.02f);
                p.bright = new Color(0.67f, 0.51f, 0.07f);
                p.hot = new Color(0.98f, 0.85f, 0.33f);
            }
            else if (world == WorldId.Pirate || world == WorldId.Pirate2)
            {
                p.floorCol = new Color(0.03f, 0.00f, 0.00f);
                p.baseCol = new Color(0.13f, 0.02f, 0.01f);
                p.mid = new Color(0.21f, 0.03f, 0.03f);
                p.bright = new Color(0.51f, 0.09f, 0.08f);
                p.hot = new Color(0.93f, 0.33f, 0.27f);
            }
            // 2026-12-08 (build #260): the seven new worlds' nebula
            // palettes — five-stop ramps around each world's
            // canonical colour (design #260 §7): Octopod teal
            // #17B6C4, Grey neutral #808080, Bobolian violet
            // #7048E8, Ceti orange #FF8C1A, Leonid gold #E6B800,
            // Occular lime #8FD400, Old Ones magenta #D633FF.
            else if (world == WorldId.Octopod)
            {
                p.floorCol = new Color(0.00f, 0.05f, 0.06f);
                p.baseCol = new Color(0.02f, 0.16f, 0.18f);
                p.mid = new Color(0.04f, 0.28f, 0.32f);
                p.bright = new Color(0.08f, 0.55f, 0.60f);
                p.hot = new Color(0.30f, 0.85f, 0.90f);
            }
            else if (world == WorldId.Grey)
            {
                p.floorCol = new Color(0.03f, 0.03f, 0.03f);
                p.baseCol = new Color(0.10f, 0.10f, 0.10f);
                p.mid = new Color(0.20f, 0.20f, 0.20f);
                p.bright = new Color(0.45f, 0.45f, 0.45f);
                p.hot = new Color(0.85f, 0.85f, 0.85f);
            }
            else if (world == WorldId.Bobolian)
            {
                p.floorCol = new Color(0.03f, 0.01f, 0.07f);
                p.baseCol = new Color(0.10f, 0.06f, 0.25f);
                p.mid = new Color(0.18f, 0.11f, 0.45f);
                p.bright = new Color(0.38f, 0.24f, 0.85f);
                p.hot = new Color(0.65f, 0.45f, 1.00f);
            }
            else if (world == WorldId.Ceti)
            {
                p.floorCol = new Color(0.06f, 0.02f, 0.00f);
                p.baseCol = new Color(0.22f, 0.10f, 0.01f);
                p.mid = new Color(0.40f, 0.18f, 0.02f);
                p.bright = new Color(0.75f, 0.38f, 0.05f);
                p.hot = new Color(1.00f, 0.65f, 0.25f);
            }
            else if (world == WorldId.Leonid)
            {
                p.floorCol = new Color(0.05f, 0.04f, 0.00f);
                p.baseCol = new Color(0.20f, 0.15f, 0.01f);
                p.mid = new Color(0.38f, 0.28f, 0.02f);
                p.bright = new Color(0.70f, 0.53f, 0.05f);
                p.hot = new Color(1.00f, 0.85f, 0.25f);
            }
            else if (world == WorldId.Occular)
            {
                p.floorCol = new Color(0.02f, 0.05f, 0.00f);
                p.baseCol = new Color(0.08f, 0.18f, 0.01f);
                p.mid = new Color(0.15f, 0.35f, 0.02f);
                p.bright = new Color(0.32f, 0.65f, 0.05f);
                p.hot = new Color(0.60f, 0.95f, 0.20f);
            }
            else if (world == WorldId.OldOnes)
            {
                p.floorCol = new Color(0.05f, 0.01f, 0.06f);
                p.baseCol = new Color(0.18f, 0.04f, 0.25f);
                p.mid = new Color(0.35f, 0.08f, 0.48f);
                p.bright = new Color(0.65f, 0.18f, 0.90f);
                p.hot = new Color(0.90f, 0.40f, 1.00f);
            }
            // 2026-12-08 (build #264): Kaamo nebula — dark red
            // (design #264 §7: the dark-red sky/space, #7A0C14).
            else if (world == WorldId.Kaamo)
            {
                p.floorCol = new Color(0.06f, 0.01f, 0.01f);
                p.baseCol = new Color(0.20f, 0.03f, 0.04f);
                p.mid = new Color(0.38f, 0.06f, 0.08f);
                p.bright = new Color(0.70f, 0.12f, 0.15f);
                p.hot = new Color(1.00f, 0.30f, 0.35f);
            }
            // 2026-12-08 (build #266): Water nebula — deep water
            // blue (design #266 §7: the water-blue sky/space,
            // #0E3042, image mean value 0.26 — dark, saturated).
            else if (world == WorldId.Water)
            {
                p.floorCol = new Color(0.00f, 0.03f, 0.06f);
                p.baseCol = new Color(0.02f, 0.10f, 0.18f);
                p.mid = new Color(0.05f, 0.19f, 0.30f);
                p.bright = new Color(0.08f, 0.35f, 0.55f);
                p.hot = new Color(0.15f, 0.60f, 0.90f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Mercury nebula.
            else if (world == WorldId.Mercury)
            {
                p.floorCol = new Color(0.06f, 0.06f, 0.05f);
                p.baseCol = new Color(0.17f, 0.15f, 0.13f);
                p.mid = new Color(0.30f, 0.26f, 0.23f);
                p.bright = new Color(0.48f, 0.43f, 0.37f);
                p.hot = new Color(0.71f, 0.63f, 0.55f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Venus nebula.
            else if (world == WorldId.Venus)
            {
                p.floorCol = new Color(0.09f, 0.08f, 0.05f);
                p.baseCol = new Color(0.26f, 0.22f, 0.14f);
                p.mid = new Color(0.44f, 0.37f, 0.24f);
                p.bright = new Color(0.72f, 0.61f, 0.39f);
                p.hot = new Color(1.00f, 0.90f, 0.57f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Jupiter nebula.
            else if (world == WorldId.Jupiter)
            {
                p.floorCol = new Color(0.09f, 0.06f, 0.03f);
                p.baseCol = new Color(0.24f, 0.15f, 0.08f);
                p.mid = new Color(0.41f, 0.26f, 0.14f);
                p.bright = new Color(0.66f, 0.43f, 0.23f);
                p.hot = new Color(0.98f, 0.63f, 0.34f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Saturn nebula.
            else if (world == WorldId.Saturn)
            {
                p.floorCol = new Color(0.09f, 0.08f, 0.06f);
                p.baseCol = new Color(0.25f, 0.22f, 0.15f);
                p.mid = new Color(0.42f, 0.37f, 0.26f);
                p.bright = new Color(0.69f, 0.61f, 0.43f);
                p.hot = new Color(1.00f, 0.90f, 0.63f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Uranus nebula.
            else if (world == WorldId.Uranus)
            {
                p.floorCol = new Color(0.05f, 0.09f, 0.09f);
                p.baseCol = new Color(0.13f, 0.24f, 0.25f);
                p.mid = new Color(0.22f, 0.41f, 0.42f);
                p.bright = new Color(0.35f, 0.66f, 0.69f);
                p.hot = new Color(0.52f, 0.98f, 1.00f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Neptune nebula.
            else if (world == WorldId.Neptune)
            {
                p.floorCol = new Color(0.02f, 0.03f, 0.09f);
                p.baseCol = new Color(0.06f, 0.10f, 0.25f);
                p.mid = new Color(0.10f, 0.17f, 0.43f);
                p.bright = new Color(0.16f, 0.27f, 0.70f);
                p.hot = new Color(0.23f, 0.40f, 1.00f);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): Pluto nebula.
            else if (world == WorldId.Pluto)
            {
                p.floorCol = new Color(0.08f, 0.08f, 0.09f);
                p.baseCol = new Color(0.21f, 0.22f, 0.24f);
                p.mid = new Color(0.36f, 0.38f, 0.41f);
                p.bright = new Color(0.58f, 0.62f, 0.66f);
                p.hot = new Color(0.86f, 0.92f, 0.98f);
            }
            // Build #403 / v395 (Jesse: "make the Ginoya
            // system look like the Supernova system in Galaxy
            // on Fire 2" — clarified: space background only,
            // backdrop/nebula colours, not planets/stations).
            // Ginoya IS the Supernova system: its star goes
            // supernova in the GoF2 Supernova add-on and the
            // system space is thick fiery orange/red nebula
            // (gamma-irradiated; Naneroh/Valpatro/Luur
            // stations destroyed). Same five-stop ramp shape,
            // far brighter/hotter than the Mido accent ramp
            // it replaces: dark ember floor, orange base/mid,
            // bright flame, near-white-hot knots. All five
            // Ginoya planets share it (one system background);
            // planet/station/accent colours are untouched.
            else if (Gof2Data.IsGinoyaWorld(world))
            {
                // Build #417 (Jesse, Ginoya video): realistic
                // dark space, not bright orange — the #416
                // values were sRGB-bright numbers used as
                // linear colour and displayed as flat mustard.
                // Near-black ember floor, dark red-brown base,
                // flame only in the brightest knots. (Fallback
                // palette; the 4K Ginoya wrap is the backdrop.)
                // v672 (Jesse 2027-01-01): Supernova space
                // backdrop was dark; his reference is
                // reddish orange filling the sky around
                // the supernova. Bright ember floor up
                // to flame knots (linear values).
                p.floorCol = new Color(0.22f, 0.045f, 0.008f);
                p.baseCol = new Color(0.38f, 0.085f, 0.015f);
                p.mid = new Color(0.55f, 0.14f, 0.03f);
                p.bright = new Color(0.78f, 0.26f, 0.06f);
                p.hot = new Color(1.00f, 0.48f, 0.14f);
            }
            // Stranger System space: dark-red space backdrop (Jesse
            // 2026-12-28) — near-black red floor, dark red
            // base/mid, brighter red knots only. Linear
            // values, like the Ginoya ramp above, so the
            // displayed sky is deep red, never bright
            // orange or flat solid.
            // v670 (Jesse GoF2 reference screenshots
            // 2027-01-01): Valkyrie space is bright orange
            // nebula in every direction, like GoF2 HD.
            // Linear values so the displayed sky is the
            // reference orange, never flat mustard.
            else if (world == WorldId.Valkyrie)
            {
                // v672 (Jesse: Valkyrie space still not
                // orange on phone): floor lifted so even
                // the darkest tenth of sky is plainly
                // orange, never near-black.
                p.floorCol = new Color(0.42f, 0.13f, 0.025f);
                p.baseCol = new Color(0.60f, 0.20f, 0.04f);
                p.mid = new Color(0.72f, 0.27f, 0.06f);
                p.bright = new Color(0.90f, 0.40f, 0.10f);
                p.hot = new Color(1.00f, 0.58f, 0.20f);
            }
            else if (world == WorldId.StrangerThings)
            {
                p.floorCol = new Color(0.012f, 0.001f, 0.002f);
                p.baseCol = new Color(0.045f, 0.004f, 0.006f);
                p.mid = new Color(0.110f, 0.010f, 0.014f);
                p.bright = new Color(0.240f, 0.025f, 0.030f);
                p.hot = new Color(0.550f, 0.080f, 0.070f);
            }
            // 2026-12-15 (build #390 / v382 — Dune system):
            // accent-derived ramp, same five-stop shape as the
            // measured palettes above (floor dark, hot lifted
            // toward white). Alpha forced to 1 — a raw Color
            // multiply would scale it too.
            else if (WorldData.IsGenericPlanetWorld(world))
            {
                Color accent = DuneData.AccentFor(world);
                p.floorCol = new Color(accent.r * 0.08f, accent.g * 0.08f, accent.b * 0.08f);
                p.baseCol = new Color(accent.r * 0.22f, accent.g * 0.22f, accent.b * 0.22f);
                p.mid = new Color(accent.r * 0.42f, accent.g * 0.42f, accent.b * 0.42f);
                p.bright = new Color(accent.r * 0.75f, accent.g * 0.75f, accent.b * 0.75f);
                p.hot = Color.Lerp(accent, Color.white, 0.35f);
                p.hot.a = 1f;
            }
            else
            {
                p.floorCol = new Color(0.00f, 0.03f, 0.07f);
                p.baseCol = new Color(0.02f, 0.09f, 0.17f);
                p.mid = new Color(0.04f, 0.13f, 0.24f);
                p.bright = new Color(0.07f, 0.20f, 0.35f);
                p.hot = new Color(0.13f, 0.31f, 0.49f);
            }
            return p;
        }

        private Texture2D BuildNebulaTexture(WorldId world)
        {
            // 512 x 256 — nebula clouds are soft gradients, so half
            // the Void planet's resolution is plenty (and the build
            // cost stays near the planet's: 131k pixels, 4 noise
            // evals each, once per world, lazily).
            const int w = 512;
            const int h = 256;
            NebulaPalette p = NebulaPaletteFor(world);
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color[] pixels = new Color[w * h];
            // The noise is wrapped on a circle in u (cos/sin), so
            // the texture tiles seamlessly around the sphere — no
            // vertical seam where u = 0 meets u = 1.
            float[] cosT = new float[w];
            float[] sinT = new float[w];
            for (int x = 0; x < w; x++)
            {
                float theta = (float)x / w * Mathf.PI * 2f;
                cosT[x] = Mathf.Cos(theta);
                sinT[x] = Mathf.Sin(theta);
            }
            // Five-stop gradient on the noise field: the stops sit
            // at the noise field's own percentiles (p10 0.306, p50
            // 0.483, p70 0.562, p90 0.675, p98 0.772), so the
            // texture's brightness percentiles land on the image's
            // measured colours by construction — the darkest tenth
            // of the sky is the floor, the median pixel the base,
            // the brightest tenth the bright/hot knots (see the
            // palette comment above; checked by verify_build198).
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = south pole, 1 = north pole
                for (int x = 0; x < w; x++)
                {
                    float n = 0.62f * Noise2(cosT[x] * 2f + 11f, sinT[x] * 2f + v * 5f)
                            + 0.38f * Noise2(cosT[x] * 5f + 3f, sinT[x] * 5f + v * 11f);
                    Color c = Color.Lerp(p.floorCol, p.baseCol, Mathf.SmoothStep(0.306f, 0.483f, n));
                    c = Color.Lerp(c, p.mid, Mathf.SmoothStep(0.483f, 0.562f, n));
                    c = Color.Lerp(c, p.bright, Mathf.SmoothStep(0.562f, 0.675f, n));
                    c = Color.Lerp(c, p.hot, Mathf.SmoothStep(0.675f, 0.772f, n));
                    // Build #404 (Jesse v395 space video: space
                    // turning black as he moved/turned): the
                    // ramp floor was near-black (Earth floor
                    // (0,0.03,0.07)), so pitching/turning into a
                    // floor region read as the backdrop switching
                    // off. Lift every pixel to at least 85% of
                    // the palette base — dark side stays dark
                    // blue/coloured, never black; bright knots
                    // unchanged.
                    c.r = Mathf.Max(c.r, p.baseCol.r * 0.85f);
                    c.g = Mathf.Max(c.g, p.baseCol.g * 0.85f);
                    c.b = Mathf.Max(c.b, p.baseCol.b * 0.85f);
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>Build #417 (Jesse): the relevant 4K wrap
        /// background theme for a space area — every area gets
        /// an image, never a solid colour. Ginoya/Void/Void
        /// Boss/Kaamo/Dune/Deep/Neox/GoF1/Alliances/Sol/Mars
        /// by world or appended range, GoF2 areas by their
        /// system faction, home worlds by faction, else
        /// Generic.</summary>
        // v673 (Jesse 2027-01-01): GoF2's own space backdrops.
        // In GoF2 each system's skybox is skybox_<sunTex>.aei
        // (main game 000-010; Valkyrie/Supernova DLC 011-018,
        // not staged). The index table below is each system's
        // sunTex from the original systems data, so every GoF2
        // faction system gets its exact original backdrop
        // (Kaamo/Shima = 001 exact, Jesse's call). Void and
        // Void Boss use the purple Void skybox_010 (Jesse's
        // GoF2 screenshot). Systems whose DLC skybox is not
        // staged and all other (non-GoF2) worlds get a random
        // one of 000-009, fixed per world so it never changes
        // between visits. -1 = keep the existing special theme
        // (Valkyrie orange, Ginoya supernova, Stranger, Dune,
        // Deep, Sol/Mars, Black Hole).
        private static int Gof2SkyboxIndexFor(WorldId world)
        {
            int id = (int)world;
            if (world == WorldId.Void || world == WorldId.VoidBoss
                || world == WorldId.AlliancesVoidCluster
                || world == WorldId.OldOnes)
                return 10;
            if (world == WorldId.Kaamo) return 1; // Shima exact
            if (world == WorldId.Valkyrie
                || world == WorldId.StrangerThings
                || world == WorldId.BlackHole
                || world == WorldId.Water
                || world == WorldId.Octopod
                || world == WorldId.Ceti
                || world == WorldId.Mars
                || (id >= 28 && id <= 51)
                || (id >= 462 && id <= 465)
                || Gof2Data.IsGinoyaWorld(world))
                return -1;
            switch (world)
            {
                case WorldId.Terran:
                case WorldId.Earth: return 3;
                case WorldId.Vossk:
                case WorldId.Vossk2: return 9;
                case WorldId.Nivelian:
                case WorldId.Nivelian2: return 3;
                case WorldId.Midorian:
                case WorldId.Midorian2:
                case WorldId.Leonid: return 8;
                case WorldId.Pirate:
                case WorldId.Pirate2: return 1;
                case WorldId.Mercury:
                case WorldId.Venus:
                case WorldId.Jupiter:
                case WorldId.Saturn:
                case WorldId.Uranus:
                case WorldId.Neptune:
                case WorldId.Pluto: return -1;
            }
            if (id >= 52 && id <= 185)
            {
                for (int i = 0; i < Gof2Data.Systems.Length; i++)
                {
                    for (int j = 0;
                         j < Gof2Data.Systems[i].Members.Length; j++)
                    {
                        if (Gof2Data.Systems[i].Members[j] != world)
                            continue;
                        int idx = Gof2SystemSkyboxIndex(
                            Gof2Data.Systems[i].Name);
                        if (idx >= 0) return idx;
                    }
                }
            }
            // Random other: deterministic per world.
            uint h = (uint)(id * 2654435761u);
            h ^= h >> 13;
            return (int)(h % 10u);
        }

        private static int Gof2SystemSkyboxIndex(string systemName)
        {
            switch (systemName)
            {
                case "Aquila System": return 7;
                case "Augmenta System": return 6;
                case "Buntta System": return 1;
                case "Magnetar System": return 5;
                case "Pan System": return 2;
                case "Pescal Inartu System": return 1;
                case "Prospero System": return 3;
                case "Union System": return 3;
                case "Vulpes System": return 4;
                case "Wolf-Reiser System": return 0;
                case "K'ontrr System": return 1;
                case "Me'enkk System": return 9;
                case "Ni'mrrod System": return 9;
                case "Oom'bak System": return 0;
                case "S'kolptorr System": return 9;
                case "V'ikka System": return 5;
                case "Y'mirr System": return 6;
                case "Behén System": return 9;
                case "Nesla System": return 8;
                case "Suteo System": return 4;
                case "Weymire System": return 7;
                case "Eanya System": return 8;
                case "Mido System": return 9;
                case "Alda System": return 7;
                case "Shima System": return 1;
                // Beidan 12, Wah'norr 18, Paréah 16, Talidor 17,
                // Loma 14, Her Jaza 11, Skavac/Skor Terpa 13,
                // Ginoya 15: DLC skyboxes not staged, so these
                // fall through to the random-other pick (Ginoya
                // and Valkyrie keep their special themes above).
                default: return -1;
            }
        }

        private static string SpaceBackgroundThemeFor(WorldId world)
        {
            int id = (int)world;
            if (world == WorldId.Valkyrie) return "Valkyrie";
            if (world == WorldId.StrangerThings) return "Stranger";
            if (Gof2Data.IsGinoyaWorld(world)) return "Ginoya";
            if (world == WorldId.BlackHole) return "VoidBoss";
            int skybox = Gof2SkyboxIndexFor(world);
            if (skybox >= 0)
                return "Gof2Skybox" + skybox.ToString("000");
            if (id >= 28 && id <= 51) return "Dune";
            if (world == WorldId.Water || (id >= 462 && id <= 465))
                return "Deep";
            if (id >= 454 && id <= 461) return "Alliances";
            if (id >= 211 && id <= 453) return "Gof1";
            if (id >= 186 && id <= 210) return "Neox";
            if (id >= 52 && id <= 185)
            {
                string faction = Gof2Data.FactionFor(world);
                if (faction.Contains("pirate")) return "Pirate";
                if (faction.StartsWith("Vossk")) return "Vossk";
                if (faction.StartsWith("Nivelian")) return "Nivelian";
                if (faction.StartsWith("Mido")) return "Midorian";
                if (faction.StartsWith("Terran")) return "Terran";
                return "Generic";
            }
            switch (world)
            {
                case WorldId.Terran:
                case WorldId.Earth: return "Terran";
                case WorldId.Vossk:
                case WorldId.Vossk2:
                case WorldId.Occular: return "Vossk";
                case WorldId.Nivelian:
                case WorldId.Nivelian2: return "Nivelian";
                case WorldId.Midorian:
                case WorldId.Midorian2:
                case WorldId.Leonid: return "Midorian";
                case WorldId.Pirate:
                case WorldId.Pirate2: return "Pirate";
                case WorldId.Mars: return "Mars";
                case WorldId.Mercury:
                case WorldId.Venus:
                case WorldId.Jupiter:
                case WorldId.Saturn:
                case WorldId.Uranus:
                case WorldId.Neptune:
                case WorldId.Pluto: return "Sol";
                case WorldId.Octopod: return "Deep";
                case WorldId.Grey: return "Grey";
                case WorldId.Bobolian: return "Alliances";
                case WorldId.Ceti: return "Dune";
                case WorldId.OldOnes: return "VoidBoss";
                default: return "Generic";
            }
        }

        /// <summary>Build #417: the theme's 3840x1920 wrap
        /// texture (seamless in u), cached; the procedural
        /// nebula is only a missing-asset fallback.</summary>
        private Texture2D SpaceBackgroundFor(WorldId world)
        {
            string theme = SpaceBackgroundThemeFor(world);
            Texture2D tex;
            if (spaceBackgroundCache.TryGetValue(theme, out tex))
            {
                return tex;
            }
            if (world == WorldId.Valkyrie
                || Gof2Data.IsGinoyaWorld(world))
            {
                // v670: procedural bright-orange nebula
                // (palette above) instead of the Generic
                // wrap, so Valkyrie space reads orange in
                // every direction like Jesse's GoF2 shots.
                tex = BuildNebulaTexture(world);
                spaceBackgroundCache[theme] = tex;
                return tex;
            }
            if (world == WorldId.StrangerThings)
            {
                // Stranger System space: procedural dark-red nebula
                // (palette above) instead of a generic wrap
                // image, so the whole space area reads dark
                // red in every direction.
                tex = BuildNebulaTexture(world);
                spaceBackgroundCache[theme] = tex;
                return tex;
            }
            tex = Resources.Load<Texture2D>(
                "SpaceBackgrounds/" + theme);
            if (tex == null)
            {
                Debug.LogWarning("[SpaceEnvironment] 4K space "
                    + "background missing for " + theme
                    + "; procedural nebula fallback.");
                tex = BuildNebulaTexture(world);
            }
            spaceBackgroundCache[theme] = tex;
            return tex;
        }

        private void BuildNebulaShell(WorldId world)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                Debug.LogWarning("[SpaceEnvironment] No URP shader found; nebula shell skipped for " + world + ".");
                return;
            }
            Vector3 station = JumpGateSystem.StationPositionFor(world);
            GameObject shell = new GameObject("NebulaShell" + WorldSuffix(world));
            shell.transform.SetParent(transform, false);
            shell.transform.position = station;
            Mesh mesh = BuildSphereMesh(NebulaShellRadius, 48, 24);
            mesh.name = "NebulaShell";
            MeshFilter mf = shell.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = shell.AddComponent<MeshRenderer>();
            // Unlit — the nebula is its own light, like the stars
            // (the space ambient is near-black, so a Lit material
            // would render the texture almost black). Build #427
            // (Jesse v415 video: space choppy, land fine): Cull
            // Front, not Cull Off — the sphere winding faces
            // outward (planets from the same mesh render from
            // outside with default Cull Back), so from inside only
            // the back faces are the visible sky. Cull Off drew
            // BOTH hemispheres full-screen every frame (4K texture,
            // ZTest Always): twice the backdrop fill for the same
            // image.
            // Rendered FIRST (Background queue) with no depth
            // write, like a skybox: the planet, station, gates,
            // stars and NPCs — all drawn later — paint over it
            // wherever they are, so the shell can follow the
            // camera without ever hiding a nearer object. It is
            // NOT registered with WorldMaterials' glow list, so
            // the day/night cycle never scales it (space has no
            // day/night cycle — it is frozen while in space).
            Material mat = new Material(shader);
            // v675: backdrop textures (GoF2 skyboxes /
            // procedural nebula) are mostly near-black, so
            // at 1.0 they read as a solid dark colour;
            // lift the unlit tint so the nebula shows.
            mat.SetColor("_BaseColor",
                new Color(2.2f, 2.2f, 2.2f));
            // Build #417 (Jesse): relevant 4K wrap image for
            // this space area, rotated by a per-world offset
            // so same-theme areas do not look identical.
            mat.SetTexture("_BaseMap", SpaceBackgroundFor(world));
            float bgOffset = ((int)world * 0.6180339887f) % 1f;
            mat.SetTextureOffset("_BaseMap",
                new Vector2(bgOffset, 0f));
            // v675 (Jesse: backdrops solid colours): Cull
            // Off, not Front -- the interior shell was not
            // drawing and space fell back to the solid
            // camera clear colour. Double-sided guarantees
            // the nebula/skybox texture paints the sky.
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetInt("_ZWrite", 0);
            // Build #391 follow-up: ZTest Always — the shell is
            // the sky, drawn first in the Background queue; nothing
            // may depth-reject pieces of it into a disc, and with
            // ZWrite 0 everything else still paints over it.
            mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Background;
            mr.sharedMaterial = mat;
            nebulaShells.Add(shell.transform);
            nebulaStations.Add(station);
            nebulaWorlds.Add(world);
            // Build #404 flicker: see BuildStarShell — the
            // Background-queue/ZTest-Always nebula facets are
            // the blue shards over Var Destro's sky when this
            // shell stands active on the ground.
            shell.SetActive(JumpGateSystem.IsInSpace
                && GameManager.CurrentWorld == world);
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 19): sparse stars along
        /// the corridor between the two space boxes (x -550..17450,
        /// y -100..700, z -1500..1500), so the 18,000 m of deep
        /// space is not a featureless black stretch. Two tiers —
        /// bright (80, 14–24 m) and dim (160, 8–14 m), seed 777,
        /// the same quad recipe as BuildStarTier (one combined
        /// mesh per tier, one emissive material, glow:false —
        /// full-bright always). Every star sits at least 350 m
        /// off the flight lane (y 250, z SpaceCenterZ + 280), and
        /// its quad faces the lane, so the stars read from the
        /// corridor without ever sitting in the flight path. The
        /// GameObject's world position is zero, so the mesh
        /// vertices are world coordinates whatever the parent's
        /// offset is. Invisible from the ground: the nearest
        /// corridor star is 9,000 m out, beyond the 1000 m ground
        /// far plane.
        /// 2026-12-05 (build #151 — Void homeworld): the second
        /// gap too (x 19450..37450, the Vossk↔Void corridor) —
        /// the same two tiers at the same density, one mesh per
        /// tier per gap. The flight lane is the same line (y 250,
        /// z SpaceCenterZ + 280) in both gaps (StartGalaxyTrip),
        /// so the 350 m exclusion and the lane-facing quads are
        /// unchanged.
        /// 2026-12-07 (build #251): the three gaps moved with the
        /// space boxes (Δ = −9550, +550): Terran↔Vossk −550..17450,
        /// Vossk↔Void 19450..37450, Void↔Mars 39450..57450, and
        /// the lane is at SpaceCenterZ + 280 = 830. The gaps are
        /// the space BETWEEN the boxes (box edge to box edge), so
        /// the ranges are the box edges, not the centres.
        /// </summary>
        private void BuildCorridorStars()
        {
            GameObject parent = new GameObject("CorridorStars");
            parent.transform.SetParent(transform, false);
            parent.transform.position = Vector3.zero;
            System.Random rng = new System.Random(777);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBright", -550f, 17450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDim", -550f, 17450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightVoid", 19450f, 37450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimVoid", 19450f, 37450f);
            // 2026-12-06 (build #186 — Martian Prime): the third
            // gap — Void<->Mars (39450..57450), same recipe, so
            // the 18,000 m between the Void and Mars space boxes
            // is not a featureless black stretch either.
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightMars", 39450f, 57450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimMars", 39450f, 57450f);
            // 2026-12-08 (build #257): three more gaps — Mars<->Nivelian (59450..77450), Nivelian<->Midorian (79450..97450), Midorian<->Pirate (99450..117450), same recipe, so the 18,000 m between each adjacent pair of new-world space boxes is not a featureless black stretch either.
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightNivelian", 59450f, 77450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimNivelian", 59450f, 77450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightMidorian", 79450f, 97450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimMidorian", 79450f, 97450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightPirate", 99450f, 117450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimPirate", 99450f, 117450f);
            // 2026-12-08 (build #260): seven more gaps — Pirate<->Octopod (119450..137450), Octopod<->Grey (139450..157450), Grey<->Bobolian (159450..177450), Bobolian<->Ceti (179450..197450), Ceti<->Leonid (199450..217450), Leonid<->Occular (219450..237450), Occular<->Old Ones (239450..257450), same recipe, so the 18,000 m between each adjacent pair of new-world space boxes is not a featureless black stretch either.
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightOctopod", 119450f, 137450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimOctopod", 119450f, 137450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightGrey", 139450f, 157450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimGrey", 139450f, 157450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightBobolian", 159450f, 177450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimBobolian", 159450f, 177450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightCeti", 179450f, 197450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimCeti", 179450f, 197450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightLeonid", 199450f, 217450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimLeonid", 199450f, 217450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightOccular", 219450f, 237450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimOccular", 219450f, 237450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightOldOnes", 239450f, 257450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimOldOnes", 239450f, 257450f);
            // 2026-12-08 (build #264): one more gap — Old Ones<->Kaamo (259450..277450), same recipe, so the
            // 18,000 m between the Old Ones and Kaamo space boxes is not a featureless black stretch either.
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightKaamo", 259450f, 277450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimKaamo", 259450f, 277450f);
            // 2026-12-08 (build #266): one more gap — Kaamo<->Water (279450..297450), same recipe, so the
            // 18,000 m between the Kaamo and Water space boxes is not a featureless black stretch either.
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightWater", 279450f, 297450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimWater", 279450f, 297450f);
            // 2026-12-09 (build #307): four more gaps — Water<->Vossk2 (299450..317450), Vossk2<->Nivelian2 (319450..337450), Nivelian2<->Midorian2 (339450..357450), Midorian2<->Pirate2 (359450..377450), same recipe (corridor consts in GalaxyTravel §3.2).
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightVossk2", 299450f, 317450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimVossk2", 299450f, 317450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightNivelian2", 319450f, 337450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimNivelian2", 319450f, 337450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightMidorian2", 339450f, 357450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimMidorian2", 339450f, 357450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightPirate2", 359450f, 377450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimPirate2", 359450f, 377450f);
            // 2026-12-12 (build #377 — Sol planet worlds): seven more gaps —
            // Pirate2<->Mercury through Neptune<->Pluto, same recipe.
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightMercury", 379450f, 397450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimMercury", 379450f, 397450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightVenus", 399450f, 417450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimVenus", 399450f, 417450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightJupiter", 419450f, 437450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimJupiter", 419450f, 437450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightSaturn", 439450f, 457450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimSaturn", 439450f, 457450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightUranus", 459450f, 477450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimUranus", 459450f, 477450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightNeptune", 479450f, 497450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimNeptune", 479450f, 497450f);
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightPluto", 499450f, 517450f);
            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimPluto", 499450f, 517450f);
            // 2026-12-13 (build #383 — Earth separate world):
            // Pluto<->Earth corridor stars, same recipe.
            BuildCorridorStarTier(parent.transform, rng, 80, 14f, 24f,
                WorldMaterials.GetEmissive(new Color(2.5f, 2.5f, 2.5f), false), "CorridorStarsBrightEarth", 519450f, 537450f);

            BuildCorridorStarTier(parent.transform, rng, 160, 8f, 14f,
                WorldMaterials.GetEmissive(new Color(0.7f, 0.75f, 0.9f), false), "CorridorStarsDimEarth", 519450f, 537450f);
        }

        private void BuildCorridorStarTier(Transform parent, System.Random rng, int count, float minSize, float maxSize, Material mat, string name, float minX, float maxX)
        {
            Vector3[] verts = new Vector3[count * 4];
            Vector3[] norms = new Vector3[count * 4];
            int[] tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                // Uniform in the corridor box, resampled until at
                // least 350 m off the flight lane (the lane is the
                // line y 250, z SpaceCenterZ + 280 — the distance is
                // the 2D distance in the y-z plane).
                // 2026-12-07 (build #251): the lane z was hardcoded
                // 280 — after the move it is SpaceCenterZ + 280 =
                // 830, or the stars would be excluded from the OLD
                // lane and could sit in the new flight path.
                Vector3 centre;
                do
                {
                    centre = new Vector3(
                        minX + (float)rng.NextDouble() * (maxX - minX),
                        -100f + (float)rng.NextDouble() * 800f,
                        -1500f + (float)rng.NextDouble() * 3000f);
                } while (Mathf.Sqrt(
                    (centre.y - 250f) * (centre.y - 250f)
                    + (centre.z - (JumpGateSystem.SpaceCenterZ + 280f)) * (centre.z - (JumpGateSystem.SpaceCenterZ + 280f))) < 350f);
                // Quad facing the flight lane (visible from it).
                Vector3 normal = (new Vector3(centre.x, 250f, JumpGateSystem.SpaceCenterZ + 280f) - centre).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, normal);
                if (right.sqrMagnitude < 0.01f)
                {
                    right = Vector3.right;
                }
                right.Normalize();
                Vector3 up = Vector3.Cross(normal, right).normalized;
                float half = ((float)rng.NextDouble() * (maxSize - minSize) + minSize) * 0.5f;
                int v = i * 4;
                verts[v] = centre - right * half - up * half;
                verts[v + 1] = centre + right * half - up * half;
                verts[v + 2] = centre + right * half + up * half;
                verts[v + 3] = centre - right * half + up * half;
                for (int k = 0; k < 4; k++)
                {
                    norms[v + k] = normal;
                }
                int t = i * 6;
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        // --- planet ---

        // 2026-12-12 (build #375 — Jesse: Sol System
        // planets): Mercury, Venus, Jupiter, Saturn, Uranus,
        // Neptune and Pluto as coloured spheres in Mars (Sol)
        // space (GalaxyTravel.SolPlanets holds the centres /
        // radii / colours; Earth and Mars are the Terran /
        // Mars worlds themselves). No colliders — a planet is
        // a destination you arrive beside (arrival point
        // south of the sphere), not a landing surface, and a
        // collider could only wedge a ship against it.
        // Saturn gets its ring (flattened transparent disc).
        // 2026-12-12 (build #377 — Sol planet worlds): the seven are
        // homeworlds now (SolPlanets IsHomeWorld=true, World=<own>), so
        // the IsHomeWorld skip below means NO spheres are built for
        // them in Mars space any more — each planet's own BuildPlanet
        // (Saturn's ring included) is its space presence. Verified:
        // the skip is the only gate and it covers all seven.
        private void BuildSolPlanets()
        {
            for (int i = 0; i < GalaxyTravel.SolPlanets.Length; i++)
            {
                GalaxyTravel.SolPlanetInfo planet = GalaxyTravel.SolPlanets[i];
                if (planet.IsHomeWorld)
                {
                    continue;
                }
                GameObject sphere = new GameObject("SolPlanet_" + planet.Name);
                sphere.transform.position = GalaxyTravel.SolPlanetCenter(i);
                MeshFilter mf = sphere.AddComponent<MeshFilter>();
                mf.sharedMesh = BuildSphereMesh(planet.Radius, 48, 24);
                MeshRenderer mr = sphere.AddComponent<MeshRenderer>();
                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", planet.AccentColor);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 0.4f);
                mr.sharedMaterial = mat;
                if (planet.Name == "Saturn")
                {
                    GameObject ring = new GameObject("SolPlanet_SaturnRing");
                    ring.transform.position = GalaxyTravel.SolPlanetCenter(i);
                    ring.transform.localScale = new Vector3(1f, 0.06f, 1f);
                    MeshFilter rmf = ring.AddComponent<MeshFilter>();
                    rmf.sharedMesh = BuildSphereMesh(planet.Radius * 1.7f, 64, 8);
                    MeshRenderer rmr = ring.AddComponent<MeshRenderer>();
                    rmr.sharedMaterial = JumpGateSystem.MakeTransparentUnlit(
                        new Color(0.88f, 0.78f, 0.55f, 0.55f));
                }
            }
        }

        private void BuildPlanet(WorldId world)
        {
            Vector3 centre = PlanetCenterFor(world);

            // Surface: UV sphere, 48 x 24 segments, procedural
            // texture (ocean blue, green/brown continents, white
            // polar ice + cloud swirls baked into the albedo).
            GameObject planet = new GameObject("Planet" + WorldSuffix(world));
            planet.transform.position = centre;
            MeshFilter mf = planet.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildSphereMesh(PlanetRadius, 48, 24);
            MeshRenderer mr = planet.AddComponent<MeshRenderer>();
            // 2026-12-06 (build #199): the Void planet renders with a
            // URP Unlit material — the disc on screen IS the texture,
            // so the night side can no longer swallow it. The #178 Lit
            // + emission map measured bright (texture mean lum 0.40,
            // emission 0.25, max 1.0) but Jesse's v198 screenshot still
            // read as a dark disc (centre lum 0.065, ~0 bright feature
            // pixels): the unlit albedo renders ~0 on the night side
            // and the emission did not carry it. Unlit has no lighting
            // term at all, so no emission map is needed — the texture
            // carries the veins / circuits / rings / dots by itself.
            // Terran / Vossk / Mars keep the Lit material, exactly as
            // before (their day/night shading is the intended look).
            Material planetMat = new Material(Shader.Find(world == WorldId.Void
                ? "Universal Render Pipeline/Unlit"
                : "Universal Render Pipeline/Lit"));
            planetMat.SetTexture("_BaseMap", BuildPlanetTexture(world));
            if (world != WorldId.Void)
            {
                planetMat.SetFloat("_Metallic", 0f);
                planetMat.SetFloat("_Smoothness", 0.4f);
            }
            mr.sharedMaterial = planetMat;
            // Build #404 flicker: planet sphere space-only,
            // built inactive on the ground (funnel restores).
            planet.SetActive(JumpGateSystem.IsInSpace);

            // Atmosphere: slightly larger sphere, faint pink haze
            // in the Void world (build #173 — was cyan, rotated
            // violet by ThemeColor; now an explicit pink), faint
            // cyan in Terran, green in Vossk. Double-sided, no
            // depth write (the planet shows through; the shell
            // just tints the limb).
            GameObject atmo = new GameObject("PlanetAtmosphere" + WorldSuffix(world));
            atmo.SetActive(JumpGateSystem.IsInSpace);
            atmo.transform.position = centre;
            MeshFilter amf = atmo.AddComponent<MeshFilter>();
            amf.sharedMesh = BuildSphereMesh(AtmosphereRadius, 48, 24);
            MeshRenderer amr = atmo.AddComponent<MeshRenderer>();
            amr.sharedMaterial = JumpGateSystem.MakeTransparentUnlit(world == WorldId.Void
                ? new Color(1.00f, 0.40f, 0.80f, 0.08f)
                : WorldData.IsGenericPlanetWorld(world)
                    ? DuneAtmosphereColor(world)
                    : WorldTheme.ThemeColor(new Color(0.4f, 0.7f, 1.0f, 0.08f), world));

            // 2026-12-12 (build #377 — Sol planet worlds): Saturn's ring
            // on its homeworld planet — the same flattened transparent
            // disc the old Sol sphere wore (pale gold, radius x1.7),
            // scaled to PlanetRadius.
            if (world == WorldId.Saturn)
            {
                GameObject ring = new GameObject("PlanetSaturnRing");
                ring.transform.position = centre;
                ring.transform.localScale = new Vector3(1f, 0.06f, 1f);
                MeshFilter rmf = ring.AddComponent<MeshFilter>();
                rmf.sharedMesh = BuildSphereMesh(PlanetRadius * 1.7f, 64, 8);
                MeshRenderer rmr = ring.AddComponent<MeshRenderer>();
                rmr.sharedMaterial = JumpGateSystem.MakeTransparentUnlit(
                    new Color(0.88f, 0.78f, 0.55f, 0.55f));
            }

            // Build #379 / v371 piece 1 (Jesse): this system's
            // other planets in the sky. BuildPlanet runs exactly
            // once per world build (Terran in Awake, the rest in
            // their Ensure<World>), so hooking here covers every
            // multi-planet world with no per-world call sites;
            // single-planet worlds build nothing.
            BuildNeighborPlanets(world);
        }

        /// <summary>
        /// Build #379 / v371 piece 1 (Jesse 2026-12-12):
        /// neighboring planets visible from this world's space
        /// area, GoF2-style. One distant body per neighbor
        /// (GalaxyTravel.NeighborPlanetsFor — Sol's eight other
        /// planets from Earth, Astere's four other worlds from
        /// Eden Prime, so Terran's sky carries all twelve; the
        /// one other planet in Shima), evenly spread in azimuth
        /// around the station in system/member order (Sol reads
        /// Mercury..Pluto around the sky), all centres at ALT 300
        /// (build #385, Jesse) on one level plane.
        /// Each body wears its own world's planet texture (the
        /// same procedural disc BuildPlanet paints for it at
        /// home, cached per world) on an Unlit material — the
        /// Void-planet lesson (build #199): a Lit distant disc
        /// can render near-black on its night side, and a
        /// neighbor the player cannot see cannot be locked.
        /// A faint atmosphere shell in the world's accent colour
        /// and a billboarded name label (the StuntGate TextMesh
        /// pattern) ride with it; Saturn keeps its ring.
        /// The whole sky for a host lives under one root that
        /// UpdateNeighborPlanets shows only while the player is
        /// in that host's space — so the bodies never hang over
        /// the ground world (GroundVisibility does not know
        /// these names, and the ground far plane is not relied
        /// on) and never show in another world's sky.
        /// </summary>
        // Build #391 / v383 (Jesse): register the planet beneath
        // as a lockable body in this sky — crosshair aim down at
        // it, the LOCK cycle, and the USE prompt all read
        // neighborBodies, so the home planet joins that list
        // (no label/disc of its own: BuildPlanet's sphere IS the
        // disc). Called for every world, neighbours or not.
        private void EnsureHomePlanetBody(WorldId host)
        {
            // Build #417 (Jesse): the Void Boss system has NO
            // planet — never invent a home-planet body for it
            // (a descent to it loaded generated terrain under
            // the system, ALT 2 m over land that must not
            // exist).
            if (host == WorldId.VoidBoss || host == WorldId.BlackHole) return;
            for (int i = 0; i < neighborBodies.Count; i++)
            {
                if (neighborBodies[i].IsHomePlanet
                    && neighborBodies[i].Host == host)
                {
                    return;
                }
            }
            neighborBodies.Add(new NeighborBody
            {
                Host = host,
                World = host,
                Name = GalaxyTravel.DisplayName(host),
                SystemName = "planet below",
                Center = PlanetCenterFor(host),
                Radius = PlanetRadius,
                Label = null,
                BodyTransform = null,
                AtmoTransform = null,
                RingTransform = null,
                IsHomePlanet = true,
            });
        }

        private NeighborBody HomePlanetBody(WorldId host)
        {
            EnsureHomePlanetBody(host);
            for (int i = 0; i < neighborBodies.Count; i++)
            {
                if (neighborBodies[i].IsHomePlanet
                    && neighborBodies[i].Host == host)
                {
                    return neighborBodies[i];
                }
            }
            return null;
        }

        /// <summary>Build #391 / v383: true while a straight-down
        /// descent to the planet beneath is flying/loading.</summary>
        public static bool HomeDescentActive
        {
            get
            {
                return instance != null
                    && instance.planetApproachPhase != PlanetApproachPhase.None
                    && instance.planetApproachBody != null
                    && instance.planetApproachBody.IsHomePlanet;
            }
        }

        /// <summary>
        /// Build #391 / v383 (Jesse): start the straight-down
        /// descent to the planet beneath from DEST / Khador (the
        /// lock + USE path calls TravelToNeighbor directly).
        /// <paramref name="onArrived"/> runs once the sky has
        /// loaded so the picker route can continue to its ground
        /// destination; null = the descent IS the trip. False
        /// when not flying in space or an approach already runs.
        /// </summary>
        public static bool BeginHomeDescent(System.Action onArrived,
            string destinationName)
        {
            if (instance == null || !JumpGateSystem.IsInSpace)
            {
                return false;
            }
            if (instance.planetApproachPhase != PlanetApproachPhase.None)
            {
                return false;
            }
            WorldId current = GameManager.CurrentWorld;
            // Build #417 (Jesse): no planet below the Void
            // Boss system — descent never starts there.
            if (current == WorldId.VoidBoss || current == WorldId.BlackHole) return false;
            NeighborBody home = instance.HomePlanetBody(current);
            if (home == null)
            {
                return false;
            }
            instance.SetNeighborLock(home, true);
            bool started = instance.TravelToNeighbor(home, current,
                onArrived, destinationName);
            if (!started)
            {
                instance.ClearNeighborLock();
            }
            return started;
        }

        /// <summary>Build #428 (Jesse): centre of a neighboring
        /// planet's disc in host's space (DEST row distance), or
        /// false if host has no such neighbor / bodies unbuilt.
        /// Builds the neighbor set on demand like BeginHomeDescent
        /// ensures the home body.</summary>
        public static bool TryNeighborCenter(WorldId host,
            WorldId neighbor, out Vector3 center)
        {
            center = Vector3.zero;
            if (instance == null || host == WorldId.VoidBoss || host == WorldId.BlackHole)
            {
                return false;
            }
            instance.BuildNeighborPlanets(host);
            for (int i = 0; i < instance.neighborBodies.Count; i++)
            {
                NeighborBody body = instance.neighborBodies[i];
                if (!body.IsHomePlanet && body.Host == host
                    && body.World == neighbor)
                {
                    center = body.Center;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Build #428 (Jesse): fly to a neighboring
        /// planet from the DEST picker — same planet-approach
        /// flight as lock + USE (TravelToNeighbor), no gate,
        /// no portal, no Energy Cells. False when not in space,
        /// an approach already runs, or no such neighbor here.</summary>
        public static bool BeginNeighborTravel(WorldId neighbor)
        {
            if (instance == null || !JumpGateSystem.IsInSpace)
            {
                return false;
            }
            if (instance.planetApproachPhase != PlanetApproachPhase.None)
            {
                return false;
            }
            WorldId current = GameManager.CurrentWorld;
            if (current == WorldId.VoidBoss || neighbor == current)
            {
                return false;
            }
            instance.BuildNeighborPlanets(current);
            NeighborBody target = null;
            for (int i = 0; i < instance.neighborBodies.Count; i++)
            {
                NeighborBody body = instance.neighborBodies[i];
                if (!body.IsHomePlanet && body.Host == current
                    && body.World == neighbor)
                {
                    target = body;
                    break;
                }
            }
            if (target == null)
            {
                return false;
            }
            instance.SetNeighborLock(target, true);
            bool started = instance.TravelToNeighbor(target, current);
            if (!started)
            {
                instance.ClearNeighborLock();
            }
            return started;
        }

        private void BuildNeighborPlanets(WorldId host)
        {
            // Build #417 (Jesse): no planet, no neighbour
            // discs in the Void Boss system.
            if (host == WorldId.VoidBoss || host == WorldId.BlackHole) return;
            EnsureHomePlanetBody(host);
            if (neighborHostsBuilt.Contains(host))
            {
                return;
            }
            neighborHostsBuilt.Add(host);
            GalaxyTravel.NeighborPlanetInfo[] neighbors =
                GalaxyTravel.NeighborPlanetsFor(host);
            if (neighbors.Length == 0)
            {
                return;
            }
            if (neighborSphereMesh == null)
            {
                neighborSphereMesh = BuildSphereMesh(1f, 48, 24);
                neighborSphereMesh.name = "NeighborPlanetSphere";
            }
            GameObject root = new GameObject("NeighborPlanets_" + host);
            root.transform.SetParent(transform, false);
            root.transform.position = Vector3.zero;
            neighborRoots[host] = root;

            // Body size shrinks as the sky fills: one neighbor
            // (Shima) is a big GoF2 planet disc, twelve (Terran)
            // stay separated at 30-degree azimuth spacing.
            // Build #406: discs were huge/overlapping the HUD
            // in crowded skies (Sol: 270 m at ALT 300).
            float radius = neighbors.Length == 1 ? 360f
                : neighbors.Length <= 4 ? 280f
                : neighbors.Length <= 8 ? 215f
                : 170f;
            Vector3 station = JumpGateSystem.StationPositionFor(host);
            // Per-host azimuth phase so two worlds' skies do not
            // line up identically. Build #385 (Jesse): no
            // elevation cycle — every neighbor centre is at
            // ALT NeighborAltitude (300), so the ring of
            // planets sits on one level plane in every sky.
            float azimuthPhase = (int)host * 37f;
            for (int i = 0; i < neighbors.Length; i++)
            {
                GalaxyTravel.NeighborPlanetInfo neighbor = neighbors[i];
                float azimuth = (azimuthPhase
                    + i * 360f / neighbors.Length) * Mathf.Deg2Rad;
                Vector3 center = station + new Vector3(
                    Mathf.Sin(azimuth) * NeighborDistance,
                    0f,
                    Mathf.Cos(azimuth) * NeighborDistance);
                center.y = NeighborAltitude;

                GameObject body = new GameObject(
                    "NeighborPlanet_" + host + "_" + neighbor.World);
                body.transform.SetParent(root.transform, false);
                body.transform.position = center;
                body.transform.localScale = Vector3.one * radius;
                MeshFilter mf = body.AddComponent<MeshFilter>();
                mf.sharedMesh = neighborSphereMesh;
                MeshRenderer mr = body.AddComponent<MeshRenderer>();
                mr.sharedMaterial = NeighborMaterialFor(neighbor.World);

                GameObject atmo = new GameObject(
                    "NeighborAtmosphere_" + host + "_" + neighbor.World);
                atmo.transform.SetParent(root.transform, false);
                atmo.transform.position = center;
                atmo.transform.localScale = Vector3.one * radius * 1.05f;
                MeshFilter amf = atmo.AddComponent<MeshFilter>();
                amf.sharedMesh = neighborSphereMesh;
                MeshRenderer amr = atmo.AddComponent<MeshRenderer>();
                amr.sharedMaterial = NeighborAtmoMaterialFor(neighbor.World);

                Transform ringTransform = null;
                if (neighbor.World == WorldId.Saturn)
                {
                    // Saturn's ring, the BuildPlanet recipe scaled
                    // to the neighbor body (flattened transparent
                    // disc, radius x1.7, pale gold).
                    GameObject ring = new GameObject(
                        "NeighborSaturnRing_" + host);
                    ring.transform.SetParent(root.transform, false);
                    ring.transform.position = center;
                    ring.transform.localScale = new Vector3(
                        radius * 1.7f, radius * 0.102f, radius * 1.7f);
                    MeshFilter rmf = ring.AddComponent<MeshFilter>();
                    rmf.sharedMesh = neighborSphereMesh;
                    MeshRenderer rmr = ring.AddComponent<MeshRenderer>();
                    rmr.sharedMaterial = JumpGateSystem.MakeTransparentUnlit(
                        new Color(0.88f, 0.78f, 0.55f, 0.55f));
                    ringTransform = ring.transform;
                }

                // Name label above the disc, billboarded in
                // UpdateNeighborPlanets (StuntGate's TextMesh
                // pattern — legacy 3D text, Arial, no collider).
                // Build #392 (Jesse): font 5x — 192 m tall at
                // the body (was ~38 m), raised so the label
                // bottom clears the disc top by NeighborLabelGap
                // instead of covering the disc. In a crowded
                // sky (Dune's 23 neighbours sit 15.7 degrees /
                // ~833 m of arc apart) a long name at 5x would
                // run into its neighbours, so a name wider
                // than 95% of the spacing arc wraps at its
                // middle space into two lines, and a still-
                // wider line fit-scales down just enough to
                // clear (worst case "Harmonthep", ~4x). Short
                // names and sparse skies keep the full 5x.
                float spacingArc = 2f * Mathf.PI * NeighborDistance
                    / neighbors.Length;
                string labelText = neighbor.Name;
                float labelFit = 1f;
                int labelLines = 1;
                // Arial mixed-case advance averages ~0.52 em.
                System.Func<string, float> estWidth = s =>
                    s.Length * 0.52f * NeighborLabelHeight;
                if (estWidth(labelText) > spacingArc * 0.95f)
                {
                    int split = -1;
                    int bestDist = int.MaxValue;
                    for (int s = 0; s < labelText.Length; s++)
                    {
                        if (labelText[s] != ' ')
                        {
                            continue;
                        }
                        int dist = System.Math.Abs(
                            labelText.Length - 2 * s);
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            split = s;
                        }
                    }
                    if (split > 0)
                    {
                        labelText = labelText.Substring(0, split)
                            + "\n" + labelText.Substring(split + 1);
                        labelLines = 2;
                    }
                    float widest = 0f;
                    foreach (string line in labelText.Split('\n'))
                    {
                        widest = Mathf.Max(widest, estWidth(line));
                    }
                    if (widest > spacingArc * 0.95f)
                    {
                        labelFit = spacingArc * 0.95f / widest;
                    }
                }
                float labelHalfHeight =
                    labelLines * NeighborLabelHeight * 0.5f;
                GameObject labelObj = new GameObject(
                    "NeighborLabel_" + host + "_" + neighbor.World);
                labelObj.transform.SetParent(root.transform, false);
                labelObj.transform.position = center + Vector3.up
                    * (radius + (NeighborLabelGap + labelHalfHeight)
                        * labelFit);
                labelObj.transform.localScale = Vector3.one * labelFit;
                TextMesh label = labelObj.AddComponent<TextMesh>();
                label.text = labelText;
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                label.fontSize = NeighborLabelFontSize;
                label.characterSize = NeighborLabelCharacterSize;
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.color = Color.white;

                // Build #406 (Jesse): the system's jumpgate
                // planet carries a gold gate symbol centred on
                // its disc, GoF2-style, so the user can see
                // which planet holds the gate. Neighbors only
                // exist in multi-planet systems and exactly one
                // world per system IsSystemGateWorld, so one
                // symbol stands in each such sky. Placed on the
                // disc face toward the station here;
                // UpdateNeighborPlanets re-centres it on the
                // camera-facing disc centre every frame.
                Transform gateMarkerTransform = null;
                bool isGatePlanet =
                    JumpGateSystem.IsSystemGateWorld(neighbor.World);
                if (isGatePlanet)
                {
                    GameObject marker = new GameObject(
                        "NeighborGateMarker_" + host + "_"
                        + neighbor.World);
                    marker.transform.SetParent(root.transform, false);
                    Vector3 toStation = station - center;
                    toStation.y = 0f;
                    marker.transform.position = center
                        + toStation.normalized * radius * 1.03f;
                    marker.transform.localScale = Vector3.one
                        * radius * GateMarkerRadiusFraction;
                    MeshFilter mmf = marker.AddComponent<MeshFilter>();
                    mmf.sharedMesh = GateMarkerMesh();
                    MeshRenderer mmr =
                        marker.AddComponent<MeshRenderer>();
                    mmr.sharedMaterial = GateMarkerMaterial();
                    gateMarkerTransform = marker.transform;
                }

                neighborBodies.Add(new NeighborBody
                {
                    Host = host,
                    World = neighbor.World,
                    Name = neighbor.Name,
                    SystemName = neighbor.SystemName,
                    Center = center,
                    Radius = radius,
                    Label = label,
                    BodyTransform = body.transform,
                    AtmoTransform = atmo.transform,
                    RingTransform = ringTransform,
                    GateMarkerTransform = gateMarkerTransform,
                    IsGatePlanet = isGatePlanet,
                    LabelHalfHeight = labelHalfHeight,
                    LabelFitScale = labelFit,
                    LabelScale = labelFit,
                });
            }
            root.SetActive(JumpGateSystem.IsInSpace
                && GameManager.CurrentWorld == host);
        }

        private Material NeighborMaterialFor(WorldId world)
        {
            Material mat;
            if (s_neighborMaterials.TryGetValue(world, out mat) && mat != null)
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            mat = new Material(shader);
            mat.SetTexture("_BaseMap", BuildPlanetTexture(world));
            // Slightly under full white so the disc reads as a
            // distant planet, not a lit sign.
            mat.SetColor("_BaseColor", new Color(0.92f, 0.92f, 0.92f, 1f));
            s_neighborMaterials[world] = mat;
            return mat;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): the
        // Dune planet atmosphere haze in the planet accent.
        private static Color DuneAtmosphereColor(WorldId world)
        {
            Color accent = DuneData.AccentFor(world);
            accent.a = 0.08f;
            return accent;
        }

        private Material NeighborAtmoMaterialFor(WorldId world)
        {
            Material mat;
            if (s_neighborAtmoMaterials.TryGetValue(world, out mat) && mat != null)
            {
                return mat;
            }
            // Build #390 / v382: Dune accents read straight
            // from DuneData, so neighbor haze is right even if
            // GalaxyTravel's accent routing lags the Dune system.
            Color accent = WorldData.IsGenericPlanetWorld(world)
                ? DuneData.AccentFor(world)
                : GalaxyTravel.AccentColorFor(world);
            accent.a = 0.10f;
            mat = JumpGateSystem.MakeTransparentUnlit(accent);
            s_neighborAtmoMaterials[world] = mat;
            return mat;
        }

        // Build #406 (Jesse): the jumpgate symbol mesh — a
        // gold ring with an inner diamond and centre dot in
        // the XY plane at unit outer radius, GoF2's gate-glyph
        // style. One shared mesh/material for every sky.
        private static Mesh s_gateMarkerMesh;
        private static Material s_gateMarkerMaterial;

        private static Mesh GateMarkerMesh()
        {
            if (s_gateMarkerMesh != null)
            {
                return s_gateMarkerMesh;
            }
            System.Collections.Generic.List<Vector3> verts =
                new System.Collections.Generic.List<Vector3>();
            System.Collections.Generic.List<int> tris =
                new System.Collections.Generic.List<int>();
            System.Action<Vector3, Vector3, Vector3, Vector3> quad =
                (a, b, c, d) =>
                {
                    int i = verts.Count;
                    verts.Add(a); verts.Add(b);
                    verts.Add(c); verts.Add(d);
                    tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                    tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
                };
            // Outer ring (annulus).
            const int seg = 40;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg;
                float a1 = (i + 1) * Mathf.PI * 2f / seg;
                quad(
                    new Vector3(Mathf.Cos(a0) * 0.80f,
                        Mathf.Sin(a0) * 0.80f, 0f),
                    new Vector3(Mathf.Cos(a1) * 0.80f,
                        Mathf.Sin(a1) * 0.80f, 0f),
                    new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f),
                    new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f));
            }
            // Inner diamond outline.
            Vector3[] outer =
            {
                new Vector3(0f, 0.62f, 0f),
                new Vector3(0.62f, 0f, 0f),
                new Vector3(0f, -0.62f, 0f),
                new Vector3(-0.62f, 0f, 0f),
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 o0 = outer[i];
                Vector3 o1 = outer[(i + 1) % 4];
                quad(o0 * 0.76f, o1 * 0.76f, o1, o0);
            }
            // Centre dot.
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg;
                float a1 = (i + 1) * Mathf.PI * 2f / seg;
                int vi = verts.Count;
                verts.Add(Vector3.zero);
                verts.Add(new Vector3(Mathf.Cos(a0) * 0.16f,
                    Mathf.Sin(a0) * 0.16f, 0f));
                verts.Add(new Vector3(Mathf.Cos(a1) * 0.16f,
                    Mathf.Sin(a1) * 0.16f, 0f));
                tris.Add(vi); tris.Add(vi + 1); tris.Add(vi + 2);
            }
            Mesh mesh = new Mesh();
            mesh.name = "GateMarkerSymbol";
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            s_gateMarkerMesh = mesh;
            return mesh;
        }

        private static Material GateMarkerMaterial()
        {
            if (s_gateMarkerMaterial == null)
            {
                // The system gate's gold (SYSTEM GATE sign /
                // gold diamond), near-opaque so the symbol
                // reads over any planet colour.
                s_gateMarkerMaterial =
                    JumpGateSystem.MakeTransparentUnlit(
                        new Color(1f, 0.78f, 0.25f, 0.95f));
            }
            return s_gateMarkerMaterial;
        }

        private Texture2D BuildPlanetTexture(WorldId world)
        {
            // 2026-12-06 (build #178): the Void planet renders at
            // 1024 x 512 — 4x the pixels — so the veins / circuits /
            // rings survive at the distance the disc fills the
            // screen. Terran / Vossk stay 512 x 256, byte-identical.
            int w = world == WorldId.Void ? 1024 : 512;
            int h = world == WorldId.Void ? 512 : 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            // 2026-12-06 (build #199): no emission map is built
            // for any world any more — the Void planet renders with
            // a URP Unlit material (see BuildPlanet), so the albedo
            // IS the render and there is nothing for an emission map
            // to carry. Terran / Vossk / Mars never had one.
            // 2026-12-05 (build #148 — Void homeworld): the Void
            // planet from orbit — lava seas (the ocean is lava,
            // build #146) under a dark magenta cybernetic city.
            // 2026-12-05 (build #161 — Void homeworld look, Jesse's
            // reference image): the Void planet is painted by the
            // branch inside the pixel loop below — left half purple
            // lava with blue veins, right half dark cybernetic city
            // with blue circuits and pink dots (build #199; the veins
            // / circuits were pink in #173-#178) — so the four colours
            // here serve Terran / Vossk only now. The atmosphere
            // tint above already goes through ThemeColor, which is
            // pink-aware for Void (build #147), so the haze reads
            // pink with no branch here.
            // 2026-12-08 (build #257): explicit planet branches
            // for the three new worlds — Mars falls through to
            // Terran colours (design #257 §7), but Nivelian (blue),
            // Midorian (yellow) and Pirate (red) each get their own
            // palette, following the Void-branch pattern above.
            // 2026-12-08 (build #260): explicit planet branches
            // for the seven new worlds too — Octopod teal, Grey
            // grey, Bobolian violet, Ceti orange, Leonid gold,
            // Occular lime, Old Ones magenta (design #260 §7).
            // 2026-12-08 (build #264): explicit planet branch
            // for Kaamo too — dark red with gold city lights on
            // the land (design #264 §7; see the gold-dot block
            // in the pixel loop below).
            // 2026-12-08 (build #266 — Water World): the planet
            // disc is ALL water — there is no land, so the land
            // colour IS the ocean colour (#0E3042); desert reads
            // as lighter shallows, ice as pale blue-white.
            // 2026-12-12 (build #378 — v370 ocean colours): the
            // planet-disc ocean follows the surface ocean — the
            // same worlds re-tinted blue/green in
            // OceanBuilder.WaterColorFor (slightly darker here,
            // as before); land/desert/ice below are unchanged,
            // as are Terran/Vossk/Vossk2, Void (own branch) and
            // Mars (falls through to the blue default; it has
            // no ocean on the surface).
            Color ocean = world == WorldId.Nivelian || world == WorldId.Nivelian2 ? new Color(0.02f, 0.22f, 0.62f) : world == WorldId.Midorian || world == WorldId.Midorian2 ? new Color(0.08f, 0.42f, 0.29f) : world == WorldId.Pirate || world == WorldId.Pirate2 ? new Color(0.06f, 0.16f, 0.42f) : world == WorldId.Octopod ? new Color(0.02f, 0.35f, 0.40f) : world == WorldId.Grey ? new Color(0.18f, 0.29f, 0.41f) : world == WorldId.Bobolian ? new Color(0.09f, 0.18f, 0.57f) : world == WorldId.Ceti ? new Color(0.04f, 0.38f, 0.60f) : world == WorldId.Leonid ? new Color(0.12f, 0.52f, 0.25f) : world == WorldId.Occular ? new Color(0.30f, 0.50f, 0.05f) : world == WorldId.OldOnes ? new Color(0.03f, 0.35f, 0.32f) : world == WorldId.Kaamo ? new Color(0.02f, 0.10f, 0.27f) : world == WorldId.Water ? new Color(0.05f, 0.19f, 0.26f) : world == WorldId.Mercury ? new Color(0.15f, 0.27f, 0.36f) : world == WorldId.Venus ? new Color(0.21f, 0.51f, 0.47f) : world == WorldId.Jupiter ? new Color(0.08f, 0.29f, 0.55f) : world == WorldId.Saturn ? new Color(0.25f, 0.55f, 0.43f) : world == WorldId.Uranus ? new Color(0.10f, 0.45f, 0.52f) : world == WorldId.Neptune ? new Color(0.04f, 0.12f, 0.48f) : world == WorldId.Pluto ? new Color(0.35f, 0.45f, 0.58f) : world == WorldId.Vossk || world == WorldId.Vossk2 ? new Color(0.05f, 0.35f, 0.15f) : new Color(0.05f, 0.25f, 0.55f);
            Color land = world == WorldId.Nivelian || world == WorldId.Nivelian2 ? new Color(0.12f, 0.42f, 0.38f) : world == WorldId.Midorian || world == WorldId.Midorian2 ? new Color(0.55f, 0.48f, 0.15f) : world == WorldId.Pirate || world == WorldId.Pirate2 ? new Color(0.55f, 0.15f, 0.10f) : world == WorldId.Octopod ? new Color(0.10f, 0.45f, 0.42f) : world == WorldId.Grey ? new Color(0.45f, 0.45f, 0.45f) : world == WorldId.Bobolian ? new Color(0.35f, 0.25f, 0.55f) : world == WorldId.Ceti ? new Color(0.60f, 0.40f, 0.15f) : world == WorldId.Leonid ? new Color(0.60f, 0.50f, 0.15f) : world == WorldId.Occular ? new Color(0.40f, 0.55f, 0.12f) : world == WorldId.OldOnes ? new Color(0.50f, 0.20f, 0.60f) : world == WorldId.Kaamo ? new Color(0.42f, 0.08f, 0.10f) : world == WorldId.Water ? new Color(0.05f, 0.19f, 0.26f) : world == WorldId.Mercury ? new Color(0.50f, 0.45f, 0.40f) : world == WorldId.Venus ? new Color(0.78f, 0.64f, 0.38f) : world == WorldId.Jupiter ? new Color(0.72f, 0.48f, 0.28f) : world == WorldId.Saturn ? new Color(0.76f, 0.66f, 0.45f) : world == WorldId.Uranus ? new Color(0.32f, 0.68f, 0.72f) : world == WorldId.Neptune ? new Color(0.14f, 0.26f, 0.68f) : world == WorldId.Pluto ? new Color(0.58f, 0.63f, 0.68f) : world == WorldId.Vossk || world == WorldId.Vossk2 ? new Color(0.15f, 0.55f, 0.20f) : new Color(0.25f, 0.45f, 0.18f);
            Color desert = world == WorldId.Nivelian || world == WorldId.Nivelian2 ? new Color(0.40f, 0.50f, 0.30f) : world == WorldId.Midorian || world == WorldId.Midorian2 ? new Color(0.75f, 0.62f, 0.20f) : world == WorldId.Pirate || world == WorldId.Pirate2 ? new Color(0.60f, 0.25f, 0.12f) : world == WorldId.Octopod ? new Color(0.30f, 0.55f, 0.50f) : world == WorldId.Grey ? new Color(0.55f, 0.55f, 0.55f) : world == WorldId.Bobolian ? new Color(0.50f, 0.42f, 0.65f) : world == WorldId.Ceti ? new Color(0.75f, 0.55f, 0.25f) : world == WorldId.Leonid ? new Color(0.78f, 0.65f, 0.25f) : world == WorldId.Occular ? new Color(0.55f, 0.65f, 0.25f) : world == WorldId.OldOnes ? new Color(0.62f, 0.35f, 0.70f) : world == WorldId.Kaamo ? new Color(0.55f, 0.15f, 0.12f) : world == WorldId.Water ? new Color(0.10f, 0.35f, 0.50f) : world == WorldId.Mercury ? new Color(0.62f, 0.55f, 0.48f) : world == WorldId.Venus ? new Color(0.92f, 0.78f, 0.50f) : world == WorldId.Jupiter ? new Color(0.85f, 0.55f, 0.30f) : world == WorldId.Saturn ? new Color(0.88f, 0.78f, 0.55f) : world == WorldId.Uranus ? new Color(0.55f, 0.82f, 0.84f) : world == WorldId.Neptune ? new Color(0.30f, 0.45f, 0.85f) : world == WorldId.Pluto ? new Color(0.75f, 0.80f, 0.85f) : world == WorldId.Vossk || world == WorldId.Vossk2 ? new Color(0.35f, 0.50f, 0.20f) : new Color(0.55f, 0.45f, 0.25f);
            Color ice = world == WorldId.Nivelian || world == WorldId.Nivelian2 ? new Color(0.88f, 0.93f, 0.97f) : world == WorldId.Midorian || world == WorldId.Midorian2 ? new Color(0.95f, 0.92f, 0.80f) : world == WorldId.Pirate || world == WorldId.Pirate2 ? new Color(0.95f, 0.85f, 0.82f) : world == WorldId.Octopod ? new Color(0.88f, 0.95f, 0.96f) : world == WorldId.Grey ? new Color(0.92f, 0.92f, 0.92f) : world == WorldId.Bobolian ? new Color(0.92f, 0.90f, 0.97f) : world == WorldId.Ceti ? new Color(0.97f, 0.93f, 0.85f) : world == WorldId.Leonid ? new Color(0.96f, 0.94f, 0.82f) : world == WorldId.Occular ? new Color(0.93f, 0.96f, 0.85f) : world == WorldId.OldOnes ? new Color(0.95f, 0.88f, 0.97f) : world == WorldId.Kaamo ? new Color(0.95f, 0.88f, 0.88f) : world == WorldId.Water ? new Color(0.85f, 0.92f, 0.96f) : world == WorldId.Mercury ? new Color(0.85f, 0.83f, 0.80f) : world == WorldId.Venus ? new Color(0.97f, 0.93f, 0.85f) : world == WorldId.Jupiter ? new Color(0.95f, 0.88f, 0.80f) : world == WorldId.Saturn ? new Color(0.96f, 0.93f, 0.86f) : world == WorldId.Uranus ? new Color(0.88f, 0.96f, 0.97f) : world == WorldId.Neptune ? new Color(0.85f, 0.90f, 0.98f) : world == WorldId.Pluto ? new Color(0.94f, 0.96f, 0.98f) : world == WorldId.Vossk || world == WorldId.Vossk2 ? new Color(0.88f, 0.94f, 0.90f) : new Color(0.9f, 0.93f, 0.95f);
            Color cloud = new Color(0.95f, 0.95f, 0.97f);
            // 2026-12-15 (build #390 / v382 — Dune system):
            // accent-derived planet palette (dark accent seas,
            // accent land, pale accent desert/ice) instead of
            // the Terran fallthrough. Neighbor discs reuse this
            // texture, so Dune neighbors match their home disc.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                Color duneAccent = DuneData.AccentFor(world);
                ocean = new Color(duneAccent.r * 0.35f,
                    duneAccent.g * 0.35f, duneAccent.b * 0.35f);
                land = new Color(duneAccent.r * 0.80f,
                    duneAccent.g * 0.80f, duneAccent.b * 0.80f);
                desert = Color.Lerp(duneAccent, Color.white, 0.35f);
                desert.a = 1f;
                ice = Color.Lerp(duneAccent, Color.white, 0.80f);
                ice.a = 1f;
            }
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = south pole, 1 = north pole
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    // 2026-12-05 (build #161 — Void homeworld look,
                    // Jesse's reference image): the Void planet from
                    // orbit wears the image — left half purple lava
                    // with pink veins, right half dark cybernetic
                    // city with pink circuits and pink dots, soft
                    // transition between them. No ice caps, no white
                    // clouds: the image has neither. Terran / Vossk
                    // fall through to the ocean / land / desert /
                    // ice / cloud path below, byte-identical.
                    // 2026-12-06 (build #173): veins and circuits
                    // were cyan in #161.
                    if (world == WorldId.Void)
                    {
                    // 2026-12-06 (build #199 — Void planet from space,
                    // Jesse's reference image, exact match): the #178
                    // texture + emission map measured bright (mean lum
                    // 0.40 / 0.25, max 1.0) but Jesse's v198 screenshot
                    // still read as a dark disc (centre lum 0.065, ~0
                    // bright feature pixels) — the night side is unlit
                    // and the emission did not carry it; and #178's own
                    // pole-view sim was a bright pink starburst, not the
                    // reference. #199 rebuilds the texture from the
                    // reference's measured palette and renders it with
                    // a URP Unlit material (see BuildPlanet), so the
                    // disc on screen IS the texture — lighting can no
                    // longer kill it. The split is deterministic now,
                    // not noise-driven: lava centred u = 0.5, city
                    // centred u = 0.0, so from the arrival point and
                    // the +Z side (sub-camera u ~ 0.25) the disc reads
                    // lava-left / city-right like the reference. The
                    // polar fade is wide (features out above lat 58
                    // deg, gone by 81 deg) so the pole view stays calm
                    // instead of streaking. Veins / circuits are the
                    // reference's BLUE, not #173 pink — the disc is the
                    // one exception to the pink rule, per Jesse's
                    // "exactly like the image" (2026-12-06). Terran /
                    // Vossk / Mars fall through below, byte-identical.
                    // Split: lava centred u = 0.5, city centred u =
                    // 0.0; narrow soft feather, gentle wobble so the
                    // line is not ruler-straight.
                    float du199 = Mathf.Abs(u - 0.5f);
                    float wob199 = 0.015f * (Noise2(u * 2f + 11f, v * 2f + 7f) - 0.5f);
                    float lavaFrac = 1f - Mathf.SmoothStep(0.21f, 0.29f, Mathf.Clamp(du199 + wob199, 0f, 0.5f));
                    float cityFrac = 1f - lavaFrac;
                    // Shared marbling noise (same two octaves as #178).
                    float nVoid = 0.6f * Noise2(u * 6f, v * 6f)
                        + 0.4f * Noise2(u * 14f + 3.7f, v * 14f + 1.3f);
                    // Wide polar fade: features out above lat 58 deg,
                    // gone by 81 deg (v 0.82-0.95), both poles. The
                    // base lava / city colours stay.
                    float polarFade = (1f - Mathf.SmoothStep(0.82f, 0.95f, v))
                        * (1f - Mathf.SmoothStep(0.82f, 0.95f, 1f - v));
                    // --- lava half: purple mottling + blue veins ---
                    Color cLava = Color.Lerp(new Color(0.32f, 0.12f, 0.50f),
                        new Color(0.58f, 0.28f, 0.75f), Mathf.Clamp01(nVoid * 0.4f));
                    float vn = 0.65f * Noise2(u * 24f, v * 12f)
                        + 0.35f * Noise2(u * 47f + 5.1f, v * 24f + 2.2f);
                    float ridge = 1f - Mathf.Abs(2f * vn - 1f);
                    float vein = Mathf.SmoothStep(0.88f, 0.96f, ridge) * polarFade;
                    float vnFine = 0.65f * Noise2(u * 48f, v * 24f)
                        + 0.35f * Noise2(u * 95f + 9.3f, v * 48f + 4.7f);
                    float ridgeFine = 1f - Mathf.Abs(2f * vnFine - 1f);
                    float veinFine = Mathf.SmoothStep(0.93f, 0.99f, ridgeFine) * polarFade;
                    float veinAll = Mathf.Max(vein, veinFine * 0.85f);
                    cLava = Color.Lerp(cLava, new Color(0.70f, 0.65f, 1.00f), veinAll * lavaFrac);
                    // --- city half: dark base + steel-blue circuits ---
                    float fu = u * 48f;
                    float fv = v * 24f;
                    int cellX = Mathf.FloorToInt(fu);
                    int cellY = Mathf.FloorToInt(fv);
                    float gx = Mathf.Abs(fu - cellX - 0.5f);
                    float gy = Mathf.Abs(fv - cellY - 0.5f);
                    float line = 0f;
                    if (Hash2(cellX, cellY) > 0.45f)
                    {
                        line = Mathf.Max(line, 1f - Mathf.SmoothStep(0.04f, 0.18f, gx));
                    }
                    if (Hash2(cellX + 101, cellY + 57) > 0.45f)
                    {
                        line = Mathf.Max(line, 1f - Mathf.SmoothStep(0.04f, 0.18f, gy));
                    }
                    float fu2 = u * 96f;
                    float fv2 = v * 48f;
                    int cellX2 = Mathf.FloorToInt(fu2);
                    int cellY2 = Mathf.FloorToInt(fv2);
                    float gx2 = Mathf.Abs(fu2 - cellX2 - 0.5f);
                    float gy2 = Mathf.Abs(fv2 - cellY2 - 0.5f);
                    float fineLine = 0f;
                    if (Hash2(cellX2 + 7, cellY2 + 13) > 0.55f)
                    {
                        fineLine = Mathf.Max(fineLine, 1f - Mathf.SmoothStep(0.03f, 0.09f, gx2));
                    }
                    if (Hash2(cellX2 + 131, cellY2 + 71) > 0.55f)
                    {
                        fineLine = Mathf.Max(fineLine, 1f - Mathf.SmoothStep(0.03f, 0.09f, gy2));
                    }
                    float lineAll = Mathf.Max(line, fineLine * 0.8f) * polarFade * cityFrac;
                    Color cCity = Color.Lerp(new Color(0.05f, 0.03f, 0.10f),
                        new Color(0.45f, 0.60f, 0.85f), lineAll);
                    // Ring structures: two FIXED rings on the city
                    // half, near the boundary that faces the arrival /
                    // gates cluster (sub-camera u ~ 0.25) — big ring
                    // (0.12, 0.60), small ring (0.16, 0.72). Centre
                    // dot + spokes, like the reference's circles.
                    // Radii in u units, v halved (the texture is 2:1)
                    // so the rings are circles in pixels.
                    float ringGlow = 0f;
                    float dotC = 0f;
                    for (int ri = 0; ri < 2; ri++)
                    {
                        float cu = ri == 0 ? 0.12f : 0.16f;
                        float cv = ri == 0 ? 0.60f : 0.72f;
                        float rOut = ri == 0 ? 0.045f : 0.024f;
                        float rIn = ri == 0 ? 0.024f : 0.013f;
                        float dx = u - cu;
                        float dy = (v - cv) * 0.5f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float ring = Mathf.Max(
                            1f - Mathf.SmoothStep(0.003f, 0.007f, Mathf.Abs(d - rIn)),
                            1f - Mathf.SmoothStep(0.003f, 0.007f, Mathf.Abs(d - rOut)));
                        float ang = Mathf.Atan2(dy, dx);
                        float spoke = 0f;
                        if (d < rOut)
                        {
                            spoke = 1f - Mathf.SmoothStep(0.02f, 0.06f, Mathf.Abs(Mathf.Sin(2f * ang)));
                        }
                        ringGlow = Mathf.Max(ringGlow, Mathf.Max(ring, spoke * 0.8f));
                        dotC = Mathf.Max(dotC, 1f - Mathf.SmoothStep(0.004f, 0.008f, d));
                    }
                    ringGlow *= polarFade * cityFrac;
                    dotC *= polarFade * cityFrac;
                    cCity = Color.Lerp(cCity, new Color(0.45f, 0.60f, 0.85f), ringGlow);
                    cCity = Color.Lerp(cCity, new Color(0.65f, 0.28f, 0.72f), dotC);
                    // Sparse pink dots at circuit nodes.
                    if (Hash2(cellX + 311, cellY + 173) > 0.96f)
                    {
                        float d2 = Mathf.Sqrt(gx * gx + gy * gy);
                        float dot = 1f - Mathf.SmoothStep(0.16f, 0.30f, d2);
                        dot *= polarFade * cityFrac;
                        cCity = Color.Lerp(cCity, new Color(0.65f, 0.28f, 0.72f), dot);
                    }
                    // Combine: city where lavaFrac is 0, lava where 1.
                    pixels[y * w + x] = Color.Lerp(cCity, cLava, lavaFrac);
                    continue;
                    }
                    // 2026-12-06 (build #186 — Martian Prime): the
                    // Mars planet from orbit — rust desert in
                    // shades of #c1440e, no ocean at all: darker
                    // rust lowlands, brighter rust highlands, white
                    // polar caps, faint dust clouds. Same noise
                    // continents as Terran/Vossk, rust palette.
                    if (world == WorldId.Mars)
                    {
                        float nMars = 0.6f * Noise2(u * 6f, v * 6f)
                            + 0.4f * Noise2(u * 14f + 3.7f, v * 14f + 1.3f);
                        Color cMars = nMars > 0.72f
                            ? new Color(0.85f, 0.42f, 0.16f)
                            : nMars > 0.55f
                                ? new Color(0.76f, 0.27f, 0.05f)
                                : new Color(0.55f, 0.20f, 0.06f);
                        if (v > 0.92f || v < 0.08f)
                        {
                            cMars = ice;
                        }
                        else if (v > 0.88f || v < 0.12f)
                        {
                            cMars = Color.Lerp(cMars, ice, 0.5f);
                        }
                        float cnMars = Noise2(u * 9f + 8.2f, v * 18f + 4.4f);
                        if (cnMars > 0.68f)
                        {
                            cMars = Color.Lerp(cMars, new Color(0.95f, 0.85f, 0.75f), Mathf.Clamp01((cnMars - 0.68f) * 4f) * 0.6f);
                        }
                        pixels[y * w + x] = cMars;
                        continue;
                    }
                    // v670 (Jesse GoF2 reference 2027-01-01):
                    // Valkyrie from space is a banded orange
                    // planet - horizontal orange/amber bands
                    // with swirled streaks, no blue ocean or
                    // green continents. Neighbor discs reuse
                    // this texture, so it matches everywhere.
                    if (world == WorldId.Valkyrie)
                    {
                        float warpV = (Noise2(u * 4f, v * 4f) - 0.5f) * 0.10f;
                        float bandV = 0.5f + 0.5f * Mathf.Sin(
                            (v + warpV) * 26f
                            + (Noise2(u * 5f, v * 5f) - 0.5f) * 2.4f);
                        Color cValk = Color.Lerp(
                            new Color(0.62f, 0.26f, 0.06f),
                            new Color(0.93f, 0.58f, 0.24f),
                            Mathf.SmoothStep(0.20f, 0.80f, bandV));
                        float streakV = Noise2(u * 3f, v * 30f);
                        if (streakV > 0.66f)
                        {
                            cValk = Color.Lerp(cValk,
                                new Color(1.00f, 0.82f, 0.48f),
                                Mathf.Clamp01((streakV - 0.66f) * 3f) * 0.55f);
                        }
                        float polarV = Mathf.SmoothStep(0.86f, 1.0f, v)
                            + Mathf.SmoothStep(0.86f, 1.0f, 1f - v);
                        cValk = Color.Lerp(cValk,
                            new Color(0.55f, 0.24f, 0.08f),
                            Mathf.Clamp01(polarV) * 0.45f);
                        pixels[y * w + x] = cValk;
                        continue;
                    }
                    // 2026-12-13 (build 372 — Sol terrains like
                    // real life, Jesse; Earth and Mars excluded):
                    // the Sol planet discs wear the real planets
                    // — Mercury grey and crater-speckled, Venus
                    // smooth yellow swirls, Jupiter/Saturn
                    // banded (Jupiter with the Great Red Spot),
                    // Uranus pale featureless cyan, Neptune deep
                    // blue with white streaks and the dark spot,
                    // Pluto pale with the bright heart. This
                    // paints the home planet and every neighbor
                    // disc (BuildNeighborPlanets reuses this
                    // texture). Terran/Vossk/Mars/Void paths are
                    // untouched.
                    if (TerrainGenerator.IsSolPlanet(world))
                    {
                        float nSol = 0.6f * Noise2(u * 6f, v * 6f)
                            + 0.4f * Noise2(u * 14f + 3.7f, v * 14f + 1.3f);
                        Color cSol;
                        switch (world)
                        {
                            case WorldId.Mercury:
                            {
                                float g = 0.40f + (nSol - 0.5f) * 0.30f;
                                cSol = new Color(g * 1.03f, g, g * 0.96f);
                                // Crater speckles: dark cells with
                                // a pale rim offset, moon-style.
                                if (Hash2(x / 3 + 71, y / 3 + 37) > 0.93f)
                                {
                                    cSol *= 0.72f;
                                }
                                else if (Hash2(x / 3 + 72, y / 3 + 37) > 0.96f)
                                {
                                    cSol *= 1.18f;
                                }
                                break;
                            }
                            case WorldId.Venus:
                            {
                                // Featureless sulphuric swirls, no
                                // surface detail at all.
                                float swirl = 0.5f + 0.5f * Mathf.Sin(
                                    v * 14f + Noise2(u * 3f, v * 3f) * 5f);
                                cSol = Color.Lerp(new Color(0.78f, 0.60f, 0.32f),
                                    new Color(0.92f, 0.78f, 0.48f), swirl);
                                break;
                            }
                            case WorldId.Jupiter:
                            case WorldId.Saturn:
                            {
                                bool jupiter = world == WorldId.Jupiter;
                                float band = 0.5f + 0.5f * Mathf.Sin(
                                    v * (jupiter ? 30f : 22f)
                                    + (Noise2(u * 5f, v * 5f) - 0.5f) * 2f);
                                Color belt = jupiter
                                    ? new Color(0.68f, 0.42f, 0.24f)
                                    : new Color(0.72f, 0.60f, 0.38f);
                                Color zone = jupiter
                                    ? new Color(0.90f, 0.82f, 0.64f)
                                    : new Color(0.88f, 0.80f, 0.58f);
                                cSol = Color.Lerp(belt, zone,
                                    Mathf.SmoothStep(0.25f, 0.75f, band));
                                if (jupiter)
                                {
                                    float dx = (u - 0.62f) / 0.085f;
                                    float dy = (v - 0.38f) / 0.065f;
                                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                                    cSol = Color.Lerp(cSol,
                                        new Color(0.74f, 0.32f, 0.17f),
                                        1f - Mathf.SmoothStep(0.72f, 1.0f, d));
                                }
                                break;
                            }
                            case WorldId.Uranus:
                            {
                                float band = 0.5f + 0.5f * Mathf.Sin(v * 16f);
                                cSol = Color.Lerp(new Color(0.50f, 0.78f, 0.81f),
                                    new Color(0.62f, 0.86f, 0.88f), band * 0.5f);
                                break;
                            }
                            case WorldId.Neptune:
                            {
                                float band = 0.5f + 0.5f * Mathf.Sin(v * 20f);
                                cSol = Color.Lerp(new Color(0.07f, 0.18f, 0.55f),
                                    new Color(0.14f, 0.30f, 0.72f), band);
                                float streak = Noise2(u * 3f, v * 26f);
                                if (streak > 0.72f)
                                {
                                    cSol = Color.Lerp(cSol,
                                        new Color(0.92f, 0.95f, 1.00f),
                                        Mathf.Clamp01((streak - 0.72f) * 4f) * 0.8f);
                                }
                                float dx = (u - 0.35f) / 0.075f;
                                float dy = (v - 0.58f) / 0.060f;
                                float d = Mathf.Sqrt(dx * dx + dy * dy);
                                cSol = Color.Lerp(cSol,
                                    new Color(0.04f, 0.08f, 0.30f),
                                    1f - Mathf.SmoothStep(0.70f, 1.0f, d));
                                break;
                            }
                            default: // Pluto
                            {
                                cSol = Color.Lerp(new Color(0.60f, 0.56f, 0.50f),
                                    new Color(0.76f, 0.72f, 0.66f), nSol);
                                if (nSol < 0.34f)
                                {
                                    cSol = Color.Lerp(cSol,
                                        new Color(0.48f, 0.36f, 0.28f), 0.6f);
                                }
                                float hx = (u - 0.60f) / 0.15f;
                                float hy = (v - 0.55f) / 0.20f;
                                float heart = hx * hx + hy * hy - 1f;
                                float heartValue = heart * heart * heart
                                    - hx * hx * hy * hy * hy;
                                cSol = Color.Lerp(cSol,
                                    new Color(0.93f, 0.91f, 0.85f),
                                    Mathf.SmoothStep(0.06f, -0.10f, heartValue));
                                break;
                            }
                        }
                        pixels[y * w + x] = cSol;
                        continue;
                    }
                    // Cheap value-noise continents: two octaves of
                    // sin-based noise, wrapped around the seam.
                    float n = 0.6f * Noise2(u * 6f, v * 6f)
                        + 0.4f * Noise2(u * 14f + 3.7f, v * 14f + 1.3f);
                    Color c = ocean;
                    if (n > 0.55f)
                    {
                        c = n > 0.72f ? desert : land;
                    }
                    // Polar ice caps.
                    if (v > 0.92f || v < 0.08f)
                    {
                        c = ice;
                    }
                    else if (v > 0.88f || v < 0.12f)
                    {
                        c = Color.Lerp(c, ice, 0.5f);
                    }
                    // Cloud swirls: a second noise band, brighter
                    // where it crosses land or ocean.
                    float cn = Noise2(u * 9f + 8.2f, v * 18f + 4.4f);
                    if (cn > 0.68f)
                    {
                        c = Color.Lerp(c, cloud, Mathf.Clamp01((cn - 0.68f) * 4f) * 0.8f);
                    }
                    // 2026-12-08 (build #264 — Kaamo): gold city
                    // lights on the land (design #264 §7). The
                    // planet renders Unlit from a single albedo
                    // (build #199), so there is NO true night side
                    // to light — the gold dots read on the whole
                    // disc, sparse on land pixels only (away from
                    // the poles), like the Void city's pink dots
                    // above. A real night-side city-lights pass
                    // would need a day/night planet shader — flagged
                    // to the coordinator as a follow-up, not built
                    // here.
                    if (world == WorldId.Kaamo && n > 0.55f && v > 0.12f && v < 0.88f
                        && Hash2(x + 911, y + 173) > 0.97f)
                    {
                        c = Color.Lerp(c, new Color(1.00f, 0.80f, 0.25f), 0.9f);
                    }
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // Deterministic value noise in [0,1] — no Unity noise API
        // needed. Wraps in u so the texture seams at the poles only.
        private static float Noise2(float x, float y)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float a = Hash2(xi, yi);
            float b = Hash2(xi + 1, yi);
            float c = Hash2(xi, yi + 1);
            float d = Hash2(xi + 1, yi + 1);
            float sx = xf * xf * (3f - 2f * xf);
            float sy = yf * yf * (3f - 2f * yf);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        private static float Hash2(int x, int y)
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            h = h ^ (h >> 16);
            return (h & 0x7fffffff) / (float)0x7fffffff;
        }

        private static Mesh BuildSphereMesh(float radius, int lonSegments, int latSegments)
        {
            int ringCount = latSegments + 1;
            int colCount = lonSegments + 1;
            Vector3[] verts = new Vector3[ringCount * colCount];
            Vector3[] norms = new Vector3[ringCount * colCount];
            Vector2[] uvs = new Vector2[ringCount * colCount];
            for (int lat = 0; lat <= latSegments; lat++)
            {
                float phi = Mathf.PI * lat / latSegments; // 0 = north pole
                float sinPhi = Mathf.Sin(phi);
                float cosPhi = Mathf.Cos(phi);
                for (int lon = 0; lon <= lonSegments; lon++)
                {
                    float theta = Mathf.PI * 2f * lon / lonSegments;
                    Vector3 dir = new Vector3(
                        sinPhi * Mathf.Cos(theta),
                        cosPhi,
                        sinPhi * Mathf.Sin(theta));
                    int idx = lat * colCount + lon;
                    verts[idx] = dir * radius;
                    norms[idx] = dir;
                    uvs[idx] = new Vector2((float)lon / lonSegments, 1f - (float)lat / latSegments);
                }
            }
            int[] tris = new int[latSegments * lonSegments * 6];
            int t = 0;
            for (int lat = 0; lat < latSegments; lat++)
            {
                for (int lon = 0; lon < lonSegments; lon++)
                {
                    int a = lat * colCount + lon;
                    int b = (lat + 1) * colCount + lon;
                    int c = (lat + 1) * colCount + lon + 1;
                    int d = lat * colCount + lon + 1;
                    tris[t++] = a; tris[t++] = b; tris[t++] = c;
                    tris[t++] = a; tris[t++] = c; tris[t++] = d;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "SpacePlanet";
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            return mesh;
        }

        // --- moon ---

        private void BuildMoon(WorldId world)
        {
            // Surface: the same UV sphere as the planet (256 x 192
            // segments — the terrain needs it: at the old 64 x 32
            // the vertex rings near the top sat ~34 m apart, wider
            // than the smallest craters (7 m radius), so bowls
            // would alias away. At 256 x 192 the rings sit ~6 m
            // apart near the top, so even the smallest bowl is
            // sampled and the mesh/analytic mismatch stays ~1 m at
            // the smallest crater centres, well under elsewhere.
            // 49,601 verts — under the 65k 16-bit index limit, one
            // static draw call), with the top displaced to the
            // terrain: every upper vertex inside the blend radius
            // is re-set to MoonSurfaceYLocal, the same function
            // GroundHeight.At drives on — the mesh and the drivable
            // surface agree. Normals are recomputed so the bowls,
            // rims and relief shade as real 3D.
            GameObject moon = new GameObject(world == WorldId.Vossk ? "MoonVossk" : "Moon");
            moon.transform.position = MoonCentreFor(world);
            Mesh mesh = BuildSphereMesh(MoonRadius, 256, 192);
            mesh.name = "Moon";
            Vector3[] verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                if (v.y > 0f)
                {
                    float d = Mathf.Sqrt(v.x * v.x + v.z * v.z);
                    if (d < MoonBlendRadius)
                    {
                        v.y = MoonSurfaceYLocal(v.x, v.z);
                        verts[i] = v;
                    }
                }
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            MeshFilter mf = moon.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = moon.AddComponent<MeshRenderer>();
            Material moonMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            moonMat.SetTexture("_BaseMap", BuildMoonTexture(world));
            moonMat.SetFloat("_Metallic", 0f);
            moonMat.SetFloat("_Smoothness", 0.9f);
            mr.sharedMaterial = moonMat;

            // 2026-11-30 moon terrain: the old flat dark crater
            // discs are GONE — the craters are real bowls with
            // raised rims in the height function now (MoonCraters),
            // so a flat disc would float over the bowl floor and
            // clip the rim. The texture's 28 painted craters stay
            // as far-field shading (they never aligned with the
            // discs either). The rocks below keep the same seed,
            // but land at new spots — the crater loop no longer
            // consumes the first 5 draws.
            System.Random rng = new System.Random(9137);

            // Rocks around the plain edge: squashed spheres, sunk
            // halfway into the slope so they sit naturally on it.
            // 7 rocks, d 150–235 m, radius 3–7 m — seated on the
            // terrain function, not the old radial profile, so they
            // follow the relief and the shoulder craters.
            Material rockMat = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.32f, 0.32f, 0.33f), world), 0f, 0.9f);
            for (int i = 0; i < 7; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 150f + (float)rng.NextDouble() * 85f;
                float r = 3f + (float)rng.NextDouble() * 4f;
                float rx = Mathf.Cos(a) * d;
                float rz = Mathf.Sin(a) * d;
                GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = "MoonRock" + i;
                rock.transform.SetParent(moon.transform, false);
                rock.transform.localPosition = new Vector3(
                    rx,
                    MoonSurfaceYLocal(rx, rz) + r * 0.35f,
                    rz);
                rock.transform.localScale = new Vector3(
                    r * 2f, r * 1.2f, r * 2f * (0.8f + (float)rng.NextDouble() * 0.5f));
                UnityEngine.Object.Destroy(rock.GetComponent<Collider>());
                rock.GetComponent<MeshRenderer>().sharedMaterial = rockMat;
            }

            // Findable marker: a tall faint cyan column (same style
            // as the ground gate's GateBeaconColumn) rising from
            // the plain 120 m north of the pad centre — clear of
            // the sibling station pad at (8750, 350, 650) — plus a
            // cyan beacon ball at its foot and 8 small cyan edge
            // beacons ringing the plain, so the landing area reads
            // from the station 750 m away and from above.
            GameObject col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col.name = "MoonBeaconColumn";
            col.transform.SetParent(moon.transform, false);
            col.transform.localPosition = new Vector3(0f, 500f, 120f);
            col.transform.localScale = new Vector3(6f, 150f, 6f);
            UnityEngine.Object.Destroy(col.GetComponent<Collider>());
            col.GetComponent<MeshRenderer>().sharedMaterial =
                JumpGateSystem.MakeTransparentUnlit(WorldTheme.ThemeColor(new Color(0.2f, 0.8f, 1.0f, 0.06f), world));
            Material beaconMat = WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(0.2f, 1.6f, 2.0f), world), false);
            GameObject foot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            foot.name = "MoonBeaconFoot";
            foot.transform.SetParent(moon.transform, false);
            // Seated on the terrain (was MoonTopY + 1.5) — the
            // plain is no longer flat, so a fixed height would bury
            // or float the ball.
            foot.transform.localPosition = new Vector3(0f, MoonSurfaceYLocal(0f, 120f) + 1.5f, 120f);
            foot.transform.localScale = new Vector3(3f, 3f, 3f);
            UnityEngine.Object.Destroy(foot.GetComponent<Collider>());
            foot.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                float ex = Mathf.Cos(a) * MoonPlainRadius;
                float ez = Mathf.Sin(a) * MoonPlainRadius;
                GameObject edge = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                edge.name = "MoonPlainBeacon" + i;
                edge.transform.SetParent(moon.transform, false);
                // Seated on the terrain, same as the foot ball.
                edge.transform.localPosition = new Vector3(
                    ex, MoonSurfaceYLocal(ex, ez) + 1.2f, ez);
                edge.transform.localScale = new Vector3(2.4f, 2.4f, 2.4f);
                UnityEngine.Object.Destroy(edge.GetComponent<Collider>());
                edge.GetComponent<MeshRenderer>().sharedMaterial = beaconMat;
            }
        }

        private Texture2D BuildMoonTexture(WorldId world)
        {
            int w = 512;
            int h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            // 28 fixed craters in UV space: dark bowl + a thin
            // lighter rim, so the surface reads cratered from orbit
            // as well as from the plain.
            System.Random rng = new System.Random(5150);
            const int craterCount = 28;
            float[] cu = new float[craterCount];
            float[] cv = new float[craterCount];
            float[] cr = new float[craterCount];
            float[] cd = new float[craterCount];
            for (int i = 0; i < craterCount; i++)
            {
                cu[i] = (float)rng.NextDouble();
                cv[i] = (float)rng.NextDouble();
                cr[i] = 0.012f + (float)rng.NextDouble() * 0.03f;
                cd[i] = 0.18f + (float)rng.NextDouble() * 0.22f;
            }
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    // Grey maria / highlands: two octaves of the
                    // same value noise as the planet texture.
                    float n = 0.6f * Noise2(u * 6f, v * 6f)
                        + 0.4f * Noise2(u * 14f + 3.7f, v * 14f + 1.3f);
                    float g = 0.42f + (n - 0.5f) * 0.35f;
                    Color c = world == WorldId.Vossk ? new Color(g * 0.92f, g * 1.06f, g * 0.96f) : new Color(g, g, g * 1.02f);
                    for (int i = 0; i < craterCount; i++)
                    {
                        // Wrap in u so craters crossing the seam
                        // still shade both sides.
                        float du = Mathf.Abs(u - cu[i]);
                        du = Mathf.Min(du, 1f - du);
                        float dv = v - cv[i];
                        float dist = Mathf.Sqrt(du * du + dv * dv);
                        if (dist < cr[i])
                        {
                            c *= 1f - cd[i];
                        }
                        else if (dist < cr[i] * 1.25f)
                        {
                            c *= 1f + cd[i] * 0.5f;
                        }
                    }
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // --- station ---
        // 2026-12-05 build 124: the space station is the real GoF2
        // station mesh (base + emissive + lights_add) with its
        // texture — the Binon station in the Terran homeworld, the
        // Vossk station in the Vossk homeworld. The old code-built
        // station survives as the fallback when ANY station part
        // fails to load, so a missing asset can never leave the
        // player with no station at all.
        //
        // The mesh is unit-baked (largest axis 1.0 m, centred at
        // origin, up +Y — same convention as the staged building
        // OBJs), scaled to StationScale (140 m, the old spine's
        // length) and sunk so its top sits at StationTopLocalY
        // (local y 8). Before build #187 the top sat 2 m inside
        // the coded dock pad; the pad is gone now, so the mesh
        // top is simply the station's crown. The mesh Y comes from
        // mesh.bounds at runtime, so it adapts if the bake changes.
        // The Vossk lights_add fins rise ~50 m above the station
        // top (they are the station's mast/beacon); they pass
        // through the old pad zone as thin additive strips, not
        // solid geometry — see BUILD124_NOTES.md.
        //
        // 2026-12-06 (build #187 — Jesse): the coded dock pad
        // disc (30 m, local y 6..12, top surface Y = 262) and
        // the 8 dock lights are GONE — no round docking mesh.
        // Build #359 (Jesse): the dock point is the transformed
        // bounds centre of the base station mesh
        // (StationMaterials.StationDockPositionFor), not the
        // station root near its crown. The root position
        // (JumpGateSystem.StationPositionFor) and mesh placement
        // do not move. The mesh carries NO collider — same as
        // the old station (AddPart destroys colliders); the
        // player flies through the hull exactly as before, so
        // LEAVE from the centre can never be stuck in geometry.
        private void BuildStation(WorldId world)
        {
            Vector3 s = JumpGateSystem.StationPositionFor(world);
            GameObject root = new GameObject("SpaceStation" + WorldSuffix(world));
            root.transform.position = s;

            // 2026-12-05 (build #160 — Void mothership): the
            // Void station now uses the real GoF2 Void station
            // mesh (station_void.aem + _emissive + _add, with its
            // own void diffuse + glow textures) — it was in
            // STATIONS_1_oap9.zip all along; build #148 only
            // searched the staged tree and wrongly concluded no
            // Void mesh existed, so it re-skinned the Vossk mesh
            // pink. That re-skin is gone. The #124 pattern is
            // otherwise unchanged: 140 m scale, mesh top sunk to
            // local y 8 (2 m inside the dock pad), root position
            // from StationPositionFor (48000, 250, 0), and the
            // code-built station stays the fallback if ANY part
            // fails to load. Named "Zhar'vox" on the radar
            // (RadarScope) and in the DEST/KAHDOR pickers
            // (TargetLockSystem, build #174).
            // NOTE on the Void _add part: unlike the Vossk/Binon
            // lights_add strips, it is a wide glow ring at the
            // station's base (~1,320 m across at 140 m scale)
            // plus a beacon above the crown — that is how GoF2
            // renders it, staged faithfully (see BUILD160_NOTES).
            bool isVoid = world == WorldId.Void || world == WorldId.VoidBoss;
            bool isVossk = world == WorldId.Vossk || world == WorldId.Vossk2;
            bool isMars = world == WorldId.Mars;
            bool isNivelian = world == WorldId.Nivelian || world == WorldId.Nivelian2 || world == WorldId.Uranus; // #377 Uranus reuses NivelianStation
            bool isMidorian = world == WorldId.Midorian || world == WorldId.Midorian2 || world == WorldId.Venus; // #377 Venus reuses MidorianStation
            bool isPirate = world == WorldId.Pirate || world == WorldId.Pirate2;
            bool isOctopod = world == WorldId.Octopod;
            bool isGrey = world == WorldId.Grey || world == WorldId.Mercury; // #377 Mercury reuses GreyStation
            bool isBobolian = world == WorldId.Bobolian || world == WorldId.Jupiter; // #377 Jupiter reuses BobolianStation
            bool isCeti = world == WorldId.Ceti || world == WorldId.Neptune; // #377 Neptune reuses CetiStation (ISS, base-only tolerance)
            bool isLeonid = world == WorldId.Leonid || world == WorldId.Saturn; // #377 Saturn reuses LeonidStation
            bool isOccular = world == WorldId.Occular || world == WorldId.Pluto; // #377 Pluto reuses OccularStation
            bool isOldOnes = world == WorldId.OldOnes;
            bool isKaamo = world == WorldId.Kaamo;
            bool isWater = world == WorldId.Water;
            bool isValkyrie = world == WorldId.Valkyrie;
            // 2026-12-15 (build #390 / v382 — Dune system):
            // reused non-Kaamo source mesh with accent-tinted
            // materials. Build #403 (Jesse): GoF2 planets
            // resolve to their original station faction's
            // mesh (StationMaterials.DuneStationSourceWorldFor)
            // with untinted original materials; Dune/Neox keep
            // the 13-source cycle + accent tint. Never
            // Kaamo/Void/Ceti for any generic planet.
            bool isGeneric = WorldData.IsGenericPlanetWorld(world) && !isValkyrie;
            // 2026-12-12 (build #377 — Sol planet worlds): Sol planets fold
            // into their reused mesh's bool above, so mesh + base/emissive/
            // lights materials + Ceti tolerance all resolve to the source
            // station — sane materials, no crash, no new mesh.
            // 2026-12-08 (build #260): the seven new worlds are
            // named explicitly here so the Binon fallback is a
            // deliberate wiring, not an accidental fall-through —
            // each resolves to "BinonStation" below (unique
            // station meshes are build #265's scope).
            // 2026-12-08 (build #258 — Jesse): Mars uses its OWN
            // Terran station mesh now — the Decimus station (GoF2
            // station 005 terran), NOT Binon. Terran keeps Binon.
            // 2026-12-08 (build #257): the three new worlds get
            // their own GoF2 station meshes too — Nehébru
            // (station_000_nivelian, converted build #265) for
            // Nivelian, Var Hastra (station_078_midorian, converted
            // build #265) for Midorian, and the pirate outpost
            // (station_pirates.aem) for Pirate. The Pirate outpost
            // is dockable here — a deliberate deviation from GoF2,
            // where pirate outposts are undockable (design #257
            // §12.15, open — PROPOSED, not Jesse's decision).
            // 2026-12-08 (build #260): the seven new worlds get NO
            // own station mesh — GoF2 has no station mesh for any
            // minor race (verified in design #260 §5.1: the 234
            // station AEMs carry only terran / nivelian / midorian
            // / vossk / kaamo / pirates / void suffixes), so all
            // seven fall through to the Binon mesh + Binon
            // materials below (the default "BinonStation" branch —
            // no code change needed for the mesh itself). The
            // station DISPLAY name ("<World> Station") is set by
            // the dock-zone Town twin (BuildDockZone) + the
            // TargetLockSystem / RadarScope name owners, not by
            // the mesh. Unique station meshes are build #265's
            // scope — do NOT stage new station meshes in #260.
            // 2026-12-08 (build #264): Kaamo DOES get its own
            // station mesh — the ACTUAL Kaamo Club station from
            // GoF2 (station_kaamo_club.aem, design #264 §5.1),
            // staged as KaamoClubStation (+ _Emissive) under
            // Resources/Stations/ by Worker E. Display name
            // "Kaamo Club" (TargetLockSystem / RadarScope owners).
            // Scale 140 m (standard, StationScaleFor) and dock
            // radius 25 m (standard, DockZoneRadiusFor).
            // MATERIALS FLAG: Kaamo falls through to the Binon
            // materials below (StationMaterials has no
            // KaamoClubStationBase/Emissive entries — that file is
            // outside this build's scope), so the Kaamo Club mesh
            // renders with Binon's diffuse texture until those
            // entries are added. The mesh itself is correct;
            // the texture is the coordinator's follow-up.
            // 2026-12-08 (build #266): Water DOES get its own
            // station mesh — the Coppolite station from GoF2
            // (station_009_terran, design #266 §5.1), staged as
            // CoppoliteStation (+ _Emissive + _LightsAdd) under
            // Resources/Stations/ by Worker E. Display name
            // "Aqua" is proposed (design §5.1, Jesse's call —
            // TargetLockSystem / RadarScope owners). Scale 140 m
            // (standard, StationScaleFor) and dock radius 25 m
            // (standard, DockZoneRadiusFor). All three meshes
            // exist, so the standard three-mesh path applies —
            // no Kaamo-style lights null-tolerance is needed.
            // 2026-12-09 (build #307): the four copies fold into
            // their SOURCE world's bools above (isVossk /
            // isNivelian / isMidorian / isPirate), so the mesh
            // string AND the base / emissive / lights material
            // chains below all resolve to the source world's
            // station — Vossk2 the Vossk station, Nivelian2
            // station_000_nivelian, Midorian2 Var Hastra
            // station_078_midorian, Pirate2 station_pirates.aem.
            // No new station mesh or material in this build.
            // 2026-12-08 (build #265): the seven minor-race worlds
            // DO get their own station meshes now - Octopod gets
            // Emisto (GoF2 station 006 terran), Grey gets Taygete
            // (008 terran), Bobolian gets station 037 terran, Ceti
            // gets the NASA ISS (A) (downloaded, public domain -
            // single OBJ + palette PNG, no emissive / lights_add
            // parts), Leonid gets station 010 terran, Occular gets
            // station 035 terran, Old Ones gets station 036 terran.
            // All seven are staged under Resources/Stations/ as
            // <World>Station (+ _Emissive + _LightsAdd, Ceti base
            // only) with their own materials in StationMaterials.cs.
            // The #260 "no GoF2 mesh for any minor race" claim is
            // superseded - the Terran AEMs ARE usable as stand-ins,
            // and the ISS is the one downloaded mesh (design #265
            // sections 1-2). Nivelian / Midorian / Water keep the
            // meshes #257 / #266 already wired (Nehbru, Var Hastra,
            // Coppolite); Pirate and Kaamo are untouched.
            // Build #359: one mesh-resource owner, shared with
            // StationDockPositionFor's bounds-centre calculation.
            string station = StationMaterials.StationMeshResourceFor(world);
            Mesh baseMesh = Resources.Load<Mesh>("Stations/" + station);
            Mesh emissiveMesh = Resources.Load<Mesh>("Stations/" + station + "_Emissive");
            // 2026-12-08 (build #300 — Kaamo Club animated casino
            // lights, Jesse): Kaamo's _LightsAdd mesh is staged NOW
            // (fx_anim_add-derived), but it is DELIBERATELY not
            // loaded here — it samples the FX texture, not the diffuse
            // atlas (manifest UVs: u 0-1 / v 0.002-1.684 on the fx
            // texture), so the standard diffuse lights path would
            // render hull-panel colours at the fx UVs. It is wired
            // through the dedicated FX pass below instead. The
            // standard lights slot stays null for Kaamo.
            Mesh lightsMesh = isKaamo ? null : Resources.Load<Mesh>("Stations/" + station + "_LightsAdd");
            // 2026-12-08 (build #264 — Kaamo): the Kaamo Club has
            // NO diffuse lights_add file (GoF2 ships base + emissive
            // + an fx_anim set instead — design #264 §5.1), so the
            // gate is NULL-TOLERANT for Kaamo only: base + emissive
            // suffice, and the lights sub-mesh is skipped when null
            // (AddMeshPart already no-ops on a null mesh). Every
            // other world still requires all three meshes.
            // 2026-12-08 (build #300 — Jesse): the fx_anim set IS
            // now staged and wired through the dedicated FX pass
            // below (own fx texture + material) — the null-tolerance
            // here is unchanged, it just no longer means "no lights
            // at all": Kaamo's lights live in the FX pass now.
            // 2026-12-08 (build #265): the gate is null-tolerant
            // for Ceti too - the NASA ISS stages base ONLY (single
            // OBJ + palette PNG, no emissive / lights_add parts),
            // so base alone suffices for Ceti and both missing
            // sub-meshes are skipped by AddMeshPart's null no-op.
            bool stationReady = baseMesh != null && (emissiveMesh != null || isCeti)
                && (lightsMesh != null || isKaamo || isCeti);
            if (stationReady)
            {
                // 2026-12-06 (build #189): per-world scale — 700 m
                // for the Void station, 140 m everywhere else. The
                // sink formula is unchanged (the crown stays at
                // local y 8), so the meshY adapts with the scale.
                float stationScale = StationMaterials.StationScaleFor(world);
                float meshY = StationMaterials.StationTopLocalY
                    - baseMesh.bounds.max.y * stationScale;
                GameObject meshRoot = new GameObject("StationMesh");
                meshRoot.transform.SetParent(root.transform, false);
                meshRoot.transform.localPosition = new Vector3(0f, meshY, 0f);
                meshRoot.transform.localScale = Vector3.one * stationScale;
                Material baseMat = isGeneric ? StationMaterials.DuneStationBaseFor(world) : isVoid ? StationMaterials.VoidStationBase : isVossk ? StationMaterials.VosskStationBase : isMars ? StationMaterials.MarsStationBase : isNivelian ? StationMaterials.NivelianStationBase : isMidorian ? StationMaterials.MidorianStationBase : isPirate ? StationMaterials.PirateStationBase : isOctopod ? StationMaterials.OctopodStationBase : isGrey ? StationMaterials.GreyStationBase : isBobolian ? StationMaterials.BobolianStationBase : isCeti ? StationMaterials.CetiStationBase : isLeonid ? StationMaterials.LeonidStationBase : isOccular ? StationMaterials.OccularStationBase : isOldOnes ? StationMaterials.OldOnesStationBase : isKaamo ? StationMaterials.KaamoClubStationBase : isWater ? StationMaterials.CoppoliteStationBase : isValkyrie ? StationMaterials.ValkyrieStationBase : StationMaterials.BinonStationBase;
                // 2026-12-08 (build #265): Ceti has NO emissive /
                // lights_add meshes (ISS is base-only), so it falls
                // through to the Binon materials below on both
                // ternaries - the materials are never applied, since
                // AddMeshPart no-ops on the null meshes.
                Material emissiveMat = isGeneric ? StationMaterials.DuneStationEmissiveFor(world) : isVoid ? StationMaterials.VoidStationEmissive : isVossk ? StationMaterials.VosskStationEmissive : isMars ? StationMaterials.MarsStationEmissive : isNivelian ? StationMaterials.NivelianStationEmissive : isMidorian ? StationMaterials.MidorianStationEmissive : isPirate ? StationMaterials.PirateStationEmissive : isOctopod ? StationMaterials.OctopodStationEmissive : isGrey ? StationMaterials.GreyStationEmissive : isBobolian ? StationMaterials.BobolianStationEmissive : isLeonid ? StationMaterials.LeonidStationEmissive : isOccular ? StationMaterials.OccularStationEmissive : isOldOnes ? StationMaterials.OldOnesStationEmissive : isKaamo ? StationMaterials.KaamoClubStationEmissive : isWater ? StationMaterials.CoppoliteStationEmissive : isValkyrie ? StationMaterials.ValkyrieStationEmissive : StationMaterials.BinonStationEmissive;
                Material lightsMat = isGeneric ? StationMaterials.DuneStationLightsFor(world) : isVoid ? StationMaterials.VoidStationLights : isVossk ? StationMaterials.VosskStationLights : isMars ? StationMaterials.MarsStationLights : isNivelian ? StationMaterials.NivelianStationLights : isMidorian ? StationMaterials.MidorianStationLights : isPirate ? StationMaterials.PirateStationLights : isOctopod ? StationMaterials.OctopodStationLights : isGrey ? StationMaterials.GreyStationLights : isBobolian ? StationMaterials.BobolianStationLights : isLeonid ? StationMaterials.LeonidStationLights : isOccular ? StationMaterials.OccularStationLights : isOldOnes ? StationMaterials.OldOnesStationLights : isKaamo ? StationMaterials.KaamoClubStationLights : isWater ? StationMaterials.CoppoliteStationLights : isValkyrie ? StationMaterials.ValkyrieStationLights : StationMaterials.BinonStationLights;
                AddMeshPart(meshRoot.transform, baseMesh, baseMat, "StationBase");
                AddMeshPart(meshRoot.transform, emissiveMesh, emissiveMat, "StationEmissive");
                AddMeshPart(meshRoot.transform, lightsMesh, lightsMat, "StationLights");
                // 2026-12-08 (build #300 — Kaamo Club animated casino
                // lights, Jesse): the dedicated FX pass for Kaamo only.
                // The four fx meshes sample tex_player_station_fx
                // (KaamoClubStation_fx.png), NOT the diffuse atlas —
                // so they are added here with the FX materials, never
                // through the standard lights path above (the standard
                // lights slot is null for Kaamo by design; the
                // fx_anim_add-derived LightsAdd mesh would sample
                // hull-panel colours at the fx UVs there). FxAnim +
                // FxAnimEmissive + LightsAdd are additive glow (same
                // recipe as Lights, fx texture); FxAnimAlpha is
                // alpha-blended (the fx texture carries real alpha in
                // its UV region). All four share the base mesh's
                // unit-bake transform, so they align exactly. Rendered
                // STATICALLY: the codebase has no UV-scroll /
                // animated-texture pattern, so the neon does not
                // animate yet — that is a follow-up, not this build.
                if (isKaamo)
                {
                    AddMeshPart(meshRoot.transform, Resources.Load<Mesh>("Stations/KaamoClubStation_FxAnim"), StationMaterials.KaamoClubStationFx, "StationFxAnim");
                    AddMeshPart(meshRoot.transform, Resources.Load<Mesh>("Stations/KaamoClubStation_FxAnimEmissive"), StationMaterials.KaamoClubStationFx, "StationFxAnimEmissive");
                    AddMeshPart(meshRoot.transform, Resources.Load<Mesh>("Stations/KaamoClubStation_LightsAdd"), StationMaterials.KaamoClubStationFx, "StationFxLights");
                    AddMeshPart(meshRoot.transform, Resources.Load<Mesh>("Stations/KaamoClubStation_FxAnimAlpha"), StationMaterials.KaamoClubStationFxAlpha, "StationFxAnimAlpha");
                }
            }
            else
            {
                Debug.LogWarning("[SpaceEnvironment] GoF2 station mesh missing for " + world + " — falling back to the code-built station.");
                BuildCodeStation(root.transform, world);
                // 2026-12-06 (build #189): the fallback is built at
                // 140 m absolute sizes — scale the root for the Void
                // world so a missing Void mesh still leaves a 700 m
                // station under the 125 m dock zone.
                if (world == WorldId.Void)
                {
                    root.transform.localScale = Vector3.one * StationMaterials.VoidStationScaleMultiplier;
                }
            }

            // 2026-12-06 (build #187 — Jesse): NO dock pad here
            // any more. The coded 30 m DockPad disc (top Y 262)
            // and its 8 dock lights are removed. Build #359:
            // ships dock at the base mesh's bounds centre
            // (BuildDockZone via StationDockPositionFor). The
            // station mesh top stays sunk to local y 8 as before;
            // the mesh itself is untouched.
        }

        private static void AddMeshPart(Transform parent, Mesh mesh, Material mat, string name)
        {
            if (mesh == null || mat == null)
            {
                return;
            }
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            MeshFilter filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
        }

        // The pre-124 code-built station (spine / hub / dock arms /
        // solar arrays / command tower / window strips). Kept as the
        // fallback when the GoF2 station mesh fails to load — the
        // geometry and materials are exactly as BuildStation built
        // them before. 2026-12-06 (build #187): the coded dock pad
        // + dock lights are gone from both paths. Build #359:
        // the fallback dock point is this code station's bounds
        // centre (StationDockPositionFor), like the mesh path.
        //
        // 2026-12-06 (build #189 — Jesse): the Void station is
        // 5x the size of the other stations — 700 m scale
        // (StationMaterials.StationScaleFor), so the GoF2 Void
        // mesh reads 691 x 1466 x 700 m against the 140 m
        // stations. The crown stays at local y 8 (world Y 258):
        // the sink formula keeps the top at the same height and
        // the station grows down and out — its stalk disappears
        // into the planet 808 m below the surface at the axis.
        // The dock zone grows by the same factor (125 m), so a
        // ship never has to fly to the dead centre of a 700 m
        // station to dock.
        private void BuildCodeStation(Transform root, WorldId world)
        {
            // 2026-11-29 graphics pass: no reflection probes in
            // space either — hull metallic cut 0.6/0.55 -> 0.35/0.3
            // (same black-reading rule as the vehicles), solar panels
            // glossier (0.85) for a GoF2 deep-blue panel sheen.
            Material hull = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.55f, 0.58f, 0.62f), world), 0.35f, 0.65f);
            Material hullDark = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.25f, 0.28f, 0.32f), world), 0.3f, 0.6f);
            Material solar = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.05f, 0.15f, 0.45f), world), 0.25f, 0.85f);
            Material windowMat = WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(1.6f, 1.28f, 0.64f), world), false);

            // Central spine, 140 m long along X.
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, 0f),
                new Vector3(140f, 6f, 6f), hull, "Spine");
            // Central hub — the station's core, 20 m wide.
            AddPart(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f),
                new Vector3(20f, 12f, 20f), hullDark, "Hub");
            // Two dock arms, ±Z from the hub.
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, 25f),
                new Vector3(4f, 4f, 44f), hull, "DockArmNorth");
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, -25f),
                new Vector3(4f, 4f, 44f), hull, "DockArmSouth");
            // Docking pods at the arm ends (the "docked ships" look).
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, 50f),
                new Vector3(10f, 8f, 10f), hullDark, "DockPodNorth");
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 0f, -50f),
                new Vector3(10f, 8f, 10f), hullDark, "DockPodSouth");
            // Solar arrays, 4 wings off the spine.
            AddPart(root, PrimitiveType.Cube, new Vector3(45f, 2f, 18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarNE");
            AddPart(root, PrimitiveType.Cube, new Vector3(45f, 2f, -18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarSE");
            AddPart(root, PrimitiveType.Cube, new Vector3(-45f, 2f, 18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarNW");
            AddPart(root, PrimitiveType.Cube, new Vector3(-45f, 2f, -18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarSW");
            // Command tower on the hub.
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 9f, 0f),
                new Vector3(6f, 6f, 6f), hull, "CommandTower");
            // Warm window strips along the spine (emissive, full-bright).
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 1.5f, 3.1f),
                new Vector3(120f, 0.8f, 0.3f), windowMat, "WindowStripNorth");
            AddPart(root, PrimitiveType.Cube, new Vector3(0f, 1.5f, -3.1f),
                new Vector3(120f, 0.8f, 0.3f), windowMat, "WindowStripSouth");
        }

        private static void AddPart(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, string name)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            UnityEngine.Object.Destroy(part.GetComponent<Collider>());
            part.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // --- return gate + dock zone ---

        private void BuildReturnGate(WorldId world)
        {
            Material discMat;
            JumpGateSystem.BuildGate(JumpGateSystem.ReturnGatePositionFor(world), JumpGateSystem.ReturnGateYaw,
                "JumpGateSpace" + WorldSuffix(world), true, out discMat, world);
            if (discMat != null)
            {
                returnGateDiscMats.Add(discMat);
                returnGateDiscWorlds.Add(world);
            }
        }

        /// <summary>
        /// 2026-12-02 (galaxy map, build 20 — inter-world gate):
        /// this world's end of the inter-world link, built by the
        /// same BuildGate recipe as the return gate (silver torus
        /// r18/tube 3, translucent disc, 4 emissive beacons,
        /// sphere trigger r14) with IsInterWorldGate set, so the
        /// trigger jumps to the other world instead of to the
        /// ground / station side. The Terran ring exists from
        /// startup; the Vossk rings build lazily with the Vossk
        /// world (the jump itself builds Vossk first if the
        /// player reaches the Terran ring before ever travelling).
        /// 2026-12-05 (build #145 — Void homeworld): per-PAIR
        /// now — `world` is the world the ring stands in,
        /// `otherWorld` the world it goes to. The position, yaw
        /// and name all come from the pair helpers, and the
        /// trigger carries the destination (see BuildGate) — so
        /// Vossk's two rings (west to Terran, east to Void) are
        /// distinct objects that cannot be confused. The Void
        /// rings (48800, facing west) are built by BuildVoid
        /// in #148 via BuildInterWorldGate(WorldId.Void,
        /// WorldId.Vossk) and in #172 via
        /// BuildInterWorldGate(WorldId.Void, WorldId.Terran);
        /// the Terran east ring is built by Awake in #172 via
        /// BuildInterWorldGate(WorldId.Terran, WorldId.Void).
        /// </summary>
        // Build #403: the ONE system jumpgate ring. Trigger
        // destination is the gate world itself; JumpGateSystem
        // intercepts it into the previous/next system prompt.
        private void BuildSystemGate(WorldId world)
        {
            long pairKey = ((long)(int)world << 32) | (uint)(int)world;
            if (interWorldGatesBuilt.Contains(pairKey))
            {
                return;
            }
            Material discMat;
            JumpGateSystem.BuildGate(
                JumpGateSystem.SystemGatePositionFor(world),
                JumpGateSystem.SystemGateYawFor(world),
                "SystemJumpGate" + world, false, out discMat,
                world, true, world);
            interWorldGatesBuilt.Add(pairKey);
            if (discMat != null)
            {
                interWorldGateDiscMats.Add(discMat);
                interWorldGateDiscWorlds.Add(world);
            }
        }

        private void BuildInterWorldGate(WorldId world, WorldId otherWorld)
        {
            // Build #403 (Jesse): pair rings removed — ONE
            // system jumpgate per system (BuildSystemGate at
            // the gate planet) replaces every legacy pair ring,
            // including the Kaamo-pointing ones. The call sites
            // stay as no-ops so world builds are unchanged.
            return;
            // Build #390 / v382: ordered-pair dedup (see
            // interWorldGatesBuilt) — BuildDune builds both
            // directions, and a pair shared with an earlier
            // Dune build must not be built twice. The key is
            // added AFTER BuildGate, so a throw stays retryable.
            long pairKey = ((long)(int)world << 32) | (uint)(int)otherWorld;
            if (interWorldGatesBuilt.Contains(pairKey))
            {
                return;
            }
            Material discMat;
            JumpGateSystem.BuildGate(JumpGateSystem.InterWorldGatePositionForPair(world, otherWorld), JumpGateSystem.InterWorldGateYawForPair(world, otherWorld),
                JumpGateSystem.InterWorldGateNameForPair(world, otherWorld), false, out discMat, world, true, otherWorld);
            interWorldGatesBuilt.Add(pairKey);
            if (discMat != null)
            {
                interWorldGateDiscMats.Add(discMat);
                interWorldGateDiscWorlds.Add(world);
            }
        }

        private void Update()
        {
            // Pulse the return gates' discs (own material instances
            // — the ground gates' discs are pulsed by JumpGateSystem).
            // 2026-12-05 (build #152): the shared helper — textured
            // discs pulse near-opaque, plain discs keep the old
            // faint pulse (identical formula, same 1.3 phase).
            // Build #427: only the current world's discs can be
            // on screen — pulsing every disc built so far, every
            // frame, grew with every world visited.
            for (int i = 0; i < returnGateDiscMats.Count; i++)
            {
                if (returnGateDiscWorlds[i] == GameManager.CurrentWorld)
                {
                    JumpGateSystem.PulseGateDisc(returnGateDiscMats[i], returnGateDiscWorlds[i], Time.time, 1.3f);
                }
            }
            // Same pulse for the inter-world rings' discs.
            for (int i = 0; i < interWorldGateDiscMats.Count; i++)
            {
                if (interWorldGateDiscWorlds[i] == GameManager.CurrentWorld)
                {
                    JumpGateSystem.PulseGateDisc(interWorldGateDiscMats[i], interWorldGateDiscWorlds[i], Time.time, 1.3f);
                }
            }
            // Backdrop shells (build #391 follow-up — see
            // UpdateBackdropShells). Run in Update and LateUpdate
            // so the shells are camera-centred before render
            // whichever side of ChaseCamera's LateUpdate this
            // lands on.
            UpdateBackdropShells();
            // Build #404 flicker: host is never hidden, so it
            // is the reliable ground-side enforcer — throttled
            // Reapply collects late-built space roots (shells,
            // discs, planet spheres of worlds built after the
            // funnel) and hides them, every planet. Root scan
            // only; component scan stays throttled inside.
            if (!JumpGateSystem.IsInSpace
                && Time.frameCount - s_groundReapplyFrame >= 120)
            {
                s_groundReapplyFrame = Time.frameCount;
                GroundVisibility.Reapply();
            }
            // Build #379 / v371 piece 1: neighbor-planet sky
            // visibility, label billboards, crosshair lock and
            // the USE travel choice.
            UpdateNeighborPlanets();
            // v640 (Jesse): the Vossk Battleship hull must be
            // visible in Vossk space areas (he could dock but
            // saw no mesh). Re-assert root/renderer visibility
            // about twice a second while in space; ground-side
            // hiding stays with GroundVisibility.
            if (JumpGateSystem.IsInSpace
                && Time.frameCount - s_battleshipVisFrame >= 30)
            {
                s_battleshipVisFrame = Time.frameCount;
                EnsureVosskBattleshipVisible(GameManager.CurrentWorld);
            }
        }

        private void LateUpdate()
        {
            UpdateBackdropShells();
        }

        // Build #391 follow-up (Jesse: black disc in space, and
        // black sky sectors on planets before it): the backdrop
        // shells are a pure direction field, never world geometry.
        // Exactly one world's nebula + star shell is active — the
        // current world's, only while in space and the SHIP is
        // inside that world's zone (NebulaFollowRadius of its
        // station; the ship, not the camera, so the City
        // Destroyer's ~11.9 km chase camera still counts) — and
        // it is centred exactly on the camera, radius inside
        // every far plane, Background queue / ZWrite 0 / ZTest
        // Always. No far-plane cap clipping, no neighbouring
        // world's shell disc inside the Destroyer's ~29 km far
        // plane, no shell over the planet skybox on the ground
        // (forced inactive here too, not only GroundVisibility).
        // Mid-corridor the ship is past every station's follow
        // radius: all shells off, corridor stars on black.
        private void UpdateBackdropShells()
        {
            // backdrop408: NO early return when no shells exist
            // yet — that state must reach the build-on-demand
            // below, or space stays black forever.
            bool show = JumpGateSystem.IsInSpace;
            Vector3 camPos = Vector3.zero;
            WorldId current = GameManager.CurrentWorld;
            if (show)
            {
                if (cachedNebulaCam == null)
                {
                    cachedNebulaCam = Camera.main;
                }
                if (cachedNebulaCam == null)
                {
                    show = false;
                }
                else
                {
                    camPos = cachedNebulaCam.transform.position;
                    GameManager gameManager = GameManager.Instance;
                    Vector3 shipPos = gameManager != null && gameManager.PlayerVehicle != null
                        ? gameManager.PlayerVehicle.transform.position
                        : camPos;
                    // Build #406 (Jesse video: space all black/
                    // glitchy): the shells are camera-centred
                    // direction fields — the 6,000 m ship-zone
                    // test only ever blacked space out when
                    // CurrentWorld and ship position disagreed
                    // or the ship sat past the follow radius.
                    // In space the backdrop now always shows:
                    // the ship-zone world's shells when inside
                    // one, else the current world's. Corridor
                    // transit keeps its sparse-stars look.
                    float followSq = NebulaFollowRadius * NebulaFollowRadius;
                    // v672: the current world's own backdrop
                    // wins when the ship is in its zone - the
                    // first-match scan below could otherwise
                    // show another world's dark shell (Jesse:
                    // Valkyrie space black/purple, not orange).
                    bool currentInZone = (shipPos
                        - JumpGateSystem.StationPositionFor(current))
                        .sqrMagnitude < followSq;
                    // backdrop408: backdrop even in transit — a
                    // stuck InTransit after a wrong-world arrival
                    // must not black space out (Jesse: Mars).
                    show = true;
                    if (!currentInZone)
                    {
                        for (int w = 0; w < nebulaWorlds.Count; w++)
                        {
                            Vector3 ws = JumpGateSystem.StationPositionFor(nebulaWorlds[w]);
                            if ((shipPos - ws).sqrMagnitude < followSq)
                            {
                                current = nebulaWorlds[w];
                                break;
                            }
                        }
                    }
                }
            }
            // Build #408 (Jesse: Saturn->Earth / Valkyrie gate =
            // Mars space black): if the destination world's
            // shells were never built (or built under a stale
            // origin), space rendered pure black. Build them on
            // demand for the current world, and if that still
            // yields nothing, show any built shell — a backdrop
            // in the wrong palette beats black space.
            if (show && !nebulaWorlds.Contains(current))
            {
                BuildStarShell(current);
                BuildNebulaShell(current);
            }
            if (show && !nebulaWorlds.Contains(current) && nebulaWorlds.Count > 0)
            {
                current = nebulaWorlds[0];
            }
            // backdrop408: enforce space clear every frame while
            // in space — transition-only ApplySpaceRendering can
            // be undone by a repaint/restore race on a wrong-
            // world arrival, leaving black behind the shells.
            if (show && cachedNebulaCam != null)
            {
                cachedNebulaCam.clearFlags = CameraClearFlags.SolidColor;
                // v672: Valkyrie clear = orange, Supernova
                // (Ginoya) clear = reddish orange, matching
                // Jesse's references - the backdrop can
                // never fall back to black there.
                cachedNebulaCam.backgroundColor = current == WorldId.StrangerThings
                    ? new Color(0.045f, 0.004f, 0.006f)
                    : current == WorldId.Valkyrie
                    ? new Color(0.42f, 0.13f, 0.025f)
                    : current == WorldId.Mars
                    ? new Color(0.10f, 0.04f, 0.02f)
                    : Gof2Data.IsGinoyaWorld(current)
                    ? new Color(0.30f, 0.065f, 0.012f)
                    : new Color(0.01f, 0.03f, 0.07f);
                if (RenderSettings.skybox != null)
                {
                    RenderSettings.skybox = null;
                }
                if (RenderSettings.fog)
                {
                    RenderSettings.fog = false;
                }
            }
            // Build #427: this runs in Update AND LateUpdate; the
            // full scan over every shell built so far now runs
            // only when the shown world/show state changes, when
            // the active shell is missing (built on demand above),
            // or every 120 frames — the periodic pass keeps the
            // self-heal against GroundVisibility disabling shell
            // renderers / deactivating shells. Between scans only
            // the cached active pair is camera-centred.
            bool rescan = !backdropAppliedValid
                || backdropAppliedShow != show
                || backdropAppliedWorld != current
                || (show && (activeNebulaShell == null
                    || activeStarShell == null))
                || Time.frameCount - backdropAppliedFrame >= 120;
            if (rescan)
            {
                backdropAppliedValid = true;
                backdropAppliedShow = show;
                backdropAppliedWorld = current;
                backdropAppliedFrame = Time.frameCount;
                activeNebulaShell = null;
                activeStarShell = null;
                for (int i = 0; i < nebulaShells.Count; i++)
                {
                    bool active = show && nebulaWorlds[i] == current;
                    if (nebulaShells[i].gameObject.activeSelf != active)
                    {
                        nebulaShells[i].gameObject.SetActive(active);
                    }
                    if (active)
                    {
                        // v675: GroundVisibility can disable the
                        // renderer while activeSelf stays true;
                        // re-enable on every rescan or the sky
                        // stays a solid clear colour.
                        EnableShellRenderers408(nebulaShells[i]);
                    }
                    if (active)
                    {
                        activeNebulaShell = nebulaShells[i];
                    }
                }
                for (int i = 0; i < starShells.Count; i++)
                {
                    bool active = show && starWorlds[i] == current;
                    if (starShells[i].gameObject.activeSelf != active)
                    {
                        starShells[i].gameObject.SetActive(active);
                        if (active)
                        {
                            EnableShellRenderers408(starShells[i]);
                        }
                    }
                    if (active)
                    {
                        activeStarShell = starShells[i];
                    }
                }
            }
            if (show && activeNebulaShell != null)
            {
                activeNebulaShell.position = camPos;
            }
            if (show && activeStarShell != null)
            {
                activeStarShell.position = camPos;
            }
            UpdateGinoyaSupernova(show && Gof2Data.IsGinoyaWorld(current), camPos);
        }

        // Build #416 (Jesse: "Use that image for the supernova
        // sun in the Ginoya system and make the surrounding
        // space look like it's on fire"): his yellow-sun image
        // (Resources/GinoyaSupernova, brightness-alpha feathered
        // so no rectangle edge) hangs huge in Ginoya space as a
        // camera-centred backdrop billboard, with an ember field
        // all around and the hotter nebula palette above.
        // Background queue / ZWrite 0 / ZTest Always like the
        // shells: every ship, station and planet paints over it.
        // Direction fixed in world space, so it is a place in
        // the sky you turn toward, not glued to the view.
        private static readonly Vector3 GinoyaSupernovaDir =
            new Vector3(-0.52f, 0.34f, -0.78f).normalized;

        private void UpdateGinoyaSupernova(bool active, Vector3 camPos)
        {
            if (active && ginoyaSupernovaRoot == null)
            {
                BuildGinoyaSupernova();
            }
            if (ginoyaSupernovaRoot == null)
            {
                return;
            }
            if (ginoyaSupernovaRoot.gameObject.activeSelf != active)
            {
                ginoyaSupernovaRoot.gameObject.SetActive(active);
                if (active)
                {
                    EnableShellRenderers408(ginoyaSupernovaRoot);
                }
            }
            if (!active)
            {
                return;
            }
            ginoyaSupernovaRoot.position = camPos;
            if (ginoyaSupernovaSun != null)
            {
                ginoyaSupernovaSun.position =
                    camPos + GinoyaSupernovaDir * 2100f;
                ginoyaSupernovaSun.rotation =
                    Quaternion.LookRotation(-GinoyaSupernovaDir);
                float pulse = 1f + 0.02f * Mathf.Sin(Time.time * 0.7f);
                ginoyaSupernovaSun.localScale =
                    new Vector3(1250f * pulse, 703f * pulse, 1f);
            }
            if (ginoyaEmberMat != null)
            {
                float flicker = 0.75f + 0.25f * Mathf.Sin(Time.time * 2.3f)
                    * Mathf.Sin(Time.time * 0.9f + 1.7f);
                ginoyaEmberMat.SetColor("_BaseColor",
                    new Color(1f, 0.55f, 0.16f, 0.45f * flicker));
            }
        }

        private void BuildGinoyaSupernova()
        {
            GameObject root = new GameObject("GinoyaSupernova");
            root.transform.SetParent(transform, false);
            ginoyaSupernovaRoot = root.transform;

            // The sun image billboard (unit quad, scaled in
            // UpdateGinoyaSupernova; UVs upright).
            Texture2D tex = Resources.Load<Texture2D>("GinoyaSupernova");
            if (tex != null)
            {
                GameObject sun = new GameObject("SupernovaSun");
                sun.transform.SetParent(root.transform, false);
                Mesh mesh = new Mesh();
                mesh.name = "SupernovaSunQuad";
                mesh.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
                };
                mesh.uv = new[]
                {
                    new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(1f, 1f), new Vector2(0f, 1f),
                };
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                mesh.RecalculateBounds();
                MeshFilter mf = sun.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                MeshRenderer mr = sun.AddComponent<MeshRenderer>();
                Material mat = JumpGateSystem.MakeTransparentUnlit(Color.white);
                if (mat != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                    mat.SetInt("_ZWrite", 0);
                    mat.SetInt("_ZTest",
                        (int)UnityEngine.Rendering.CompareFunction.Always);
                    mat.renderQueue =
                        (int)UnityEngine.Rendering.RenderQueue.Background + 5;
                }
                mr.sharedMaterial = mat;
                mr.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                ginoyaSupernovaSun = sun.transform;
            }
            else
            {
                Debug.LogWarning("[SpaceEnvironment] GinoyaSupernova "
                    + "texture missing; sun billboard skipped.");
            }

            // Ember field: one combined mesh of glowing motes on
            // a sphere around the camera — space on fire in
            // every direction, not just toward the sun.
            const int count = 320;
            Vector3[] verts = new Vector3[count * 4];
            int[] tris = new int[count * 6];
            System.Random rng = new System.Random(41619);
            for (int i = 0; i < count; i++)
            {
                Vector3 dir;
                do
                {
                    dir = new Vector3(
                        (float)rng.NextDouble() * 2f - 1f,
                        (float)rng.NextDouble() * 2f - 1f,
                        (float)rng.NextDouble() * 2f - 1f);
                } while (dir.sqrMagnitude > 1f || dir.sqrMagnitude < 0.01f);
                dir.Normalize();
                Vector3 centre = dir * 2250f;
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                if (right.sqrMagnitude < 0.01f)
                {
                    right = Vector3.right;
                }
                right.Normalize();
                Vector3 up = Vector3.Cross(dir, right).normalized;
                float half = 3f + (float)rng.NextDouble() * 9f;
                int v = i * 4;
                verts[v] = centre - right * half - up * half;
                verts[v + 1] = centre + right * half - up * half;
                verts[v + 2] = centre + right * half + up * half;
                verts[v + 3] = centre - right * half + up * half;
                int t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            Mesh emberMesh = new Mesh();
            emberMesh.name = "GinoyaEmbers";
            emberMesh.vertices = verts;
            emberMesh.triangles = tris;
            emberMesh.RecalculateBounds();
            GameObject embers = new GameObject("GinoyaEmbers");
            embers.transform.SetParent(root.transform, false);
            MeshFilter emf = embers.AddComponent<MeshFilter>();
            emf.sharedMesh = emberMesh;
            MeshRenderer emr = embers.AddComponent<MeshRenderer>();
            ginoyaEmberMat = JumpGateSystem.MakeTransparentUnlit(
                new Color(1f, 0.55f, 0.16f, 0.45f));
            if (ginoyaEmberMat != null)
            {
                ginoyaEmberMat.SetInt("_Cull",
                    (int)UnityEngine.Rendering.CullMode.Off);
                ginoyaEmberMat.SetInt("_ZWrite", 0);
                ginoyaEmberMat.SetInt("_ZTest",
                    (int)UnityEngine.Rendering.CompareFunction.Always);
                ginoyaEmberMat.renderQueue =
                    (int)UnityEngine.Rendering.RenderQueue.Background + 6;
            }
            emr.sharedMaterial = ginoyaEmberMat;
            emr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            emr.receiveShadows = false;
            root.SetActive(false);
        }

        // backdrop408: GroundVisibility disables shell renderers
        // on the ground; re-activating the GameObject alone can
        // leave an active-but-invisible shell (black space) when
        // the space funnel was skipped on a wrong arrival.
        private static void EnableShellRenderers408(Transform shell)
        {
            Renderer[] rends = shell.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null && !rends[i].enabled)
                {
                    rends[i].enabled = true;
                }
            }
        }

        /// <summary>
        /// Build #379 / v371 piece 1 (Jesse): the neighbor-planet
        /// lock + travel choice, GoF2-style. A neighbor planet
        /// crossing the crosshair (the manual-aim point while
        /// TARGET aim is on — the auto-target / asteroid-mining
        /// aim definition) locks by itself, label turning gold,
        /// with hysteresis so the lock holds while the player
        /// turns a little past the disc. While locked the prompt
        /// offers the travel choice — "Press USE to fly there" —
        /// and USE starts the planet approach flight (build #381
        /// / v373 piece B, Jesse: NOT the jumpgate): the ship
        /// turns onto the disc, accelerates straight at it while
        /// it grows, then the destination planet's space loads
        /// behind the loading screen and the ship arrives
        /// free-flying at that world's space-arrival point. The
        /// destination world lazy-builds inside that load,
        /// exactly as a manual ring flight does; no ring is
        /// flown to, through, or arrived at.
        ///
        /// USE is a single-consume edge shared with GarageZone,
        /// DialogueUI and AsteroidMining, so it is read ONLY
        /// when it could be ours (AsteroidMining's pattern): a
        /// planet locked and armed (0.6 s of steady lock), the
        /// player flying in space, no dialogue / garage / pause,
        /// no galaxy trip already armed, clear of the station
        /// and moon dock zones, and no drillable asteroid under
        /// the crosshair. Anywhere else the press is never
        /// stolen. No new HUD button is added (the button rule:
        /// no button may cover another — the contextual USE
        /// prompt is the existing pattern for this).
        /// </summary>
        private void UpdateNeighborPlanets()
        {
            // Build #391 / v383: no early-out on an empty neighbor
            // sky — the planet beneath locks/descends in every
            // world's space, neighbours or not.
            bool inSpace = JumpGateSystem.IsInSpace;
            WorldId current = GameManager.CurrentWorld;
            if (inSpace)
            {
                // Build #404: same stale-CurrentWorld guard as
                // the backdrop shells — neighbor planets of the
                // world the ship is actually in stay visible.
                GameManager gm404 = GameManager.Instance;
                if (gm404 != null && gm404.PlayerVehicle != null)
                {
                    Vector3 ship404 = gm404.PlayerVehicle.transform.position;
                    float followSq404 = NebulaFollowRadius * NebulaFollowRadius;
                    Vector3 curStation404 = JumpGateSystem.StationPositionFor(current);
                    if ((ship404 - curStation404).sqrMagnitude >= followSq404)
                    {
                        foreach (System.Collections.Generic.KeyValuePair<WorldId, GameObject> e404 in neighborRoots)
                        {
                            Vector3 ws404 = JumpGateSystem.StationPositionFor(e404.Key);
                            if ((ship404 - ws404).sqrMagnitude < followSq404)
                            {
                                current = e404.Key;
                                break;
                            }
                        }
                    }
                }
            }
            // Build #427: root toggling cached like the backdrop
            // shells — full dictionary scan only on host/space
            // change or every 120 frames (self-heal).
            if (!neighborRootAppliedValid
                || neighborRootAppliedInSpace != inSpace
                || neighborRootAppliedWorld != current
                || Time.frameCount - neighborRootAppliedFrame >= 120)
            {
                neighborRootAppliedValid = true;
                neighborRootAppliedInSpace = inSpace;
                neighborRootAppliedWorld = current;
                neighborRootAppliedFrame = Time.frameCount;
                foreach (System.Collections.Generic.KeyValuePair<WorldId, GameObject> entry
                    in neighborRoots)
                {
                    bool show = inSpace && entry.Key == current;
                    if (entry.Value != null && entry.Value.activeSelf != show)
                    {
                        entry.Value.SetActive(show);
                    }
                }
            }
            // Build #427: cache this host's bodies for the three
            // per-frame loops below.
            if (neighborCacheWorld != current
                || neighborCacheCount != neighborBodies.Count)
            {
                neighborCacheWorld = current;
                neighborCacheCount = neighborBodies.Count;
                currentNeighborBodies.Clear();
                for (int i = 0; i < neighborBodies.Count; i++)
                {
                    if (neighborBodies[i].Host == current)
                    {
                        currentNeighborBodies.Add(neighborBodies[i]);
                    }
                }
            }
            if (!inSpace)
            {
                // Build #391 / v383: a home descent that reached
                // Loading has ARRIVED when the sky loads (space
                // flag off) — finish it (and resume any DEST/
                // Khador route) instead of cancelling it.
                if (planetApproachPhase == PlanetApproachPhase.Loading
                    && planetApproachBody != null
                    && planetApproachBody.IsHomePlanet)
                {
                    FinishPlanetApproach();
                    return;
                }
                // Build #381 / v373 piece B: leaving space by any
                // other path ends a running approach (disc
                // restored, lock cleared, no toast — whatever
                // moved the ship owns the screen).
                if (planetApproachPhase != PlanetApproachPhase.None)
                {
                    CancelPlanetApproach(false, false);
                }
                ClearNeighborLock();
                return;
            }
            Camera cam = Camera.main;
            if (cam == null)
            {
                if (planetApproachPhase != PlanetApproachPhase.None)
                {
                    CancelPlanetApproach(false, false);
                }
                ClearNeighborLock();
                return;
            }
            // Billboard this sky's labels (yaw only — the
            // StuntGate pattern; the labels sit above their
            // discs and read from any approach in the box).
            // Build 372 (Jesse): labels read mirrored — a
            // TextMesh's readable face is its -Z side (text
            // reads left-to-right viewed from -Z, like a Quad),
            // so +Z must point AWAY from the camera. The old
            // yaw pointed +Z at the camera, showing the back
            // of the text. +180 turns the readable face to us.
            for (int i = 0; i < currentNeighborBodies.Count; i++)
            {
                NeighborBody body = currentNeighborBodies[i];
                if (body.Label == null)
                {
                    continue;
                }
                Vector3 toCam = cam.transform.position
                    - body.Label.transform.position;
                // Build #406: full billboard on camera up —
                // the yaw-only label stayed world-up, so a
                // rolled ship read Mars/Saturn upside down.
                // TextMesh reads from -Z: +Z away from camera,
                // up = camera up, upright on screen at any roll.
                if (toCam.sqrMagnitude > 0.01f)
                {
                    body.Label.transform.rotation = Quaternion.LookRotation(
                        -toCam.normalized, cam.transform.up);
                }
                // Build #392 (Jesse): hold the label's apparent
                // size at the 5x station view. Closing on the
                // disc (box edge ~1,640 m out, or the approach
                // flight) shrinks the world label in step with
                // distance so it never balloons over the
                // screen; backing to the far side of the box
                // grows it up to 1.25x so it stays readable.
                // The offset rides the (possibly approach-
                // grown) disc top at the compensated size.
                float camDist = toCam.magnitude;
                float distScale = Mathf.Clamp(
                    camDist / NeighborDistance, 0.35f, 1f);
                body.LabelScale = body.LabelFitScale * distScale;
                body.Label.transform.localScale =
                    Vector3.one * body.LabelScale;
                body.Label.transform.position = body.Center
                    + Vector3.up * (body.Radius * body.DiscScale
                        + (NeighborLabelGap + body.LabelHalfHeight)
                            * body.LabelScale);
            }

            // Build #406 (Jesse): the jumpgate symbol stays
            // centred on the gate planet's disc face — on the
            // near surface toward the camera, billboarded, at
            // a fixed fraction of the (possibly approach-
            // grown) disc radius.
            for (int i = 0; i < currentNeighborBodies.Count; i++)
            {
                NeighborBody body = currentNeighborBodies[i];
                if (body.GateMarkerTransform == null)
                {
                    continue;
                }
                Vector3 toCam = cam.transform.position - body.Center;
                if (toCam.sqrMagnitude < 0.01f)
                {
                    continue;
                }
                Vector3 dir = toCam.normalized;
                body.GateMarkerTransform.position = body.Center
                    + dir * body.Radius * body.DiscScale * 1.03f;
                body.GateMarkerTransform.rotation =
                    Quaternion.LookRotation(dir, cam.transform.up);
                body.GateMarkerTransform.localScale = Vector3.one
                    * body.Radius * body.DiscScale
                    * GateMarkerRadiusFraction;
            }

            // Build #381 / v373 piece B: a running approach owns
            // the lock — no crosshair re-aim, no prompt, no second
            // USE read until it lands, cancels, or is superseded.
            // (Pause freezes its timers with Time.deltaTime; the
            // clear-lock guard below must not kill it.)
            if (planetApproachPhase != PlanetApproachPhase.None)
            {
                UpdatePlanetApproach(current);
                return;
            }

            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null
                ? gameManager.PlayerVehicle : null;
            if (vehicle == null || !vehicle.IsFlying || vehicle.Health <= 0f
                || DialogueUI.IsDialogueOpen
                || (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                || (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
                || TargetLockSystem.ActiveGalaxyTripTarget.HasValue)
            {
                ClearNeighborLock();
                return;
            }

            Vector2 aimViewport = MobileControls.ManualAimOn
                ? MobileControls.ManualAimViewport
                : new Vector2(0.5f, 0.5f);
            Ray ray = cam.ViewportPointToRay(
                new Vector3(aimViewport.x, aimViewport.y, 0f));

            NeighborBody candidate = null;
            float candidateAngle = float.MaxValue;
            float lockedAngle = float.MaxValue;
            float lockedBreakAngle = 0f;
            for (int i = 0; i < currentNeighborBodies.Count; i++)
            {
                NeighborBody body = currentNeighborBodies[i];
                Vector3 toBody = body.Center - ray.origin;
                float distance = toBody.magnitude;
                float angle = Vector3.Angle(ray.direction, toBody);
                // Acquire on the disc itself (its angular radius
                // from here) plus a small margin; break well
                // past it, so the lock is steady in a turn.
                float acquireAngle = Mathf.Atan(body.Radius / distance)
                    * Mathf.Rad2Deg + 4f;
                if (body.IsHomePlanet)
                {
                    // Build #391 / v383: the planet beneath fills
                    // the whole lower view (angular radius ~50
                    // deg) — acquiring on the full disc would
                    // lock it on any downward glance and fight
                    // neighbour locks. Aim within 35 deg of its
                    // centre (roughly straight down) to lock;
                    // the break angle below still holds it wide.
                    acquireAngle = 35f;
                }
                if (body == lockedNeighbor)
                {
                    lockedAngle = angle;
                    // Build 372: much wider break — the v371 lock
                    // dropped and re-armed while Jesse turned
                    // toward the huge disc (centre off-screen).
                    lockedBreakAngle = body.IsHomePlanet
                        ? 55f
                        : Mathf.Max(acquireAngle * 2.2f + 8f, 28f);
                }
                if (angle <= acquireAngle && angle < candidateAngle)
                {
                    candidate = body;
                    candidateAngle = angle;
                }
            }
            // Keep the held lock while it is inside its break
            // angle, unless another planet is centred far more
            // squarely (a deliberate re-aim switches the lock).
            NeighborBody next = candidate;
            if (buttonLockedNeighbor && lockedNeighbor != null
                && lockedNeighbor.Host == current
                && (candidate == null || candidate == lockedNeighbor
                    || candidateAngle > 3f))
            {
                // LOCK-button lock holds without crosshair aim;
                // only a dead-centre aim at another planet
                // (<=3 deg) deliberately switches to it.
                next = lockedNeighbor;
            }
            else if (lockedNeighbor != null && lockedNeighbor.Host == current
                && lockedAngle <= lockedBreakAngle
                && (candidate == null || candidate == lockedNeighbor
                    || candidateAngle > lockedAngle * 0.5f))
            {
                next = lockedNeighbor;
            }
            if (next != lockedNeighbor)
            {
                SetNeighborLock(next);
            }
            if (lockedNeighbor == null)
            {
                neighborPrompt = null;
                return;
            }

            bool armed = Time.time - neighborLockSince
                >= NeighborLockArmSeconds;
            bool dockClear = IsClearOfDockZones(vehicle.transform.position, current);
            bool rockAimed = IsDrillableRockAimed(ray, vehicle.transform.position);
            if (!armed)
            {
                ShowNeighborPrompt("TARGET — " + lockedNeighbor.Name + " — locking…");
                return;
            }
            if (!dockClear)
            {
                ShowNeighborPrompt("TARGET — " + lockedNeighbor.Name
                    + " — clear the dock to travel");
                return;
            }
            if (rockAimed)
            {
                // The mining prompt owns this aim; do not fight
                // it for the toast or the USE press.
                neighborPrompt = null;
                return;
            }
            ShowNeighborPrompt(lockedNeighbor.IsHomePlanet
                ? "TARGET — " + lockedNeighbor.Name
                    + " (planet below) — Press USE to fly down"
                : "TARGET — " + lockedNeighbor.Name
                    + " (" + lockedNeighbor.SystemName
                    + ") — Press USE to fly there");
            if (InputProvider.InteractPressed)
            {
                TravelToNeighbor(lockedNeighbor, current);
            }
        }

        private void SetNeighborLock(NeighborBody body,
            bool fromButton = false)
        {
            if (lockedNeighbor != null && lockedNeighbor.Label != null)
            {
                lockedNeighbor.Label.color = Color.white;
            }
            if (body == null && lockedNeighbor != null)
            {
                lastNeighborBody = lockedNeighbor;
                lastNeighborLockSince = neighborLockSince;
                lastNeighborLostTime = Time.time;
            }
            lockedNeighbor = body;
            buttonLockedNeighbor = fromButton && body != null;
            // Reacquire grace: same planet back inside the
            // window keeps its original lock start (already
            // armed), instead of restarting "locking...".
            neighborLockSince = body != null
                && body == lastNeighborBody
                && Time.time - lastNeighborLostTime
                    <= NeighborReacquireGraceSeconds
                ? lastNeighborLockSince
                : Time.time;
            neighborPrompt = null;
            if (lockedNeighbor != null && lockedNeighbor.Label != null)
            {
                lockedNeighbor.Label.color = new Color(1f, 0.80f, 0.25f, 1f);
            }
            if (body != null)
            {
                // Planet lock takes precedence: drop any NPC /
                // gate lock so TARGET/LOCKED stop flipping
                // between the planet and a ship (v371 video).
                // TargetLockSystem also stands its crosshair
                // auto-acquire down while a planet is locked.
                TargetLockSystem lockSystem = TargetLockSystem.Instance;
                if (lockSystem != null)
                {
                    lockSystem.ClearNpcLockForPlanet();
                }
            }
        }

        private void ClearNeighborLock()
        {
            if (lockedNeighbor != null)
            {
                SetNeighborLock(null);
            }
        }

        private void ShowNeighborPrompt(string text)
        {
            if (Time.time < neighborPromptSuppressUntil)
            {
                return;
            }
            if (text == neighborPrompt
                && Time.time - neighborPromptTime < NeighborPromptRepeatSeconds)
            {
                return;
            }
            neighborPrompt = text;
            neighborPromptTime = Time.time;
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(text, 4f);
            }
        }

        /// <summary>True while the player is clear of every
        /// space dock zone whose USE press means "dock" — the
        /// station dock (its own radius, 125 m at the 5x Void
        /// station) and, in Terran / Vossk, the moon station
        /// pad. Inside one, the planet prompt never reads USE.</summary>
        private static bool IsClearOfDockZones(Vector3 playerPos, WorldId current)
        {
            // Build #398: clearance follows the hull's dock
            // reach, so the planet USE prompt never competes
            // inside a large hull's docking window.
            float stationClear = StationMaterials.DockZoneRadiusFor(current)
                + GarageZone.DockAllowanceForCurrentPlayer() + 15f;
            if (Vector3.Distance(playerPos,
                    StationMaterials.StationDockPositionFor(current))
                <= stationClear)
            {
                return false;
            }
            if (current == WorldId.Terran || current == WorldId.Vossk)
            {
                Vector3 moonPad = MoonCentreFor(current)
                    + new Vector3(0f, MoonTopY, 0f);
                if (Vector3.Distance(playerPos, moonPad)
                    <= WorldData.GarageRadius
                        + GarageZone.DockAllowanceForCurrentPlayer() + 15f)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>True while a drillable asteroid sits under
        /// the aim ray inside drill range — AsteroidMining owns
        /// the USE press then ("Press USE to drill"), so the
        /// planet travel choice stands down.</summary>
        private static bool IsDrillableRockAimed(Ray ray, Vector3 playerPos)
        {
            System.Collections.Generic.List<Asteroid> rocks = Asteroid.All;
            for (int i = 0; i < rocks.Count; i++)
            {
                Asteroid rock = rocks[i];
                if (rock == null || !rock.IsIntact)
                {
                    continue;
                }
                Vector3 toRock = rock.transform.position - playerPos;
                if (toRock.magnitude > AsteroidMining.DrillRange)
                {
                    continue;
                }
                if (Vector3.Angle(ray.direction, rock.transform.position - ray.origin)
                    <= 3f)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Build #381 / v373 piece B (Jesse 2026-12-13): USE on an
        /// armed neighbor lock starts the planet approach flight
        /// — NOT the jumpgate. The old path engaged the DEST
        /// picker's inter-world gate row (autopilot to this
        /// world's ring for the planet, through it, arrival at
        /// the far ring); Jesse's correction is GoF2's own
        /// shape: fly straight at the planet, then its space
        /// loads. The lock is KEPT for the whole flight (gold
        /// label, planet precedence over NPC/gate locks, LOCK
        /// cannot cycle away mid-flight); UpdatePlanetApproach
        /// runs Align -> Approach -> Loading from here. The
        /// autopilot waypoint is the disc centre itself — far
        /// outside the space box, so the flight clamps keep the
        /// ship inside this world's space while it accelerates
        /// at the disc, and the disc growth (SetNeighborDiscScale)
        /// carries the closing read the box cannot. Arrival
        /// radius 5 m is never reached inside the box, so the
        /// autopilot never "arrives" (no arrival stamp, no
        /// auto-dock) — the load at the end of the approach is
        /// the arrival.
        /// </summary>
        private bool TravelToNeighbor(NeighborBody body, WorldId from,
            System.Action onArrived = null, string destinationName = null)
        {
            if (planetApproachPhase != PlanetApproachPhase.None)
            {
                return false;
            }
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null
                ? gameManager.PlayerVehicle : null;
            if (vehicle == null || !vehicle.IsFlying || vehicle.Health <= 0f)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return false;
            }
            planetApproachBody = body;
            planetApproachFrom = from;
            planetApproachOnArrived = onArrived;
            // Build #391 / v383: home descent flies STRAIGHT DOWN
            // from where the ship is — waypoint directly beneath
            // it at the planet centre's height, never diagonally
            // at the centre and never via the return gate.
            planetApproachWaypoint = body.IsHomePlanet
                ? new Vector3(vehicle.transform.position.x,
                    body.Center.y, vehicle.transform.position.z)
                : body.Center;
            planetApproachPhase = PlanetApproachPhase.Align;
            planetApproachPhaseTime = 0f;
            neighborPrompt = null;
            // Align runs as a planet-approach engagement at
            // cruise speed, so the nose can pitch past the
            // general 30° autopilot cap onto the disc above the
            // band and a zero speed slider cannot strand the
            // turn; BeginPlanetApproachAccel re-engages with the
            // real ramp once aligned.
            vehicle.EngagePlanetApproach(planetApproachWaypoint,
                vehicle.Data.TopSpeed * VehicleController.FlyCruiseFraction,
                0.1f);
            if (!vehicle.IsAutopilotActive)
            {
                planetApproachPhase = PlanetApproachPhase.None;
                planetApproachBody = null;
                planetApproachOnArrived = null;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return false;
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(body.IsHomePlanet
                    ? "Flying down to " + body.Name
                        + (string.IsNullOrEmpty(destinationName)
                            ? "" : " — then " + destinationName)
                        + " — stick, STOP or DEST cancels"
                    : "Flying to " + body.Name
                        + " — stick, STOP or DEST cancels", 3.5f);
            }
            return true;
        }

        /// <summary>Build #381 / v373 piece B: one frame of the
        /// planet approach flight. Align turns the nose onto the
        /// disc at cruise; Approach accelerates straight at it
        /// while it grows; Loading waits for the destination
        /// space to load (success = CurrentWorld flipped, failure
        /// = the jump routine ended still in the origin world —
        /// its refusal toast already named the cause). Every
        /// cancel path restores the disc and clears the lock;
        /// only our own autopilot is ever disengaged.</summary>
        private void UpdatePlanetApproach(WorldId current)
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null
                ? gameManager.PlayerVehicle : null;
            NeighborBody body = planetApproachBody;
            if (body == null)
            {
                planetApproachPhase = PlanetApproachPhase.None;
                return;
            }
            if (planetApproachPhase == PlanetApproachPhase.Loading)
            {
                if (body.IsHomePlanet)
                {
                    // Build #391 / v383: same world throughout —
                    // arrival is the sky loading (space flag
                    // off, handled in UpdateNeighborPlanets);
                    // here only a failed load ends the descent.
                    planetApproachPhaseTime += Time.deltaTime;
                    if (!JumpGateSystem.IsJumpInProgress
                        && !JumpGateSystem.IsJumpRoutineActive
                        && planetApproachPhaseTime > 0.5f)
                    {
                        CancelPlanetApproach(true, false);
                    }
                    return;
                }
                if (current == body.World)
                {
                    FinishPlanetApproach();
                    return;
                }
                if (current != planetApproachFrom)
                {
                    // Teleported somewhere else entirely (a load,
                    // a Kahdor jump) — the approach is moot.
                    CancelPlanetApproach(false, false);
                    return;
                }
                planetApproachPhaseTime += Time.deltaTime;
                if (!JumpGateSystem.IsJumpInProgress
                    && !JumpGateSystem.IsJumpRoutineActive
                    && planetApproachPhaseTime > 0.5f)
                {
                    // The destination build / teleport failed and
                    // the routine refused with its own toast; end
                    // the approach cleanly in the origin space.
                    CancelPlanetApproach(true, false);
                }
                return;
            }
            if (current != planetApproachFrom
                || vehicle == null || vehicle.Health <= 0f
                || !vehicle.IsFlying)
            {
                CancelPlanetApproach(true, false);
                return;
            }
            if (DialogueUI.IsDialogueOpen
                || (GarageUI.Instance != null && GarageUI.Instance.IsOpen))
            {
                // A modal owns the ship now (docked mid-approach,
                // a dialogue opened) — end the flight under it.
                CancelPlanetApproach(true, false);
                return;
            }
            MobileControls controls = MobileControls.Instance;
            if (controls != null && controls.IsPickerOpen())
            {
                // DEST / KAHDOR / galaxy map / world map opening
                // cancels the approach before the load (Jesse's
                // cancel set) — the picker then owns the choice,
                // and closing it leaves the ship free-flying.
                CancelPlanetApproach(true, false);
                return;
            }
            // Build #496 (piece 4): a superseding galaxy trip
            // cancels the approach — except the jumpgate
            // route's own leg to its gate planet, which arms
            // that trip itself before starting the approach.
            // Cancelling that leg left the autopilot flying
            // at the disc with no approach to load the gate
            // planet's space, wedging every gate trip that
            // starts on a non-gate planet.
            if (TargetLockSystem.ActiveGalaxyTripTarget.HasValue
                && !TargetLockSystem.IsGateRouteApproachTo(body.World))
            {
                CancelPlanetApproach(false, false);
                return;
            }
            if (!vehicle.IsAutopilotActive)
            {
                // Fresh stick / BRAKE / STOP / FLY / DRIVE /
                // manual-aim input dropped the autopilot (the
                // controller's FreshAutopilotInput, the dodge and
                // manual-aim takeovers, CancelAutopilot) — the
                // player has the ship.
                CancelPlanetApproach(false, true);
                return;
            }
            if ((vehicle.AutopilotTarget - planetApproachWaypoint).sqrMagnitude > 1f)
            {
                // Another engagement superseded the approach
                // (AUTO, a DEST row, DOCK, a mission) — that
                // autopilot owns the ship; never disengage it.
                CancelPlanetApproach(false, false);
                return;
            }
            planetApproachPhaseTime += Time.deltaTime;
            if (planetApproachPhase == PlanetApproachPhase.Align)
            {
                // Home descent aligns on the straight-down
                // waypoint; neighbours on their disc centre.
                Vector3 toBody = (body.IsHomePlanet
                    ? planetApproachWaypoint : body.Center)
                    - vehicle.transform.position;
                float angle = toBody.sqrMagnitude > 0.001f
                    ? Vector3.Angle(vehicle.transform.forward, toBody)
                    : 0f;
                // Build #393: home descent's waypoint is straight
                // down and the autopilot pitch cap is 60 degrees,
                // so the nose can never get closer than 30 degrees
                // to it — the 10-degree threshold was unreachable
                // and every descent burned the full align timeout
                // (worst on the slow-turning City Destroyer).
                // Aligned-enough (<=35 degrees after 1 s of turn)
                // starts the approach; the autopilot keeps
                // steering onto the waypoint throughout it.
                if (angle <= PlanetApproachAlignAngle
                    || (planetApproachPhaseTime >= 1f && angle <= 35f)
                    || planetApproachPhaseTime >= PlanetApproachAlignTimeout)
                {
                    BeginPlanetApproachAccel(vehicle, body);
                }
                return;
            }
            // Approach: grow the disc on the closing curve, then
            // commit to the load.
            float progress = planetApproachDuration > 0f
                ? Mathf.Clamp01(planetApproachPhaseTime / planetApproachDuration)
                : 1f;
            SetNeighborDiscScale(body, PlanetApproachDiscScale(progress));
            if (progress >= 1f)
            {
                planetApproachPhase = PlanetApproachPhase.Loading;
                planetApproachPhaseTime = 0f;
                // Build #391 / v383: home descent loads the sky
                // beneath; neighbours load that world's space.
                bool started = body.IsHomePlanet
                    ? JumpGateSystem.RequestHomeDescent(body.World)
                    : JumpGateSystem.RequestPlanetTravel(body.World);
                if (!started)
                {
                    CancelPlanetApproach(true, true);
                }
            }
        }

        /// <summary>Build #381 / v373 piece B: Align -> Approach.
        /// Duration and peak speed come from how far the ship can
        /// actually fly toward the disc before the space box /
        /// Y band stops it (PlanetApproachWallDistance): a long
        /// run across the box gets a longer, faster approach; a
        /// ship already at the planet-side wall gets the short
        /// form, with the disc growth carrying the close. The
        /// controller ramps speed to the peak over most of the
        /// duration (EngagePlanetApproach), ignoring the speed
        /// slider — a slider at zero must not strand the flight.</summary>
        private void BeginPlanetApproachAccel(VehicleController vehicle, NeighborBody body)
        {
            Vector3 toBody = (body.IsHomePlanet
                ? planetApproachWaypoint : body.Center)
                - vehicle.transform.position;
            Vector3 dir = toBody.sqrMagnitude > 0.001f
                ? toBody.normalized : vehicle.transform.forward;
            float travel = Mathf.Clamp(
                PlanetApproachWallDistance(vehicle.transform.position, dir),
                0f, PlanetApproachMaxTravel);
            planetApproachDuration = Mathf.Clamp(
                PlanetApproachMinDuration + travel / 260f,
                PlanetApproachMinDuration, PlanetApproachMaxDuration);
            float startSpeed = Mathf.Max(vehicle.Speed, 20f);
            planetApproachPeakSpeed = Mathf.Clamp(
                2f * travel / planetApproachDuration - startSpeed,
                90f, PlanetApproachMaxPeakSpeed);
            planetApproachPhase = PlanetApproachPhase.Approach;
            planetApproachPhaseTime = 0f;
            vehicle.EngagePlanetApproach(planetApproachWaypoint,
                planetApproachPeakSpeed, planetApproachDuration * 0.85f);
            if (!vehicle.IsAutopilotActive)
            {
                CancelPlanetApproach(false, true);
            }
        }

        /// <summary>Build #381 / v373 piece B: distance from
        /// <paramref name="pos"/> along <paramref name="dir"/>
        /// to the inset space box / Y band the flight clamps
        /// enforce (60 m inside the walls, 15 m under the
        /// ceiling) — how far the approach can really travel
        /// before the clamp holds the ship. Zero at the wall.</summary>
        private float PlanetApproachWallDistance(Vector3 pos, Vector3 dir)
        {
            float centerX = JumpGateSystem.SpaceCenterXFor(planetApproachFrom);
            float half = JumpGateSystem.SpaceHalfExtent - 60f;
            float minY = JumpGateSystem.SpaceMinYFor(planetApproachFrom) + 10f;
            float maxY = JumpGateSystem.SpaceMaxY - 15f;
            float t = float.MaxValue;
            t = Mathf.Min(t, PlanetApproachAxisExit(pos.x, dir.x, centerX - half, centerX + half));
            t = Mathf.Min(t, PlanetApproachAxisExit(pos.z, dir.z,
                JumpGateSystem.SpaceCenterZ - half, JumpGateSystem.SpaceCenterZ + half));
            t = Mathf.Min(t, PlanetApproachAxisExit(pos.y, dir.y, minY, maxY));
            return t == float.MaxValue ? 0f : Mathf.Max(0f, t);
        }

        private static float PlanetApproachAxisExit(float p, float d, float lo, float hi)
        {
            if (Mathf.Abs(d) < 0.0001f)
            {
                return float.MaxValue;
            }
            float t = d > 0f ? (hi - p) / d : (lo - p) / d;
            return t < 0f ? 0f : t;
        }

        /// <summary>Build #381 / v373 piece B: disc scale at
        /// approach progress — the angular size of a body whose
        /// distance has closed by PlanetApproachCloseFraction,
        /// eased so the growth itself accelerates.</summary>
        private static float PlanetApproachDiscScale(float progress)
        {
            float closed = PlanetApproachCloseFraction
                * Mathf.Pow(Mathf.Clamp01(progress), 1.35f);
            return 1f / (1f - closed);
        }

        /// <summary>Build #381 / v373 piece B: scale a neighbor
        /// body (disc + atmosphere + Saturn ring + label offset)
        /// by <paramref name="scale"/>; scale 1 restores the
        /// built sky exactly. Build #392: the label itself is
        /// distance-compensated in UpdateNeighborPlanets; here
        /// its offset rides the growing disc top at its live
        /// compensated size, clear of the disc.</summary>
        private static void SetNeighborDiscScale(NeighborBody body, float scale)
        {
            if (body == null)
            {
                return;
            }
            body.DiscScale = scale;
            if (body.BodyTransform != null)
            {
                body.BodyTransform.localScale = Vector3.one * body.Radius * scale;
            }
            if (body.AtmoTransform != null)
            {
                body.AtmoTransform.localScale = Vector3.one * body.Radius * 1.05f * scale;
            }
            if (body.RingTransform != null)
            {
                body.RingTransform.localScale = new Vector3(
                    body.Radius * 1.7f * scale,
                    body.Radius * 0.102f * scale,
                    body.Radius * 1.7f * scale);
            }
            if (body.Label != null)
            {
                body.Label.transform.position = body.Center
                    + Vector3.up * (body.Radius * scale
                        + (NeighborLabelGap + body.LabelHalfHeight)
                            * body.LabelScale);
            }
        }

        /// <summary>Build #381 / v373 piece B: end the approach
        /// without travelling — disc restored, lock cleared,
        /// prompt quieted briefly. Disengages the autopilot only
        /// when asked AND it is still flying our waypoint (a
        /// superseding engagement is never touched).</summary>
        private void CancelPlanetApproach(bool disengage, bool toast)
        {
            NeighborBody body = planetApproachBody;
            SetNeighborDiscScale(body, 1f);
            planetApproachPhase = PlanetApproachPhase.None;
            planetApproachBody = null;
            planetApproachPhaseTime = 0f;
            planetApproachOnArrived = null;
            if (disengage)
            {
                GameManager gameManager = GameManager.Instance;
                VehicleController vehicle = gameManager != null
                    ? gameManager.PlayerVehicle : null;
                if (vehicle != null && vehicle.IsAutopilotActive
                    && (vehicle.AutopilotTarget - planetApproachWaypoint).sqrMagnitude <= 1f)
                {
                    vehicle.DisengageAutopilot();
                }
            }
            ClearNeighborLock();
            neighborPrompt = null;
            neighborPromptSuppressUntil = Time.time + 2f;
            if (toast && body != null && HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Approach to " + body.Name
                    + " cancelled — manual control", 2.5f);
            }
        }

        /// <summary>Build #381 / v373 piece B: the destination
        /// space loaded — restore the origin sky's disc (for the
        /// return visit), clear the lock, close any picker opened
        /// during the load, and quiet the prompt so the welcome
        /// toast reads. The teleport already dropped the
        /// autopilot; the ship arrives free-flying.</summary>
        private void FinishPlanetApproach()
        {
            SetNeighborDiscScale(planetApproachBody, 1f);
            planetApproachPhase = PlanetApproachPhase.None;
            planetApproachBody = null;
            planetApproachPhaseTime = 0f;
            System.Action onArrived = planetApproachOnArrived;
            planetApproachOnArrived = null;
            ClearNeighborLock();
            neighborPrompt = null;
            neighborPromptSuppressUntil = Time.time + 2f;
            MobileControls controls = MobileControls.Instance;
            if (controls != null && controls.IsPickerOpen())
            {
                controls.ClosePickers();
            }
            // Build #391 / v383: DEST/Khador route continues now
            // that the sky has loaded (no-op for a plain descent
            // or a neighbour arrival).
            if (onArrived != null)
            {
                onArrived();
            }
        }

        private void BuildDockZone(WorldId world)
        {
            // The station centre IS a garage: same GarageZone
            // trigger as the town garages (INTERACT to open,
            // uniform roster). Build #359 (Jesse): the zone is
            // centred on the base station mesh's transformed
            // bounds centre (StationDockPositionFor), not the
            // station root near the crown and not the old dock
            // pad — no round docking mesh. Because DEST/KAHDOR,
            // AUTO, HUD markers/distances and DOCK all read this
            // live GarageZone, they inherit the centre target.
            // Town = Dusthaven — any town works; the garage UI is
            // identical at every location, and no per-town stock
            // exists. GarageZone creates its own trigger collider
            // (radius = DockZoneRadiusFor(world): 25 m, 125 m for
            // the 5x Void station — build #189) on this
            // GameObject, centred on the station. Vossk: the Vossk
            // twin, so the station shows as "N'arrki"
            // in the lists and docks as the Vossk town.
            // 2026-12-06 (build #174): the Void twin — Town =
            // VoidDusthaven, so the station shows as "Zhar'vox"
            // in the DEST/KAHDOR pickers (TargetLockSystem) and
            // on the radar (RadarScope).
            GameObject zone = new GameObject("StationDockZone" + WorldSuffix(world));
            zone.transform.position = StationMaterials.StationDockPositionFor(world);
            GarageZone gz = zone.AddComponent<GarageZone>();
            // 2026-12-06 (build #189): the Void dock zone is 125 m
            // (25 m x 5) to match the 5x station — the setter
            // updates the live collider (Awake already ran on
            // AddComponent) and Start re-applies it. GarageZone.
            // Radius is what TargetLockSystem reads for the station
            // ArriveRadius, so DEST/KAHDOR/autopilot follow
            // automatically; IsReadyToDock is distance-free in
            // space, so there is no distance there to resize.
            gz.Radius = StationMaterials.DockZoneRadiusFor(world);
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // twin — Town = MarsDusthaven, so the station shows as
            // "Lowell" in the DEST/KAHDOR pickers (TargetLockSystem,
            // build #210) and on the radar (RadarScope).
            // 2026-12-08 (build #257): the new-world twins — the
            // station IS the first town for Nivelian (Nehébru) and
            // Midorian (Var Hastra), so the station shows under its
            // own name. Pirate has no station town (the outpost is
            // not one of the 16 pirate towns), so it twins the first
            // town, Jack Sparrow; the DEST / KAHDOR station name
            // itself ("Pirate Outpost", proposal) is set by the
            // TargetLockSystem proximity case for that town, the
            // same way "Lowell" is set for MarsDusthaven.
            // Build #390 / v382: a Dune station docks as its
            // slot-0 ground town (the first ground town twin,
            // same rule as the Sol planets).
            gz.Town = world == WorldId.VoidBoss ? TownId.VoidBossStation : WorldData.IsGenericPlanetWorld(world) ? WorldData.GenericTown(world, 0) : world == WorldId.Void ? TownId.VoidDusthaven : world == WorldId.Vossk ? TownId.VosskDusthaven : world == WorldId.Vossk2 ? TownId.Vossk2Dusthaven : world == WorldId.Mars ? TownId.MarsDusthaven : world == WorldId.Nivelian ? TownId.NivelianNehebru : world == WorldId.Nivelian2 ? TownId.Nivelian2Nehebru : world == WorldId.Midorian ? TownId.MidorianVarHastra : world == WorldId.Midorian2 ? TownId.Midorian2VarHastra : world == WorldId.Pirate ? TownId.PirateJackSparrow : world == WorldId.Pirate2 ? TownId.Pirate2JackSparrow : world == WorldId.Octopod ? TownId.OctopodJinetali : world == WorldId.Grey ? TownId.GreyTorus : world == WorldId.Bobolian ? TownId.BobolianZoboon : world == WorldId.Ceti ? TownId.CetiKoiss : world == WorldId.Leonid ? TownId.LeonidLion : world == WorldId.Occular ? TownId.OccularOcula : world == WorldId.OldOnes ? TownId.OldOnesCitadel : world == WorldId.Kaamo ? TownId.KaamoJackpot : world == WorldId.Water ? TownId.WaterAbyss : world == WorldId.Mercury ? TownId.MercuryCaloris : world == WorldId.Venus ? TownId.VenusAphrodite : world == WorldId.Jupiter ? TownId.JupiterIo : world == WorldId.Saturn ? TownId.SaturnTitan : world == WorldId.Uranus ? TownId.UranusTitania : world == WorldId.Neptune ? TownId.NeptuneTriton : world == WorldId.Pluto ? TownId.PlutoCharon : world == WorldId.Earth ? TownId.EarthDusthaven : TownId.Dusthaven; // #377 first ground town twin
            BuildTerranCarrierDock(world, gz.Town);
            BuildVosskBattleshipDock(world, gz.Town);
        }

        // 2026-12-25 (Jesse): one dockable Terran Carrier in every
        // Terran space area — "allow docking at the
        // carriers, have one in each space area. Open hangar
        // view for the carriers." The carrier is a static
        // display hull (no NPC, no health, never hostile, never
        // on the planet — SpaceStation name prefix hides it on
        // the ground and its dock zone is space-only). It sits
        // 650 m north of the space station, broadside to it,
        // inside the space box. Docking opens the normal space
        // hangar view; stock/storage/saves share the station's
        // twin town. Dock radius 140 m covers the 216 m hull
        // without capturing from the station.
        public const float TerranCarrierDockRadius = 140f;
        public const float TerranCarrierExitDistance = 175f;

        private readonly System.Collections.Generic.HashSet<WorldId>
            carriersBuilt =
                new System.Collections.Generic.HashSet<WorldId>();

        public static bool IsTerranCarrierArea(WorldId world)
        {
            if (world == WorldId.Terran || world == WorldId.Earth
                || world == WorldId.Mars)
            {
                return true;
            }
            if (WorldData.IsGof2World(world))
            {
                return Gof2Data.FactionFor(world)
                    == "Terran Federation";
            }
            if (WorldData.IsNeoxWorld(world))
            {
                return NeoxData.NpcKindFor(world) == "Terran";
            }
            if (WorldData.IsExtraWorld(world))
            {
                return ExtraData.NpcKindFor(world) == "Terran";
            }
            return false;
        }

        public static Vector3 TerranCarrierCentreFor(WorldId world)
        {
            return JumpGateSystem.StationPositionFor(world)
                + new Vector3(0f, 0f, 650f);
        }

        private void BuildTerranCarrierDock(WorldId world, TownId town)
        {
            if (!IsTerranCarrierArea(world) || carriersBuilt.Contains(world))
            {
                return;
            }
            carriersBuilt.Add(world);
            Vector3 centre = TerranCarrierCentreFor(world);
            GameObject carrier = null;
            try
            {
                carrier = VehicleBuilder.BuildDisplayVehicle(VehicleId.Gof2TerranCarrier);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[SpaceEnvironment] Terran Carrier build"
                    + " failed in " + world + ": " + ex.Message);
            }
            if (carrier != null)
            {
                carrier.name = "SpaceStationTerranCarrier"
                    + WorldSuffix(world);
                carrier.transform.rotation =
                    Quaternion.Euler(0f, 90f, 0f);
                carrier.transform.position = Vector3.zero;
                // Centre the hull's active-renderer bounds on the
                // dock centre so the zone sits inside the ship.
                Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
                bool haveBounds = false;
                Renderer[] renderers =
                    carrier.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (!renderers[i].gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    if (!haveBounds)
                    {
                        bounds = renderers[i].bounds;
                        haveBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderers[i].bounds);
                    }
                }
                carrier.transform.position = haveBounds
                    ? centre - bounds.center : centre;
                Collider[] colliders =
                    carrier.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    colliders[i].enabled = false;
                }
            }
            GameObject zoneObject = new GameObject(
                "StationDockZoneTerranCarrier" + WorldSuffix(world));
            zoneObject.transform.position = centre;
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = town;
            zone.Radius = TerranCarrierDockRadius;
            zone.DockLabel = "Terran Carrier";
            zone.SpaceOnlyDock = true;
        }

        // 2026-12-25 (Jesse): one dockable Vossk Battleship in every
        // Vossk space area, docking through the Vossk station
        // hangar mesh. Same shape as the Terran Carrier dock
        // above: static display hull (no NPC, never hostile,
        // never on the planet -- SpaceStation name prefix
        // hides it on the ground, SpaceOnlyDock zone), offset
        // from the station so both docks are distinct, stock /
        // storage / saves sharing the station twin town.
        // Vossk area = FactionBuildingKind, the one faction
        // owner (homeworlds and every Vossk-faction planet).
        public const float VosskBattleshipDockRadius = 200f; // v643: ~345 m GoF2-scale hull, dock from outside it
        public const float VosskBattleshipExitDistance = 240f; // v643: clear of the ~345 m hull on LEAVE

        private readonly System.Collections.Generic.HashSet<WorldId>
            battleshipsBuilt =
                new System.Collections.Generic.HashSet<WorldId>();

        public static bool IsVosskBattleshipArea(WorldId world)
        {
            return WorldMaterials.FactionBuildingKind(world) == "Vossk";
        }

        public static Vector3 VosskBattleshipCentreFor(WorldId world)
        {
            return StationMaterials.StationDockPositionFor(world)
                + new Vector3(340f, 25f, -340f);
        }

        public static bool IsVosskBattleshipDock(WorldId world, Vector3 pos)
        {
            return IsVosskBattleshipArea(world)
                && Vector3.Distance(pos, VosskBattleshipCentreFor(world))
                    <= VosskBattleshipDockRadius + 60f;
        }

        /// <summary>Hide the Vossk Battleship hull while its hangar
        /// is open (the hangar sits at the dock centre, inside
        /// the hull); restored on LEAVE for the departure.</summary>
        private static int s_battleshipVisFrame = -1000;
        public static void EnsureVosskBattleshipVisible(WorldId world)
        {
            if (!IsVosskBattleshipArea(world)) return;
            GameObject root = GameObject.Find(
                "SpaceStationVosskBattleship" + WorldSuffix(world));
            if (root == null) return;
            if (!root.activeSelf) root.SetActive(true);
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null && !rends[i].enabled)
                    rends[i].enabled = true;
            }
        }
        public static void SetVosskBattleshipVisible(WorldId world, bool visible)
        {
            GameObject root = GameObject.Find(
                "SpaceStationVosskBattleship" + WorldSuffix(world));
            if (root != null)
            {
                root.SetActive(visible);
            }
        }

        private void BuildVosskBattleshipDock(WorldId world, TownId town)
        {
            if (!IsVosskBattleshipArea(world) || battleshipsBuilt.Contains(world))
            {
                return;
            }
            battleshipsBuilt.Add(world);
            Vector3 centre = VosskBattleshipCentreFor(world);
            GameObject ship = null;
            try
            {
                ship = VehicleBuilder.BuildDisplayVehicle(VehicleId.Gof2VosskBattleship);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[SpaceEnvironment] Vossk Battleship build"
                    + " failed in " + world + ": " + ex.Message);
            }
            if (ship != null)
            {
                GameObject root = new GameObject(
                    "SpaceStationVosskBattleship" + WorldSuffix(world));
                root.transform.position = centre;
                ship.name = "Vossk Battleship";
                ship.transform.SetParent(root.transform, false);
                ship.transform.position = centre;
                Vector3 toStation =
                    StationMaterials.StationDockPositionFor(world) - centre;
                toStation.y = 0f;
                if (toStation.sqrMagnitude > 0.01f)
                {
                    ship.transform.rotation = Quaternion.LookRotation(
                        toStation.normalized, Vector3.up);
                }
                Bounds bounds = new Bounds(centre, Vector3.zero);
                bool haveBounds = false;
                Renderer[] renderers =
                    ship.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (!renderers[i].gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    if (!haveBounds)
                    {
                        bounds = renderers[i].bounds;
                        haveBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderers[i].bounds);
                    }
                }
                if (haveBounds)
                {
                    ship.transform.position += centre - bounds.center;
                }
                Collider[] colliders =
                    ship.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    colliders[i].enabled = false;
                }
            }
            GameObject zoneObject = new GameObject(
                "StationDockZoneVosskBattleship" + WorldSuffix(world));
            zoneObject.transform.position = centre;
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = town;
            zone.Radius = VosskBattleshipDockRadius;
            zone.DockLabel = "Vossk Battleship";
            zone.SpaceOnlyDock = true;
        }
    }

    /// <summary>
    /// Traffic in the space zone (2026-11-29): 40 code-built ships
    /// flying straight passes through a 2000 m box around the
    /// station (2026-11-30: was 700 m — widened with the play box
    /// to the ground's 2000x2000 area), altitudes 180–330 m,
    /// speeds 20–45 m/s. When a ship leaves the box it respawns
    /// on the opposite side with a new random path. These are the
    /// ships the player sees flying by outside the station hangar
    /// (Jesse: "if you're in space you should see ships flying by
    /// outside").
    ///
    /// Generic code-built hulls for now — when the GoF2 / Space
    /// Commander ship roster lands (separate agents), these hulls
    /// can be swapped for the converted models.
    /// </summary>
    public class SpaceTraffic : MonoBehaviour
    {
        private const int ShipCount = 40;
        // Build #382 sky-hide throttle (see Update).
        private static int s_skyHideCheckFrame;

        private GameObject[] ships = new GameObject[ShipCount];
        private Vector3[] directions = new Vector3[ShipCount];
        private float[] speeds = new float[ShipCount];

        // Build #429 (Jesse 2026-12-19, white ships in space):
        // the old tints were near-white (0.55-0.85) and BuildShip
        // emitted tint x 1.5, clipping past 1.0 — flat pure-white
        // silhouettes. Darker saturated hull colours now, with
        // the traffic-only emission strengths below (never
        // NpcDarkGlow.EmissionStrength: that 1.5 is tuned for
        // textured NPC hulls, where the diffuse map darkens it).
        private static readonly Color[] HullTints =
        {
            new Color(0.30f, 0.36f, 0.44f), // slate blue-grey
            new Color(0.18f, 0.30f, 0.50f), // steel blue
            new Color(0.48f, 0.34f, 0.18f), // bronze / tan
            new Color(0.30f, 0.38f, 0.32f), // grey-green
        };

        // Build #429: hull emission = tint x this (max channel
        // 0.50 x 0.85 = 0.43, well under clipping, still clearly
        // visible against the black space backdrop); wings/tail
        // use the darker shade below so the ship reads with
        // shape definition, not one flat tone.
        // Build #432 (Jesse space-lag video): hull/wing glow
        // materials shared per tint instead of two fresh clones
        // per ship -- 40 ships x 7 parts carrying 80 unique
        // materials defeated SRP batching for the whole traffic
        // layer. Four tints, eight shared materials, identical
        // colours/emission. Never mutated after creation.
        private static readonly System.Collections.Generic.Dictionary<Color, Material>
            s_trafficHullMats =
                new System.Collections.Generic.Dictionary<Color, Material>();
        private static readonly System.Collections.Generic.Dictionary<Color, Material>
            s_trafficWingMats =
                new System.Collections.Generic.Dictionary<Color, Material>();

        private const float TrafficHullEmission = 0.85f;
        private const float TrafficWingShade = 0.55f;
        private const float TrafficWingEmission = 0.90f;

        private static readonly System.Collections.Generic.Dictionary<WorldId, SpaceTraffic> s_instances =
            new System.Collections.Generic.Dictionary<WorldId, SpaceTraffic>();
        public static SpaceTraffic Instance
        {
            get { return InstanceFor(WorldId.Terran); }
        }

        public static SpaceTraffic InstanceFor(WorldId world)
        {
            SpaceTraffic found;
            return s_instances.TryGetValue(world, out found) ? found : null;
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): one
        // traffic population per world. Awake runs synchronously
        // inside AddComponent, so EnsureVossk stages the world in
        // s_createWorld first and Awake consumes it (same pattern as
        // NpcSpawner). The Terran instance is added by
        // SpaceEnvironment.Awake with the default (Terran).
        private static WorldId s_createWorld = WorldId.Terran;

        /// <summary>Which world's station this traffic flies around.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (InstanceFor(WorldId.Vossk) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("SpaceTrafficVossk");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-06 (build #186 — Martian Prime): one traffic
        // population for Mars (same pattern as EnsureVossk).
        public static void EnsureMars()
        {
            if (InstanceFor(WorldId.Mars) != null)
            {
                return;
            }
            s_createWorld = WorldId.Mars;
            GameObject go = new GameObject("SpaceTrafficMars");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #257): one traffic population per
        // new world (same pattern as EnsureMars).
        public static void EnsureNivelian()
        {
            if (InstanceFor(WorldId.Nivelian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Nivelian;
            GameObject go = new GameObject("SpaceTrafficNivelian");
            go.AddComponent<SpaceTraffic>();
        }

        public static void EnsureMidorian()
        {
            if (InstanceFor(WorldId.Midorian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Midorian;
            GameObject go = new GameObject("SpaceTrafficMidorian");
            go.AddComponent<SpaceTraffic>();
        }

        public static void EnsurePirate()
        {
            if (InstanceFor(WorldId.Pirate) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pirate;
            GameObject go = new GameObject("SpaceTrafficPirate");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #260): one traffic population for
        // Octopod (same pattern as EnsurePirate).
        public static void EnsureOctopod()
        {
            if (InstanceFor(WorldId.Octopod) != null)
            {
                return;
            }
            s_createWorld = WorldId.Octopod;
            GameObject go = new GameObject("SpaceTrafficOctopod");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #260): one traffic population for
        // Grey (same pattern as EnsurePirate).
        public static void EnsureGrey()
        {
            if (InstanceFor(WorldId.Grey) != null)
            {
                return;
            }
            s_createWorld = WorldId.Grey;
            GameObject go = new GameObject("SpaceTrafficGrey");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #260): one traffic population for
        // Bobolian (same pattern as EnsurePirate).
        public static void EnsureBobolian()
        {
            if (InstanceFor(WorldId.Bobolian) != null)
            {
                return;
            }
            s_createWorld = WorldId.Bobolian;
            GameObject go = new GameObject("SpaceTrafficBobolian");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #260): one traffic population for
        // Ceti (same pattern as EnsurePirate).
        public static void EnsureCeti()
        {
            if (InstanceFor(WorldId.Ceti) != null)
            {
                return;
            }
            s_createWorld = WorldId.Ceti;
            GameObject go = new GameObject("SpaceTrafficCeti");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #260): one traffic population for
        // Leonid (same pattern as EnsurePirate).
        public static void EnsureLeonid()
        {
            if (InstanceFor(WorldId.Leonid) != null)
            {
                return;
            }
            s_createWorld = WorldId.Leonid;
            GameObject go = new GameObject("SpaceTrafficLeonid");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #260): one traffic population for
        // Occular (same pattern as EnsurePirate).
        public static void EnsureOccular()
        {
            if (InstanceFor(WorldId.Occular) != null)
            {
                return;
            }
            s_createWorld = WorldId.Occular;
            GameObject go = new GameObject("SpaceTrafficOccular");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #260): one traffic population for
        // OldOnes (same pattern as EnsurePirate).
        public static void EnsureOldOnes()
        {
            if (InstanceFor(WorldId.OldOnes) != null)
            {
                return;
            }
            s_createWorld = WorldId.OldOnes;
            GameObject go = new GameObject("SpaceTrafficOldOnes");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #264): one traffic population for
        // Kaamo (same pattern as EnsurePirate).
        public static void EnsureKaamo()
        {
            if (InstanceFor(WorldId.Kaamo) != null)
            {
                return;
            }
            s_createWorld = WorldId.Kaamo;
            GameObject go = new GameObject("SpaceTrafficKaamo");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-08 (build #266): one traffic population for
        // Water (same pattern as EnsureKaamo).
        public static void EnsureWater()
        {
            if (InstanceFor(WorldId.Water) != null)
            {
                return;
            }
            s_createWorld = WorldId.Water;
            GameObject go = new GameObject("SpaceTrafficWater");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-09 (build #307): one traffic population for
        // each copy (same pattern as EnsureWater).
        public static void EnsureVossk2()
        {
            if (InstanceFor(WorldId.Vossk2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk2;
            GameObject go = new GameObject("SpaceTrafficVossk2");
            go.AddComponent<SpaceTraffic>();
        }

        public static void EnsureNivelian2()
        {
            if (InstanceFor(WorldId.Nivelian2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Nivelian2;
            GameObject go = new GameObject("SpaceTrafficNivelian2");
            go.AddComponent<SpaceTraffic>();
        }

        public static void EnsureMidorian2()
        {
            if (InstanceFor(WorldId.Midorian2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Midorian2;
            GameObject go = new GameObject("SpaceTrafficMidorian2");
            go.AddComponent<SpaceTraffic>();
        }

        public static void EnsurePirate2()
        {
            if (InstanceFor(WorldId.Pirate2) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pirate2;
            GameObject go = new GameObject("SpaceTrafficPirate2");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Mercury traffic
        // (same pattern as EnsureKaamo).
        public static void EnsureMercury()
        {
            if (InstanceFor(WorldId.Mercury) != null)
            {
                return;
            }
            s_createWorld = WorldId.Mercury;
            GameObject go = new GameObject("SpaceTrafficMercury");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Venus traffic
        // (same pattern as EnsureKaamo).
        public static void EnsureVenus()
        {
            if (InstanceFor(WorldId.Venus) != null)
            {
                return;
            }
            s_createWorld = WorldId.Venus;
            GameObject go = new GameObject("SpaceTrafficVenus");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Jupiter traffic
        // (same pattern as EnsureKaamo).
        public static void EnsureJupiter()
        {
            if (InstanceFor(WorldId.Jupiter) != null)
            {
                return;
            }
            s_createWorld = WorldId.Jupiter;
            GameObject go = new GameObject("SpaceTrafficJupiter");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Saturn traffic
        // (same pattern as EnsureKaamo).
        public static void EnsureSaturn()
        {
            if (InstanceFor(WorldId.Saturn) != null)
            {
                return;
            }
            s_createWorld = WorldId.Saturn;
            GameObject go = new GameObject("SpaceTrafficSaturn");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Uranus traffic
        // (same pattern as EnsureKaamo).
        public static void EnsureUranus()
        {
            if (InstanceFor(WorldId.Uranus) != null)
            {
                return;
            }
            s_createWorld = WorldId.Uranus;
            GameObject go = new GameObject("SpaceTrafficUranus");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Neptune traffic
        // (same pattern as EnsureKaamo).
        public static void EnsureNeptune()
        {
            if (InstanceFor(WorldId.Neptune) != null)
            {
                return;
            }
            s_createWorld = WorldId.Neptune;
            GameObject go = new GameObject("SpaceTrafficNeptune");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Pluto traffic
        // (same pattern as EnsureKaamo).
        public static void EnsurePluto()
        {
            if (InstanceFor(WorldId.Pluto) != null)
            {
                return;
            }
            s_createWorld = WorldId.Pluto;
            GameObject go = new GameObject("SpaceTrafficPluto");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-13 (build #383 — Earth separate world): Earth traffic
        // (same pattern as EnsureKaamo).
        public static void EnsureEarth()
        {
            if (InstanceFor(WorldId.Earth) != null)
            {
                return;
            }
            s_createWorld = WorldId.Earth;
            GameObject go = new GameObject("SpaceTrafficEarth");
            go.AddComponent<SpaceTraffic>();
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one
        // generic traffic population for all 24 Dune worlds
        // (same pattern as EnsureEarth; InstanceFor dedups).
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || InstanceFor(world) != null)
            {
                return;
            }
            s_createWorld = world;
            GameObject go = new GameObject("SpaceTraffic" + world);
            go.AddComponent<SpaceTraffic>();
        }

        /// <summary>Hides / restores every world's traffic ships (GarageUI).</summary>
        public static void SetGarageHiddenAll(bool hidden)
        {
            foreach (SpaceTraffic t in s_instances.Values)
            {
                if (t != null)
                {
                    t.SetGarageHidden(hidden);
                }
            }
        }

        // 2026-12-05 (build #130, Jesse — radar on land and in
        // space): a read-only snapshot of one world's live traffic
        // ships for the radar scope. Read-only by construction —
        // it copies positions into the caller's list, never touches
        // the ships array, never respawns or moves anything. The
        // ships carry no per-ship display name (they are built as
        // "SpaceTrafficShip{i}"), so the snapshot carries position
        // only and the radar labels them "Traffic Ship".
        public struct TrafficShipSnapshot
        {
            public Vector3 Position;
        }

        public static void CollectShips(WorldId world,
            System.Collections.Generic.List<TrafficShipSnapshot> results)
        {
            if (results == null)
            {
                return;
            }
            SpaceTraffic traffic = InstanceFor(world);
            if (traffic == null)
            {
                return;
            }
            for (int i = 0; i < traffic.ships.Length; i++)
            {
                GameObject ship = traffic.ships[i];
                if (ship != null)
                {
                    results.Add(new TrafficShipSnapshot
                    {
                        Position = ship.transform.position,
                    });
                }
            }
        }

        // 2026-12-01 (Jesse): no outside vehicles visible inside the
        // hangar — while the garage is open every traffic ship has
        // its renderers switched off, and they are switched back on
        // exactly when the garage closes. Visibility only (same shape
        // as NpcSpawner): the ships keep flying their passes, nothing
        // is despawned or respawned. Only renderers that were on are
        // recorded. Ships are built once in Start and only
        // repositioned by RespawnShip (which never touches renderers),
        // so no spawn hook is needed.
        private readonly System.Collections.Generic.List<Renderer> garageHiddenRenderers =
            new System.Collections.Generic.List<Renderer>();
        private bool garageHidden;

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
            if (s_instances.ContainsKey(World))
            {
                Debug.LogWarning("[SpaceTraffic] A second instance for world " + World + " registered — replacing the old one.");
            }
            s_instances[World] = this;
        }

        private void OnDestroy()
        {
            SpaceTraffic current;
            if (s_instances.TryGetValue(World, out current) && current == this)
            {
                s_instances.Remove(World);
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): hide / restore every traffic ship
        /// while the garage is open — the hangar sits in the live
        /// world, so ships flying past would otherwise be visible
        /// inside it through the doors and window. Visibility only:
        /// the ships keep flying, nothing is despawned or respawned.
        /// Idempotent: a second call with the same value is a no-op.
        /// Called by GarageUI.OpenGarage / CloseGarage.
        /// </summary>
        public void SetGarageHidden(bool hidden)
        {
            if (hidden == garageHidden)
            {
                return;
            }
            garageHidden = hidden;
            if (hidden)
            {
                for (int i = 0; i < ShipCount; i++)
                {
                    HideShipRenderers(ships[i]);
                }
                return;
            }
            for (int i = 0; i < garageHiddenRenderers.Count; i++)
            {
                Renderer r = garageHiddenRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            garageHiddenRenderers.Clear();
        }

        /// <summary>
        /// Switches one traffic ship's renderers off and records the
        /// ones that were on, so SetGarageHidden(false) restores
        /// exactly those. No-op for a null ship.
        /// </summary>
        private void HideShipRenderers(GameObject ship)
        {
            if (ship == null)
            {
                return;
            }
            Renderer[] renderers = ship.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    garageHiddenRenderers.Add(renderers[i]);
                    renderers[i].enabled = false;
                }
            }
        }

        private void Start()
        {
            System.Random rng = new System.Random(777);
            for (int i = 0; i < ShipCount; i++)
            {
                ships[i] = BuildShip("SpaceTrafficShip" + i + (WorldData.IsGenericPlanetWorld(World) ? World.ToString() : World == WorldId.Vossk ? "Vossk" : World == WorldId.Mars ? "Mars" : World == WorldId.Nivelian ? "Nivelian" : World == WorldId.Midorian ? "Midorian" : World == WorldId.Pirate ? "Pirate" : World == WorldId.Octopod ? "Octopod" : World == WorldId.Grey ? "Grey" : World == WorldId.Bobolian ? "Bobolian" : World == WorldId.Ceti ? "Ceti" : World == WorldId.Leonid ? "Leonid" : World == WorldId.Occular ? "Occular" : World == WorldId.OldOnes ? "OldOnes" : World == WorldId.Kaamo ? "Kaamo" : ""), HullTints[i % HullTints.Length]);
                ships[i].transform.SetParent(transform, false);
                RespawnShip(i, rng, true);
            }
        }

        private void Update()
        {
            // 2026-12-13 (build #382, Jesse: NO asteroids in ANY
            // sky of ANY planet): space traffic is space-only too —
            // if this root is somehow active while the player is
            // not in space (funnel bypass, lazy world build, stale
            // collect), re-apply ground visibility to hide the
            // whole space layer. Throttled by the shared frame
            // stamp. In space this never fires.
            if (!JumpGateSystem.IsInSpace
                && Time.frameCount - s_skyHideCheckFrame >= 60)
            {
                s_skyHideCheckFrame = Time.frameCount;
                GroundVisibility.Reapply();
            }
            // 2026-12-05 (build #121, Jesse — Vossk is very laggy):
            // the far world's traffic doesn't fly — 40 ships a
            // world, every frame, 20,000 m away past the far plane.
            // They freeze mid-pass and resume on return.
            if (World != GameManager.CurrentWorld)
            {
                return;
            }
            Vector3 centre = JumpGateSystem.StationPositionFor(World);
            for (int i = 0; i < ShipCount; i++)
            {
                if (ships[i] == null)
                {
                    continue;
                }
                ships[i].transform.position += directions[i] * speeds[i] * Time.deltaTime;
                // Build #416 (Jesse): traffic ships fly OUTSIDE the
                // hangar while the user is docked, never through it.
                HangarView.KeepOutsideHangar(ships[i].transform, true);
                Vector3 p = ships[i].transform.position;
                if (Mathf.Abs(p.x - centre.x) > 1000f || Mathf.Abs(p.z) > 1000f || p.y < 150f || p.y > 360f)
                {
                    RespawnShip(i, new System.Random((int)(Time.time * 1000f) + i * 97), false);
                }
            }
        }

        private void RespawnShip(int i, System.Random rng, bool randomStart)
        {
            Vector3 centre = JumpGateSystem.StationPositionFor(World);
            // 2026-11-30 moon: a traffic ship's straight pass must
            // not cross the moon (centre (8750, 0, 650), radius
            // 350 m, top y = 350 — right in the 180–330 m traffic
            // band). Re-roll the heading/start while the path would
            // pass within 400 m of the moon's vertical axis below
            // y = 400 (see PathThreatensMoon); 8 tries, then accept
            // the last roll so a pathological RNG sequence can never
            // stall the respawn. Count, speeds and behaviour are
            // otherwise identical. 2026-12-02 (build 18): the moon
            // is this world's moon (Vossk traffic avoids the Vossk
            // moon, Terran traffic the Terran moon).
            Vector3 start = centre;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                // Random straight-line heading, mostly horizontal.
                float heading = (float)rng.NextDouble() * Mathf.PI * 2f;
                directions[i] = new Vector3(Mathf.Sin(heading), (float)(rng.NextDouble() * 0.1 - 0.05), Mathf.Cos(heading)).normalized;
                speeds[i] = 20f + (float)rng.NextDouble() * 25f;
                // Start on the opposite side of the box from the
                // heading, so the ship crosses the station area.
                start = centre - directions[i] * 1000f;
                start.x += (float)(rng.NextDouble() * 200.0 - 100.0);
                start.z += (float)(rng.NextDouble() * 200.0 - 100.0);
                start.y = 180f + (float)rng.NextDouble() * 150f;
                if (randomStart)
                {
                    // Initial population: scatter ships through the box
                    // so some are already near the station.
                    start = centre + new Vector3(
                        (float)(rng.NextDouble() * 2000.0 - 1000.0),
                        180f + (float)rng.NextDouble() * 150f,
                        (float)(rng.NextDouble() * 2000.0 - 1000.0));
                }
                if (!PathThreatensMoon(start, directions[i]))
                {
                    break;
                }
            }
            ships[i].transform.position = start;
            ships[i].transform.rotation = Quaternion.LookRotation(directions[i], Vector3.up);
        }

        /// <summary>
        /// True when the straight path from <paramref name="start"/>
        /// along <paramref name="dir"/> would pass within 400 m of
        /// the moon's vertical axis while below y = 400 — i.e. the
        /// ship would fly through (or skim) the moon's volume
        /// (radius 350 m, top y = 350). Closest approach in the XZ
        /// plane over the ~3000 m the ship can travel before it
        /// leaves the box and respawns; a path already above y =
        /// 400 at closest approach clears the top by 50 m and is
        /// allowed. The 400 m cylinder (not 350) keeps ships out
        /// of the plain's airspace as well as the rock.
        /// </summary>
        private bool PathThreatensMoon(Vector3 start, Vector3 dir)
        {
            Vector3 moon = SpaceEnvironment.MoonCentreFor(World);
            Vector2 m = new Vector2(moon.x, moon.z);
            Vector2 s = new Vector2(start.x, start.z);
            Vector2 d = new Vector2(dir.x, dir.z);
            float dLen2 = d.sqrMagnitude;
            if (dLen2 < 0.0001f)
            {
                return false;
            }
            // t of closest approach to the moon axis, clamped to
            // the segment the ship actually flies.
            float t = Vector2.Dot(m - s, d) / dLen2;
            t = Mathf.Clamp(t, 0f, 3000f);
            Vector2 closest = s + d * t;
            float horizDist = Vector2.Distance(closest, m);
            if (horizDist >= 400f)
            {
                return false;
            }
            float yAtClosest = start.y + dir.y * t;
            return yAtClosest < 400f;
        }

        private GameObject BuildShip(string name, Color hullTint)
        {
            GameObject root = new GameObject(name);
            Material hull = WorldMaterials.Get(hullTint, 0.5f, 0.6f);
            // 2026-12-06 (build #191 — Jesse: NPCs visible in
            // space): space is always dark (ambient ~0.05, black
            // backdrop) and the ambient traffic ships had NO glow
            // — only the cockpit and engines were emissive, so a
            // traffic ship read as two floating dots. The hull
            // glows in its own tint so the ship reads as a ship.
            // Build #429: the glow was tint x 1.5 (the NpcDarkGlow
            // strength, tuned for textured hulls) over near-white
            // tints, clipping to pure-white silhouettes (Jesse's
            // Dune-space screenshot). Traffic now uses its own
            // darker tints + sub-clipping emission (see HullTints)
            // and a darker wing/tail shade. WorldMaterials.Get
            // returns a SHARED cache entry, so both materials are
            // cloned per ship — never mutated in place, or every
            // town prop sharing that colour would glow too.
            // Always on: space never gets bright, so it cannot
            // leak into a bright environment.
            // Build #432: shared per tint (see caches above).
            Material glowHull;
            if (!s_trafficHullMats.TryGetValue(hullTint, out glowHull))
            {
                glowHull = new Material(hull);
                glowHull.SetColor("_EmissionColor",
                    new Color(hullTint.r * TrafficHullEmission,
                              hullTint.g * TrafficHullEmission,
                              hullTint.b * TrafficHullEmission));
                glowHull.EnableKeyword("_EMISSION");
                s_trafficHullMats[hullTint] = glowHull;
            }
            Color wingTint = new Color(
                hullTint.r * TrafficWingShade,
                hullTint.g * TrafficWingShade,
                hullTint.b * TrafficWingShade);
            Material glowWing;
            if (!s_trafficWingMats.TryGetValue(wingTint, out glowWing))
            {
                glowWing = new Material(
                    WorldMaterials.Get(wingTint, 0.5f, 0.6f));
                glowWing.SetColor("_EmissionColor",
                    new Color(wingTint.r * TrafficWingEmission,
                              wingTint.g * TrafficWingEmission,
                              wingTint.b * TrafficWingEmission));
                glowWing.EnableKeyword("_EMISSION");
                s_trafficWingMats[wingTint] = glowWing;
            }
            Material accent = WorldMaterials.GetEmissive(new Color(0.3f, 1.2f, 1.5f), false);
            Material engine = WorldMaterials.GetEmissive(new Color(0.8f, 1.4f, 2.0f), false);

            // Fuselage (8 m long, nose +Z).
            AddShipPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0f),
                new Vector3(2.2f, 1.8f, 8f), glowHull, "Fuselage");
            // Nose cone.
            AddShipPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 4.5f),
                new Vector3(2.0f, 1.5f, 2.5f), glowHull, "Nose");
            // Wings (build #429: darker shade, see above).
            AddShipPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.1f, 0.5f),
                new Vector3(9f, 0.25f, 2.2f), glowWing, "Wings");
            // Tail fin (build #429: darker shade, see above).
            AddShipPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.2f, -3.5f),
                new Vector3(0.3f, 2.0f, 1.8f), glowWing, "TailFin");
            // Cockpit glass.
            AddShipPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.9f, 2.2f),
                new Vector3(1.4f, 0.8f, 2.0f), accent, "Cockpit");
            // Two engine glows at the rear.
            AddShipPart(root.transform, PrimitiveType.Sphere, new Vector3(-0.7f, 0f, -4.2f),
                new Vector3(0.7f, 0.7f, 0.7f), engine, "EngineL");
            AddShipPart(root.transform, PrimitiveType.Sphere, new Vector3(0.7f, 0f, -4.2f),
                new Vector3(0.7f, 0.7f, 0.7f), engine, "EngineR");
            return root;
        }

        private static void AddShipPart(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, string name)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            UnityEngine.Object.Destroy(part.GetComponent<Collider>());
            part.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }

    /// <summary>
    /// Asteroid belt in the space zone (2026-11-30, Jesse: asteroids
    /// in space). 24 cratered rocks in a belt around the station,
    /// 300-900 m out, altitudes 100-400 m, slow tumble in place.
    /// The rock model is Mint's "Rocky Space Asteroid" (CC0) — no
    /// asteroid mesh exists in the workspace GoF2 extractions, so
    /// this is a downloaded model, not a GoF2 extraction. Credited
    /// in CreditsUI.cs.
    ///
    /// COLLISION (matches the game's own rule — ground rocks get a
    /// collider, trees/poles do not; the station and traffic ships
    /// have none): each rock carries a SphereCollider, so the
    /// controller's push-out (VehicleController.ResolveCollisions,
    /// which runs in every mode including space flight) pushes the
    /// vehicle out, kills 40% of its speed and plays the thud — the
    /// exact behaviour of a ground rock. NO damage is invented:
    /// there is no collision-damage path anywhere in the game. A
    /// sphere (not a MeshCollider on the 18k-tri mesh) keeps the
    /// physics cost trivial; radius 18 m sits just inside the
    /// rock's ~20 m surface, so the vehicle can close to ~2 m of
    /// the visible rock face.
    /// </summary>
    public class SpaceAsteroids : MonoBehaviour
    {
        private const int AsteroidCount = 24;
        // Build #382 sky-hide throttle (see Update).
        private static int s_skyHideCheckFrame;

        private GameObject[] asteroids = new GameObject[AsteroidCount];
        // Build #427: components cached at build — Update used to
        // GetComponent both, per rock, per belt, per frame.
        private Asteroid[] rockComponents = new Asteroid[AsteroidCount];
        private MeshRenderer[] rockRenderers = new MeshRenderer[AsteroidCount];
        private Vector3[] tumbleAxes = new Vector3[AsteroidCount];
        private float[] tumbleSpeeds = new float[AsteroidCount];

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): one belt
        // per world. Same s_createWorld staging as SpaceTraffic
        // (Awake runs inside AddComponent). No singleton — nothing
        // looks the belt up; AsteroidMining scans the static
        // Asteroid.All list by distance, so one manager covers both
        // belts and no second AsteroidMining instance is needed.
        private static WorldId s_createWorld = WorldId.Terran;
        private static bool s_vosskBuilt;

        // 2026-12-05 (build #130, Jesse — radar on land and in
        // space): the belt had no singleton ("nothing looks the
        // belt up"), but the radar does — one instance per world,
        // same pattern as SpaceTraffic / SpaceCreatures. Read-only
        // lookup only; nothing else reads it.
        private static readonly System.Collections.Generic.Dictionary<WorldId, SpaceAsteroids> s_instances =
            new System.Collections.Generic.Dictionary<WorldId, SpaceAsteroids>();

        public static SpaceAsteroids InstanceFor(WorldId world)
        {
            SpaceAsteroids found;
            return s_instances.TryGetValue(world, out found) ? found : null;
        }

        /// <summary>Which world's station this belt orbits.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("SpaceAsteroidsVossk");
            go.AddComponent<SpaceAsteroids>();
            s_vosskBuilt = true;
        }

        // 2026-12-06 (build #186 — Martian Prime): one belt for
        // Mars (same pattern as EnsureVossk).
        private static bool s_marsBuilt;
        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Mars;
            GameObject go = new GameObject("SpaceAsteroidsMars");
            go.AddComponent<SpaceAsteroids>();
            s_marsBuilt = true;
        }

        // 2026-12-08 (build #257): one belt per new world
        // (same pattern as EnsureMars).
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Nivelian;
            GameObject go = new GameObject("SpaceAsteroidsNivelian");
            go.AddComponent<SpaceAsteroids>();
            s_nivelianBuilt = true;
        }

        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Midorian;
            GameObject go = new GameObject("SpaceAsteroidsMidorian");
            go.AddComponent<SpaceAsteroids>();
            s_midorianBuilt = true;
        }

        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Pirate;
            GameObject go = new GameObject("SpaceAsteroidsPirate");
            go.AddComponent<SpaceAsteroids>();
            s_pirateBuilt = true;
        }

        // 2026-12-08 (build #260): one belt for Octopod
        // (same pattern as EnsurePirate).
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Octopod;
            GameObject go = new GameObject("SpaceAsteroidsOctopod");
            go.AddComponent<SpaceAsteroids>();
            s_octopodBuilt = true;
        }

        // 2026-12-08 (build #260): one belt for Grey
        // (same pattern as EnsurePirate).
        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Grey;
            GameObject go = new GameObject("SpaceAsteroidsGrey");
            go.AddComponent<SpaceAsteroids>();
            s_greyBuilt = true;
        }

        // 2026-12-08 (build #260): one belt for Bobolian
        // (same pattern as EnsurePirate).
        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Bobolian;
            GameObject go = new GameObject("SpaceAsteroidsBobolian");
            go.AddComponent<SpaceAsteroids>();
            s_bobolianBuilt = true;
        }

        // 2026-12-08 (build #260): one belt for Ceti
        // (same pattern as EnsurePirate).
        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Ceti;
            GameObject go = new GameObject("SpaceAsteroidsCeti");
            go.AddComponent<SpaceAsteroids>();
            s_cetiBuilt = true;
        }

        // 2026-12-08 (build #260): one belt for Leonid
        // (same pattern as EnsurePirate).
        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Leonid;
            GameObject go = new GameObject("SpaceAsteroidsLeonid");
            go.AddComponent<SpaceAsteroids>();
            s_leonidBuilt = true;
        }

        // 2026-12-08 (build #260): one belt for Occular
        // (same pattern as EnsurePirate).
        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Occular;
            GameObject go = new GameObject("SpaceAsteroidsOccular");
            go.AddComponent<SpaceAsteroids>();
            s_occularBuilt = true;
        }

        // 2026-12-08 (build #260): one belt for OldOnes
        // (same pattern as EnsurePirate).
        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.OldOnes;
            GameObject go = new GameObject("SpaceAsteroidsOldOnes");
            go.AddComponent<SpaceAsteroids>();
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264): one belt for Kaamo
        // (same pattern as EnsurePirate).
        private static bool s_kaamoBuilt;
        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Kaamo;
            GameObject go = new GameObject("SpaceAsteroidsKaamo");
            go.AddComponent<SpaceAsteroids>();
            s_kaamoBuilt = true;
        }

        // 2026-12-08 (build #266): one belt for Water
        // (same pattern as EnsureKaamo).
        private static bool s_waterBuilt;
        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Water;
            GameObject go = new GameObject("SpaceAsteroidsWater");
            go.AddComponent<SpaceAsteroids>();
            s_waterBuilt = true;
        }

        // 2026-12-09 (build #307): one belt per copy
        // (same pattern as EnsureWater).
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Vossk2;
            GameObject go = new GameObject("SpaceAsteroidsVossk2");
            go.AddComponent<SpaceAsteroids>();
            s_vossk2Built = true;
        }

        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Nivelian2;
            GameObject go = new GameObject("SpaceAsteroidsNivelian2");
            go.AddComponent<SpaceAsteroids>();
            s_nivelian2Built = true;
        }

        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Midorian2;
            GameObject go = new GameObject("SpaceAsteroidsMidorian2");
            go.AddComponent<SpaceAsteroids>();
            s_midorian2Built = true;
        }

        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Pirate2;
            GameObject go = new GameObject("SpaceAsteroidsPirate2");
            go.AddComponent<SpaceAsteroids>();
            s_pirate2Built = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Mercury asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Mercury;
            GameObject go = new GameObject("SpaceAsteroidsMercury");
            go.AddComponent<SpaceAsteroids>();
            s_mercuryBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Venus asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Venus;
            GameObject go = new GameObject("SpaceAsteroidsVenus");
            go.AddComponent<SpaceAsteroids>();
            s_venusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Jupiter asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Jupiter;
            GameObject go = new GameObject("SpaceAsteroidsJupiter");
            go.AddComponent<SpaceAsteroids>();
            s_jupiterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Saturn asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Saturn;
            GameObject go = new GameObject("SpaceAsteroidsSaturn");
            go.AddComponent<SpaceAsteroids>();
            s_saturnBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Uranus asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Uranus;
            GameObject go = new GameObject("SpaceAsteroidsUranus");
            go.AddComponent<SpaceAsteroids>();
            s_uranusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Neptune asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Neptune;
            GameObject go = new GameObject("SpaceAsteroidsNeptune");
            go.AddComponent<SpaceAsteroids>();
            s_neptuneBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Pluto asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Pluto;
            GameObject go = new GameObject("SpaceAsteroidsPluto");
            go.AddComponent<SpaceAsteroids>();
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Earth separate world): Earth asteroids
        // (same pattern as EnsureKaamo).
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Earth;
            GameObject go = new GameObject("SpaceAsteroidsEarth");
            go.AddComponent<SpaceAsteroids>();
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one
        // generic belt for all 24 Dune worlds (same pattern
        // as EnsureEarth; built set added after the build).
        private static readonly System.Collections.Generic.HashSet<WorldId> s_duneBuilt =
            new System.Collections.Generic.HashSet<WorldId>();

        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt.Contains(world)
                || InstanceFor(world) != null)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = world;
            GameObject go = new GameObject("SpaceAsteroids" + world);
            go.AddComponent<SpaceAsteroids>();
            s_duneBuilt.Add(world);
        }

        // 2026-12-05 (build #130): a read-only snapshot of one
        // world's live asteroids for the radar scope. Read-only by
        // construction — it copies class + position into the
        // caller's list, never touches the asteroids array, never
        // respawns or moves anything.
        public struct AsteroidSnapshot
        {
            public AsteroidClass Class;
            public Vector3 Position;
        }

        public static void CollectAsteroids(WorldId world,
            System.Collections.Generic.List<AsteroidSnapshot> results)
        {
            if (results == null)
            {
                return;
            }
            SpaceAsteroids belt = InstanceFor(world);
            if (belt == null)
            {
                return;
            }
            for (int i = 0; i < belt.asteroids.Length; i++)
            {
                GameObject go = belt.asteroids[i];
                if (go == null)
                {
                    continue;
                }
                Asteroid rock = go.GetComponent<Asteroid>();
                results.Add(new AsteroidSnapshot
                {
                    Class = rock != null ? rock.Class : AsteroidClass.C,
                    Position = go.transform.position,
                });
            }
        }

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
            if (s_instances.ContainsKey(World))
            {
                Debug.LogWarning("[SpaceAsteroids] A second instance for world " + World + " registered — replacing the old one.");
            }
            s_instances[World] = this;
        }

        private void Start()
        {
            // Build #478 (v470, Jesse): the belt rocks are the
            // Galaxy on Fire 2 asteroid meshes he supplied
            // (asteroid_01 + asteroid_void), ore-tinted per rock by
            // Asteroid.ApplyOreAppearance. This load is the
            // existence check; the material below is only the
            // fallback until each rock's ore material is applied
            // in Init.
            Mesh mesh = Resources.Load<Mesh>("Asteroids/Asteroid/Asteroid");
            if (mesh == null)
            {
                Debug.LogError("[SpaceAsteroids] Asteroid mesh not found at Resources/Asteroids/Asteroid/Asteroid — belt skipped.");
                return;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material rockMat = null;
            if (shader != null)
            {
                rockMat = new Material(shader);
                rockMat.SetColor("_BaseColor", Color.white);
                Texture2D albedo = Resources.Load<Texture2D>("Asteroids/Asteroid/Asteroid_tex0");
                if (albedo != null)
                {
                    rockMat.SetTexture("_BaseMap", albedo);
                }
                rockMat.SetFloat("_Metallic", 0.35f);
                rockMat.SetFloat("_Smoothness", 0.5f);
            }
            // Build #478 (v470, Jesse): each space area gets its
            // own belt layout and a guaranteed mixture of ore
            // asteroids — the seed is per world (belts used to be
            // identical mirrors everywhere) and ores are dealt from
            // a shuffled deck, every one of the twelve GoF2 ores
            // twice in the 24-rock belt.
            System.Random rng = new System.Random(
                20261130 + (int)World * 7919);
            CommodityId[] oreDeck = new CommodityId[AsteroidCount];
            CommodityId[] oreTypes = new CommodityId[]
            {
                CommodityId.Gold, CommodityId.Titanium, CommodityId.Iron,
                CommodityId.Orichalzine, CommodityId.Pyresium, CommodityId.Sodil,
                CommodityId.Doxtrite, CommodityId.Cesogen, CommodityId.Perrius,
                CommodityId.Hypanium, CommodityId.VoidCrystals, CommodityId.Novanium
            };
            for (int i = 0; i < AsteroidCount; i++)
            {
                oreDeck[i] = oreTypes[i % oreTypes.Length];
            }
            for (int i = AsteroidCount - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                CommodityId swap = oreDeck[i];
                oreDeck[i] = oreDeck[j];
                oreDeck[j] = swap;
            }
            Vector3 centre = JumpGateSystem.StationPositionFor(World);
            for (int i = 0; i < AsteroidCount; i++)
            {
                GameObject go = new GameObject("SpaceAsteroid" + i + (WorldData.IsGenericPlanetWorld(World) ? World.ToString() : World == WorldId.Vossk ? "Vossk" : World == WorldId.Mars ? "Mars" : World == WorldId.Nivelian ? "Nivelian" : World == WorldId.Midorian ? "Midorian" : World == WorldId.Pirate ? "Pirate" : World == WorldId.Octopod ? "Octopod" : World == WorldId.Grey ? "Grey" : World == WorldId.Bobolian ? "Bobolian" : World == WorldId.Ceti ? "Ceti" : World == WorldId.Leonid ? "Leonid" : World == WorldId.Occular ? "Occular" : World == WorldId.OldOnes ? "OldOnes" : World == WorldId.Kaamo ? "Kaamo" : World == WorldId.Water ? "Water" : World == WorldId.Vossk2 ? "Vossk2" : World == WorldId.Nivelian2 ? "Nivelian2" : World == WorldId.Midorian2 ? "Midorian2" : World == WorldId.Pirate2 ? "Pirate2" : World == WorldId.Mercury ? "Mercury" : World == WorldId.Venus ? "Venus" : World == WorldId.Jupiter ? "Jupiter" : World == WorldId.Saturn ? "Saturn" : World == WorldId.Uranus ? "Uranus" : World == WorldId.Neptune ? "Neptune" : World == WorldId.Pluto ? "Pluto" : World == WorldId.Earth ? "Earth" : ""));
                go.transform.SetParent(transform, false);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = rockMat;
                // Belt: ring 300-900 m from the station, clear of the
                // dock pad (25 m) and the traffic lanes by placement
                // alone — the rocks are spread over the whole ring.
                // Build #478: per-world seed + ore deck (see above),
                // so every area's belt is its own mixture.
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = 300f + (float)rng.NextDouble() * 600f;
                float y = 100f + (float)rng.NextDouble() * 300f;
                go.transform.position = centre + new Vector3(
                    Mathf.Cos(angle) * dist, y - centre.y, Mathf.Sin(angle) * dist);
                float scale = 0.6f + (float)rng.NextDouble() * 0.8f;
                go.transform.localScale = Vector3.one * scale;
                go.transform.rotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f);
                SphereCollider col = go.AddComponent<SphereCollider>();
                col.radius = 18f;
                col.isTrigger = false;
                // 2026-12-02 (Jesse): asteroids are shootable and
                // mineable (GoF2) — the Asteroid component carries
                // class, ore, HP and the collapse/respawn cycle.
                // Same seeded stream, so the belt is unchanged.
                Asteroid asteroid = go.AddComponent<Asteroid>();
                asteroid.Init(i, scale, rng, oreDeck[i]);
                rockComponents[i] = asteroid;
                rockRenderers[i] = mr;
                tumbleAxes[i] = new Vector3(
                    (float)rng.NextDouble() * 2f - 1f,
                    (float)rng.NextDouble() * 2f - 1f,
                    (float)rng.NextDouble() * 2f - 1f).normalized;
                tumbleSpeeds[i] = 0.5f + (float)rng.NextDouble() * 1.5f;
                asteroids[i] = go;
            }
            // 2026-12-13 (build #381, Jesse: "Asteroids should not be
            // visible from the sky"). The belt builds here in Start —
            // a frame AFTER SpaceEnvironment.Awake's
            // GroundVisibility.Reapply() hid the space side, and after
            // any funnel/teleport Reapply that triggered this world's
            // build — so the rocks spawned active and were never
            // collected, floating over the land until the first space
            // trip re-ran the funnel. Reapply now that the rocks
            // exist: on the ground Collect finds the belt root (other
            // worlds) / host children (Terran) and hides them; in
            // space it shows them. Mining/collapse/respawn untouched
            // (Asteroid only toggles renderer/collider, so a respawn
            // under a hidden root/child stays hidden).
            GroundVisibility.Reapply();
            // Build #404: belt built while on the ground hides
            // itself directly — collection/funnel are backstops,
            // not the only line. Terran belt lives on the host:
            // hide rock GOs, never the host.
            if (!JumpGateSystem.IsInSpace)
            {
                HideBeltFromGround();
            }
        }

        // Build #404: direct belt hide (see Start). Non-Terran
        // belts deactivate their root (funnel reactivates in
        // space; Start then runs and shows the rocks there).
        private void HideBeltFromGround()
        {
            for (int i = 0; i < asteroids.Length; i++)
            {
                if (asteroids[i] == null)
                {
                    continue;
                }
                MeshRenderer mr = rockRenderers[i];
                if (mr != null)
                {
                    mr.enabled = false;
                }
                if (World == WorldId.Terran)
                {
                    asteroids[i].SetActive(false);
                }
            }
            if (World != WorldId.Terran)
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            // 2026-12-13 (build #382, Jesse: NO asteroids in ANY
            // sky of ANY planet): if this belt is somehow active
            // while the player is not in space (funnel bypass, lazy
            // world build, stale collect), re-apply ground
            // visibility — it hides this belt root / the Terran
            // host rocks. Throttled by the shared frame stamp so
            // all belts cost one re-collect a second total. In
            // space this never fires; mining untouched.
            if (!JumpGateSystem.IsInSpace)
            {
                // Build #404: active belt on the ground = hide
                // now, every frame check, no 1 s window and no
                // dependence on collection finding this root.
                HideBeltFromGround();
                if (Time.frameCount - s_skyHideCheckFrame >= 60)
                {
                    s_skyHideCheckFrame = Time.frameCount;
                    GroundVisibility.Reapply();
                }
                return;
            }
            // Build #427: far belts return BEFORE the restore
            // loop — it used to run for every belt built, with two
            // GetComponent lookups per rock, every frame in space.
            // 2026-12-05 (build #121, Jesse — Vossk is very laggy):
            // the far world's belt doesn't tumble — 24 asteroids a
            // world, every frame, 20,000 m away past the far plane.
            // They freeze mid-tumble and resume on return.
            if (World != GameManager.CurrentWorld)
            {
                return;
            }
            // Build #404: in space, intact rocks draw — undo any
            // ground self-hide the renderer-restore missed
            // (was-state recorded after the self-hide). Cached
            // components (build #427), current belt only.
            for (int i = 0; i < asteroids.Length; i++)
            {
                if (asteroids[i] == null || !asteroids[i].activeSelf)
                {
                    continue;
                }
                Asteroid rock = rockComponents[i];
                MeshRenderer mr = rockRenderers[i];
                if (mr != null && rock != null && rock.IsIntact
                    && !mr.enabled)
                {
                    mr.enabled = true;
                }
            }
            for (int i = 0; i < AsteroidCount; i++)
            {
                if (asteroids[i] == null)
                {
                    continue;
                }
                asteroids[i].transform.Rotate(
                    tumbleAxes[i], tumbleSpeeds[i] * Time.deltaTime, Space.Self);
            }
        }
    }

    /// <summary>
    /// Space creatures (2026-11-30, Jesse): 3 space whales + 5 void
    /// jellyfish drifting in slow circles around the station, same
    /// neutral construction as the ambient creatures — no colliders,
    /// no health, no AI, never in GetLiveNpcs(). Meshes/materials
    /// come from CreatureSpawner's shared model spec (whale by
    /// Quaternius, CC0; jellyfish by Poly by Google, CC-BY 3.0).
    /// </summary>
    public class SpaceCreatures : MonoBehaviour
    {
        private struct Drifter
        {
            public Transform transform;
            public string name;        // 2026-12-05 (build #130): the model name ("SpaceWhale" / "VoidJellyfish") — the radar labels drifters by it.
            public Vector3 centre;
            public float radius;
            public float angularSpeed;
            public float phase;
            public float baseY;
            public float bobAmp;
            public float bobFreq;
            public float yawOffset;
            public bool roamer;      // 2026-12-05 (build #140): re-homes near the player when far away
        }

        private readonly System.Collections.Generic.List<Drifter> drifters =
            new System.Collections.Generic.List<Drifter>();
        private float elapsed;

        private static readonly System.Collections.Generic.Dictionary<WorldId, SpaceCreatures> s_instances =
            new System.Collections.Generic.Dictionary<WorldId, SpaceCreatures>();
        public static SpaceCreatures Instance
        {
            get { return InstanceFor(WorldId.Terran); }
        }

        public static SpaceCreatures InstanceFor(WorldId world)
        {
            SpaceCreatures found;
            return s_instances.TryGetValue(world, out found) ? found : null;
        }

        // 2026-12-02 (galaxy map, build 18 — Vossk copy): one
        // drifter population per world (same s_createWorld staging
        // as SpaceTraffic).
        private static WorldId s_createWorld = WorldId.Terran;

        /// <summary>Which world's station these drifters circle.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (InstanceFor(WorldId.Vossk) != null)
            {
                return;
            }
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("SpaceCreaturesVossk");
            go.AddComponent<SpaceCreatures>();
        }

        // 2026-12-05 (build #151 — Void homeworld): there is
        // deliberately NO EnsureVoid, and SpaceEnvironment
        // .BuildVoid never calls this. Void space has NO ambient
        // drifters by spec (the only Void space population is the
        // 12 hostile NPC ships, build #149) — no space whales,
        // no void jellyfish, even though a jellyfish spec exists
        // in CreatureSpawner. CollectDrifters returns empty for
        // a world with no instance, so the Void radar shows no
        // drifter contacts.

        /// <summary>Hides / restores every world's space creatures (GarageUI).</summary>
        public static void SetGarageHiddenAll(bool hidden)
        {
            foreach (SpaceCreatures c in s_instances.Values)
            {
                if (c != null)
                {
                    c.SetGarageHidden(hidden);
                }
            }
        }

        // 2026-12-05 (build #130, Jesse — radar on land and in
        // space): a read-only snapshot of one world's live space
        // creatures for the radar scope. Read-only by construction
        // — it copies name + position into the caller's list, never
        // touches the drifters list, never respawns or moves
        // anything.
        public struct DrifterSnapshot
        {
            public string Name;
            public Vector3 Position;
        }

        public static void CollectDrifters(WorldId world,
            System.Collections.Generic.List<DrifterSnapshot> results)
        {
            if (results == null)
            {
                return;
            }
            SpaceCreatures creatures = InstanceFor(world);
            if (creatures == null)
            {
                return;
            }
            for (int i = 0; i < creatures.drifters.Count; i++)
            {
                Drifter d = creatures.drifters[i];
                if (d.transform == null)
                {
                    continue;
                }
                results.Add(new DrifterSnapshot
                {
                    Name = d.name,
                    Position = d.transform.position,
                });
            }
        }

        // 2026-12-01 (Jesse): no outside creatures visible inside
        // the hangar — while the garage is open every space whale /
        // jellyfish has its renderers switched off, and they are
        // switched back on exactly when the garage closes. Visibility
        // only (same shape as SpaceTraffic): the drifters keep
        // drifting, nothing is despawned or respawned. Only renderers
        // that were on are recorded. Drifters are spawned once in
        // Start, so no spawn hook is needed.
        private readonly System.Collections.Generic.List<Renderer> garageHiddenRenderers =
            new System.Collections.Generic.List<Renderer>();
        private bool garageHidden;

        // ------------------------------------------------------------------
        // Roamers (2026-12-05, build #140 — Jesse: no space
        // creatures visible). The diagnosis proved the whole
        // population lived in one 150-500 m shell around the
        // station while the player flies to the moon and the gates
        // — so two drifters re-home near the player when far away,
        // the #123 land/sea pattern. Checked every
        // RoamCheckInterval seconds; only the current world's
        // spawner re-homes (the #121 gate freezes the far world),
        // and only while the player is in space (on the ground the
        // drifters are 8 km away and must stay at their homes).
        // ------------------------------------------------------------------
        private float roamCheckTimer;
        private const float RoamCheckInterval = 2f;
        // A roamer re-homes when its orbit centre is further than
        // this from the player; the new centre lands 100-220 m
        // away, the orbit radius re-rolls small (80-180 m) so it
        // stays in the player's neighbourhood, and baseY re-rolls
        // near the player's height, clamped to the space band.
        private const float SpaceRoamFarDistance = 300f;
        private const float SpaceRoamMinDistance = 100f;
        private const float SpaceRoamMaxDistance = 220f;
        private const float SpaceRoamRadiusMin = 80f;
        private const float SpaceRoamRadiusMax = 180f;
        private const float SpaceRoamBaseYMin = 80f;
        private const float SpaceRoamBaseYMax = 320f;
        // Never re-home a drifter the player can see: within this
        // range and inside this half-angle of the camera forward.
        private const float RoamVisibleDistance = 500f;
        private const float RoamVisibleDot = 0.45f;

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
            if (s_instances.ContainsKey(World))
            {
                Debug.LogWarning("[SpaceCreatures] A second instance for world " + World + " registered — replacing the old one.");
            }
            WorldData.OnOriginShifted += OnOriginShifted407;
            s_instances[World] = this;
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            for (int i = 0; i < drifters.Count; i++)
            {
                Drifter d = drifters[i];
                d.centre.x += deltaX;
                drifters[i] = d;
            }
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
            SpaceCreatures current;
            if (s_instances.TryGetValue(World, out current) && current == this)
            {
                s_instances.Remove(World);
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): hide / restore every space creature
        /// while the garage is open. Visibility only, idempotent,
        /// called by GarageUI.OpenGarage / CloseGarage.
        /// </summary>
        public void SetGarageHidden(bool hidden)
        {
            if (hidden == garageHidden)
            {
                return;
            }
            garageHidden = hidden;
            if (hidden)
            {
                for (int i = 0; i < drifters.Count; i++)
                {
                    HideDrifterRenderers(drifters[i].transform);
                }
                return;
            }
            for (int i = 0; i < garageHiddenRenderers.Count; i++)
            {
                Renderer r = garageHiddenRenderers[i];
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            garageHiddenRenderers.Clear();
        }

        /// <summary>
        /// Switches one drifter's renderers off and records the ones
        /// that were on, so SetGarageHidden(false) restores exactly
        /// those. No-op for a null transform.
        /// </summary>
        private void HideDrifterRenderers(Transform t)
        {
            if (t == null)
            {
                return;
            }
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                {
                    garageHiddenRenderers.Add(renderers[i]);
                    renderers[i].enabled = false;
                }
            }
        }

        private void Start()
        {
            System.Random rng = new System.Random(90210);
            // 2026-12-05 (build #140 — Jesse: no space creatures
            // visible): the population is 8/world as before (3
            // whales + 5 jellyfish), but they no longer all live
            // in one shell around the station — the diagnosis
            // (BUILD140_NOTES.md) proved that shell is the whole
            // problem: from the moon and the gates the nearest
            // drifter is 575-711 m away, 35-44 px, and behind the
            // player as he flies away from the station. So two
            // jellyfish anchor on the gates the player actually
            // flies through (return gate, inter-world gate), and
            // two drifters are roamers that follow the player the
            // way #123's land/sea roamers do. No moon anchor: the
            // moon is a 350 m sphere, so a fixed orbit around it
            // would sit 350+ m out — the roamers cover the moon
            // better by following the player there. All anchors
            // are world-routed, so Vossk gets its own station,
            // gates and roamers.
            Vector3 station = JumpGateSystem.StationPositionFor(World);
            Vector3 returnGate = JumpGateSystem.ReturnGatePositionFor(World);
            Vector3 worldGate = JumpGateSystem.InterWorldGatePositionFor(World);
            // Whale 1 is the roamer (station home); whales 2-3 stay
            // on the station shell.
            SpawnDrifter("SpaceWhale", station,
                200f + (float)rng.NextDouble() * 300f,
                0.010f + (float)rng.NextDouble() * 0.008f,
                180f + (float)rng.NextDouble() * 140f,
                6f, 0.05f, rng, true);
            for (int i = 0; i < 2; i++)
            {
                SpawnDrifter("SpaceWhale", station,
                    200f + (float)rng.NextDouble() * 300f,
                    0.010f + (float)rng.NextDouble() * 0.008f,
                    180f + (float)rng.NextDouble() * 140f,
                    6f, 0.05f, rng, false);
            }
            // Jellyfish 1-2 stay on the station shell; 3-4 anchor
            // on the gates; 5 is the second roamer (station home).
            for (int i = 0; i < 2; i++)
            {
                SpawnDrifter("VoidJellyfish", station,
                    150f + (float)rng.NextDouble() * 350f,
                    0.012f + (float)rng.NextDouble() * 0.010f,
                    160f + (float)rng.NextDouble() * 160f,
                    8f, 0.04f, rng, false);
            }
            SpawnDrifter("VoidJellyfish", returnGate,
                60f + (float)rng.NextDouble() * 80f,
                0.012f + (float)rng.NextDouble() * 0.010f,
                200f + (float)rng.NextDouble() * 100f,
                8f, 0.04f, rng, false);
            SpawnDrifter("VoidJellyfish", worldGate,
                60f + (float)rng.NextDouble() * 80f,
                0.012f + (float)rng.NextDouble() * 0.010f,
                200f + (float)rng.NextDouble() * 100f,
                8f, 0.04f, rng, false);
            SpawnDrifter("VoidJellyfish", station,
                150f + (float)rng.NextDouble() * 350f,
                0.012f + (float)rng.NextDouble() * 0.010f,
                160f + (float)rng.NextDouble() * 160f,
                8f, 0.04f, rng, true);
            LogSpawnCounts();
        }

        private void SpawnDrifter(string modelName, Vector3 centre, float radius,
            float angularSpeed, float baseY, float bobAmp, float bobFreq, System.Random rng,
            bool roamer)
        {
            CreatureSpawner.CreatureModelSpec spec =
                CreatureSpawner.GetCreatureModelSpec(modelName);
            Mesh mesh = CreatureSpawner.LoadCreatureMesh(spec);
            if (mesh == null)
            {
                return;
            }
            GameObject go = new GameObject("SpaceCreature_" + modelName + "_" + drifters.Count);
            go.transform.SetParent(transform, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = CreatureSpawner.BuildCreatureMaterials(spec, mesh);
            // No collider, no health, no AI — ambient by construction.
            Drifter d = new Drifter();
            d.transform = go.transform;
            d.name = modelName;
            d.centre = centre;
            d.radius = radius;
            d.angularSpeed = angularSpeed;
            d.phase = (float)rng.NextDouble() * Mathf.PI * 2f;
            d.baseY = baseY;
            d.bobAmp = bobAmp;
            d.bobFreq = bobFreq;
            d.yawOffset = spec.YawOffset;
            d.roamer = roamer;
            drifters.Add(d);
            // 2026-12-05 (build #140): a drifter spawned while the
            // garage is open hides with the rest instead of showing
            // through the hangar walls — same guard as
            // CreatureSpawner.
            if (garageHidden)
            {
                HideDrifterRenderers(go.transform);
            }
        }

        /// <summary>
        /// 2026-12-05 (build #140 — Jesse: no space creatures
        /// visible): spawn diagnostic, the #123 pattern. One log
        /// line per world at spawn with the real counts — if a
        /// build ever ships with a swallowed Start fault, this
        /// line reads 0 and names it in logcat instead of the
        /// player just seeing an empty sky.
        /// </summary>
        private void LogSpawnCounts()
        {
            int whales = 0, jellyfish = 0, roamers = 0;
            for (int i = 0; i < drifters.Count; i++)
            {
                Drifter d = drifters[i];
                if (d.roamer)
                {
                    roamers++;
                }
                if (d.name == "SpaceWhale")
                {
                    whales++;
                }
                else if (d.name == "VoidJellyfish")
                {
                    jellyfish++;
                }
            }
            Debug.Log("[SpaceCreatures] Spawned " + drifters.Count + " space creatures in " + World
                + " (whales " + whales + ", jellyfish " + jellyfish
                + ", roamers " + roamers + ", garageHidden " + garageHidden + ").");
        }

        // ------------------------------------------------------------------
        // Roamers (2026-12-05, build #140). A share of the
        // population re-homes near the player when far away, so
        // flying around meets space creatures instead of them
        // sitting at fixed homes hundreds of metres from any route
        // the player flies. The fixed homes stay — they are the
        // wild population — and the roamers are the encounter
        // population. A re-home moves the drifter's orbit centre
        // (never the drifter itself mid-step); it only fires when
        // the drifter is far away AND off-screen, so the player
        // never sees a pop. Only the current world's spawner
        // re-homes (the #121 gate freezes the far world), and the
        // same code runs in both worlds (position-routed), so
        // Vossk roamers follow the player in Vossk too.
        // ------------------------------------------------------------------
        private void RehomeSpaceRoamers()
        {
            VehicleController player = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (player == null)
            {
                return;
            }
            // Only while the player is actually in space — on the
            // ground the drifters are 8 km away past the far plane
            // and re-homing them would drag them to the ground.
            if (!JumpGateSystem.IsInSpace)
            {
                return;
            }
            Vector3 playerPos = player.transform.position;
            Camera cam = Camera.main;
            for (int i = 0; i < drifters.Count; i++)
            {
                Drifter d = drifters[i];
                if (!d.roamer)
                {
                    continue;
                }
                float dxz = Vector2.Distance(
                    new Vector2(d.centre.x, d.centre.z),
                    new Vector2(playerPos.x, playerPos.z));
                if (dxz < SpaceRoamFarDistance)
                {
                    continue;
                }
                if (IsOnScreen(d.transform.position, cam))
                {
                    continue;
                }
                RehomeSpaceRoamer(ref d, playerPos);
                drifters[i] = d;
            }
        }

        /// <summary>True when the drifter is close enough and central enough that the player could be looking at it — never re-home those.</summary>
        private static bool IsOnScreen(Vector3 pos, Camera cam)
        {
            if (cam == null)
            {
                return false;
            }
            Vector3 to = pos - cam.transform.position;
            float dist = to.magnitude;
            if (dist > RoamVisibleDistance || dist < 1f)
            {
                return false;
            }
            return Vector3.Dot(to / dist, cam.transform.forward) > RoamVisibleDot;
        }

        private void RehomeSpaceRoamer(ref Drifter d, Vector3 playerPos)
        {
            // New centre 100-220 m from the player in a random
            // horizontal direction; the orbit radius re-rolls
            // small (80-180 m) so the drifter stays in the
            // player's neighbourhood instead of swinging 500 m
            // out again; baseY re-rolls near the player's height
            // (clamped to the space band) so it is in the same
            // vertical neighbourhood. Only the orbit centre moves
            // — never the drifter itself mid-step — and the caller
            // only fires off-screen, so the player never sees a pop.
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float dist = UnityEngine.Random.Range(SpaceRoamMinDistance, SpaceRoamMaxDistance);
            d.centre = new Vector3(
                playerPos.x + Mathf.Cos(angle) * dist,
                d.centre.y,
                playerPos.z + Mathf.Sin(angle) * dist);
            d.radius = UnityEngine.Random.Range(SpaceRoamRadiusMin, SpaceRoamRadiusMax);
            d.baseY = Mathf.Clamp(playerPos.y + UnityEngine.Random.Range(-30f, 30f),
                SpaceRoamBaseYMin, SpaceRoamBaseYMax);
        }

        private void Update()
        {
            // 2026-12-05 (build #140 — Jesse: no space creatures
            // visible): self-healing garage hide, the #123 pattern.
            // Every CloseGarage path unhides (CloseGarage calls
            // SetOutsideVehiclesHidden(false) unconditionally, even
            // when it was already closed), and no other code
            // touches the hide — but if ANY exit path ever skips
            // the restore, the drifters would stay invisible
            // forever with no error. The hide is only meaningful
            // while the garage is open, so a hidden spawner with a
            // closed garage restores itself here. Runs before the
            // #121 far-world gate, so the far world's spawner
            // heals too. The warning names the fault in logcat if
            // it ever fires.
            if (garageHidden && (GarageUI.Instance == null || !GarageUI.Instance.IsOpen))
            {
                Debug.LogWarning("[SpaceCreatures] Garage hide was stuck ON with the garage closed — restoring renderers.");
                SetGarageHidden(false);
            }
            // 2026-12-05 (build #121, Jesse — Vossk is very laggy):
            // the far world's drifters don't drift — 8 a world,
            // every frame, 20,000 m away past the far plane.
            // elapsed stalls, so they resume from where they left
            // off, no jump.
            if (World != GameManager.CurrentWorld)
            {
                return;
            }
            elapsed += Time.deltaTime;
            for (int i = 0; i < drifters.Count; i++)
            {
                Drifter d = drifters[i];
                float angle = d.phase + elapsed * d.angularSpeed;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                Vector3 pos = new Vector3(
                    d.centre.x + cos * d.radius,
                    d.baseY + Mathf.Sin(elapsed * d.bobFreq + d.phase) * d.bobAmp,
                    d.centre.z + sin * d.radius);
                d.transform.position = pos;
                float yaw = Mathf.Atan2(-sin, cos) * Mathf.Rad2Deg + d.yawOffset;
                d.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            // 2026-12-05 (build #140): roamer re-homing — a share
            // of the population follows the player's area so flying
            // around meets space creatures. Only the current
            // world's spawner runs this (the #121 gate above
            // already returned for the far world).
            roamCheckTimer -= Time.deltaTime;
            if (roamCheckTimer <= 0f)
            {
                roamCheckTimer = RoamCheckInterval;
                RehomeSpaceRoamers();
            }
        }
    }

    /// <summary>
    /// Hangar environment hook for the space station (2026-11-29,
    /// Jesse: same hangar GLB for every garage, but the view outside
    /// must reflect the environment — in space, ships flying by).
    /// The hangar model itself is unchanged (HangarView loads the
    /// same GLB everywhere); this just records WHERE the garage is,
    /// so the outside view can key off it. Polls the player
    /// distance to the station dock centre: within the dock-zone
    /// radius the environment is Space, otherwise Ground
    /// (HangarView.Hide also resets it).
    /// Build #359: that centre is the base mesh's bounds centre
    /// (StationDockPositionFor), matching BuildDockZone.
    /// The Sky / Underwater values belong to the ocean agent's
    /// stations — same enum, same call.
    /// </summary>
    public class StationDockEnvironment : MonoBehaviour
    {
        // 2026-12-02 (galaxy map, build 18 — Vossk copy): one
        // dock environment per world, each watching its own pad.
        // FLAG-GUARDED (same shape as MoonDockEnvironment): an
        // instance only ever resets what IT set. The old
        // `else if (CurrentEnvironment == Space) SetEnvironment
        // (Ground)` would have made the two instances fight — the
        // Terran poller resetting Space while the player stands at
        // the Vossk pad and vice versa. With the flag, each
        // instance touches the environment only for its own pad.
        private static WorldId s_createWorld = WorldId.Terran;
        private static bool s_vosskBuilt;
        // 2026-12-05 (build #148 — Void homeworld): the Void
        // dock environment — one per world, each watching its
        // own station centre, so the hangar reads Space at the
        // Void station (48000, 250, 0) and Ground everywhere else.
        private static bool s_voidBuilt;

        /// <summary>Which world's station pad this watches.</summary>
        public WorldId World { get; private set; }

        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Vossk;
            GameObject go = new GameObject("StationDockEnvironmentVossk");
            go.AddComponent<StationDockEnvironment>();
            s_vosskBuilt = true;
        }

        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Void;
            GameObject go = new GameObject("StationDockEnvironmentVoid");
            go.AddComponent<StationDockEnvironment>();
            s_voidBuilt = true;
        }

        // 2026-12-06 (build #186 — Martian Prime): the Mars dock
        // environment — one per world, each watching its own
        // station centre, so the hangar reads Space at the Mars
        // station (68000, 250, 0) and Ground everywhere else.
        private static bool s_marsBuilt;
        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Mars;
            GameObject go = new GameObject("StationDockEnvironmentMars");
            go.AddComponent<StationDockEnvironment>();
            s_marsBuilt = true;
        }

        // 2026-12-08 (build #257): one dock environment per new
        // world (same pattern as EnsureMars) — each watches its
        // own station centre, so the hangar reads Space at the
        // Nivelian (78450, 250, 550), Midorian (98450, 250, 550)
        // and Pirate (118450, 250, 550) stations.
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Nivelian;
            GameObject go = new GameObject("StationDockEnvironmentNivelian");
            go.AddComponent<StationDockEnvironment>();
            s_nivelianBuilt = true;
        }

        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Midorian;
            GameObject go = new GameObject("StationDockEnvironmentMidorian");
            go.AddComponent<StationDockEnvironment>();
            s_midorianBuilt = true;
        }

        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Pirate;
            GameObject go = new GameObject("StationDockEnvironmentPirate");
            go.AddComponent<StationDockEnvironment>();
            s_pirateBuilt = true;
        }

        // 2026-12-08 (build #260): one dock environment for
        // Octopod (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // Octopod station.
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Octopod;
            GameObject go = new GameObject("StationDockEnvironmentOctopod");
            go.AddComponent<StationDockEnvironment>();
            s_octopodBuilt = true;
        }

        // 2026-12-08 (build #260): one dock environment for
        // Grey (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // Grey station.
        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Grey;
            GameObject go = new GameObject("StationDockEnvironmentGrey");
            go.AddComponent<StationDockEnvironment>();
            s_greyBuilt = true;
        }

        // 2026-12-08 (build #260): one dock environment for
        // Bobolian (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // Bobolian station.
        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Bobolian;
            GameObject go = new GameObject("StationDockEnvironmentBobolian");
            go.AddComponent<StationDockEnvironment>();
            s_bobolianBuilt = true;
        }

        // 2026-12-08 (build #260): one dock environment for
        // Ceti (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // Ceti station.
        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Ceti;
            GameObject go = new GameObject("StationDockEnvironmentCeti");
            go.AddComponent<StationDockEnvironment>();
            s_cetiBuilt = true;
        }

        // 2026-12-08 (build #260): one dock environment for
        // Leonid (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // Leonid station.
        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Leonid;
            GameObject go = new GameObject("StationDockEnvironmentLeonid");
            go.AddComponent<StationDockEnvironment>();
            s_leonidBuilt = true;
        }

        // 2026-12-08 (build #260): one dock environment for
        // Occular (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // Occular station.
        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Occular;
            GameObject go = new GameObject("StationDockEnvironmentOccular");
            go.AddComponent<StationDockEnvironment>();
            s_occularBuilt = true;
        }

        // 2026-12-08 (build #260): one dock environment for
        // OldOnes (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // OldOnes station.
        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.OldOnes;
            GameObject go = new GameObject("StationDockEnvironmentOldOnes");
            go.AddComponent<StationDockEnvironment>();
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264): one dock environment for
        // Kaamo (same pattern as EnsurePirate) — it watches its
        // own station centre, so the hangar reads Space at the
        // Kaamo Club station.
        private static bool s_kaamoBuilt;
        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Kaamo;
            GameObject go = new GameObject("StationDockEnvironmentKaamo");
            go.AddComponent<StationDockEnvironment>();
            s_kaamoBuilt = true;
        }

        // 2026-12-08 (build #266): Water (same pattern as
        // EnsureKaamo) — it watches its own station centre, so
        // the hangar reads Space at the Coppolite station.
        private static bool s_waterBuilt;
        public static void EnsureWater()
        {
            if (s_waterBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Water;
            GameObject go = new GameObject("StationDockEnvironmentWater");
            go.AddComponent<StationDockEnvironment>();
            s_waterBuilt = true;
        }

        // 2026-12-09 (build #307): one dock environment per
        // copy (same pattern as EnsureWater).
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Vossk2;
            GameObject go = new GameObject("StationDockEnvironmentVossk2");
            go.AddComponent<StationDockEnvironment>();
            s_vossk2Built = true;
        }

        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Nivelian2;
            GameObject go = new GameObject("StationDockEnvironmentNivelian2");
            go.AddComponent<StationDockEnvironment>();
            s_nivelian2Built = true;
        }

        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Midorian2;
            GameObject go = new GameObject("StationDockEnvironmentMidorian2");
            go.AddComponent<StationDockEnvironment>();
            s_midorian2Built = true;
        }

        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Pirate2;
            GameObject go = new GameObject("StationDockEnvironmentPirate2");
            go.AddComponent<StationDockEnvironment>();
            s_pirate2Built = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Mercury dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Mercury;
            GameObject go = new GameObject("StationDockEnvironmentMercury");
            go.AddComponent<StationDockEnvironment>();
            s_mercuryBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Venus dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Venus;
            GameObject go = new GameObject("StationDockEnvironmentVenus");
            go.AddComponent<StationDockEnvironment>();
            s_venusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Jupiter dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Jupiter;
            GameObject go = new GameObject("StationDockEnvironmentJupiter");
            go.AddComponent<StationDockEnvironment>();
            s_jupiterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Saturn dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Saturn;
            GameObject go = new GameObject("StationDockEnvironmentSaturn");
            go.AddComponent<StationDockEnvironment>();
            s_saturnBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Uranus dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Uranus;
            GameObject go = new GameObject("StationDockEnvironmentUranus");
            go.AddComponent<StationDockEnvironment>();
            s_uranusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Neptune dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Neptune;
            GameObject go = new GameObject("StationDockEnvironmentNeptune");
            go.AddComponent<StationDockEnvironment>();
            s_neptuneBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): Pluto dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Pluto;
            GameObject go = new GameObject("StationDockEnvironmentPluto");
            go.AddComponent<StationDockEnvironment>();
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Earth separate world): Earth dock
        // environment (same pattern as EnsureKaamo) — watches its pad.
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = WorldId.Earth;
            GameObject go = new GameObject("StationDockEnvironmentEarth");
            go.AddComponent<StationDockEnvironment>();
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): one
        // generic dock environment for all 24 Dune worlds
        // (same pattern as EnsureEarth; built set added after
        // the build). Update watches the Dune station's dock
        // point / radius generically.
        private static readonly System.Collections.Generic.HashSet<WorldId> s_duneBuilt =
            new System.Collections.Generic.HashSet<WorldId>();

        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt.Contains(world))
            {
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            s_createWorld = world;
            GameObject go = new GameObject("StationDockEnvironment" + world);
            go.AddComponent<StationDockEnvironment>();
            s_duneBuilt.Add(world);
        }

        private void Awake()
        {
            World = s_createWorld;
            s_createWorld = WorldId.Terran;
        }

        private Vector3 PadPosition
        {
            get
            {
                // Build #359: the base station mesh's bounds
                // centre — the same point BuildDockZone uses.
                // Kept the PadPosition name: the callers (this
                // poller only) read it as "the dock point".
                return StationMaterials.StationDockPositionFor(World);
            }
        }

        private bool setSpace;

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            Vector3 p = GameManager.Instance.PlayerVehicle.transform.position;
            // 2026-12-06 (build #189): the same per-world dock
            // radius as the zone itself (125 m for the 5x Void
            // station) — the hangar reads Space as soon as the
            // ship is inside the dock zone, not only within 25 m
            // of the centre.
            if (Vector3.Distance(p, PadPosition) <= StationMaterials.DockZoneRadiusFor(World))
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Space);
                setSpace = true;
            }
            else if (setSpace)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
                setSpace = false;
            }
        }
    }
}
