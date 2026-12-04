// Groundfire — Crash Drive 2 stunt area (build #27, 2026-12-02, Jesse;
// rescaled x40 -> x1 in build #87, 2026-12-04, Jesse: the x40 area was
// 60,000 x 50,000 m with a 1,280 m road and loops 2,560 m across. The
// S2 "vehicle-proportional" reasoning compared the loop diameter to the
// vehicle's 1994 OBJ units as if they were metres; in metres the car
// is 6.85 m, so the loop was really 374 car lengths. 1 SU is 1 m in
// CD2's world (a CD2 car is 4-5 SU, and the spec Lengths ARE the SU
// bounds used as metres), so x1 IS the authored scale: 32 m road,
// 64 m loops, 1,520 x 1,250 m area — a stunt park, not a continent.
// The return gate ends up 64 m from the arrival point instead of
// 2,560 m, so the way home is findable. Terran-only: no Vossk stunt
// area exists (build #27 predates the standing every-world rule;
// a Vossk copy is a separate decision for Jesse, not this build).
// Sources: the real CD2 meshes/textures
// (~/workspace/crashdrive2/stunt_objects/, placement_plan.md §2) —
// never a lookalike. Everything offline.
// Credit is already in (M2H CreditsUI entry, build #23).
//
// Layout (plan SU, x = east, z = south, y = up; world = origin + plan*Scale):
//   A entry spine (x 0, z +480..-512)  B ramp field (west)  C loop zone
//   D mega ramps (SE)  E jump gaps  F race gates (z -540)  G graveyard
//   H small ring arena (+490,+30)  E-NE big ring arena (+490,-340)
//   I train line (z +520) + bridge  J volcano pool (-560,-500).
//
// Ground follow: ramps/decks/slopes work through GroundHeight.At (the
// stunt branch there); loops need a pitch override (FollowGround clamps
// pitch to +-20 deg, so a vehicle cannot invert from height samples
// alone) — the loop lock in VehicleController (StuntLoop state) drives
// the pitch from the loop angle instead, and the height from the circle.
// No colliders on stunt props (drivable surfaces work via GroundHeight;
// piles are visual only, like trees).
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public static class StuntArea
    {
        // Build #87 (2026-12-04, Jesse): x1 — 1 SU is 1 m in CD2's
        // world, so the plan coords ARE metres. Every plan coordinate
        // and every per-instance scale is multiplied by this.
        public const float Scale = 1f;

        // Plan origin in world coords: plan (0, 0) -> world (60000, 0).
        // Unchanged by the rescale — the area shrinks in place around
        // the plan origin, so the arrival point, the return gate and
        // every prop keep their relative layout.
        public const float OriginX = 60000f;
        public const float OriginZ = 0f;

        // Plan span x -650..+750, z -600..+550 (props to +813/-668 with
        // extents, yaw-aware) -> world x 59332..60813, z -640..+544.
        // Stunt rect with margin (plan -700..+820, -650..+600):
        // x 59300..60820, z -650..+600 (1,520 x 1,250). Clear of Terran
        // terrain (x -3300..3300), Vossk terrain (x 16700..23300), the
        // inter-world corridor (x ~7000..29000) and both space boxes.
        public const float RectMinX = 59300f;
        public const float RectMaxX = 60820f;
        public const float RectMinZ = -650f;
        public const float RectMaxZ = 600f;

        // 2026-12-04 (build #87): the pre-rescale rect (x40) — only
        // for remapping old saves (see RemapOldPosition). The new rect
        // sits inside it, so a save is remapped only when it is in the
        // old rect but OUTSIDE the new one; a save already in the new
        // rect is untouched, and no Terran/Vossk/space/mine save can
        // ever be inside the old rect (all of those top out at x 29000).
        public const float OldRectMinX = 32000f;
        public const float OldRectMaxX = 92000f;
        public const float OldRectMinZ = -26000f;
        public const float OldRectMaxZ = 24000f;
        public const float OldScale = 40f;

        public static bool ContainsOld(float x, float z)
        {
            return x >= OldRectMinX && x <= OldRectMaxX && z >= OldRectMinZ && z <= OldRectMaxZ;
        }

        /// <summary>Remap a position saved in the old x40 area to the
        /// same plan point at the new scale (x and z through the plan
        /// coords, y divided by the old scale — a save on the 4200 m
        /// HugeRamp lands on the 105 m one).</summary>
        public static Vector3 RemapOldPosition(Vector3 oldPos)
        {
            float planX = (oldPos.x - OriginX) / OldScale;
            float planZ = (oldPos.z - OriginZ) / OldScale;
            return new Vector3(OriginX + planX * Scale, oldPos.y / OldScale, OriginZ + planZ * Scale);
        }

        public static bool Contains(float x, float z)
        {
            return x >= RectMinX && x <= RectMaxX && z >= RectMinZ && z <= RectMaxZ;
        }

        // Plan -> world helpers.
        public static float WorldX(float planX) { return OriginX + planX * Scale; }
        public static float WorldZ(float planZ) { return OriginZ + planZ * Scale; }
        public static float WorldY(float planY) { return planY * Scale; }
        public static float PlanX(float worldX) { return (worldX - OriginX) / Scale; }
        public static float PlanZ(float worldZ) { return (worldZ - OriginZ) / Scale; }

        // A ramp counts as ground only when the vehicle is at or above it
        // (minus this tolerance): a vehicle on the ground under an
        // elevated ramp must NOT snap up onto it. 7.5 m covers the
        // steepest entry step (the bridge on-ramps step up 4 SU = 4 m
        // at their base, plus the profile's 1 SU start) while staying
        // far below the HugeRamp kicker (105 SU = 105 m up). Was 300 m
        // at x40 (same 7.5 SU).
        public const float RampTolerance = 7.5f;

        // --- drivable surfaces (built lazily from StuntPlacements) ---

        private enum SurfaceKind { Ramp, Loop, HalfLoop, Deck, Slope }

        private struct Surface
        {
            public SurfaceKind Kind;
            // Placement (world): origin + yaw + per-instance scale.
            public Vector3 Origin;
            public float Yaw;
            public Vector3 Scale;
            // Spec (local SU): footprint + profile / loop / deck top.
            public Vector3 Min;
            public Vector3 Max;
            public Vector2[] Profile;
            public float LoopCy, LoopCz, LoopR;
            // Slope only: plan rect + y at its z ends.
            public float SlopeMinX, SlopeMaxX, SlopeMinZ, SlopeMaxZ;
            public float SlopeYAtMinZ, SlopeYAtMaxZ;
        }

        private static List<Surface> s_surfaces;
        private static List<Surface> s_loops; // loop / half-loop surfaces only

        private static void EnsureSurfaces()
        {
            if (s_surfaces != null)
            {
                return;
            }
            s_surfaces = new List<Surface>();
            s_loops = new List<Surface>();
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (!p.Surface)
                {
                    continue;
                }
                StuntPropSpec spec = StuntPropSpecs.Get(p.Type);
                if (spec == null)
                {
                    Debug.LogWarning("[StuntArea] No spec for placed type " + p.Type);
                    continue;
                }
                Surface s = new Surface();
                s.Origin = new Vector3(WorldX(p.X), WorldY(p.Y), WorldZ(p.Z));
                s.Yaw = p.Yaw;
                s.Scale = p.Scale;
                s.Min = spec.Min;
                s.Max = spec.Max;
                s.Profile = spec.Profile;
                s.LoopCy = spec.LoopCy;
                s.LoopCz = spec.LoopCz;
                s.LoopR = spec.LoopR;
                switch (spec.Kind)
                {
                    case StuntSurfaceKind.Ramp: s.Kind = SurfaceKind.Ramp; break;
                    case StuntSurfaceKind.Loop: s.Kind = SurfaceKind.Loop; break;
                    case StuntSurfaceKind.HalfLoop: s.Kind = SurfaceKind.HalfLoop; break;
                    case StuntSurfaceKind.Flat: s.Kind = SurfaceKind.Deck; break;
                    default: s.Kind = SurfaceKind.Deck; break;
                }
                // big_straight decks (gap decks) and the bridge deck are
                // Flat/None kinds placed as decks: a flat rect at the
                // slab's top. Ramps/loops keep their measured kind.
                if (p.Type == "big_straight" || p.Type == "bridge_low")
                {
                    s.Kind = SurfaceKind.Deck;
                }
                s_surfaces.Add(s);
                if (s.Kind == SurfaceKind.Loop || s.Kind == SurfaceKind.HalfLoop)
                {
                    s_loops.Add(s);
                }
            }
            foreach (StuntSlope slope in StuntPlacements.Slopes)
            {
                Surface s = new Surface();
                s.Kind = SurfaceKind.Slope;
                s.SlopeMinX = WorldX(slope.MinX);
                s.SlopeMaxX = WorldX(slope.MaxX);
                s.SlopeMinZ = WorldZ(slope.MinZ);
                s.SlopeMaxZ = WorldZ(slope.MaxZ);
                s.SlopeYAtMinZ = WorldY(slope.YAtMinZ);
                s.SlopeYAtMaxZ = WorldY(slope.YAtMaxZ);
                s_surfaces.Add(s);
            }
        }

        // World -> a surface's local frame (plan SU, before the area factor):
        // translate to the placement origin, rotate by -yaw, divide by the
        // per-instance scale. Yaw is about Y, so local Y is just the plan
        // height above the placement origin.
        private static void ToLocal(Surface s, float planX, float planZ,
            out float lx, out float lz)
        {
            float dx = planX - PlanX(s.Origin.x);
            float dz = planZ - PlanZ(s.Origin.z);
            float th = s.Yaw * Mathf.Deg2Rad;
            float c = Mathf.Cos(th), sn = Mathf.Sin(th);
            // Inverse of Unity's Y rotation: local = R(-yaw) * world-offset.
            lx = (dx * c - dz * sn) / s.Scale.x;
            lz = (dx * sn + dz * c) / s.Scale.z;
        }

        private static float ProfileHeight(Vector2[] profile, float lz)
        {
            if (profile == null || profile.Length == 0)
            {
                return 0f;
            }
            if (lz <= profile[0].x)
            {
                return profile[0].y;
            }
            if (lz >= profile[profile.Length - 1].x)
            {
                return profile[profile.Length - 1].y;
            }
            for (int i = 0; i < profile.Length - 1; i++)
            {
                if (lz >= profile[i].x && lz <= profile[i + 1].x)
                {
                    float t = (lz - profile[i].x) / (profile[i + 1].x - profile[i].x);
                    return Mathf.Lerp(profile[i].y, profile[i + 1].y, t);
                }
            }
            return profile[profile.Length - 1].y;
        }

        // One surface's height at a world point, or null when the point is
        // outside the surface's footprint. `y` is the vehicle's height
        // (world); a surface the vehicle is far below does not count
        // (ramps/slopes: RampTolerance; decks: 0.5 m, the deck rule).
        // Loops are NOT answered here — the loop lock in VehicleController
        // owns them (see LoopHeight); a vehicle under a loop stays on the
        // ground, it must never snap up onto the tube.
        private static bool SurfaceHeightAt(Surface s, float x, float z, float y,
            out float height)
        {
            height = 0f;
            if (s.Kind == SurfaceKind.Loop || s.Kind == SurfaceKind.HalfLoop)
            {
                return false;
            }
            if (s.Kind == SurfaceKind.Slope)
            {
                if (x < s.SlopeMinX || x > s.SlopeMaxX || z < s.SlopeMinZ || z > s.SlopeMaxZ)
                {
                    return false;
                }
                float t = (z - s.SlopeMinZ) / (s.SlopeMaxZ - s.SlopeMinZ);
                height = Mathf.Lerp(s.SlopeYAtMinZ, s.SlopeYAtMaxZ, t);
                return y >= height - RampTolerance;
            }
            float planX = PlanX(x), planZ = PlanZ(z);
            float lx, lz;
            ToLocal(s, planX, planZ, out lx, out lz);
            if (lx < s.Min.x || lx > s.Max.x || lz < s.Min.z || lz > s.Max.z)
            {
                return false;
            }
            if (s.Kind == SurfaceKind.Ramp)
            {
                height = s.Origin.y + ProfileHeight(s.Profile, lz) * Scale * s.Scale.y;
                return y >= height - RampTolerance;
            }
            // Deck: flat rect at the slab's top (local Max.y).
            height = s.Origin.y + s.Max.y * Scale * s.Scale.y;
            return y >= height - 0.5f;
        }

        /// <summary>Y-aware stunt height (GroundHeight.At(x, z, y)).
        /// The highest applicable surface wins; false when no surface
        /// applies (the caller falls through to the terrain).</summary>
        public static bool TryStuntHeight(float x, float z, float y, out float height)
        {
            height = 0f;
            if (!Contains(x, z))
            {
                return false;
            }
            EnsureSurfaces();
            bool found = false;
            float best = 0f;
            for (int i = 0; i < s_surfaces.Count; i++)
            {
                float h;
                if (SurfaceHeightAt(s_surfaces[i], x, z, y, out h) && (!found || h > best))
                {
                    best = h;
                    found = true;
                }
            }
            height = best;
            return found;
        }

        /// <summary>2D stunt height (GroundHeight.At(x, z)): the highest
        /// ramp/deck/slope surface in the footprint, no y test. Loops are
        /// excluded (see TryStuntHeight).</summary>
        public static bool TryStuntHeight(float x, float z, out float height)
        {
            height = 0f;
            if (!Contains(x, z))
            {
                return false;
            }
            EnsureSurfaces();
            bool found = false;
            float best = 0f;
            for (int i = 0; i < s_surfaces.Count; i++)
            {
                Surface s = s_surfaces[i];
                if (s.Kind == SurfaceKind.Loop || s.Kind == SurfaceKind.HalfLoop)
                {
                    continue;
                }
                float h;
                if (SurfaceHeightAt(s, x, z, float.MaxValue, out h) && (!found || h > best))
                {
                    best = h;
                    found = true;
                }
            }
            height = best;
            return found;
        }

        // --- loops (the loop lock in VehicleController) ---

        // Loop travel direction (world): the mesh-local +Z rotated by the
        // placement yaw. Loops are placed yaw 180, so travel is north (-Z).
        private static Vector3 LoopForward(Surface s)
        {
            float th = s.Yaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(th), 0f, Mathf.Cos(th));
        }

        // The loop's bottom (entry) point, in world coords: local
        // (trackCentreX, 0, loopCz) — the circle's lowest point, on the
        // ground. The track centre x is the middle of the local x range.
        private static Vector3 LoopEntryPoint(Surface s)
        {
            float trackCx = (s.Min.x + s.Max.x) * 0.5f;
            float th = s.Yaw * Mathf.Deg2Rad;
            float c = Mathf.Cos(th), sn = Mathf.Sin(th);
            float lx = trackCx, lz = s.LoopCz;
            float wx = lx * c + lz * sn;
            float wz = -lx * sn + lz * c;
            return new Vector3(
                s.Origin.x + wx * Scale * s.Scale.x,
                s.Origin.y,
                s.Origin.z + wz * Scale * s.Scale.z);
        }

        /// <summary>Loop entry check: is the vehicle at a loop's bottom
        /// point, heading into it at speed? Returns the loop index into
        /// the loop list (see LoopCount / LoopIsHalf), or -1.</summary>
        public static int TryLoopEntry(Vector3 pos, Vector3 forward, float speed)
        {
            if (!Contains(pos.x, pos.z) || speed < 5f)
            {
                return -1;
            }
            EnsureSurfaces();
            for (int i = 0; i < s_loops.Count; i++)
            {
                Surface s = s_loops[i];
                Vector3 entry = LoopEntryPoint(s);
                Vector3 toEntry = entry - pos;
                toEntry.y = 0f;
                // Within ~4 SU of the entry point, on the ground, heading
                // into the loop (forward within ~45 deg of loop travel).
                if (toEntry.magnitude > 4f * Scale)
                {
                    continue;
                }
                if (pos.y > s.Origin.y + 2f * Scale)
                {
                    continue;
                }
                if (Vector3.Dot(forward, LoopForward(s)) < 0.7f)
                {
                    continue;
                }
                return i;
            }
            return -1;
        }

        /// <summary>
        /// 2026-12-03 (build #82 — Jesse: Wall of Death / Loop
        /// Driving): the nearest loop's entry point + travel
        /// direction, so the Wall of Death maneuver can steer for
        /// it. False when no loop is built (or the caller is
        /// outside the area — the caller checks Contains itself).
        /// Same entry point TryLoopEntry uses (LoopEntryPoint), so
        /// steering for it lands the vehicle inside the entry
        /// window; the loop lock itself still decides the entry.
        /// </summary>
        public static bool NearestLoopEntry(Vector3 pos, out Vector3 entry, out Vector3 forward)
        {
            entry = Vector3.zero;
            forward = Vector3.forward;
            EnsureSurfaces();
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < s_loops.Count; i++)
            {
                Vector3 candidate = LoopEntryPoint(s_loops[i]);
                float d = (candidate - pos).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    entry = candidate;
                    forward = LoopForward(s_loops[i]);
                    found = true;
                }
            }
            return found;
        }

        public static int LoopCount
        {
            get { EnsureSurfaces(); return s_loops.Count; }
        }

        public static bool LoopIsHalf(int loopIndex)
        {
            EnsureSurfaces();
            return s_loops[loopIndex].Kind == SurfaceKind.HalfLoop;
        }

        // The loop angle theta (degrees, unwrapped): the vehicle's position
        // on the circle, 0 at the bottom (entry), 90 at the far face,
        // 180 at the top (inverted), 270 at the near face, 360 at the
        // bottom again (exit). Local frame: y = cy - R cos t,
        // z = cz + R sin t, so t = atan2(lz - cz, cy - ly).
        public static float LoopAngle(int loopIndex, Vector3 pos, float prevAngleDeg)
        {
            EnsureSurfaces();
            Surface s = s_loops[loopIndex];
            float lx, lz;
            ToLocal(s, PlanX(pos.x), PlanZ(pos.z), out lx, out lz);
            float ly = (pos.y - s.Origin.y) / (Scale * s.Scale.y);
            float t = Mathf.Atan2(lz - s.LoopCz, s.LoopCy - ly) * Mathf.Rad2Deg;
            if (t < 0f)
            {
                t += 360f;
            }
            // Unwrap against the previous angle: the shortest step, so the
            // angle runs continuously 0 -> 360 instead of jumping at the top.
            while (t - prevAngleDeg > 180f)
            {
                t -= 360f;
            }
            while (t - prevAngleDeg < -180f)
            {
                t += 360f;
            }
            return t;
        }

        /// <summary>Loop surface height at a world point while the loop
        /// lock is active. The branch (upper/lower half of the circle)
        /// comes from the loop angle, not from the vehicle's y — the two
        /// halves share z values, so y alone cannot tell them apart.
        /// False when the point is outside the loop's tube.</summary>
        public static bool LoopHeight(int loopIndex, float x, float z, float loopAngleDeg,
            out float height)
        {
            height = 0f;
            EnsureSurfaces();
            Surface s = s_loops[loopIndex];
            float lx, lz;
            ToLocal(s, PlanX(x), PlanZ(z), out lx, out lz);
            if (lx < s.Min.x || lx > s.Max.x)
            {
                return false;
            }
            float dz = lz - s.LoopCz;
            if (Mathf.Abs(dz) > s.LoopR + 1f)
            {
                return false;
            }
            // Clamp: at the circle's z-extremum (t = 90/270, the vertical
            // wall) the world->plan->local rotation round-trip can leave
            // |dz| a hair over R, which would make the sqrt NaN and drop
            // the vehicle off the loop mid-climb. A 1 SU margin is
            // negligible against the 64 SU tube.
            dz = Mathf.Clamp(dz, -s.LoopR, s.LoopR);
            float root = Mathf.Sqrt(s.LoopR * s.LoopR - dz * dz);
            // Upper half while cos(t) < 0 (t in 90..270), lower otherwise.
            float ly = Mathf.Cos(loopAngleDeg * Mathf.Deg2Rad) < 0f
                ? s.LoopCy + root
                : s.LoopCy - root;
            height = s.Origin.y + ly * Scale * s.Scale.y;
            return true;
        }

        // --- lazy build (VosskWorld pattern: one step per frame, the
        // built flag set only after every step succeeds) ---

        private static bool s_built;
        public static bool IsBuilt { get { return s_built; } }
        public static string LastBuildError { get; private set; }

        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Spine", "RampField", "Loops", "MegaRamps", "Gaps",
            "Gates", "Graveyard", "Rings", "Train", "Volcano",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            BuildTerrain, BuildSpine, BuildRampField, BuildLoops, BuildMegaRamps,
            BuildGaps, BuildGates, BuildGraveyard, BuildRings, BuildTrain,
            BuildVolcano,
        };

        public static void EnsureBuilt()
        {
            if (s_built)
            {
                return;
            }
            LastBuildError = null;
            for (int i = 0; i < s_stepRuns.Length; i++)
            {
                try
                {
                    s_stepRuns[i]();
                }
                catch (Exception e)
                {
                    LastBuildError = s_stepNames[i];
                    Debug.LogError("[StuntArea] Build step failed (" + s_stepNames[i] + "): " + e);
                    return;
                }
            }
            s_built = true;
            // 2026-12-02 (build #37): a world built while the player
            // is in space starts hidden (same rule as VosskWorld).
            SpaceVisibility.Reapply();
            Debug.Log("[StuntArea] Stunt area built (" + StuntPlacements.All.Length + " props).");
        }

        public static IEnumerator EnsureBuiltAsync()
        {
            if (s_built)
            {
                yield break;
            }
            LastBuildError = null;
            for (int i = 0; i < s_stepRuns.Length; i++)
            {
                if (LoadingScreen.IsCreated)
                {
                    LoadingScreen.Instance.SetProgress(
                        0.25f + 0.75f * i / s_stepRuns.Length,
                        "Building the stunt area…");
                }
                bool ok = true;
                try
                {
                    s_stepRuns[i]();
                }
                catch (Exception e)
                {
                    Debug.LogError("[StuntArea] Build step failed (" + s_stepNames[i] + "): " + e);
                    ok = false;
                }
                if (!ok)
                {
                    LastBuildError = s_stepNames[i];
                    yield break;
                }
                yield return null;
            }
            if (LoadingScreen.IsCreated)
            {
                LoadingScreen.Instance.SetProgress(1f, "Building the stunt area…");
            }
            s_built = true;
            // 2026-12-02 (build #37): see EnsureBuilt — a world
            // built while the player is in space starts hidden.
            SpaceVisibility.Reapply();
            Debug.Log("[StuntArea] Stunt area built (" + StuntPlacements.All.Length + " props).");
        }

        // --- build steps ---

        private static void BuildTerrain()
        {
            TerrainGenerator.EnsureStunt();
        }

        // Zone predicates on plan coords (the placements are in plan SU).
        private static bool InRect(StuntPlacement p, float minX, float maxX, float minZ, float maxZ)
        {
            return p.X >= minX && p.X <= maxX && p.Z >= minZ && p.Z <= maxZ;
        }

        private static void BuildSpine()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (p.Type == "big_straight" && !p.Surface && InRect(p, -60f, 60f, -520f, 520f))
                {
                    InstantiateProp(p, "StuntSpine");
                }
                else if (p.Type == "small_straight")
                {
                    InstantiateProp(p, "StuntSpine");
                }
            }
        }

        private static void BuildRampField()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (InRect(p, -650f, -140f, 100f, 500f))
                {
                    InstantiateProp(p, "StuntRampField");
                }
            }
        }

        private static void BuildLoops()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (p.Type == "big_looping" || p.Type == "small_looping" || p.Type == "big_half_loop")
                {
                    InstantiateProp(p, "StuntLoops");
                }
            }
        }

        private static void BuildMegaRamps()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (InRect(p, 240f, 560f, 60f, 520f))
                {
                    InstantiateProp(p, "StuntMegaRamps");
                }
            }
        }

        private static void BuildGaps()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if ((p.Type == "big_straight" && p.Surface) || p.Type == "gap_corona")
                {
                    InstantiateProp(p, "StuntGaps");
                }
            }
        }

        private static void BuildGates()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (p.Type == "checkpoint_plane")
                {
                    InstantiateProp(p, "StuntGates");
                }
            }
        }

        private static void BuildGraveyard()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (InRect(p, -650f, -140f, -450f, 60f))
                {
                    InstantiateProp(p, "StuntGraveyard");
                }
            }
        }

        private static void BuildRings()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (p.Type == "big_ring" || p.Type == "small_ring" || p.Type == "cylinder"
                    || p.Type == "wall" || p.Type == "wall_broken" || p.Type == "block")
                {
                    InstantiateProp(p, "StuntRings");
                }
            }
        }

        private static void BuildTrain()
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                if (p.Type == "rail" || p.Type == "train_tunnel" || p.Type == "train"
                    || p.Type == "bridge_low"
                    || (p.Type == "small_straight_ramp" && InRect(p, -100f, 100f, 280f, 340f)))
                {
                    InstantiateProp(p, "StuntTrain");
                }
            }
        }

        // J. Volcano pool (SW corner): no CD2 mesh exists — the game uses
        // stock primitives (flat red), so they are built here, not staged.
        // A lava pool, not a cone: there is no volcano-cone mesh in CD2.
        private static void BuildVolcano()
        {
            GameObject root = new GameObject("StuntVolcano");
            root.transform.position = new Vector3(WorldX(-560f), 0f, WorldZ(-500f));
            Material slabMat = WorldMaterials.Get(new Color(0.70f, 0.08f, 0.05f), 0f, 0.5f);
            // Volcano slab: 52.5 x 0.65 x 58.1, top just above the ground.
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "VolcanoSlab";
            slab.transform.SetParent(root.transform, false);
            slab.transform.localPosition = Vector3.zero;
            slab.transform.localScale = new Vector3(52.5f * Scale, 0.65f * Scale, 58.1f * Scale);
            UnityEngine.Object.Destroy(slab.GetComponent<Collider>());
            slab.GetComponent<MeshRenderer>().sharedMaterial = slabMat;
            // Deathzone lava slab under it: 48.8 x 0.7 x 51.6.
            GameObject death = GameObject.CreatePrimitive(PrimitiveType.Cube);
            death.name = "VolcanoDeathzone";
            death.transform.SetParent(root.transform, false);
            death.transform.localPosition = Vector3.zero;
            death.transform.localScale = new Vector3(48.8f * Scale, 0.7f * Scale, 51.6f * Scale);
            UnityEngine.Object.Destroy(death.GetComponent<Collider>());
            death.GetComponent<MeshRenderer>().sharedMaterial = slabMat;
            // Lava surface: flat red plane 47.1 x 60.2 SU at y +2 SU, glowing.
            // The Plane primitive is 10x10 units, so the scale is size/10.
            Material lavaMat = WorldMaterials.GetEmissive(new Color(1.0f, 0.15f, 0.05f), false);
            GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lava.name = "VolcanoLava";
            lava.transform.SetParent(root.transform, false);
            lava.transform.localPosition = new Vector3(0f, WorldY(2f), 0f);
            lava.transform.localScale = new Vector3(47.1f * Scale / 10f, 1f, 60.2f * Scale / 10f);
            UnityEngine.Object.Destroy(lava.GetComponent<Collider>());
            lava.GetComponent<MeshRenderer>().sharedMaterial = lavaMat;
        }

        // --- prop instantiation (PropPlacer pattern) ---

        private static readonly Dictionary<string, Material> s_propMaterials =
            new Dictionary<string, Material>();

        private static GameObject s_root;
        private static readonly Dictionary<string, GameObject> s_parents =
            new Dictionary<string, GameObject>();

        private static Material PropMaterial(string type)
        {
            Material mat;
            if (s_propMaterials.TryGetValue(type, out mat))
            {
                return mat;
            }
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.5f);
            Texture2D albedo = Resources.Load<Texture2D>("CD2Stunts/" + type + "/" + type);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
            }
            else
            {
                Debug.LogWarning("[StuntArea] Albedo texture not found at Resources/CD2Stunts/"
                    + type + "/" + type + " — flat colour used.");
            }
            // Single quads must read from both sides (the race-gate
            // banners face the drivers; the gap coronas lie flat).
            if (type == "checkpoint_plane" || type == "gap_corona")
            {
                mat.SetFloat("_CullMode", 0f);
            }
            s_propMaterials[type] = mat;
            return mat;
        }

        private static void InstantiateProp(StuntPlacement p, string parentName)
        {
            Mesh mesh = Resources.Load<Mesh>("CD2Stunts/" + p.Type + "/" + p.Type);
            if (mesh == null)
            {
                Debug.LogError("[StuntArea] Model missing: Resources/CD2Stunts/"
                    + p.Type + "/" + p.Type + " — skipped.");
                return;
            }
            if (s_root == null)
            {
                s_root = new GameObject("StuntArea");
            }
            GameObject parent;
            if (!s_parents.TryGetValue(parentName, out parent))
            {
                parent = new GameObject(parentName);
                parent.transform.SetParent(s_root.transform, false);
                s_parents[parentName] = parent;
            }
            GameObject go = new GameObject(p.Type);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = new Vector3(WorldX(p.X), WorldY(p.Y), WorldZ(p.Z));
            go.transform.rotation = Quaternion.Euler(p.Pitch, p.Yaw, 0f);
            go.transform.localScale = new Vector3(
                p.Scale.x * Scale, p.Scale.y * Scale, p.Scale.z * Scale);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = PropMaterial(p.Type);
            // No colliders: drivable surfaces work via GroundHeight, and
            // piles/walls/blocks are visual only (like trees).
        }

        /// <summary>Build #29: recolors the gap_corona prop nearest
        /// a world position (a first gap hit turns it gold, §4.4).
        /// The material is shared per type, so the prop gets its own
        /// cloned material — the other corona keeps its colour. The
        /// gold tints the corona's texture (URP Lit multiplies
        /// _BaseColor over _BaseMap).</summary>
        public static void RecolorGapCorona(Vector3 worldPos, Color color)
        {
            GameObject parent;
            if (!s_parents.TryGetValue("StuntGaps", out parent) || parent == null)
            {
                return;
            }
            GameObject best = null;
            float bestDist = float.MaxValue;
            foreach (Transform child in parent.transform)
            {
                if (child.name != "gap_corona")
                {
                    continue;
                }
                float d = Vector3.Distance(child.position, worldPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = child.gameObject;
                }
            }
            if (best == null)
            {
                return;
            }
            MeshRenderer renderer = best.GetComponent<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterial == null)
            {
                return;
            }
            Material mat = new Material(renderer.sharedMaterial);
            mat.SetColor("_BaseColor", color);
            renderer.sharedMaterial = mat;
        }
    }
}
