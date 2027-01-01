// Groundfire — runtime terrain (DESIGN.md §1, §13).
// One terrain per world (build 17: Terran + the Vossk copy at
// +20,000 m X), each 6600x4300 m covering six 2000x2000 m regions in a
// 3x2 grid (Desert + Forest + Savanna + Jungle + Winter +
// Mountains, see WorldData.RegionAt) plus a 300 m shelf margin on
// every side, 1025x1025 heightmap, 2-layer splatmap (1024x1024),
// deterministic height function, seed 1337. No terrain holes, no tessellation.
// Static SampleHeight(x, z) is a pure function: usable by the vehicle
// controller / AI / builders before the Terrain component exists.
//
// Height model: rolling hills (layered sines + 2-octave value noise,
// amplitude ~25 m), flattened near towns (radius 130 m, lerp to the town
// base height) and along roads (within 12 m, lerp to the raw height at the
// nearest road point, so roads follow the land smoothly).
// 2026-11-29 (Jesse): the south of the world is ocean — the seabed is
// carved in OceanCarve (beach ramp, shelf, and a trench down to
// -1000 m for the deep-water station), with a shore berm so the
// shoreline sits above the waterline everywhere. 2026-11-30 (Jesse):
// the trench deepens to -30000 m and the ocean grows to the ground's
// 2000x2000 area; then (Jesse: new regions) the ocean extends to all
// four sides of a six-region landmass. World heights live in
// [-30000, +270]; TerrainData stores them normalised against
// TerrainHeight 30300 with a -30030 offset (terrain origin y =
// -30030). Land heights are unchanged by the range change (the
// normalisation is exact: (h+30030)/30300 * 30300 - 30030 = h); the
// 16-bit heightmap now resolves ~46 cm per step at this range —
// invisible at driving scale, and the trench floor is the only
// place the extra range is spent.
using UnityEngine;

namespace Groundfire
{
    public class TerrainGenerator : MonoBehaviour
    {
        public static TerrainGenerator Instance { get; private set; }

        // 2026-11-30 (Jesse: new ground regions): one terrain, six
        // 2000x2000 m regions in a 3x2 grid (see WorldData.RegionAt)
        // plus a 300 m shelf margin on every side, so the beach
        // ramp sits inside the terrain on all four shores exactly
        // as the south shelf did before. Terrain rect: x -3300..3300
        // (6600 m), z -1000..3300 (4300 m); origin (-3300, -30030,
        // -1000). Heightmap 1025 (6.4 x 4.2 m/sample — finer than
        // the old 7.8 m); splat 1024. TerrainHeight 30100 -> 30300
        // so mountain peaks (up to ~+200 m) fit: max representable
        // height is TerrainHeight - HeightOffset = 270 m; the
        // normalisation stays exact, heightmap step 0.462 m.
        public const int HeightmapResolution = 1025;
        public const float TerrainWidth = 6600f;
        public const float TerrainDepth = 4300f;
        public const float TerrainHeight = 30300f;
        public const float HeightOffset = 30030f;
        public const int SplatResolution = 1024;

        private Terrain terrain;

        public Terrain TerrainComponent
        {
            get { return terrain; }
        }

        private void Awake()
        {
            Instance = this;
            terrain = GenerateForWorld(WorldId.Terran, transform, "");
            // v5: futuristic-planet sky/fog/light (camera background,
            // fog colour, ambient, sun colour). See WorldTheme.
            WorldTheme.Apply();
            // 2026-11-29: ocean + stations + creatures, after the
            // terrain exists (OceanBuilder samples SampleHeight for
            // its piers/legs/beacons; both builders are idempotent).
            OceanBuilder.Ensure();
            CreatureSpawner.Ensure();
        }

        // Pure height function — safe to call before Terrain exists.
        // 2026-12-02 (galaxy map, build 17 — Vossk copy):
        // position-routed. The Vossk terrain is an exact copy of
        // the Terran terrain +20,000 m on X, so the height at a
        // Vossk world coordinate equals the height at the Terran
        // local coordinate (x - WorldOffsetX). Every helper below
        // works in LOCAL coordinates (Terran town / road / region
        // constants); only this entry point knows about worlds.
        // CALLERS MUST PASS WORLD COORDS and must NOT pre-subtract
        // the offset — a Vossk town at x≈20000 sampled at its
        // world x gives the town's flat height; pre-subtracting
        // would double-offset it. (The terrain build passes world
        // coords too, so its heights route the same way.)
        public static float SampleHeight(float x, float z)
        {
            // 2026-12-04 (build #103 — CD2 Level One): the stunt rect is
            // the REAL LVL1 terrain (baked 257x257 heightmap, 1.1..200 m),
            // not flat desert. FIRST, before the Vossk routing below:
            // WorldForX routes x >= 10000 to Vossk, so the stunt rect
            // would otherwise sample Terran hills minus 20,000.
            // Bilinear over the baked grid, so this matches the Unity
            // Terrain object's own sampling of the same data exactly.
            if (StuntArea.Contains(x, z))
            {
                return StuntTerrainData.Sample(x, z);
            }
            // 2026-12-05 (build #146 — Void homeworld): the Void
            // copy routes the same way — subtract the world's X
            // offset (0 / 20,000 / 40,000) so a Void world
            // coordinate samples the Terran local height (same
            // hills, same town flattening). Before this fix the
            // Vossk-only branch above left a Void x unshifted, so
            // Void sampled the raw function at x ≈ 40000 — NOT the
            // Terran mirror (different hills, towns unflattened).
            // Terran/Vossk are unchanged (their offsets are the
            // same values this branch already subtracted). The
            // stunt check above still runs first: the stunt rect
            // (x 60000) routes Void by position and must keep
            // reading the baked grid.
            // 2026-12-05 (build #165 — Void terrain from the
            // reference image): capture the world BEFORE the
            // offset is subtracted — the Void split in LandHeight
            // needs to know which world this sample belongs to.
            // The subtraction line below is unchanged (build146
            // V1 pins it verbatim).
            WorldId world = WorldData.WorldForX(x);
            x -= WorldData.WorldOffsetFor(WorldData.WorldForX(x));
            float h = LandHeight(x, z, world);
            h = OceanCarve(x, z, h, world);
            return h;
        }

        // 2026-12-07 (build #213, Jesse — CD2 meshes off Mars):
        // the Mars land height inside the CD2 rect — the normal Mars
        // pipeline (local coords, ruggedness, craters, town/road
        // flattening) with NO LVL1 grid. SampleHeight reads the baked
        // LVL1 grid inside the rect for every world, which is the CD2
        // ground; Mars land needs its own heights. Used by the Mars
        // rect patch build below and by GroundHeight.At when the
        // player is on Mars (not in the stunt area).
        public static float SampleMarsHeight(float worldX, float worldZ)
        {
            float x = worldX - WorldData.WorldOffsetFor(WorldId.Mars);
            float h = LandHeight(x, worldZ, WorldId.Mars);
            h = OceanCarve(x, worldZ, h, WorldId.Mars);
            return h;
        }

        // Land height: everything except the ocean carve (raw hills,
        // town/road flattening, shore berm). OceanCarve calls this
        // for the shore height at (x, ShoreZ), so the beach ramp
        // starts from the bermed shore — NOT from the local height,
        // which can sit 16 m below the waterline and would drag the
        // beach (and the waterline) north of the shore with it.
        // 2026-12-05 (build #170 — Jesse: reset the land/sea
        // proportions to Default, land coloured like the image
        // only): the #165 height split is GONE — Void heights are
        // the default Terran-mirror pipeline again (RawHeight +
        // town/road flattening + shore berm + BiomeHeight), so the
        // land/sea proportions are back to Default: 70.2% of the
        // land rect above the WaterY (-1 m) plane, 29.8% below it
        // (measured — #165 had pushed it to 90.9% land by raising
        // the low ground toward +2/+6 m). There is NO single land/sea
        // proportion parameter in the code: the proportion is set by
        // the height field against WaterY (-1 m, OceanBuilder.cs)
        // and the fixed land rect, so restoring the pre-#165 height
        // behaviour IS the reset. The image lives on only in the
        // GROUND COLOURS: the Void splat branch below still paints
        // lava-vein ground west of the split and circuit city ground
        // east of it, and the #161 _Void ground textures are still
        // the layer sources. VoidSplitMinX/MaxX now drive only that
        // splat split. (world is retained in the signature —
        // SampleHeight/OceanCarve pass it for the shore-height call;
        // heights no longer branch on it since #170.)
        public const float VoidSplitMinX = -528f;
        public const float VoidSplitMaxX = 528f;

        private static float LandHeight(float x, float z, WorldId world)
        {
            float h = RawHeight(x, z);
            // 2026-12-06 (build #186 — Martian Prime): Mars is
            // more rugged than Terran everywhere — ridged ranges
            // on top of the Terran hills, applied BEFORE the town
            // / road flattening so the town pads and roads stay
            // flat. No shore berm and no Terran biomes on Mars
            // (no ocean, no snow/jungle/forest — the whole planet
            // is rust desert, coloured by the _Mars textures).
            if (world == WorldId.Mars)
            {
                h = MarsRuggedness(x, z, h);
                h = MarsCraters(x, z, h);
            }
            // 2026-12-13 (build 372 — Sol terrains like real life,
            // Jesse; Earth/Terran and Mars excluded): each Sol
            // planet gets its own height character BEFORE the
            // town/road flattening, exactly like Mars above, so
            // town pads and roads stay flat and only the country
            // between them changes. See SolHeight.
            if (IsSolPlanet(world))
            {
                h = SolHeight(x, z, h, world);
            }
            // 2026-12-15 (build #390 / v382 — Dune system): the
            // Dune planets' desert height character, before the
            // town/road flattening exactly like Mars/Sol above.
            if (world == WorldId.Arrakis)
            {
                // 2026-12-15 (build #392 / v384 — Jesse): Arrakis
                // is real desert across the WHOLE map — no
                // oceans, sand dunes at all heights. Its height
                // character replaces the generic Dune field.
                h = ArrakisHeight(x, z);
            }
            else if (WorldData.IsGenericPlanetWorld(world))
            {
                h = DuneHeight(x, z, h, world);
            }
            // Build #393: Arrakis towns flatten over a wide
            // basin (flat to 70 m, blending out to 430 m) —
            // the standard 130 m blend against 500 m dunes
            // would wall every town in a cliff. Buildings ring
            // the towns at 240-400 m, inside the basin blend.
            h = world == WorldId.Arrakis
                ? FlattenNearTowns(x, z, h, 70f, 430f)
                : FlattenNearTowns(x, z, h);
            h = FlattenNearRoads(x, z, h, world);
            if (world != WorldId.Mars && world != WorldId.Arrakis)
            {
                h = ShoreBerm(x, z, h);
                // Build 372: no Terran biomes on the Sol planets
                // (no jungle/winter/mountains height character —
                // SolHeight above is the whole character). The
                // shore berm stays: the Sol worlds keep their
                // oceans, unlike Mars.
                // Build #390: no Terran biomes on the Dune
                // planets either (no forest/jungle/snow height
                // character — DuneHeight is the whole character).
                if (!IsSolPlanet(world) && !WorldData.IsGenericPlanetWorld(world))
                {
                    h = BiomeHeight(x, z, h);
                }
            }
            return h;
        }

        // 2026-12-06 (build #186 — Martian Prime): ridged noise
        // at three scales — broad ranges (260 m) plus sharper
        // secondary ridges (90 m) and fine rock (35 m) — on top
        // of the Terran hills, so Mars reads rocky, sandy and
        // mountainous everywhere. Worst case +18 +12 +4 = +34 m
        // over the Terran height; the valleys keep the Terran
        // floor, so the ground still sits above the (absent) sea
        // everywhere the towns and roads are.
        private static float MarsRuggedness(float x, float z, float h)
        {
            float r1 = RidgedNoise(x, z, 260f);
            float r2 = RidgedNoise(x, z, 90f);
            float r3 = RidgedNoise(x, z, 35f);
            return h + 18f * r1 * r1 + 12f * r2 + 4f * r3;
        }

        // 2026-12-06 (build #186 — Martian Prime, Jesse: "put some
        // GIANT craters on the Martian planet too"): 13 giant impact
        // craters, 500-700 m across, 40-56 m deep with a raised rim
        // (12-18 m), scattered across the land — a real Martian
        // planet has them everywhere. Fixed table (local coords, so
        // every world offset reuses the same craters): each entry is
        // centre x, centre z, radius. Placement was verified by
        // build186/check_craters.py: every crater's outer extent
        // (1.35 R, where the profile returns to zero) is >= 150 m
        // from every town centre (town flatten radius 130 + margin),
        // >= 40 m from every road segment, and clear of the CD2
        // stunt rect (SampleHeight reads the baked LVL1 grid there,
        // so a crater overlapping it would be cut off); bowls sit
        // inside the terrain mesh rect and no two craters overlap.
        // The profile is a smooth bowl (full depth at the centre,
        // zero at the rim) plus a raised rim ring peaking at R and
        // feathering to zero at 1.35 R — so the bowl reads as a
        // depression and the rim as a ring from the air and the
        // ground. Applied AFTER MarsRuggedness (the craters cut
        // through the ridges) and BEFORE FlattenNearTowns /
        // FlattenNearRoads, so a rim tail can never lift a town pad
        // or a road — the flattening wins where they meet. Depth
        // 0.16 R and rim 0.05 R keep the bowl walls at ~13 deg and
        // the rim outer slope at ~8 deg, drivable in and out.
        // Runs only for Mars (LandHeight gates it); Terran/Vossk/
        // Void never see this table.
        private static readonly float[] MarsCraterTable = new float[]
        {
            -2600f, -500f, 300f,
            2600f, -400f, 320f,
            -2600f, 1400f, 350f,
            2600f, 1400f, 350f,
            -1500f, 2600f, 300f,
            1500f, 2600f, 300f,
            -2600f, 2600f, 280f,
            2600f, 2600f, 280f,
            -1200f, -500f, 250f,
            1200f, -500f, 250f,
            0f, 2700f, 280f,
            -1000f, 1300f, 260f,
            -2600f, 600f, 300f,
        };

        private static float MarsCraters(float x, float z, float h)
        {
            float d = 0f;
            for (int i = 0; i < MarsCraterTable.Length; i += 3)
            {
                float cx = MarsCraterTable[i];
                float cz = MarsCraterTable[i + 1];
                float r = MarsCraterTable[i + 2];
                float dx = x - cx;
                float dz = z - cz;
                float range = 1.35f * r;
                if (dx * dx + dz * dz > range * range)
                {
                    continue;
                }
                float u = Mathf.Sqrt(dx * dx + dz * dz) / r;
                float depth = 0.16f * r;
                float rim = 0.05f * r;
                if (u < 1f)
                {
                    d -= depth * (1f - SmoothStep(0f, 1f, u));
                }
                d += rim * SmoothStep(0.7f, 1f, u) * (1f - SmoothStep(1f, 1.35f, u));
            }
            return h + d;
        }

        // 2026-12-13 (build 372 — Sol terrains like real life,
        // Jesse: "Sol planet terrains like real life, except
        // Earth and Mars"): the seven Sol planets' height
        // character. Amplitudes are deliberately modest
        // (worst case about +/-20 m over the scaled Terran
        // hills, crater bowls excepted) so the ocean carve,
        // shore berm, town pads and road flattening — all of
        // which run after this in LandHeight — behave exactly
        // as they do on Terran. Static-initializer audit: the
        // two crater tables below are plain float[] literals
        // (no reference to any other static field), declared
        // before SolHeight uses them at runtime; nothing here
        // runs at type-initialization time.
        internal static bool IsSolPlanet(WorldId world)
        {
            return world == WorldId.Mercury || world == WorldId.Venus
                || world == WorldId.Jupiter || world == WorldId.Saturn
                || world == WorldId.Uranus || world == WorldId.Neptune
                || world == WorldId.Pluto;
        }

