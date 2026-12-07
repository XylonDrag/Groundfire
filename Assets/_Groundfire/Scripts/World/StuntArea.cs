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
// Build #103 (2026-12-04, Jesse): the area is now an EXACT COPY of
// CD2 Level One (LVL1. Canyons&Desert, scene level3) — 457 placed
// instances from crashdrive2/level1_layout/lvl1_placements.json, real
// Unity terrain from the 257x257 heightmap, the western town, the train
// line, the two HugeRamp staircases (rotated slopes), the Stuntbox, the
// real RaceTrack1/2 and the 7 real named gaps. The #27 composite (its
// invented zones, rings, piles, f16 wrecks, Volcano) is GONE — none of
// it is in Level One. New rect x 60000..61500, z 0..1500 (1500x1500).
// Colliders (build #120): every Solid prop (347) carries a BoxCollider
// sized from its mesh bounds — the #103/#115 non-convex MeshCollider
// never proved solid on device (Jesse drives through on #119). Ramps/
// loops/decks/slopes drive on analytic surfaces and carry no collider
// (a box would fight the surface). Cacti, banners, coronas, campfires
// and firepoints are non-solid, per CD2's own collider set. Train: static.
//
// Layout (plan SU, x = east, z = south, y = up; world = origin + plan*Scale):
//   Western town (x ~100..700, z ~100..1200, two clusters)  Cacti/rocks
//   scattered  Train line (rail x67, tunnels x2, train x1, z ~30..1390)
//   HugeRamp staircases (x ~600..1350, z ~145..940, tops ~218/227 m)
//   Stuntbox (x ~1205..1334, z ~1302..1399, base 115.6, roof 147.6)
//   3x big_looping + 1x big_half_loop  RaceTrack1 (11 gates) + RaceTrack2
//   (12 gates)  7 named gaps + 3 loop gaps  Spawnpoint1 (1083.5, 974.1).
//
// Ground follow: ramps/decks/slopes work through GroundHeight.At (the
// stunt branch there); loops need a pitch override (FollowGround clamps
// pitch to +-20 deg, so a vehicle cannot invert from height samples
// alone) — the loop lock in VehicleController (StuntLoop state) drives
// the pitch from the loop angle instead, and the height from the circle.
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

        // Build #103 (2026-12-04, Jesse): LVL1 is 1500x1500 (plan
        // 0..1500, 0..1500) — the #87 rect (1520x1250) does not fit it.
        // Plan span x 0..1500, z 0..1500 (props to -42/+1561 with
        // extents, yaw-aware) -> world x 60000..61500, z 0..1500.
        // Clear of Terran terrain (x -3300..3300), Vossk terrain
        // (x 16700..23300), the inter-world corridor (x ~7000..29000)
        // and both space boxes.
        public const float RectMinX = 60000f;
        public const float RectMaxX = 61500f;
        public const float RectMinZ = 0f;
        public const float RectMaxZ = 1500f;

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

        // Build #103: the #87 rect (the composite area, x 59300..60820,
        // z -650..600) — only for the #103 save migration (see
        // StuntGate.OnApplySaveData): a save in the #87 rect but outside
        // the new LVL1 rect is moved to the new arrival point (the old
        // arrival sat inside the west canyon wall in the exact copy).
        public const float PrevRectMinX = 59300f;
        public const float PrevRectMaxX = 60820f;
        public const float PrevRectMinZ = -650f;
        public const float PrevRectMaxZ = 600f;

        public static bool ContainsPrevRect(float x, float z)
        {
            return x >= PrevRectMinX && x <= PrevRectMaxX && z >= PrevRectMinZ && z <= PrevRectMaxZ;
        }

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
            // Deck only: the deck's local height (spec Max.y, unless the
            // placement overrides it — big_corner_top decks on its bottom
            // plate, local y 0, not its unreachable top plate).
            public float DeckY;
            // Slope only, in PLAN coords: the ramp runs from
            // (SlopeOriginX, SlopeOriginZ, SlopeYBottom) along Yaw for
            // SlopeLength, SlopeWidth across, rising to SlopeYTop.
            // Build #103: LVL1's two HugeRamp staircases are rotated
            // (yaw +41 and -139), so the old axis-aligned form (a rect
            // varying with z) cannot express them.
            public float SlopeOriginX, SlopeOriginZ, SlopeYaw;
            public float SlopeLength, SlopeWidth, SlopeYBottom, SlopeYTop;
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
                s.DeckY = float.IsNaN(p.DeckY) ? spec.Max.y : p.DeckY;
                switch (spec.Kind)
                {
                    case StuntSurfaceKind.Ramp: s.Kind = SurfaceKind.Ramp; break;
                    case StuntSurfaceKind.Loop: s.Kind = SurfaceKind.Loop; break;
                    case StuntSurfaceKind.HalfLoop: s.Kind = SurfaceKind.HalfLoop; break;
                    case StuntSurfaceKind.Flat: s.Kind = SurfaceKind.Deck; break;
                    default: s.Kind = SurfaceKind.Deck; break;
                }
                // big_straight decks are Flat/None kinds placed as decks:
                // a flat rect at the slab's top. Ramps/loops keep their
                // measured kind.
                if (p.Type == "big_straight")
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
                s.SlopeOriginX = slope.OriginX;
                s.SlopeOriginZ = slope.OriginZ;
                s.SlopeYaw = slope.Yaw;
                s.SlopeLength = slope.Length;
                s.SlopeWidth = slope.Width;
                s.SlopeYBottom = slope.YBottom;
                s.SlopeYTop = slope.YTop;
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
                // Rotated slope (build #103): translate to the slope
                // origin in plan coords, rotate by -yaw into the slope's
                // frame — lz along the ascent (0..Length), lx across
                // (-Width/2..Width/2) — then lerp the height.
                float px = PlanX(x), pz = PlanZ(z);
                float dx = px - s.SlopeOriginX, dz = pz - s.SlopeOriginZ;
                float th = s.SlopeYaw * Mathf.Deg2Rad;
                float c = Mathf.Cos(th), sn = Mathf.Sin(th);
                float lx = dx * c - dz * sn;
                float lz = dx * sn + dz * c;
                if (lx < -s.SlopeWidth * 0.5f || lx > s.SlopeWidth * 0.5f
                    || lz < 0f || lz > s.SlopeLength)
                {
                    return false;
                }
                float t = lz / s.SlopeLength;
                height = WorldY(Mathf.Lerp(s.SlopeYBottom, s.SlopeYTop, t));
                return y >= height - RampTolerance;
            }
            float planX = PlanX(x), planZ = PlanZ(z);
            float lx2, lz2;
            ToLocal(s, planX, planZ, out lx2, out lz2);
            if (lx2 < s.Min.x || lx2 > s.Max.x || lz2 < s.Min.z || lz2 > s.Max.z)
            {
                return false;
            }
            if (s.Kind == SurfaceKind.Ramp)
            {
                height = s.Origin.y + ProfileHeight(s.Profile, lz2) * Scale * s.Scale.y;
                return y >= height - RampTolerance;
            }
            // Deck: flat rect at the deck's local height (spec Max.y,
            // unless the placement overrides it — big_corner_top).
            height = s.Origin.y + s.DeckY * Scale * s.Scale.y;
            return y >= height - 0.5f;
        }

        /// <summary>Y-aware stunt height (GroundHeight.At(x, z, y)).
        /// The highest applicable surface wins; false when no surface
        /// applies (the caller falls through to the terrain).</summary>
        public static bool TryStuntHeight(float x, float z, float y, out float height)
        {
            height = 0f;
            // 2026-12-07 (build #213): the analytic surfaces are CD2
            // content — on Mars (not in the stunt area) the rect is
            // Mars land, so no ramp/deck/slope may answer here; the
            // caller falls through to the Mars terrain height.
            if (!PlayerInStuntArea())
            {
                return false;
            }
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
            // 2026-12-07 (build #213): see the y-aware overload —
            // the analytic surfaces answer only for a stunt-area
            // player; on Mars the rect is Mars land.
            if (!PlayerInStuntArea())
            {
                return false;
            }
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
            // 2026-12-07 (build #213): loop entry is CD2 content —
            // no loop may engage on Mars.
            if (!PlayerInStuntArea())
            {
                return -1;
            }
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
            // 2026-12-07 (build #213): no loop to steer for on Mars.
            if (!PlayerInStuntArea())
            {
                return false;
            }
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
            // 2026-12-07 (build #213): the loop lock owns Mars
            // land, not the loop tube, when not in the stunt area.
            if (!PlayerInStuntArea())
            {
                return false;
            }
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

        /// <summary>Build #103 (NPC stunt driving): a point ON a loop's
        /// circle at a given angle, plus the travel tangent there — the
        /// same circle LoopAngle/LoopHeight use (local y = cy - R cos t,
        /// z = cz + R sin t; the tangent is d/dt of that, rotated by the
        /// placement yaw into world space). NPCs traverse loops with this
        /// instead of the player's loop lock: position from the angle,
        /// pitch from the tangent, exit at 360 (180 for a half-loop).</summary>
        public static void LoopPoint(int loopIndex, float angleDeg,
            out Vector3 pos, out Vector3 tangent)
        {
            EnsureSurfaces();
            Surface s = s_loops[loopIndex];
            float t = angleDeg * Mathf.Deg2Rad;
            float trackCx = (s.Min.x + s.Max.x) * 0.5f;
            // Local point on the circle.
            float lx = trackCx;
            float ly = s.LoopCy - s.LoopR * Mathf.Cos(t);
            float lz = s.LoopCz + s.LoopR * Mathf.Sin(t);
            // Local tangent (direction of travel, d/dt): (0, R sin t, R cos t).
            float tx = 0f;
            float ty = s.LoopR * Mathf.Sin(t);
            float tz = s.LoopR * Mathf.Cos(t);
            float th = s.Yaw * Mathf.Deg2Rad;
            float c = Mathf.Cos(th), sn = Mathf.Sin(th);
            // Unity Y rotation: world = R(yaw) * local, i.e.
            // wx = lx*c + lz*sn, wz = -lx*sn + lz*c (see LoopEntryPoint).
            float wx = lx * c + lz * sn;
            float wz = -lx * sn + lz * c;
            float wtx = tx * c + tz * sn;
            float wtz = -tx * sn + tz * c;
            pos = new Vector3(
                s.Origin.x + wx * Scale * s.Scale.x,
                s.Origin.y + ly * Scale * s.Scale.y,
                s.Origin.z + wz * Scale * s.Scale.z);
            tangent = new Vector3(
                wtx * Scale * s.Scale.x, ty * Scale * s.Scale.y,
                wtz * Scale * s.Scale.z).normalized;
        }

        // --- lazy build (VosskWorld pattern: one step per frame, the
        // built flag set only after every step succeeds) ---

        private static bool s_built;
        public static bool IsBuilt { get { return s_built; } }
        public static string LastBuildError { get; private set; }

        private static readonly string[] s_stepNames = new string[]
        {
            "Terrain", "Town", "Nature", "Ramps", "Loops", "Gaps",
            "Gates", "Train", "Markers",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            BuildTerrain, BuildTown, BuildNature, BuildRamps, BuildLoops,
            BuildGaps, BuildGates, BuildTrain, BuildMarkers,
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
            // 2026-12-07 (build #213): the parents were just created
            // active — force the mode now, or a Mars build would show
            // the CD2 meshes until the mode next changed.
            ApplyStuntMode(true);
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
            // 2026-12-07 (build #213): see EnsureBuilt — force the
            // mode now, the parents were just created active.
            ApplyStuntMode(true);
            Debug.Log("[StuntArea] Stunt area built (" + StuntPlacements.All.Length + " props).");
        }

        // --- stunt mode (build #213) ---
        //
        // 2026-12-07 (build #213, Jesse — "get rid of all the crash
        // drive meshes from mars except for the bones" + "keep all
        // the rock meshes"): the CD2 rect (x 60000..61500, z 0..1500)
        // is ALSO Mars land (Mars = Terran +60,000 X), and the area
        // is built exactly once at fixed coordinates — there is no
        // separate Mars copy to delete. So the area is one set of
        // objects with two modes: a stunt-area player sees all of
        // it; a Mars player sees bare rust land with only the Bones
        // piles and the rock meshes. The mode flips the prop
        // parents, the terrain pair (TerrainStunt vs the Mars rect
        // patch) and the stunt return gate, and gates the analytic
        // drive surfaces above — so a removed ramp leaves no
        // invisible wall, and a Mars driver never snaps onto one.
        //
        // The mode is the gate flag AND the current world. The flag
        // alone is stale after a Kahdor jump out of the area
        // (NpcSpawner's note: the flag is only set/cleared by the
        // gate teleports, so a Kahdor jump to a Mars town leaves it
        // true) — CurrentWorld is the authority on which world the
        // player is actually in (the gate transit never changes it:
        // a CD2 run records Terran; every Kahdor/gate jump sets
        // it). A stale-true flag on Mars still reads "not in the
        // stunt area". (This also closes the same hole for #209's
        // rings, which read the flag alone.)
        public static bool PlayerInStuntArea()
        {
            return StuntGate.IsInStuntArea
                && GameManager.CurrentWorld == WorldId.Terran;
        }

        private static bool s_modeApplied;
        private static bool s_modeInStunt;

        private static void SetParentActive(string parentName, bool active)
        {
            GameObject parent;
            if (!s_parents.TryGetValue(parentName, out parent) || parent == null)
            {
                return;
            }
            parent.SetActive(active);
        }

        /// <summary>Applies the current stunt mode to every CD2
        /// object. Cached: a no-op unless the mode changed, so the
        /// per-frame poll in StuntGate.Update is free. Pass force to
        /// re-apply after a (re)build, when the parents were just
        /// created active and the cache cannot know that.</summary>
        public static void ApplyStuntMode(bool force = false)
        {
            bool inStunt = PlayerInStuntArea();
            if (!force && s_modeApplied && inStunt == s_modeInStunt)
            {
                return;
            }
            s_modeApplied = true;
            s_modeInStunt = inStunt;
            // Bones + rocks stay in both modes (Mars keeps them);
            // every other parent is CD2 content, visible only for
            // a stunt-area player. A hidden parent hides its
            // children's BoxColliders with it (Unity disables
            // colliders on inactive GameObjects), so no invisible
            // wall is left behind.
            SetParentActive("StuntBones", true);
            SetParentActive("StuntRocks", true);
            SetParentActive("StuntTown", inStunt);
            SetParentActive("StuntNature", inStunt);
            SetParentActive("StuntRamps", inStunt);
            SetParentActive("StuntLoops", inStunt);
            SetParentActive("StuntGaps", inStunt);
            SetParentActive("StuntGates", inStunt);
            SetParentActive("StuntTrain", inStunt);
            SetParentActive("StuntMarkers", inStunt);
            // The terrain pair + the return gate follow the same
            // mode (the Terran gate is Terran land, never touched).
            TerrainGenerator.SetStuntRectMode(inStunt);
            if (StuntGate.ReturnGateRoot != null)
            {
                StuntGate.ReturnGateRoot.SetActive(inStunt);
            }
        }

        // --- build steps (build #103: LVL1, one step per frame) ---

        private static void BuildTerrain()
        {
            TerrainGenerator.EnsureStunt();
        }

        // Place every placement whose type is in the set, under one parent.
        private static void PlaceTypes(string parentName, params string[] types)
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                for (int i = 0; i < types.Length; i++)
                {
                    if (p.Type == types[i])
                    {
                        InstantiateProp(p, parentName);
                        break;
                    }
                }
            }
        }

        // Western town (two clusters): buildings, fences, chests, gallows,
        // mine, campfires, firepoints, graveyard props.
        // 2026-12-07 (build #213, Jesse — CD2 meshes off Mars except
        // the bones): the Bones pile is NOT town content for the
        // mode — it gets its own parent ("StuntBones") below, so it
        // stays on Mars while the town hides.
        private static void BuildTown()
        {
            PlaceTypes("StuntTown",
                "house", "hotel", "bank", "salloon", "jail", "tipi",
                "water_tower", "windmill", "mine", "galgen", "WoodChest",
                "Fence_04", "Fence_06", "campfire", "firepoint",
                "Cow_Head", "Skeleton02", "Skull01", "Scythe01",
                "Throne_01");
            PlaceTypes("StuntBones", "Bones");
        }

        // Scattered nature: cacti and rocks.
        // 2026-12-07 (build #213, Jesse — "keep all the rock
        // meshes"): the rocks get their own parent ("StuntRocks"),
        // so they stay on Mars while the cacti hide with the rest.
        private static void BuildNature()
        {
            PlaceTypes("StuntRocks", "Rock_06", "Rock_06_Grp");
            PlaceTypes("StuntNature", "polySurface8");
        }

        // Every drivable surface and its ramps: ramps, loops' approach
        // ramps, decks (big_straight), corners, the HugeRamp staircase
        // steps (their surface is the rotated Slope, the slabs are visual).
        private static void BuildRamps()
        {
            PlaceTypes("StuntRamps",
                "big_ramp", "big_ramp_half", "small_ramp", "small_ramp_half",
                "inverse_small_ramp", "mine_cart_ramp", "mine_cart_tilt",
                "big_straight", "big_corner", "big_corner_top");
        }

        private static void BuildLoops()
        {
            PlaceTypes("StuntLoops", "big_looping", "big_half_loop");
        }

        private static void BuildGaps()
        {
            PlaceTypes("StuntGaps", "gap_corona");
        }

        private static void BuildGates()
        {
            PlaceTypes("StuntGates", "checkpoint_plane");
        }

        // Train line: rails, tunnels, the train itself, mine carts, wagons.
        private static void BuildTrain()
        {
            PlaceTypes("StuntTrain",
                "rail", "train_tunnel", "train", "mine_cart",
                "wagon", "wagon_burned", "wagon_crashed");
        }

        // Flat markers: the ShadyDealer path planes, the WallOfFame plaque
        // and the M2H logo (all single quads / a thin plaque).
        private static void BuildMarkers()
        {
            PlaceTypes("StuntMarkers", "Plane", "plane_walloffame", "rounded_corner_logo");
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
            // banners face the drivers; the gap coronas lie flat; the
            // path/dealer markers and the WallOfFame plaque are vertical
            // quads seen from either side; the firepoint glow patches
            // lie flat on the ground). The M2H logo is a closed rounded
            // box, not a quad — it needs no double-siding.
            if (type == "checkpoint_plane" || type == "gap_corona"
                || type == "Plane" || type == "plane_walloffame"
                || type == "firepoint")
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
            go.transform.rotation = Quaternion.Euler(p.Pitch, p.Yaw, p.Roll);
            go.transform.localScale = new Vector3(
                p.Scale.x * Scale, p.Scale.y * Scale, p.Scale.z * Scale);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = PropMaterial(p.Type);
            // Build #120: every Solid prop gets a BoxCollider sized
            // from the MESH's own bounds — never a MeshCollider, never
            // the spec bounds. (#119: Jesse drives straight through
            // the stunt meshes. The #115 data was right — 347 Solid —
            // but the runtime path was not: a non-convex MeshCollider
            // plus the single 2.4 m ClosestPoint push-out never proved
            // solid on device, and a hollow CD2 shell with door/window
            // openings gives the push-out nothing to push against.
            // A box is Unity's most robust collider path: no cooking,
            // exact ClosestPoint, correct under non-uniform scale.
            // The spec bounds must NOT be used here: they are
            // X-mirrored vs the OBJs (54/79 specs — the converter
            // mirrors X), so a spec-centred box lands on the wrong
            // side for asymmetric meshes (a house box would sit ~9 m
            // off its mesh); mesh.bounds is measured from the mesh
            // itself, so it is always right. Thin quads (the WallOfFame
            // plaque) get a 0.1 m minimum thickness so the box has
            // volume. Ramps, loops, decks and slopes carry NO collider:
            // the analytic drive surfaces own them, and a box there
            // would shove the car off the slope. Triggers stay
            // triggers (they are not placed as props). The push-out
            // lives in VehicleController.ResolveCollisions (same
            // pattern as TownBuilder / HangarExterior).
            if (p.Solid)
            {
                BoxCollider box = go.AddComponent<BoxCollider>();
                Vector3 bsize = mesh.bounds.size;
                box.center = mesh.bounds.center;
                box.size = new Vector3(
                    Mathf.Max(bsize.x, 0.1f),
                    Mathf.Max(bsize.y, 0.1f),
                    Mathf.Max(bsize.z, 0.1f));
            }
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
