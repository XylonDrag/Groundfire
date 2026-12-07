// 2026-12-07 (build #221, Jesse — replace all Crash Drive
// meshes in the Terran stunt area with all-new driving and
// flying stunts that actually work): the stunt park layout —
// the single source of truth for every new stunt's geometry.
// Plan coordinates are the CD2-rect-local (x, z) used by
// StuntArea (world = 60000 + plan x, plan z); all heights are
// absolute world Y. StuntArea builds the surfaces + meshes from
// these defs, StuntCourses builds the courses from them, and
// StuntScoring builds the gap triggers from them — one place to
// change a position and everything follows.
//
// RESEARCH (real stunt tracks, see BUILD221_NOTES.md):
// loop diameter ~4 car-lengths (X Games 2012 Double Loop Dare:
// 20.1 m tall, 18.3 m inside diameter, entry 77-85 km/h, ~7 g;
// v_bottom >= sqrt(5gR)); jump launch 30 deg optimum, landing
// 20 deg then 10-15 deg (range R = v^2 sin2theta / g); half-pipe
// H:R:flat ~ 1:0.85:1.0; banked turn tan(theta) = v^2 / gr;
// Red Bull Air Race gates 25 m high x 12 m wide, 200-300 m
// apart; aerobatic loop entry 110-135 kt, +3.5-4.5 g.
//
// THE ARENA FLOOR: flat at FloorY = 10 m. The LVL1 terrain in
// this rect rises to 162 m, so the flat floor replaces it for a
// stunt player: GroundHeight.At returns FloorY inside the rect
// while in the stunt area (OceanBuilder.cs), and StuntArea hides
// the TerrainStunt mesh while in the area. TerrainGenerator.cs
// is NOT touched (brief constraint) — the LVL1 grid still feeds
// SampleHeight for everything outside the stunt area, and Mars
// land is untouched (the rect is Mars land when the player is
// not in the stunt area, exactly as #213 set it up).
//
// CIRCUIT (driving course "Park Loop", clockwise): the east leg
// (x=1200, northbound) -> spiral at the NE -> deck jump back
// onto the east leg -> north leg (z=300, westbound) -> big-air
// jump -> NW banked turn -> west leg (x=300, southbound) ->
// loop -> half-loop -> south leg (z=1200, eastbound) ->
// half-pipe -> slalom -> SE corner -> back to the start.
// The flying course "Sky Loop" runs north above the west leg
// (x=300) at 90-210 m — a different altitude, so it never
// conflicts with the driving circuit below it.
//
// All stunts are TERRAN ONLY (Jesse's design — the every-world
// rule does not apply to the stunt area, same as #209/#213).
// Every mesh is built procedurally (StuntParkMeshes.cs) — no
// downloaded models, so no new credits entries are needed.
using UnityEngine;

namespace Groundfire
{
    public static class StuntParkLayout
    {
        // --- the arena floor (flat, replaces the LVL1 terrain
        // for a stunt player) ---
        public const float FloorY = 10f;
        // Park bounds (plan coords) — the floor plane + the
        // clear corridor around the gate approach.
        public const float ParkMinX = 200f;
        public const float ParkMaxX = 1400f;
        public const float ParkMinZ = 200f;
        public const float ParkMaxZ = 1300f;
        // Gate approach corridor — keep clear of stunts.
        public const float GateClearMinX = 1020f;
        public const float GateClearMaxX = 1200f;
        public const float GateClearMinZ = 900f;
        public const float GateClearMaxZ = 1050f;
        // Gate arrival / return gate (unchanged from #103).
        public const float ArrivalX = 1083f;
        public const float ArrivalZ = 974f;
        public const float ReturnGateX = 1147f;
        public const float ReturnGateZ = 974f;

