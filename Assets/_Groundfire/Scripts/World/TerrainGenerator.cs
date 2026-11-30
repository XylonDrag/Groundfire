// Groundfire — runtime terrain (DESIGN.md §1, §13).
// One terrain, 2000x2000 m, 257x257 heightmap, 2-layer splatmap (512x512),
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
// the trench deepens to -10000 m and the ocean grows to the ground's
// 2000x2000 area. World heights live in [-10000, +50]; TerrainData
// stores them normalised against TerrainHeight 10100 with a -10030
// offset (terrain origin y = -10030). Land heights are unchanged by
// the range change (the normalisation is exact: (h+10030)/10100 *
// 10100 - 10030 = h); the 16-bit heightmap now resolves ~15 cm per
// step at this range (was ~1.7 cm) — invisible at driving scale, and
// the trench floor is the only place the extra range is spent.
using UnityEngine;

namespace Groundfire
{
    public class TerrainGenerator : MonoBehaviour
    {
        public static TerrainGenerator Instance { get; private set; }

        public const int HeightmapResolution = 257;
        public const float TerrainSize = 2000f;
        // 2026-11-29: 80 -> 1100 / 30 -> 1030 so the heightmap can
        // hold the ocean trench floor at -1000 m (see OceanCarve).
        // 2026-11-30 (Jesse): 1100 -> 10100 / 1030 -> 10030 so it
        // can hold the -10000 m trench floor. Heightmap step is now
        // 10100/65535 = 0.154 m (was 0.0168 m).
        public const float TerrainHeight = 10100f;
        public const float HeightOffset = 10030f;
        public const int SplatResolution = 512;

        private Terrain terrain;

        public Terrain TerrainComponent
        {
            get { return terrain; }
        }

        private void Awake()
        {
            Instance = this;
            Generate();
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
        public static float SampleHeight(float x, float z)
        {
            float h = LandHeight(x, z);
            h = OceanCarve(x, z, h);
            return h;
        }

        // Land height: everything except the ocean carve (raw hills,
        // town/road flattening, shore berm). OceanCarve calls this
        // for the shore height at (x, ShoreZ), so the beach ramp
        // starts from the bermed shore — NOT from the local height,
        // which can sit 16 m below the waterline and would drag the
        // beach (and the waterline) north of the shore with it.
        private static float LandHeight(float x, float z)
        {
            float h = RawHeight(x, z);
            h = FlattenNearTowns(x, z, h);
            h = FlattenNearRoads(x, z, h);
            h = ShoreBerm(x, z, h);
            return h;
        }

        // 2026-11-29: shore berm — in the 20 m band north of the
        // shoreline (z -700..-680) the land is raised to at least
        // +1.5 m, blended in over the band so there is no cliff at
        // its north edge. Without it the raw hills dip below the
        // waterline (-1 m) along ~40% of the shore (verified in
        // Python: 202/485 shore-band samples below -1 m), which
        // would put the waterline north of the shore and show the
        // water plane's edge. With the berm the beach ramp crosses
        // -1 m at about z -709..-713 everywhere, and the plane's
        // north edge (-705) stays tucked under the beach slope.
        private static float ShoreBerm(float x, float z, float h)
        {
            if (z < -700f || z > -680f)
            {
                return h;
            }
            // SmoothStep(-680, -700, z) is 1 at the shore (z -700,
            // full berm) and 0 at the band's north edge (z -680).
            float t = SmoothStep(-680f, -700f, z);
            return Mathf.Lerp(h, Mathf.Max(h, 1.5f), t);
        }

        // 2026-11-29: ocean carve (south of ShoreZ -700 only — land
        // is untouched north of it). Beach ramp 0 -> -8 m over
        // z -700..-730, gentle shelf -8 -> -25 m out to z -950,
        // then a trench down the centreline x -150 to the -10000 m
        // floor under the deep-water station (2026-11-30, Jesse:
        // ocean depth 10000 m): full trench depth within 20 m of
        // the centreline, blending out to the shelf at 45 m, fading
        // in over z -720..-760 so there is no cliff at the trench
        // mouth, and fading OUT over z -970..-1010 so the trench
        // closes just south of the station pad (the seabed south of
        // there is the -25 m shelf out to the ocean's -2700 edge).
        // The trench is steep by design — a near-vertical 10 km
        // shaft over a 230 m run (a marked descent route, not a
        // drivable slope; the DIVE button drops straight down it).
        // Verified in Python (ocean_work/verify_ocean.py): rig legs
        // sit on -17.3 m, beacons on the trench floor from the
        // shore mouth (+1 m) to -9133 m, pad ground -10000 m.
        private static float OceanCarve(float x, float z, float h)
        {
            if (z >= OceanBuilder.ShoreZ)
            {
                return h;
            }
            // Beach ramp: from the BERMED shore height at (x, -700)
            // down to -8 m over z -700..-730. (Starts from the shore
            // height, not the local height — see LandHeight.)
            float shoreH = LandHeight(x, OceanBuilder.ShoreZ);
            float t = Mathf.Clamp01((OceanBuilder.ShoreZ - z) / 30f);
            float shelf = Mathf.Lerp(shoreH, -8f, SmoothStep(0f, 1f, t));
            if (z <= -730f)
            {
                float u = Mathf.Clamp01((-730f - z) / 220f);
                shelf = -8f - 17f * u;
            }
            float v = Mathf.Clamp01((-720f - z) / 230f);
            float floor = -25f - 9975f * v;
            float w = 1f - SmoothStep(20f, 45f, Mathf.Abs(x - OceanBuilder.TrenchX));
            float zFade = SmoothStep(0f, 1f, Mathf.Clamp01((-720f - z) / 40f));
            w *= zFade;
            // 2026-11-30: the trench closes south of the station
            // pad (pad spans z -930..-970) — full depth to -970,
            // shelf by -1010, so the 10 km shaft does not run the
            // whole ocean south.
            float southFade = 1f - SmoothStep(970f, 1010f, -z);
            w *= southFade;
            return Mathf.Lerp(shelf, floor, w);
        }

        private static float RawHeight(float x, float z)
        {
            float hills = 10f * Mathf.Sin(x * 0.0035f) * Mathf.Cos(z * 0.004f)
                + 8f * Mathf.Sin(x * 0.0013f + z * 0.0021f + 1.7f)
                + 5f * Mathf.Sin((x + z) * 0.006f + 0.6f);
            float noise = ValueNoise(x, z, 120f) * 9f + ValueNoise(x, z, 45f) * 4f;
            return hills + noise - 6f;
        }

        private static float FlattenNearTowns(float x, float z, float h)
        {
            h = FlattenNearTown(x, z, h, WorldData.DusthavenPos);
            h = FlattenNearTown(x, z, h, WorldData.IronFlatsPos);
            h = FlattenNearTown(x, z, h, WorldData.RustportPos);
            return h;
        }

        private static float FlattenNearTown(float x, float z, float h, Vector3 townPos)
        {
            float dx = x - townPos.x;
            float dz = z - townPos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist >= WorldData.TownFlattenRadius)
            {
                return h;
            }
            // Fully flat within 60 m of the centre, blending out to 130 m.
            float t = 1f - SmoothStep(60f, WorldData.TownFlattenRadius, dist);
            return Mathf.Lerp(h, townPos.y, t);
        }

