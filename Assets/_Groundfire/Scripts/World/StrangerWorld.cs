// Groundfire — Stranger system (v599, Jesse 2026-12-28):
// planet Stranger Things, themed as the Upside Down.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// v599 (Jesse): the Stranger system — one planet,
    /// Stranger Things, themed as the Upside Down.
    /// Jesse-supplied Demogorgon meshes running
    /// the ground (v620, grey flesh / red petal head),
    /// Jesse-supplied Mind Flayer mesh looming
    /// in the sky (v619, black-smoke texture), vines
    /// everywhere, floating decay debris drifting like
    /// snowflakes, and a constant storm whose red lightning
    /// strikes the ground. Travel is the normal channels
    /// (Galaxy Map own category, Khador, DEST, system
    /// jumpgate at the sole planet) — the world rides the
    /// generic-planet machinery like every appended world.
    /// </summary>
    public static class StrangerData
    {
        public static readonly DuneData.PlanetInfo Planet =
            new DuneData.PlanetInfo
            {
                World = WorldId.StrangerThings,
                Name = "Stranger Things",
                Subtitle = "19 stations — the Upside Down, Demogorgons, red storm",
                AccentColor = new Color(0.62f, 0.10f, 0.10f, 1f),
                GroundTowns = new string[]
                {
                    "Hawkins", "Starcourt", "Creel House",
                    "Byers House", "Hawkins Lab", "Castle Byers",
                    "Lovers Lake", "Forest Hills",
                },
                SkyStationName = "Stranger Things Highport",
            };
    }

    public class StrangerWorld : MonoBehaviour
    {
        private static StrangerWorld s_instance;
        private static bool s_built;
        private Transform root;
        private readonly List<Creature> creatures =
            new List<Creature>();
        private readonly List<Transform> debris =
            new List<Transform>();
        private readonly List<float> debrisPhase =
            new List<float>();
        private Transform skyEntity;
        private Mesh demoMesh;
        private Material demoMat;
        private readonly List<Transform> skyLegs =
            new List<Transform>();
        private readonly List<LineRenderer> bolts =
            new List<LineRenderer>();
        private readonly List<float> boltLife =
            new List<float>();
        private Light stormLight;
        private float boltTimer;
        private bool wasHere;
        // v667 (Jesse video 2026-12-31): Stranger planet FPS.
        // Vines/spires/pools/mist were ~2,400 individual
        // shadow-casting GameObjects (520 vine clusters x
        // main+2 branches+climb, 150 spires x2, 190 pools,
        // 110 fog banks) — thousands of draw calls and shadow
        // casters on one planet. They are now GPU-instanced:
        // one draw call per material chunk (<=1023 instances),
        // no shadow casting, no per-object Transform. More
        // vines than before, a fraction of the cost.
        private class InstancedSet
        {
            public Mesh Mesh;
            public Material Mat;
            public readonly List<Matrix4x4> Local =
                new List<Matrix4x4>();
            public Matrix4x4[][] Chunks;
        }
        private readonly List<InstancedSet> instancedSets =
            new List<InstancedSet>();
        private Vector3 instancedRootPos;
        private bool instancedWorldValid;
        private readonly List<float> debrisGroundY =
            new List<float>();
        private readonly System.Random rng =
            new System.Random(19831106);

        private class Creature
        {
            public Transform Root;
            public Transform Head;
            public Transform ArmL;
            public Transform ArmR;
            public Transform LegL;
            public Transform LegR;
            public Transform Mesh; // supplied-mesh body (v620)
            public Vector3 Pos;      // local coords
            public float HeadingDeg;
            public float Phase;
            public float Retarget;
            public float BiteCooldown;
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (s_instance != null) return;
            GameObject go = new GameObject("StrangerWorld");
            s_instance = go.AddComponent<StrangerWorld>();
            DontDestroyOnLoad(go);
        }

        private static Material Mat(Color c, float emission)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            Material m = new Material(sh);
            m.color = c;
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }

        private static Transform Prim(Transform parent,
            PrimitiveType type, Vector3 pos, Vector3 scale,
            Vector3 euler, Material mat, string name)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                // v667: dressing never casts/receives shadows —
                // shadow-map redraw of thousands of primitives
                // was a frame-rate sink on this planet.
                r.shadowCastingMode = UnityEngine.Rendering
                    .ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go.transform;
        }

        private float GroundY(float localX, float localZ)
        {
            return TerrainGenerator.SampleHeight(
                localX + WorldData.WorldOffsetFor(WorldId.StrangerThings),
                localZ);
        }

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            GameObject tmp = GameObject.CreatePrimitive(type);
            Mesh mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            return mesh;
        }

        private InstancedSet NewSet(Mesh mesh, Material mat)
        {
            mat.enableInstancing = true;
            InstancedSet set = new InstancedSet
            {
                Mesh = mesh,
                Mat = mat,
            };
            instancedSets.Add(set);
            return set;
        }

        private static void AddInstance(InstancedSet set,
            Vector3 pos, Vector3 scale, Vector3 euler)
        {
            set.Local.Add(Matrix4x4.TRS(pos,
                Quaternion.Euler(euler), scale));
        }

        private void FinalizeInstancedSets()
        {
            for (int i = 0; i < instancedSets.Count; i++)
            {
                InstancedSet set = instancedSets[i];
                int chunks = (set.Local.Count + 1022) / 1023;
                set.Chunks = new Matrix4x4[chunks][];
                for (int c = 0; c < chunks; c++)
                {
                    int n = Mathf.Min(1023,
                        set.Local.Count - c * 1023);
                    set.Chunks[c] = new Matrix4x4[n];
                }
            }
            instancedWorldValid = false;
        }

        private void DrawInstancedSets()
        {
            if (root == null) return;
            if (!instancedWorldValid
                || root.position != instancedRootPos)
            {
                // Local matrices ride the floating-origin root;
                // world matrices rebuild only when it moves.
                instancedRootPos = root.position;
                Matrix4x4 rootM = Matrix4x4.Translate(root.position);
                for (int i = 0; i < instancedSets.Count; i++)
                {
                    InstancedSet set = instancedSets[i];
                    if (set.Chunks == null) continue;
                    for (int c = 0; c < set.Chunks.Length; c++)
                    {
                        Matrix4x4[] chunk = set.Chunks[c];
                        for (int j = 0; j < chunk.Length; j++)
                        {
                            chunk[j] = rootM
                                * set.Local[c * 1023 + j];
                        }
                    }
                }
                instancedWorldValid = true;
            }
            for (int i = 0; i < instancedSets.Count; i++)
            {
                InstancedSet set = instancedSets[i];
                if (set.Chunks == null) continue;
                for (int c = 0; c < set.Chunks.Length; c++)
                {
                    Graphics.DrawMeshInstanced(set.Mesh, 0,
                        set.Mat, set.Chunks[c],
                        set.Chunks[c].Length, null,
                        UnityEngine.Rendering.ShadowCastingMode.Off,
                        false);
                }
            }
        }

        private void Build()
        {
            s_built = true;
            GameObject rootGo = new GameObject("StrangerWorldRoot");
            root = rootGo.transform;
            root.position = new Vector3(
                WorldData.WorldOffsetFor(WorldId.StrangerThings), 0f, 0f);

            Material flesh = Mat(new Color(0.32f, 0.26f, 0.22f), 0f);
            Material fleshDark = Mat(new Color(0.16f, 0.13f, 0.12f), 0f);
            Material mouth = Mat(new Color(0.55f, 0.12f, 0.12f), 0.35f);
            Material vine = Mat(new Color(0.05f, 0.012f, 0.016f), 0.45f);
            Material vinePale = Mat(new Color(0.38f, 0.05f, 0.055f), 0.70f);
            Material spore = Mat(new Color(0.75f, 0.74f, 0.68f), 0.25f);
            Material shadow = Mat(new Color(0.008f, 0.004f, 0.006f), 0f);
            Material basalt = Mat(new Color(0.045f, 0.035f, 0.04f), 0.04f);
            Material pool = Mat(new Color(0.72f, 0.04f, 0.045f), 1.25f);
            Material mist = Mat(new Color(0.62f, 0.58f, 0.60f, 0.16f), 0f);
            mist.SetFloat("_Surface", 1f);
            mist.SetFloat("_SrcBlend", 5f);
            mist.SetFloat("_DstBlend", 10f);
            mist.SetFloat("_ZWrite", 0f);
            mist.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mist.renderQueue = 3000;

            Mesh cylMesh = PrimitiveMesh(PrimitiveType.Cylinder);
            Mesh sphereMesh = PrimitiveMesh(PrimitiveType.Sphere);
            InstancedSet vineDarkSet = NewSet(cylMesh, vine);
            InstancedSet vinePaleSet = NewSet(cylMesh, vinePale);
            InstancedSet basaltSet = NewSet(cylMesh, basalt);
            InstancedSet basaltTipSet = NewSet(sphereMesh, basalt);
            InstancedSet poolSet = NewSet(cylMesh, pool);
            InstancedSet mistSet = NewSet(sphereMesh, mist);

            // Vines everywhere: creeping ground tendrils and
            // climbing strands across the land rect, seeded.
            for (int i = 0; i < 700; i++)
            {
                float x = -2600f + (float)rng.NextDouble() * 5600f;
                float z = -650f + (float)rng.NextDouble() * 3600f;
                float y = GroundY(x, z);
                if (y < 1f) continue; // land only
                float len = 22f + (float)rng.NextDouble() * 70f;
                float yaw = (float)rng.NextDouble() * 360f;
                InstancedSet vm = (i % 2 == 0)
                    ? vinePaleSet : vineDarkSet;
                AddInstance(vm,
                    new Vector3(x, y + 0.55f, z),
                    new Vector3(2.7f, len * 0.5f, 2.7f),
                    new Vector3(90f, yaw, 0f));
                // Branching tendrils so the vines read as one
                // black-red network webbing the whole planet
                // (Jesse reference image 2026-12-30), not
                // scattered sticks.
                for (int b = 0; b < 3; b++)
                {
                    float bl = len * (0.35f + (float)rng.NextDouble() * 0.4f);
                    float byaw = yaw + ((float)rng.NextDouble() * 110f - 55f);
                    float off = (float)rng.NextDouble() * len * 0.5f;
                    float rad = yaw * Mathf.Deg2Rad;
                    AddInstance(vm,
                        new Vector3(x + Mathf.Sin(rad) * off, y + 0.45f,
                            z + Mathf.Cos(rad) * off),
                        new Vector3(1.7f, bl * 0.5f, 1.7f),
                        new Vector3(90f, byaw, 0f));
                }
                if (i % 2 == 0)
                {
                    float h = 6f + (float)rng.NextDouble() * 16f;
                    AddInstance(vm,
                        new Vector3(x, y + h * 0.5f, z),
                        new Vector3(1.1f, h * 0.5f, 1.1f),
                        new Vector3((float)rng.NextDouble() * 24f - 12f,
                            yaw, (float)rng.NextDouble() * 24f - 12f));
                }
            }

            // Reference look (Jesse 2026-12-29): jagged black
            // basalt spires, glowing red pools in the hollows,
            // and low pale fog banks drifting over black-red
            // vine terrain under a blood-red storm sky.
            for (int i = 0; i < 150; i++)
            {
                float x = -2600f + (float)rng.NextDouble() * 5600f;
                float z = -650f + (float)rng.NextDouble() * 3600f;
                float y = GroundY(x, z);
                if (y < 1f) continue;
                float h = 22f + (float)rng.NextDouble() * 95f;
                float w = 2.2f + (float)rng.NextDouble() * 5.5f;
                float lean = (float)rng.NextDouble() * 14f - 7f;
                AddInstance(basaltSet,
                    new Vector3(x, y + h * 0.42f, z),
                    new Vector3(w, h * 0.42f, w),
                    new Vector3(lean, (float)rng.NextDouble() * 360f, lean));
                AddInstance(basaltTipSet,
                    new Vector3(x, y + h * 0.88f, z),
                    new Vector3(w * 0.55f, h * 0.30f, w * 0.55f),
                    new Vector3(lean, 0f, lean));
            }
            for (int i = 0; i < 190; i++)
            {
                float x = -2600f + (float)rng.NextDouble() * 5600f;
                float z = -650f + (float)rng.NextDouble() * 3600f;
                float y = GroundY(x, z);
                if (y < 0.5f) continue;
                float r = 14f + (float)rng.NextDouble() * 75f;
                AddInstance(poolSet,
                    new Vector3(x, y + 0.30f, z),
                    new Vector3(r, 0.30f, r * (0.55f + (float)rng.NextDouble() * 0.6f)),
                    new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            }
            for (int i = 0; i < 60; i++)
            {
                float x = -2600f + (float)rng.NextDouble() * 5600f;
                float z = -650f + (float)rng.NextDouble() * 3600f;
                float y = Mathf.Max(GroundY(x, z), 0f)
                    + 3f + (float)rng.NextDouble() * 14f;
                float r = 60f + (float)rng.NextDouble() * 170f;
                AddInstance(mistSet,
                    new Vector3(x, y, z),
                    new Vector3(r, 4f + (float)rng.NextDouble() * 7f, r * 0.55f),
                    new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
            }

            // Floating decay debris, snowflake-like: pale
            // flakes drifting around the land, recycled in
            // Update so the fall never ends.
            for (int i = 0; i < 120; i++)
            {
                float x = -2400f + (float)rng.NextDouble() * 5200f;
                float z = -600f + (float)rng.NextDouble() * 3400f;
                float y = Mathf.Max(GroundY(x, z), 0f)
                    + 2f + (float)rng.NextDouble() * 60f;
                float s = 0.25f + (float)rng.NextDouble() * 0.8f;
                Transform flake = Prim(root, PrimitiveType.Cube,
                    new Vector3(x, y, z),
                    new Vector3(s, s * 0.12f, s),
                    new Vector3((float)rng.NextDouble() * 180f,
                        (float)rng.NextDouble() * 180f, 0f),
                    spore, "DecayFlake");
                debris.Add(flake);
                debrisPhase.Add((float)rng.NextDouble() * 6.28f);
                debrisGroundY.Add(Mathf.Max(GroundY(x, z), 0f));
            }

            // Demogorgons on the ground (v620, Jesse
            // 2026-12-29): Jesse's supplied GLB mesh,
            // baked with smooth normals, box-projected
            // UVs and an embedded flesh texture (grey-
            // pink veined body, deep-red petal head)
            // matching his reference image. One shared
            // mesh/material for all 14; procedural
            // creature remains only as missing-asset
            // fallback.
            FinalizeInstancedSets();

            TextAsset demoAsset = Resources.Load<TextAsset>(
                "Stranger/Demogorgon.glb");
            GlbLoadResult demo = demoAsset != null
                ? RuntimeGlbLoader.LoadGlb(demoAsset.bytes, "")
                : null;
            if (demo != null && demo.Mesh != null)
            {
                demoMesh = demo.Mesh;
                demoMat = Mat(new Color(0.92f, 0.90f, 0.90f), 0f);
                if (demo.BaseColorTexture != null)
                {
                    demoMat.mainTexture = demo.BaseColorTexture;
                    demoMat.SetTexture("_BaseMap",
                        demo.BaseColorTexture);
                }
                demoMat.SetFloat("_Metallic", 0f);
                demoMat.SetFloat("_Smoothness", 0.35f);
            }
            for (int i = 0; i < 14; i++)
            {
                float x = -1800f + (float)rng.NextDouble() * 4200f;
                float z = -400f + (float)rng.NextDouble() * 3000f;
                creatures.Add(BuildCreature(
                    new Vector3(x, 0f, z), flesh, fleshDark, mouth));
            }

            // Mind Flayer in the sky (v619, Jesse
            // 2026-12-29): Jesse's supplied GLB mesh,
            // baked with smooth normals, box-projected
            // UVs and an embedded black-smoke texture
            // matching his reference image. Loaded via
            // RuntimeGlbLoader; procedural silhouette
            // remains only as a missing-asset fallback.
            GameObject skyGo = new GameObject("Mind Flayer");
            skyGo.transform.SetParent(root, false);
            skyEntity = skyGo.transform;
            skyEntity.localPosition = new Vector3(400f, 700f, 1500f);
            TextAsset flayerAsset = Resources.Load<TextAsset>(
                "Stranger/MindFlayer.glb");
            GlbLoadResult flayer = flayerAsset != null
                ? RuntimeGlbLoader.LoadGlb(flayerAsset.bytes, "")
                : null;
            if (flayer != null && flayer.Mesh != null)
            {
                GameObject meshGo = new GameObject("MindFlayerMesh");
                meshGo.transform.SetParent(skyEntity, false);
                // Mesh bbox ~1.66 x 1.73 x 2.0, front +Z,
                // head spike up: 700x looms ~1160 m wide,
                // feet near the ground, head in the storm.
                meshGo.transform.localScale =
                    new Vector3(700f, 700f, 700f);
                MeshFilter mf = meshGo.AddComponent<MeshFilter>();
                mf.sharedMesh = flayer.Mesh;
                MeshRenderer mr =
                    meshGo.AddComponent<MeshRenderer>();
                Material smoke = Mat(
                    new Color(0.55f, 0.54f, 0.58f), 0f);
                if (flayer.BaseColorTexture != null)
                {
                    smoke.mainTexture = flayer.BaseColorTexture;
                    smoke.SetTexture("_BaseMap",
                        flayer.BaseColorTexture);
                }
                smoke.SetFloat("_Metallic", 0f);
                smoke.SetFloat("_Smoothness", 0.08f);
                mr.sharedMaterial = smoke;
                mr.shadowCastingMode = UnityEngine.Rendering
                    .ShadowCastingMode.Off;
            }
            else
            {
                Prim(skyEntity, PrimitiveType.Sphere,
                    Vector3.zero, new Vector3(460f, 170f, 210f),
                    Vector3.zero, shadow, "SkyBody");
            }

            // Red lightning pool + storm flash light.
            for (int i = 0; i < 6; i++)
            {
                GameObject boltGo = new GameObject("RedBolt" + i);
                boltGo.transform.SetParent(root, false);
                LineRenderer lr = boltGo.AddComponent<LineRenderer>();
                lr.positionCount = 9;
                lr.startWidth = 2.6f;
                lr.endWidth = 0.5f;
                lr.material = Mat(new Color(1f, 0.15f, 0.1f), 2.2f);
                lr.enabled = false;
                bolts.Add(lr);
                boltLife.Add(0f);
            }
            GameObject lightGo = new GameObject("StormLight");
            lightGo.transform.SetParent(root, false);
            stormLight = lightGo.AddComponent<Light>();
            stormLight.type = LightType.Point;
            stormLight.color = new Color(1f, 0.25f, 0.2f);
            stormLight.range = 900f;
            stormLight.intensity = 0f;
        }

        private Creature BuildCreature(Vector3 pos,
            Material flesh, Material fleshDark, Material mouth)
        {
            GameObject go = new GameObject("Demogorgon");
            go.transform.SetParent(root, false);
            Creature c = new Creature
            {
                Root = go.transform,
                Pos = pos,
                HeadingDeg = (float)rng.NextDouble() * 360f,
                Phase = (float)rng.NextDouble() * 6.28f,
            };
            if (demoMesh != null)
            {
                GameObject meshGo =
                    new GameObject("DemogorgonMesh");
                meshGo.transform.SetParent(c.Root, false);
                // Mesh bbox ~1.53 x 1.98 x 1.09, front
                // +Z, feet at y -0.99: 2.4x stands ~4.75 m
                // like the procedural creature it replaces.
                meshGo.transform.localPosition =
                    new Vector3(0f, 2.38f, 0f);
                meshGo.transform.localScale =
                    new Vector3(2.4f, 2.4f, 2.4f);
                MeshFilter mf = meshGo.AddComponent<MeshFilter>();
                mf.sharedMesh = demoMesh;
                MeshRenderer mr =
                    meshGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = demoMat;
                mr.shadowCastingMode = UnityEngine.Rendering
                    .ShadowCastingMode.Off;
                c.Mesh = meshGo.transform;
                return c;
            }
            // Procedural fallback: hunched torso, long
            // arms, digitigrade legs, petal head.
            Prim(c.Root, PrimitiveType.Capsule,
                new Vector3(0f, 2.6f, 0f),
                new Vector3(1.15f, 1.5f, 0.85f),
                new Vector3(18f, 0f, 0f), flesh, "Torso");
            GameObject headGo = new GameObject("PetalHead");
            headGo.transform.SetParent(c.Root, false);
            headGo.transform.localPosition = new Vector3(0f, 4.15f, 0.45f);
            c.Head = headGo.transform;
            Prim(c.Head, PrimitiveType.Sphere,
                Vector3.zero, new Vector3(0.85f, 0.85f, 0.85f),
                Vector3.zero, fleshDark, "HeadCore");
            for (int p = 0; p < 5; p++)
            {
                float a = p * 72f;
                GameObject petalGo = new GameObject("Petal" + p);
                petalGo.transform.SetParent(c.Head, false);
                petalGo.transform.localRotation =
                    Quaternion.Euler(0f, 0f, a);
                Prim(petalGo.transform, PrimitiveType.Sphere,
                    new Vector3(0f, 0.85f, 0.18f),
                    new Vector3(0.62f, 1.15f, 0.16f),
                    new Vector3(-38f, 0f, 0f), mouth, "Petal");
            }
            c.ArmL = Limb(c.Root, new Vector3(-0.85f, 3.3f, 0.1f),
                flesh, "ArmL");
            c.ArmR = Limb(c.Root, new Vector3(0.85f, 3.3f, 0.1f),
                flesh, "ArmR");
            c.LegL = Limb(c.Root, new Vector3(-0.42f, 1.9f, 0f),
                fleshDark, "LegL");
            c.LegR = Limb(c.Root, new Vector3(0.42f, 1.9f, 0f),
                fleshDark, "LegR");
            return c;
        }

        private Transform Limb(Transform parent, Vector3 pivot,
            Material mat, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pivot;
            Prim(go.transform, PrimitiveType.Capsule,
                new Vector3(0f, -0.95f, 0f),
                new Vector3(0.34f, 1.0f, 0.34f),
                Vector3.zero, mat, name + "Mesh");
            Prim(go.transform, PrimitiveType.Sphere,
                new Vector3(0f, -2.05f, 0.12f),
                new Vector3(0.3f, 0.55f, 0.3f),
                new Vector3(180f, 0f, 0f), mat, name + "Claw");
            return go.transform;
        }

        private void Update()
        {
            bool here = GameManager.CurrentWorld == WorldId.StrangerThings
                && !JumpGateSystem.IsInSpace;
            if (here && !s_built) Build();
            if (root != null
                && root.gameObject.activeSelf != here)
            {
                root.gameObject.SetActive(here);
            }
            if (here) DrawInstancedSets();
            if (!here)
            {
                wasHere = false;
                return;
            }
            if (!wasHere)
            {
                wasHere = true;
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("Stranger Things — the Upside Down. Demogorgons hunt here.", 6f);
                }
            }

            float dt = Time.deltaTime;
            float t = Time.time;
            GameManager gm = GameManager.Instance;
            Vector3 playerLocal = Vector3.zero;
            bool hasPlayer = gm != null && gm.PlayerVehicle != null;
            if (hasPlayer)
            {
                playerLocal = gm.PlayerVehicle.transform.position
                    - new Vector3(
                        WorldData.WorldOffsetFor(WorldId.StrangerThings),
                        0f, 0f);
            }

            // Creatures roam; near the player they hunt.
            for (int i = 0; i < creatures.Count; i++)
            {
                Creature c = creatures[i];
                c.Retarget -= dt;
                c.BiteCooldown -= dt;
                float speed = 7f;
                if (hasPlayer)
                {
                    Vector3 toPlayer = playerLocal - c.Pos;
                    toPlayer.y = 0f;
                    float dist = toPlayer.magnitude;
                    if (dist < 160f && dist > 0.01f)
                    {
                        c.HeadingDeg = Mathf.Atan2(
                            toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
                        speed = 15f;
                        if (dist < 7f && c.BiteCooldown <= 0f
                            && playerLocal.y
                                - GroundY(c.Pos.x, c.Pos.z) < 9f)
                        {
                            c.BiteCooldown = 1.6f;
                            gm.PlayerVehicle.ApplyDamage(12f);
                        }
                    }
                    else if (c.Retarget <= 0f)
                    {
                        c.Retarget = 3f
                            + (float)rng.NextDouble() * 5f;
                        c.HeadingDeg += (float)rng.NextDouble()
                            * 160f - 80f;
                    }
                }
                float rad = c.HeadingDeg * Mathf.Deg2Rad;
                c.Pos += new Vector3(
                    Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * speed * dt;
                c.Pos.x = Mathf.Clamp(c.Pos.x, -2800f, 3000f);
                c.Pos.z = Mathf.Clamp(c.Pos.z, -680f, 2980f);
                float gy = GroundY(c.Pos.x, c.Pos.z);
                if (gy < 0.5f)
                {
                    c.HeadingDeg += 140f;
                    gy = Mathf.Max(gy, 0.5f);
                }
                float run = t * (speed > 8f ? 9f : 5f) + c.Phase;
                c.Root.localPosition = new Vector3(
                    c.Pos.x, gy + Mathf.Abs(Mathf.Sin(run)) * 0.35f,
                    c.Pos.z);
                c.Root.localRotation =
                    Quaternion.Euler(0f, c.HeadingDeg, 0f);
                float swing = Mathf.Sin(run) * 42f;
                if (c.Mesh != null)
                {
                    // Supplied mesh has no limb rig: run
                    // lean/sway + breathing pulse instead.
                    c.Mesh.localRotation = Quaternion.Euler(
                        7f + Mathf.Sin(run) * 5f, 0f,
                        Mathf.Sin(run * 0.5f) * 3.5f);
                    float pulse = 2.4f * (1f + Mathf.Max(0f,
                        Mathf.Sin(t * 1.7f + c.Phase)) * 0.03f);
                    c.Mesh.localScale =
                        new Vector3(pulse, pulse, pulse);
                }
                else
                {
                    c.ArmL.localRotation =
                        Quaternion.Euler(swing, 0f, 8f);
                    c.ArmR.localRotation =
                        Quaternion.Euler(-swing, 0f, -8f);
                    c.LegL.localRotation =
                        Quaternion.Euler(-swing, 0f, 0f);
                    c.LegR.localRotation =
                        Quaternion.Euler(swing, 0f, 0f);
                    float open = 1f + Mathf.Max(0f,
                        Mathf.Sin(t * 1.7f + c.Phase)) * 0.45f;
                    c.Head.localScale =
                        new Vector3(open, open, open);
                }
            }

            // Decay flakes drift down and sideways, recycled.
            for (int i = 0; i < debris.Count; i++)
            {
                Transform f = debris[i];
                Vector3 p = f.localPosition;
                p.y -= dt * 1.6f;
                p.x += Mathf.Sin(t * 0.7f + debrisPhase[i]) * dt * 2.2f;
                p.z += Mathf.Cos(t * 0.55f + debrisPhase[i]) * dt * 1.6f;
                float gy = debrisGroundY[i];
                if (p.y < gy + 0.4f)
                {
                    if (hasPlayer)
                    {
                        p.x = playerLocal.x
                            + ((float)rng.NextDouble() - 0.5f) * 700f;
                        p.z = playerLocal.z
                            + ((float)rng.NextDouble() - 0.5f) * 700f;
                    }
                    debrisGroundY[i] =
                        Mathf.Max(GroundY(p.x, p.z), 0f);
                    p.y = debrisGroundY[i]
                        + 45f + (float)rng.NextDouble() * 40f;
                }
                f.localPosition = p;
                f.Rotate(14f * dt, 23f * dt, 9f * dt);
            }

            // Sky entity slow sway + leg drift.
            if (skyEntity != null)
            {
                skyEntity.localPosition = new Vector3(
                    400f + Mathf.Sin(t * 0.021f) * 260f,
                    700f + Mathf.Sin(t * 0.05f) * 26f,
                    1500f + Mathf.Cos(t * 0.017f) * 200f);
                skyEntity.localRotation = Quaternion.Euler(
                    0f, Mathf.Sin(t * 0.03f) * 14f, 0f);
                for (int i = 0; i < skyLegs.Count; i++)
                {
                    skyLegs[i].localRotation = Quaternion.Euler(
                        Mathf.Sin(t * 0.24f + i * 1.1f) * 4f, 0f,
                        Mathf.Cos(t * 0.19f + i) * 3f);
                }
            }

            // Constant storm: red bolts strike the ground.
            boltTimer -= dt;
            if (boltTimer <= 0f)
            {
                boltTimer = 0.22f + (float)rng.NextDouble() * 0.65f;
                Strike(playerLocal, hasPlayer);
            }
            for (int i = 0; i < bolts.Count; i++)
            {
                if (boltLife[i] > 0f)
                {
                    boltLife[i] -= dt;
                    if (boltLife[i] <= 0f) bolts[i].enabled = false;
                }
            }
            if (stormLight != null)
            {
                stormLight.intensity = Mathf.Max(0f,
                    stormLight.intensity - dt * 2600f);
            }
        }

        private void Strike(Vector3 playerLocal, bool hasPlayer)
        {
            for (int i = 0; i < bolts.Count; i++)
            {
                if (boltLife[i] > 0f) continue;
                float cx = hasPlayer ? playerLocal.x : 0f;
                float cz = hasPlayer ? playerLocal.z : 800f;
                float x = cx + ((float)rng.NextDouble() - 0.5f) * 900f;
                float z = cz + ((float)rng.NextDouble() - 0.5f) * 900f;
                float gy = Mathf.Max(GroundY(x, z), 0f);
                LineRenderer lr = bolts[i];
                for (int s = 0; s < lr.positionCount; s++)
                {
                    float f = s / (float)(lr.positionCount - 1);
                    float jitter = (s == 0 || s == lr.positionCount - 1)
                        ? 0f
                        : ((float)rng.NextDouble() - 0.5f) * 46f;
                    lr.SetPosition(s, new Vector3(
                        x + jitter,
                        gy + f * 520f,
                        z + ((float)rng.NextDouble() - 0.5f) * 30f
                            * (s == 0 ? 0f : 1f)));
                }
                lr.enabled = true;
                boltLife[i] = 0.16f;
                if (stormLight != null)
                {
                    stormLight.transform.localPosition =
                        new Vector3(x, gy + 160f, z);
                    stormLight.intensity = 1400f;
                }
                return;
            }
        }
    }
}
