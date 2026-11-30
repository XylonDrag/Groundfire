// Groundfire — ocean, bridge, oil rig, sky station, deep-water station
// (2026-11-29, Jesse: "Add an ocean to the game on the south side and
// have a bridge go over it with a road that leads to an oil rig like
// ocean station which acts as a garage" + sky station ~200 m up +
// underwater station ~1000 m down, all acting as garages).
//
// South is -Z (proven from the world data: Rustport sits at z +600,
// Dusthaven/IronFlats at z -600/-500, and the road loop runs
// Dusthaven -> IronFlats -> Rustport -> Dusthaven).
//
// Layout (all coordinates recorded here — the jump-gate/space agent
// needs the sky station's spot so the gate does not land on it):
//   ShoreZ -700 m: the shoreline. The ocean is everything south of it.
//   WaterY -1 m: the water surface.
//   Bridge approach road: the road loop at (0,-550) south to (0,-680)
//     (a RoadBuilder polyline, so it gets the full road treatment).
//   Bridge deck: (0,-680) -> (0,-830), 6 m wide, deck top +6 m,
//     ramping up from the approach road height at its north end.
//   Oil rig: deck 40 x 40 m centred (0,-850), top +6 m, on legs down
//     to the seabed; derrick on its own platform east of the deck
//     (kept off the deck so the hangar never clips it).
//   Sky station: platform disc radius 18 m centred (0, 200, 0) —
//     above open ground at the world centre, 600 m from the nearest
//     town (Rustport), clear of the ~120 m hero towers and of the
//     town NPC air orbits (12-25 m).
//   Deep-water station: pad 40 x 40 m centred (-150, -9998, -950),
//     on the floor of a trench that descends from the shore at
//     x = -150 (west of the bridge, so no bridge pier has to reach
//     a 10000 m trench floor). Guide beacons mark the trench route.
//   Trench: centreline x = -150, z -720 -> -950, half-width 45 m,
//     floor from -25 m down to -10000 m (2026-11-30, Jesse: ocean
//     depth 10000 m; the trench closes just south of the pad, over
//     z -970..-1010, and the seabed south of there is the -25 m
//     shelf out to the ocean's -2700 edge).
//   Ocean area = ground area (2026-11-30, Jesse): the ocean
//     covers x -1000..+1000, z -700..-2700 — 2000x2000 m, the
//     same 4 km² as the 2000x2000 ground (the water plane itself
//     is 2000x1995, its north edge tucked 5 m under the beach as
//     before; the seabed covers the full 2000 m). The playable
//     south edge is -2680 m (20 m inside the plane edge, the same
//     margin as the ground's ±980 clamp inside the ±1000 terrain).
//
// How the water works (2026-11-29: Jesse reversed the first brief —
// the ocean is ENTERABLE, the player can dive in it):
//   * The seabed is carved in TerrainGenerator.SampleHeight (pure
//     function): a shore berm (land raised to >= +1.5 m at the
//     shoreline, so the waterline sits south of it everywhere),
//     beach ramp at the shore, gentle seabed (-8 to -25 m),
//     and the trench to -10000 m. The terrain itself had to grow:
//     TerrainHeight 80 -> 10100, HeightOffset 30 -> 10030, so the
//     heightmap can hold -10000 m (normalised (h+10030)/10100).
//     The terrain mesh only covers z >= -1000, so the seabed south
//     of there (z -1000..-2700) is a separate mesh built here from
//     the same SampleHeight function (BuildSeabedExtension).
//   * The vehicle dives (VehicleController dive mode): driving into
//     water deep enough to submerge switches from ground-follow to
//     free movement through the water column (same stick-pitch
//     controls as flying, 40% top speed). Driving back up the beach
//     (seabed above the waterline) exits dive mode to ground mode.
//     FLY is disabled while submerged; flying into the water converts
//     to dive mode. Raiders/NPCs use the same controller, so they
//     dive too — but they have no pitch input, so they cruise at
//     their entry depth and chase in 2D (recorded, not a bug).
//   * Underwater look: dense dark-blue fog + dimmed ambient while the
//     camera is below the surface (LateUpdate override — it runs
//     after DayNightCycle's Update, so it wins while submerged and
//     the cycle's values stand again on exit). The water plane is
//     double-sided so it reads as the surface from below.
//   * The water plane is one quad, 2000 x 1995 m at y -1, URP Lit
//     deep blue, low metallic, high smoothness (sun glints for free),
//     with a subtle scrolling noise base map. 1 draw call. Its north
//     edge sits at z -705, tucked under the beach slope (the berm
//     keeps the beach there above -1 m — a -650 edge showed ponds
//     on land where the raw hills dip below the waterline).
//
// Garages (all three stations use the EXISTING garage path — no
// second garage system):
//   * Each station is a TownId (OilRig / SkyStation / WaterStation,
//     appended to the enum so old saves are unaffected) with a
//     GarageZone trigger on its deck/pad (radius via the GarageZone
//     Radius property). Driving/flying/diving into the zone shows the
//     usual "Tap INTERACT — Enter Garage" prompt; INTERACT opens the
//     same GarageUI with the same uniform roster and sections
//     (vehicles, repair, upgrades, refuel, missions, mods, trading).
//   * The deck/pad heights are honoured by the vehicle through
//     GroundHeight.At (deck rectangles win over SampleHeight), so a
//     vehicle lands on the sky pad / rig deck / water pad instead of
//     falling through to the terrain/seabed below it.
//   * Hangar: every station uses the SAME sci-fi hangar GLB as the
//     town garages (HangarView) — the hangar is placed at the live
//     vehicle, so the real world shows through its open side. The
//     outside view is therefore the location itself: the rig sees
//     the ocean + bridge, the sky station sees the sky + the world
//     below, the water station sees the trench + marine life (with
//     the underwater fog). Vista life is routed near each station so
//     something is always moving outside the doors (see
//     AmbientCreatures). HangarView tints its fill lights cool blue
//     at the water station (HangarEnvironment.Underwater — see
//     UpdateEnvironment below + HangarView.ApplyEnvironmentLighting).
//
// Costs: ocean plane 1 draw call; bridge deck + glow + rails ~4;
// rig ~10; sky station ~7; water station + beacons ~8; underwater
// fog override is 1 LateUpdate with a few property sets; water
// scroll is 1 material offset set per frame. No reflection probes,
// no extra lights (all glow is emissive, registered with the
// day/night glow system where it should brighten at night).
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// Ground height for the vehicle, decks included: the deck/pad
    /// rectangles in this file win over TerrainGenerator.SampleHeight,
    /// so a vehicle lands on the bridge deck, the rig deck, the sky
    /// pad or the water pad instead of falling through to the
    /// terrain/seabed below. Everything else is the terrain height.
    /// Used by VehicleController (ground follow, air follow, pitch /
    /// roll sampling, fly altitude) — NOT by terrain generation or
    /// town/road building, which must keep seeing terrain heights.
    /// </summary>
    public static class GroundHeight
    {
        public static float At(float x, float z)
        {
            float deckY;
            if (OceanBuilder.TryDeckHeight(x, z, out deckY))
            {
                return deckY;
            }
            return TerrainGenerator.SampleHeight(x, z);
        }
    }

    public class OceanBuilder : MonoBehaviour
    {
        // ------------------------------------------------------------------
        // Layout constants (see the file header for the map).
        // ------------------------------------------------------------------
        public const float ShoreZ = -700f;
        public const float WaterY = -1f;

        public const float BridgeDeckWidth = 6f;
        public const float BridgeDeckY = 6f;
        // Bridge deck centreline: approach road end -> rig deck edge.
        public static readonly Vector2 BridgeNorthEnd = new Vector2(0f, -680f);
        public static readonly Vector2 BridgeSouthEnd = new Vector2(0f, -830f);

        public static readonly Vector2 RigCentre = new Vector2(0f, -850f);
        public const float RigDeckHalfSize = 20f;
        public const float RigDeckY = 6f;

        public static readonly Vector3 SkyStationCentre = new Vector3(0f, 200f, 0f);
        public const float SkyPadRadius = 18f;

        public static readonly Vector3 WaterStationCentre = new Vector3(-150f, -10000f, -950f);
        public static readonly Vector2 WaterPadCentre = new Vector2(-150f, -950f);
        public const float WaterPadHalfSize = 20f;
        public const float WaterPadY = -9998f;

        // 2026-11-30 (Jesse): ocean area = ground area — the water
        // plane and seabed run to z -2700 (2000 m south of the -700
        // shore, matching the 2000 m ground). The playable south
        // edge is 20 m inside that (same margin as the ground's
        // ±980 clamp inside the ±1000 terrain); VehicleController
        // clamps the player there, WorldBounds warns 30 m before it.
        public const float OceanSouthEdge = -2700f;
        public const float OceanSouthLimit = -2680f;

        // Trench: centreline x, z range, half-width, floor depths.
        public const float TrenchX = -150f;
        public const float TrenchZNorth = -720f;
        public const float TrenchZSouth = -950f;
        public const float TrenchHalfWidth = 45f;

        // Height of the approach road where the bridge deck starts
        // (sampled once at build — the deck ramps from this to +6 m).
        private static float deckStartHeight = 6f;
        private static bool deckStartSampled;

        private static OceanBuilder instance;

        private Material waterMaterial;
        private float waterScrollU;
        private float waterScrollV;

        // Underwater fog (LateUpdate override — see the header).
        private static readonly Color UnderwaterFog = new Color(0.02f, 0.08f, 0.16f);
        private const float UnderwaterFogStart = 0f;
        private const float UnderwaterFogEnd = 55f;

        /// <summary>
        /// Creates the builder GameObject when the scene has none
        /// (same pattern as NpcSpawner.Ensure — the scene ships
        /// without one). Called from TerrainGenerator.Awake, after
        /// the terrain exists. Idempotent.
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("OceanBuilder");
            go.AddComponent<OceanBuilder>();
        }

        private void Awake()
        {
            instance = this;
            deckStartHeight = TerrainGenerator.SampleHeight(BridgeNorthEnd.x, BridgeNorthEnd.y);
            deckStartSampled = true;
            BuildWater();
            BuildSeabedExtension();
            BuildBridge();
            BuildRig();
            BuildSkyStation();
            BuildWaterStation();
            BuildGuideBeacons();
        }

        // ------------------------------------------------------------------
        // Deck heights (single source of truth for GroundHeight.At and
        // for the deck meshes below — both read the same functions).
        // ------------------------------------------------------------------

        /// <summary>Deck top height along the bridge at z (ramp then flat).</summary>
        public static float BridgeDeckHeightAt(float z)
        {
            float startH = deckStartSampled ? deckStartHeight : BridgeDeckY;
            // Ramp from the approach road height at z -680 up to +6 m
            // by z -700, flat +6 m from there to the rig deck.
            float t = Mathf.Clamp01((BridgeNorthEnd.y - z) / 20f);
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(startH, BridgeDeckY, t);
        }

        /// <summary>
        /// True when (x, z) is over a drivable deck/pad, with its top
        /// height in deckY. The bridge strip, rig deck, sky pad and
        /// water pad are all decks; everything else is terrain.
        /// </summary>
        public static bool TryDeckHeight(float x, float z, out float deckY)
        {
            // Bridge deck strip (a little past both ends so the joins
            // blend with the approach road and the rig deck).
            if (Mathf.Abs(x) <= BridgeDeckWidth * 0.5f + 0.2f
                && z <= BridgeNorthEnd.y + 2f && z >= BridgeSouthEnd.y - 2f)
            {
                deckY = BridgeDeckHeightAt(z);
                return true;
            }
            // Rig deck.
            if (Mathf.Abs(x - RigCentre.x) <= RigDeckHalfSize
                && Mathf.Abs(z - RigCentre.y) <= RigDeckHalfSize)
            {
                deckY = RigDeckY;
                return true;
            }
            // Sky pad (disc).
            float skyDx = x - SkyStationCentre.x;
            float skyDz = z - SkyStationCentre.z;
            if (skyDx * skyDx + skyDz * skyDz <= SkyPadRadius * SkyPadRadius)
            {
                deckY = SkyStationCentre.y;
                return true;
            }
            // Water station pad.
            if (Mathf.Abs(x - WaterPadCentre.x) <= WaterPadHalfSize
                && Mathf.Abs(z - WaterPadCentre.y) <= WaterPadHalfSize)
            {
                deckY = WaterPadY;
                return true;
            }
            deckY = 0f;
            return false;
        }

        /// <summary>
        /// True when the position is over a drivable deck/pad (2D).
        /// The vehicle controller's off-road check: decks count as
        /// road, so there is no x0.75 penalty on the bridge, the rig
        /// deck or either station pad.
        /// </summary>
        public static bool IsOnStructureDeck(Vector3 pos)
        {
            float deckY;
            return TryDeckHeight(pos.x, pos.z, out deckY);
        }

        /// <summary>
        /// True when the position is actually in the water: south of
        /// the shore AND below the surface. (A terrain hollow on land
        /// can sit below y -1 — the z check is what makes it ocean.)
        /// </summary>
        public static bool IsInOcean(Vector3 pos)
        {
            return pos.z < ShoreZ && pos.y < WaterY;
        }

        // ------------------------------------------------------------------
        // Hangar environment (per-location outside view — the hangar
        // GLB itself is the same everywhere, and the hangar is placed
        // at the live vehicle, so the real world shows through its
        // open side. The outside view is therefore the location
        // itself: the rig sees the ocean + bridge, the sky station
        // sees the sky + the world below, the water station sees the
        // trench + marine life (with the underwater fog). Vista life
        // is routed near each station so something is always moving
        // outside the doors (see AmbientCreatures).
        //
        // The environment flag lives on HangarView (the jump-gate /
        // space agent's HangarEnvironment enum — Ground / Sky /
        // Space / Underwater; do not redefine it). UpdateEnvironment
        // below sets Sky / Underwater by the same polling pattern
        // as the space agent's StationDockEnvironment; Space is the
        // space agent's, Ground is the towns' + rig's default.
        // HangarView tints its fill lights cool blue when the
        // environment is Underwater (see ApplyEnvironmentLighting).
        // ------------------------------------------------------------------

        // ------------------------------------------------------------------
        // Ocean water
        // ------------------------------------------------------------------
        private void BuildWater()
        {
            // One quad, 2000 x 1995 m at y -1: z -705 (tucked 5 m
            // under the beach slope — the bermed beach at -705 sits
            // at +0.8 m or higher everywhere, verified in Python,
            // so the plane's edge never shows) to z -2700 (the
            // ocean's south edge, 2000 m south of the -700 shore —
            // the same 4 km² as the 2000x2000 ground, 2026-11-30).
            // x -1000 to +1000.
            // (Was -650: the raw hills dip below -1 m along ~40%
            // of the shore, so a -650 edge showed ponds on land.)
            Mesh mesh = new Mesh();
            mesh.name = "Ocean";
            Vector3[] verts = new Vector3[]
            {
                new Vector3(-1000f, WaterY, -705f),
                new Vector3(1000f, WaterY, -705f),
                new Vector3(-1000f, WaterY, OceanSouthEdge),
                new Vector3(1000f, WaterY, OceanSouthEdge),
            };
            mesh.SetVertices(verts);
            mesh.SetTriangles(new int[] { 0, 2, 1, 1, 2, 3 }, 0);
            mesh.SetUVs(0, new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f),
            });
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            waterMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            waterMaterial.SetColor("_BaseColor", new Color(0.04f, 0.22f, 0.45f));
            waterMaterial.SetFloat("_Metallic", 0.1f);
            waterMaterial.SetFloat("_Smoothness", 0.85f);
            // Double-sided: the surface must read from below too
            // (the player dives under it).
            waterMaterial.SetInt("_Cull", 0);
            Texture2D noise = BuildNoiseTexture(64, 1337);
            waterMaterial.SetTexture("_BaseMap", noise);
            // Subtle tiling: each noise tile ~50 m, so the shimmer
            // reads as water texture, not a repeating pattern.
            waterMaterial.mainTextureScale = new Vector2(40f, 40f);

            GameObject go = new GameObject("Ocean");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = waterMaterial;
        }

        // 2026-11-30 (Jesse): ocean area = ground area. The terrain
        // mesh only covers z >= -1000, so the seabed south of there
        // (z -1000..-2700) is built here as a second mesh from the
        // same TerrainGenerator.SampleHeight pure function — the
        // trench closing over z -970..-1010 and the -25 m shelf
        // south of it come along for free. Grid at terrain density
        // (~7.8 m: 257 x 218 = ~56k verts, one draw call, the same
        // order as the terrain itself), so the trench walls read
        // correctly and the north edge meets the terrain's south
        // edge (the only seam is the heightmap's 0.15 m quantisation
        // at z -1000, invisible 10 km down in 55 m fog). Dark
        // blue-grey, near-black at depth — it is a floor to catch
        // the dive, not a vista.
        private void BuildSeabedExtension()
        {
            const int cols = 257;
            const int rows = 218;
            float stepX = 2000f / (cols - 1);
            float stepZ = (OceanSouthEdge - -1000f) / (rows - 1);
            Vector3[] verts = new Vector3[cols * rows];
            Vector2[] uvs = new Vector2[cols * rows];
            for (int r = 0; r < rows; r++)
            {
                float z = -1000f + stepZ * r;
                for (int c = 0; c < cols; c++)
                {
                    float x = -1000f + stepX * c;
                    int i = r * cols + c;
                    verts[i] = new Vector3(x, TerrainGenerator.SampleHeight(x, z), z);
                    uvs[i] = new Vector2((x + 1000f) / 2000f, (z + 2700f) / 1700f);
                }
            }
            int[] tris = new int[(cols - 1) * (rows - 1) * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = r * cols + c;
                    int b = a + 1;
                    int d = a + cols;
                    int e = d + 1;
                    // Winding faces +Y (up): z decreases as r grows,
                    // so (a, b, d) / (b, e, d) is the up-facing pair
                    // (the water quad above is double-sided and does
                    // not care; this mesh is single-sided).
                    tris[t++] = a;
                    tris[t++] = b;
                    tris[t++] = d;
                    tris[t++] = b;
                    tris[t++] = e;
                    tris[t++] = d;
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "OceanSeabedExtension";
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject("OceanSeabedExtension");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial =
                WorldMaterials.Get(new Color(0.08f, 0.10f, 0.13f), 0.05f, 0.4f);
        }

        private static Texture2D BuildNoiseTexture(int size, int seed)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(seed);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float v = 0.75f + (float)rng.NextDouble() * 0.25f;
                pixels[i] = new Color(v, v, v, 1f);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------------------
        // Bridge (deck + glow + guardrails + piers)
        // ------------------------------------------------------------------
        private void BuildBridge()
        {
            // Deck samples every 10 m from the approach road end to
            // the rig deck edge, Y from BridgeDeckHeightAt (ramp then
            // flat +6 m).
            List<Vector3> samples = new List<Vector3>();
            float length = BridgeNorthEnd.y - BridgeSouthEnd.y; // 150 m
            int steps = Mathf.RoundToInt(length / 10f);
            for (int i = 0; i <= steps; i++)
            {
                float z = BridgeNorthEnd.y - i * (length / steps);
                samples.Add(new Vector3(0f, BridgeDeckHeightAt(z), z));
            }
            BuildDeckRibbon(samples, BridgeDeckWidth, "BridgeDeck", WorldMaterials.RoadAsphalt);
            BuildDeckGlow(samples, BridgeDeckWidth);
            BuildDeckRails(samples, BridgeDeckWidth);
            BuildDeckSlab(samples, BridgeDeckWidth);
            BuildPiers(samples);
        }

        // Flat ribbon along explicit (x, y, z) samples — the deck is
        // NOT terrain-following (it holds its own height over the sea).
        private void BuildDeckRibbon(List<Vector3> samples, float width, string name, Material material)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            for (int i = 0; i < samples.Count; i++)
            {
                Vector3 p = samples[i];
                Vector3 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
                Vector3 prev = samples[Mathf.Max(i - 1, 0)];
                Vector3 dir = next - prev;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f)
                {
                    dir = Vector3.forward;
                }
                dir.Normalize();
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x) * (width * 0.5f);
                int baseIndex = verts.Count;
                verts.Add(p - perp);
                verts.Add(p + perp);
                uvs.Add(new Vector2(0f, i));
                uvs.Add(new Vector2(1f, i));
                if (i > 0)
                {
                    int prevBase = baseIndex - 2;
                    tris.Add(prevBase);
                    tris.Add(prevBase + 1);
                    tris.Add(baseIndex);
                    tris.Add(prevBase + 1);
                    tris.Add(baseIndex + 1);
                    tris.Add(baseIndex);
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        // Neon edge lines on the deck (same double-line recipe as the
        // road glow, at the deck height + 0.03 m).
        private void BuildDeckGlow(List<Vector3> samples, float width)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            List<Vector2> uvs = new List<Vector2>();
            float[] offsets = new float[]
            {
                -(width * 0.5f - 0.35f), width * 0.5f - 0.35f,
            };
            foreach (float offset in offsets)
            {
                for (int i = 0; i < samples.Count; i++)
                {
                    Vector3 p = samples[i];
                    Vector3 next = samples[Mathf.Min(i + 1, samples.Count - 1)];
                    Vector3 prev = samples[Mathf.Max(i - 1, 0)];
                    Vector3 dir = next - prev;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.0001f)
                    {
                        dir = Vector3.forward;
                    }
                    dir.Normalize();
                    Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                    Vector3 left = p + perp * (offset - 0.125f) + Vector3.up * 0.03f;
                    Vector3 right = p + perp * (offset + 0.125f) + Vector3.up * 0.03f;
                    int baseIndex = verts.Count;
                    verts.Add(left);
                    verts.Add(right);
                    uvs.Add(new Vector2(0f, i));
                    uvs.Add(new Vector2(1f, i));
                    if (i > 0)
                    {
                        int prevBase = baseIndex - 2;
                        tris.Add(prevBase);
                        tris.Add(prevBase + 1);
                        tris.Add(baseIndex);
                        tris.Add(prevBase + 1);
                        tris.Add(baseIndex + 1);
                        tris.Add(baseIndex);
                    }
                }
            }
            Mesh mesh = new Mesh();
            mesh.name = "BridgeDeckGlow";
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            GameObject go = new GameObject("BridgeDeckGlow");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.NeonBlue;
        }

        // Guardrails on the deck edges (vertical ribbons, 0.9 m tall,
        // both windings so they read from either side) + a neon strip
        // on the inner face.
        private void BuildDeckRails(List<Vector3> samples, float width)
        {
            List<Vector3> railVerts = new List<Vector3>();
            List<int> railTris = new List<int>();
            List<Vector2> railUvs = new List<Vector2>();
            List<Vector3> neonVerts = new List<Vector3>();
            List<int> neonTris = new List<int>();
            List<Vector2> neonUvs = new List<Vector2>();
            foreach (float side in new float[] { -(width * 0.5f - 0.2f), width * 0.5f - 0.2f })
            {
                for (int i = 1; i < samples.Count; i++)
                {
                    Vector3 a = samples[i - 1];
                    Vector3 b = samples[i];
                    Vector3 dir = b - a;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 0.0001f)
                    {
                        dir = Vector3.forward;
                    }
                    dir.Normalize();
                    Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                    Vector3 a0 = a + perp * side + Vector3.up * 0.3f;
                    Vector3 a1 = a + perp * side + Vector3.up * 1.1f;
                    Vector3 b0 = b + perp * side + Vector3.up * 0.3f;
                    Vector3 b1 = b + perp * side + Vector3.up * 1.1f;
                    AddWallQuad(railVerts, railTris, railUvs, a0, a1, b0, b1);
                    float nSide = side + (side > 0f ? -0.12f : 0.12f);
                    Vector3 na0 = a + perp * nSide + Vector3.up * 0.55f;
                    Vector3 na1 = a + perp * nSide + Vector3.up * 0.7f;
                    Vector3 nb0 = b + perp * nSide + Vector3.up * 0.55f;
                    Vector3 nb1 = b + perp * nSide + Vector3.up * 0.7f;
                    AddWallQuad(neonVerts, neonTris, neonUvs, na0, na1, nb0, nb1);
                }
            }
            Mesh railMesh = new Mesh();
            railMesh.name = "BridgeRails";
            railMesh.SetVertices(railVerts);
            railMesh.SetTriangles(railTris, 0);
            railMesh.SetUVs(0, railUvs);
            railMesh.RecalculateNormals();
            railMesh.RecalculateBounds();
            GameObject railObject = new GameObject("BridgeRails");
            railObject.transform.SetParent(transform, false);
            railObject.AddComponent<MeshFilter>().sharedMesh = railMesh;
            railObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.ArchSilver;
            Mesh neonMesh = new Mesh();
            neonMesh.name = "BridgeRailNeon";
            neonMesh.SetVertices(neonVerts);
            neonMesh.SetTriangles(neonTris, 0);
            neonMesh.SetUVs(0, neonUvs);
            neonMesh.RecalculateNormals();
            neonMesh.RecalculateBounds();
            GameObject neonObject = new GameObject("BridgeRailNeon");
            neonObject.transform.SetParent(transform, false);
            neonObject.AddComponent<MeshFilter>().sharedMesh = neonMesh;
            neonObject.AddComponent<MeshRenderer>().sharedMaterial = WorldMaterials.NeonBlue;
        }

        // Deck slab: one box per 10 m segment, 0.8 m thick under the
        // ribbon, so the deck reads as a solid structure from the
        // side and from the water — not a paper strip.
        private void BuildDeckSlab(List<Vector3> samples, float width)
        {
            List<Matrix4x4> boxes = new List<Matrix4x4>();
            for (int i = 1; i < samples.Count; i++)
            {
                Vector3 a = samples[i - 1];
                Vector3 b = samples[i];
                Vector3 mid = (a + b) * 0.5f;
                float len = Vector3.Distance(a, b);
                boxes.Add(Matrix4x4.TRS(
                    new Vector3(mid.x, mid.y - 0.45f, mid.z),
                    Quaternion.identity, new Vector3(width, 0.8f, len + 0.2f)));
            }
            PropMeshUtil.CreateCombined("BridgeSlab", transform, PropMeshUtil.Cube,
                boxes, WorldMaterials.Get(new Color(0.32f, 0.34f, 0.38f), 0.3f, 0.6f), false);
        }

        // Support piers: cylinders from the seabed up to the slab
        // underside, every ~25 m. The seabed under the bridge is the
        // gentle -8..-25 m shelf (the trench is at x -150, clear of
        // the bridge), so piers are 15-30 m tall.
        private void BuildPiers(List<Vector3> samples)
        {
            List<Matrix4x4> piers = new List<Matrix4x4>();
            for (int i = 2; i < samples.Count - 1; i += 2)
            {
                Vector3 p = samples[i];
                if (p.z > -710f)
                {
                    continue; // Still over the beach — no pier needed.
                }
                float seabed = TerrainGenerator.SampleHeight(p.x, p.z);
                float top = p.y - 0.8f;
                float height = top - seabed;
                if (height < 2f)
                {
                    continue;
                }
                piers.Add(Matrix4x4.TRS(
                    new Vector3(p.x, seabed + height * 0.5f, p.z),
                    Quaternion.identity, new Vector3(2.4f, height, 2.4f)));
            }
            PropMeshUtil.CreateCombined("BridgePiers", transform, PropMeshUtil.Cylinder,
                piers, WorldMaterials.Get(new Color(0.32f, 0.34f, 0.38f), 0.3f, 0.6f), false);
        }

        // One vertical quad (a0-a1-b1-b0) with both windings (same
        // recipe as RoadBuilder.AddWallQuad — duplicated here so the
        // bridge does not depend on RoadBuilder internals).
        private static void AddWallQuad(List<Vector3> verts, List<int> tris, List<Vector2> uvs,
            Vector3 a0, Vector3 a1, Vector3 b0, Vector3 b1)
        {
            int baseIndex = verts.Count;
            verts.Add(a0);
            verts.Add(a1);
            verts.Add(b0);
            verts.Add(b1);
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(1f, 1f));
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

        // ------------------------------------------------------------------
        // Oil rig
        // ------------------------------------------------------------------
        private void BuildRig()
        {
            GameObject rigRoot = new GameObject("OilRig");
            rigRoot.transform.SetParent(transform, false);

            // Deck slab 40 x 40 m, top at +6 m.
            List<Matrix4x4> deck = new List<Matrix4x4>();
            deck.Add(Matrix4x4.TRS(
                new Vector3(RigCentre.x, RigDeckY - 1.5f, RigCentre.y),
                Quaternion.identity, new Vector3(40f, 3f, 40f)));
            PropMeshUtil.CreateCombined("RigDeck", rigRoot.transform, PropMeshUtil.Cube,
                deck, WorldMaterials.Get(new Color(0.25f, 0.27f, 0.31f), 0.4f, 0.6f), false);

            // Legs: 4 cylinders at the deck corners, down to the seabed.
            List<Matrix4x4> legs = new List<Matrix4x4>();
            foreach (float sx in new float[] { -16f, 16f })
            {
                foreach (float sz in new float[] { -16f, 16f })
                {
                    float lx = RigCentre.x + sx;
                    float lz = RigCentre.y + sz;
                    float seabed = TerrainGenerator.SampleHeight(lx, lz);
                    float top = RigDeckY - 3f;
                    float height = top - seabed;
                    legs.Add(Matrix4x4.TRS(
                        new Vector3(lx, seabed + height * 0.5f, lz),
                        Quaternion.identity, new Vector3(3f, height, 3f)));
                }
            }
            PropMeshUtil.CreateCombined("RigLegs", rigRoot.transform, PropMeshUtil.Cylinder,
                legs, WorldMaterials.Get(new Color(0.30f, 0.32f, 0.36f), 0.5f, 0.5f), false);

            // Derrick on its own platform east of the deck (kept off
            // the deck so the hangar view never clips it): stacked
            // boxes 30 m tall + an emissive flare at the top.
            // Platform 10 x 10 m on two legs, centred (28, -850).
            float platX = RigCentre.x + 28f;
            float platZ = RigCentre.y;
            float platSeabed = TerrainGenerator.SampleHeight(platX, platZ);
            List<Matrix4x4> plat = new List<Matrix4x4>();
            plat.Add(Matrix4x4.TRS(new Vector3(platX, RigDeckY - 1f, platZ),
                Quaternion.identity, new Vector3(10f, 2f, 10f)));
            PropMeshUtil.CreateCombined("RigDerrickPlatform", rigRoot.transform, PropMeshUtil.Cube,
                plat, WorldMaterials.Get(new Color(0.25f, 0.27f, 0.31f), 0.4f, 0.6f), false);
            List<Matrix4x4> platLegs = new List<Matrix4x4>();
            foreach (float s in new float[] { -3f, 3f })
            {
                float top = RigDeckY - 2f;
                float height = top - platSeabed;
                platLegs.Add(Matrix4x4.TRS(
                    new Vector3(platX + s, platSeabed + height * 0.5f, platZ),
                    Quaternion.identity, new Vector3(2f, height, 2f)));
            }
            PropMeshUtil.CreateCombined("RigDerrickLegs", rigRoot.transform, PropMeshUtil.Cylinder,
                platLegs, WorldMaterials.Get(new Color(0.30f, 0.32f, 0.36f), 0.5f, 0.5f), false);
            List<Matrix4x4> derrick = new List<Matrix4x4>();
            derrick.Add(Matrix4x4.TRS(new Vector3(platX, RigDeckY + 6f, platZ),
                Quaternion.identity, new Vector3(8f, 12f, 8f)));
            derrick.Add(Matrix4x4.TRS(new Vector3(platX, RigDeckY + 17f, platZ),
                Quaternion.identity, new Vector3(5f, 10f, 5f)));
            derrick.Add(Matrix4x4.TRS(new Vector3(platX, RigDeckY + 26f, platZ),
                Quaternion.identity, new Vector3(3f, 8f, 3f)));
            PropMeshUtil.CreateCombined("RigDerrick", rigRoot.transform, PropMeshUtil.Cube,
                derrick, WorldMaterials.Get(new Color(0.35f, 0.30f, 0.25f), 0.6f, 0.4f), false);
            // Flare: emissive orange cone + sphere at the derrick top
            // (glow-registered, so it burns brighter at night).
            List<Matrix4x4> flare = new List<Matrix4x4>();
            flare.Add(Matrix4x4.TRS(new Vector3(platX, RigDeckY + 31.5f, platZ),
                Quaternion.identity, new Vector3(2f, 3f, 2f)));
            PropMeshUtil.CreateCombined("RigFlare", rigRoot.transform, PropMeshUtil.Cone,
                flare, WorldMaterials.GetEmissive(new Color(1f, 0.45f, 0.08f)), false);
            List<Matrix4x4> flareBall = new List<Matrix4x4>();
            flareBall.Add(Matrix4x4.TRS(new Vector3(platX, RigDeckY + 33.5f, platZ),
                Quaternion.identity, new Vector3(1.6f, 1.6f, 1.6f)));
            PropMeshUtil.CreateCombined("RigFlareBall", rigRoot.transform, PropMeshUtil.Sphere,
                flareBall, WorldMaterials.GetEmissive(new Color(1f, 0.6f, 0.15f)), false);

            // Crane: post + horizontal beam on the deck's south-east.
            List<Matrix4x4> crane = new List<Matrix4x4>();
            crane.Add(Matrix4x4.TRS(new Vector3(RigCentre.x + 14f, RigDeckY + 5f, RigCentre.y + 14f),
                Quaternion.identity, new Vector3(1.2f, 10f, 1.2f)));
            crane.Add(Matrix4x4.TRS(new Vector3(RigCentre.x + 8f, RigDeckY + 10.4f, RigCentre.y + 14f),
                Quaternion.Euler(0f, 0f, 0f), new Vector3(14f, 1f, 1f)));
            PropMeshUtil.CreateCombined("RigCrane", rigRoot.transform, PropMeshUtil.Cube,
                crane, WorldMaterials.Get(new Color(0.85f, 0.55f, 0.10f), 0.4f, 0.5f), false);

            // Deck buildings with warm lit windows.
            List<Matrix4x4> buildings = new List<Matrix4x4>();
            buildings.Add(Matrix4x4.TRS(new Vector3(RigCentre.x - 12f, RigDeckY + 2f, RigCentre.y - 12f),
                Quaternion.identity, new Vector3(8f, 4f, 6f)));
            buildings.Add(Matrix4x4.TRS(new Vector3(RigCentre.x - 12f, RigDeckY + 1.5f, RigCentre.y + 10f),
                Quaternion.identity, new Vector3(6f, 3f, 5f)));
            PropMeshUtil.CreateCombined("RigBuildings", rigRoot.transform, PropMeshUtil.Cube,
                buildings, WorldMaterials.Get(new Color(0.55f, 0.58f, 0.62f), 0.3f, 0.5f), false);
            List<Matrix4x4> windows = new List<Matrix4x4>();
            windows.Add(Matrix4x4.TRS(new Vector3(RigCentre.x - 12f, RigDeckY + 2.5f, RigCentre.y - 8.9f),
                Quaternion.identity, new Vector3(6f, 1f, 0.2f)));
            windows.Add(Matrix4x4.TRS(new Vector3(RigCentre.x - 12f, RigDeckY + 2f, RigCentre.y + 12.6f),
                Quaternion.identity, new Vector3(4f, 0.8f, 0.2f)));
            PropMeshUtil.CreateCombined("RigWindows", rigRoot.transform, PropMeshUtil.Cube,
                windows, WorldMaterials.WarmWindow, false);

            // Perimeter neon + corner beacons (red, full-bright like
            // the aviation beacons — they stay lit day and night).
            List<Matrix4x4> neon = new List<Matrix4x4>();
            neon.Add(Matrix4x4.TRS(new Vector3(RigCentre.x, RigDeckY + 0.2f, RigCentre.y - 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            neon.Add(Matrix4x4.TRS(new Vector3(RigCentre.x, RigDeckY + 0.2f, RigCentre.y + 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            neon.Add(Matrix4x4.TRS(new Vector3(RigCentre.x - 19.8f, RigDeckY + 0.2f, RigCentre.y),
                Quaternion.identity, new Vector3(0.3f, 0.35f, 40f)));
            neon.Add(Matrix4x4.TRS(new Vector3(RigCentre.x + 19.8f, RigDeckY + 0.2f, RigCentre.y),
                Quaternion.identity, new Vector3(0.3f, 0.35f, 40f)));
            PropMeshUtil.CreateCombined("RigNeon", rigRoot.transform, PropMeshUtil.Cube,
                neon, WorldMaterials.NeonBlue, false);
            List<Matrix4x4> beacons = new List<Matrix4x4>();
            foreach (float sx in new float[] { -19f, 19f })
            {
                foreach (float sz in new float[] { -19f, 19f })
                {
                    beacons.Add(Matrix4x4.TRS(
                        new Vector3(RigCentre.x + sx, RigDeckY + 1f, RigCentre.y + sz),
                        Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f)));
                }
            }
            PropMeshUtil.CreateCombined("RigBeacons", rigRoot.transform, PropMeshUtil.Sphere,
                beacons, WorldMaterials.BeaconRed, false);

            // Garage trigger on the deck (same garage, same roster).
            CreateGarageZone(rigRoot.transform, TownId.OilRig,
                new Vector3(RigCentre.x, RigDeckY, RigCentre.y), 20f);
        }

        // ------------------------------------------------------------------
        // Sky station (~200 m)
        // ------------------------------------------------------------------
        private void BuildSkyStation()
        {
            GameObject skyRoot = new GameObject("SkyStation");
            skyRoot.transform.SetParent(transform, false);
            Vector3 c = SkyStationCentre;

            // Platform disc, 36 m across, 2 m thick, top at 200 m.
            List<Matrix4x4> disc = new List<Matrix4x4>();
            disc.Add(Matrix4x4.TRS(new Vector3(c.x, c.y - 1f, c.z),
                Quaternion.identity, new Vector3(SkyPadRadius * 2f, 2f, SkyPadRadius * 2f)));
            PropMeshUtil.CreateCombined("SkyPlatform", skyRoot.transform, PropMeshUtil.Cylinder,
                disc, WorldMaterials.Get(new Color(0.55f, 0.58f, 0.62f), 0.4f, 0.6f), false);

            // Neon rim ring (thin cylinder, slightly wider than the disc).
            List<Matrix4x4> rim = new List<Matrix4x4>();
            rim.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 0.1f, c.z),
                Quaternion.identity, new Vector3(SkyPadRadius * 2f + 0.6f, 0.4f, SkyPadRadius * 2f + 0.6f)));
            PropMeshUtil.CreateCombined("SkyRim", skyRoot.transform, PropMeshUtil.Cylinder,
                rim, WorldMaterials.NeonBlue, false);

            // Control tower at the north rim (kept low and at the rim
            // so the hangar view rarely clips it — phone-test watch
            // item, see the file header) + glass top.
            List<Matrix4x4> tower = new List<Matrix4x4>();
            tower.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 4f, c.z + 15f),
                Quaternion.identity, new Vector3(6f, 8f, 6f)));
            PropMeshUtil.CreateCombined("SkyTower", skyRoot.transform, PropMeshUtil.Cube,
                tower, WorldMaterials.Get(new Color(0.45f, 0.48f, 0.52f), 0.4f, 0.5f), false);
            List<Matrix4x4> towerGlass = new List<Matrix4x4>();
            towerGlass.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 8.6f, c.z + 15f),
                Quaternion.identity, new Vector3(6.4f, 1.4f, 6.4f)));
            PropMeshUtil.CreateCombined("SkyTowerGlass", skyRoot.transform, PropMeshUtil.Cube,
                towerGlass, WorldMaterials.GetEmissive(new Color(0.20f, 0.85f, 1f)), false);

            // Beacon mast at the south rim + red beacon + a faint
            // vertical beam so the station is findable from the ground.
            List<Matrix4x4> mast = new List<Matrix4x4>();
            mast.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 6f, c.z - 15f),
                Quaternion.identity, new Vector3(0.6f, 12f, 0.6f)));
            PropMeshUtil.CreateCombined("SkyMast", skyRoot.transform, PropMeshUtil.Cylinder,
                mast, WorldMaterials.ArchSilver, false);
            List<Matrix4x4> beacon = new List<Matrix4x4>();
            beacon.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 12.6f, c.z - 15f),
                Quaternion.identity, new Vector3(1.2f, 1.2f, 1.2f)));
            PropMeshUtil.CreateCombined("SkyBeacon", skyRoot.transform, PropMeshUtil.Sphere,
                beacon, WorldMaterials.BeaconRed, false);
            List<Matrix4x4> beam = new List<Matrix4x4>();
            beam.Add(Matrix4x4.TRS(new Vector3(c.x, c.y + 40f, c.z),
                Quaternion.identity, new Vector3(3f, 80f, 3f)));
            PropMeshUtil.CreateCombined("SkyBeam", skyRoot.transform, PropMeshUtil.Cylinder,
                beam, WorldMaterials.GetTransparentUnlit(new Color(0.25f, 0.6f, 1f, 0.10f)), false);

            // Perimeter lights around the rim.
            List<Matrix4x4> rimLights = new List<Matrix4x4>();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                rimLights.Add(Matrix4x4.TRS(
                    new Vector3(c.x + Mathf.Cos(a) * 17f, c.y + 0.5f, c.z + Mathf.Sin(a) * 17f),
                    Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f)));
            }
            PropMeshUtil.CreateCombined("SkyRimLights", skyRoot.transform, PropMeshUtil.Sphere,
                rimLights, WorldMaterials.NeonBlue, false);

            // Garage trigger on the pad (dock: fly into the pad zone
            // and INTERACT — same garage, same roster).
            CreateGarageZone(skyRoot.transform, TownId.SkyStation,
                new Vector3(c.x, c.y, c.z), 15f);
        }

        // ------------------------------------------------------------------
        // Deep-water station (~10000 m down, on the trench floor)
        // ------------------------------------------------------------------
        private void BuildWaterStation()
        {
            GameObject waterRoot = new GameObject("WaterStation");
            waterRoot.transform.SetParent(transform, false);
            Vector2 pc = WaterPadCentre;

            // Pad slab 40 x 40 m, top at -9998 m.
            List<Matrix4x4> pad = new List<Matrix4x4>();
            pad.Add(Matrix4x4.TRS(new Vector3(pc.x, WaterPadY - 1f, pc.y),
                Quaternion.identity, new Vector3(40f, 2f, 40f)));
            PropMeshUtil.CreateCombined("WaterPad", waterRoot.transform, PropMeshUtil.Cube,
                pad, WorldMaterials.Get(new Color(0.22f, 0.24f, 0.28f), 0.4f, 0.6f), false);

            // Habitat dome on the trench floor WEST of the pad (kept
            // off the pad so the hangar view never clips it) + a
            // walkway bridging the gap.
            Vector3 domeCentre = new Vector3(pc.x - 35f, WaterStationCentre.y, pc.y);
            List<Matrix4x4> dome = new List<Matrix4x4>();
            dome.Add(Matrix4x4.TRS(new Vector3(domeCentre.x, domeCentre.y + 1f, domeCentre.z),
                Quaternion.identity, new Vector3(18f, 9f, 18f)));
            PropMeshUtil.CreateCombined("WaterDome", waterRoot.transform, PropMeshUtil.Sphere,
                dome, WorldMaterials.Get(new Color(0.35f, 0.42f, 0.50f), 0.25f, 0.7f), false);
            List<Matrix4x4> domeWindows = new List<Matrix4x4>();
            domeWindows.Add(Matrix4x4.TRS(new Vector3(domeCentre.x, domeCentre.y + 3f, domeCentre.z + 8.6f),
                Quaternion.identity, new Vector3(10f, 1.2f, 0.3f)));
            PropMeshUtil.CreateCombined("WaterDomeWindows", waterRoot.transform, PropMeshUtil.Cube,
                domeWindows, WorldMaterials.WarmWindow, false);
            List<Matrix4x4> walkway = new List<Matrix4x4>();
            walkway.Add(Matrix4x4.TRS(new Vector3(pc.x - 26f, WaterPadY - 0.5f, pc.y),
                Quaternion.identity, new Vector3(12f, 1f, 4f)));
            PropMeshUtil.CreateCombined("WaterWalkway", waterRoot.transform, PropMeshUtil.Cube,
                walkway, WorldMaterials.Get(new Color(0.30f, 0.32f, 0.36f), 0.4f, 0.5f), false);

            // Dock tower on the pad's west edge + cyan beacon.
            List<Matrix4x4> tower = new List<Matrix4x4>();
            tower.Add(Matrix4x4.TRS(new Vector3(pc.x - 16f, WaterPadY + 6f, pc.y),
                Quaternion.identity, new Vector3(4f, 12f, 4f)));
            PropMeshUtil.CreateCombined("WaterTower", waterRoot.transform, PropMeshUtil.Cube,
                tower, WorldMaterials.Get(new Color(0.40f, 0.44f, 0.48f), 0.4f, 0.5f), false);
            List<Matrix4x4> towerBeacon = new List<Matrix4x4>();
            towerBeacon.Add(Matrix4x4.TRS(new Vector3(pc.x - 16f, WaterPadY + 12.6f, pc.y),
                Quaternion.identity, new Vector3(1.4f, 1.4f, 1.4f)));
            PropMeshUtil.CreateCombined("WaterTowerBeacon", waterRoot.transform, PropMeshUtil.Sphere,
                towerBeacon, WorldMaterials.GetEmissive(new Color(0.20f, 0.85f, 1f)), false);

            // Perimeter neon on the pad edge.
            List<Matrix4x4> neon = new List<Matrix4x4>();
            neon.Add(Matrix4x4.TRS(new Vector3(pc.x, WaterPadY + 0.2f, pc.y - 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            neon.Add(Matrix4x4.TRS(new Vector3(pc.x, WaterPadY + 0.2f, pc.y + 19.8f),
                Quaternion.identity, new Vector3(40f, 0.35f, 0.3f)));
            PropMeshUtil.CreateCombined("WaterPadNeon", waterRoot.transform, PropMeshUtil.Cube,
                neon, WorldMaterials.NeonBlue, false);

            // Garage trigger on the pad (dock: dive onto the pad and
            // INTERACT — same garage, same roster).
            CreateGarageZone(waterRoot.transform, TownId.WaterStation,
                new Vector3(pc.x, WaterPadY, pc.y), 15f);
        }

        // Guide beacons down the trench: emissive cyan spheres on
        // short posts along the centreline, from the shore mouth
        // (+1 m) to -9133 m — they follow the new 10 km floor via
        // SampleHeight, so no positions changed, only the depths.
        // HONEST LIMIT (2026-11-30): at 1000 m the beacons were
        // ~45 m apart, inside the 55 m underwater fog range, so the
        // next one was always visible from the last. At 10000 m
        // they are ~1100-2000 m apart vertically — far beyond fog
        // range — so they mark the trench LINE (waypoints on the
        // descent), not a visible chain. The kilometre markers
        // below are the descent reference instead: one glowing
        // sphere every 1000 m down the shaft at the station end
        // (x -138, z -950, 12 m east of the DIVE column so the
        // descending vehicle never passes through one), -1000 to
        // -9000 m. From any marker the next is 1000 m away — also
        // beyond fog range — so the descent is by the dive gauge
        // ("DIVING — N m") and the markers are confirmation when
        // they drift past, not a lit path.
        private void BuildGuideBeacons()
        {
            List<Matrix4x4> posts = new List<Matrix4x4>();
            List<Matrix4x4> lights = new List<Matrix4x4>();
            float[] zs = new float[] { -705f, -750f, -795f, -840f, -885f, -930f };
            for (int i = 0; i < zs.Length; i++)
            {
                float z = zs[i];
                float x = TrenchX + (i % 2 == 0 ? -10f : 10f);
                float floor = TerrainGenerator.SampleHeight(x, z);
                posts.Add(Matrix4x4.TRS(new Vector3(x, floor + 1.5f, z),
                    Quaternion.identity, new Vector3(0.4f, 3f, 0.4f)));
                lights.Add(Matrix4x4.TRS(new Vector3(x, floor + 3.4f, z),
                    Quaternion.identity, new Vector3(1.6f, 1.6f, 1.6f)));
            }
            // Kilometre markers down the station-end shaft.
            for (int km = 1; km <= 9; km++)
            {
                lights.Add(Matrix4x4.TRS(new Vector3(TrenchX + 12f, -1000f * km, TrenchZSouth),
                    Quaternion.identity, new Vector3(2f, 2f, 2f)));
            }
            PropMeshUtil.CreateCombined("TrenchBeaconPosts", transform, PropMeshUtil.Cylinder,
                posts, WorldMaterials.Get(new Color(0.30f, 0.32f, 0.36f), 0.5f, 0.5f), false);
            PropMeshUtil.CreateCombined("TrenchBeaconLights", transform, PropMeshUtil.Sphere,
                lights, WorldMaterials.GetEmissive(new Color(0.20f, 0.85f, 1f)), false);
        }

        // ------------------------------------------------------------------
        // Garage zones (same GarageZone trigger the towns use).
        // ------------------------------------------------------------------
        private static void CreateGarageZone(Transform parent, TownId town, Vector3 position, float radius)
        {
            GameObject zoneObject = new GameObject("GarageZone_" + town);
            zoneObject.transform.SetParent(parent, false);
            zoneObject.transform.position = position;
            GarageZone zone = zoneObject.AddComponent<GarageZone>();
            zone.Town = town;
            zone.Radius = radius;
        }

        // ------------------------------------------------------------------
        // Per-frame: water scroll + underwater fog override.
        // ------------------------------------------------------------------
        private void Update()
        {
            if (waterMaterial != null)
            {
                waterScrollU += Time.deltaTime * 0.006f;
                waterScrollV += Time.deltaTime * 0.003f;
                waterMaterial.mainTextureOffset = new Vector2(waterScrollU, waterScrollV);
            }
            UpdateEnvironment();
        }

        // Hangar environment (same polling pattern as the space
        // agent's StationDockEnvironment): near a station pad the
        // hangar environment follows the station; leaving it resets
        // to Ground. Only Sky / Underwater are owned here — Space is
        // the space agent's, Ground is the towns' + rig's default,
        // and the pollers never fight: each resets only the values
        // it sets, and the pads are hundreds of metres apart.
        private void UpdateEnvironment()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            Vector3 p = GameManager.Instance.PlayerVehicle.transform.position;
            if (Vector3.Distance(p, SkyStationCentre) <= WorldData.GarageRadius)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Sky);
            }
            else if (Vector3.Distance(p, new Vector3(WaterPadCentre.x, WaterPadY, WaterPadCentre.y)) <= WorldData.GarageRadius)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Underwater);
            }
            else if (HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Sky
                || HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Underwater)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
            }
        }

        private void LateUpdate()
        {
            // Underwater fog: LateUpdate runs after DayNightCycle's
            // Update, so this wins while the camera is submerged and
            // the cycle's values stand again the moment it surfaces
            // (fog colour + ambient are the cycle's again; the fog
            // distances are restored from the cycle's current
            // keyframed values — the cycle owns them now, so the
            // restore must read them instead of fixed constants,
            // or it would overwrite the per-phase distances every
            // frame).
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }
            if (cam.transform.position.y < WaterY)
            {
                RenderSettings.fogColor = UnderwaterFog;
                RenderSettings.fogStartDistance = UnderwaterFogStart;
                RenderSettings.fogEndDistance = UnderwaterFogEnd;
                RenderSettings.ambientSkyColor = new Color(0.02f, 0.06f, 0.12f);
                RenderSettings.ambientEquatorColor = new Color(0.02f, 0.05f, 0.10f);
                RenderSettings.ambientGroundColor = new Color(0.01f, 0.02f, 0.04f);
            }
            else
            {
                RenderSettings.fogStartDistance = DayNightCycle.CurrentFogStart;
                RenderSettings.fogEndDistance = DayNightCycle.CurrentFogEnd;
            }
        }
    }
}