        // Mercury: the Mars crater centres (proven >= 150 m
        // from every town centre and >= 40 m from every road
        // segment, build #186) at 0.75x radius — Mercury is
        // the most cratered body in the system, so the bowls
        // are deep (0.13 R) with bright raised rims (0.04 R,
        // painted pale in the splat below). Pluto: a subdued
        // subset at 0.6x radius, shallow (0.08 R) — nitrogen
        // ice relaxes craters away. Centre x, centre z, radius.
        private static readonly float[] MercuryCraterTable = new float[]
        {
            -2600f, -500f, 225f,
            2600f, -400f, 240f,
            -2600f, 1400f, 262f,
            2600f, 1400f, 262f,
            -1500f, 2600f, 225f,
            1500f, 2600f, 225f,
            -2600f, 2600f, 210f,
            2600f, 2600f, 210f,
            -1200f, -500f, 188f,
            1200f, -500f, 188f,
            0f, 2700f, 210f,
            -1000f, 1300f, 195f,
            -2600f, 600f, 225f,
        };

        private static readonly float[] PlutoCraterTable = new float[]
        {
            -2600f, -500f, 180f,
            2600f, 1400f, 210f,
            -1500f, 2600f, 180f,
            2600f, 2600f, 168f,
            -1200f, -500f, 150f,
            0f, 2700f, 168f,
        };

        // The MarsCraters profile (smooth bowl + raised rim
        // feathering to zero at 1.35 R) at a per-planet
        // depth/rim scale. A separate copy so the Mars path
        // above stays byte-identical.
        private static float SolCraters(float x, float z, float h,
            float[] table, float depthScale, float rimScale)
        {
            float d = 0f;
            for (int i = 0; i < table.Length; i += 3)
            {
                float cx = table[i];
                float cz = table[i + 1];
                float r = table[i + 2];
                float dx = x - cx;
                float dz = z - cz;
                float range = 1.35f * r;
                if (dx * dx + dz * dz > range * range)
                {
                    continue;
                }
                float u = Mathf.Sqrt(dx * dx + dz * dz) / r;
                if (u < 1f)
                {
                    d -= depthScale * r * (1f - SmoothStep(0f, 1f, u));
                }
                d += rimScale * r * SmoothStep(0.7f, 1f, u)
                    * (1f - SmoothStep(1f, 1.35f, u));
            }
            return h + d;
        }

        // Venus shield volcanoes: three broad, low cones
        // (Venus is covered in them) — centre x, centre z,
        // radius; +16 m at the summit, feathering to zero at
        // the radius, clear of the town pads (flattening runs
        // after this anyway).
        private static readonly float[] VenusShieldTable = new float[]
        {
            -1800f, 900f, 650f,
            1700f, 1700f, 700f,
            900f, -350f, 550f,
        };

        private static float SolHeight(float x, float z, float h, WorldId world)
        {
            switch (world)
            {
                case WorldId.Mercury:
                    // Grey cratered regolith: Terran hills damped
                    // (old, battered surface), fine rocky ridges,
                    // then the crater field cut through it all.
                    h = h * 0.6f + 5f * RidgedNoise(x, z, 70f)
                        + 2f * RidgedNoise(x, z, 28f);
                    return SolCraters(x, z, h, MercuryCraterTable, 0.13f, 0.04f);
                case WorldId.Venus:
                {
                    // Smooth volcanic plains under the haze: hills
                    // heavily damped, long low swells, broad shield
                    // volcanoes. No sharp relief anywhere.
                    float v = h * 0.35f
                        + 5f * Mathf.Sin(x * 0.0009f + 0.7f) * Mathf.Cos(z * 0.0008f);
                    for (int i = 0; i < VenusShieldTable.Length; i += 3)
                    {
                        float dx = x - VenusShieldTable[i];
                        float dz = z - VenusShieldTable[i + 1];
                        float r = VenusShieldTable[i + 2];
                        float dist = Mathf.Sqrt(dx * dx + dz * dz);
                        if (dist < r)
                        {
                            v += 16f * (1f - SmoothStep(0f, 1f, dist / r));
                        }
                    }
                    return v;
                }
                case WorldId.Jupiter:
                    // Cloud deck, not ground: east-west bands. The
                    // height is a banded swell in z (warped by
                    // noise so the bands waver like the real
                    // belts/zones) over heavily damped hills.
                    return h * 0.25f
                        + 7f * Mathf.Sin(z * 0.0042f
                            + (ValueNoise(x, z, 500f) - 0.5f) * 2.4f);
                case WorldId.Saturn:
                    // Same banded cloud deck, wider bands and
                    // gentler relief — Saturn's bands are paler
                    // and calmer than Jupiter's.
                    return h * 0.25f
                        + 5f * Mathf.Sin(z * 0.0030f
                            + (ValueNoise(x, z, 600f) - 0.5f) * 1.8f);
                case WorldId.Uranus:
                    // The smoothest planet in the system: pale
                    // featureless ice, hills almost ironed flat.
                    return h * 0.18f + (ValueNoise(x, z, 300f) - 0.5f) * 3f;
                case WorldId.Neptune:
                    // Deep blue with fast zonal winds: streaky
                    // relief stretched east-west (noise sampled
                    // 4x wider in x than z) over damped hills,
                    // plus a faint band swell.
                    return h * 0.3f
                        + (ValueNoise(x * 0.25f, z, 90f) - 0.5f) * 9f
                        + 3f * Mathf.Sin(z * 0.0036f);
                case WorldId.Pluto:
                {
                    // Pale nitrogen-ice plains (smooth, damped),
                    // subdued craters, and water-ice mountains
                    // (ridged noise) masked to the west — the
                    // Norgay/Hillary ranges beside the heart.
                    float p = h * 0.45f + (ValueNoise(x, z, 260f) - 0.5f) * 4f;
                    float west = SmoothStep(-900f, -1700f, x);
                    p += west * (14f * RidgedNoise(x, z, 180f)
                        + 7f * RidgedNoise(x, z, 70f));
                    return SolCraters(x, z, p, PlutoCraterTable, 0.08f, 0.025f);
                }
                default:
                    return h;
            }
        }

        // 2026-12-15 (build #390 / v382 — Dune system): the 24
        // Dune planets' desert height character — one generic
        // dune field for all of them, parameterised by the
        // planet's accent colour (DuneData) and index: saturated
        // accents (Arrakis amber) get taller dunes, grey/pale
        // accents (Giedi Prime, Hagal) flatter ground; the phase
        // walks per planet so no two dune fields align. Damped
        // Terran hills + warped dune bands + fine ridged rock,
        // worst case about +/-14 m over the damped hills, so
        // the ocean carve, shore berm, town pads and road
        // flattening (all after this in LandHeight) behave
        // exactly as on Terran/Sol. Local coords, like SolHeight.
        private static float DuneHeight(float x, float z, float h, WorldId world)
        {
            Color accent = DuneData.AccentFor(world);
            Color.RGBToHSV(accent, out float accentHue, out float accentSat, out float _);
            float amp = 0.65f + 0.7f * accentSat;
            float phase = WorldData.GenericIndex(world) * 1.37f + accentHue * 6.28f;
            float warp = (ValueNoise(x, z, 420f) - 0.5f) * 3.0f;
            float dune = Mathf.Sin((x * 0.55f + z) * 0.004f + phase + warp);
            float d = h * 0.55f
                + 6.5f * amp * dune
                + 3.0f * amp * RidgedNoise(x + phase * 100f, z, 180f)
                + (ValueNoise(x, z, 90f) - 0.5f) * 3f;
            return d;
        }

        // 2026-12-15 (build #392 / v384 — Jesse: "Arrakis
        // terrain across the whole map — no oceans, sand dunes
        // at all heights, real desert"; build #393 — Jesse:
        // "Need more highs and lows with the sand dunes
        // heights, and levels in between. Heights should be
        // at least 500 meters"): the Arrakis height field.
        // Pure function of local coords, valid over the whole
        // playable rect INCLUDING the old ocean ring
        // (OceanCarve skips Arrakis, OceanBuilder builds land
        // bands there instead of water).
        //
        // Two warped erg bands (gradient wavelengths ~6,000 m
        // and ~7,900 m — broad enough that a 500 m crest is a
        // dune face, not a cliff) under a regional amplitude
        // envelope (240-760 m by 2,400 m noise), so some
        // country is low erg, some is mid dunes and some
        // crests pass 500 m; a medium band (~1,650 m), ridged
        // crests and broad noise fill the levels between.
        // Simulated over the terrain rect: min -7 (town pads),
        // median ~73 m, p90 ~267 m, max ~534 m, ~1.2% of the
        // rect above 500 m; over the whole map incl. the old
        // ocean ring max ~625 m, ~7.9% above 500 m. A soft
        // cap above 420 m (asymptote 640 m) keeps crests
        // rounded plateaus under the 1,000 m sky ceiling
        // (ALT is terrain-relative, so the ceiling prompt
        // still fires 1,000 m above the crest).
        //
        // Playability envelope: relief is damped toward the
        // towns (full beyond 1,050 m), the sky station at the
        // origin (full beyond 700 m — its deck is y 200, the
        // ground under it stays ~7 m) and the road graph
        // (full beyond 820 m), so towns sit in low basins,
        // roads run in dune valleys (max road grade ~6 deg
        // simulated) and the 500 m crests stand between and
        // beyond them. Town/road flattening still runs after
        // this in LandHeight (widened for Arrakis below).
        private static float ArrakisHeight(float x, float z)
        {
            float warp = (ValueNoise(x, z, 1500f) - 0.5f) * 3.2f;
            float erg = 0.5f + 0.5f * Mathf.Sin(
                (x * 0.38f + z) * 0.00105f + warp);
            float erg2 = 0.5f + 0.5f * Mathf.Sin(
                (x * 0.72f - z * 0.46f) * 0.0008f + 2.1f
                + (ValueNoise(x + 7000f, z, 1800f) - 0.5f) * 2.6f);
            float region = ValueNoise(x + 3000f, z - 2000f, 2400f);
            float amp = 240f + 520f * SmoothStep(0.2f, 0.85f, region);
            float broad = amp * (0.85f * Mathf.Pow(erg, 1.9f)
                + 0.48f * Mathf.Pow(erg2, 2.2f));
            float med = 0.5f + 0.5f * Mathf.Sin(
                (x * 0.55f - z * 0.35f) * 0.0038f + 1.7f
                + (ValueNoise(x + 5000f, z, 700f) - 0.5f) * 2.4f);
            float h = 4f + broad
                + 46f * med * med
                + 14f * RidgedNoise(x, z, 420f)
                + 10f * ValueNoise(x, z, 650f);

            float townDist = ArrakisTownDistance(x, z);
            float skyDist = Mathf.Sqrt(x * x + z * z);
            float roadDist = ArrakisRoadDistance(x, z);
            float scale = Mathf.Min(
                SmoothStep(220f, 1050f, townDist),
                Mathf.Min(SmoothStep(160f, 700f, skyDist),
                    SmoothStep(80f, 820f, roadDist)));
            h = 4f + (h - 4f) * (0.03f + 0.97f * scale);
            if (h > 420f)
            {
                h = 420f + 220f * (1f - Mathf.Exp(-(h - 420f) / 220f));
            }
            return h;
        }

        // Distance to the nearest Arrakis ground town (the
        // 8-town template positions, local coords).
        private static float ArrakisTownDistance(float x, float z)
        {
            float best = float.MaxValue;
            best = Mathf.Min(best, Dist2(x, z, WorldData.DusthavenPos));
            best = Mathf.Min(best, Dist2(x, z, WorldData.IronFlatsPos));
            best = Mathf.Min(best, Dist2(x, z, WorldData.RustportPos));
            best = Mathf.Min(best, Dist2(x, z, WorldData.TimberfallPos));
            best = Mathf.Min(best, Dist2(x, z, WorldData.GoldfieldPos));
            best = Mathf.Min(best, Dist2(x, z, WorldData.CanopyPos));
            best = Mathf.Min(best, Dist2(x, z, WorldData.FrostholmPos));
            best = Mathf.Min(best, Dist2(x, z, WorldData.StonepeakPos));
            return Mathf.Sqrt(best);
        }

        private static float Dist2(float x, float z, Vector3 p)
        {
            float dx = x - p.x;
            float dz = z - p.z;
            return dx * dx + dz * dz;
        }

        // Distance to the road graph (local coords; the same
        // 13 segments RoadBuilder builds — loop, spur, bridge
        // approach and the seven connectors). Own cheap scan:
        // RoadBuilder.NearestRoadPoint walks every world's
        // graph, far too heavy to call per height sample.
        private static float ArrakisRoadDistance(float x, float z)
        {
            float best = float.MaxValue;
            best = Mathf.Min(best, SegDist(x, z, -600f, -600f, 600f, -500f));
            best = Mathf.Min(best, SegDist(x, z, 600f, -500f, 0f, 600f));
            best = Mathf.Min(best, SegDist(x, z, 0f, 600f, -600f, -600f));
            best = Mathf.Min(best, SegDist(x, z, -600f, -600f, -580f, -580f));
            best = Mathf.Min(best, SegDist(x, z, 0f, -550f, 0f, -680f));
            best = Mathf.Min(best, SegDist(x, z, -300f, 0f, -2000f, 0f));
            best = Mathf.Min(best, SegDist(x, z, 300f, 50f, 2000f, 0f));
            best = Mathf.Min(best, SegDist(x, z, 0f, 600f, 0f, 2000f));
            best = Mathf.Min(best, SegDist(x, z, -2000f, 0f, -2000f, 2000f));
            best = Mathf.Min(best, SegDist(x, z, 2000f, 0f, 2000f, 2000f));
            best = Mathf.Min(best, SegDist(x, z, 2000f, 2000f, 2070f, 2270f));
            best = Mathf.Min(best, SegDist(x, z, 0f, 2000f, -2000f, 2000f));
            best = Mathf.Min(best, SegDist(x, z, 0f, 2000f, 2000f, 2000f));
            return best;
        }