        private static float FlattenNearRoads(float x, float z, float h)
        {
            float dist;
            Vector2 nearest = RoadBuilder.NearestRoadPoint(new Vector2(x, z), out dist);
            if (dist >= 12f)
            {
                return h;
            }
            float t = 1f - SmoothStep(4f, 12f, dist);
            float roadHeight = RawHeight(nearest.x, nearest.y);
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

        private void Generate()
        {
            TerrainData data = new TerrainData();
            data.heightmapResolution = HeightmapResolution;
            data.size = new Vector3(TerrainSize, TerrainHeight, TerrainSize);
            data.baseMapResolution = SplatResolution;
            data.SetDetailResolution(SplatResolution, 8);

            float[,] heights = new float[HeightmapResolution, HeightmapResolution];
            for (int z = 0; z < HeightmapResolution; z++)
            {
                for (int x = 0; x < HeightmapResolution; x++)
                {
                    float worldX = (x / (float)(HeightmapResolution - 1)) * TerrainSize - TerrainSize * 0.5f;
                    float worldZ = (z / (float)(HeightmapResolution - 1)) * TerrainSize - TerrainSize * 0.5f;
                    float h = SampleHeight(worldX, worldZ);
                    heights[z, x] = Mathf.Clamp01((h + HeightOffset) / TerrainHeight);
                }
            }
            data.SetHeights(0, 0, heights);
            ApplySplatmap(data);

            GameObject terrainObject = new GameObject("Terrain");
            terrainObject.transform.SetParent(transform, false);
            // Terrain origin at (-1000, -30, -1000) so the terrain is centred
            // on the world origin and heights match SampleHeight exactly.
            terrainObject.transform.position = new Vector3(-TerrainSize * 0.5f, -HeightOffset, -TerrainSize * 0.5f);
            terrain = terrainObject.AddComponent<Terrain>();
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
            terrain.heightmapPixelError = 5f;
            terrain.basemapDistance = 500f;
            terrainObject.AddComponent<TerrainCollider>().terrainData = data;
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

        private void ApplySplatmap(TerrainData data)
        {
            // Two layers, colour only (no textures shipped — §13 budget).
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
            TerrainLayer dust = MakeColorLayer(new Color(0.20f, 0.17f, 0.16f));
            TerrainLayer dirt = MakeColorLayer(new Color(0.12f, 0.10f, 0.10f));
            data.terrainLayers = new TerrainLayer[] { dust, dirt };

            float[,,] alphamap = new float[SplatResolution, SplatResolution, 2];
            for (int z = 0; z < SplatResolution; z++)
            {
                for (int x = 0; x < SplatResolution; x++)
                {
                    float worldX = (x / (float)(SplatResolution - 1)) * TerrainSize - TerrainSize * 0.5f;
                    float worldZ = (z / (float)(SplatResolution - 1)) * TerrainSize - TerrainSize * 0.5f;
                    float roadDist = RoadBuilder.DistanceToRoad(new Vector3(worldX, 0f, worldZ));
                    float dirtWeight = 0.12f + ValueNoise(worldX, worldZ, 90f) * 0.18f;
                    if (roadDist < 12f)
                    {
                        dirtWeight = Mathf.Max(dirtWeight, 0.9f - roadDist * 0.05f);
                    }
                    dirtWeight = Mathf.Clamp01(dirtWeight);
                    alphamap[z, x, 0] = 1f - dirtWeight;
                    alphamap[z, x, 1] = dirtWeight;
                }
            }
            data.SetAlphamaps(0, 0, alphamap);
        }
    }
}