        // --- 1. Loop-the-loop (driving) ---
        // Full torus road, R = 15 m (30 m diameter ~ 4.4
        // car-lengths for a 4.5 m car, like the real 20.1 m
        // Double Loop Dare). On the west leg (x = 300): entry
        // (300, 700) heading south (yaw 0), top at (300, 700),
        // FloorY + 30 = 40 m. Entry speed: any car at 22 m/s+
        // (slowest garage car, Mammoth) holds the loop — v_bottom
        // >= sqrt(5gR) = 27 m/s is the no-grip ideal; with the
        // analytic loop lock the car is carried around the tube,
        // and 22 m/s clears it.
        public const float LoopOriginX = 285f;
        public const float LoopOriginZ = 685f;
        public const float LoopYaw = 0f;
        public const float LoopRadius = 15f;
        public const float LoopWidth = 8f;
        public const float LoopTopY = FloorY + 2f * LoopRadius; // 40

        // --- 2. Half-loop (driving) ---
        // Half torus, same radius; entry (300, 1000) heading
        // south, exits at the top (40 m) flying south and lands
        // ~60 m ahead on the flat floor (gap marker at (300, 1060)).
        public const float HalfLoopOriginX = 285f;
        public const float HalfLoopOriginZ = 985f;
        public const float HalfLoopYaw = 0f;
        public const float HalfLoopRadius = 15f;
        public const float HalfLoopWidth = 8f;
        public const float HalfLoopTopY = FloorY + 2f * HalfLoopRadius; // 40

        // --- 3. Big-air jump (driving) ---
        // Launch ramp facing west (30 deg takeoff), 30 m gap,
        // landing ramp descending west. Slowest car (Mammoth
        // 22 m/s) range at 30 deg ~ 43 m > 30 m gap; fastest
        // (Terzo 52 m/s) flies ~200 m and lands on the flat
        // runout west of the landing ramp — safe either way.
        public const float JumpLaunchOriginX = 930f;
        public const float JumpLaunchOriginZ = 300f;
        public const float JumpLaunchYaw = 270f; // local +Z -> west
        public const float JumpLaunchWidth = 10f;
        public const float JumpGapM = 30f;
        public const float JumpLandingOriginX = 870f;
        public const float JumpLandingOriginZ = 300f;
        public const float JumpLandingYaw = 270f;
        public const float JumpLandingWidth = 12f;

        // --- 4. Banked turn (driving) ---
        // 90 deg arc at the NW corner, R = 60 m, width 12 m,
        // banking 20 deg (tan20 = v^2/gr -> neutral speed
        // ~14.6 m/s; faster cars ride the banking). Entry
        // (360, 300) heading west, exit (300, 360) heading
        // south. 20 deg matches the ground-follow roll clamp,
        // so the car leans into the turn without fighting it.
        public const float BankedCentreX = 360f;
        public const float BankedCentreZ = 360f;
        public const float BankedRadius = 60f;
        public const float BankedWidth = 12f;
        public const float BankedDegrees = 20f;
        // Arc angles (degrees, atan2 in the x/z plane):
        // entry 270 (point (360, 300)), exit 180 (300, 360).
        public const float BankedStartAngle = 270f;
        public const float BankedEndAngle = 180f;

        // --- 5. Half-pipe (driving) ---
        // East-west travel across a north-south pipe: two
        // quarter-circle walls, R = 8.5 m, H = 8.5 m, 10 m
        // flat bottom (H:R:flat ~ 1:0.85:1.0, pro vert
        // proportions), 40 m long (z 1180-1220).
        public const float PipeCentreX = 600f;
        public const float PipeCentreZ = 1200f;
        public const float PipeRadius = 8.5f;
        public const float PipeLength = 40f;
        public const float PipeFlatHalfWidth = 5f;

        // --- 6. Slalom (driving) ---
        // 6 cone gates, 40 m apart, alternating +/- 8 m off
        // the lane centre (z = 1200), heading east. Cones are
        // markers (non-solid) — the challenge is the weave,
        // not a wall.
        public const float SlalomStartX = 850f;
        public const float SlalomSpacing = 40f;
        public const int SlalomConeCount = 6;
        public const float SlalomLaneZ = 1200f;
        public const float SlalomOffset = 8f;