        private static float SegDist(float x, float z,
            float ax, float az, float bx, float bz)
        {
            float dx = bx - ax;
            float dz = bz - az;
            float t = Mathf.Clamp01(
                ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
            float px = x - (ax + dx * t);
            float pz = z - (az + dz * t);
            return Mathf.Sqrt(px * px + pz * pz);
        }

        // 2026-11-30 (Jesse: new ground regions): per-region height
        // character. Desert is identity — the existing hills, towns,
        // roads and shore never move. Mountains add big ridged
        // amplitude (peaks ~+150..+200 m, capped at +220 m — the
        // terrain tops out at +270 m); Winter rolls gentler than the
        // desert on a slightly higher base; Jungle keeps desert
        // amplitude with extra roughness; Forest is desert-like at
        // slightly lower amplitude; Savanna is flatter, with long
        // low swells. The adjustment feathers to zero over ~100 m
        // inside every shared edge (both sides feather to the desert
        // character at the border, so no cliff where regions meet)
        // and over the 20-80 m band inside each shore, so the bermed
        // shoreline never moves. Ocean points return h unchanged
        // (RegionAt defaults to Desert there, and the carve
        // overwrites them anyway); town/road flattening already ran
        // above, and all towns/roads are in the desert cell.
        private static float BiomeHeight(float x, float z, float h)
        {
            RegionId region = WorldData.RegionAt(x, z);
            if (region == RegionId.Desert)
            {
                return h;
            }
            if (x < WorldData.LandMinX || x > WorldData.LandMaxX ||
                z < WorldData.LandMinZ || z > WorldData.LandMaxZ)
            {
                return h;
            }
            float adjusted;
            switch (region)
            {
                case RegionId.Mountains:
                {
                    // Ridged noise at two scales: broad ranges plus
                    // sharper secondary ridges. Base +25 m so the
                    // valleys sit above the desert floor; worst case
                    // 25 + 120 + 55 + 0.3 * 30 = ~209 m.
                    float r1 = RidgedNoise(x, z, 260f);
                    float r2 = RidgedNoise(x, z, 90f);
                    adjusted = 25f + 120f * r1 * r1 + 55f * r2 + 0.3f * h;
                    break;
                }
                case RegionId.Winter:
                    // Gentler than the desert (amplitude x0.55),
                    // base ~8 m higher.
                    adjusted = h * 0.55f + 8f;
                    break;
                case RegionId.Jungle:
                    // Desert amplitude plus short-scale roughness.
                    adjusted = h * 1.05f + (ValueNoise(x, z, 30f) - 0.5f) * 6f;
                    break;
                case RegionId.Forest:
                    // Desert-like, slightly lower amplitude.
                    adjusted = h * 0.85f;
                    break;
                default: // Savanna
                    // Flatter than the desert, long low swells.
                    adjusted = h * 0.4f
                        + 4f * Mathf.Sin(x * 0.0011f + 1.3f) * Mathf.Cos(z * 0.0009f + 0.4f);
                    break;
            }
            RegionRect(region, out float xMin, out float xMax, out float zMin, out float zMax);
            float w = SmoothStep(0f, 100f, EdgeDistanceInside(x, z, xMin, xMax, zMin, zMax));
            w *= SmoothStep(20f, 80f, ShoreDistance(x, z));
            float result = h + (adjusted - h) * w;
            if (region == RegionId.Mountains && result > 220f)
            {
                result = 220f;
            }
            return result;
        }

        // Ridged value noise: 0 at cell noise 0/1, 1 at noise 0.5 —
        // sharp crests, broad valleys (mountain ranges).
        private static float RidgedNoise(float x, float z, float cellSize)
        {
            float n = ValueNoise(x, z, cellSize);
            return 1f - Mathf.Abs(2f * n - 1f);
        }

        // Region cell rect (xMin, xMax, zMin, zMax) — same rects as
        // WorldData.RegionAt; Desert is the centre cell.
        private static void RegionRect(RegionId region, out float xMin, out float xMax,
            out float zMin, out float zMax)
        {
            switch (region)
            {
                case RegionId.Forest:
                    xMin = -3000f; xMax = -1000f; zMin = -1000f; zMax = 1000f;
                    return;
                case RegionId.Savanna:
                    xMin = 1000f; xMax = 3000f; zMin = -1000f; zMax = 1000f;
                    return;
                case RegionId.Jungle:
                    xMin = -1000f; xMax = 1000f; zMin = 1000f; zMax = 3000f;
                    return;
                case RegionId.Winter:
                    xMin = -3000f; xMax = -1000f; zMin = 1000f; zMax = 3000f;
                    return;
                case RegionId.Mountains:
                    xMin = 1000f; xMax = 3000f; zMin = 1000f; zMax = 3000f;
                    return;
                default: // Desert
                    xMin = -1000f; xMax = 1000f; zMin = -1000f; zMax = 1000f;
                    return;
            }
        }

        // Distance from a point to a rect (0 inside it).
        private static float DistanceToRect(float x, float z, float xMin, float xMax,
            float zMin, float zMax)
        {
            float dx = Mathf.Max(xMin - x, 0f, x - xMax);
            float dz = Mathf.Max(zMin - z, 0f, z - zMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Distance from a point inside a rect to its nearest edge.
        private static float EdgeDistanceInside(float x, float z, float xMin, float xMax,
            float zMin, float zMax)
        {
            return Mathf.Min(Mathf.Min(x - xMin, xMax - x), Mathf.Min(z - zMin, zMax - z));
        }

        // Distance inside the land rect to the nearest shore (0 on
        // the shoreline, negative outside the land rect).
        private static float ShoreDistance(float x, float z)
        {
            float dx = Mathf.Min(x - WorldData.LandMinX, WorldData.LandMaxX - x);
            float dz = Mathf.Min(z - WorldData.LandMinZ, WorldData.LandMaxZ - z);
            return Mathf.Min(dx, dz);
        }

        // 2026-11-29: shore berm — in the 20 m band inside each
        // shoreline the land is raised to at least +1.5 m, blended
        // in over the band so there is no cliff at its inner edge.
        // (2026-11-30: extended from the south shore only to all
        // four shores — the land rect is WorldData LandMin/MaxX/Z.
        // At corners the strongest shore wins. Without it the raw
        // hills dip below the waterline along the shore, which
        // would put the waterline inland of the shore and show the
        // water plane's edge — the south shore proved this at
        // ~40% of its length before the berm.)
        private static float ShoreBerm(float x, float z, float h)
        {
            float t = 0f;
            // South shore (z -700): band z -700..-680.
            if (z >= -700f && z <= -680f)
            {
                t = Mathf.Max(t, SmoothStep(-680f, -700f, z));
            }
            // North shore (z 3000): band z 2980..3000.
            if (z >= 2980f && z <= 3000f)
            {
                t = Mathf.Max(t, SmoothStep(2980f, 3000f, z));
            }
            // West shore (x -3000): band x -3000..-2980.
            if (x >= -3000f && x <= -2980f)
            {
                t = Mathf.Max(t, SmoothStep(-2980f, -3000f, x));
            }
            // East shore (x 3000): band x 2980..3000.
            if (x >= 2980f && x <= 3000f)
            {
                t = Mathf.Max(t, SmoothStep(2980f, 3000f, x));
            }
            if (t <= 0f)
            {
                return h;
            }
            return Mathf.Lerp(h, Mathf.Max(h, 1.5f), t);
        }

        // 2026-11-30 (Jesse: ocean on ALL sides): the carve is now
        // driven by distance outside the land rect (WorldData
        // LandMin/MaxX/Z), not by z alone. 2026-12-01 (Jesse):
        // the beach is only 25% as wide as it was — beach ramp
        // 0 -> -8 m over the first 30 m out from any shore, gentle
        // shelf -8 -> -25 m out to 75 m, then a steep drop-off
        // down to the -30000 m deep floor over d 75..150 m, flat
        // -30000 m past that on every side, so the player can
        // reach deep water from any shore instead of only through
        // the south trench. The SOUTH side keeps the trench down
        // the centreline x -150 to the -30000 m floor under the
        // deep-water station (unchanged, still closing just south
        // of the pad, z -970..-1010) — it is now a deeper channel
        // in an already-deep ocean rather than the only way down.
        // A bowl under each off-trench underwater station
        // (DeepStationNorth/East/West) — a 60 m-radius depression
        // down to 50 m below its pad, so the pad floats in open
        // water instead of sitting on the shelf; a bowl only
        // ever deepens (see ApplyStationBowl), so where the
        // drop-off floor is already deeper than the bowl target
        // the bowl is a no-op. The two trench-shaft stations
        // (DeepStationSouth/Abyss) need no bowl: the trench floor
        // is already -30000 m below them. The terrain mesh only
        // covers 300 m past each shore, so the carve past that
        // is realised by OceanBuilder's seabed extension meshes,
        // which sample this same function.
        private static float OceanCarve(float x, float z, float h, WorldId world)
        {
            // 2026-12-06 (build #186 — Martian Prime): no ocean
            // on Mars — no carve, no beach, no trench, no station
            // bowls. The land runs to the terrain edge as rugged
            // rust desert.
            if (world == WorldId.Mars || world == WorldId.Arrakis)
            {
                // Arrakis (build #392 / v384, Jesse): no ocean —
                // no carve, no beach, no trench, no station
                // bowls; the dune field runs to the map edge.
                return h;
            }
            // 2026-12-07 (build #251 — Jesse: space dock above the
            // land that is already there): the build #249 dock-ground
            // plateau is reverted in full — the OceanCarve skip +
            // lift that kept the old space-box footprint (local x
            // 7000..9000, z -1000..1000) as land is gone. The dock
            // now sits above the existing land, so the old dock
            // ground carves to the -30000 m seabed again, as before
            // build #249, and the ocean area returns to 5.0007x.
            // Distance outside the land rect, per axis (0 inside).
            float dx = Mathf.Max(WorldData.LandMinX - x, 0f, x - WorldData.LandMaxX);
            float dz = Mathf.Max(WorldData.LandMinZ - z, 0f, z - WorldData.LandMaxZ);
            float d = Mathf.Max(dx, dz);
            if (d <= 0f)
            {
                return h;
            }
            // Beach ramp: from the BERMED shore height at the
            // nearest shore point down to -8 m over the first 30 m.
            // (Starts from the shore height, not the local height —
            // see LandHeight: the bermed shore keeps the waterline
            // on the beach on every side.)
            float sx = Mathf.Clamp(x, WorldData.LandMinX, WorldData.LandMaxX);
            float sz = Mathf.Clamp(z, WorldData.LandMinZ, WorldData.LandMaxZ);
            float shoreH = LandHeight(sx, sz, world);
            float t = Mathf.Clamp01(d / 30f);
            float shelf = Mathf.Lerp(shoreH, -8f, SmoothStep(0f, 1f, t));
            if (d >= 30f)
            {
                // 2026-12-01 (Jesse): the beach is only 25% as
                // wide — the gentle shelf runs -8 -> -25 m over
                // d 30..75 m (was 30..250 m).
                float u = Mathf.Clamp01((d - 30f) / 45f);
                shelf = -8f - 17f * u;
            }
            if (d >= 75f)
            {
                // Drop-off: -25 m down to the -30000 m deep floor
                // over d 75..150 m (smoothstep — ~12 heightmap
                // samples at 6.4 m spacing, gentler than the
                // trench walls, which fall the same 30 km across
                // ~25 m of lateral fade). Past d 150 the whole
                // ocean floor is -30000 m.
                float v = SmoothStep(75f, 150f, d);
                shelf = -25f - 29975f * v;
            }
            float result = shelf;
            // South trench (unchanged from the south-only carve).
            if (z < OceanBuilder.ShoreZ)
            {
                float v = Mathf.Clamp01((-720f - z) / 230f);
                float floor = -25f - 29975f * v;
                float w = 1f - SmoothStep(20f, 45f, Mathf.Abs(x - OceanBuilder.TrenchX));
                float zFade = SmoothStep(0f, 1f, Mathf.Clamp01((-720f - z) / 40f));
                w *= zFade;
                float southFade = 1f - SmoothStep(970f, 1010f, -z);
                w *= southFade;
                result = Mathf.Lerp(shelf, floor, w);
            }
            // Station bowls (off-trench deep stations only).
            result = ApplyStationBowl(x, z, result, WorldData.DeepStationNorthPos);
            result = ApplyStationBowl(x, z, result, WorldData.DeepStationEastPos);
            result = ApplyStationBowl(x, z, result, WorldData.DeepStationWestPos);
            return result;
        }

        // A bowl under one underwater station: flat shelf outside
        // 60 m, deepening to 50 m below the pad inside 30 m,
        // blended between. The pad floats in the bowl.
        // 2026-12-01 (Jesse: 25% beach): the drop-off puts the
        // deep floor at -30000 m under the off-trench stations,
        // far below their bowl targets — a bowl must only deepen
        // the seabed, never raise it, so where the floor is
        // already deeper than the bowl target the bowl is a no-op.
        private static float ApplyStationBowl(float x, float z, float h, Vector3 stationPos)
        {
            float dx = x - stationPos.x;
            float dz = z - stationPos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist >= 60f)
            {
                return h;
            }
            float w = 1f - SmoothStep(30f, 60f, dist);
            float bowl = Mathf.Lerp(h, stationPos.y - 50f, w);
            return Mathf.Min(h, bowl);
        }

        private static float RawHeight(float x, float z)
        {
            float hills = 10f * Mathf.Sin(x * 0.0035f) * Mathf.Cos(z * 0.004f)
                + 8f * Mathf.Sin(x * 0.0013f + z * 0.0021f + 1.7f)
                + 5f * Mathf.Sin((x + z) * 0.006f + 0.6f);
            float noise = ValueNoise(x, z, 120f) * 9f + ValueNoise(x, z, 45f) * 4f;
            return hills + noise - 6f;
        }

        private static float FlattenNearTowns(float x, float z, float h,
            float flatRadius = 60f, float blendRadius = 130f)
        {
            h = FlattenNearTown(x, z, h, WorldData.DusthavenPos, flatRadius, blendRadius);
            h = FlattenNearTown(x, z, h, WorldData.IronFlatsPos, flatRadius, blendRadius);
            h = FlattenNearTown(x, z, h, WorldData.RustportPos, flatRadius, blendRadius);
            // 2026-11-30 (Jesse: new towns in the five new regions):
            // same TownFlattenRadius 130 as the desert towns.
            h = FlattenNearTown(x, z, h, WorldData.TimberfallPos, flatRadius, blendRadius);
            h = FlattenNearTown(x, z, h, WorldData.GoldfieldPos, flatRadius, blendRadius);
            h = FlattenNearTown(x, z, h, WorldData.CanopyPos, flatRadius, blendRadius);
            h = FlattenNearTown(x, z, h, WorldData.FrostholmPos, flatRadius, blendRadius);
            h = FlattenNearTown(x, z, h, WorldData.StonepeakPos, flatRadius, blendRadius);
            return h;
        }

        private static float FlattenNearTown(float x, float z, float h,
            Vector3 townPos, float flatRadius = 60f, float blendRadius = 130f)
        {
            float dx = x - townPos.x;
            float dz = z - townPos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist >= blendRadius)
            {
                return h;
            }
            // Fully flat within flatRadius of the centre (60 m
            // standard), blending out to blendRadius (130 m
            // standard, 430 m Arrakis basin — build #393).
            float t = 1f - SmoothStep(flatRadius, blendRadius, dist);
            return Mathf.Lerp(h, townPos.y, t);
        }

        private static float FlattenNearRoads(float x, float z, float h, WorldId world)
        {
            // 2026-11-30 (Jesse: new regions): roads used to exist
            // only in the desert (loop + bridge approach + driveways,
            // all inside x -750..750, z -750..750). The new-region
            // connectors run the full land rect, so the early-out
            // now covers the whole land rect instead of the desert
            // rect — the 1025x1025 heightmap still skips the road
            // scan entirely for ocean samples outside it.
            if (x < WorldData.LandMinX || x > WorldData.LandMaxX ||
                z < WorldData.LandMinZ || z > WorldData.LandMaxZ)
            {
                return h;
            }
            float dist;
            Vector2 nearest = RoadBuilder.NearestRoadPoint(new Vector2(x, z), out dist);
            // Build #393: Arrakis roads get a wide shoulder
            // (blend 14-48 m instead of 4-12 m) so the ribbon
            // never sits on a cut/fill cliff where a dune face
            // crosses the valley corridor.
            float shoulderOuter = world == WorldId.Arrakis ? 48f : 12f;
            if (dist >= shoulderOuter)
            {
                return h;
            }
            float t = 1f - SmoothStep(
                world == WorldId.Arrakis ? 14f : 4f, shoulderOuter, dist);
            // 2026-12-07 (build #248 — Mars hangar float): on Mars
            // the road blend used to pull toward the Terran
            // RawHeight at the nearest road point, digging a trench
            // the garage apron overhangs (7 of 8 Mars shelters
            // floated, up to 31 m at Stonepeak). On Mars pull toward
            // the town-flattened Mars pipeline height instead, so
            // near a town the road sits at pad height and no trench
            // forms. The town flattening is essential: without it
            // the trench becomes a berm up to 18 m above the pad.
            // Other worlds keep RawHeight, byte-identical.
            float roadHeight;
            if (world == WorldId.Mars)
            {
                roadHeight = RawHeight(nearest.x, nearest.y);
                roadHeight = MarsRuggedness(nearest.x, nearest.y, roadHeight);
                roadHeight = MarsCraters(nearest.x, nearest.y, roadHeight);
                roadHeight = FlattenNearTowns(nearest.x, nearest.y, roadHeight);
            }
            // 2026-12-13 (build 372 — Sol terrains): same lesson
            // as Mars above — on a Sol planet the road blend
            // pulls toward the planet pipeline height at the
            // nearest road point, not the Terran RawHeight, so
            // no trench/berm forms along Sol roads.
            else if (IsSolPlanet(world))
            {
                roadHeight = SolHeight(nearest.x, nearest.y,
                    RawHeight(nearest.x, nearest.y), world);
                roadHeight = FlattenNearTowns(nearest.x, nearest.y, roadHeight);
            }
            // 2026-12-15 (build #390 — Dune system): same lesson
            // as Mars/Sol — the road blend pulls toward the Dune
            // pipeline height at the nearest road point (local
            // coords; NearestRoadPoint's local query reads the
            // Terran graph, same shape as every Dune graph).
            else if (world == WorldId.Arrakis)
            {
                // Build #392: same lesson — Arrakis roads pull
                // toward the Arrakis dune pipeline height.
                roadHeight = ArrakisHeight(nearest.x, nearest.y);
                roadHeight = FlattenNearTowns(nearest.x, nearest.y, roadHeight, 70f, 430f);
            }
            else if (WorldData.IsGenericPlanetWorld(world))
            {
                roadHeight = DuneHeight(nearest.x, nearest.y,
                    RawHeight(nearest.x, nearest.y), world);
                roadHeight = FlattenNearTowns(nearest.x, nearest.y, roadHeight);
            }
            else
            {
                roadHeight = RawHeight(nearest.x, nearest.y);
            }
            return Mathf.Lerp(h, roadHeight, t);
        }

        private static float SmoothStep(float edge0, float edge1, float v)
        {
            float t = Mathf.Clamp01((v - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        // Deterministic 2-octave value noise. Hash is a pure integer function
        // of cell + seed, so the terrain is identical on every run/device.
        private static float ValueNoise(float x, float z, float cellSize)
        {
            float gx = x / cellSize;
            float gz = z / cellSize;
            int x0 = Mathf.FloorToInt(gx);
            int z0 = Mathf.FloorToInt(gz);
            float fx = gx - x0;
            float fz = gz - z0;
            float sx = fx * fx * (3f - 2f * fx);
            float sz = fz * fz * (3f - 2f * fz);
            float a = Hash(x0, z0);
            float b = Hash(x0 + 1, z0);
            float c = Hash(x0, z0 + 1);
            float d = Hash(x0 + 1, z0 + 1);
            float ab = Mathf.Lerp(a, b, sx);
            float cd = Mathf.Lerp(c, d, sx);
            return Mathf.Lerp(ab, cd, sz);
        }

        private static float Hash(int ix, int iz)
        {
            unchecked
            {
                int h = ix * 374761393 + iz * 668265263 + WorldData.TerrainSeed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        // 2026-12-02 (galaxy map, build 17 — Vossk copy): one
        // terrain per world. Separate TerrainData per world —
        // identical content today; build 5 needs separate data
        // for the green Vossk layers. The Vossk copy costs one
        // extra TerrainData (~32 MB: 1025x1025 heights +
        // 1024x1024 splat, same as Terran) — accepted in the
        // plan. Terran is built by Awake; Vossk lazily by
        // EnsureVossk via VosskWorld.EnsureBuilt (never at
        // startup). The heightmap loop samples at WORLD coords
        // (SampleHeight routes by position); the terrain object
        // is positioned at the world's origin.
        private static Terrain GenerateForWorld(WorldId world, Transform parent, string nameSuffix)
        {
            float offsetX = WorldData.WorldOffsetFor(world);
            // Build #393: Arrakis crests reach ~625 m, past the
            // standard TerrainData ceiling (TerrainHeight -
            // HeightOffset = +270 m) — its data gets a taller
            // range (max +670 m, same -30030 origin, heightmap
            // step 0.469 m). Every other world byte-identical.
            float terrainHeight = world == WorldId.Arrakis
                ? 30700f : TerrainHeight;
            TerrainData data = new TerrainData();
            data.heightmapResolution = HeightmapResolution;
            data.size = new Vector3(TerrainWidth, terrainHeight, TerrainDepth);
            // v667: Stranger/Inverted planet memory/FPS — the
            // 1024 basemap is a second full splat composite kept
            // in memory; 256 is plenty past basemapDistance.
            data.baseMapResolution = world == WorldId.StrangerThings
                ? 256 : SplatResolution;
            // 2026-11-30 (Jesse: terrain never changes between
            // regions): alphamapResolution MUST be set explicitly.
            // A fresh TerrainData defaults it to 512, but
            // ApplySplatmap builds and writes a 1024x1024 alphamap
            // (SplatResolution) — SetAlphamaps drops the
            // out-of-bounds write, so the splat weights stayed at
            // their default (layer 0 = 1 everywhere) and the whole
            // map rendered desert dust. Set before ApplySplatmap
            // (setting it later would reset the weights it just
            // wrote — see the alphamapResolution docs).
            data.alphamapResolution = SplatResolution;
            data.SetDetailResolution(SplatResolution, 8);

            float[,] heights = new float[HeightmapResolution, HeightmapResolution];
            for (int z = 0; z < HeightmapResolution; z++)
            {
                for (int x = 0; x < HeightmapResolution; x++)
                {
                    float worldX = (x / (float)(HeightmapResolution - 1)) * TerrainWidth - TerrainWidth * 0.5f + offsetX;
                    float worldZ = (z / (float)(HeightmapResolution - 1)) * TerrainDepth - 1000f;
                    float h = SampleHeight(worldX, worldZ);
                    // 2026-12-06 (build #186 — Martian Prime): the
                    // CD2 stunt rect (x 60000..61500, z 0..1500)
                    // sits INSIDE the Mars land rect, and
                    // SampleHeight reads the baked LVL1 grid there
                    // — so the Mars mesh would be coincident with
                    // the CD2 TerrainStunt mesh and z-fight wherever
                    // they overlap. Sink the Mars mesh below the
                    // LVL1 surface inside the rect: the CD2 mesh
                    // stays the visible surface, and SampleHeight
                    // still returns the LVL1 heights there, so the
                    // vehicle drives on the CD2 ground exactly as
                    // before. The CD2 area itself never moves.
                    // 2026-12-07 (build #213): the sink is 250 m,
                    // not 10 m — the Mars rect patch now covers the
                    // rect on Mars, and the sunk mesh must stay
                    // below the PATCH everywhere too. Measured
                    // (build213/measure_heights.py, exact mirror of
                    // the height math over the 257x257 LVL1 grid):
                    // max(LVL1 - Mars) = 195.51 m, so 250 m leaves
                    // 54.49 m of margin. The cliff at the rect edge
                    // is never visible: the patch covers it on Mars
                    // and TerrainStunt covers it in a CD2 run, and
                    // deepening it changes no push-out behaviour
                    // (the cliff face's top edge is in the same
                    // place as with the 10 m sink — only the floor
                    // below it is deeper).
                    if (world == WorldId.Mars && StuntArea.Contains(worldX, worldZ))
                    {
                        h -= 250f;
                    }
                    heights[z, x] = Mathf.Clamp01((h + HeightOffset) / terrainHeight);
                }
            }
            data.SetHeights(0, 0, heights);
            ApplySplatmap(data, offsetX, world);

            GameObject terrainObject = new GameObject("Terrain" + nameSuffix);
            terrainObject.transform.SetParent(parent, false);
            // Terrain origin at (-3300 + offsetX, -30030, -1000) so
            // the terrain covers x -3300+offsetX..3300+offsetX,
            // z -1000..3300 and heights match SampleHeight exactly.
            terrainObject.transform.position = new Vector3(-TerrainWidth * 0.5f + offsetX, -HeightOffset, -1000f);
            Terrain terrain = terrainObject.AddComponent<Terrain>();
            terrain.terrainData = data;
            // v3 fix: force non-instanced rendering. The terrain is a single
            // draw call, so instancing buys nothing — and the instanced path
            // selects _TERRAIN_INSTANCED_PERPIXEL_NORMAL / INSTANCING_ON
            // variants that are not in the ShaderVariantCollection. With
            // instancing off the terrain renders with the base / FOG_LINEAR
            // TerrainLit variants, which the SVC covers.
            terrain.drawInstanced = false;
            // Pre-flight fix (P1-4): materialTemplate left null renders
            // pink/missing under URP. Assign a URP Terrain Lit material
            // in code; if the shader is stripped, leave null (same as
            // before — no worse) and the first-open checklist catches it.
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader != null)
            {
                terrain.materialTemplate = new Material(terrainShader);
            }
            terrain.heightmapPixelError =
                world == WorldId.StrangerThings ? 14f : 5f;
            terrain.basemapDistance = world == WorldId.StrangerThings
                ? 1600f : 8000f; // build #394: past giant-hull chase cameras; v667 Stranger basemap sooner (FPS)
            terrainObject.AddComponent<TerrainCollider>().terrainData = data;
            return terrain;
        }

        // Lazily builds the Vossk terrain (idempotent). Called by
        // VosskWorld.EnsureBuilt on first travel (build 3); never
        // at startup. Does NOT call WorldTheme / OceanBuilder /
        // CreatureSpawner — those are Awake's job for Terran, and
        // creatures are build 2b.
        private static bool s_vosskBuilt;
        public static void EnsureVossk()
        {
            if (s_vosskBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureVossk before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Vossk, Instance.transform, "Vossk");
            s_vosskBuilt = true;
        }

        // 2026-12-05 (build #146 — Void homeworld): lazily builds
        // the Void terrain (idempotent). Called by
        // VoidWorld.EnsureBuilt on first travel, never at startup.
        // The Void ground is the Terran ground mirrored at
        // +40,000 m X (SampleHeight routes Void X through
        // WorldForX, so the hills and the town flattening match
        // Terran exactly); the cybernetic-city surfacing is
        // build #147's job, not this terrain's — the city sits on
        // this ground. Same Terran textures as Terran (no _Vossk
        // suffix; the pink theme is #147's — WorldTheme.ThemeColor
        // still rotates non-Terran colours toward green, so only
        // the missing-texture fallback colours tint green here).
        private static bool s_voidBuilt;
        public static void EnsureVoid()
        {
            if (s_voidBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureVoid before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Void, Instance.transform, "Void");
            s_voidBuilt = true;
        }

        // 2026-12-06 (build #186 — Martian Prime): lazily builds
        // the Mars terrain (idempotent). Called by
        // MarsWorld.EnsureBuilt on first travel, never at startup.
        // The Mars ground is the Terran ground mirrored at
        // +60,000 m X with the Mars ruggedness on top
        // (LandHeight) and no ocean carve (OceanCarve returns
        // early for Mars); the rust surfacing is the _Mars ground
        // textures (same recipe as the _Void textures, hue toward
        // #c1440e — see build186/make_mars_ground_textures.py).
        // The CD2 stunt rect inside the Mars land rect sinks the
        // Mars mesh 250 m below the LVL1 surface there (see
        // GenerateForWorld), so the CD2 mesh stays the visible
        // surface with no z-fighting — and the Mars rect patch
        // (build #213) covers the rect on Mars.
        private static bool s_marsBuilt;
        public static void EnsureMars()
        {
            if (s_marsBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureMars before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Mars, Instance.transform, "Mars");
            // 2026-12-07 (build #213): the Mars ground inside the
            // CD2 rect — the patch covers the rect on Mars (see
            // BuildMarsRectPatch), so Mars land is bare rust desert
            // there with only the Bones piles and the rock meshes.
            BuildMarsRectPatch();
            SetStuntRectMode(StuntArea.PlayerInStuntArea());
            s_marsBuilt = true;
        }

        // 2026-12-08 (build #257 — Nivelian Home World): lazily
        // builds the Nivelian terrain (idempotent). Called by
        // NivelianWorld.EnsureBuilt on first travel, never at
        // startup. The Nivelian ground is the Terran ground
        // mirrored at +80,000 m X (SampleHeight routes Nivelian X
        // through WorldForX, so the hills and the town flattening
        // match Terran exactly); the blue surfacing is the
        // _Nivelian ground textures (same recipe as the _Void /
        // _Mars textures, hue toward blue — see build257/
        // make_new_world_ground_textures.py).
        private static bool s_nivelianBuilt;
        public static void EnsureNivelian()
        {
            if (s_nivelianBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureNivelian before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Nivelian, Instance.transform, "Nivelian");
            s_nivelianBuilt = true;
        }

        // 2026-12-08 (build #257 — Midorian Planet): lazily builds
        // the Midorian terrain (idempotent), +100,000 m X, yellow
        // _Midorian ground textures. Same pattern as EnsureNivelian.
        private static bool s_midorianBuilt;
        public static void EnsureMidorian()
        {
            if (s_midorianBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureMidorian before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Midorian, Instance.transform, "Midorian");
            s_midorianBuilt = true;
        }

        // 2026-12-08 (build #257 — Pirate Home World): lazily
        // builds the Pirate terrain (idempotent), +120,000 m X,
        // red _Pirate ground textures. Same pattern as
        // EnsureNivelian.
        private static bool s_pirateBuilt;
        public static void EnsurePirate()
        {
            if (s_pirateBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsurePirate before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Pirate, Instance.transform, "Pirate");
            s_pirateBuilt = true;
        }

        // 2026-12-08 (build #260): the seven new worlds' terrain,
        // one Ensure per world, same pattern as EnsureNivelian /
        // EnsureMidorian / EnsurePirate. Offsets +140,000 m X
        // (Octopod) through +260,000 m X (Old Ones); ground
        // textures are the per-world <Base>_<World>.jpg files in
        // Resources/GroundTextures/ (a separate #260 worker creates
        // them — a missing texture falls back to the flat colour,
        // see MakeTextureLayer). No mine, no stunt area.
        private static bool s_octopodBuilt;
        public static void EnsureOctopod()
        {
            if (s_octopodBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureOctopod before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Octopod, Instance.transform, "Octopod");
            s_octopodBuilt = true;
        }

        private static bool s_greyBuilt;
        public static void EnsureGrey()
        {
            if (s_greyBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureGrey before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Grey, Instance.transform, "Grey");
            s_greyBuilt = true;
        }

        private static bool s_bobolianBuilt;
        public static void EnsureBobolian()
        {
            if (s_bobolianBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureBobolian before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Bobolian, Instance.transform, "Bobolian");
            s_bobolianBuilt = true;
        }

        private static bool s_cetiBuilt;
        public static void EnsureCeti()
        {
            if (s_cetiBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureCeti before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Ceti, Instance.transform, "Ceti");
            s_cetiBuilt = true;
        }

        private static bool s_leonidBuilt;
        public static void EnsureLeonid()
        {
            if (s_leonidBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureLeonid before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Leonid, Instance.transform, "Leonid");
            s_leonidBuilt = true;
        }

        private static bool s_occularBuilt;
        public static void EnsureOccular()
        {
            if (s_occularBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureOccular before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Occular, Instance.transform, "Occular");
            s_occularBuilt = true;
        }

        private static bool s_oldOnesBuilt;
        public static void EnsureOldOnes()
        {
            if (s_oldOnesBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureOldOnes before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.OldOnes, Instance.transform, "OldOnes");
            s_oldOnesBuilt = true;
        }

        // 2026-12-08 (build #264 — Kaamo World): the Kaamo
        // terrain at +280,000 m X — same pattern as
        // EnsureOldOnes (Terran template, position-routed).
        // Idempotent; called by KaamoWorld.EnsureBuilt on first
        // travel, never at startup.
        private static bool s_kaamoBuilt;
        public static void EnsureKaamo()
        {
            if (s_kaamoBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureKaamo before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Kaamo, Instance.transform, "Kaamo");
            s_kaamoBuilt = true;
        }

        // 2026-12-09 (build #307): the four copy worlds' terrain
        // — same GenerateForWorld as their sources, at the copy
        // offsets (+320,000 / +340,000 / +360,000 / +380,000 m X).
        // Deliberately NO EnsureWater (Water has no terrain).
        private static bool s_vossk2Built;
        public static void EnsureVossk2()
        {
            if (s_vossk2Built)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureVossk2 before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Vossk2, Instance.transform, "Vossk2");
            s_vossk2Built = true;
        }

        private static bool s_nivelian2Built;
        public static void EnsureNivelian2()
        {
            if (s_nivelian2Built)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureNivelian2 before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Nivelian2, Instance.transform, "Nivelian2");
            s_nivelian2Built = true;
        }

        private static bool s_midorian2Built;
        public static void EnsureMidorian2()
        {
            if (s_midorian2Built)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureMidorian2 before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Midorian2, Instance.transform, "Midorian2");
            s_midorian2Built = true;
        }

        private static bool s_pirate2Built;
        public static void EnsurePirate2()
        {
            if (s_pirate2Built)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsurePirate2 before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Pirate2, Instance.transform, "Pirate2");
            s_pirate2Built = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Mercury
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, themed through ThemeColor). Idempotent;
        // called by MercuryWorld.EnsureBuilt on first travel.
        private static bool s_mercuryBuilt;
        public static void EnsureMercury()
        {
            if (s_mercuryBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureMercury before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Mercury, Instance.transform, "Mercury");
            s_mercuryBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Venus
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, themed through ThemeColor). Idempotent;
        // called by VenusWorld.EnsureBuilt on first travel.
        private static bool s_venusBuilt;
        public static void EnsureVenus()
        {
            if (s_venusBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureVenus before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Venus, Instance.transform, "Venus");
            s_venusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Jupiter
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, themed through ThemeColor). Idempotent;
        // called by JupiterWorld.EnsureBuilt on first travel.
        private static bool s_jupiterBuilt;
        public static void EnsureJupiter()
        {
            if (s_jupiterBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureJupiter before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Jupiter, Instance.transform, "Jupiter");
            s_jupiterBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Saturn
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, themed through ThemeColor). Idempotent;
        // called by SaturnWorld.EnsureBuilt on first travel.
        private static bool s_saturnBuilt;
        public static void EnsureSaturn()
        {
            if (s_saturnBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureSaturn before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Saturn, Instance.transform, "Saturn");
            s_saturnBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Uranus
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, themed through ThemeColor). Idempotent;
        // called by UranusWorld.EnsureBuilt on first travel.
        private static bool s_uranusBuilt;
        public static void EnsureUranus()
        {
            if (s_uranusBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureUranus before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Uranus, Instance.transform, "Uranus");
            s_uranusBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Neptune
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, themed through ThemeColor). Idempotent;
        // called by NeptuneWorld.EnsureBuilt on first travel.
        private static bool s_neptuneBuilt;
        public static void EnsureNeptune()
        {
            if (s_neptuneBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureNeptune before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Neptune, Instance.transform, "Neptune");
            s_neptuneBuilt = true;
        }

        // 2026-12-12 (build #377 — Sol planet worlds): the Pluto
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, themed through ThemeColor). Idempotent;
        // called by PlutoWorld.EnsureBuilt on first travel.
        private static bool s_plutoBuilt;
        public static void EnsurePluto()
        {
            if (s_plutoBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsurePluto before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Pluto, Instance.transform, "Pluto");
            s_plutoBuilt = true;
        }

