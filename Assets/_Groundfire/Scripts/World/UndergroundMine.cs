// Groundfire — underground mine world (2026-11-30, Jesse: a whole
// new underground area under the mine-shaft entrance).
//
// The mine is a 2000x2000 m tunnel grid at y -500, built by this
// file (called from GameManager.Start via Ensure(), same pattern as
// MineGateway). The gateway worker owns the teleports and the
// IsUnderground flag; the stations worker owns the three underground
// stations; the creatures worker owns what lives down here. This
// file owns the tunnels, the rock, the lights, the railway and the
// minerals — nothing else.
//
// PROJECT CONTRACT (fixed — the other workers build to the same
// numbers; do not change these):
//   Region ......... x/z ±1000, floor y = -500, ceiling y = -488
//                    (12 m clearance).
//   Tunnel grid .... N-S tunnels at x = -750, -375, 0, 375, 750;
//                    E-W tunnels at z = -750, -375, 0, 375, 750.
//                    25 junctions where they cross — a connected
//                    intersecting network, not parallel tunnels.
//                    Tunnel width ~14 m (half-width 7 m).
//   Arrival ........ (0, -500, 0), centre junction.
//   Return portal .. (14, -500, 0), 7 m wide x 6 m tall, facing -X.
//                    Kept clear: no track, lamp, mineral or cart
//                    within 20 m of it except the tunnel itself.
//   Stations ....... (0,-500,0), (-750,-500,0), (750,-500,0) —
//                    junctions kept clear and drivable (no minerals
//                    or carts within 30 m of any of them).
//
// GROUND HEIGHT — MineGateway.UndergroundHeightAt delegates here
// (HeightAt): the corridor floor is flat -500 everywhere in the
// region. Flat on purpose — drivable, no surprises, and the
// FollowGround pitch/roll samples (±1.6 m) never tilt the vehicle
// at a wall edge. The rock OUTSIDE the corridors is enforced by the
// tunnel clamp (ClampToTunnels), not by the height function: the
// vehicle can never get out there, so no height is needed for it.
//
// TUNNEL CLAMP — the drivable area is the corridor network; the
// rest is solid rock. ClampToTunnels projects the vehicle back to
// the nearest corridor centreline when it strays past the wall
// (centreline distance capped at 6 m, leaving 1 m of vehicle
// half-width inside the 7 m wall). It hooks into
// VehicleController.Update right after the surface rect clamp
// (which is SKIPPED underground — the land rect ends at z -700, so
// its z >= -680 land clamp would shove an underground driver north
// every frame) and before ResolveCollisions. The vehicle can never
// fall through the floor (FollowGround pins y to HeightAt) or clip
// the roof — driving pins y to the floor, and flying is clamped to
// the fly band (FlyBandMinY..FlyBandMaxY, 2 m clear of the slab)
// by FollowAir (build #68).
//
// CEILING — one full 2000x2000 m rock slab at y = -488 covering the
// ENTIRE region, not just the tunnels, so there is no open sky
// anywhere underground and the player can never see out to the
// surface sky. (The surface skybox is hidden behind it; the
// directional sun is dimmed while underground, see LateUpdate.)
//
// ROCK TEXTURES — real CC0 ambientCG textures, same pattern as
// TerrainGenerator.MakeTextureLayer (Resources.Load + flat-colour
// fallback, identity remap): Rock031 (floor), Rock062 (walls),
// Rock063 (ceiling), each tiled on world-proportional UVs so the
// three surfaces do not read as one flat repeat. Credits already
// exist in CreditsUI.cs (DOWNLOADED TEXTURES, Rock 031/062/063).
// All rock materials are double-sided (_Cull 0), like the ocean
// water — one winding serves every face.
//
// LIGHTING — the URP asset caps additional lights at 4 per object
// (GroundfireURPAsset: m_AdditionalLightsPerObjectLimit 4), so the
// mine is NOT lit with a lamp per light. Instead:
//   * Emissive lamp fixtures (bulb + cage on a rod hanging from
//     the ceiling) every 50 m along every tunnel + a brighter one
//     at each of the 25 junctions — WorldMaterials.GetEmissive
//     with glow=false, so the day/night cycle never dims them
//     (like the aviation beacons). They read as lights even where
//     no real light reaches.
//   * FOUR real PointLights that follow the player vehicle (ahead
//     25 m, behind 20 m, left/right 18 m, just under the ceiling)
//     — always the four nearest lights to the vehicle, so every
//     object near the player gets all four. Warm, range 45 m, no
//     shadows. Disabled the moment the player leaves the mine.
//   * LateUpdate (runs after DayNightCycle's Update, like
//     OceanBuilder's underwater fog): while underground the fog is
//     a short dark warm haze (8–240 m) and the ambient is a dim
//     warm floor, so the tunnels are readable and never pitch
//     black. The moment the player leaves, DayNightCycle /
//     OceanBuilder own the values again on the next frame.
//   * SUN LEAK — KNOWN LIMIT, stated honestly: the URP asset has
//     main-light shadows DISABLED (m_MainLightShadowsSupported 0),
//     so the directional sun cannot be blocked by the ceiling
//     mesh — it still lights the underground interior. Mitigation:
//     LateUpdate scales the sun's intensity to 12% while the
//     player is underground (the cycle re-sets the full value
//     every frame in its own Update, so the scale is re-applied
//     every frame and the surface is untouched — the player cannot
//     see the surface from down here anyway). At surface-night the
//     sun is already the dim moon, so the mine is darkest then;
//     at surface-day it is a dull overcast, never blown out. The
//     ceiling still hides the sky itself — there is no visible
//     sky leak, only this lighting contribution.
//
// RAILWAY — real staged vinish.dev models (CC-BY 4.0, credits in
// CreditsUI.cs), standard gauge (rails 1.435 m apart). Track runs
// on the TWO MAIN LINES only (x = 0 N-S, z = 0 E-W, full
// -996..996 m each): RailStraight 8 m segments, a
// RailDiamondCrossing at the centre junction (0,0), RailSwitch
// turnouts at (0,-375) and (375,0), a RailCurve + short spur +
// RailBufferStop off each switch, and RailBufferStops at the four
// main-line ends. The branch tunnels (x/z = ±375, ±750) carry NO
// track — they are drivable rock corridors. All track pieces of one
// type are combined into ONE mesh per type (CombineMeshes with
// mergeSubMeshes=false, so the 6–12 submesh materials survive) —
// a handful of draw calls for ~500 straight segments.
// Tri budget (unverified on a real phone): ~492 straights x 3472
// = ~1.71 M tris, plus diamond/switches/curves/stops ~70k. Heavy
// but static, few draw calls, no shadows; flagged, not hidden.
// No colliders on track: the rail bed is 0.4 m proud of the floor
// and FollowGround pins the vehicle to -500, so a collider would
// snag the vehicle sideways every frame — the vehicle drives over
// the rails, and the wheels sinking 0.4 m into the ballast at a
// crossing is accepted as a visual quirk.
//   Switch/curve join — APPROXIMATE, not play-tested: the switch
//   manifest says only that the diverging road "follows the curve
//   piece", not its exit point. Assumed: the diverging road starts
//   at the switch's south end heading +Z and ends 45° off at local
//   (4.686, 3.314) (the curve piece's own start->end). The placed
//   RailCurve continues that to 90°; each spur ends in a buffer
//   stop at the branch-corridor wall. If the real exit differs,
//   the spur will sit a metre or two off — a visual turnout, not
//   a derailment (nothing moves on it).
//
// MINE CARTS — static parked carts ONLY (no moving loop, no
// drivable-cart mechanic). GAUGE MISMATCH (flagged by the models
// worker): the staged cart is narrow gauge (rails 0.67 m apart)
// and the vinish track is standard gauge (1.435 m) — its wheels
// will NOT sit on the track rails. Handling: carts are NEVER
// placed on the standard-gauge track. Each cart sits on its OWN
// integral 1.8 m narrow-gauge rail piece (part of the staged
// model) as a siding beside the main line, at (4.5,-120),
// (-4.5,260) and (4.5,-620). BoxColliders let the vehicle bump
// around them; they are never in a station junction or the return
// portal's path.
//
// MINERALS — real staged vinish.dev models (CC-BY 4.0, credits in
// CreditsUI.cs), 8 types, all normalised to 0.4–0.5 m in the staged
// files and scaled x3 here (1.2–1.5 m, citrine 2.0 m tall) so they
// read as wall deposits. Clusters of DIFFERENT types are embedded
// in the tunnel walls (half-sunk, ~0.5 m proud of the rock) at
// varied heights, alternating walls, every ~150 m along every
// tunnel, skipping junctions (a mineral at a crossing would float
// in the opening — there is no wall there) and the station /
// return-portal clear zones. Wall decoration ONLY — no mining or
// pickup mechanic exists. No ruby/topaz models exist (the models
// worker searched); none are claimed. Colour values are chosen in
// code (the manifests carry material NAMES, not colours — same
// "built in code from the manifest" pattern as StructureModels).
// Heavy types (AmethystGeode 9,708 tris, GoldOre 9,923) are
// thinned to every 4th eligible spot; the rest cycle the lighter
// types. No colliders — a protruding cluster is visual only.
//
// META FIX (2026-11-30): the staged mine OBJ .metas shipped
// WITHOUT isReadable in their meshes block (the Structures metas
// carry isReadable: 1; the mine ones did not). CombineMeshes
// silently drops non-readable meshes, so isReadable: 1 was added
// to the meshes block of all 14 mine OBJ metas (5 rails, cart, 8
// minerals). GUIDs untouched.
//
// Created by GameManager.Start via Ensure(); idempotent — the
// GameObject is created once per scene load.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class UndergroundMine : MonoBehaviour
    {
        // --- contract constants (see the file header) ---
        public const float FloorY = -500f;
        public const float CeilingY = -488f;
        // Build #475 (Jesse): three mine levels, 60 m apart,
        // full-map tunnel grid on each, joined by vehicle
        // elevators and angled ramp tunnels.
        public static readonly float[] LevelFloors =
            new float[] { -500f, -560f, -620f };
        public const float LevelHeight = 12f;
        private static float playerYHint = -500f;
        public static int CurrentLevel
        {
            get
            {
                int best = 0; float bd = float.MaxValue;
                for (int i = 0; i < LevelFloors.Length; i++)
                {
                    float d = Mathf.Abs(playerYHint
                        - (LevelFloors[i] + 6f));
                    if (d < bd) { bd = d; best = i; }
                }
                return best;
            }
        }
        public static float CurrentFloorY
        {
            get { return LevelFloors[CurrentLevel]; }
        }
        // Ramp tunnels: {zLine, x0, x1, upperLevel} — floor
        // slopes from upperLevel at x0 to upperLevel+1 at x1.
        public static readonly float[,] Ramps = new float[,]
        {
            { 750f, 375f, 750f, 0f },
            { 1500f, -375f, -750f, 0f },
            { -375f, 1125f, 1500f, 1f },
            { 2250f, -1500f, -1875f, 1f },
        };
        // Elevator shafts at junctions (x, z).
        public static readonly Vector2[] Elevators =
            new Vector2[]
        {
            new Vector2(-1500f, 750f),
            new Vector2(1500f, 750f),
            new Vector2(-1500f, 2250f),
            new Vector2(1500f, 2250f),
        };
        private float curY; // builder level offset
        public const float HalfExtent = 1000f;
        // Build #475 (Jesse): tunnels cover the FULL Terran
        // land rect underground (x -3000..3000, z -700..3000,
        // WorldData LandMin/Max), not just the old central
        // 2000x2000. Existing lines/stations/portal unchanged.
        public const float MinX = -3000f;
        public const float MaxX = 3000f;
        public const float MinZ = -700f;
        public const float MaxZ = 3000f;
        public const float TunnelHalfWidth = 7f;

        // Vehicle centre: max distance from a corridor centreline.
        // 1 m inside the 7 m wall, so the vehicle body stays in.
        public const float ClampRadius = 6f;

        // 2026-12-03 (build #68 — Jesse: fly in the mines): the fly
        // band — the 12 m between floor (-500) and ceiling (-488),
        // minus the same 2 m clearance the surface fly floor uses
        // (VehicleController.FlyMinAltitude), top and bottom.
        // FollowAir clamps a flying vehicle to [FlyBandMinY,
        // FlyBandMaxY]; FlyCruiseY is the mid-band altitude the
        // autopilot's tunnel leg flies at, and the save restore
        // clamps a flying save back into the same band.
        public const float FlyClearance = 2f;
        public static float FlyBandMinY
        { get { return CurrentFloorY + FlyClearance; } }
        public static float FlyBandMaxY
        { get { return CurrentFloorY + LevelHeight
            - FlyClearance; } }
        public static float FlyCruiseY
        { get { return CurrentFloorY + 6f; } }

        // Tunnel centrelines (build #475: full-map grid,
        // 375 m spacing kept; 15 N-S x 9 E-W = 135 junctions).
        public static readonly float[] LinesX = new float[]
        {
            -2625f, -2250f, -1875f, -1500f, -1125f, -750f,
            -375f, 0f, 375f, 750f, 1125f, 1500f, 1875f,
            2250f, 2625f,
        };
        public static readonly float[] LinesZ = new float[]
        {
            -375f, 0f, 375f, 750f, 1125f, 1500f, 1875f,
            2250f, 2625f,
        };
        // Back-compat alias (old central lines were both axes).
        public static readonly float[] Lines = LinesX;

        // Stations + return portal (keep clear — see the header).
        private static readonly Vector2[] KeepClearXZ = new Vector2[]
        {
            new Vector2(0f, 0f),      // centre station
            new Vector2(-750f, 0f),   // west station
            new Vector2(750f, 0f),    // east station
            new Vector2(14f, 0f),     // return portal
        };
        private const float KeepClearRadius = 30f;

        // --- lighting ---
        private const int FollowLightCount = 4;
        private const float FollowLightY = -489.2f;
        private const float FollowLightRange = 45f;
        private const float FollowLightIntensity = 6f;
        // 2026-12-07 (build #202 — Jesse: no mine in Vossk): the
        // mine is Terran-only now, so the Vossk green branches
        // are gone — warm amber fog / lamps, always.
        private static Color FollowLightColourFor(WorldId world)
        {
            return new Color(1.0f, 0.75f, 0.45f);
        }

        // Underground atmosphere (LateUpdate override, see header).
        private static Color MineFogColourFor(WorldId world)
        {
            return new Color(0.05f, 0.04f, 0.03f);
        }
        private const float MineFogStart = 8f;
        private const float MineFogEnd = 240f;
        private static Color MineAmbientSkyFor(WorldId world)
        {
            return new Color(0.10f, 0.09f, 0.08f);
        }
        private static Color MineAmbientEquatorFor(WorldId world)
        {
            return new Color(0.08f, 0.07f, 0.06f);
        }
        private static Color MineAmbientGroundFor(WorldId world)
        {
            return new Color(0.05f, 0.04f, 0.03f);
        }
        // Sun leak mitigation (see header): the cycle re-sets the
        // full intensity every frame, so this scale is re-applied
        // every frame and never accumulates.
        private const float SunDimFactor = 0.12f;

        private static UndergroundMine instance;
        private Light[] followLights;
        private Light sunLight;

        // ------------------------------------------------------------------
        // Static layout API (MineGateway delegates its height here).
        // ------------------------------------------------------------------

        /// <summary>True when (x, z) is inside any tunnel corridor.</summary>
        public static bool IsInTunnel(float x, float z)
        {
            // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
            // the tunnel lines are offset by the position's own
            // world — Terran lines at x -750..750 (offset 0, the
            // only mine left). Routing by position keeps the
            // Terran result identical.
            float ox = WorldData.WorldOffsetFor(WorldData.WorldForX(x));
            if (x - ox < MinX || x - ox > MaxX
                || z < MinZ || z > MaxZ) return false;
            foreach (float c in LinesX)
            {
                if (Mathf.Abs(x - (c + ox)) <= TunnelHalfWidth) return true;
            }
            foreach (float c in LinesZ)
            {
                if (Mathf.Abs(z - c) <= TunnelHalfWidth) return true;
            }
            return false;
        }

        /// <summary>
        /// Underground ground height — flat -500 on the corridors
        /// (and everywhere else in the region: the clamp is what
        /// keeps the vehicle out of the rock, so no second height
        /// is ever needed — see the file header).
        /// </summary>
        public static float HeightAt(float x, float z)
        {
            // Ramp tunnels slope between levels.
            for (int i = 0; i < Ramps.GetLength(0); i++)
            {
                float rz = Ramps[i, 0], x0 = Ramps[i, 1];
                float x1 = Ramps[i, 2];
                int upper = (int)Ramps[i, 3];
                if (Mathf.Abs(z - rz) <= TunnelHalfWidth
                    && x >= Mathf.Min(x0, x1)
                    && x <= Mathf.Max(x0, x1))
                {
                    float f = (x - x0) / (x1 - x0);
                    return Mathf.Lerp(LevelFloors[upper],
                        LevelFloors[upper + 1], f);
                }
            }
            // Elevator platform carries the vehicle.
            float ey;
            if (ElevatorHeightAt(x, z, out ey)) return ey;
            return CurrentFloorY;
        }

        private static bool ElevatorHeightAt(float x, float z,
            out float y)
        {
            y = 0f;
            if (instance == null) return false;
            for (int i = 0; i < Elevators.Length; i++)
            {
                if (Mathf.Abs(x - Elevators[i].x) <= 6f
                    && Mathf.Abs(z - Elevators[i].y) <= 6f)
                {
                    y = instance.elevatorY[i];
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Tunnel clamp: project the vehicle back to the nearest
        /// corridor centreline when it strays past the wall, and
        /// keep it 7 m inside the region ends. Called from
        /// VehicleController.Update (player, underground, ground
        /// mode AND flying — build #68 lets the player fly the
        /// tunnels, and a flyer must stay out of the rock exactly
        /// like a driver; diving never happens down here) after
        /// the surface rect clamp. At a junction the nearest
        /// centreline wins — either is a valid corridor. X/Z only:
        /// Y is owned by FollowGround (floor) / FollowAir (the
        /// fly band) and is never touched here.
        /// </summary>
        public static void ClampToTunnels(ref Vector3 pos)
        {
            float px = pos.x;
            float pz = pos.z;
            // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
            // the lines and the region ends follow the position's
            // own world. Terran positions route to offset 0, so
            // Terran behaviour is unchanged.
            float ox = WorldData.WorldOffsetFor(WorldData.WorldForX(px));
            float bestX = ox;
            float bestZ = 0f;
            float bestDistSq = float.MaxValue;
            foreach (float c in LinesX)
            {
                float lineX = c + ox;
                float cz = Mathf.Clamp(pz, MinZ, MaxZ);
                float d = (px - lineX) * (px - lineX) + (pz - cz) * (pz - cz);
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    bestX = lineX;
                    bestZ = cz;
                }
            }
            foreach (float c in LinesZ)
            {
                float cx = Mathf.Clamp(px, ox + MinX, ox + MaxX);
                float d = (px - cx) * (px - cx) + (pz - c) * (pz - c);
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    bestX = cx;
                    bestZ = c;
                }
            }
            float dist = Mathf.Sqrt(bestDistSq);
            if (dist > ClampRadius && dist > 0.001f)
            {
                float k = ClampRadius / dist;
                px = bestX + (px - bestX) * k;
                pz = bestZ + (pz - bestZ) * k;
            }
            pos.x = Mathf.Clamp(px, ox + MinX + TunnelHalfWidth, ox + MaxX - TunnelHalfWidth);
            pos.z = Mathf.Clamp(pz, MinZ + TunnelHalfWidth, MaxZ - TunnelHalfWidth);
        }

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("UndergroundMine");
            go.AddComponent<UndergroundMine>();
        }

        // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
        // EnsureVossk is deleted with the Vossk mine — the mine
        // builds Terran only now. VosskWorld no longer calls it.
        // The follow lights and the LateUpdate fog/sun only run
        // while the player is underground in the Terran mine.

        /// <summary>Which world's mine this instance is.</summary>
        public WorldId World { get; private set; }

        private void Awake()
        {
            World = WorldId.Terran;
            instance = this;
            // Terran stays at origin.
            transform.position = new Vector3(WorldData.WorldOffsetFor(World), 0f, 0f);
            for (int level = 0; level < LevelFloors.Length;
                level++)
            {
                curY = LevelFloors[level] - FloorY;
                BuildRock();
                BuildLamps();
                BuildMinerals();
            }
            curY = 0f;
            BuildTrack();
            BuildCarts();
            BuildRampsAndElevators();
            BuildFollowLights();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            // The four follow-lights ride the player (see the
            // header): ahead, behind, left, right, just under the
            // ceiling. Off the moment the player leaves the mine.
            // 2026-12-07 (build #202 — Jesse: no mine in Vossk):
            // a single instance now — the lights follow a player
            // underground in the Terran mine (x -1000..1000).
            bool underground = MineGateway.IsUnderground;
            VehicleController player = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (underground && player != null)
            {
                playerYHint = player.transform.position.y;
                TickElevators(player, Time.deltaTime);
            }
            bool on = underground && player != null
                && WorldData.WorldForX(player.transform.position.x) == World;
            if (followLights == null)
            {
                return;
            }
            for (int i = 0; i < followLights.Length; i++)
            {
                if (followLights[i] == null)
                {
                    continue;
                }
                followLights[i].enabled = on;
            }
            if (!on)
            {
                return;
            }
            Transform t = player.transform;
            Vector3 fwd = t.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f)
            {
                fwd = Vector3.forward;
            }
            fwd.Normalize();
            Vector3 right = new Vector3(-fwd.z, 0f, fwd.x);
            Vector3 p = t.position;
            followLights[0].transform.position = p + fwd * 25f + Vector3.up * ((CurrentFloorY + LevelHeight - 0.8f) - p.y);
            followLights[1].transform.position = p - fwd * 20f + Vector3.up * ((CurrentFloorY + LevelHeight - 0.8f) - p.y);
            followLights[2].transform.position = p + right * 18f + Vector3.up * ((CurrentFloorY + LevelHeight - 0.8f) - p.y);
            followLights[3].transform.position = p - right * 18f + Vector3.up * ((CurrentFloorY + LevelHeight - 0.8f) - p.y);
        }

        private void LateUpdate()
        {
            // Underground atmosphere (see the header): fog, ambient
            // and the sun dim run AFTER DayNightCycle's Update, so
            // they win while the player is down here. When the
            // player leaves, this does nothing and the cycle /
            // OceanBuilder own the values again on the next frame.
            // OceanBuilder's underwater-fog branch is gated out
            // while underground (its LateUpdate), so the two never
            // fight; OceanBubbles' ambient bubbles are gated the
            // same way.
            // 2026-12-02 (build 18): gated to this instance's own
            // world as well — two instances running the sun dim
            // would scale it twice per frame (0.12 x 0.12).
            if (!MineGateway.IsUnderground)
            {
                return;
            }
            VehicleController undergroundPlayer = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle : null;
            if (undergroundPlayer == null
                || WorldData.WorldForX(undergroundPlayer.transform.position.x) != World)
            {
                return;
            }
            RenderSettings.fogColor = MineFogColourFor(World);
            RenderSettings.fogStartDistance = MineFogStart;
            RenderSettings.fogEndDistance = MineFogEnd;
            RenderSettings.ambientSkyColor = MineAmbientSkyFor(World);
            RenderSettings.ambientEquatorColor = MineAmbientEquatorFor(World);
            RenderSettings.ambientGroundColor = MineAmbientGroundFor(World);
            // Sun leak: main-light shadows are off, so the sun
            // shines through the ceiling — dim it to 12% while
            // underground (the cycle re-sets full intensity every
            // frame, so this never accumulates and the surface is
            // untouched).
            if (sunLight == null)
            {
                Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (Light l in lights)
                {
                    if (l != null && l.type == LightType.Directional)
                    {
                        sunLight = l;
                        break;
                    }
                }
            }
            if (sunLight != null)
            {
                sunLight.intensity *= SunDimFactor;
            }
        }

        // ------------------------------------------------------------------
        // Rock: floor strips, segmented walls, full ceiling.
        // ------------------------------------------------------------------

        private Material MakeRockMaterial(string textureName, Color fallback)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            Texture2D tex = Resources.Load<Texture2D>("UndergroundTextures/" + textureName);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                // 2026-12-07 (build #202 — Jesse: no mine in
                // Vossk): no green tint anymore — white, always.
                mat.SetColor("_BaseColor", Color.white);
            }
            else
            {
                Debug.LogWarning("[UndergroundMine] Rock texture missing: UndergroundTextures/"
                    + textureName + " — keeping flat colour.");
                mat.SetColor("_BaseColor", fallback);
            }
            // Double-sided: one winding serves every face (same
            // rule as the ocean water).
            mat.SetInt("_Cull", 0);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.35f);
            return mat;
        }

        private void BuildRock()
        {
            Material floorMat = MakeRockMaterial("Rock031", WorldTheme.ThemeColor(new Color(0.32f, 0.30f, 0.28f), World));
            Material wallMat = MakeRockMaterial("Rock062", WorldTheme.ThemeColor(new Color(0.30f, 0.28f, 0.26f), World));
            Material ceilingMat = MakeRockMaterial("Rock063", WorldTheme.ThemeColor(new Color(0.28f, 0.27f, 0.25f), World));

            // Floor: one 2000x14 m strip per tunnel, world-based UVs
            // (tile every 10 m). The E-W strips sit 0.02 m higher
            // so the two layers never z-fight where they cross at
            // the junctions (2 cm, invisible under the vehicle).
            List<Vector3> fVerts = new List<Vector3>();
            List<int> fTris = new List<int>();
            List<Vector2> fUvs = new List<Vector2>();
            foreach (float c in LinesX)
            {
                AddFloorStrip(fVerts, fTris, fUvs, true, c, FloorY + curY);
            }
            foreach (float c in LinesZ)
            {
                AddFloorStrip(fVerts, fTris, fUvs, false, c, FloorY + curY + 0.02f);
            }
            BuildMeshObject("MineFloor", transform, fVerts, fTris, fUvs, floorMat);

            // Walls: each tunnel's two side walls, segmented so
            // they STOP at every crossing (the junction stays open)
            // and capped at the region ends. UVs tile every 8 m.
            List<Vector3> wVerts = new List<Vector3>();
            List<int> wTris = new List<int>();
            List<Vector2> wUvs = new List<Vector2>();
            foreach (float c in LinesX)
            {
                AddTunnelWalls(wVerts, wTris, wUvs, true, c);
            }
            foreach (float c in LinesZ)
            {
                AddTunnelWalls(wVerts, wTris, wUvs, false, c);
            }
            BuildMeshObject("MineWalls", transform, wVerts, wTris, wUvs, wallMat);

            // Ceiling: ONE 2000x2000 m slab at y = -488 over the
            // whole region — no open sky anywhere underground.
            // UVs tile every 12 m (Rock063 is 1024x512, so a 12 m
            // tile keeps square texels).
            List<Vector3> cVerts = new List<Vector3>();
            List<int> cTris = new List<int>();
            List<Vector2> cUvs = new List<Vector2>();
            AddQuad(cVerts, cTris, cUvs,
                new Vector3(MinX, CeilingY + curY, MinZ),
                new Vector3(MaxX, CeilingY + curY, MinZ),
                new Vector3(MinX, CeilingY + curY, MaxZ),
                new Vector3(MaxX, CeilingY + curY, MaxZ),
                12f);
            BuildMeshObject("MineCeiling", transform, cVerts, cTris, cUvs, ceilingMat);
        }

        // One floor strip: 2000 m long, 14 m wide, centred on the
        // given N-S (x = c) or E-W (z = c) centreline.
        private void AddFloorStrip(List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            bool northSouth, float c, float y)
        {
            Vector3 a, b, d, e;
            if (northSouth)
            {
                a = new Vector3(c - TunnelHalfWidth, y, MinZ);
                b = new Vector3(c + TunnelHalfWidth, y, MinZ);
                d = new Vector3(c - TunnelHalfWidth, y, MaxZ);
                e = new Vector3(c + TunnelHalfWidth, y, MaxZ);
            }
            else
            {
                a = new Vector3(MinX, y, c - TunnelHalfWidth);
                b = new Vector3(MaxX, y, c - TunnelHalfWidth);
                d = new Vector3(MinX, y, c + TunnelHalfWidth);
                e = new Vector3(MaxX, y, c + TunnelHalfWidth);
            }
            AddQuad(verts, tris, uvs, a, b, d, e, 10f);
        }

        // Both side walls of one tunnel, in segments between the
        // five crossings (gaps of 14 m at each junction), plus an
        // end cap across the corridor at each region end.
        private void AddTunnelWalls(List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            bool northSouth, float c)
        {
            // Segment bounds along the tunnel: the crossings block
            // ±7 m around each centreline.
            // Build #475: segment bounds from the crossing
            // lines of the full-map grid.
            float[] cross = northSouth ? LinesZ : LinesX;
            float lo = northSouth ? MinZ : MinX;
            float hi = northSouth ? MaxZ : MaxX;
            System.Collections.Generic.List<float> edgeList =
                new System.Collections.Generic.List<float>();
            edgeList.Add(lo);
            foreach (float cl in cross)
            {
                edgeList.Add(cl - TunnelHalfWidth);
                edgeList.Add(cl + TunnelHalfWidth);
            }
            edgeList.Add(hi);
            float[] edges = edgeList.ToArray();
            for (int i = 0; i < edges.Length; i += 2)
            {
                float s0 = edges[i];
                float s1 = edges[i + 1];
                foreach (float side in new float[] { -TunnelHalfWidth, TunnelHalfWidth })
                {
                    Vector3 a, b, d, e;
                    if (northSouth)
                    {
                        float x = c + side;
                        a = new Vector3(x, FloorY + curY, s0);
                        b = new Vector3(x, CeilingY + curY, s0);
                        d = new Vector3(x, FloorY + curY, s1);
                        e = new Vector3(x, CeilingY + curY, s1);
                    }
                    else
                    {
                        float z = c + side;
                        a = new Vector3(s0, FloorY + curY, z);
                        b = new Vector3(s0, CeilingY + curY, z);
                        d = new Vector3(s1, FloorY + curY, z);
                        e = new Vector3(s1, CeilingY + curY, z);
                    }
                    AddWallQuad(verts, tris, uvs, a, b, d, e, 8f);
                }
            }
            // End caps: one quad across the corridor at each end.
            // Same vertex order as the side walls (bottom-start,
            // top-start, bottom-end, top-end) so the UVs map.
            foreach (float end in new float[] {
                northSouth ? MinZ : MinX,
                northSouth ? MaxZ : MaxX })
            {
                Vector3 a, b, d, e;
                if (northSouth)
                {
                    a = new Vector3(c - TunnelHalfWidth, FloorY + curY, end);
                    b = new Vector3(c - TunnelHalfWidth, CeilingY + curY, end);
                    d = new Vector3(c + TunnelHalfWidth, FloorY + curY, end);
                    e = new Vector3(c + TunnelHalfWidth, CeilingY + curY, end);
                }
                else
                {
                    a = new Vector3(end, FloorY + curY, c - TunnelHalfWidth);
                    b = new Vector3(end, CeilingY + curY, c - TunnelHalfWidth);
                    d = new Vector3(end, FloorY + curY, c + TunnelHalfWidth);
                    e = new Vector3(end, CeilingY + curY, c + TunnelHalfWidth);
                }
                AddWallQuad(verts, tris, uvs, a, b, d, e, 8f);
            }
        }

        // Flat quad (a, b) -> (d, e), up-facing winding, UVs from
        // world XZ /  tile metres (rock tiles, not 0..1).
        private void AddQuad(List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            Vector3 a, Vector3 b, Vector3 d, Vector3 e, float tile)
        {
            int baseIndex = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(d);
            verts.Add(e);
            uvs.Add(new Vector2(a.x / tile, a.z / tile));
            uvs.Add(new Vector2(b.x / tile, b.z / tile));
            uvs.Add(new Vector2(d.x / tile, d.z / tile));
            uvs.Add(new Vector2(e.x / tile, e.z / tile));
            tris.Add(baseIndex);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 3);
        }

        // Vertical quad (a bottom, b top, d bottom, e top), both
        // windings (the rock material is double-sided anyway; the
        // second winding also fixes the normals for the far side).
        // UVs from along-length and height / tile metres.
        private void AddWallQuad(List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            Vector3 a, Vector3 b, Vector3 d, Vector3 e, float tile)
        {
            int baseIndex = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(d);
            verts.Add(e);
            float u0 = (Mathf.Abs(a.x - d.x) > 0.01f ? a.x : a.z) / tile;
            float u1 = (Mathf.Abs(a.x - d.x) > 0.01f ? d.x : d.z) / tile;
            uvs.Add(new Vector2(u0, a.y / tile));
            uvs.Add(new Vector2(u0, b.y / tile));
            uvs.Add(new Vector2(u1, d.y / tile));
            uvs.Add(new Vector2(u1, e.y / tile));
            tris.Add(baseIndex);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 3);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 1);
            tris.Add(baseIndex + 2);
            tris.Add(baseIndex + 3);
        }

        private GameObject BuildMeshObject(string name, Transform parent,
            List<Vector3> verts, List<int> tris, List<Vector2> uvs, Material mat)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ------------------------------------------------------------------
        // Lamps: emissive fixtures + four real follow-lights.
        // ------------------------------------------------------------------

        private void BuildLamps()
        {
            // One lamp every 50 m along every tunnel centreline
            // (40 per tunnel, 400 total) + a brighter one at each
            // of the 25 junctions. Rod + cage are combined cubes,
            // bulbs combined spheres — 3 draw calls for all of them.
            // Bulb material is emissive with glow=false (never
            // dimmed by the day/night cycle — like the aviation
            // beacons), so the mine reads the same day and night.
            Material rodMat = WorldMaterials.Get(WorldTheme.ThemeColor(new Color(0.25f, 0.23f, 0.20f), World), 0.35f, 0.5f);
            Material bulbMat = WorldMaterials.GetEmissive(WorldTheme.ThemeColor(new Color(1.0f, 0.72f, 0.35f), World), false);
            List<Matrix4x4> rods = new List<Matrix4x4>();
            List<Matrix4x4> cages = new List<Matrix4x4>();
            List<Matrix4x4> bulbs = new List<Matrix4x4>();
            // Build #475: full-map grid; 75 m spacing (was
            // 50) keeps the combined lamp meshes bounded
            // (~1,500 fixtures, still 3 draw calls).
            foreach (float c in LinesX)
            {
                for (float s = MinZ + 25f; s <= MaxZ - 25f; s += 75f)
                {
                    AddLamp(rods, cages, bulbs, true, c, s, 1f);
                }
            }
            foreach (float c in LinesZ)
            {
                for (float s = MinX + 25f; s <= MaxX - 25f; s += 75f)
                {
                    AddLamp(rods, cages, bulbs, false, c, s, 1f);
                }
            }
            foreach (float cx in LinesX)
            {
                foreach (float cz in LinesZ)
                {
                    // Junction lamps hang a little lower and bigger
                    // so the crossings read as lit spaces.
                    AddLamp(rods, cages, bulbs, true, cx, cz, 1.6f);
                }
            }
            PropMeshUtil.CreateCombined("MineLampRods", transform, PropMeshUtil.Cube, rods, rodMat, false);
            PropMeshUtil.CreateCombined("MineLampCages", transform, PropMeshUtil.Cube, cages, rodMat, false);
            PropMeshUtil.CreateCombined("MineLampBulbs", transform, PropMeshUtil.Sphere, bulbs, bulbMat, false);
        }

        private void AddLamp(List<Matrix4x4> rods, List<Matrix4x4> cages, List<Matrix4x4> bulbs,
            bool northSouth, float c, float s, float scale)
        {
            Vector3 centre = northSouth
                ? new Vector3(c, 0f, s)
                : new Vector3(s, 0f, c);
            float rodH = 1.2f * scale;
            rods.Add(Matrix4x4.TRS(
                new Vector3(centre.x, CeilingY + curY - rodH * 0.5f, centre.z),
                Quaternion.identity, new Vector3(0.12f, rodH, 0.12f)));
            float bulbY = CeilingY + curY - rodH - 0.25f * scale;
            cages.Add(Matrix4x4.TRS(
                new Vector3(centre.x, bulbY, centre.z),
                Quaternion.identity, new Vector3(0.55f * scale, 0.55f * scale, 0.55f * scale)));
            bulbs.Add(Matrix4x4.TRS(
                new Vector3(centre.x, bulbY, centre.z),
                Quaternion.identity, new Vector3(0.4f * scale, 0.4f * scale, 0.4f * scale)));
        }

        private void BuildFollowLights()
        {
            followLights = new Light[FollowLightCount];
            for (int i = 0; i < FollowLightCount; i++)
            {
                GameObject go = new GameObject("MineFollowLight" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(0f, FollowLightY, 0f);
                Light light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = FollowLightColourFor(World);
                light.intensity = FollowLightIntensity;
                light.range = FollowLightRange;
                light.shadows = LightShadows.None;
                light.enabled = false;
                followLights[i] = light;
            }
        }

        // ------------------------------------------------------------------
        // Staged-model loading (same shape as StructureModels: the
        // spec carries per-submesh colours in OBJ group order, the
        // mesh is loaded from Resources, materials are built in
        // code — the staged OBJs have no .mtl. Metallic is capped
        // at 0.35 (no reflection probes — high metallic reads
        // black). If the imported mesh has a different submesh
        // count than the spec, colours repeat from the start.
        // ------------------------------------------------------------------

        private struct ModelSpec
        {
            public string Folder;
            public string Name;
            public Color[] Colors;
            public float[] Metallic;
            public float[] Smoothness;
            public string[] DiffuseTex;
            public string[] NormalTex;
            public int EmissiveIndex;
            public Color Emissive;
        }

        private Mesh LoadModelMesh(ModelSpec spec)
        {
            Mesh mesh = Resources.Load<Mesh>(spec.Folder + "/" + spec.Name + "/" + spec.Name);
            if (mesh == null)
            {
                Debug.LogError("[UndergroundMine] Model mesh not found at Resources/"
                    + spec.Folder + "/" + spec.Name + "/" + spec.Name + " — skipped.");
                return null;
            }
            if (!mesh.isReadable)
            {
                // CombineMeshes silently drops a non-readable mesh.
                // The mine OBJ metas carry isReadable: 1 (see the
                // file header) — if this fires, a meta regressed.
                Debug.LogError("[UndergroundMine] Model not readable: Resources/"
                    + spec.Folder + "/" + spec.Name + "/" + spec.Name
                    + " — the .obj.meta needs isReadable: 1 in its meshes block.");
                return null;
            }
            return mesh;
        }

        private Material[] BuildModelMaterials(ModelSpec spec, Mesh mesh)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                return new Material[0];
            }
            int count = mesh != null ? mesh.subMeshCount : spec.Colors.Length;
            if (count <= 0)
            {
                count = spec.Colors.Length;
            }
            Material[] mats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                int ci = spec.Colors.Length > 0 ? i % spec.Colors.Length : 0;
                Material mat = new Material(shader);
                // A staged diffuse texture wins over the flat
                // colour (white base so the texture reads true);
                // otherwise the flat colour is the surface.
                string diffuse = spec.DiffuseTex != null && ci < spec.DiffuseTex.Length
                    ? spec.DiffuseTex[ci] : null;
                Texture2D tex = null;
                if (!string.IsNullOrEmpty(diffuse))
                {
                    tex = Resources.Load<Texture2D>(spec.Folder + "/" + spec.Name + "/" + diffuse);
                }
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetColor("_BaseColor", Color.white);
                }
                else
                {
                    mat.SetColor("_BaseColor", spec.Colors[ci]);
                }
                string normal = spec.NormalTex != null && ci < spec.NormalTex.Length
                    ? spec.NormalTex[ci] : null;
                if (!string.IsNullOrEmpty(normal))
                {
                    Texture2D normalTex = Resources.Load<Texture2D>(
                        spec.Folder + "/" + spec.Name + "/" + normal);
                    if (normalTex != null)
                    {
                        mat.SetTexture("_BumpMap", normalTex);
                    }
                }
                mat.SetFloat("_Metallic", spec.Metallic != null && ci < spec.Metallic.Length
                    ? Mathf.Min(0.35f, spec.Metallic[ci]) : 0f);
                mat.SetFloat("_Smoothness", spec.Smoothness != null && ci < spec.Smoothness.Length
                    ? spec.Smoothness[ci] : 0.5f);
                if (spec.EmissiveIndex >= 0 && i == spec.EmissiveIndex)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", spec.Emissive);
                }
                mats[i] = mat;
            }
            return mats;
        }

        // Combines many transformed copies of one multi-submesh
        // source mesh into ONE mesh (mergeSubMeshes=false, so the
        // submesh/material split survives — PropMeshUtil.Combine
        // merges everything into one submesh, which would lose the
        // per-material colours). One GameObject per piece type.
        private GameObject PlaceCombined(string name, ModelSpec spec, List<Matrix4x4> matrices)
        {
            if (matrices.Count == 0)
            {
                return null;
            }
            Mesh source = LoadModelMesh(spec);
            if (source == null)
            {
                return null;
            }
            CombineInstance[] instances = new CombineInstance[matrices.Count];
            for (int i = 0; i < matrices.Count; i++)
            {
                instances[i].mesh = source;
                instances[i].transform = matrices[i];
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(instances, false, true);
            mesh.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = BuildModelMaterials(spec, mesh);
            return go;
        }

        // Rail material colours, in OBJ group order (Ballast,
        // Sleeper, Rail, Rail_Top, Iron, Bolt, then the piece's
        // extras). Textures verified by eye: tex0 is ballast
        // gravel, tex2 is dark sleeper wood; the rails/iron/bolts
        // have no staged texture and are flat steel. RailStraight
        // and RailCurve share the 6-group spec; the switch,
        // diamond and buffer stop extend it with their extras.
        private ModelSpec RailSpec(string name, Color[] extraColors, string[] extraDiffuse,
            string[] extraNormal, int emissiveIndex, Color emissive)
        {
            Color[] colors = new Color[]
            {
                Color.white,                            // Ballast (tex0)
                Color.white,                            // Sleeper (tex2)
                new Color(0.62f, 0.64f, 0.67f),         // Rail
                new Color(0.75f, 0.77f, 0.80f),         // Rail_Top
                new Color(0.45f, 0.46f, 0.48f),         // Iron
                new Color(0.35f, 0.35f, 0.36f),         // Bolt
            };
            float[] metallic = new float[] { 0f, 0f, 0.35f, 0.35f, 0.35f, 0.35f };
            float[] smoothness = new float[] { 0.5f, 0.5f, 0.65f, 0.7f, 0.55f, 0.5f };
            string[] diffuse = new string[]
            {
                name + "_tex0", name + "_tex2", null, null, null, null,
            };
            string[] normal = new string[]
            {
                name + "_tex1_n", name + "_tex3_n", null, null, null, null,
            };
            if (extraColors != null && extraColors.Length > 0)
            {
                Color[] c2 = new Color[colors.Length + extraColors.Length];
                float[] m2 = new float[metallic.Length + extraColors.Length];
                float[] s2 = new float[smoothness.Length + extraColors.Length];
                string[] d2 = new string[diffuse.Length + extraColors.Length];
                string[] n2 = new string[normal.Length + extraColors.Length];
                colors.CopyTo(c2, 0);
                metallic.CopyTo(m2, 0);
                smoothness.CopyTo(s2, 0);
                diffuse.CopyTo(d2, 0);
                normal.CopyTo(n2, 0);
                for (int i = 0; i < extraColors.Length; i++)
                {
                    c2[colors.Length + i] = extraColors[i];
                    m2[metallic.Length + i] = 0f;
                    s2[smoothness.Length + i] = 0.5f;
                    d2[diffuse.Length + i] = extraDiffuse != null ? extraDiffuse[i] : null;
                    n2[normal.Length + i] = extraNormal != null ? extraNormal[i] : null;
                }
                colors = c2;
                metallic = m2;
                smoothness = s2;
                diffuse = d2;
                normal = n2;
            }
            ModelSpec spec = new ModelSpec();
            spec.Folder = "MineTracks";
            spec.Name = name;
            spec.Colors = colors;
            spec.Metallic = metallic;
            spec.Smoothness = smoothness;
            spec.DiffuseTex = diffuse;
            spec.NormalTex = normal;
            spec.EmissiveIndex = emissiveIndex;
            spec.Emissive = emissive;
            return spec;
        }

        // ------------------------------------------------------------------
        // Railway: main lines x = 0 and z = 0, diamond at the centre,
        // switches at (0,-375) and (375,0), spurs off each switch,
        // buffer stops at the four main-line ends.
        // ------------------------------------------------------------------

        private void BuildTrack()
        {
            // Straight tiling: 8 m segments, centres -992..-8 and
            // 8..992 (the diamond owns -4..4 at the centre, and the
            // line runs -996..996 with 4 m of bare floor to each
            // end wall, where the buffer stops sit).
            List<Matrix4x4> nsStraights = new List<Matrix4x4>();
            List<Matrix4x4> ewStraights = new List<Matrix4x4>();
            for (float s = -992f; s <= -8f; s += 8f)
            {
                if (!Mathf.Approximately(s, -380f) && !Mathf.Approximately(s, -372f))
                {
                    nsStraights.Add(TrackMatrix(0f, s, 0f, 0.2f));
                }
                if (!Mathf.Approximately(s, 372f) && !Mathf.Approximately(s, 380f))
                {
                    ewStraights.Add(TrackMatrix(s, 0f, 90f, 0.2f));
                }
            }
            for (float s = 8f; s <= 992f; s += 8f)
            {
                if (!Mathf.Approximately(s, -380f) && !Mathf.Approximately(s, -372f))
                {
                    nsStraights.Add(TrackMatrix(0f, s, 0f, 0.2f));
                }
                if (!Mathf.Approximately(s, 372f) && !Mathf.Approximately(s, 380f))
                {
                    ewStraights.Add(TrackMatrix(s, 0f, 90f, 0.2f));
                }
            }
            ModelSpec straightSpec = RailSpec("RailStraight", null, null, null, -1, Color.clear);
            PlaceCombined("MineRailStraightNS", straightSpec, nsStraights);
            PlaceCombined("MineRailStraightEW", straightSpec, ewStraights);

            // Diamond crossing at the centre junction, where the
            // two main lines cross.
            ModelSpec diamondSpec = RailSpec("RailDiamondCrossing",
                new Color[] { new Color(0.45f, 0.46f, 0.48f) },
                null, null, -1, Color.clear);
            PlaceCombined("MineRailDiamond", diamondSpec,
                new List<Matrix4x4> { TrackMatrix(0f, 0f, 0f, 0.2f) });

            // Switches: (0,-375) on the N-S main (straight road
            // along Z), (375,0) on the E-W main (straight road
            // along X, yaw 90). Each switch replaces the two
            // straight segments it covers (skipped above).
            ModelSpec switchSpec = RailSpec("RailSwitch",
                new Color[]
                {
                    new Color(0.45f, 0.46f, 0.48f), // Cast
                    new Color(0.62f, 0.64f, 0.67f), // Steel
                    WorldTheme.ThemeColor(new Color(0.75f, 0.15f, 0.12f), World), // Paint_Red
                    new Color(0.92f, 0.92f, 0.90f), // Paint_White
                    new Color(0.08f, 0.08f, 0.08f), // Paint_Black
                    new Color(0.55f, 0.55f, 0.55f), // Paint_Grey
                },
                null, null, -1, Color.clear);
            PlaceCombined("MineRailSwitchSouth", switchSpec,
                new List<Matrix4x4> { TrackMatrix(0f, -375f, 0f, 0.7165f) });
            PlaceCombined("MineRailSwitchEast", switchSpec,
                new List<Matrix4x4> { TrackMatrix(375f, 0f, 90f, 0.7165f) });

            // Spur off each switch: one 45-degree curve continuing
            // the diverging road to 90°, one straight, one buffer
            // stop at the branch-corridor wall. The join is
            // approximate (see the file header): the diverging
            // road is assumed to start at the switch's south end
            // and end 45° off at local (4.686, 3.314) — the curve
            // piece's own start->end. Local chain offsets, rotated
            // by the switch yaw: curve centre (10.64, 6.38) yaw
            // +45, spur straight centre (20, 8), buffer stop
            // centre (27, 8).
            ModelSpec curveSpec = RailSpec("RailCurve", null, null, null, -1, Color.clear);
            List<Matrix4x4> curves = new List<Matrix4x4>();
            List<Matrix4x4> spurStraights = new List<Matrix4x4>();
            List<Matrix4x4> spurStops = new List<Matrix4x4>();
            AddSwitchSpur(curves, spurStraights, spurStops,
                new Vector2(0f, -375f), 0f);
            AddSwitchSpur(curves, spurStraights, spurStops,
                new Vector2(375f, 0f), 90f);
            PlaceCombined("MineRailCurves", curveSpec, curves);
            PlaceCombined("MineRailSpurStraights", straightSpec, spurStraights);

            // Buffer stops: the four main-line ends + the two spur
            // ends. Glow_Red (submesh 10) is emissive — the red
            // stop lamps read in the dark.
            ModelSpec stopSpec = RailSpec("RailBufferStop",
                new Color[]
                {
                    new Color(0.62f, 0.64f, 0.67f), // Steel
                    WorldTheme.ThemeColor(new Color(0.85f, 0.65f, 0.15f), World), // Buffer_Beam
                    WorldTheme.ThemeColor(new Color(0.75f, 0.15f, 0.12f), World), // Paint_Red
                    new Color(0.08f, 0.08f, 0.08f), // Paint_Black
                    WorldTheme.ThemeColor(new Color(0.80f, 0.10f, 0.08f), World), // Glow_Red
                },
                null, null, 10, WorldTheme.ThemeColor(new Color(0.80f, 0.10f, 0.08f), World));
            List<Matrix4x4> stops = new List<Matrix4x4>(spurStops);
            stops.Add(TrackMatrix(0f, -994f, 0f, 0.9525f));
            stops.Add(TrackMatrix(0f, 994f, 180f, 0.9525f));
            stops.Add(TrackMatrix(-994f, 0f, 90f, 0.9525f));
            stops.Add(TrackMatrix(994f, 0f, 270f, 0.9525f));
            PlaceCombined("MineRailBufferStops", stopSpec, stops);
        }

        // One track piece: position on the floor (ground offset
        // lifts the mesh so its lowest point sits on -500 m) with
        // a yaw in degrees. The models run along local +Z.
        private Matrix4x4 TrackMatrix(float x, float z, float yawDeg, float groundOffset)
        {
            return Matrix4x4.TRS(
                new Vector3(x, FloorY + groundOffset, z),
                Quaternion.Euler(0f, yawDeg, 0f),
                Vector3.one);
        }

        private void AddSwitchSpur(List<Matrix4x4> curves, List<Matrix4x4> spurStraights,
            List<Matrix4x4> spurStops, Vector2 switchXZ, float switchYawDeg)
        {
            Quaternion rot = Quaternion.Euler(0f, switchYawDeg, 0f);
            Vector3 switchPos = new Vector3(switchXZ.x, 0f, switchXZ.y);
            Vector3 curveCentre = switchPos + rot * new Vector3(10.64f, 0f, 6.38f);
            curves.Add(Matrix4x4.TRS(
                new Vector3(curveCentre.x, FloorY + 0.2f, curveCentre.z),
                Quaternion.Euler(0f, switchYawDeg + 45f, 0f), Vector3.one));
            Vector3 straightCentre = switchPos + rot * new Vector3(20f, 0f, 8f);
            spurStraights.Add(Matrix4x4.TRS(
                new Vector3(straightCentre.x, FloorY + 0.2f, straightCentre.z),
                Quaternion.Euler(0f, switchYawDeg + 90f, 0f), Vector3.one));
            Vector3 stopCentre = switchPos + rot * new Vector3(27f, 0f, 8f);
            spurStops.Add(Matrix4x4.TRS(
                new Vector3(stopCentre.x, FloorY + 0.9525f, stopCentre.z),
                Quaternion.Euler(0f, switchYawDeg + 90f, 0f), Vector3.one));
        }

        // ------------------------------------------------------------------
        // Mine carts: static, parked on their own narrow-gauge rails
        // as sidings beside the main line — NEVER on the
        // standard-gauge track (see the file header).
        // ------------------------------------------------------------------

        private void BuildCarts()
        {
            ModelSpec spec = new ModelSpec();
            spec.Folder = "MineCart";
            spec.Name = "MineCart";
            // OBJ group order: Wood_Weathered, Iron, Cart_Iron,
            // Rail_Steel, Ore, Gold. tex0 is weathered wood, tex4
            // is rusty ore; the irons and gold are flat colours.
            spec.Colors = new Color[]
            {
                Color.white,                            // Wood (tex0)
                new Color(0.35f, 0.33f, 0.30f),         // Iron
                new Color(0.30f, 0.28f, 0.26f),         // Cart_Iron
                new Color(0.62f, 0.64f, 0.67f),         // Rail_Steel
                Color.white,                            // Ore (tex4)
                new Color(0.95f, 0.75f, 0.25f),         // Gold
            };
            spec.Metallic = new float[] { 0f, 0.35f, 0.35f, 0.35f, 0f, 0.35f };
            spec.Smoothness = new float[] { 0.5f, 0.55f, 0.55f, 0.65f, 0.5f, 0.7f };
            spec.DiffuseTex = new string[]
            {
                "MineCart_tex0", null, null, null, "MineCart_tex4", null,
            };
            spec.NormalTex = new string[]
            {
                "MineCart_tex1_n", null, null, null, "MineCart_tex5_n", null,
            };
            spec.EmissiveIndex = -1;
            spec.Emissive = Color.clear;

            // Sidings beside the N-S main line (x = 0): east side
            // at z -120 and -620, west side at z 260. Each cart's
            // own 1.8 m rail piece runs along local +Z.
            Vector3[] positions = new Vector3[]
            {
                new Vector3(4.5f, FloorY + 0.5146f, -120f),
                new Vector3(-4.5f, FloorY + 0.5146f, 260f),
                new Vector3(4.5f, FloorY + 0.5146f, -620f),
            };
            float[] yaws = new float[] { 0f, 180f, 0f };
            List<Matrix4x4> matrices = new List<Matrix4x4>();
            for (int i = 0; i < positions.Length; i++)
            {
                matrices.Add(Matrix4x4.TRS(positions[i],
                    Quaternion.Euler(0f, yaws[i], 0f), Vector3.one));
            }
            GameObject go = PlaceCombined("MineCarts", spec, matrices);
            if (go == null)
            {
                return;
            }
            // BoxColliders so the vehicle bumps around a parked
            // cart instead of driving through it (the combined
            // mesh itself has no collider). Local position, not
            // world position — the combined mesh GO sits at the
            // root's position, so a world position would put the
            // colliders at the wrong carts.
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject col = new GameObject("MineCartCollider" + i);
                col.transform.SetParent(go.transform, false);
                col.transform.localPosition = positions[i];
                col.transform.rotation = Quaternion.Euler(0f, yaws[i], 0f);
                BoxCollider box = col.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.5f, 0f);
                box.size = new Vector3(0.9f, 1.0f, 1.8f);
            }
        }

        // ------------------------------------------------------------------
        // Minerals: clusters embedded in the tunnel walls.
        // ------------------------------------------------------------------

        private ModelSpec MineralSpec(string name, Color[] colors, float[] metallic,
            float[] smoothness, int emissiveIndex, Color emissive)
        {
            ModelSpec spec = new ModelSpec();
            spec.Folder = "Minerals";
            spec.Name = name;
            spec.Colors = colors;
            spec.Metallic = metallic;
            spec.Smoothness = smoothness;
            spec.DiffuseTex = null;
            spec.NormalTex = null;
            spec.EmissiveIndex = emissiveIndex;
            spec.Emissive = emissive;
            return spec;
        }

        private void BuildMinerals()
        {
            // Submesh order == OBJ group order (see the file
            // header for the colour choices). Gems get a faint
            // emissive so they read in the dark; gold/pyrite get
            // the capped 0.35 metallic.
            ModelSpec[] specs = new ModelSpec[]
            {
                MineralSpec("QuartzCluster",
                    new Color[] { new Color(0.85f, 0.87f, 0.90f), new Color(0.40f, 0.38f, 0.35f) },
                    new float[] { 0f, 0f }, new float[] { 0.9f, 0.5f },
                    -1, Color.clear),
                MineralSpec("AmethystGeode",
                    new Color[]
                    {
                        new Color(0.45f, 0.20f, 0.65f), new Color(0.65f, 0.50f, 0.80f),
                        new Color(0.35f, 0.33f, 0.30f), new Color(0.80f, 0.75f, 0.70f),
                        new Color(0.40f, 0.50f, 0.70f),
                    },
                    new float[] { 0f, 0f, 0f, 0f, 0f },
                    new float[] { 0.85f, 0.8f, 0.5f, 0.6f, 0.6f },
                    0, new Color(0.15f, 0.05f, 0.25f)),
                MineralSpec("Diamond",
                    new Color[] { new Color(0.90f, 0.95f, 1.0f) },
                    new float[] { 0.1f }, new float[] { 0.95f },
                    0, new Color(0.10f, 0.12f, 0.15f)),
                MineralSpec("EmeraldCut",
                    new Color[] { new Color(0.05f, 0.55f, 0.25f) },
                    new float[] { 0f }, new float[] { 0.9f },
                    0, new Color(0.02f, 0.12f, 0.05f)),
                MineralSpec("Sapphire",
                    new Color[] { new Color(0.10f, 0.20f, 0.70f) },
                    new float[] { 0f }, new float[] { 0.9f },
                    0, new Color(0.02f, 0.04f, 0.15f)),
                MineralSpec("CitrinePoint",
                    new Color[] { new Color(0.95f, 0.70f, 0.20f), new Color(0.40f, 0.38f, 0.35f) },
                    new float[] { 0f, 0f }, new float[] { 0.85f, 0.5f },
                    0, new Color(0.20f, 0.10f, 0.0f)),
                MineralSpec("GoldOre",
                    new Color[]
                    {
                        new Color(0.15f, 0.13f, 0.12f), new Color(0.80f, 0.80f, 0.78f),
                        new Color(0.95f, 0.75f, 0.25f),
                    },
                    new float[] { 0f, 0f, 0.35f }, new float[] { 0.5f, 0.6f, 0.7f },
                    -1, Color.clear),
                MineralSpec("PyriteCubes",
                    new Color[] { new Color(0.40f, 0.38f, 0.35f), new Color(0.85f, 0.70f, 0.30f) },
                    new float[] { 0f, 0.35f }, new float[] { 0.5f, 0.7f },
                    -1, Color.clear),
            };

            // One matrix list per type; heavy types (Amethyst
            // index 1, GoldOre index 6) only on every 4th spot.
            List<Matrix4x4>[] perType = new List<Matrix4x4>[specs.Length];
            for (int i = 0; i < perType.Length; i++)
            {
                perType[i] = new List<Matrix4x4>();
            }
            System.Random rng = new System.Random(1337);
            int spot = 0;
            // Build #475: wall minerals throughout the
            // full-map tunnels; 300 m spacing (was 150)
            // bounds the combined mineral meshes.
            foreach (float c in LinesX)
            {
                for (float s = MinZ + 100f; s <= MaxZ - 100f; s += 300f)
                {
                    AddMineralSpot(perType, rng, ref spot, true, c, s);
                }
            }
            foreach (float c in LinesZ)
            {
                for (float s = MinX + 100f; s <= MaxX - 100f; s += 300f)
                {
                    AddMineralSpot(perType, rng, ref spot, false, c, s);
                }
            }
            for (int i = 0; i < specs.Length; i++)
            {
                if (perType[i].Count > 0)
                {
                    PlaceCombined("MineMineral" + specs[i].Name, specs[i], perType[i]);
                }
            }
        }

        // --- Build #475: ramps + elevators + labels ---
        private readonly float[] elevatorY =
            new float[] { -500f, -500f, -500f, -500f };
        private readonly float[] elevatorTarget =
            new float[] { -500f, -500f, -500f, -500f };
        private readonly float[] elevatorWait =
            new float[4];
        private readonly int[] elevatorDir =
            new int[] { 1, 1, 1, 1 };
        private readonly GameObject[] elevatorPlatforms =
            new GameObject[4];

        private void BuildLabel(Vector3 pos, string text,
            Color color)
        {
            GameObject go = new GameObject("MineLabel");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localRotation =
                Quaternion.Euler(0f, 180f, 0f);
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = Resources.GetBuiltinResource<Font>(
                "Arial.ttf");
            tm.fontSize = 64;
            tm.characterSize = 0.7f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
        }

        private void BuildRampsAndElevators()
        {
            Material rampMat = MakeRockMaterial("Rock031",
                new Color(0.35f, 0.32f, 0.28f));
            Material steel = WorldMaterials.Get(
                new Color(0.45f, 0.48f, 0.52f), 0.6f, 0.5f);
            Material glow = WorldMaterials.GetEmissive(
                new Color(1f, 0.75f, 0.3f), false);
            // Angled ramp floors + side walls.
            List<Vector3> v = new List<Vector3>();
            List<int> tr = new List<int>();
            List<Vector2> uv = new List<Vector2>();
            for (int i = 0; i < Ramps.GetLength(0); i++)
            {
                float rz = Ramps[i, 0], x0 = Ramps[i, 1];
                float x1 = Ramps[i, 2];
                int upper = (int)Ramps[i, 3];
                float y0 = LevelFloors[upper];
                float y1 = LevelFloors[upper + 1];
                AddQuad(v, tr, uv,
                    new Vector3(x0, y0, rz - TunnelHalfWidth),
                    new Vector3(x0, y0, rz + TunnelHalfWidth),
                    new Vector3(x1, y1, rz - TunnelHalfWidth),
                    new Vector3(x1, y1, rz + TunnelHalfWidth),
                    10f);
                foreach (float side in new float[]
                    { -TunnelHalfWidth, TunnelHalfWidth })
                {
                    AddWallQuad(v, tr, uv,
                        new Vector3(x0, y0, rz + side),
                        new Vector3(x0, y0 + LevelHeight,
                            rz + side),
                        new Vector3(x1, y1, rz + side),
                        new Vector3(x1, y1 + LevelHeight,
                            rz + side), 8f);
                }
                BuildLabel(new Vector3(x0, y0 + 9f, rz),
                    "RAMP TO LEVEL " + (upper + 2),
                    new Color(1f, 0.8f, 0.4f));
                BuildLabel(new Vector3(x1, y1 + 9f, rz),
                    "RAMP TO LEVEL " + (upper + 1),
                    new Color(1f, 0.8f, 0.4f));
            }
            BuildMeshObject("MineRamps", transform, v, tr, uv,
                rampMat);
            // Elevator shafts: frame + platform + labels.
            for (int i = 0; i < Elevators.Length; i++)
            {
                float ex = Elevators[i].x, ez = Elevators[i].y;
                for (int level = 0;
                    level < LevelFloors.Length; level++)
                {
                    float fy = LevelFloors[level];
                    foreach (Vector2 corner in new Vector2[]
                    {
                        new Vector2(-6f, -6f),
                        new Vector2(6f, -6f),
                        new Vector2(-6f, 6f),
                        new Vector2(6f, 6f),
                    })
                    {
                        GameObject post =
                            GameObject.CreatePrimitive(
                                PrimitiveType.Cube);
                        Object.Destroy(post.GetComponent<
                            Collider>());
                        post.transform.SetParent(transform,
                            false);
                        post.transform.position = new Vector3(
                            ex + corner.x, fy + 6f,
                            ez + corner.y);
                        post.transform.localScale =
                            new Vector3(0.6f, 12f, 0.6f);
                        post.GetComponent<MeshRenderer>()
                            .sharedMaterial = steel;
                    }
                    BuildLabel(new Vector3(ex, fy + 10f, ez),
                        "ELEVATOR — LEVEL " + (level + 1)
                        + "\ndrive on, wait, ride",
                        new Color(0.5f, 0.9f, 1f));
                }
                GameObject plat = GameObject.CreatePrimitive(
                    PrimitiveType.Cube);
                Object.Destroy(plat.GetComponent<Collider>());
                plat.name = "MineElevatorPlatform";
                plat.transform.SetParent(transform, false);
                plat.transform.position = new Vector3(ex,
                    elevatorY[i] - 0.3f, ez);
                plat.transform.localScale =
                    new Vector3(12f, 0.6f, 12f);
                plat.GetComponent<MeshRenderer>()
                    .sharedMaterial = glow;
                elevatorPlatforms[i] = plat;
            }
        }

        private void TickElevators(VehicleController player,
            float dt)
        {
            Vector3 pp = player.transform.position;
            for (int i = 0; i < Elevators.Length; i++)
            {
                bool onPlat = Mathf.Abs(pp.x - Elevators[i].x)
                        <= 6f
                    && Mathf.Abs(pp.z - Elevators[i].y) <= 6f
                    && Mathf.Abs(pp.y - elevatorY[i]) < 4f;
                if (elevatorY[i] != elevatorTarget[i])
                {
                    float step = 6f * dt;
                    float old = elevatorY[i];
                    elevatorY[i] = Mathf.MoveTowards(
                        elevatorY[i], elevatorTarget[i], step);
                    if (onPlat)
                    {
                        Vector3 np = pp;
                        np.y += elevatorY[i] - old;
                        player.transform.position = np;
                        playerYHint = np.y;
                    }
                    if (elevatorY[i] == elevatorTarget[i]
                        && onPlat && HUD.IsCreated
                        && HUD.Instance != null)
                    {
                        HUD.Instance.ShowMessage(
                            "Mine elevator — Level "
                            + (CurrentLevel + 1), 3f);
                    }
                }
                else if (onPlat)
                {
                    elevatorWait[i] += dt;
                    if (elevatorWait[i] >= 2f)
                    {
                        elevatorWait[i] = 0f;
                        int cur = 0;
                        for (int l = 0;
                            l < LevelFloors.Length; l++)
                        {
                            if (Mathf.Abs(elevatorY[i]
                                - LevelFloors[l]) < 1f)
                                cur = l;
                        }
                        int next = cur + elevatorDir[i];
                        if (next < 0
                            || next >= LevelFloors.Length)
                        {
                            elevatorDir[i] = -elevatorDir[i];
                            next = cur + elevatorDir[i];
                        }
                        elevatorTarget[i] =
                            LevelFloors[next];
                        if (HUD.IsCreated
                            && HUD.Instance != null)
                        {
                            HUD.Instance.ShowMessage(
                                "Mine elevator to Level "
                                + (next + 1) + "…", 3f);
                        }
                    }
                }
                else
                {
                    elevatorWait[i] = 0f;
                }
                if (elevatorPlatforms[i] != null)
                {
                    elevatorPlatforms[i].transform.position =
                        new Vector3(Elevators[i].x,
                            elevatorY[i] - 0.3f,
                            Elevators[i].y);
                }
            }
        }

        private void AddMineralSpot(List<Matrix4x4>[] perType, System.Random rng,
            ref int spot, bool northSouth, float c, float s)
        {
            // Wall position for this spot.
            float side = (spot % 2 == 0) ? -1f : 1f;
            Vector3 pos = northSouth
                ? new Vector3(c + side * (TunnelHalfWidth - 0.25f), 0f, s)
                : new Vector3(s, 0f, c + side * (TunnelHalfWidth - 0.25f));
            // Skip: no wall at a crossing (the mineral would float
            // in the junction opening) and nothing inside a
            // station / return-portal clear zone.
            foreach (float cross in (northSouth ? LinesZ : LinesX))
            {
                if (Mathf.Abs(s - cross) < 12f)
                {
                    spot++;
                    return;
                }
            }
            foreach (Vector2 clear in KeepClearXZ)
            {
                float dx = pos.x - clear.x;
                float dz = pos.z - clear.y;
                if (dx * dx + dz * dz < KeepClearRadius * KeepClearRadius)
                {
                    spot++;
                    return;
                }
            }
            // Type cycles through all 8; the two heavy types only
            // on every 4th spot (otherwise quartz substitutes).
            int type = spot % perType.Length;
            if ((type == 1 || type == 6) && spot % 4 != 0)
            {
                type = 0;
            }
            spot++;
            float yaw = northSouth
                ? (side > 0f ? -90f : 90f)
                : (side > 0f ? 180f : 0f);
            yaw += (float)(rng.NextDouble() * 40.0 - 20.0);
            float tiltX = (float)(rng.NextDouble() * 24.0 - 12.0);
            float tiltZ = (float)(rng.NextDouble() * 24.0 - 12.0);
            float height = 1.0f + (spot % 3) * 0.6f;
            pos.y = FloorY + curY + height;
            perType[type].Add(Matrix4x4.TRS(pos,
                Quaternion.Euler(tiltX, yaw, tiltZ), Vector3.one * 3f));
        }
    }
}
