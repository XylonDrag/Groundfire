// Groundfire — Terran stunt park (build #221, 2026-12-07, Jesse:
// "remove all of the crash drive meshes and put all new driving
// and flying stunts meshes that actually work").
//
// The Crash Drive 2 Level One copy (build #103: 457 placed CD2
// meshes, LVL1 terrain, western town, train line, HugeRamp
// staircases, Stuntbox, RaceTrack1/2, 7 named gaps) is GONE —
// replaced by an all-new stunt park built procedurally from
// StuntParkLayout.cs (geometry) + StuntParkMeshes.cs (meshes).
// Every stunt is real geometry with a matching analytic surface
// (the old #27/#103 pattern): a driving loop the car can
// actually drive around (loop lock), ramps the car can launch
// off and land from, a banked turn, a half-pipe, a slalom, a
// spiral corkscrew, and a flying ring course. A mesh you cannot
// traverse is decoration, not a stunt — each one is proven
// traversable by simulation (see BUILD221_NOTES.md).
//
// What stays from the CD2 area (Jesse's #213 keep order): the
// Bones piles (3) + the rock meshes (59) — they are landscape
// props, not stunt content, and removing them from Terran would
// also remove them from Mars (one object set). Their meshes
// (Resources/CD2Stunts/Bones, Rock_06, Rock_06_Grp) are the
// only CD2 meshes left; every other CD2Stunts folder is deleted.
// The gate transit (in/out) is unchanged — that is how the
// player gets in and out. The return gate's visuals are
// StuntGate's own (grey-silver ring, magenta disc), not CD2.
//
// THE ARENA FLOOR: flat at StuntParkLayout.FloorY = 10 m. The
// LVL1 terrain in this rect rises to 162 m, so the flat floor
// replaces it for a stunt player: GroundHeight.At returns
// FloorY inside the rect while in the stunt area, and
// ApplyStuntMode hides the TerrainStunt mesh while in the area.
// TerrainGenerator.cs is NOT touched (brief constraint) — the
// LVL1 grid still feeds SampleHeight for everything outside the
// stunt area, and Mars land is untouched (the rect is Mars land
// when the player is not in the stunt area, exactly as #213
// set it up). Terran-only: no Vossk stunt area exists (build
// #27 predates the standing every-world rule; a Vossk copy is a
// separate decision for Jesse, not this build).
//
// Layout (plan coords, x = east, z = south, y = up; world =
// origin + plan): the driving circuit runs clockwise — east leg
// (x=1200, northbound) -> spiral at the NE -> deck jump ->
// north leg (z=300, westbound) -> big-air jump -> NW banked
// turn -> west leg (x=300, southbound) -> loop -> half-loop ->
// south leg (z=1200, eastbound) -> half-pipe -> slalom -> SE
// corner -> back to the start. The flying course ("Sky Loop")
// runs north above the west leg (x=300) at 90-210 m. Gate
// arrival (1083, 974), return gate (1147, 974), clear corridor
// x 1020-1200, z 900-1050.
//
// Ground follow: ramps/decks/banked arcs/helix work through
// GroundHeight.At (the stunt branch there); loops need a pitch
// override (FollowGround clamps pitch to +-20 deg, so a vehicle
// cannot invert from height samples alone) — the loop lock in
// VehicleController (StuntLoop state) drives the pitch from the
// loop angle instead, and the height from the circle.
//
// No downloaded models — every mesh is procedural, so no new
// credits entries are needed. The M2H CreditsUI entry stays:
// it credits the 35 CD2 garage vehicles, which are untouched.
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
        // Build #407: render-space (logical 60000 - OriginX).
        public static float OriginX { get { return 60000f - WorldData.OriginX; } }
        public const float OriginZ = 0f;

        // Build #103 (2026-12-04, Jesse): LVL1 is 1500x1500 (plan
        // 0..1500, 0..1500) — the #87 rect (1520x1250) does not fit it.
        // Plan span x 0..1500, z 0..1500 (props to -42/+1561 with
        // extents, yaw-aware) -> world x 60000..61500, z 0..1500.
        // Clear of Terran terrain (x -3300..3300), Vossk terrain
        // (x 16700..23300), the inter-world corridor (x ~7000..29000)
        // and both space boxes.
        public static float RectMinX { get { return 60000f - WorldData.OriginX; } }
        public static float RectMaxX { get { return 61500f - WorldData.OriginX; } }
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
            // Build #407: save migration speaks LOGICAL coords
            // (the stunt save's world is Terran, origin 0, but
            // keep the literal so the remap can never drift).
            float planX = (oldPos.x - 60000f) / OldScale;
            float planZ = (oldPos.z - OriginZ) / OldScale;
            return new Vector3(60000f + planX * Scale, oldPos.y / OldScale, OriginZ + planZ * Scale);
        }

        public static bool Contains(float x, float z)
        {
            return x >= RectMinX && x <= RectMaxX && z >= RectMinZ && z <= RectMaxZ;
        }

        // Plan -> world helpers.
        public static float WorldX(float planX) { return OriginX + planX * Scale; }

        // Build #407: the cached loop origins are render
        // positions; drop the cache on an origin shift so they
        // recompute through WorldX in the new render space.
        static StuntArea()
        {
            WorldData.OnOriginShifted += delegate(float deltaX)
            {
                s_surfaces = null;
                s_loops = null;
            };
        }
        public static float WorldZ(float planZ) { return OriginZ + planZ * Scale; }
        public static float WorldY(float planY) { return planY * Scale; }
        public static float PlanX(float worldX) { return (worldX - OriginX) / Scale; }
        public static float PlanZ(float worldZ) { return (worldZ - OriginZ) / Scale; }

        // A ramp counts as ground only when the vehicle is at or above it
        // (minus this tolerance): a vehicle on the ground under an
        // elevated ramp must NOT snap up onto it. 7.5 m covers the
        // steepest entry step while staying far below a tall kicker.
        public const float RampTolerance = 7.5f;

        // The helix's tolerance is the deck rule (0.5 m), NOT the ramp
        // rule: the helix's first turn is only 0-7 m above the arena
        // floor, so the 7.5 m ramp tolerance would snap a floor driver
        // up onto it. A vehicle must be at the helix's height to count.
        public const float HelixTolerance = 0.5f;

        // --- drivable surfaces (built from StuntParkLayout) ---

        private enum SurfaceKind { Ramp, Loop, HalfLoop, Deck, BankedArc, Helix }

        private struct Surface
        {
            public SurfaceKind Kind;
            // Placement (world): origin + yaw + per-instance scale.
            public Vector3 Origin;
            public float Yaw;
            public Vector3 Scale;
            // Spec (local): footprint + profile / loop / deck top.
            public Vector3 Min;
            public Vector3 Max;
            public Vector2[] Profile;
            public float LoopCy, LoopCz, LoopR;
            // Deck only: the deck's local height.
            public float DeckY;
            // BankedArc only, in PLAN coords: the arc runs around
            // (BankedCentreX, BankedCentreZ) at BankedRadius, width
            // BankedWidth, from BankedStartAngle to BankedEndAngle
            // (degrees, atan2 in the x/z plane). The centreline sits
            // at BankedBaseY; the road banks by BankedTan (outer edge
            // higher). BankedBaseY is set so the INNER edge is exactly
            // at the arena floor — the car rolls onto the pad, never
            // under it.
            public float BankedCentreX, BankedCentreZ, BankedRadius, BankedWidth;
            public float BankedBaseY, BankedTan;
            public float BankedStartAngle, BankedEndAngle;
            // Helix only, in PLAN coords: the spiral runs around
            // (HelixCentreX, HelixCentreZ) at HelixRadius, width
            // HelixWidth, from HelixStartAngle sweeping
            // HelixTotalAngle degrees, climbing HelixBottomY ->
            // HelixTopY.
            public float HelixCentreX, HelixCentreZ, HelixRadius, HelixWidth;
            public float HelixBottomY, HelixTopY;
            public float HelixStartAngle, HelixTotalAngle;
        }

        private static List<Surface> s_surfaces;
        private static List<Surface> s_loops; // loop / half-loop surfaces only

        private static Surface ParkRamp(float originPlanX, float originPlanY, float originPlanZ,
            float yaw, float minX, float maxY, float maxZ, Vector2[] profile)
        {
            Surface s = new Surface();
            s.Kind = SurfaceKind.Ramp;
            s.Origin = new Vector3(WorldX(originPlanX), WorldY(originPlanY), WorldZ(originPlanZ));
            s.Yaw = yaw;
            s.Scale = Vector3.one;
            s.Min = new Vector3(minX, 0f, 0f);
            s.Max = new Vector3(-minX, maxY, maxZ);
            s.Profile = profile;
            return s;
        }

        private static void EnsureSurfaces()
        {
            if (s_surfaces != null)
            {
                return;
            }
            s_surfaces = new List<Surface>();
            s_loops = new List<Surface>();
            float floorY = StuntParkLayout.FloorY;

            // --- 1. Loop-the-loop (driving): full torus road, R 15.
            // Local frame: origin at the loop's plan origin, yaw 180
            // (travel north). The circle centre is local (15, 15);
            // the road is 8 wide (local x 11..19), the tube 30 tall.
            Surface loop = new Surface();
            loop.Kind = SurfaceKind.Loop;
            loop.Origin = new Vector3(WorldX(StuntParkLayout.LoopOriginX), floorY, WorldZ(StuntParkLayout.LoopOriginZ));
            loop.Yaw = StuntParkLayout.LoopYaw;
            loop.Scale = Vector3.one;
            loop.Min = new Vector3(11f, 0f, 0f);
            loop.Max = new Vector3(19f, 30f, 30f);
            loop.LoopCy = StuntParkLayout.LoopRadius;
            loop.LoopCz = StuntParkLayout.LoopRadius;
            loop.LoopR = StuntParkLayout.LoopRadius;
            s_surfaces.Add(loop);
            s_loops.Add(loop);

            // --- 2. Half-loop (driving): same radius, half torus.
            Surface halfLoop = new Surface();
            halfLoop.Kind = SurfaceKind.HalfLoop;
            halfLoop.Origin = new Vector3(WorldX(StuntParkLayout.HalfLoopOriginX), floorY, WorldZ(StuntParkLayout.HalfLoopOriginZ));
            halfLoop.Yaw = StuntParkLayout.HalfLoopYaw;
            halfLoop.Scale = Vector3.one;
            halfLoop.Min = new Vector3(11f, 0f, 0f);
            halfLoop.Max = new Vector3(19f, 30f, 30f);
            halfLoop.LoopCy = StuntParkLayout.HalfLoopRadius;
            halfLoop.LoopCz = StuntParkLayout.HalfLoopRadius;
            halfLoop.LoopR = StuntParkLayout.HalfLoopRadius;
            s_surfaces.Add(halfLoop);
            s_loops.Add(halfLoop);

            // --- 3. Big-air jump (driving): launch ramp facing west
            // (30 deg takeoff), 30 m gap, landing ramp descending west.
            s_surfaces.Add(ParkRamp(
                StuntParkLayout.JumpLaunchOriginX, floorY, StuntParkLayout.JumpLaunchOriginZ,
                StuntParkLayout.JumpLaunchYaw,
                -StuntParkLayout.JumpLaunchWidth * 0.5f, 10.5f, 30f,
                new Vector2[] { new Vector2(0f, 0f), new Vector2(8f, 0.8f), new Vector2(16f, 3.2f), new Vector2(24f, 7.0f), new Vector2(30f, 10.5f) }));
            s_surfaces.Add(ParkRamp(
                StuntParkLayout.JumpLandingOriginX, floorY, StuntParkLayout.JumpLandingOriginZ,
                StuntParkLayout.JumpLandingYaw,
                -StuntParkLayout.JumpLandingWidth * 0.5f, 8f, 30f,
                new Vector2[] { new Vector2(0f, 8f), new Vector2(10f, 5f), new Vector2(20f, 2f), new Vector2(30f, 0f) }));

            // --- 4. Banked turn (driving): 90 deg arc, R 60, banking
            // 20 deg. Base Y puts the inner edge exactly at the floor.
            Surface banked = new Surface();
            banked.Kind = SurfaceKind.BankedArc;
            banked.BankedCentreX = StuntParkLayout.BankedCentreX;
            banked.BankedCentreZ = StuntParkLayout.BankedCentreZ;
            banked.BankedRadius = StuntParkLayout.BankedRadius;
            banked.BankedWidth = StuntParkLayout.BankedWidth;
            banked.BankedTan = Mathf.Tan(Mathf.Deg2Rad * StuntParkLayout.BankedDegrees);
            banked.BankedBaseY = floorY + banked.BankedTan * StuntParkLayout.BankedWidth * 0.5f;
            banked.BankedStartAngle = StuntParkLayout.BankedStartAngle;
            banked.BankedEndAngle = StuntParkLayout.BankedEndAngle;
            s_surfaces.Add(banked);

            // --- 5. Half-pipe (driving): two quarter-circle walls,
            // R 8.5, H 8.5, 10 m flat bottom, 40 m long. West wall
            // faces east (yaw 90), east wall faces west (yaw 270).
            // Profile is the quarter circle (x along travel, y up):
            // flat at the bottom, vertical at the lip.
            Vector2[] pipeProfile = new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(2f, 0.24f), new Vector2(4f, 0.98f),
                new Vector2(6f, 2.37f), new Vector2(8f, 4.79f), new Vector2(8.5f, 8.5f),
            };
            s_surfaces.Add(ParkRamp(
                StuntParkLayout.PipeCentreX - StuntParkLayout.PipeFlatHalfWidth - StuntParkLayout.PipeRadius,
                floorY, StuntParkLayout.PipeCentreZ - StuntParkLayout.PipeLength * 0.5f,
                90f, -StuntParkLayout.PipeLength * 0.5f, 8.5f, 8.5f, pipeProfile));
            s_surfaces.Add(ParkRamp(
                StuntParkLayout.PipeCentreX + StuntParkLayout.PipeFlatHalfWidth + StuntParkLayout.PipeRadius,
                floorY, StuntParkLayout.PipeCentreZ - StuntParkLayout.PipeLength * 0.5f,
                270f, -StuntParkLayout.PipeLength * 0.5f, 8.5f, 8.5f, pipeProfile));

            // --- 7. Spiral ramp / corkscrew (driving): banked helix,
            // R 25, width 10, 1.5 turns (540 deg), climbing 10 -> 30.
            Surface helix = new Surface();
            helix.Kind = SurfaceKind.Helix;
            helix.HelixCentreX = StuntParkLayout.HelixCentreX;
            helix.HelixCentreZ = StuntParkLayout.HelixCentreZ;
            helix.HelixRadius = StuntParkLayout.HelixRadius;
            helix.HelixWidth = StuntParkLayout.HelixWidth;
            helix.HelixBottomY = StuntParkLayout.HelixBottomY;
            helix.HelixTopY = StuntParkLayout.HelixTopY;
            helix.HelixStartAngle = 0f;
            helix.HelixTotalAngle = StuntParkLayout.HelixTurns * 360f;
            s_surfaces.Add(helix);

            // Spiral exit deck: 30x30 m flat deck at y = 30.
            Surface deck = new Surface();
            deck.Kind = SurfaceKind.Deck;
            deck.Origin = new Vector3(WorldX(StuntParkLayout.DeckMinX), 0f, WorldZ(StuntParkLayout.DeckMinZ));
            deck.Yaw = 0f;
            deck.Scale = Vector3.one;
            deck.Min = new Vector3(0f, 0f, 0f);
            deck.Max = new Vector3(StuntParkLayout.DeckMaxX - StuntParkLayout.DeckMinX, StuntParkLayout.DeckY, StuntParkLayout.DeckMaxZ - StuntParkLayout.DeckMinZ);
            deck.DeckY = StuntParkLayout.DeckY;
            s_surfaces.Add(deck);

            // Deck kicker: off the deck's north edge, launching the
            // car back to the ground. Origin Y is the deck height.
            s_surfaces.Add(ParkRamp(
                StuntParkLayout.KickerOriginX, StuntParkLayout.DeckY, StuntParkLayout.KickerOriginZ,
                StuntParkLayout.KickerYaw,
                -5f, 3f, 8f,
                new Vector2[] { new Vector2(0f, 0f), new Vector2(4f, 1f), new Vector2(8f, 3f) }));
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
        // (ramps: RampTolerance; decks/helix: 0.5 m, the deck rule).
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
            if (s.Kind == SurfaceKind.BankedArc)
            {
                // Arc in plan coords: radial distance to the centre
                // + angle in the arc's range. Height = base + banking
                // x radial offset (outer edge higher). The arc runs
                // 270 -> 180 deg (decreasing), i.e. angles 180..270.
                float px = PlanX(x), pz = PlanZ(z);
                float dx = px - s.BankedCentreX, dz = pz - s.BankedCentreZ;
                float r = Mathf.Sqrt(dx * dx + dz * dz);
                if (r < s.BankedRadius - s.BankedWidth * 0.5f
                    || r > s.BankedRadius + s.BankedWidth * 0.5f)
                {
                    return false;
                }
                float ang = Mathf.Atan2(dz, dx) * Mathf.Rad2Deg;
                if (ang < 0f)
                {
                    ang += 360f;
                }
                float lo = Mathf.Min(s.BankedStartAngle, s.BankedEndAngle);
                float hi = Mathf.Max(s.BankedStartAngle, s.BankedEndAngle);
                if (ang < lo || ang > hi)
                {
                    return false;
                }
                height = s.BankedBaseY + s.BankedTan * (r - s.BankedRadius);
                return y >= height - RampTolerance;
            }
            if (s.Kind == SurfaceKind.Helix)
            {
                // The helix passes each angle twice (1.5 turns) — pick
                // the highest turn the vehicle is at (within the tight
                // 0.5 m tolerance, so a floor driver under the helix
                // never snaps up onto it).
                float px = PlanX(x), pz = PlanZ(z);
                float dx = px - s.HelixCentreX, dz = pz - s.HelixCentreZ;
                float r = Mathf.Sqrt(dx * dx + dz * dz);
                if (r < s.HelixRadius - s.HelixWidth * 0.5f
                    || r > s.HelixRadius + s.HelixWidth * 0.5f)
                {
                    return false;
                }
                float ang = Mathf.Atan2(dz, dx) * Mathf.Rad2Deg;
                if (ang < 0f)
                {
                    ang += 360f;
                }
                // Turn 0 covers angles [start, start+360), turn 1
                // covers the same angles again one turn up.
                bool found = false;
                float best = 0f;
                for (int turn = 0; turn < 2; turn++)
                {
                    float total = ang - s.HelixStartAngle + turn * 360f;
                    if (total < 0f || total > s.HelixTotalAngle)
                    {
                        continue;
                    }
                    float h = Mathf.Lerp(s.HelixBottomY, s.HelixTopY,
                        total / s.HelixTotalAngle);
                    if (y >= h - HelixTolerance && (!found || h > best))
                    {
                        best = h;
                        found = true;
                    }
                }
                height = best;
                return found;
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
            // Deck: flat rect at the deck's local height.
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
        /// ramp/deck/banked-arc surface in the footprint, no y test.
        /// Loops AND the helix are excluded — a vehicle under a loop
        /// stays on the ground (the loop lock owns the tube), and a
        /// vehicle on the floor under the helix stays on the floor
        /// (the helix is answered only y-aware, at its own height).</summary>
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
                if (s.Kind == SurfaceKind.Loop || s.Kind == SurfaceKind.HalfLoop
                    || s.Kind == SurfaceKind.Helix)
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
            // negligible against the 30 SU tube.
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

        // 2026-12-24 (build #514, Jesse): the stunt park is removed
        // — no stunt terrain, arena floor, park meshes or gap
        // markers are ever built. Only the Mars bones/rocks landscape
        // (kept on Mars per build #213) still builds, so Mars land
        // in the rect is unchanged.
        private static readonly string[] s_stepNames = new string[]
        {
            "Bones", "Rocks",
        };

        private static readonly Action[] s_stepRuns = new Action[]
        {
            BuildBones, BuildRocks,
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
            // the park meshes until the mode next changed.
            ApplyStuntMode(true);
            Debug.Log("[StuntArea] Stunt park built.");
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
            Debug.Log("[StuntArea] Stunt park built.");
        }

        // --- stunt mode (build #213, extended #221) ---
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
        // 2026-12-07 (build #221): the park replaces the CD2 town —
        // the same two modes, now with the "StuntPark" parent (floor
        // + all stunt meshes + gap markers) instead of the CD2
        // parents, and the TerrainStunt mesh hidden while in the
        // area (the LVL1 terrain rises to 162 m in the park rect —
        // the flat arena floor replaces it; GroundHeight.At returns
        // the floor while in the area, so nothing samples the LVL1
        // heights there). TerrainGenerator.cs is untouched: the
        // hiding is done here, from the cached GameObject.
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
            // 2026-12-24 (build #514, Jesse): the stunt area is
            // removed from the Terran planets — nobody is ever in it,
            // so the park surfaces, stunt HUD allowances and stunt
            // mode never engage. The rect constants remain only as
            // Mars-land geometry (the rect is Mars land at +60,000 X)
            // and for migrating old Terran stunt saves.
            return false;
        }

        private static bool s_modeApplied;
        private static bool s_modeInStunt;
        private static GameObject s_terrainStuntObj;

        private static void SetParentActive(string parentName, bool active)
        {
            GameObject parent;
            if (!s_parents.TryGetValue(parentName, out parent) || parent == null)
            {
                return;
            }
            parent.SetActive(active);
        }

        /// <summary>Applies the current stunt mode to every stunt-park
        /// object. Cached: a no-op unless the mode changed, so the
        /// per-frame poll in StuntGate.Update is free. Pass force to
        /// re-apply after a (re)build, when the parents were just
        /// created active and the cache cannot know that.</summary>
        public static void ApplyStuntMode(bool force = false)
        {
            bool inStunt = PlayerInStuntArea();
            if (!force && s_modeApplied && inStunt == s_modeInStunt)
            {
                ApplyTerrainStuntHide();
                return;
            }
            s_modeApplied = true;
            s_modeInStunt = inStunt;
            // Bones + rocks stay in both modes (Mars keeps them);
            // the park parent is stunt content, visible only for
            // a stunt-area player. A hidden parent hides its
            // children's colliders with it (Unity disables
            // colliders on inactive GameObjects), so no invisible
            // wall is left behind.
            // 2026-12-07 (build #243): the Terran copies sit at
            // the baked LVL1 heights and are only correct on
            // Terran; the Mars copies sit at the same placements
            // shifted down to the Mars ground (MarsGroundShift)
            // and are only correct off Terran. Each pair is
            // active in exactly one mode, so only one copy of
            // each prop is ever visible.
            SetParentActive("StuntBones", inStunt);
            SetParentActive("StuntRocks", inStunt);
            SetParentActive("MarsBones", !inStunt);
            SetParentActive("MarsRocks", !inStunt);
            SetParentActive("StuntPark", inStunt);
            // The terrain pair + the return gate follow the same
            // mode (the Terran gate is Terran land, never touched).
            TerrainGenerator.SetStuntRectMode(inStunt);
            if (StuntGate.ReturnGateRoot != null)
            {
                StuntGate.ReturnGateRoot.SetActive(inStunt);
            }
            ApplyTerrainStuntHide();
        }

        // 2026-12-07 (build #221): in the stunt area the LVL1
        // TerrainStunt mesh is hidden — the arena floor replaces
        // it (it rises to 162 m in the park rect). SetStuntRectMode
        // turns it ON in-stunt, so this runs after it, every poll,
        // and keeps it off while the mode is in-stunt. Out of the
        // area this does nothing: SetStuntRectMode owns the mesh
        // there (off on Mars, where the Mars patch shows instead).
        // The ref is found lazily — the terrain builds lazily too,
        // so the first polls may find nothing and retry.
        private static void ApplyTerrainStuntHide()
        {
            if (!s_modeInStunt)
            {
                return;
            }
            if (s_terrainStuntObj == null)
            {
                s_terrainStuntObj = GameObject.Find("TerrainStunt");
            }
            if (s_terrainStuntObj != null)
            {
                s_terrainStuntObj.SetActive(false);
            }
        }

        // --- build steps (build #221: the stunt park) ---

        private static void BuildTerrain()
        {
            TerrainGenerator.EnsureStunt();
        }

        // The arena floor: a flat quad at FloorY over the park
        // bounds (dark asphalt). The physics floor is
        // GroundHeight.At's FloorY fallback while in the area —
        // this mesh is the visible floor.
        private static void BuildFloor()
        {
            float floorY = StuntParkLayout.FloorY;
            float cx = (StuntParkLayout.ParkMinX + StuntParkLayout.ParkMaxX) * 0.5f;
            float cz = (StuntParkLayout.ParkMinZ + StuntParkLayout.ParkMaxZ) * 0.5f;
            float sx = StuntParkLayout.ParkMaxX - StuntParkLayout.ParkMinX;
            float sz = StuntParkLayout.ParkMaxZ - StuntParkLayout.ParkMinZ;
            Mesh floor = StuntParkMeshes.FlatQuad(sx, sz);
            AddParkMesh("ArenaFloor", floor,
                StuntParkMeshes.GetMaterial("ParkFloor", StuntParkMeshes.FloorAsphalt, 0f, 0.6f),
                new Vector3(WorldX(cx), floorY, WorldZ(cz)), 0f, Vector3.one);
        }

        // Every stunt mesh, from StuntParkLayout via StuntParkMeshes.
        // The mesh GameObject is placed at the same origin + yaw as
        // its analytic surface, so mesh and surface agree.
        private static void BuildPark()
        {
            float floorY = StuntParkLayout.FloorY;

            // 1. Loop-the-loop: vertical circle, R 15, road 8 wide.
            Mesh loopMesh = StuntParkMeshes.SweepVerticalLoop(
                15f, 15f, 15f, 15f, 8f, 1f, 0f, 360f, 48);
            AddParkMesh("Loop", loopMesh,
                StuntParkMeshes.GetMaterial("ParkLoop", StuntParkMeshes.LoopOrange, 0.1f, 0.4f),
                new Vector3(WorldX(StuntParkLayout.LoopOriginX), floorY, WorldZ(StuntParkLayout.LoopOriginZ)),
                StuntParkLayout.LoopYaw, Vector3.one);

            // 2. Half-loop: same radius, half the circle.
            Mesh halfMesh = StuntParkMeshes.SweepVerticalLoop(
                15f, 15f, 15f, 15f, 8f, 1f, 0f, 180f, 24);
            AddParkMesh("HalfLoop", halfMesh,
                StuntParkMeshes.GetMaterial("ParkHalfLoop", StuntParkMeshes.LoopYellow, 0.1f, 0.4f),
                new Vector3(WorldX(StuntParkLayout.HalfLoopOriginX), floorY, WorldZ(StuntParkLayout.HalfLoopOriginZ)),
                StuntParkLayout.HalfLoopYaw, Vector3.one);

            // 3. Big-air jump: launch ramp (west) + landing ramp.
            Mesh launchMesh = StuntParkMeshes.ExtrudeProfile(
                new Vector2[] { new Vector2(0f, 0f), new Vector2(8f, 0.8f), new Vector2(16f, 3.2f), new Vector2(24f, 7.0f), new Vector2(30f, 10.5f) },
                StuntParkLayout.JumpLaunchWidth);
            AddParkMesh("JumpLaunch", launchMesh,
                StuntParkMeshes.GetMaterial("ParkJumpLaunch", StuntParkMeshes.RampBlue, 0.1f, 0.4f),
                new Vector3(WorldX(StuntParkLayout.JumpLaunchOriginX), floorY, WorldZ(StuntParkLayout.JumpLaunchOriginZ)),
                StuntParkLayout.JumpLaunchYaw, Vector3.one);
            Mesh landMesh = StuntParkMeshes.ExtrudeProfile(
                new Vector2[] { new Vector2(0f, 8f), new Vector2(10f, 5f), new Vector2(20f, 2f), new Vector2(30f, 0f) },
                StuntParkLayout.JumpLandingWidth);
            AddParkMesh("JumpLanding", landMesh,
                StuntParkMeshes.GetMaterial("ParkJumpLanding", StuntParkMeshes.RampRed, 0.1f, 0.4f),
                new Vector3(WorldX(StuntParkLayout.JumpLandingOriginX), floorY, WorldZ(StuntParkLayout.JumpLandingOriginZ)),
                StuntParkLayout.JumpLandingYaw, Vector3.one);

            // 4. Banked turn: horizontal arc, R 60, banking 20 deg.
            // The mesh GameObject sits at the arc centre, one slab
            // thickness below the surface base, so the mesh's top
            // (banked) surface lands exactly on the analytic surface.
            float bankTan = Mathf.Tan(Mathf.Deg2Rad * StuntParkLayout.BankedDegrees);
            float bankBaseY = floorY + bankTan * StuntParkLayout.BankedWidth * 0.5f;
            Mesh bankMesh = StuntParkMeshes.SweepHorizontalArc(
                Vector2.zero, StuntParkLayout.BankedRadius, StuntParkLayout.BankedWidth, 1f,
                StuntParkLayout.BankedStartAngle, StuntParkLayout.BankedEndAngle,
                0f, 0f, StuntParkLayout.BankedDegrees, 24);
            AddParkMesh("BankedTurn", bankMesh,
                StuntParkMeshes.GetMaterial("ParkBanked", StuntParkMeshes.AsphaltLight, 0.1f, 0.4f),
                new Vector3(WorldX(StuntParkLayout.BankedCentreX), bankBaseY - 1f, WorldZ(StuntParkLayout.BankedCentreZ)),
                0f, Vector3.one);

            // 5. Half-pipe: two quarter-circle walls, R 8.5.
            Vector2[] pipeProfile = new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(2f, 0.24f), new Vector2(4f, 0.98f),
                new Vector2(6f, 2.37f), new Vector2(8f, 4.79f), new Vector2(8.5f, 8.5f),
            };
            Mesh westWall = StuntParkMeshes.ExtrudeProfile(pipeProfile, StuntParkLayout.PipeLength);
            AddParkMesh("PipeWestWall", westWall,
                StuntParkMeshes.GetMaterial("ParkPipe", StuntParkMeshes.PipeGreen, 0.1f, 0.4f),
                new Vector3(
                    WorldX(StuntParkLayout.PipeCentreX - StuntParkLayout.PipeFlatHalfWidth - StuntParkLayout.PipeRadius),
                    floorY,
                    WorldZ(StuntParkLayout.PipeCentreZ - StuntParkLayout.PipeLength * 0.5f)),
                90f, Vector3.one);
            Mesh eastWall = StuntParkMeshes.ExtrudeProfile(pipeProfile, StuntParkLayout.PipeLength);
            AddParkMesh("PipeEastWall", eastWall,
                StuntParkMeshes.GetMaterial("ParkPipe", StuntParkMeshes.PipeGreen, 0.1f, 0.4f),
                new Vector3(
                    WorldX(StuntParkLayout.PipeCentreX + StuntParkLayout.PipeFlatHalfWidth + StuntParkLayout.PipeRadius),
                    floorY,
                    WorldZ(StuntParkLayout.PipeCentreZ - StuntParkLayout.PipeLength * 0.5f)),
                270f, Vector3.one);

            // 6. Slalom: 6 cone markers, alternating +/- 8 m.
            Mesh coneMesh = StuntParkMeshes.Cone(0.6f, 1.5f, 12);
            Material coneMat = StuntParkMeshes.GetMaterial("ParkCone", StuntParkMeshes.ConeOrange, 0f, 0.5f);
            for (int i = 0; i < StuntParkLayout.SlalomConeCount; i++)
            {
                float cx = StuntParkLayout.SlalomStartX + i * StuntParkLayout.SlalomSpacing;
                float cz = StuntParkLayout.SlalomLaneZ + ((i % 2 == 0) ? -StuntParkLayout.SlalomOffset : StuntParkLayout.SlalomOffset);
                AddParkMesh("SlalomCone" + i, coneMesh, coneMat,
                    new Vector3(WorldX(cx), floorY, WorldZ(cz)), 0f, Vector3.one);
            }

            // 7. Spiral ramp / corkscrew: helix, R 25, 1.5 turns,
            // climbing 10 -> 30. The mesh GameObject sits at the
            // helix centre, one slab thickness below the floor, so
            // the mesh's top lands exactly on the analytic helix.
            float climbPerDegree = (StuntParkLayout.HelixTopY - StuntParkLayout.HelixBottomY)
                / (StuntParkLayout.HelixTurns * 360f);
            Mesh helixMesh = StuntParkMeshes.SweepHorizontalArc(
                Vector2.zero, StuntParkLayout.HelixRadius, StuntParkLayout.HelixWidth, 1f,
                0f, StuntParkLayout.HelixTurns * 360f,
                0f, climbPerDegree, 0f, 72);
            AddParkMesh("Helix", helixMesh,
                StuntParkMeshes.GetMaterial("ParkHelix", StuntParkMeshes.HelixPurple, 0.1f, 0.4f),
                new Vector3(WorldX(StuntParkLayout.HelixCentreX), StuntParkLayout.HelixBottomY - 1f, WorldZ(StuntParkLayout.HelixCentreZ)),
                0f, Vector3.one);

            // Spiral exit deck: 30x30 m flat deck at y = 30.
            Mesh deckMesh = StuntParkMeshes.FlatBox(
                StuntParkLayout.DeckMaxX - StuntParkLayout.DeckMinX, 1f,
                StuntParkLayout.DeckMaxZ - StuntParkLayout.DeckMinZ);
            AddParkMesh("SpiralDeck", deckMesh,
                StuntParkMeshes.GetMaterial("ParkDeck", StuntParkMeshes.DeckGrey, 0.1f, 0.5f),
                new Vector3(
                    WorldX((StuntParkLayout.DeckMinX + StuntParkLayout.DeckMaxX) * 0.5f),
                    StuntParkLayout.DeckY,
                    WorldZ((StuntParkLayout.DeckMinZ + StuntParkLayout.DeckMaxZ) * 0.5f)),
                0f, Vector3.one);

            // Deck kicker: off the deck's north edge.
            Mesh kickerMesh = StuntParkMeshes.ExtrudeProfile(
                new Vector2[] { new Vector2(0f, 0f), new Vector2(4f, 1f), new Vector2(8f, 3f) },
                10f);
            AddParkMesh("DeckKicker", kickerMesh,
                StuntParkMeshes.GetMaterial("ParkKicker", StuntParkMeshes.RampBlue, 0.1f, 0.4f),
                new Vector3(WorldX(StuntParkLayout.KickerOriginX), StuntParkLayout.DeckY, WorldZ(StuntParkLayout.KickerOriginZ)),
                StuntParkLayout.KickerYaw, Vector3.one);
        }

        // Bones piles (3) — kept on Mars per #213 (Jesse: "except
        // for the bones"). They are landscape props, not stunt
        // content, and their CD2 mesh stays.
        // 2026-12-07 (build #243): built twice — once at the baked
        // Terran heights (StuntBones) and once shifted to the Mars
        // ground (MarsBones); ApplyStuntMode shows exactly one copy.
        private static void BuildBones()
        {
            // Build #514: Mars copy only — no Terran stunt copy.
            PlaceTypesMars("MarsBones", "Bones");
        }

        // Rock meshes (59) — kept on Mars per #213 (Jesse: "keep
        // all the rock meshes"). Landscape props, not stunt content.
        // 2026-12-07 (build #243): built twice — Terran copy
        // (StuntRocks) and Mars-grounded copy (MarsRocks).
        private static void BuildRocks()
        {
            // Build #514: Mars copy only — no Terran stunt copy.
            PlaceTypesMars("MarsRocks", "Rock_06", "Rock_06_Grp");
        }

        // 2026-12-07 (build #243): the Mars ground at a placement
        // sits MarsGroundShift metres below the baked Terran LVL1
        // height there (up to ~195 m inside the rect). A prop's
        // Mars copy keeps its Terran height ABOVE the ground by
        // shifting its baked Y by exactly that difference — its
        // clearance over the ground is identical on both worlds,
        // so a rock half-buried in a Terran hillside stays
        // half-buried on Mars instead of floating or sinking.
        // On Terran the shift is zero by construction (the LVL1
        // grid IS the Terran ground there), so the Terran copies
        // are byte-identical in effect to the old single build.
        private static float MarsGroundShift(float worldX, float worldZ)
        {
            return TerrainGenerator.SampleMarsHeight(worldX, worldZ)
                - StuntTerrainData.Sample(worldX, worldZ);
        }

        // Gap markers: a flat gold-ring torus on the arena floor at
        // each named gap's landing zone (cyan until first hit, gold
        // after — RecolorGapCorona, the old gap_corona behaviour).
        private static void BuildGapMarkers()
        {
            Mesh markerMesh = StuntParkMeshes.Torus(5f, 0.5f, 28, 10);
            Material markerMat = StuntParkMeshes.GetMaterial("ParkGapMarker", StuntParkMeshes.RingCyan, 0f, 0.4f);
            foreach (StuntParkLayout.GapDef gap in StuntParkLayout.Gaps)
            {
                AddParkMesh("GapMarker_" + gap.Name, markerMesh, markerMat,
                    new Vector3(WorldX(gap.X), StuntParkLayout.FloorY + 0.5f, WorldZ(gap.Z)),
                    0f, Vector3.one);
            }
        }

        // Place every placement whose type is in the set, under one parent.
        // (Bones + rocks only — the only CD2 meshes left.)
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

        // 2026-12-07 (build #243): the Mars copies of the same
        // placements, each shifted by MarsGroundShift so its
        // clearance over the Mars ground matches its Terran
        // clearance. Same meshes, same materials, same rotations
        // and scales — only the Y changes.
        private static void PlaceTypesMars(string parentName, params string[] types)
        {
            foreach (StuntPlacement p in StuntPlacements.All)
            {
                for (int i = 0; i < types.Length; i++)
                {
                    if (p.Type == types[i])
                    {
                        InstantiateProp(p, parentName,
                            MarsGroundShift(WorldX(p.X), WorldZ(p.Z)));
                        break;
                    }
                }
            }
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
            s_propMaterials[type] = mat;
            return mat;
        }

        private static void InstantiateProp(StuntPlacement p, string parentName)
        {
            InstantiateProp(p, parentName, 0f);
        }

        // 2026-12-07 (build #243): yShift moves the prop down (or
        // up) by the Mars-ground difference; the Terran path passes
        // 0, so Terran placement is byte-identical to before.
        private static void InstantiateProp(StuntPlacement p, string parentName, float yShift)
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
            go.transform.position = new Vector3(WorldX(p.X), WorldY(p.Y) + yShift, WorldZ(p.Z));
            go.transform.rotation = Quaternion.Euler(p.Pitch, p.Yaw, p.Roll);
            go.transform.localScale = new Vector3(
                p.Scale.x * Scale, p.Scale.y * Scale, p.Scale.z * Scale);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = PropMaterial(p.Type);
            // Build #120: every Solid prop gets a BoxCollider sized
            // from the MESH's own bounds — never a MeshCollider, never
            // the spec bounds. (Bones/rocks are non-solid per CD2's
            // own collider set, so this branch never fires for them —
            // it stays for safety if a kept prop is ever Solid.)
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

        // --- park mesh instantiation (procedural meshes) ---

        // Adds one procedural park mesh under the "StuntPark" parent.
        // Ramps/loops/decks carry NO collider: the analytic drive
        // surfaces own them (a box would fight the surface — the
        // #103/#120 rule). Cones and gap markers are non-solid
        // markers by design.
        private static void AddParkMesh(string name, Mesh mesh, Material material,
            Vector3 position, float yaw, Vector3 scale)
        {
            if (s_root == null)
            {
                s_root = new GameObject("StuntArea");
            }
            GameObject parent;
            if (!s_parents.TryGetValue("StuntPark", out parent))
            {
                parent = new GameObject("StuntPark");
                parent.transform.SetParent(s_root.transform, false);
                s_parents["StuntPark"] = parent;
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
        }

        /// <summary>Build #29: recolors the gap marker nearest a
        /// world position (a first gap hit turns it gold, §4.4).
        /// The material is shared per gap, so the marker gets its
        /// own cloned material — the other markers keep their
        /// colour. (Build #221: the old gap_corona props are gone;
        /// the markers are the "GapMarker_*" tori under
        /// "StuntPark".)</summary>
        public static void RecolorGapCorona(Vector3 worldPos, Color color)
        {
            GameObject parent;
            if (!s_parents.TryGetValue("StuntPark", out parent) || parent == null)
            {
                return;
            }
            GameObject best = null;
            float bestDist = float.MaxValue;
            foreach (Transform child in parent.transform)
            {
                if (!child.name.StartsWith("GapMarker_"))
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