        // 2026-12-13 (build #383 — Earth separate world): the Earth
        // terrain — same pattern as EnsureKaamo (Terran template,
        // position-routed, Terran theme (Earth is not a #377 Sol-theme world, so heights/splat take the Terran default)). Idempotent;
        // called by EarthWorld.EnsureBuilt on first travel.
        private static bool s_earthBuilt;
        public static void EnsureEarth()
        {
            if (s_earthBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureEarth before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(WorldId.Earth, Instance.transform, "Earth");
            s_earthBuilt = true;
        }

        // 2026-12-15 (build #390 / v382 — Dune system): lazily
        // builds one Dune planet's terrain (idempotent per
        // planet). Called by DuneWorlds.EnsureBuilt on first
        // travel, never at startup. Same Terran template,
        // position-routed (SampleHeight routes Dune X through
        // WorldForX); heights/splat take the Dune desert
        // branches above. One flag per planet — building Arrakis
        // never builds Caladan.
        private static readonly bool[] s_duneBuilt = new bool[WorldData.GenericWorldCount];
        public static void EnsureDune(WorldId world)
        {
            if (!WorldData.IsGenericPlanetWorld(world) || s_duneBuilt[WorldData.GenericIndex(world)])
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureDune before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            GenerateForWorld(world, Instance.transform, world.ToString());
            s_duneBuilt[WorldData.GenericIndex(world)] = true;
        }

        // 2026-12-08 (build #266 — Water World, marker
        // WaterNoLand): NO terrain for Water World — there is
        // deliberately NO EnsureWater here. The entire planet is
        // water (design §1, §11): no land mesh, no
        // FlattenNearRoads, no Mars-style trench, no town/road
        // flattening — nothing to generate. WaterWorld never
        // calls this class. SampleHeight still answers for Water
        // positions (phantom Terran-mirror heights — LandHeight
        // no longer branches on world since #170), so every
        // consumer that must not read land in Water carries its
        // own Water branch (VehicleController GroundY /
        // DiveFloorY / dive entry, OceanBuilder's flat seabed) —
        // do NOT "fix" this by generating a Water terrain.

        // 2026-12-04 (build #103 — CD2 Level One): the third terrain —
        // the REAL LVL1 heightmap (1500x1500 m, 257x257 samples, heights
        // 1.1..200 m) from StuntTerrainData. Built lazily by
        // StuntArea.EnsureBuilt on the first gate trip, never at startup.
        // The heightmap loop samples at WORLD coords (SampleHeight routes
        // by position, so it reads the baked grid); the terrain object
        // is positioned at the area's origin. The visual ground must
        // match SampleHeight exactly, or the vehicle would drive
        // above/below the visible ground — both sample the same grid
        // bilinearly, so they agree to float precision. The splat is a
        // single desert layer (Groundfire desert sand; CD2's own terrain
        // textures were named but not extracted — the look does not
        // justify a second extraction pass).
        private static GameObject s_stuntTerrainObject;
        private static GameObject s_marsRectPatchObject;
        private static bool s_stuntBuilt;
        public static void EnsureStunt()
        {
            if (s_stuntBuilt)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] EnsureStunt before the Terran terrain exists.");
                return;
            }
            // Build 24: flag AFTER the build, so a throw stays retryable.
            float width = StuntArea.RectMaxX - StuntArea.RectMinX;
            float depth = StuntArea.RectMaxZ - StuntArea.RectMinZ;
            TerrainData data = new TerrainData();
            data.heightmapResolution = StuntTerrainData.GridSize;
            data.size = new Vector3(width, TerrainHeight, depth);
            data.alphamapResolution = StuntTerrainData.GridSize - 1;
            data.SetDetailResolution(StuntTerrainData.GridSize - 1, 8);
            int res = StuntTerrainData.GridSize;
            float[,] heights = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float worldX = (x / (float)(res - 1)) * width + StuntArea.RectMinX;
                    float worldZ = (z / (float)(res - 1)) * depth + StuntArea.RectMinZ;
                    float h = SampleHeight(worldX, worldZ);
                    heights[z, x] = Mathf.Clamp01((h + HeightOffset) / TerrainHeight);
                }
            }
            data.SetHeights(0, 0, heights);
            TerrainLayer dust = MakeTextureLayer("DesertDust",
                new Color(0.20f, 0.17f, 0.16f), new Vector2(200f, 200f));
            data.terrainLayers = new TerrainLayer[] { dust };
            int splatRes = StuntTerrainData.GridSize - 1;
            float[,,] splat = new float[splatRes, splatRes, 1];
            for (int z = 0; z < splatRes; z++)
            {
                for (int x = 0; x < splatRes; x++)
                {
                    splat[z, x, 0] = 1f;
                }
            }
            data.SetAlphamaps(0, 0, splat);

            GameObject terrainObject = new GameObject("TerrainStunt");
            terrainObject.transform.SetParent(Instance.transform, false);
            terrainObject.transform.position = new Vector3(StuntArea.RectMinX, -HeightOffset, StuntArea.RectMinZ);
            Terrain terrain = terrainObject.AddComponent<Terrain>();
            terrain.terrainData = data;
            terrain.drawInstanced = false;
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader != null)
            {
                terrain.materialTemplate = new Material(terrainShader);
            }
            terrain.heightmapPixelError = 5f;
            terrain.basemapDistance = 8000f; // build #394: past giant-hull chase cameras
            terrainObject.AddComponent<TerrainCollider>().terrainData = data;
            s_stuntTerrainObject = terrainObject;
            // 2026-12-07 (build #213): the rect shows exactly one
            // ground — apply the current mode now, so the LVL1 mesh
            // does not flash visible on Mars before the first poll.
            SetStuntRectMode(StuntArea.PlayerInStuntArea());
            s_stuntBuilt = true;
        }

        /// <summary>Which ground the CD2 rect shows: the LVL1
        /// TerrainStunt mesh while a CD2 run is on, the Mars rust
        /// patch while the player is on Mars. Null-safe — either
        /// object may not be built yet (both build lazily).</summary>
        public static void SetStuntRectMode(bool inStunt)
        {
            if (s_stuntTerrainObject != null)
            {
                s_stuntTerrainObject.SetActive(inStunt);
            }
            if (s_marsRectPatchObject != null)
            {
                s_marsRectPatchObject.SetActive(!inStunt);
            }
        }

        // 2026-12-07 (build #213, Jesse — CD2 meshes off Mars):
        // the Mars ground inside the CD2 rect, as its own Terrain
        // (1500x1500 m, 257x257 heights, the same recipe as
        // EnsureStunt): Mars heights from SampleMarsHeight (no LVL1
        // grid) with the Mars rust splat. Built lazily with the Mars
        // terrain (EnsureMars); visible only while the player is on
        // Mars — the TerrainStunt mesh takes the rect during a CD2
        // run. The main Mars mesh stays sunk 250 m under the LVL1
        // surface inside the rect (see GenerateForWorld), so it
        // never pokes through the patch. The patch is Mars land, so
        // like the main Mars terrain it is NOT in SpaceVisibility's
        // hide list (TerrainMars isn't either).
        private static void BuildMarsRectPatch()
        {
            if (s_marsRectPatchObject != null)
            {
                return;
            }
            if (Instance == null)
            {
                Debug.LogWarning("[TerrainGenerator] BuildMarsRectPatch before the Terran terrain exists.");
                return;
            }
            float width = StuntArea.RectMaxX - StuntArea.RectMinX;
            float depth = StuntArea.RectMaxZ - StuntArea.RectMinZ;
            TerrainData data = new TerrainData();
            data.heightmapResolution = StuntTerrainData.GridSize;
            data.size = new Vector3(width, TerrainHeight, depth);
            data.alphamapResolution = StuntTerrainData.GridSize - 1;
            data.baseMapResolution = StuntTerrainData.GridSize - 1;
            data.SetDetailResolution(StuntTerrainData.GridSize - 1, 8);
            int res = StuntTerrainData.GridSize;
            float[,] heights = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float worldX = (x / (float)(res - 1)) * width + StuntArea.RectMinX;
                    float worldZ = (z / (float)(res - 1)) * depth + StuntArea.RectMinZ;
                    float h = SampleMarsHeight(worldX, worldZ);
                    heights[z, x] = Mathf.Clamp01((h + HeightOffset) / TerrainHeight);
                }
            }
            data.SetHeights(0, 0, heights);
            ApplyMarsRectSplat(data);
            GameObject terrainObject = new GameObject("TerrainMarsRect");
            terrainObject.transform.SetParent(Instance.transform, false);
            terrainObject.transform.position = new Vector3(StuntArea.RectMinX, -HeightOffset, StuntArea.RectMinZ);
            Terrain terrain = terrainObject.AddComponent<Terrain>();
            terrain.terrainData = data;
            terrain.drawInstanced = false;
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader != null)
            {
                terrain.materialTemplate = new Material(terrainShader);
            }
            terrain.heightmapPixelError = 5f;
            terrain.basemapDistance = 8000f; // build #394: past giant-hull chase cameras
            terrainObject.AddComponent<TerrainCollider>().terrainData = data;
            s_marsRectPatchObject = terrainObject;
        }

        // The patch's splat: an exact mirror of ApplySplatmap's Mars
        // branch (same 7 _Mars layers, same region rects, same dirt
        // noise + road behaviour, winter weight zeroed per build
        // #211), sampled over the patch's own 1500x1500 footprint —
        // so the patch joins the main Mars mesh seamlessly at the
        // rect edge. Kept as a separate loop because ApplySplatmap
        // hardcodes the main terrain's size and splat resolution.
        private static void ApplyMarsRectSplat(TerrainData data)
        {
            WorldId world = WorldId.Mars;
            TerrainLayer dust = MakeTextureLayer("DesertDust" + VosskTextureSuffix(world), GroundFallback(new Color(0.20f, 0.17f, 0.16f), world), new Vector2(200f, 200f));
            TerrainLayer dirt = MakeTextureLayer("Dirt" + VosskTextureSuffix(world), GroundFallback(new Color(0.12f, 0.10f, 0.10f), world), new Vector2(200f, 200f));
            TerrainLayer forest = MakeTextureLayer("ForestFloor" + VosskTextureSuffix(world), GroundFallback(new Color(0.11f, 0.16f, 0.09f), world), new Vector2(200f, 200f));
            TerrainLayer savanna = MakeTextureLayer("SavannaGround" + VosskTextureSuffix(world), GroundFallback(new Color(0.32f, 0.26f, 0.12f), world), new Vector2(200f, 100f));
            TerrainLayer jungle = MakeTextureLayer("JungleGrass" + VosskTextureSuffix(world), GroundFallback(new Color(0.07f, 0.18f, 0.08f), world), new Vector2(200f, 200f));
            TerrainLayer winter = MakeTextureLayer("Snow" + VosskTextureSuffix(world), GroundFallback(new Color(0.85f, 0.87f, 0.90f), world), new Vector2(200f, 200f));
            TerrainLayer mountains = MakeTextureLayer("MountainRock" + VosskTextureSuffix(world), GroundFallback(new Color(0.32f, 0.32f, 0.34f), world), new Vector2(200f, 200f));
            data.terrainLayers = new TerrainLayer[] { dust, dirt, forest, savanna, jungle, winter, mountains };
            int splatRes = StuntTerrainData.GridSize - 1;
            float offsetX = WorldData.WorldOffsetFor(world);
            float[,,] alphamap = new float[splatRes, splatRes, 7];
            for (int z = 0; z < splatRes; z++)
            {
                for (int x = 0; x < splatRes; x++)
                {
                    float worldX = (x / (float)(splatRes - 1)) * (StuntArea.RectMaxX - StuntArea.RectMinX) + StuntArea.RectMinX;
                    float worldZ = (z / (float)(splatRes - 1)) * (StuntArea.RectMaxZ - StuntArea.RectMinZ) + StuntArea.RectMinZ;
                    float localX = worldX - offsetX;
                    float roadDist = RoadBuilder.DistanceToRoad(new Vector3(worldX, 0f, worldZ));
                    float dirtWeight = 0.12f + ValueNoise(localX, worldZ, 90f) * 0.18f;
                    if (roadDist < 12f)
                    {
                        dirtWeight = Mathf.Max(dirtWeight, 0.9f - roadDist * 0.05f);
                    }
                    dirtWeight = Mathf.Clamp01(dirtWeight);
                    float ground = 1f - dirtWeight;
                    float wDesert = RegionWeight(localX, worldZ, -1000f, 1000f, -1000f, 1000f);
                    float wForest = RegionWeight(localX, worldZ, -3000f, -1000f, -1000f, 1000f);
                    float wSavanna = RegionWeight(localX, worldZ, 1000f, 3000f, -1000f, 1000f);
                    float wJungle = RegionWeight(localX, worldZ, -1000f, 1000f, 1000f, 3000f);
                    float wWinter = 0f;
                    float wMountains = RegionWeight(localX, worldZ, 1000f, 3000f, 1000f, 3000f);
                    float sum = wDesert + wForest + wSavanna + wJungle + wWinter + wMountains;
                    if (sum <= 0f)
                    {
                        wDesert = 1f;
                        sum = 1f;
                    }
                    float inv = 1f / sum;
                    alphamap[z, x, 0] = wDesert * inv * ground;
                    alphamap[z, x, 1] = dirtWeight;
                    alphamap[z, x, 2] = wForest * inv * ground;
                    alphamap[z, x, 3] = wSavanna * inv * ground;
                    alphamap[z, x, 4] = wJungle * inv * ground;
                    alphamap[z, x, 5] = wWinter * inv * ground;
                    alphamap[z, x, 6] = wMountains * inv * ground;
                }
            }
            data.SetAlphamaps(0, 0, alphamap);
        }

        /// <summary>Flat-colour terrain layer: 1x1 white texture, remap = colour.</summary>
        private static TerrainLayer MakeColorLayer(Color color)
        {
            TerrainLayer layer = new TerrainLayer();
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            layer.diffuseTexture = tex;
            // v4 FIX (black terrain, phone test 2026-11-27): remapMin MUST be
            // black (0), remapMax the colour. The URP Terrain/Lit shader
            // multiplies the layer texture by _DiffuseRemapScale, which
            // Unity sets to (remapMax - remapMin). The old code set BOTH
            // min and max to the colour, so the scale was 0 and the shader
            // multiplied the albedo by 0 — the whole terrain rendered pure
            // black (0,0,0) even though the splatmap, textures, shader and
            // light were all correct. With min=0 the scale is the colour
            // and a white texture * scale * splat weight = the colour.
            // (The alpha scale also goes 0 -> 1, so the splat weights are
            // used as painted instead of being replaced by the opacity-
            // as-density fallback.)
            layer.diffuseRemapMin = new Vector4(0f, 0f, 0f, 0f);
            layer.diffuseRemapMax = new Vector4(color.r, color.g, color.b, color.a);
            layer.tileSize = new Vector2(200f, 200f);
            return layer;
        }

        /// <summary>Textured terrain layer: real diffuse texture from
        /// Resources/GroundTextures, remap = identity (min black, max
        /// white) so the texture passes through unchanged. The v4 remap
        /// rule still applies: min MUST be black — min and max both set
        /// to a colour zeroes the remap scale and the terrain renders
        /// black (see MakeColorLayer). Falls back to the flat colour if
        /// the texture fails to load, so a missing asset never breaks
        /// the terrain. Textures are CC0 from ambientCG (see
        /// ~/workspace/replacements/&lt;name&gt;/MANIFEST.md for source,
        /// author and licence per texture).</summary>
        private static TerrainLayer MakeTextureLayer(string resourceName, Color fallbackColor,
            Vector2 tileSize)
        {
            Texture2D tex = Resources.Load<Texture2D>("GroundTextures/" + resourceName);
            if (tex == null)
            {
                Debug.LogWarning("[TerrainGenerator] Ground texture missing: GroundTextures/"
                    + resourceName + " — keeping flat colour.");
                return MakeColorLayer(fallbackColor);
            }
            TerrainLayer layer = new TerrainLayer();
            layer.diffuseTexture = tex;
            layer.diffuseRemapMin = new Vector4(0f, 0f, 0f, 0f);
            layer.diffuseRemapMax = new Vector4(1f, 1f, 1f, 1f);
            layer.tileSize = tileSize;
            return layer;
        }

        // 2026-12-05 (build #165 — Void terrain from the reference
        // image): same layer shape as MakeTextureLayer, but the
        // texture is a runtime-generated one handed in directly
        // (the lava-vein and city-circuit grounds are generated,
        // not Resources assets — the #161 ground textures stay
        // where they were for the other layers).
        private static TerrainLayer MakeTextureLayerFromTexture(Texture2D tex, Vector2 tileSize)
        {
            TerrainLayer layer = new TerrainLayer();
            layer.diffuseTexture = tex;
            layer.diffuseRemapMin = new Vector4(0f, 0f, 0f, 0f);
            layer.diffuseRemapMax = new Vector4(1f, 1f, 1f, 1f);
            layer.tileSize = tileSize;
            return layer;
        }

        // 2026-12-05 (build #165 — Void terrain from the reference
        // image): the city-half ground — near-black navy base with
        // a pink circuit grid on a 32 px lattice, like the image's
        // right half, plus a few pink dots (the image's pink is
        // accent dots, never a wash). Tileable by construction:
        // the grid lines wrap on the 32 px lattice and the dots
        // sit on lattice intersections, so no seam at the tile
        // edge. Colours sampled from the #161 palette (city
        // near-black #0A0A1A, pink grid, pink accent).
        // 2026-12-06 (build #173): the grid was cyan #00E8E8 in
        // #165; Jesse asked for all Void light blue to go pink.
        private static Texture2D BuildVoidCityGroundTexture(int size, int seed)
        {
            Color baseCol = new Color(0.039f, 0.039f, 0.102f);
            Color gridCol = new Color(0.91f, 0.00f, 0.61f);
            Color dotCol = new Color(0.75f, 0.13f, 0.50f);
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int mx = x % 32;
                    int my = y % 32;
                    // 2 px grid line on the lattice (wraps: 0,1 and
                    // 31 tile against the next tile's 0,1, so the
                    // line is continuous across the seam).
                    bool onGrid = mx < 2 || my < 2;
                    Color c = onGrid ? gridCol : baseCol;
                    if (onGrid && mx < 2 && my < 2)
                    {
                        c = Color.Lerp(c, Color.white, 0.25f);
                    }
                    // Pink accent dots on lattice intersections:
                    // every 4th intersection, 2x2 px.
                    int cellX = x / 32;
                    int cellY = y / 32;
                    int cellHash = CityGroundHash(cellX, cellY, seed);
                    if (cellHash % 4 == 0 && mx < 2 && my < 2)
                    {
                        c = dotCol;
                    }
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static int CityGroundHash(int cx, int cy, int seed)
        {
            int h = seed ^ (cx * 374761393) ^ (cy * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7fffffff;
        }

        // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
        // the Vossk ground textures are green-tinted variants of
        // the Terran ones, stored beside them as <Base>_Vossk.jpg.
        // 2026-12-05 (build #161 — Void homeworld look): the
        // Void ground textures are dark purple variants, stored
        // beside them as <Base>_Void.jpg (same recipe, hue toward
        // purple + darkened — see build161/
        // make_void_ground_textures.py). The method name is kept
        // so build146's pin on it still holds.
        // 2026-12-06 (build #186 — Martian Prime): the Mars
        // ground textures are burnt-orange variants, stored beside
        // them as <Base>_Mars.jpg (same recipe, hue toward #c1440e
        // at full brightness — see build186/
        // make_mars_ground_textures.py).
        // 2026-12-08 (build #257): the Nivelian / Midorian /
        // Pirate ground textures are blue / yellow / red variants,
        // stored beside them as <Base>_Nivelian.jpg /
        // <Base>_Midorian.jpg / <Base>_Pirate.jpg (same recipe,
        // hue toward the world hue — see build257/
        // make_new_world_ground_textures.py).
        private static string VosskTextureSuffix(WorldId world)
        {
            if (world == WorldId.Vossk || world == WorldId.Vossk2)
            {
                return "_Vossk";
            }
            if (world == WorldId.Void)
            {
                return "_Void";
            }
            if (world == WorldId.Nivelian || world == WorldId.Nivelian2)
            {
                return "_Nivelian";
            }
            if (world == WorldId.Midorian || world == WorldId.Midorian2)
            {
                return "_Midorian";
            }
            if (world == WorldId.Pirate || world == WorldId.Pirate2)
            {
                return "_Pirate";
            }
            // 2026-12-08 (build #260): the seven new worlds' ground
            // textures are teal / grey / violet / orange / gold /
            // lime / magenta variants, stored beside them as
            // <Base>_Octopod.jpg / <Base>_Grey.jpg /
            // <Base>_Bobolian.jpg / <Base>_Ceti.jpg /
            // <Base>_Leonid.jpg / <Base>_Occular.jpg /
            // <Base>_OldOnes.jpg (same recipe, hue toward the world
            // hue — a separate #260 worker creates them).
            if (world == WorldId.Octopod)
            {
                return "_Octopod";
            }
            if (world == WorldId.Grey)
            {
                return "_Grey";
            }
            if (world == WorldId.Bobolian)
            {
                return "_Bobolian";
            }
            if (world == WorldId.Ceti)
            {
                return "_Ceti";
            }
            if (world == WorldId.Leonid)
            {
                return "_Leonid";
            }
            if (world == WorldId.Occular)
            {
                return "_Occular";
            }
            if (world == WorldId.OldOnes)
            {
                return "_OldOnes";
            }
            return world == WorldId.Mars ? "_Mars" : "";
        }

        // 2026-12-05 (build #161 — Void homeworld look): the
        // Void ground fallbacks are dark purple-black, not Terran
        // dust — a missing texture must still read as the dark
        // city ground, never as pink snow. ThemeColor already
        // rotates the hue toward pink for Void; the 0.25 / 0.35
        // scale darkens it to the image's near-black ground.
        // 2026-12-06 (build #186 — Martian Prime): the Mars
        // fallbacks are rust — ThemeColor already rotates the hue
        // toward #c1440e for Mars; a near-white input (the Snow
        // fallback, which ThemeColor passes through unchanged)
        // is forced to rust sand instead, so a missing texture
        // never reads as snow on Mars.
        private static Color GroundFallback(Color terran, WorldId world)
        {
            Color c = WorldTheme.ThemeColor(terran, world);
            if (world == WorldId.Void)
            {
                return new Color(c.r * 0.25f, c.g * 0.25f, c.b * 0.35f);
            }
            if (world == WorldId.Mars && c.r > 0.7f && c.g > 0.7f && c.b > 0.7f)
            {
                return new Color(0.55f, 0.30f, 0.15f);
            }
            // 2026-12-08 (build #257): same rule for the new
            // worlds — a missing texture must never read as snow
            // on a red Pirate world or a yellow Midorian one (a
            // near-white fallback on Nivelian reads as pale blue
            // ice, which is plausible there, so it is left alone).
            if ((world == WorldId.Pirate || world == WorldId.Pirate2) && c.r > 0.7f && c.g > 0.7f && c.b > 0.7f)
            {
                return new Color(0.45f, 0.12f, 0.10f);
            }
            if ((world == WorldId.Midorian || world == WorldId.Midorian2) && c.r > 0.7f && c.g > 0.7f && c.b > 0.7f)
            {
                return new Color(0.65f, 0.55f, 0.25f);
            }
            // 2026-12-15 (build #390 — Dune system): a missing
            // texture must never read as snow on a Dune planet —
            // near-white falls back to accent-tinted sand.
            if (WorldData.IsGenericPlanetWorld(world) && c.r > 0.7f && c.g > 0.7f && c.b > 0.7f)
            {
                return Color.Lerp(DuneData.AccentFor(world),
                    new Color(0.76f, 0.62f, 0.42f), 0.45f);
            }
            return c;
        }

        private static void ApplySplatmap(TerrainData data, float offsetX, WorldId world)
        {
            // Seven layers, real CC0 textures from ambientCG (2026-11-30,
            // Jesse: search for ground textures online and credit those).
            // Layer order and splat weights are unchanged — only the layer
            // appearance changes. The flat colours survive as the fallback
            // if a texture fails to load (see MakeTextureLayer).
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // the Vossk world uses green-tinted texture variants
            // (*_Vossk.jpg, hue-shifted toward green at the same
            // brightness) and green fallback colours, so the ground
            // itself reads Vossk from orbit as well as on foot.
            // Unity 6 has no TerrainLayer.diffuseColor: a flat colour is
            // done with a 1x1 white texture plus diffuseRemapMin=black /
            // diffuseRemapMax=target colour (white texture * remap scale
            // = flat colour; see MakeColorLayer — min and max must NOT
            // both be the colour, that zeroes the remap scale and the
            // terrain renders black).
            // 2026-11-29 cities rework ("Sunset"): the ground is warmed
            // to match the sunset sky (was cool slate). remapMin stays
            // black (v4 fix — both min and max set to the colour zeroes
            // the remap scale and the terrain renders black).
            // 2026-11-30 (Jesse: new ground regions): one ground layer
            // per region (layer 0 stays the desert warm dust; the dirt
            // / road layer stays layer 1 and keeps its road behaviour).
            // Savanna tile is 200x100 m, not 200x200: its texture is
            // 1024x512, so a 200x100 tile keeps square texels (~5 px/m,
            // same as the 1024x1024 layers at 200 m).
            // Fallbacks are hue-shifted too — they only show if a
            // texture fails to load, and a Vossk fallback must still
            // read green, not Terran dust.
            TerrainLayer dust = MakeTextureLayer("DesertDust" + VosskTextureSuffix(world), GroundFallback(new Color(0.20f, 0.17f, 0.16f), world), new Vector2(200f, 200f));
            TerrainLayer dirt = MakeTextureLayer("Dirt" + VosskTextureSuffix(world), GroundFallback(new Color(0.12f, 0.10f, 0.10f), world), new Vector2(200f, 200f));
            TerrainLayer forest = MakeTextureLayer("ForestFloor" + VosskTextureSuffix(world), GroundFallback(new Color(0.11f, 0.16f, 0.09f), world), new Vector2(200f, 200f));
            TerrainLayer savanna = MakeTextureLayer("SavannaGround" + VosskTextureSuffix(world), GroundFallback(new Color(0.32f, 0.26f, 0.12f), world), new Vector2(200f, 100f));
            TerrainLayer jungle = MakeTextureLayer("JungleGrass" + VosskTextureSuffix(world), GroundFallback(new Color(0.07f, 0.18f, 0.08f), world), new Vector2(200f, 200f));
            TerrainLayer winter = MakeTextureLayer("Snow" + VosskTextureSuffix(world), GroundFallback(new Color(0.85f, 0.87f, 0.90f), world), new Vector2(200f, 200f));
            TerrainLayer mountains = MakeTextureLayer("MountainRock" + VosskTextureSuffix(world), GroundFallback(new Color(0.32f, 0.32f, 0.34f), world), new Vector2(200f, 200f));
            // v667/v668: build layers locally, assign WHOLE after
            // palette branches (mutating data.terrainLayers[i]
            // elements is silently ignored - getter copy).
            TerrainLayer[] layers = new TerrainLayer[] { dust, dirt, forest, savanna, jungle, winter, mountains };
            // 2026-12-05 (build #165 — Void terrain from the
            // reference image): the Void ground is two layers, not
            // six biomes — the lava-vein ground west of the split
            // (layer 0, was desert dust) and the dark circuit city
            // ground east of it (layer 2, was forest floor). The
            // dirt layer stays the road layer; the other four
            // _Void layers stay in the array at weight 0.
            if (world == WorldId.Void)
            {
                layers[0] = MakeTextureLayerFromTexture(
                    OceanBuilder.BuildLavaVeinTextureForTerrain(256, 1337), new Vector2(200f, 200f));
                layers[2] = MakeTextureLayerFromTexture(
                    BuildVoidCityGroundTexture(256, 1337), new Vector2(200f, 200f));
            }
            // 2026-12-13 (build 372 — Sol terrains like real
            // life): the Sol planets wore the plain Terran biome
            // textures (forest/jungle/snow) until this build —
            // VosskTextureSuffix has no Sol suffix. They now get
            // flat-colour layers in each planet's real palette
            // (SolGroundPalette; layer 1 stays the dirt/road
            // layer), painted by the Sol branch of the splat
            // loop below (bands, Great Red Spot, dark spot,
            // heart, crater ejecta). No new texture assets, so
            // nothing can go missing on device.
            if (IsSolPlanet(world))
            {
                Color[] palette = SolGroundPalette(world);
                for (int i = 0; i < 7; i++)
                {
                    layers[i] = MakeColorLayer(palette[i]);
                }
            }
            // 2026-12-15 (build #390 — Dune system): the Dune
            // planets get flat-colour desert layers derived from
            // the planet accent (DuneGroundPalette), painted by
            // the Dune branch of the splat loop below — never
            // the Terran forest/jungle/snow textures. No new
            // texture assets, so nothing can go missing on device.
            if (world == WorldId.StrangerThings)
            {
                // Reference look (Jesse 2026-12-29): black-red
                // vine terrain, ash-grey fog hollows, glowing
                // crimson pools (feature layer), never desert sand.
                // v667: brighter reds — the v639 palette was so
                // dark it read as plain black/sand in Jesse's
                // video; black-red must READ red-black.
                Color[] palette = new Color[]
                {
                    new Color(0.10f, 0.020f, 0.025f),
                    new Color(0.16f, 0.030f, 0.035f),
                    new Color(0.24f, 0.045f, 0.050f),
                    new Color(0.45f, 0.055f, 0.060f),
                    new Color(0.78f, 0.065f, 0.075f),
                    new Color(0.34f, 0.27f, 0.29f),
                    new Color(0.98f, 0.11f, 0.12f),
                };
                for (int i = 0; i < 7; i++)
                {
                    layers[i] = MakeColorLayer(palette[i]);
                }
            }
            else if (world == WorldId.Valkyrie)
            {
                // v671 (Jesse 2027-01-01): terrain like the
                // banded orange planet disc in his GoF2 shots,
                // not pale accent sand. Layer order: 0 base
                // orange, 1 road amber-brown, 2 deep band,
                // 3 pale band, 4 cream streak, 5 rust shadow,
                // 6 bright amber feature.
                Color[] palette = new Color[]
                {
                    new Color(0.86f, 0.48f, 0.16f),
                    new Color(0.55f, 0.30f, 0.12f),
                    new Color(0.72f, 0.36f, 0.10f),
                    new Color(0.95f, 0.62f, 0.28f),
                    new Color(0.98f, 0.78f, 0.48f),
                    new Color(0.58f, 0.26f, 0.08f),
                    new Color(0.92f, 0.55f, 0.18f),
                };
                for (int i = 0; i < 7; i++)
                {
                    layers[i] = MakeColorLayer(palette[i]);
                }
            }
            else if (WorldData.IsGenericPlanetWorld(world))
            {
                Color[] palette = DuneGroundPalette(world);
                for (int i = 0; i < 7; i++)
                {
                    layers[i] = MakeColorLayer(palette[i]);
                }
            }

            data.terrainLayers = layers;
            float[,,] alphamap = new float[SplatResolution, SplatResolution, 7];
            // Build 372: reused per-pixel weight buffer for the
            // Sol splat branch (no per-pixel allocation).
            float[] solWeights = new float[7];
            for (int z = 0; z < SplatResolution; z++)
            {
                for (int x = 0; x < SplatResolution; x++)
                {
                    float worldX = (x / (float)(SplatResolution - 1)) * TerrainWidth - TerrainWidth * 0.5f + offsetX;
                    float worldZ = (z / (float)(SplatResolution - 1)) * TerrainDepth - 1000f;
                    // The splat is an exact copy of Terran's:
                    // region weights and dirt noise are sampled at
                    // LOCAL coords (identical shapes); only the road
                    // distance is a world query (DistanceToRoad
                    // routes by position to the Vossk roads).
                    float localX = worldX - offsetX;
                    float roadDist = RoadBuilder.DistanceToRoad(new Vector3(worldX, 0f, worldZ));
                    float dirtWeight = 0.12f + ValueNoise(localX, worldZ, 90f) * 0.18f;
                    if (roadDist < 12f)
                    {
                        dirtWeight = Mathf.Max(dirtWeight, 0.9f - roadDist * 0.05f);
                    }
                    dirtWeight = Mathf.Clamp01(dirtWeight);
                    float ground = 1f - dirtWeight;
                    if (world == WorldId.Void)
                    {
                        // 2026-12-05 (build #165): the split, not
                        // the six Terran regions — lava ground west,
                        // circuit city ground east, the same
                        // -528..+528 feather as the heights. Dirt
                        // keeps its road behaviour; the four region
                        // layers sit at weight 0.
                        float cityBias = SmoothStep(VoidSplitMinX, VoidSplitMaxX, localX);
                        alphamap[z, x, 0] = (1f - cityBias) * ground;
                        alphamap[z, x, 1] = dirtWeight;
                        alphamap[z, x, 2] = cityBias * ground;
                        alphamap[z, x, 3] = 0f;
                        alphamap[z, x, 4] = 0f;
                        alphamap[z, x, 5] = 0f;
                        alphamap[z, x, 6] = 0f;
                    }
                    else if (IsSolPlanet(world))
                    {
                        // 2026-12-13 (build 372 — Sol terrains):
                        // the planet's own ground painting (see
                        // SolSplatWeights) instead of the six
                        // Terran regions. Dirt keeps its road
                        // behaviour exactly as on Terran.
                        SolSplatWeights(localX, worldZ, world, solWeights);
                        for (int layer = 0; layer < 7; layer++)
                        {
                            alphamap[z, x, layer] = solWeights[layer] * ground;
                        }
                        alphamap[z, x, 1] = dirtWeight;
                    }
                    else if (world == WorldId.StrangerThings)
                    {
                        // v639 (Jesse 2026-12-30, reference image):
                        // the ENTIRE terrain is black cracked
                        // ground webbed with black-red vines,
                        // glowing red pools/channels in the lows
                        // and grey mist hollows. Painted here in
                        // the splat so it covers the whole planet,
                        // not just scattered props: ridged noise
                        // makes the branching vine/crack network,
                        // broad low noise makes the red pools.
                        float broad = ValueNoise(localX, worldZ, 340f);
                        float mid = ValueNoise(localX + 913f, worldZ - 517f, 150f);
                        float fine = ValueNoise(localX - 331f, worldZ + 761f, 46f);
                        float ridge1 = 1f - Mathf.Abs(2f * ValueNoise(localX, worldZ, 210f) - 1f);
                        float ridge2 = 1f - Mathf.Abs(2f * ValueNoise(localX + 1207f, worldZ + 449f, 84f) - 1f);
                        float vein = Mathf.Max(
                            SmoothStep(0.76f, 0.96f, ridge1),
                            SmoothStep(0.82f, 0.97f, ridge2) * 0.9f);
                        float poolMask = SmoothStep(0.56f, 0.78f, broad)
                            * SmoothStep(0.32f, 0.58f, mid);
                        float mistMask = SmoothStep(0.62f, 0.85f, 1f - broad)
                            * SmoothStep(0.45f, 0.7f, fine);
                        solWeights[0] = 0.45f;                    // black cracked base
                        solWeights[1] = 0f;
                        solWeights[2] = SmoothStep(0.35f, 0.75f, mid) * 0.55f;
                        solWeights[3] = SmoothStep(0.55f, 0.9f, fine) * 0.5f;
                        solWeights[4] = poolMask * 0.9f;          // deep red pools
                        solWeights[5] = mistMask * 0.55f;         // ash-grey hollows
                        solWeights[6] = Mathf.Max(vein * 1.15f, poolMask * SmoothStep(0.68f, 0.90f, broad)) * 1.2f; // glowing red veins/pool hearts
                        float sumW = 0f;
                        for (int layer = 0; layer < 7; layer++) sumW += solWeights[layer];
                        for (int layer = 0; layer < 7; layer++)
                        {
                            alphamap[z, x, layer] = solWeights[layer] / sumW * ground;
                        }
                        // v667: roads stay dark red, never sandy
                        // dirt washing the planet out.
                        alphamap[z, x, 1] = dirtWeight * 0.4f;
                        alphamap[z, x, 0] += dirtWeight * 0.6f;
                    }
                    else if (world == WorldId.Valkyrie)
                    {
                        // v671: banded orange terrain like the
                        // planet disc - broad horizontal bands
                        // warped by noise (swirl), pale cream
                        // streaks stretched east-west, rust
                        // mottling in the troughs. Dirt keeps
                        // its road behaviour (amber-brown).
                        float warp = (ValueNoise(localX, worldZ, 420f) - 0.5f) * 3.2f;
                        float band = 0.5f + 0.5f * Mathf.Sin(worldZ * 0.0045f + warp);
                        float band2 = 0.5f + 0.5f * Mathf.Sin(worldZ * 0.013f + warp * 1.7f);
                        float streak = ValueNoise(localX * 0.18f, worldZ, 55f);
                        float n = ValueNoise(localX, worldZ, 160f);
                        float nFine = ValueNoise(localX, worldZ, 48f);
                        solWeights[0] = 0.50f;
                        solWeights[1] = 0f;
                        solWeights[2] = SmoothStep(0.55f, 0.85f, band) * 0.65f;
                        solWeights[3] = SmoothStep(0.55f, 0.85f, 1f - band) * 0.60f
                            + SmoothStep(0.70f, 0.95f, band2) * 0.25f;
                        solWeights[4] = SmoothStep(0.68f, 0.86f, streak) * 0.80f;
                        solWeights[5] = SmoothStep(0.30f, 0.12f, nFine) * 0.40f
                            + SmoothStep(0.75f, 0.95f, band) * SmoothStep(0.60f, 0.85f, n) * 0.30f;
                        solWeights[6] = SmoothStep(0.80f, 0.94f, 1f - n) * 0.35f;
                        float sumV = 0f;
                        for (int layer = 0; layer < 7; layer++) sumV += solWeights[layer];
                        for (int layer = 0; layer < 7; layer++)
                        {
                            alphamap[z, x, layer] = solWeights[layer] / sumV * ground;
                        }
                        alphamap[z, x, 1] = dirtWeight;
                    }
                    else if (WorldData.IsGenericPlanetWorld(world))
                    {
                        // 2026-12-15 (build #390 — Dune system):
                        // desert dune painting (see
                        // DuneSplatWeights) instead of the six
                        // Terran regions. Dirt keeps its road
                        // behaviour exactly as on Terran.
                        DuneSplatWeights(localX, worldZ, world, solWeights);
                        for (int layer = 0; layer < 7; layer++)
                        {
                            alphamap[z, x, layer] = solWeights[layer] * ground;
                        }
                        alphamap[z, x, 1] = dirtWeight;
                    }
                    else
                    {
                        // Region weights: 1 inside the region's rect,
                        // feathering to 0 over 50 m outside it, then
                        // normalised — two regions blend 50/50 across
                        // their shared edge. Desert is layer 0.
                        float wDesert = RegionWeight(localX, worldZ, -1000f, 1000f, -1000f, 1000f);
                        float wForest = RegionWeight(localX, worldZ, -3000f, -1000f, -1000f, 1000f);
                        float wSavanna = RegionWeight(localX, worldZ, 1000f, 3000f, -1000f, 1000f);
                        float wJungle = RegionWeight(localX, worldZ, -1000f, 1000f, 1000f, 3000f);
                        float wWinter = RegionWeight(localX, worldZ, -3000f, -1000f, 1000f, 3000f);
                        // 2026-12-07 (build #211, Jesse): no frost on
                        // Mars — the winter region's white snow layer
                        // painted a 2000x2000 m white rect over the
                        // north-west of Mars (Snow_Mars.jpg is 100%
                        // near-white), so the winter weight is zeroed
                        // here at the source. The rect interior falls
                        // back to desert dust below (all other region
                        // weights are 0 there) and the feathered edges
                        // blend into the neighbouring rust _Mars
                        // layers. Terran/Vossk keep the winter layer.
                        if (world == WorldId.Mars)
                        {
                            wWinter = 0f;
                        }
                        float wMountains = RegionWeight(localX, worldZ, 1000f, 3000f, 1000f, 3000f);
                        float sum = wDesert + wForest + wSavanna + wJungle + wWinter + wMountains;
                        if (sum <= 0f)
                        {
                            // Far offshore (over 50 m from every rect):
                            // desert dust under the dirt, as before.
                            wDesert = 1f;
                            sum = 1f;
                        }
                        float inv = 1f / sum;
                        alphamap[z, x, 0] = wDesert * inv * ground;
                        alphamap[z, x, 1] = dirtWeight;
                        alphamap[z, x, 2] = wForest * inv * ground;
                        alphamap[z, x, 3] = wSavanna * inv * ground;
                        alphamap[z, x, 4] = wJungle * inv * ground;
                        alphamap[z, x, 5] = wWinter * inv * ground;
                        alphamap[z, x, 6] = wMountains * inv * ground;
                    }
                }
            }
            data.SetAlphamaps(0, 0, alphamap);
        }

        // 2026-12-13 (build 372 — Sol terrains like real life):
        // each Sol planet's seven ground colours. Layer order:
        // 0 base, 1 dirt/road, 2 alt, 3 alt2, 4 pale, 5
        // ice/pale2, 6 feature/rock. Colours are the planets'
        // real disc colours, slightly deepened so they read as
        // ground under the sunset/day lighting instead of
        // washing out. Static-initializer audit: plain literal
        // Color constructions returned from a method — no
        // static fields, no init-order dependence. The feature
        // centres/radii below are consts (compile-time).
        // Jupiter's Great Red Spot: a rust-red oval in the
        // south-east country, clear of every town pad
        // (nearest town centre > 1,000 m); the road dirt
        // weight still paints over it where roads cross.
        internal const float JupiterSpotX = 1400f;
        internal const float JupiterSpotZ = 1400f;
        internal const float JupiterSpotRadiusX = 650f;
        internal const float JupiterSpotRadiusZ = 380f;
        // Neptune's Great Dark Spot: a dark oval in the
        // north-west country, same clearance rule.
        internal const float NeptuneSpotX = -1300f;
        internal const float NeptuneSpotZ = 1200f;
        internal const float NeptuneSpotRadiusX = 520f;
        internal const float NeptuneSpotRadiusZ = 320f;
        // Pluto's heart (Sputnik Planitia): the pale nitrogen
        // heart in the north-east country.
        internal const float PlutoHeartX = 900f;
        internal const float PlutoHeartZ = 1500f;
        internal const float PlutoHeartRadiusX = 800f;
        internal const float PlutoHeartRadiusZ = 620f;

        private static Color[] SolGroundPalette(WorldId world)
        {
            switch (world)
            {
                case WorldId.Mercury:
                    // Grey regolith, dark plains, pale ejecta.
                    return new Color[]
                    {
                        new Color(0.44f, 0.42f, 0.40f), new Color(0.30f, 0.29f, 0.27f),
                        new Color(0.36f, 0.34f, 0.32f), new Color(0.50f, 0.47f, 0.43f),
                        new Color(0.62f, 0.60f, 0.56f), new Color(0.70f, 0.68f, 0.64f),
                        new Color(0.26f, 0.25f, 0.24f),
                    };
                case WorldId.Venus:
                    // Yellow-orange volcanic plains, sulphur pale.
                    return new Color[]
                    {
                        new Color(0.72f, 0.52f, 0.26f), new Color(0.42f, 0.29f, 0.15f),
                        new Color(0.58f, 0.40f, 0.20f), new Color(0.80f, 0.60f, 0.32f),
                        new Color(0.88f, 0.70f, 0.38f), new Color(0.92f, 0.80f, 0.55f),
                        new Color(0.46f, 0.30f, 0.16f),
                    };
                case WorldId.Jupiter:
                    // Cream zones, tan, rust belts, red spot.
                    return new Color[]
                    {
                        new Color(0.87f, 0.76f, 0.58f), new Color(0.55f, 0.40f, 0.26f),
                        new Color(0.68f, 0.42f, 0.24f), new Color(0.76f, 0.58f, 0.38f),
                        new Color(0.93f, 0.89f, 0.79f), new Color(0.90f, 0.82f, 0.66f),
                        new Color(0.74f, 0.32f, 0.17f),
                    };
                case WorldId.Saturn:
                    // Pale gold bands, low contrast.
                    return new Color[]
                    {
                        new Color(0.82f, 0.72f, 0.50f), new Color(0.56f, 0.46f, 0.30f),
                        new Color(0.72f, 0.60f, 0.38f), new Color(0.78f, 0.66f, 0.44f),
                        new Color(0.90f, 0.84f, 0.66f), new Color(0.86f, 0.78f, 0.58f),
                        new Color(0.64f, 0.52f, 0.34f),
                    };
                case WorldId.Uranus:
                    // Pale cyan ice, near-featureless.
                    return new Color[]
                    {
                        new Color(0.55f, 0.80f, 0.82f), new Color(0.30f, 0.52f, 0.56f),
                        new Color(0.45f, 0.72f, 0.76f), new Color(0.62f, 0.85f, 0.86f),
                        new Color(0.75f, 0.92f, 0.93f), new Color(0.88f, 0.97f, 0.98f),
                        new Color(0.36f, 0.60f, 0.64f),
                    };
                case WorldId.Neptune:
                    // Deep blue, white cirrus streaks, dark spot.
                    return new Color[]
                    {
                        new Color(0.10f, 0.24f, 0.62f), new Color(0.06f, 0.14f, 0.38f),
                        new Color(0.14f, 0.32f, 0.72f), new Color(0.08f, 0.20f, 0.52f),
                        new Color(0.92f, 0.95f, 1.00f), new Color(0.45f, 0.62f, 0.92f),
                        new Color(0.04f, 0.08f, 0.30f),
                    };
                default: // Pluto
                    // Pale icy plains, bright heart, dark tholin.
                    return new Color[]
                    {
                        new Color(0.68f, 0.66f, 0.62f), new Color(0.44f, 0.42f, 0.40f),
                        new Color(0.56f, 0.52f, 0.48f), new Color(0.74f, 0.70f, 0.64f),
                        new Color(0.92f, 0.90f, 0.84f), new Color(0.96f, 0.95f, 0.92f),
                        new Color(0.48f, 0.36f, 0.28f),
                    };
            }
        }

        // Build 372: one Sol pixel's ground weights (layers
        // 0,2,3,4,5,6; layer 1 is the dirt/road weight, set
        // by the caller). Weights are normalised to sum to 1.
        private static void SolSplatWeights(float x, float z, WorldId world, float[] w)
        {
            for (int i = 0; i < 7; i++)
            {
                w[i] = 0f;
            }
            float n = ValueNoise(x, z, 160f);
            float nFine = ValueNoise(x, z, 48f);
            switch (world)
            {
                case WorldId.Mercury:
                {
                    w[0] = 0.55f;
                    w[2] = SmoothStep(0.52f, 0.75f, n) * 0.55f;
                    w[3] = SmoothStep(0.55f, 0.80f, 1f - n) * 0.40f;
                    w[5] = SmoothStep(0.78f, 0.92f, nFine) * 0.35f;
                    w[6] = SmoothStep(0.24f, 0.10f, nFine) * 0.40f;
                    // Pale ejecta blanket around each crater rim.
                    float ejecta = 0f;
                    for (int i = 0; i < MercuryCraterTable.Length; i += 3)
                    {
                        float dx = x - MercuryCraterTable[i];
                        float dz = z - MercuryCraterTable[i + 1];
                        float r = MercuryCraterTable[i + 2];
                        float range = 1.45f * r;
                        if (dx * dx + dz * dz > range * range)
                        {
                            continue;
                        }
                        float u = Mathf.Sqrt(dx * dx + dz * dz) / r;
                        float band = SmoothStep(0.75f, 1.0f, u)
                            * (1f - SmoothStep(1.05f, 1.45f, u));
                        ejecta = Mathf.Max(ejecta, band);
                    }
                    w[4] = ejecta * 0.85f;
                    break;
                }
                case WorldId.Venus:
                    w[0] = 0.55f;
                    w[2] = SmoothStep(0.50f, 0.75f, n) * 0.55f;
                    w[3] = SmoothStep(0.50f, 0.78f, 1f - n) * 0.45f;
                    w[4] = SmoothStep(0.68f, 0.88f, nFine) * 0.40f;
                    w[5] = SmoothStep(0.82f, 0.95f, n) * 0.35f;
                    w[6] = SmoothStep(0.22f, 0.10f, nFine) * 0.35f;
                    break;
                case WorldId.Jupiter:
                case WorldId.Saturn:
                {
                    // Bands share the height swell's phase (see
                    // SolHeight) so colour bands and relief bands
                    // line up. Jupiter: strong rust belts + white
                    // zones; Saturn: the same shapes at lower
                    // contrast (palette) and wider spacing.
                    bool jupiter = world == WorldId.Jupiter;
                    float band = 0.5f + 0.5f * Mathf.Sin(jupiter
                        ? z * 0.0042f + (ValueNoise(x, z, 500f) - 0.5f) * 2.4f
                        : z * 0.0030f + (ValueNoise(x, z, 600f) - 0.5f) * 1.8f);
                    w[0] = 0.45f;
                    w[2] = SmoothStep(0.38f, 0.16f, band) * (jupiter ? 0.85f : 0.55f);
                    w[3] = SmoothStep(0.45f, 0.65f, band)
                        * (1f - SmoothStep(0.72f, 0.88f, band)) * 0.55f;
                    w[4] = SmoothStep(0.76f, 0.92f, band) * (jupiter ? 0.80f : 0.55f);
                    w[5] = SmoothStep(0.70f, 0.90f, nFine) * 0.18f;
                    if (jupiter)
                    {
                        // The Great Red Spot: rust-red oval with
                        // a pale collar, painted over the bands.
                        float dx = (x - JupiterSpotX) / JupiterSpotRadiusX;
                        float dz = (z - JupiterSpotZ) / JupiterSpotRadiusZ;
                        float d = Mathf.Sqrt(dx * dx + dz * dz);
                        w[5] = Mathf.Max(w[5],
                            SmoothStep(0.95f, 1.08f, d)
                            * (1f - SmoothStep(1.12f, 1.30f, d)) * 0.9f);
                        w[6] = SmoothStep(1.0f, 0.72f, d) * 1.6f;
                    }
                    break;
                }
                case WorldId.Uranus:
                    // Near-featureless: broad, very subtle tonal
                    // drift only, like the real disc.
                    w[0] = 0.70f;
                    w[2] = SmoothStep(0.45f, 0.80f, ValueNoise(x, z, 700f)) * 0.35f;
                    w[3] = SmoothStep(0.45f, 0.80f, 1f - ValueNoise(x, z, 700f)) * 0.30f;
                    w[4] = SmoothStep(0.80f, 0.95f, n) * 0.20f;
                    break;
                case WorldId.Neptune:
                {
                    float band = 0.5f + 0.5f * Mathf.Sin(z * 0.0036f);
                    w[0] = 0.55f;
                    w[2] = SmoothStep(0.55f, 0.85f, band) * 0.45f;
                    w[3] = SmoothStep(0.45f, 0.15f, band) * 0.45f;
                    // White cirrus streaks, stretched east-west
                    // by the fast zonal winds.
                    float streak = ValueNoise(x * 0.18f, z, 55f);
                    w[4] = SmoothStep(0.70f, 0.86f, streak) * 0.85f;
                    w[5] = SmoothStep(0.62f, 0.82f, streak) * 0.35f;
                    // The Great Dark Spot over the streaks.
                    float dx = (x - NeptuneSpotX) / NeptuneSpotRadiusX;
                    float dz = (z - NeptuneSpotZ) / NeptuneSpotRadiusZ;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    w[6] = SmoothStep(1.0f, 0.70f, d) * 1.6f;
                    break;
                }
                default: // Pluto
                {
                    w[0] = 0.55f;
                    w[2] = SmoothStep(0.50f, 0.78f, n) * 0.45f;
                    w[3] = SmoothStep(0.50f, 0.78f, 1f - n) * 0.40f;
                    w[5] = SmoothStep(0.80f, 0.94f, nFine) * 0.30f;
                    // Dark tholin country + the western
                    // water-ice mountains read rocky (layer 6).
                    w[6] = SmoothStep(0.30f, 0.14f, n) * 0.45f
                        + SmoothStep(-900f, -1700f, x) * 0.55f;
                    // The heart: classic implicit heart curve
                    // (x^2+y^2-1)^3 - x^2 y^3 <= 0, lobes north,
                    // point south, feathered at the edge.
                    float hx = (x - PlutoHeartX) / PlutoHeartRadiusX;
                    float hz = (z - PlutoHeartZ) / PlutoHeartRadiusZ;
                    float heart = hx * hx + hz * hz - 1f;
                    float heartValue = heart * heart * heart - hx * hx * hz * hz * hz;
                    w[4] = SmoothStep(0.06f, -0.10f, heartValue) * 1.6f;
                    break;
                }
            }
            float sum = 0f;
            for (int i = 0; i < 7; i++)
            {
                sum += w[i];
            }
            if (sum <= 0f)
            {
                w[0] = 1f;
                return;
            }
            for (int i = 0; i < 7; i++)
            {
                w[i] /= sum;
            }
        }

        // 2026-12-15 (build #390 — Dune system): one Dune
        // planet's seven desert ground colours, derived from
        // its accent blended toward desert sand so even a grey
        // accent (Giedi Prime) or pale accent (Hagal) reads as
        // tinted sand, never snow or Terran biome green. Layer
        // order matches SolGroundPalette: 0 base sand, 1
        // dirt/road, 2 alt (trough), 3 pale sand, 4 crest,
        // 5 shadow/rock, 6 feature (deep accent).
        private static Color[] DuneGroundPalette(WorldId world)
        {
            Color accent = DuneData.AccentFor(world);
            Color sand = new Color(0.76f, 0.62f, 0.42f);
            Color baseSand = Color.Lerp(accent, sand, 0.45f);
            return new Color[]
            {
                baseSand,
                Color.Lerp(accent, new Color(0.30f, 0.22f, 0.14f), 0.55f),
                Color.Lerp(baseSand, Color.black, 0.22f),
                Color.Lerp(baseSand, new Color(0.92f, 0.82f, 0.62f), 0.45f),
                Color.Lerp(baseSand, Color.white, 0.38f),
                Color.Lerp(accent, new Color(0.22f, 0.18f, 0.16f), 0.45f),
                Color.Lerp(accent, Color.black, 0.28f),
            };
        }

        // Build #390: one Dune pixel's desert weights (layers
        // 0,2,3,4,5,6; layer 1 is the dirt/road weight, set by
        // the caller). The crest/trough bands share DuneHeight's
        // phase and warp so colour bands sit on the dune relief.
        // Weights are normalised to sum to 1.
        private static void DuneSplatWeights(float x, float z, WorldId world, float[] w)
        {
            for (int i = 0; i < 7; i++)
            {
                w[i] = 0f;
            }
            Color accent = DuneData.AccentFor(world);
            Color.RGBToHSV(accent, out float accentHue, out float accentSat, out float _);
            float phase = WorldData.GenericIndex(world) * 1.37f + accentHue * 6.28f;
            float warp = (ValueNoise(x, z, 420f) - 0.5f) * 3.0f;
            float band = 0.5f + 0.5f * Mathf.Sin((x * 0.55f + z) * 0.004f + phase + warp);
            float n = ValueNoise(x, z, 160f);
            float nFine = ValueNoise(x, z, 48f);
            w[0] = 0.50f;
            w[2] = SmoothStep(0.42f, 0.12f, band) * 0.55f;
            w[3] = SmoothStep(0.50f, 0.78f, n) * 0.40f;
            w[4] = SmoothStep(0.72f, 0.95f, band) * 0.65f;
            w[5] = SmoothStep(0.26f, 0.10f, nFine) * 0.40f;
            w[6] = SmoothStep(0.80f, 0.94f, 1f - n) * 0.35f;
            float sum = 0f;
            for (int i = 0; i < 7; i++)
            {
                sum += w[i];
            }
            if (sum <= 0f)
            {
                w[0] = 1f;
                return;
            }
            for (int i = 0; i < 7; i++)
            {
                w[i] /= sum;
            }
        }

        // Region splat weight: 1 inside the rect, feathering to 0
        // over 50 m outside it.
        private static float RegionWeight(float x, float z, float xMin, float xMax,
            float zMin, float zMax)
        {
            return 1f - SmoothStep(0f, 50f, DistanceToRect(x, z, xMin, xMax, zMin, zMax));
        }
    }
}
