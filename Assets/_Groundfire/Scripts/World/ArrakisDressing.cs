// Groundfire — Arrakis dressing (build #392 / v384, Jesse).
//
// Queue item 384: "Arrakis dressing all over: harvester, wind
// trap, sand dunes (level with the ground), two sandworms.
// Atreides ornithopters are flying NPCs on Arrakis; harvesters
// are slow-moving desert NPCs." Plus Jesse 2026-12-15: Arrakis
// terrain across the whole map, no oceans, real desert (the
// terrain/ocean half lives in TerrainGenerator.ArrakisHeight +
// OceanBuilder's Arrakis land bands; this file is the dressing).
//
// Models (converted GLB -> OBJ + diffuse atlas in Resources/,
// credits in CreditsUI): WindTrap by Danylo Tyupa,
// SandwormSolodovnykov by solodovnykov — CC-BY-4.0
// Sketchfab, supplied by Jesse; Sandworm1984 supplied by Jesse
// (build #394: his repainted 1984 Dune sandworm — sandy body,
// painted mouth interior — replacing the Wavebe breaching
// mesh). The
// ornithopter / harvester NPCs reuse the garage vehicles
// (VehicleBuilder.BuildDisplayVehicle: visual only, no
// controller/collider — ambient NPCs, not combat targets).
//
// Placement is deterministic (seeded) and town/road-clear.
// Movers only update while the player is on Arrakis.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    public class ArrakisDressing : MonoBehaviour
    {
        private static bool s_built;
        // Build #407: always the live render offset (was cached
        // at build time — stale after an origin shift).
        private static float s_offsetX
        {
            get { return WorldData.WorldOffsetFor(WorldId.Arrakis); }
        }

        // The 8 Arrakis ground towns, local coords (Dune slot
        // template positions — same table TerrainGenerator
        // flattens around).
        private static readonly Vector3[] TownLocal = new Vector3[]
        {
            WorldData.DusthavenPos, WorldData.IronFlatsPos,
            WorldData.RustportPos, WorldData.TimberfallPos,
            WorldData.GoldfieldPos, WorldData.CanopyPos,
            WorldData.FrostholmPos, WorldData.StonepeakPos,
        };

        private class Mover
        {
            public Transform Root;
            public Vector3 Pos;        // local coords
            public float HeadingDeg;
            public float Speed;
            public float Phase;
            public float GroundSink;   // y offset vs SampleHeight
            public float BobAmp;
            public float BobRate;
            public float PitchAmp;
            public bool SlopeAlign;    // harvesters
            // Sandworm base seating (Jesse 2026-12-15: base
            // level with the ground, no floating slab).
            public bool SeatToGround;
            public float Length;       // sandworm length, m
            public float BodyWidth;    // scaled width, m
            public float BodyHeight;   // scaled height, m
            public int SeatTick;       // staggered seat sampling
            public bool SeatCached;
            public float CachedY;
            public float CachedPitch;
            public float CachedRoll;
            public float SampleHalfX;  // footprint sample extent
            public float SampleHalfZ;
            public float SeatSink;     // below lowest terrain
            public float SeatY;
            // Territory anchor (build #398): each sandworm
            // roams around its dispersed start instead of
            // wandering the whole map / funnelling through
            // the town centre.
            public float HomeX;
            public float HomeZ;
            public float RoamRadius;
            public float HomeSign; // return-path tangent side
            public float SeatPitch;
            public float SeatRoll;
            public bool SeatInit;
            // Build #402: floating length label ("450 m"),
            // one per sandworm, both meshes.
            public Text LengthLabel;
            public float LabelAlpha = -1f;
            public Vector3 Target;     // local, harvesters
            public bool HasTarget;
            // Ornithopter orbit
            public bool Orbit;
            public Vector3 OrbitCentre; // local
            public float OrbitRadius;
            public float OrbitAngle;
            public float OrbitAlt;
            public float OrbitDir;
            public float OrbitY;
            public bool OrbitInit;
        }

        private readonly List<Mover> movers = new List<Mover>();
        private System.Random rng;

        // Yellow-gold lightning (Jesse, 2026-12-17, build
        // #395): bolts come from the sky and touch down where
        // the sandworms are. One pooled strike at a time
        // (glow + core + two branches, one flash light),
        // nearest live sandworm to the player every 10 s
        // (Jesse, 2026-12-17; was 15 s, before that 30 s
        // round-robin — strikes landed kilometres away,
        // thin and 0.5 s, so he never saw one). Bolt width,
        // halo and flash scale with distance to the player
        // so strikes read from far away without looking
        // absurd up close. Visual only: no damage, no sound.
        private const float LightningIntervalSeconds = 10f;
        private LineRenderer lightningHalo;
        private LineRenderer lightningGlow;
        private LineRenderer lightningCore;
        private LineRenderer lightningBranchA;
        private LineRenderer lightningBranchB;
        private Light lightningFlash;
        private Light lightningSkyFlash;
        private float lightningFlashIntensity;
        private float nextLightningTime;
        private float lightningStartTime;
        private bool lightningActive;
        private Mover lightningLastWorm;

        // Build #402 (Jesse, 2026-12-18): a label for each
        // sandworm showing how many metres long it is.
        // Pooled screen-space Texts (one per worm, built
        // once, repositioned per frame — the HUD station-
        // marker / NpcHealthBars pattern) on their own
        // overlay canvas at sortingOrder 9, UNDER the HUD
        // (10), so a label never covers a button and never
        // intercepts a touch (raycastTarget false, no
        // GraphicRaycaster). On-screen only — no edge
        // clamp, so the 36 labels never pile up on the
        // screen edge. Shown to the ground far plane
        // (3000 m), fading out over 2400-3000 m; the text
        // is the worm's actual spawned Length, the same
        // value that scales the mesh.
        private const float WormLabelMaxDistance = 3000f;
        private const float WormLabelFadeStart = 2400f;
        private GameObject wormLabelCanvasObj;
        private Canvas wormLabelCanvas;
        private Camera wormLabelCamera;
        private static readonly Color WormLabelColour =
            new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color LightningGold =
            new Color(1.00f, 0.72f, 0.08f, 0.95f);
        private static readonly Color LightningCoreColour =
            new Color(1.00f, 0.92f, 0.40f, 1.00f);

        public static void EnsureBuilt(WorldId world)
        {
            if (world != WorldId.Arrakis || s_built)
            {
                return;
            }
            GameObject go = new GameObject("ArrakisDressing");
            ArrakisDressing dressing = go.AddComponent<ArrakisDressing>();
            dressing.Build(go.transform);
            s_built = true;
            Debug.Log("[ArrakisDressing] Arrakis dressing built (wind traps, sandworms, ornithopter + harvester NPCs).");
        }

        private float GroundY(float localX, float localZ)
        {
            return TerrainGenerator.SampleHeight(localX + s_offsetX, localZ);
        }

        private bool ClearOfTowns(float x, float z, float dist)
        {
            for (int i = 0; i < TownLocal.Length; i++)
            {
                float dx = x - TownLocal[i].x;
                float dz = z - TownLocal[i].z;
                if (dx * dx + dz * dz < dist * dist)
                {
                    return false;
                }
            }
            return true;
        }

        private bool ClearOfRoads(float x, float z, float dist)
        {
            if (x < WorldData.LandMinX || x > WorldData.LandMaxX
                || z < WorldData.LandMinZ || z > WorldData.LandMaxZ)
            {
                return true; // roads only exist in the land rect
            }
            float d;
            RoadBuilder.NearestRoadPoint(new Vector2(x, z), out d);
            return d >= dist;
        }

        private static Material ModelMaterial(string resource)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            Material mat = new Material(shader);
            Texture2D diffuse = Resources.Load<Texture2D>(resource + "/diffuse");
            if (diffuse != null)
            {
                mat.SetTexture("_BaseMap", diffuse);
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            // Sandworm skin/sand is rough (source metallic 0,
            // roughness ~0.64+); 0.35 read as dark chrome.
            mat.SetFloat("_Smoothness",
                resource.StartsWith("Sandworm") ? 0.08f : 0.35f);
            // Source materials are double-sided (Sketchfab);
            // keep both faces so thin sheets never hole.
            mat.SetFloat("_Cull", 0f);
            return mat;
        }

        private GameObject SpawnModel(Transform parent, string resource,
            string name, Vector3 localPos, float yawDeg, float scale)
        {
            return SpawnModel(parent, resource, name, localPos,
                yawDeg, Vector3.one * scale, false);
        }

        private GameObject SpawnModel(Transform parent, string resource,
            string name, Vector3 localPos, float yawDeg,
            Vector3 scale, bool neverOcclusionCull)
        {
            Mesh mesh = Resources.Load<Mesh>(resource + "/" + resource);
            if (mesh == null)
            {
                Debug.LogError("[ArrakisDressing] Mesh not found at Resources/"
                    + resource + "/" + resource + " — skipped " + name + ".");
                return null;
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(
                localPos.x + s_offsetX, localPos.y, localPos.z);
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer =
                go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ModelMaterial(resource);
            if (neverOcclusionCull)
            {
                // Build #399: a 450 m worm's centre is often
                // off-screen while its body is in view; never
                // let occlusion culling hide it. Frustum
                // bounds come from the scaled mesh bounds.
                renderer.allowOcclusionWhenDynamic = false;
            }
            return go;
        }

        private void Build(Transform parent)
        {
            rng = new System.Random(392384);
            BuildWindTraps(parent);
            BuildSandworms(parent);
            BuildWormLengthLabels(parent);
            BuildOrnithopters(parent);
            BuildHarvesters(parent);
            BuildLightning(parent);
        }

        // Wind traps: one outside every town (facing it) plus
        // scattered desert traps. Model is 1.34 x 1.22 x 2.0;
        // scaled to ~26 m tall (footprint ~29 x 43 m).
        private void BuildWindTraps(Transform parent)
        {
            const float scale = 21.3f;
            for (int i = 0; i < TownLocal.Length; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = 300f + (float)rng.NextDouble() * 140f;
                float x = TownLocal[i].x + Mathf.Cos(ang) * dist;
                float z = TownLocal[i].z + Mathf.Sin(ang) * dist;
                float yaw = Mathf.Atan2(TownLocal[i].x - x,
                    TownLocal[i].z - z) * Mathf.Rad2Deg;
                PlaceWindTrap(parent, x, z, yaw, scale, "WindTrapTown" + i);
            }
            int placed = 0;
            for (int tries = 0; tries < 400 && placed < 10; tries++)
            {
                float x = -4200f + (float)rng.NextDouble() * 8400f;
                float z = -2600f + (float)rng.NextDouble() * 7600f;
                if (!ClearOfTowns(x, z, 420f) || !ClearOfRoads(x, z, 90f))
                {
                    continue;
                }
                float yaw = (float)rng.NextDouble() * 360f;
                PlaceWindTrap(parent, x, z, yaw, scale,
                    "WindTrapDesert" + placed);
                placed++;
            }
        }

        private void PlaceWindTrap(Transform parent, float x, float z,
            float yaw, float scale, string name)
        {
            // Build #393 (500 m dunes): seat on the LOWEST
            // terrain point under the rotated footprint
            // (29 x 43 m) minus 1.5 m — centre seating floated
            // the downhill skirt metres clear on a dune face.
            float rad = yaw * Mathf.Deg2Rad;
            float sinY = Mathf.Sin(rad);
            float cosY = Mathf.Cos(rad);
            float y = float.MaxValue;
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    float ox = ix * 0.67f * scale;
                    float oz = iz * 1.0f * scale;
                    float gx = x + ox * cosY + oz * sinY;
                    float gz = z - ox * sinY + oz * cosY;
                    y = Mathf.Min(y, GroundY(gx, gz));
                }
            }
            y -= 1.5f;
            GameObject go = SpawnModel(parent, "WindTrap", name,
                new Vector3(x, y, z), yaw, scale);
            if (go == null)
            {
                return;
            }
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.61f, 0f);
            box.size = new Vector3(1.34f, 1.22f, 2.0f);
        }

        // Build #402 (Jesse, 2026-12-18): the square
        // SandDunePatch meshes are REMOVED — 56 flat pale
        // square patches (150-300 m) sat on the sculpted
        // dunes and read as square slabs in the background.
        // The sculpted ArrakisHeight terrain is the desert;
        // no patch spawn, collider, or label remains. The
        // unused Resources/SandDunePatch model + its credit
        // entry are deleted with this build.

        // Two sandworm kinds, eighteen of EACH mesh, 36
        // total, lengths 150-450 m (identical length set
        // per mesh). Build #403 (Jesse v394 test: "the
        // sandworms are all still spawning near the town
        // so they need to be spread out throughout the
        // entire map, with the bigger ones towards the
        // outside and the smaller ones towards the
        // center"): homes graded by normalised radius
        // from the map centre (0,1150). Build #406
        // (Jesse: "the entire area that used to be sea
        // that we had changed to land, the sandworms
        // are not spawning there at all"): Arrakis has
        // no ocean since #392 — the old ocean ring
        // (x+-9200, z-6900..9200) is dune land — but
        // every home still sat inside the old land
        // rect, so the former sea had no worms. Now
        // rn = sqrt((x/9200)^2 + ((z-1150)/8050)^2)
        // over the WHOLE map: centre 6 worms 150-205 m
        // and mid 6 worms 232-286 m unchanged in the
        // old land; the 24 perimeter worms 314-450 m
        // live in the former-sea ring on two ellipse
        // rings (inner rn 0.62: 314-368 m; outer
        // rn 0.88: 395-450 m, the four 450 m worms
        // toward the corners), every 15 degrees,
        // meshes alternating, all four bands and
        // corners covered. Every home is >=650 m from
        // every town centre (perimeter homes >3,100 m;
        // past the 620 m town-avoidance radius, so
        // steering never fights the anchor) and
        // >=500 m from the next home.
        // Territory anchors: roam 130/170/200 m
        // centre/mid/perimeter (build #404, cut from
        // 220/300 — overlapping territories bunched
        // neighbours together), soft home pull from
        // 0.65x, HARD leash clamp + worm-to-worm
        // separation steering/floor, so the grading
        // persists indefinitely and worms stay apart. Seating scales with
        // length (build #399 proportional rule below);
        // labels show each worm's Length. Lightning
        // targets the SeatToGround mover nearest the
        // player among all 36.
        private void BuildSandworms(Transform parent)
        {
            Vector2[] soloStarts = new Vector2[]
            {
                new Vector2(-750f, 1150f),
                new Vector2(-750f, 650f),
                new Vector2(-750f, 1700f),
                new Vector2(-1550f, 1150f),
                new Vector2(-1400f, 450f),
                new Vector2(-1100f, 2250f),
                // Build #406: former-sea ring homes,
                // lengths 314..450 m rising with rn.
                new Vector2(-5650f, 500f),
                new Vector2(5650f, 1800f),
                new Vector2(-2200f, -3450f),
                new Vector2(2200f, 5750f),
                new Vector2(3450f, -2800f),
                new Vector2(-3450f, 5100f),
                new Vector2(-1050f, -5850f),
                new Vector2(1050f, 8150f),
                new Vector2(-7500f, -1550f),
                new Vector2(7500f, 3850f),
                new Vector2(-6400f, 5450f),
                new Vector2(6400f, -3150f),
            };
            float[] soloHeadings = new float[]
                { 0f, 140f, 285f, 35f, 210f, 95f, 320f, 160f,
                  45f, 250f, 120f, 300f,
                  75f, 200f, 330f, 110f, 265f, 20f };
            float[] soloLengths = new float[]
                { 150f, 177f, 205f, 232f, 259f, 286f, 314f, 314f, 341f, 341f, 368f, 368f, 395f, 395f, 423f, 423f, 450f, 450f };
            for (int i = 0; i < soloStarts.Length; i++)
            {
                float x = soloStarts[i].x;
                float z = soloStarts[i].y;
                float len = soloLengths[i];
                // Raw mesh 632.8 long x 72.3 wide x 74.5 high,
                // head +Z. Build #399 (Jesse): overall scale
                // proportional at EVERY length 150-450 m,
                // not just length. The raw mesh is thin
                // (diameter ~0.12x length) and seating buried
                // most of that girth, so width/height scale
                // with length at a constant 1.6x girth factor:
                // diameter ~0.19x length at every size
                // (150 m -> ~28 m wide/high, 450 m -> ~82x85 m).
                float s = len / 632.8f;
                float girth = s * 1.6f;
                float bodyW = 72.3f * girth;
                float bodyH = 74.5f * girth;
                GameObject go = SpawnModel(parent, "SandwormSolodovnykov",
                    "SandwormGreat" + i, new Vector3(x, GroundY(x, z), z),
                    soloHeadings[i],
                    new Vector3(girth, girth, s), true);
                if (go != null)
                {
                    movers.Add(new Mover
                    {
                        Root = go.transform,
                        Pos = new Vector3(x, 0f, z),
                        HeadingDeg = soloHeadings[i],
                        Speed = 7f,
                        Phase = i * 2.1f,
                        GroundSink = -0.18f * bodyH,
                        BobAmp = 0.04f * bodyH,
                        BobRate = 0.35f,
                        PitchAmp = 3f,
                        SeatToGround = true,
                        Length = len,
                        BodyWidth = bodyW,
                        BodyHeight = bodyH,
                        SampleHalfX = 0.45f * bodyW,
                        SampleHalfZ = 0.475f * len,
                        SeatSink = 0.18f * bodyH,
                        HomeX = x,
                        HomeZ = z,
                        // Build #404 (Jesse v395: worms
                        // still bunched): roam cut to
                        // 130/170/200 m centre/mid/
                        // perimeter — homes are 400-700 m
                        // apart, so the old 220/300 m
                        // territories all overlapped and
                        // neighbours met on the shared
                        // boundary. Hard leash + separation
                        // in UpdateRoam/Update keep them
                        // apart; grading persists.
                        RoamRadius = len <= 205f ? 130f
                            : len <= 286f ? 170f : 200f,
                        HomeSign = i % 2 == 0 ? 1f : -1f,
                        SeatTick = i % 3,
                    });
                }
            }
            Vector2[] worm1984Starts = new Vector2[]
            {
                new Vector2(750f, 1150f),
                new Vector2(750f, 650f),
                new Vector2(750f, 1700f),
                new Vector2(1550f, 1150f),
                new Vector2(1400f, 450f),
                new Vector2(1100f, 2250f),
                // Build #406: former-sea ring homes,
                // lengths 314..450 m rising with rn.
                new Vector2(750f, -3800f),
                new Vector2(-750f, 6100f),
                new Vector2(5250f, -750f),
                new Vector2(-5250f, 3050f),
                new Vector2(4550f, 4200f),
                new Vector2(-4550f, -1900f),
                new Vector2(-8050f, 2050f),
                new Vector2(8050f, 250f),
                new Vector2(-3100f, 7700f),
                new Vector2(3100f, -5400f),
                new Vector2(4950f, 6750f),
                new Vector2(-4950f, -4450f),
            };
            float[] worm1984Headings = new float[]
                { 60f, 230f, 115f, 320f, 15f, 190f, 275f, 80f,
                  340f, 145f, 225f, 30f,
                  155f, 290f, 45f, 180f, 310f, 95f };
            float[] worm1984Lengths = new float[]
                { 150f, 177f, 205f, 232f, 259f, 286f, 314f, 314f, 341f, 341f, 368f, 368f, 395f, 395f, 423f, 423f, 450f, 450f };
            for (int i = 0; i < worm1984Starts.Length; i++)
            {
                float x = worm1984Starts[i].x;
                float z = worm1984Starts[i].y;
                float len = worm1984Lengths[i];
                // Raw mesh 2.006 long x 0.247 wide x 0.262
                // high, mouth/head +Z. Same build #399 rule:
                // overall proportional scale at every length,
                // constant 1.6x girth factor (diameter
                // ~0.20x length: 150 m -> ~30x31 m,
                // 450 m -> ~89x94 m).
                float s = len / 2.006f;
                float girth = s * 1.6f;
                float bodyW = 0.247f * girth;
                float bodyH = 0.262f * girth;
                GameObject go = SpawnModel(parent, "Sandworm1984",
                    "SandwormBreaching" + i, new Vector3(x, GroundY(x, z), z),
                    worm1984Headings[i],
                    new Vector3(girth, girth, s), true);
                if (go != null)
                {
                    movers.Add(new Mover
                    {
                        Root = go.transform,
                        Pos = new Vector3(x, 0f, z),
                        HeadingDeg = worm1984Headings[i],
                        Speed = 5f,
                        Phase = i * 3.7f,
                        GroundSink = -0.18f * bodyH,
                        BobAmp = 0.04f * bodyH,
                        BobRate = 0.22f,
                        PitchAmp = 2f,
                        SeatToGround = true,
                        Length = len,
                        BodyWidth = bodyW,
                        BodyHeight = bodyH,
                        SampleHalfX = 0.45f * bodyW,
                        SampleHalfZ = 0.475f * len,
                        SeatSink = 0.18f * bodyH,
                        HomeX = x,
                        HomeZ = z,
                        // Build #404 (Jesse v395: worms
                        // still bunched): roam cut to
                        // 130/170/200 m centre/mid/
                        // perimeter — homes are 400-700 m
                        // apart, so the old 220/300 m
                        // territories all overlapped and
                        // neighbours met on the shared
                        // boundary. Hard leash + separation
                        // in UpdateRoam/Update keep them
                        // apart; grading persists.
                        RoamRadius = len <= 205f ? 130f
                            : len <= 286f ? 170f : 200f,
                        HomeSign = i % 2 == 0 ? -1f : 1f,
                        SeatTick = (i + 1) % 3,
                    });
                }
            }
        }

        // Atreides ornithopters as flying NPCs: six patrolling
        // orbits over/near the towns, banked into the turn.
        private void BuildOrnithopters(Transform parent)
        {
            for (int i = 0; i < 6; i++)
            {
                GameObject go;
                try
                {
                    go = VehicleBuilder.BuildDisplayVehicle(
                        VehicleId.Ornithopter);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[ArrakisDressing] Ornithopter NPC "
                        + "build failed (skipped): " + e.Message);
                    return;
                }
                go.name = "NpcOrnithopter" + i;
                go.transform.SetParent(parent, false);
                Vector3 town = TownLocal[i % TownLocal.Length];
                movers.Add(new Mover
                {
                    Root = go.transform,
                    Orbit = true,
                    OrbitCentre = new Vector3(town.x, 0f, town.z),
                    OrbitRadius = 320f + (float)rng.NextDouble() * 420f,
                    OrbitAngle = (float)rng.NextDouble() * Mathf.PI * 2f,
                    OrbitAlt = 65f + (float)rng.NextDouble() * 80f,
                    OrbitDir = i % 2 == 0 ? 1f : -1f,
                    Speed = 26f + (float)rng.NextDouble() * 10f,
                    Phase = i * 1.3f,
                });
            }
        }

        // Harvesters as slow-moving desert NPCs: five crawling
        // between desert waypoints at 3.5 m/s, slope-aligned.
        private void BuildHarvesters(Transform parent)
        {
            for (int i = 0; i < 5; i++)
            {
                GameObject go;
                try
                {
                    go = VehicleBuilder.BuildDisplayVehicle(
                        VehicleId.DuneHarvester);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[ArrakisDressing] Harvester NPC "
                        + "build failed (skipped): " + e.Message);
                    return;
                }
                go.name = "NpcHarvester" + i;
                go.transform.SetParent(parent, false);
                Vector3 start = DesertPoint();
                movers.Add(new Mover
                {
                    Root = go.transform,
                    Pos = start,
                    HeadingDeg = (float)rng.NextDouble() * 360f,
                    Speed = 3.5f,
                    Phase = i * 0.9f,
                    GroundSink = 0f,
                    SlopeAlign = true,
                    Target = DesertPoint(),
                    HasTarget = true,
                });
            }
        }

        private Vector3 DesertPoint()
        {
            for (int tries = 0; tries < 200; tries++)
            {
                float x = -2600f + (float)rng.NextDouble() * 5200f;
                float z = -450f + (float)rng.NextDouble() * 3200f;
                if (!ClearOfTowns(x, z, 380f) || !ClearOfRoads(x, z, 70f))
                {
                    continue;
                }
                // Build #393: harvesters crawl the low/mid
                // country — reject waypoints on steep faces
                // (gradient > 0.45 over +-45 m) or above
                // 380 m, so a 36 m crawler is never routed
                // straight up a 500 m slip face.
                float gx = (GroundY(x + 45f, z) - GroundY(x - 45f, z)) / 90f;
                float gz = (GroundY(x, z + 45f) - GroundY(x, z - 45f)) / 90f;
                if (gx * gx + gz * gz > 0.45f * 0.45f
                    || GroundY(x, z) > 380f)
                {
                    continue;
                }
                return new Vector3(x, 0f, z);
            }
            return new Vector3(0f, 0f, 1200f);
        }

        private void Update()
        {
            if (GameManager.CurrentWorld != WorldId.Arrakis)
            {
                insideWorm = null;
                HideLightning();
                HideWormLengthLabels();
                return;
            }
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < movers.Count; i++)
            {
                Mover m = movers[i];
                if (m.Root == null)
                {
                    continue;
                }
                if (m.Orbit)
                {
                    UpdateOrbit(m, dt, t);
                }
                else
                {
                    UpdateRoam(m, dt, t);
                }
            }
            SeparateWorms();
            TickSandwormPlayer(dt);
            UpdateLightning(t);
            UpdateWormLengthLabels();
        }

        // Build #402: one "450 m" label per sandworm (both
        // meshes, all 36 incl. the very-outskirts worms),
        // built once from each mover's spawned Length.
        private void BuildWormLengthLabels(Transform parent)
        {
            wormLabelCanvasObj =
                new GameObject("SandwormLengthLabels");
            wormLabelCanvasObj.transform.SetParent(parent, false);
            wormLabelCanvas =
                wormLabelCanvasObj.AddComponent<Canvas>();
            wormLabelCanvas.renderMode =
                RenderMode.ScreenSpaceOverlay;
            wormLabelCanvas.sortingOrder = 9;
            CanvasScaler scaler = wormLabelCanvasObj
                .AddComponent<CanvasScaler>();
            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution =
                new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            Font font = Resources.GetBuiltinResource<Font>(
                "Arial.ttf");
            for (int i = 0; i < movers.Count; i++)
            {
                Mover m = movers[i];
                if (!m.SeatToGround)
                {
                    continue;
                }
                GameObject go = new GameObject(
                    "SandwormLengthLabel" + i);
                go.transform.SetParent(
                    wormLabelCanvasObj.transform, false);
                Text label = go.AddComponent<Text>();
                label.font = font;
                label.fontSize = 20;
                label.color = WormLabelColour;
                label.alignment = TextAnchor.MiddleCenter;
                label.text = Mathf.RoundToInt(m.Length)
                    .ToString("N0") + " m";
                label.raycastTarget = false;
                label.horizontalOverflow =
                    HorizontalWrapMode.Overflow;
                Outline outline =
                    go.AddComponent<Outline>();
                outline.effectColor =
                    new Color(0f, 0f, 0f, 0.9f);
                outline.effectDistance =
                    new Vector2(2f, -2f);
                RectTransform rect = label.rectTransform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(160f, 28f);
                go.SetActive(false);
                m.LengthLabel = label;
            }
        }

        private void HideWormLengthLabels()
        {
            for (int i = 0; i < movers.Count; i++)
            {
                Text label = movers[i].LengthLabel;
                if (label != null && label.gameObject.activeSelf)
                {
                    label.gameObject.SetActive(false);
                }
            }
        }

        // Build #402: float each worm's length label above
        // its body. Same visibility rules as the HUD
        // markers / NPC health bars: hidden while paused,
        // in the garage, in photo mode, and by the HIDE
        // LABELS toggle; on-screen only (no edge clamp);
        // distance-capped at the ground far plane with a
        // fade over the last 600 m so labels never pop.
        private void UpdateWormLengthLabels()
        {
            bool suppress =
                (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
                || (GarageUI.Instance != null
                    && GarageUI.Instance.IsOpen)
                || PhotoMode.IsPhotoModeActive
                || MobileControls.DestinationLabelsHidden;
            if (wormLabelCamera == null)
            {
                wormLabelCamera = Camera.main;
            }
            if (suppress || wormLabelCamera == null)
            {
                HideWormLengthLabels();
                return;
            }
            float scale = wormLabelCanvas != null
                ? wormLabelCanvas.scaleFactor : 1f;
            if (scale <= 0f)
            {
                scale = 1f;
            }
            float halfW = Screen.width * 0.5f;
            float halfH = Screen.height * 0.5f;
            Vector3 camPos =
                wormLabelCamera.transform.position;
            for (int i = 0; i < movers.Count; i++)
            {
                Mover m = movers[i];
                Text label = m.LengthLabel;
                if (label == null || m.Root == null)
                {
                    continue;
                }
                // Anchor just above the body at its centre:
                // Root sits on the seat/base plane, so body
                // height + a margin clears the silhouette at
                // every length (150 m worm ~28 m tall,
                // 450 m worm ~85-94 m tall).
                Vector3 anchor = m.Root.position
                    + Vector3.up * (m.BodyHeight + 10f);
                float dist = Vector3.Distance(camPos, anchor);
                if (dist > WormLabelMaxDistance)
                {
                    if (label.gameObject.activeSelf)
                    {
                        label.gameObject.SetActive(false);
                    }
                    continue;
                }
                Vector3 sp = wormLabelCamera
                    .WorldToScreenPoint(anchor);
                bool onScreen = sp.z >= 0f
                    && sp.x >= 0f && sp.x <= Screen.width
                    && sp.y >= 0f && sp.y <= Screen.height;
                if (!onScreen)
                {
                    if (label.gameObject.activeSelf)
                    {
                        label.gameObject.SetActive(false);
                    }
                    continue;
                }
                float alpha = dist <= WormLabelFadeStart
                    ? 1f
                    : 1f - (dist - WormLabelFadeStart)
                        / (WormLabelMaxDistance
                            - WormLabelFadeStart);
                if (Mathf.Abs(alpha - m.LabelAlpha) > 0.01f)
                {
                    m.LabelAlpha = alpha;
                    Color c = WormLabelColour;
                    c.a = alpha;
                    label.color = c;
                }
                if (!label.gameObject.activeSelf)
                {
                    label.gameObject.SetActive(true);
                }
                label.rectTransform.anchoredPosition =
                    new Vector2((sp.x - halfW) / scale,
                        (sp.y - halfH) / scale);
            }
        }

        private static Material LightningMaterial(Color colour)
        {
            Shader shader = Shader.Find(
                "Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                return null;
            }
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetInt("_SrcBlend",
                (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend",
                (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue =
                (int)UnityEngine.Rendering.RenderQueue.Transparent + 10;
            return mat;
        }

        private LineRenderer MakeLightningLine(Transform parent,
            string name, float width, Color colour)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.startWidth = width;
            line.endWidth = width * 0.55f;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            Material mat = LightningMaterial(colour);
            if (mat != null)
            {
                line.material = mat;
            }
            line.enabled = false;
            return line;
        }

        private void BuildLightning(Transform parent)
        {
            lightningHalo = MakeLightningLine(parent,
                "DuneLightningHalo", 16.0f,
                new Color(1.00f, 0.62f, 0.05f, 0.32f));
            lightningGlow = MakeLightningLine(parent,
                "DuneLightningGlow", 7.0f, LightningGold);
            lightningCore = MakeLightningLine(parent,
                "DuneLightningCore", 2.2f, LightningCoreColour);
            lightningBranchA = MakeLightningLine(parent,
                "DuneLightningBranchA", 1.4f, LightningGold);
            lightningBranchB = MakeLightningLine(parent,
                "DuneLightningBranchB", 1.1f, LightningGold);
            GameObject flashObject =
                new GameObject("DuneLightningFlash");
            flashObject.transform.SetParent(parent, false);
            lightningFlash = flashObject.AddComponent<Light>();
            lightningFlash.type = LightType.Point;
            lightningFlash.color =
                new Color(1.00f, 0.78f, 0.20f);
            lightningFlash.range = 650f;
            lightningFlash.intensity = 0f;
            lightningFlash.shadows = LightShadows.None;
            GameObject skyFlashObject =
                new GameObject("DuneLightningSkyFlash");
            skyFlashObject.transform.SetParent(parent, false);
            lightningSkyFlash =
                skyFlashObject.AddComponent<Light>();
            lightningSkyFlash.type = LightType.Point;
            lightningSkyFlash.color =
                new Color(1.00f, 0.80f, 0.25f);
            lightningSkyFlash.range = 3000f;
            lightningSkyFlash.intensity = 0f;
            lightningSkyFlash.shadows = LightShadows.None;
            nextLightningTime = Time.time
                + Random.Range(2.5f, 5.0f);
        }

        private void HideLightning()
        {
            lightningActive = false;
            if (lightningHalo != null) lightningHalo.enabled = false;
            if (lightningGlow != null) lightningGlow.enabled = false;
            if (lightningCore != null) lightningCore.enabled = false;
            if (lightningBranchA != null)
                lightningBranchA.enabled = false;
            if (lightningBranchB != null)
                lightningBranchB.enabled = false;
            if (lightningFlash != null)
                lightningFlash.intensity = 0f;
            if (lightningSkyFlash != null)
                lightningSkyFlash.intensity = 0f;
        }

        private void UpdateLightning(float t)
        {
            if (!lightningActive)
            {
                if (t >= nextLightningTime)
                {
                    StrikeLightning(t);
                }
                return;
            }
            float age = t - lightningStartTime;
            bool visible = age < 0.30f
                || (age >= 0.40f && age < 1.00f)
                || (age >= 1.12f && age < 1.60f);
            if (lightningHalo != null)
                lightningHalo.enabled = visible;
            if (lightningGlow != null)
                lightningGlow.enabled = visible;
            if (lightningCore != null)
                lightningCore.enabled = visible;
            if (lightningBranchA != null)
                lightningBranchA.enabled = visible;
            if (lightningBranchB != null)
                lightningBranchB.enabled = visible;
            if (lightningFlash != null)
                lightningFlash.intensity =
                    visible ? lightningFlashIntensity : 0f;
            if (lightningSkyFlash != null)
                lightningSkyFlash.intensity =
                    visible ? lightningFlashIntensity * 0.6f : 0f;
            if (age >= 1.60f)
            {
                HideLightning();
                // Strike-to-strike every 10 s (Jesse,
                // 2026-12-17; supersedes 15 s).
                nextLightningTime = lightningStartTime
                    + LightningIntervalSeconds;
            }
        }

        private void StrikeLightning(float t)
        {
            // Live sandworms are the SeatToGround movers (both
            // kinds, any count/size). Strike the one nearest
            // the player so the bolt is actually seen; if the
            // last-struck worm is nearest but another is
            // comparably near, alternate for variety.
            List<Mover> worms = new List<Mover>();
            for (int i = 0; i < movers.Count; i++)
            {
                if (movers[i].SeatToGround && movers[i].Root != null)
                {
                    worms.Add(movers[i]);
                }
            }
            if (worms.Count == 0)
            {
                nextLightningTime = t + 2f;
                return;
            }
            Mover worm = worms[0];
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null)
            {
                Vector3 pp = gm.PlayerVehicle.transform.position;
                float px = pp.x - s_offsetX;
                float pz = pp.z;
                Mover nearest = null;
                Mover second = null;
                float nearestD = float.MaxValue;
                float secondD = float.MaxValue;
                for (int i = 0; i < worms.Count; i++)
                {
                    float dx = worms[i].Pos.x - px;
                    float dz = worms[i].Pos.z - pz;
                    float d = dx * dx + dz * dz;
                    if (d < nearestD)
                    {
                        second = nearest;
                        secondD = nearestD;
                        nearest = worms[i];
                        nearestD = d;
                    }
                    else if (d < secondD)
                    {
                        second = worms[i];
                        secondD = d;
                    }
                }
                worm = nearest;
                if (worm == lightningLastWorm && second != null
                    && secondD < 1800f * 1800f
                    && secondD < nearestD * 2.25f)
                {
                    worm = second;
                }
            }
            lightningLastWorm = worm;
            float rad = worm.HeadingDeg * Mathf.Deg2Rad;
            // Touch down on the worm itself, a little toward
            // its head from the body centre.
            float headOffset = 0.15f * worm.Length;
            float localX = worm.Pos.x + Mathf.Sin(rad) * headOffset;
            float localZ = worm.Pos.z + Mathf.Cos(rad) * headOffset;
            float groundY = GroundY(localX, localZ);
            Vector3 bottom = new Vector3(
                localX + s_offsetX, groundY + 2f, localZ);
            Vector3 top = new Vector3(
                bottom.x + Random.Range(-60f, 60f),
                Mathf.Max(bottom.y + 900f, 1600f),
                bottom.z + Random.Range(-60f, 60f));
            // Far visibility: width grows with distance to
            // the player (constant angular size beyond
            // 600 m, capped 6x) so a strike kilometres away
            // reads like one nearby; up close unchanged.
            float playerDist = 800f;
            if (gm != null && gm.PlayerVehicle != null)
            {
                playerDist = Vector3.Distance(
                    gm.PlayerVehicle.transform.position, bottom);
            }
            float widthScale = Mathf.Clamp(
                playerDist / 600f, 1f, 6f);
            SetLightningWidths(widthScale);
            const int points = 13;
            Vector3[] bolt = new Vector3[points];
            for (int i = 0; i < points; i++)
            {
                float f = (float)i / (points - 1);
                Vector3 p = Vector3.Lerp(top, bottom, f);
                if (i > 0 && i < points - 1)
                {
                    float jitter = 16f * Mathf.Sin(f * Mathf.PI);
                    p.x += Random.Range(-jitter, jitter);
                    p.z += Random.Range(-jitter, jitter);
                }
                bolt[i] = p;
            }
            bolt[points - 1] = bottom;
            SetLightningBranch(lightningBranchA, bolt[5], 1f,
                widthScale);
            SetLightningBranch(lightningBranchB, bolt[8], -1f,
                widthScale);
            if (lightningHalo != null)
            {
                lightningHalo.positionCount = points;
                lightningHalo.SetPositions(bolt);
            }
            if (lightningGlow != null)
            {
                lightningGlow.positionCount = points;
                lightningGlow.SetPositions(bolt);
            }
            if (lightningCore != null)
            {
                lightningCore.positionCount = points;
                lightningCore.SetPositions(bolt);
            }
            lightningFlashIntensity = 450f + 450f * widthScale;
            if (lightningFlash != null)
            {
                // Touchdown flash at the worm, range scaled
                // so it registers from far away.
                lightningFlash.transform.position =
                    bottom + Vector3.up * 10f;
                lightningFlash.range = Mathf.Clamp(
                    650f + playerDist * 0.6f, 650f, 2600f);
                lightningFlash.intensity =
                    lightningFlashIntensity;
            }
            if (lightningSkyFlash != null)
            {
                // Sky flash halfway up the bolt, visible at
                // range even if touchdown is behind a dune.
                lightningSkyFlash.transform.position =
                    Vector3.Lerp(bottom, top, 0.55f);
                lightningSkyFlash.range = Mathf.Clamp(
                    1500f + playerDist, 1500f, 5000f);
                lightningSkyFlash.intensity =
                    lightningFlashIntensity * 0.6f;
            }
            lightningStartTime = t;
            lightningActive = true;
            if (lightningHalo != null) lightningHalo.enabled = true;
            if (lightningGlow != null) lightningGlow.enabled = true;
            if (lightningCore != null) lightningCore.enabled = true;
            if (lightningBranchA != null)
                lightningBranchA.enabled = true;
            if (lightningBranchB != null)
                lightningBranchB.enabled = true;
        }

        private void SetLightningWidths(float widthScale)
        {
            if (lightningHalo != null)
            {
                lightningHalo.startWidth = 16.0f * widthScale;
                lightningHalo.endWidth = 9.0f * widthScale;
            }
            if (lightningGlow != null)
            {
                lightningGlow.startWidth = 7.0f * widthScale;
                lightningGlow.endWidth = 3.9f * widthScale;
            }
            if (lightningCore != null)
            {
                lightningCore.startWidth = 2.2f * widthScale;
                lightningCore.endWidth = 1.2f * widthScale;
            }
            if (lightningBranchA != null)
            {
                lightningBranchA.startWidth = 1.4f * widthScale;
                lightningBranchA.endWidth = 0.8f * widthScale;
            }
            if (lightningBranchB != null)
            {
                lightningBranchB.startWidth = 1.1f * widthScale;
                lightningBranchB.endWidth = 0.6f * widthScale;
            }
        }

        private void SetLightningBranch(LineRenderer branch,
            Vector3 start, float side, float widthScale)
        {
            if (branch == null)
            {
                return;
            }
            float reach = Mathf.Clamp(widthScale, 1f, 3f);
            float endX = start.x - s_offsetX
                + side * Random.Range(28f, 58f) * reach;
            float endZ = start.z
                + Random.Range(-42f, 42f) * reach;
            Vector3 end = new Vector3(endX + s_offsetX,
                GroundY(endX, endZ) + 2f, endZ);
            Vector3 midA = Vector3.Lerp(start, end, 0.38f);
            midA.x += Random.Range(-9f, 9f);
            midA.z += Random.Range(-9f, 9f);
            Vector3 midB = Vector3.Lerp(start, end, 0.72f);
            midB.x += Random.Range(-7f, 7f);
            midB.z += Random.Range(-7f, 7f);
            branch.positionCount = 4;
            branch.SetPositions(
                new Vector3[] { start, midA, midB, end });
        }

        private void UpdateOrbit(Mover m, float dt, float t)
        {
            m.OrbitAngle += m.OrbitDir * (m.Speed / m.OrbitRadius) * dt;
            float x = m.OrbitCentre.x + Mathf.Cos(m.OrbitAngle) * m.OrbitRadius;
            float z = m.OrbitCentre.z + Mathf.Sin(m.OrbitAngle) * m.OrbitRadius;
            // Build #393: over 500 m crests the raw
            // terrain-relative orbit altitude jumps with the
            // face. Descend at most 16 m/s (smooth), but
            // never below ground + 35 m — rising ground
            // still lifts the ornithopter clear at once.
            float groundY = GroundY(x, z);
            float targetY = groundY + m.OrbitAlt
                + Mathf.Sin(t * 0.5f + m.Phase) * 4f;
            if (!m.OrbitInit)
            {
                m.OrbitY = targetY;
                m.OrbitInit = true;
            }
            else if (targetY < m.OrbitY)
            {
                m.OrbitY = Mathf.Max(targetY, m.OrbitY - 16f * dt);
            }
            else
            {
                m.OrbitY = targetY;
            }
            float y = Mathf.Max(m.OrbitY, groundY + 35f);
            m.Root.position = new Vector3(x + s_offsetX, y, z);
            // Tangent heading, banked into the turn.
            Vector3 tangent = new Vector3(
                -Mathf.Sin(m.OrbitAngle) * m.OrbitDir, 0f,
                Mathf.Cos(m.OrbitAngle) * m.OrbitDir);
            float yaw = Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
            m.Root.rotation = Quaternion.Euler(0f, yaw, 0f)
                * Quaternion.Euler(0f, 0f, -18f * m.OrbitDir);
        }

        // Seat a sandworm's base flush with the terrain
        // (Jesse 2026-12-15). Samples the terrain over the
        // rotated footprint, aligns pitch/roll to the slope
        // (plus the breach pitch oscillation), and puts the
        // base plane at the lowest sampled point, tilt-
        // compensated, minus SeatSink — no edge can float,
        // the uphill side buries into the dune instead.
        private void SeatWorm(Mover m, float dt, float breachPitch,
            float bob, out float y, out float pitch, out float roll)
        {
            float rad = m.HeadingDeg * Mathf.Deg2Rad;
            float sinH = Mathf.Sin(rad);
            float cosH = Mathf.Cos(rad);
            // Terrain slope over the footprint: fore/aft and
            // left/right edge averages.
            float fore = 0f, aft = 0f, left = 0f, right = 0f;
            int nEdge = 0;
            for (int i = -1; i <= 1; i++)
            {
                float ox = i * m.SampleHalfX;
                fore += SampleLocal(m, sinH, cosH, ox, m.SampleHalfZ);
                aft += SampleLocal(m, sinH, cosH, ox, -m.SampleHalfZ);
                left += SampleLocal(m, sinH, cosH, -m.SampleHalfX,
                    i * m.SampleHalfZ);
                right += SampleLocal(m, sinH, cosH, m.SampleHalfX,
                    i * m.SampleHalfZ);
                nEdge++;
            }
            fore /= nEdge; aft /= nEdge; left /= nEdge; right /= nEdge;
            float slopePitch = m.SampleHalfZ > 1f
                ? -Mathf.Atan2(fore - aft, 2f * m.SampleHalfZ)
                    * Mathf.Rad2Deg
                : 0f;
            float slopeRoll = m.SampleHalfX > 1f
                ? Mathf.Atan2(right - left, 2f * m.SampleHalfX)
                    * Mathf.Rad2Deg
                : 0f;
            float targetPitch = Mathf.Clamp(
                slopePitch + breachPitch, -14f, 14f);
            float targetRoll = Mathf.Clamp(slopeRoll, -14f, 14f);
            if (!m.SeatInit)
            {
                m.SeatPitch = targetPitch;
                m.SeatRoll = targetRoll;
            }
            else
            {
                m.SeatPitch = Mathf.MoveTowards(
                    m.SeatPitch, targetPitch, 10f * dt);
                m.SeatRoll = Mathf.MoveTowards(
                    m.SeatRoll, targetRoll, 10f * dt);
            }
            pitch = m.SeatPitch;
            roll = m.SeatRoll;
            float sinP = Mathf.Sin(pitch * Mathf.Deg2Rad);
            float sinR = Mathf.Sin(roll * Mathf.Deg2Rad);
            // Seat height under the tilted base plane: base
            // height at local (ox, oz) is
            // y - oz*sin(pitch) + ox*sin(roll). Build #398:
            // the old rule seated at the LOWEST sampled point
            // so no edge could float — over a 450 m footprint
            // on 500 m dunes that buried the worm 40-86 m
            // below the terrain at its centre (measured on
            // the height function at the v389 starts), i.e.
            // the big worms were under the sand, unseen.
            // Seat at the 25th-percentile sampled point
            // instead, and never more than 0.09x length
            // below the centre terrain (13.5 m at 150 m,
            // 40.5 m at 450 m): most of the footprint stays
            // buried/flush, the body always shows. The cap
            // above centre keeps it from bridging a hollow
            // into a floating slab.
            float[] seatSamples = new float[45];
            int seatCount = 0;
            for (int ix = -2; ix <= 2; ix++)
            {
                for (int iz = -4; iz <= 4; iz++)
                {
                    float ox = ix * 0.5f * m.SampleHalfX;
                    float oz = iz * 0.25f * m.SampleHalfZ;
                    float h = SampleLocal(m, sinH, cosH, ox, oz);
                    seatSamples[seatCount++] =
                        h + oz * sinP - ox * sinR;
                }
            }
            System.Array.Sort(seatSamples, 0, seatCount);
            // Build #399: median sample, and the base never
            // sits more than 0.35x body height below the
            // centre terrain — at least ~65% of the body
            // (55 m+ on a 450 m worm) stands above the sand
            // at its centre. The #398 rule (25th percentile,
            // floor centre-0.09x length = centre-40.5 m at
            // 450 m against a then-53 m body) left only a
            // sliver above centre terrain, lost in the dune
            // troughs: Jesse still never saw the giants.
            float percentile = seatSamples[seatCount / 2];
            float centreH = SampleLocal(m, sinH, cosH, 0f, 0f);
            float targetY = Mathf.Max(percentile - m.SeatSink,
                centreH - 0.35f * m.BodyHeight);
            targetY = Mathf.Min(targetY,
                centreH + 0.10f * m.BodyHeight) + bob;
            if (!m.SeatInit)
            {
                m.SeatY = targetY;
                m.SeatInit = true;
            }
            else if (targetY < m.SeatY)
            {
                // Falling ground: drop fast, never hover.
                m.SeatY = Mathf.Max(targetY, m.SeatY - 8f * dt);
            }
            else
            {
                // Rising ground: rise toward the target (never
                // above it, so never floating). Build #393:
                // 7 m/s, not 2.5 — on a tall dune face the
                // ground under a 7 m/s worm rises faster than
                // 2.5 m/s and the worm buried itself to the
                // sheet; 7 m/s tracks the face, still capped
                // by the lowest-point target.
                m.SeatY = Mathf.Min(targetY, m.SeatY
                    + Mathf.Max(7f, 0.04f * m.Length) * dt);
            }
            y = m.SeatY;
        }

        private float SampleLocal(Mover m, float sinH, float cosH,
            float ox, float oz)
        {
            // Local (right, forward) -> world local coords.
            float x = m.Pos.x + ox * cosH + oz * sinH;
            float z = m.Pos.z - ox * sinH + oz * cosH;
            return GroundY(x, z);
        }

        private void UpdateRoam(Mover m, float dt, float t)
        {
            // Steer: harvesters to their waypoint (new one on
            // arrival), worms wander; everything turns back
            // toward the land desert near its bounds and away
            // from towns.
            float desired = m.HeadingDeg
                + Mathf.Sin(t * 0.05f + m.Phase) * 6f * dt;
            if (m.HasTarget)
            {
                Vector3 to = m.Target - m.Pos;
                to.y = 0f;
                if (to.magnitude < 60f)
                {
                    m.Target = DesertPoint();
                }
                else
                {
                    desired = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
            }
            float margin = m.SeatToGround ? 0.5f * m.Length : 0f;
            if (m.SeatToGround)
            {
                // Build #398 territory steering: soft pull
                // home from 0.65x RoamRadius, full pull
                // beyond it, blended with a tangent so the
                // return path curves around the territory
                // instead of oscillating through its centre.
                // Hard map edge steers home, never to map
                // centre (the old centre steering is what
                // emptied the outskirts). Town avoidance
                // 620 m from town centres overrides inside
                // the territory, so worms no longer skim/
                // cluster at towns; beyond RoamRadius the
                // anchor wins except within 500 m of a
                // town, so avoidance can never push a worm
                // out of its territory for good (sim: two
                // worms escaped to 1.2-1.4 km without this).
                float hx = m.HomeX - m.Pos.x;
                float hz = m.HomeZ - m.Pos.z;
                float distHome = Mathf.Sqrt(hx * hx + hz * hz);
                if (distHome > 0.65f * m.RoamRadius
                    && distHome > 1f)
                {
                    float tx = -hz / distHome * m.HomeSign;
                    float tz = hx / distHome * m.HomeSign;
                    float vx = hx / distHome + 0.6f * tx;
                    float vz = hz / distHome + 0.6f * tz;
                    float homeDesired = Mathf.Atan2(vx, vz)
                        * Mathf.Rad2Deg;
                    float weight = distHome > m.RoamRadius
                        ? 1f
                        : (distHome / m.RoamRadius - 0.65f)
                            / 0.35f;
                    float a = desired * Mathf.Deg2Rad;
                    float b = homeDesired * Mathf.Deg2Rad;
                    float bx = (1f - weight) * Mathf.Sin(a)
                        + weight * Mathf.Sin(b);
                    float bz = (1f - weight) * Mathf.Cos(a)
                        + weight * Mathf.Cos(b);
                    desired = Mathf.Atan2(bx, bz)
                        * Mathf.Rad2Deg;
                }
                // Build #406: the fence is the whole
                // Arrakis map (former ocean ring incl.),
                // not the old land rect — the old bounds
                // steered every worm back out of the
                // former sea. Inset 400 m from the map
                // edge; roam leash keeps homes inside.
                if (m.Pos.x < WorldData.OceanMinX + 400f
                    || m.Pos.x > WorldData.OceanMaxX - 400f
                    || m.Pos.z < WorldData.OceanMinZ + 400f
                    || m.Pos.z > WorldData.OceanMaxZ - 400f)
                {
                    desired = Mathf.Atan2(hx, hz)
                        * Mathf.Rad2Deg;
                }
                for (int i = 0; i < TownLocal.Length; i++)
                {
                    float dx = m.Pos.x - TownLocal[i].x;
                    float dz = m.Pos.z - TownLocal[i].z;
                    float avoid = distHome > m.RoamRadius
                        ? 500f
                        : Mathf.Max(620f, 340f + margin);
                    if (dx * dx + dz * dz < avoid * avoid)
                    {
                        desired = Mathf.Atan2(dx, dz)
                            * Mathf.Rad2Deg;
                        break;
                    }
                }
                // Build #404 separation steering (Jesse:
                // worms still bunched): repel from every
                // other worm inside a body-scaled radius.
                // There was no worm-to-worm term at all,
                // and the tangent home-return orbits each
                // worm around its territory boundary, so
                // neighbours converged and travelled
                // together. Applied after town avoidance;
                // the hard leash below still bounds the
                // result, so separation can never push a
                // worm out of its territory or grading.
                {
                    float a = desired * Mathf.Deg2Rad;
                    float vx = Mathf.Sin(a);
                    float vz = Mathf.Cos(a);
                    for (int i = 0; i < movers.Count; i++)
                    {
                        Mover o = movers[i];
                        if (o == m || !o.SeatToGround
                            || o.Root == null)
                        {
                            continue;
                        }
                        float dx = m.Pos.x - o.Pos.x;
                        float dz = m.Pos.z - o.Pos.z;
                        float sep = Mathf.Clamp(
                            0.7f * (m.Length + o.Length),
                            340f, 620f);
                        float d2 = dx * dx + dz * dz;
                        if (d2 >= sep * sep)
                        {
                            continue;
                        }
                        float d = Mathf.Sqrt(d2);
                        if (d < 1f)
                        {
                            dx = m.HomeSign;
                            dz = 0f;
                            d = 1f;
                        }
                        float w = 4f * (1f - d / sep);
                        vx += dx / d * w;
                        vz += dz / d * w;
                    }
                    desired = Mathf.Atan2(vx, vz)
                        * Mathf.Rad2Deg;
                }
            }
            else
            {
                if (m.Pos.x < -2700f || m.Pos.x > 2700f
                    || m.Pos.z < -550f || m.Pos.z > 2850f)
                {
                    desired = Mathf.Atan2(-m.Pos.x,
                        1150f - m.Pos.z) * Mathf.Rad2Deg;
                }
                for (int i = 0; i < TownLocal.Length; i++)
                {
                    float dx = m.Pos.x - TownLocal[i].x;
                    float dz = m.Pos.z - TownLocal[i].z;
                    float avoid = 340f;
                    if (dx * dx + dz * dz < avoid * avoid)
                    {
                        desired = Mathf.Atan2(dx, dz)
                            * Mathf.Rad2Deg;
                        break;
                    }
                }
            }
            float turnRate = m.SlopeAlign ? 4f : 7f;
            m.HeadingDeg = Mathf.MoveTowardsAngle(
                m.HeadingDeg, desired, turnRate * dt);
            float rad = m.HeadingDeg * Mathf.Deg2Rad;
            m.Pos += new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad))
                * m.Speed * dt;
            if (m.SeatToGround)
            {
                // Build #404 HARD territory leash: the old
                // leash was soft steering only, and town
                // avoidance (applied last) could override
                // it and push a worm out of its territory
                // for good. Project back onto the roam
                // circle and head tangent, so the worm
                // slides around its boundary instead of
                // escaping or stalling against it. Centre
                // worms stay centre, giants stay edge.
                float lx = m.Pos.x - m.HomeX;
                float lz = m.Pos.z - m.HomeZ;
                float ld = Mathf.Sqrt(lx * lx + lz * lz);
                if (ld > m.RoamRadius && ld > 0.01f)
                {
                    m.Pos.x = m.HomeX
                        + lx / ld * m.RoamRadius;
                    m.Pos.z = m.HomeZ
                        + lz / ld * m.RoamRadius;
                    m.HeadingDeg = Mathf.Atan2(
                        -lz / ld * m.HomeSign,
                        lx / ld * m.HomeSign)
                        * Mathf.Rad2Deg;
                    rad = m.HeadingDeg * Mathf.Deg2Rad;
                }
            }

            float ground = GroundY(m.Pos.x, m.Pos.z);
            // Bob only sinks from flush, never lifts the base
            // above the ground (sandworms; harvesters BobAmp 0).
            float bob = -(0.5f + 0.5f
                * Mathf.Sin(t * m.BobRate + m.Phase)) * m.BobAmp;
            float y = ground + m.GroundSink + bob;
            float pitch = Mathf.Sin(t * m.BobRate + m.Phase + 1.2f)
                * m.PitchAmp;
            float roll = Mathf.Sin(t * m.BobRate * 0.7f + m.Phase) * 2f;
            if (m.SeatToGround)
            {
                m.SeatTick++;
                if (!m.SeatCached || m.SeatTick % 3 == 0)
                {
                    SeatWorm(m, dt * 3f, pitch, bob,
                        out y, out pitch, out roll);
                    m.CachedY = y;
                    m.CachedPitch = pitch;
                    m.CachedRoll = roll;
                    m.SeatCached = true;
                }
                else
                {
                    y = m.CachedY;
                    pitch = m.CachedPitch;
                    roll = m.CachedRoll;
                }
            }
            m.Root.position = new Vector3(m.Pos.x + s_offsetX, y, m.Pos.z);
            if (m.SlopeAlign)
            {
                float fore = GroundY(m.Pos.x + Mathf.Sin(rad) * 18f,
                    m.Pos.z + Mathf.Cos(rad) * 18f);
                float aft = GroundY(m.Pos.x - Mathf.Sin(rad) * 18f,
                    m.Pos.z - Mathf.Cos(rad) * 18f);
                pitch = -Mathf.Atan2(fore - aft, 36f) * Mathf.Rad2Deg;
                // Build #393: tall-dune faces need pitch AND
                // roll alignment (was pitch-only, clamp 10).
                pitch = Mathf.Clamp(pitch, -18f, 18f);
                float rightH = GroundY(m.Pos.x + Mathf.Cos(rad) * 14f,
                    m.Pos.z - Mathf.Sin(rad) * 14f);
                float leftH = GroundY(m.Pos.x - Mathf.Cos(rad) * 14f,
                    m.Pos.z + Mathf.Sin(rad) * 14f);
                roll = Mathf.Clamp(
                    Mathf.Atan2(rightH - leftH, 28f) * Mathf.Rad2Deg,
                    -14f, 14f);
            }
            m.Root.rotation = Quaternion.Euler(0f, m.HeadingDeg, 0f)
                * Quaternion.Euler(pitch, 0f, roll);
        }
        // Build #404 positional separation floor: steering
        // alone cannot guarantee spacing when two big worms
        // meet head-on at a territory boundary (turn rate
        // 7 deg/s). Pairs closer than a body-scaled floor
        // are pushed apart equally, then re-clamped to
        // their hard leashes, and root x/z is updated the
        // same frame (y/seating untouched). 36 worms =
        // 630 pairs, trivial per frame, Arrakis only.
        private void SeparateWorms()
        {
            for (int i = 0; i < movers.Count; i++)
            {
                Mover a = movers[i];
                if (!a.SeatToGround || a.Root == null)
                {
                    continue;
                }
                for (int j = i + 1; j < movers.Count; j++)
                {
                    Mover b = movers[j];
                    if (!b.SeatToGround || b.Root == null)
                    {
                        continue;
                    }
                    float dx = a.Pos.x - b.Pos.x;
                    float dz = a.Pos.z - b.Pos.z;
                    float floor = Mathf.Clamp(
                        0.58f * (a.Length + b.Length),
                        300f, 460f);
                    float d2 = dx * dx + dz * dz;
                    if (d2 >= floor * floor)
                    {
                        continue;
                    }
                    float d = Mathf.Sqrt(d2);
                    if (d < 1f)
                    {
                        dx = a.HomeSign;
                        dz = 0f;
                        d = 1f;
                    }
                    float push = (floor - d) * 0.5f;
                    a.Pos.x += dx / d * push;
                    a.Pos.z += dz / d * push;
                    b.Pos.x -= dx / d * push;
                    b.Pos.z -= dz / d * push;
                }
            }
            for (int i = 0; i < movers.Count; i++)
            {
                Mover m = movers[i];
                if (!m.SeatToGround || m.Root == null)
                {
                    continue;
                }
                float lx = m.Pos.x - m.HomeX;
                float lz = m.Pos.z - m.HomeZ;
                float ld = Mathf.Sqrt(lx * lx + lz * lz);
                if (ld > m.RoamRadius && ld > 0.01f)
                {
                    m.Pos.x = m.HomeX
                        + lx / ld * m.RoamRadius;
                    m.Pos.z = m.HomeZ
                        + lz / ld * m.RoamRadius;
                }
                Vector3 p = m.Root.position;
                p.x = m.Pos.x + s_offsetX;
                p.z = m.Pos.z;
                m.Root.position = p;
            }
        }


        // v575 (Jesse): sandworm bodies are solid — the
        // only opening is the mouth. Flying/driving into
        // the body pushes the vehicle back out to the
        // surface; entering through the mouth puts the
        // vehicle INSIDE, where it slowly degrades
        // (shield, then armour, then hull) until it is
        // destroyed, with a timed warning that the user
        // is being eaten and must get out back through
        // the mouth — the body walls and tail are closed,
        // so there is no other way out. Destroyed inside:
        // "You have been eaten by a sandworm." Analytic
        // ellipse body in the worm's heading frame (the
        // movers have no colliders and the player is
        // kinematic, so physics colliders would not stop
        // it anyway). Degradation rate / mouth size /
        // warning cadence are Jewel's calls: a full
        // shield+armour+hull pool lasts about 60 s.
        private Mover insideWorm;
        private float wormWarningTimer;
        private float eatenMessageTimer;
        private float eatenRepeatTimer;
        private const float WormDegradeSeconds = 60f;

        private static void WormToast(string message,
            float seconds)
        {
            if (HUD.IsCreated && HUD.Instance != null)
            {
                HUD.Instance.ShowMessage(message, seconds);
            }
        }

        private void TickSandwormPlayer(float dt)
        {
            if (eatenMessageTimer > 0f)
            {
                eatenMessageTimer -= dt;
                eatenRepeatTimer -= dt;
                if (eatenRepeatTimer <= 0f)
                {
                    eatenRepeatTimer = 2.4f;
                    WormToast(
                        "You have been eaten by a sandworm.",
                        2.6f);
                }
            }
            GameManager gm = GameManager.Instance;
            VehicleController player = gm != null
                ? gm.PlayerVehicle : null;
            if (player == null
                || (GarageUI.Instance != null
                    && GarageUI.Instance.IsOpen))
            {
                insideWorm = null;
                return;
            }
            VehicleHealth health =
                player.GetComponent<VehicleHealth>();
            if (health != null && health.Destroyed)
            {
                insideWorm = null;
                return;
            }
            float hull = Mathf.Clamp(player.HullRadius,
                2.4f, 8f);
            Vector3 pos = player.transform.position;
            if (insideWorm != null
                && (insideWorm.Root == null
                    || Vector3.Distance(pos,
                        insideWorm.Root.position)
                        > insideWorm.Length * 1.5f + 200f))
            {
                // Teleported / travelled away: no longer
                // inside, no degradation.
                insideWorm = null;
            }
            for (int i = 0; i < movers.Count; i++)
            {
                Mover m = movers[i];
                if (!m.SeatToGround || m.Root == null)
                {
                    continue;
                }
                if (insideWorm != null && insideWorm != m)
                {
                    continue;
                }
                float rad = m.HeadingDeg * Mathf.Deg2Rad;
                Vector3 fwd = new Vector3(
                    Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                Vector3 right = new Vector3(
                    Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
                Vector3 rel = pos - m.Root.position;
                float along = Vector3.Dot(rel, fwd);
                float side = Vector3.Dot(rel, right);
                float up = rel.y;
                float halfLen = m.Length * 0.5f;
                if (along < -halfLen - 60f
                    || along > halfLen + 60f
                    || Mathf.Abs(side) > m.BodyWidth
                    || up < -m.BodyHeight
                    || up > m.BodyHeight * 1.6f)
                {
                    continue;
                }
                float rx = m.BodyWidth * 0.5f;
                float ry = m.BodyHeight * 0.5f;
                float cy = m.BodyHeight * 0.32f;
                float mouthRx = rx * 0.60f;
                float mouthRy = ry * 0.60f;
                float qMouth = (side / mouthRx)
                        * (side / mouthRx)
                    + ((up - cy) / mouthRy)
                        * ((up - cy) / mouthRy);
                if (insideWorm == m)
                {
                    // Containment: walls and tail closed;
                    // the head is open only through the
                    // mouth ellipse.
                    float rxIn = Mathf.Max(4f, rx - hull);
                    float ryIn = Mathf.Max(4f, ry - hull);
                    float qIn = (side / rxIn) * (side / rxIn)
                        + ((up - cy) / ryIn)
                            * ((up - cy) / ryIn);
                    if (qIn > 1f)
                    {
                        float s = 1f / Mathf.Sqrt(qIn);
                        side *= s;
                        up = cy + (up - cy) * s;
                    }
                    along = Mathf.Max(along,
                        -halfLen + hull + 2f);
                    if (qMouth >= 1f)
                    {
                        along = Mathf.Min(along,
                            halfLen - 2f);
                    }
                    pos = m.Root.position + fwd * along
                        + right * side
                        + Vector3.up * up;
                    player.transform.position = pos;
                    if (along > halfLen + hull + 4f)
                    {
                        insideWorm = null;
                        WormToast("You escaped the "
                            + "sandworm's mouth!", 3f);
                        continue;
                    }
                    // Degradation + timed warning.
                    if (health != null)
                    {
                        float poolMax = health.MaxHealth
                            + health.ShieldPoolMax
                            + health.ArmourPoolMax;
                        float rate = Mathf.Max(1f,
                            poolMax / WormDegradeSeconds);
                        health.ApplyDamage(rate * dt);
                        if (health.Destroyed)
                        {
                            insideWorm = null;
                            eatenMessageTimer = 7f;
                            eatenRepeatTimer = 0f;
                            WormToast("You have been "
                                + "eaten by a sandworm.",
                                2.6f);
                            return;
                        }
                        wormWarningTimer -= dt;
                        if (wormWarningTimer <= 0f)
                        {
                            wormWarningTimer = 1f;
                            float pool = health.Health
                                + health.ShieldPool
                                + health.ArmourPool;
                            int secs = Mathf.Max(1,
                                Mathf.CeilToInt(
                                    pool / rate));
                            WormToast("You are being "
                                + "eaten by a sandworm! "
                                + "Get out through the "
                                + "mouth — about " + secs
                                + " seconds before your "
                                + "vehicle is destroyed!",
                                1.2f);
                        }
                    }
                    return;
                }
                // Outside: solid body, mouth opening.
                float rxOut = rx + hull;
                float ryOut = ry + hull;
                float qOut = (side / rxOut) * (side / rxOut)
                    + ((up - cy) / ryOut)
                        * ((up - cy) / ryOut);
                if (along < -halfLen || along > halfLen
                    || qOut >= 1f)
                {
                    continue;
                }
                if (qMouth < 1f
                    && along > halfLen
                        - m.Length * 0.22f)
                {
                    // Through the mouth: now inside.
                    if (along < halfLen - 2f)
                    {
                        insideWorm = m;
                        wormWarningTimer = 0f;
                    }
                    continue;
                }
                // Push back out to the body surface by
                // the smallest displacement (never down
                // into the ground).
                float bestDisp = float.MaxValue;
                float bestAlong = along;
                float bestSide = side;
                float bestUp = up;
                float sideFrac = 1f - ((up - cy) / ryOut)
                    * ((up - cy) / ryOut);
                if (sideFrac > 0f)
                {
                    float tSide = (side >= 0f ? 1f : -1f)
                        * rxOut * Mathf.Sqrt(sideFrac);
                    float d = Mathf.Abs(tSide - side);
                    if (d < bestDisp)
                    {
                        bestDisp = d;
                        bestSide = tSide;
                        bestAlong = along;
                        bestUp = up;
                    }
                }
                float upFrac = 1f - (side / rxOut)
                    * (side / rxOut);
                if (upFrac > 0f)
                {
                    float tUp = cy
                        + ryOut * Mathf.Sqrt(upFrac);
                    float d = Mathf.Abs(tUp - up);
                    if (d < bestDisp)
                    {
                        bestDisp = d;
                        bestUp = tUp;
                        bestAlong = along;
                        bestSide = side;
                    }
                }
                float dHead = halfLen + hull - along;
                if (dHead < bestDisp)
                {
                    bestDisp = dHead;
                    bestAlong = halfLen + hull;
                    bestSide = side;
                    bestUp = up;
                }
                float dTail = along + halfLen + hull;
                if (dTail < bestDisp)
                {
                    bestDisp = dTail;
                    bestAlong = -halfLen - hull;
                    bestSide = side;
                    bestUp = up;
                }
                pos = m.Root.position + fwd * bestAlong
                    + right * bestSide
                    + Vector3.up * bestUp;
                player.transform.position = pos;
            }
        }

    }
}
