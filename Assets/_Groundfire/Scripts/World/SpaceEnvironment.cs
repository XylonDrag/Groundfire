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
    ///   - Star shell: ~700 code-built quad stars on a 3500 m shell
    ///     around the station (3 brightness tiers) — still covers
    ///     the bigger 2000x2000 box, whose far corner is 1414 m out.
    ///   - Planet: UV-sphere radius 2200 m centred at
    ///     (8000, -2600, 0) — surface 400 m below the station — with
    ///     a procedural ocean/continent/cloud texture and a faint
    ///     atmosphere haze shell (radius 2260 m).
    ///   - Space station: code-built structure at (8000, 250, 0)
    ///     — 140 m spine, central hub, 2 dock arms, 4 solar arrays,
    ///     emissive window strips and a dock pad on top.
    ///   - Dock = garage: a GarageZone on the pad (Town = Dusthaven
    ///     — any town works, the garage UI is identical everywhere;
    ///     the uniform roster applies, same as the town garages).
    ///     The pad is at (8000, 262, 0), radius 25 m.
    ///   - Return jump gate: (8250, 250, -180), yaw -54 deg (faces
    ///     the station), built by JumpGateSystem.BuildGate.
    ///   - Traffic: 8 code-built ships on straight passes through
    ///     a 2000 m box around the station (see SpaceTraffic) — the
    ///     ships the player sees flying by outside the hangar.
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
    /// </summary>
    public class SpaceEnvironment : MonoBehaviour
    {
        public static readonly Vector3 PlanetCenter = new Vector3(JumpGateSystem.SpaceCenterX, -2600f, 0f);
        public const float PlanetRadius = 2200f;
        public const float AtmosphereRadius = 2260f;
        public const float StarShellRadius = 3500f;

        private static SpaceEnvironment instance;

        private Material returnGateDiscMat;

        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("SpaceEnvironment");
            instance = go.AddComponent<SpaceEnvironment>();
        }

        private void Awake()
        {
            instance = this;
            BuildStarShell();
            BuildPlanet();
            BuildStation();
            BuildReturnGate();
            BuildDockZone();
            gameObject.AddComponent<SpaceTraffic>();
            gameObject.AddComponent<StationDockEnvironment>();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        // --- stars ---

        private void BuildStarShell()
        {
            GameObject shell = new GameObject("StarShell");
            shell.transform.SetParent(transform, false);
            shell.transform.position = JumpGateSystem.StationPosition;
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
                float half = ((float)rng.NextDouble() * (maxSize - minSize) + minSize) * 0.5f;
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
            mr.sharedMaterial = mat;
        }

        // --- planet ---

        private void BuildPlanet()
        {
            Vector3 centre = PlanetCenter;

            // Surface: UV sphere, 48 x 24 segments, procedural
            // texture (ocean blue, green/brown continents, white
            // polar ice + cloud swirls baked into the albedo).
            GameObject planet = new GameObject("Planet");
            planet.transform.position = centre;
            MeshFilter mf = planet.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildSphereMesh(PlanetRadius, 48, 24);
            MeshRenderer mr = planet.AddComponent<MeshRenderer>();
            Material planetMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            planetMat.SetTexture("_BaseMap", BuildPlanetTexture());
            planetMat.SetFloat("_Metallic", 0f);
            planetMat.SetFloat("_Smoothness", 0.4f);
            mr.sharedMaterial = planetMat;

            // Atmosphere: slightly larger sphere, faint cyan haze,
            // double-sided, no depth write (the planet shows
            // through; the shell just tints the limb).
            GameObject atmo = new GameObject("PlanetAtmosphere");
            atmo.transform.position = centre;
            MeshFilter amf = atmo.AddComponent<MeshFilter>();
            amf.sharedMesh = BuildSphereMesh(AtmosphereRadius, 48, 24);
            MeshRenderer amr = atmo.AddComponent<MeshRenderer>();
            amr.sharedMaterial = JumpGateSystem.MakeTransparentUnlit(new Color(0.4f, 0.7f, 1.0f, 0.08f));
        }

        private Texture2D BuildPlanetTexture()
        {
            int w = 512;
            int h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color ocean = new Color(0.05f, 0.25f, 0.55f);
            Color land = new Color(0.25f, 0.45f, 0.18f);
            Color desert = new Color(0.55f, 0.45f, 0.25f);
            Color ice = new Color(0.9f, 0.93f, 0.95f);
            Color cloud = new Color(0.95f, 0.95f, 0.97f);
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1); // 0 = south pole, 1 = north pole
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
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

        // --- station ---

        private void BuildStation()
        {
            Vector3 s = JumpGateSystem.StationPosition;
            GameObject root = new GameObject("SpaceStation");
            root.transform.position = s;

            // 2026-11-29 graphics pass: no reflection probes in
            // space either — hull metallic cut 0.6/0.55 -> 0.35/0.3
            // (same black-reading rule as the vehicles), solar panels
            // glossier (0.85) for a GoF2 deep-blue panel sheen.
            Material hull = WorldMaterials.Get(new Color(0.55f, 0.58f, 0.62f), 0.35f, 0.65f);
            Material hullDark = WorldMaterials.Get(new Color(0.25f, 0.28f, 0.32f), 0.3f, 0.6f);
            Material solar = WorldMaterials.Get(new Color(0.05f, 0.15f, 0.45f), 0.25f, 0.85f);
            Material windowMat = WorldMaterials.GetEmissive(new Color(1.6f, 1.28f, 0.64f), false);
            Material dockMat = WorldMaterials.GetEmissive(new Color(0.32f, 1.44f, 0.8f), false);

            // Central spine, 140 m long along X.
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0f),
                new Vector3(140f, 6f, 6f), hull, "Spine");
            // Central hub — the station's core, 20 m wide.
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f),
                new Vector3(20f, 12f, 20f), hullDark, "Hub");
            // Two dock arms, ±Z from the hub.
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 25f),
                new Vector3(4f, 4f, 44f), hull, "DockArmNorth");
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -25f),
                new Vector3(4f, 4f, 44f), hull, "DockArmSouth");
            // Docking pods at the arm ends (the "docked ships" look).
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 50f),
                new Vector3(10f, 8f, 10f), hullDark, "DockPodNorth");
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -50f),
                new Vector3(10f, 8f, 10f), hullDark, "DockPodSouth");
            // Solar arrays, 4 wings off the spine.
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(45f, 2f, 18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarNE");
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(45f, 2f, -18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarSE");
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-45f, 2f, 18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarNW");
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-45f, 2f, -18f),
                new Vector3(30f, 0.5f, 24f), solar, "SolarSW");
            // Command tower on the hub.
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 9f, 0f),
                new Vector3(6f, 6f, 6f), hull, "CommandTower");
            // Warm window strips along the spine (emissive, full-bright).
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.5f, 3.1f),
                new Vector3(120f, 0.8f, 0.3f), windowMat, "WindowStripNorth");
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.5f, -3.1f),
                new Vector3(120f, 0.8f, 0.3f), windowMat, "WindowStripSouth");
            // Dock pad: a flat disc on top of the hub — the garage
            // pad the player lands/docks on. Top surface Y = 262
            // (hub top 256 + 6 m disc centred at 259).
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 9f, 0f),
                new Vector3(30f, 6f, 30f), hullDark, "DockPad");
            // Green dock lights ring the pad edge.
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                AddPart(root.transform, PrimitiveType.Sphere,
                    new Vector3(Mathf.Cos(a) * 14.5f, 12.2f, Mathf.Sin(a) * 14.5f),
                    new Vector3(1.2f, 1.2f, 1.2f), dockMat, "DockLight" + i);
            }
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

        private void BuildReturnGate()
        {
            JumpGateSystem.BuildGate(JumpGateSystem.ReturnGatePosition, JumpGateSystem.ReturnGateYaw,
                "JumpGateSpace", true, out returnGateDiscMat);
        }

        private void Update()
        {
            // Pulse the return gate's disc (own material instance —
            // the ground gate's disc is pulsed by JumpGateSystem).
            if (returnGateDiscMat != null)
            {
                float a = 0.20f + 0.12f * Mathf.Sin(Time.time * 1.6f + 1.3f);
                returnGateDiscMat.SetColor("_BaseColor", new Color(0.15f, 0.75f, 1.0f, a));
            }
        }

        private void BuildDockZone()
        {
            // The dock pad IS a garage: same GarageZone trigger as
            // the town garages (INTERACT to open, uniform roster).
            // Town = Dusthaven — any town works; the garage UI is
            // identical at every location, and no per-town stock
            // exists. GarageZone creates its own trigger collider
            // (radius = WorldData.GarageRadius = 25 m) on this
            // GameObject, centred on the pad.
            GameObject zone = new GameObject("StationDockZone");
            zone.transform.position = new Vector3(JumpGateSystem.StationPosition.x, 262f, JumpGateSystem.StationPosition.z);
            GarageZone gz = zone.AddComponent<GarageZone>();
            gz.Town = TownId.Dusthaven;
        }
    }

    /// <summary>
    /// Traffic in the space zone (2026-11-29): 8 code-built ships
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
        private const int ShipCount = 8;

        private GameObject[] ships = new GameObject[ShipCount];
        private Vector3[] directions = new Vector3[ShipCount];
        private float[] speeds = new float[ShipCount];

        private static readonly Color[] HullTints =
        {
            new Color(0.75f, 0.78f, 0.82f),
            new Color(0.55f, 0.62f, 0.75f),
            new Color(0.85f, 0.72f, 0.45f),
            new Color(0.65f, 0.65f, 0.68f),
        };

        private void Start()
        {
            System.Random rng = new System.Random(777);
            for (int i = 0; i < ShipCount; i++)
            {
                ships[i] = BuildShip("SpaceTrafficShip" + i, HullTints[i % HullTints.Length]);
                ships[i].transform.SetParent(transform, false);
                RespawnShip(i, rng, true);
            }
        }

        private void Update()
        {
            Vector3 centre = JumpGateSystem.StationPosition;
            for (int i = 0; i < ShipCount; i++)
            {
                if (ships[i] == null)
                {
                    continue;
                }
                ships[i].transform.position += directions[i] * speeds[i] * Time.deltaTime;
                Vector3 p = ships[i].transform.position;
                if (Mathf.Abs(p.x - centre.x) > 1000f || Mathf.Abs(p.z) > 1000f || p.y < 150f || p.y > 360f)
                {
                    RespawnShip(i, new System.Random((int)(Time.time * 1000f) + i * 97), false);
                }
            }
        }

        private void RespawnShip(int i, System.Random rng, bool randomStart)
        {
            Vector3 centre = JumpGateSystem.StationPosition;
            // Random straight-line heading, mostly horizontal.
            float heading = (float)rng.NextDouble() * Mathf.PI * 2f;
            directions[i] = new Vector3(Mathf.Sin(heading), (float)(rng.NextDouble() * 0.1 - 0.05), Mathf.Cos(heading)).normalized;
            speeds[i] = 20f + (float)rng.NextDouble() * 25f;
            // Start on the opposite side of the box from the
            // heading, so the ship crosses the station area.
            Vector3 start = centre - directions[i] * 1000f;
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
            ships[i].transform.position = start;
            ships[i].transform.rotation = Quaternion.LookRotation(directions[i], Vector3.up);
        }

        private GameObject BuildShip(string name, Color hullTint)
        {
            GameObject root = new GameObject(name);
            Material hull = WorldMaterials.Get(hullTint, 0.5f, 0.6f);
            Material accent = WorldMaterials.GetEmissive(new Color(0.3f, 1.2f, 1.5f), false);
            Material engine = WorldMaterials.GetEmissive(new Color(0.8f, 1.4f, 2.0f), false);

            // Fuselage (8 m long, nose +Z).
            AddShipPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, 0f),
                new Vector3(2.2f, 1.8f, 8f), hull, "Fuselage");
            // Nose cone.
            AddShipPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 4.5f),
                new Vector3(2.0f, 1.5f, 2.5f), hull, "Nose");
            // Wings.
            AddShipPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.1f, 0.5f),
                new Vector3(9f, 0.25f, 2.2f), hull, "Wings");
            // Tail fin.
            AddShipPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.2f, -3.5f),
                new Vector3(0.3f, 2.0f, 1.8f), hull, "TailFin");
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
    /// Hangar environment hook for the space station (2026-11-29,
    /// Jesse: same hangar GLB for every garage, but the view outside
    /// must reflect the environment — in space, ships flying by).
    /// The hangar model itself is unchanged (HangarView loads the
    /// same GLB everywhere); this just records WHERE the garage is,
    /// so the outside view can key off it. Polls the player
    /// distance to the dock pad: within 25 m the environment is
    /// Space, otherwise Ground (HangarView.Hide also resets it).
    /// The Sky / Underwater values belong to the ocean agent's
    /// stations — same enum, same call.
    /// </summary>
    public class StationDockEnvironment : MonoBehaviour
    {
        private static readonly Vector3 PadPosition = new Vector3(
            JumpGateSystem.StationPosition.x, 262f, JumpGateSystem.StationPosition.z);

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null)
            {
                return;
            }
            Vector3 p = GameManager.Instance.PlayerVehicle.transform.position;
            if (Vector3.Distance(p, PadPosition) <= WorldData.GarageRadius)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Space);
            }
            else if (HangarView.CurrentEnvironment == HangarView.HangarEnvironment.Space)
            {
                HangarView.SetEnvironment(HangarView.HangarEnvironment.Ground);
            }
        }
    }
}