        // --- 7. Spiral ramp / corkscrew (driving) ---
        // Banked helix: centre (1300, 850), R = 25 m, width
        // 10 m, 1.5 turns (540 deg), climbing FloorY 10 ->
        // 30 m (gradient ~4.9 deg, inside the pitch clamp).
        // Entry at angle 0 (1325, 850) heading south; exit
        // after 1.5 turns at (1275, 850) heading north onto
        // the deck. Deck 30x30 m at y = 30, then a kicker
        // ramp off its north edge launches the car back to
        // the ground ~45 m north.
        public const float HelixCentreX = 1300f;
        public const float HelixCentreZ = 850f;
        public const float HelixRadius = 25f;
        public const float HelixWidth = 10f;
        public const float HelixTurns = 1.5f;
        public const float HelixBottomY = FloorY;
        public const float HelixTopY = 30f;
        public const float DeckMinX = 1260f;
        public const float DeckMaxX = 1290f;
        public const float DeckMinZ = 790f;
        public const float DeckMaxZ = 850f;
        public const float DeckY = 30f;
        public const float KickerOriginX = 1275f;
        public const float KickerOriginZ = 795f;
        public const float KickerYaw = 180f; // local +Z -> north

        // --- 8. Flying course "Sky Loop" (climb-and-dive) ---
        // NOT a true vertical loop: StuntCourses gate normals
        // are horizontal-only (YawNormal), so a vertical loop
        // would need the plane-crossing pass rule — a follow-up
        // if Jesse wants it. This is the climb-and-dive the
        // gate system supports: 8 rings climbing 90 -> 210 m
        // then diving 210 -> 90 m, then 6 slalom rings
        // alternating +/- 30 m lateral at 120-180 m. All travel
        // north above the west leg (x = 300). Ring radius 12 m
        // (SkyRingCourse ratio); rings ~100 m apart, 2-2.5 s
        // apart at 40-50 m/s ship speeds.
        public const float SkyRingRadius = 12f;
        public const float SkyStartX = 300f;
        public const float SkyStartZ = 1150f;
        public const float SkyStartY = 90f;

        // --- courses ---
        public const string DrivingCourseName = "Park Loop";
        public const string FlyingCourseName = "Sky Loop";
        public const float DrivingCourseTimeSeconds = 300f; // 5:00
        public const float FlyingCourseTimeSeconds = 75f;
        public const int DrivingCoursePointsPerGate = 2500;

        // --- named gaps (scoring) ---
        // Trigger spheres: the player must be airborne inside
        // the sphere. Centre Y is the mid-flight height above
        // the landing zone.
        public struct GapDef
        {
            public string Name;
            public float X;
            public float Y;
            public float Z;
            public float Radius;
            public int Points;
        }

        public static readonly GapDef[] Gaps = new GapDef[]
        {
            // Big-air landing: mid-gap flight, y ~ 22.
            new GapDef { Name = "GAP_BIGAIR", X = 885f, Y = 22f, Z = 300f, Radius = 15f, Points = 1500 },
            // Half-loop exit: the half-loop REVERSES the car — it
            // enters heading south and exits the top heading north
            // (the loop circle's tangent at 180 deg is opposite to
            // the entry direction), so it lands ~40-120 m NORTH of
            // the top. Centre (300, 960, y 32) is mid-flight for
            // exit speeds 15-48 m/s (mid-flight y is ~32.5 at every
            // speed — the fall to mid-distance is the same fraction
            // — and mid-flight z spans 940-982); radius 22 covers
            // the whole span. Airborne-only (the trigger requires it).
            new GapDef { Name = "GAP_HALFLOOP", X = 300f, Y = 32f, Z = 960f, Radius = 22f, Points = 2500 },
            // Deck-jump landing: off the 30 m deck, y ~ 20.
            new GapDef { Name = "GAP_DECKJUMP", X = 1275f, Y = 28f, Z = 775f, Radius = 12f, Points = 2000 },
        };
    }
}
