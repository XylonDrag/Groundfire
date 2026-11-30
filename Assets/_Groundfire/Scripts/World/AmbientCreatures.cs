// Groundfire — ambient creatures (2026-11-29, Jesse: ocean marine
// life + mainland flying creatures, "the animals will be NPCs and
// will remain neutral").
//
// The creatures are ambient NPC life, NOT combat NPCs: they have no
// colliders, no VehicleHealth and no NpcAI, and they never appear in
// NpcSpawner.GetLiveNpcs() — so guns cannot hit them (VehicleWeapon
// only damages through VehicleHealth), missiles cannot lock them
// (lock targets come from GetLiveNpcs), the 3-hit hostility rule and
// the police trigger can never touch them. Neutral is structural,
// not a flag — "for now" costs nothing to keep, and if Jesse ever
// wants them hostile it is a deliberate new system, not a flip.
//
// What lives where (all code-built from primitives, one combined mesh
// + one material per kind, shared across instances — ~38 creatures,
// ~38 draw calls, no per-frame allocation):
//   Fish (12, 3 schools of 4): shallow water by the bridge, over the
//     trench, open ocean east. Depths -5..-60 m.
//   Sharks (3): patrolling the bridge line, -10..-18 m.
//   Whales (2): deep water over the trench / south-east, -60..-120 m.
//   Birds (10): flocks over the mainland towns + world centre, 30-80 m.
//   Pterodactyls (4): soaring over the mainland, 60-150 m; one pair
//     orbits the sky station so the hangar view there has flying
//     animals outside the doors, as Jesse asked.
//   Sky flyers (4): ships/vehicles circling the sky station at
//     195-225 m — the sky-station hangar view's flying traffic.
//   Submersibles (3): underwater craft circling the deep-water
//     station pad, -9961..-9985 m (2026-11-30: was -960..-990 m —
//     moved down with the pad to -9998 m; same 11-39 m above the
//     pad as before) — the water-station hangar view's underwater
//     traffic, next to the marine life.
//
// Movement is cheap circular drift: each creature orbits a home
// centre at its own radius/speed with a vertical bob. No AI, no
// steering, no collision. They keep swimming/flying while the player
// is in a garage (Update runs regardless), so the hangar views stay
// alive: rig sees ocean + bridge (+ fish/sharks below the deck),
// sky sees flyers + pterodactyls, water sees submersibles + fish.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class CreatureSpawner : MonoBehaviour
    {
        private static CreatureSpawner instance;
        public static CreatureSpawner Instance
        {
            get { return instance; }
        }

        /// <summary>How many ambient creatures exist (verify scripts).</summary>
        public static int CreatureCount
        {
            get { return instance != null ? instance.creatures.Count : 0; }
        }

        /// <summary>
        /// Creates the spawner GameObject when the scene has none (same
        /// pattern as NpcSpawner.Ensure). Called from
        /// TerrainGenerator.Awake, after OceanBuilder.Ensure(). Idempotent.
        /// </summary>
        public static void Ensure()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("CreatureSpawner");
            go.AddComponent<CreatureSpawner>();
        }

        private enum Kind { Fish, Shark, Whale, Bird, Pterodactyl, SkyFlyer, Submersible }

        private struct Creature
        {
            public Transform transform;
            public Vector3 centre;
            public float radius;
            public float angularSpeed;
            public float phase;
            public float baseY;
            public float bobAmp;
            public float bobFreq;
        }

        private readonly List<Creature> creatures = new List<Creature>();
        private float elapsed;

        private void Awake()
        {
            instance = this;
            BuildPrototypes();
            SpawnAll();
        }

        // ------------------------------------------------------------------
        // Prototype meshes (one combined mesh + one material per kind).
        // Built nose +Z, so yaw = Atan2(dir.x, dir.z) faces travel.
        // ------------------------------------------------------------------
        private readonly Dictionary<Kind, Mesh> meshes = new Dictionary<Kind, Mesh>();
        private readonly Dictionary<Kind, Material> materials = new Dictionary<Kind, Material>();

        private void BuildPrototypes()
        {
            // Fish: stretched body + flat tail fin.
            meshes[Kind.Fish] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.5f, 0.5f, 0.5f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -0.95f), Quaternion.identity, new Vector3(0.08f, 0.7f, 0.5f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Fish] = WorldMaterials.Get(new Color(0.65f, 0.75f, 0.85f), 0.25f, 0.6f); // 2026-11-29 graphics pass: metallic 0.6 -> 0.25 (no probes — fish read dark underwater)

            // Shark: long body + dorsal fin + tail.
            meshes[Kind.Shark] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(4f, 0.8f, 0.8f)),
                    Matrix4x4.TRS(new Vector3(0f, 0.6f, 0.2f), Quaternion.identity, new Vector3(0.15f, 1f, 1.2f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -2.2f), Quaternion.identity, new Vector3(0.1f, 1.2f, 0.7f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Shark] = WorldMaterials.Get(new Color(0.45f, 0.48f, 0.52f), 0.25f, 0.5f); // 2026-11-29 graphics pass: metallic 0.4 -> 0.25 (no probes)

            // Whale: big body + tail fluke.
            meshes[Kind.Whale] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(12f, 2.5f, 2.5f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -6.4f), Quaternion.identity, new Vector3(0.3f, 0.6f, 4f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Whale] = WorldMaterials.Get(new Color(0.25f, 0.32f, 0.42f), 0.2f, 0.5f); // 2026-11-29 graphics pass: metallic 0.3 -> 0.2 (no probes)

            // Bird: small body + two wings.
            meshes[Kind.Bird] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.8f, 0.3f, 0.3f)),
                    Matrix4x4.TRS(new Vector3(-0.8f, 0.05f, 0f), Quaternion.identity, new Vector3(1.2f, 0.08f, 0.5f)),
                    Matrix4x4.TRS(new Vector3(0.8f, 0.05f, 0f), Quaternion.identity, new Vector3(1.2f, 0.08f, 0.5f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Bird] = WorldMaterials.Get(new Color(0.9f, 0.9f, 0.88f), 0.1f, 0.6f);

            // Pterodactyl: body + broad wings + head + crest. All parts
            // are spheres (one mesh / one material by design): the head
            // is a sphere stretched along Z by its 90° X rotation, so
            // it reads as a beak at distance.
            meshes[Kind.Pterodactyl] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(2.5f, 0.6f, 0.6f)),
                    Matrix4x4.TRS(new Vector3(-2f, 0.1f, 0f), Quaternion.identity, new Vector3(3.5f, 0.1f, 1.2f)),
                    Matrix4x4.TRS(new Vector3(2f, 0.1f, 0f), Quaternion.identity, new Vector3(3.5f, 0.1f, 1.2f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, 1.6f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.5f, 1.2f, 0.5f)),
                    Matrix4x4.TRS(new Vector3(0f, 0.5f, -0.4f), Quaternion.identity, new Vector3(0.15f, 0.8f, 0.6f)),
                }, PropMeshUtil.Sphere);
            materials[Kind.Pterodactyl] = WorldMaterials.Get(new Color(0.45f, 0.38f, 0.30f), 0.2f, 0.5f);

            // Sky flyer: dart body + nose, emissive cyan so it reads as
            // traffic against the sky and glows at night (glow-registered).
            meshes[Kind.SkyFlyer] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.2f, 0.5f, 4f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, 2.4f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.9f, 1.2f, 0.9f)),
                    Matrix4x4.TRS(new Vector3(-0.9f, 0f, -0.5f), Quaternion.identity, new Vector3(1.2f, 0.15f, 1.6f)),
                    Matrix4x4.TRS(new Vector3(0.9f, 0f, -0.5f), Quaternion.identity, new Vector3(1.2f, 0.15f, 1.6f)),
                }, PropMeshUtil.Cube);
            materials[Kind.SkyFlyer] = WorldMaterials.GetEmissive(new Color(0.20f, 0.70f, 1.0f));

            // Submersible: hull (Unity cylinder is 2 m tall on Y, so
            // scale (2,3,2) + 90° X gives a 6 m hull, 2 m across, along
            // Z) + tower + prop disc.
            meshes[Kind.Submersible] = Combine(
                new Matrix4x4[] {
                    Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(2f, 3f, 2f)),
                    Matrix4x4.TRS(new Vector3(0f, 1.2f, 0.5f), Quaternion.identity, new Vector3(1f, 1f, 2f)),
                    Matrix4x4.TRS(new Vector3(0f, 0f, -3.4f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.4f, 0.6f, 1.4f)),
                }, PropMeshUtil.Cylinder);
            materials[Kind.Submersible] = WorldMaterials.Get(new Color(0.85f, 0.65f, 0.15f), 0.3f, 0.6f); // 2026-11-29 graphics pass: metallic 0.5 -> 0.3 (no probes)
        }

        private static Mesh Combine(Matrix4x4[] matrices, Mesh source)
        {
            return PropMeshUtil.Combine(new List<Matrix4x4>(matrices), source);
        }

        // ------------------------------------------------------------------
        // Spawning
        // ------------------------------------------------------------------
        private void SpawnAll()
        {
            System.Random rng = new System.Random(1337);
            // Fish schools: by the bridge, over the trench, open ocean.
            Vector3[] schools = new Vector3[]
            {
                new Vector3(0f, -6f, -760f),
                new Vector3(-150f, -40f, -800f),
                new Vector3(300f, -8f, -900f),
            };
            foreach (Vector3 school in schools)
            {
                for (int i = 0; i < 4; i++)
                {
                    Spawn(Kind.Fish, school,
                        12f + (float)rng.NextDouble() * 12f,
                        0.10f + (float)rng.NextDouble() * 0.08f,
                        school.y - 4f + (float)rng.NextDouble() * 8f,
                        1.5f, 0.5f, rng);
                }
            }
            // Sharks patrolling the bridge line.
            Vector3[] sharkHomes = new Vector3[]
            {
                new Vector3(0f, -12f, -780f),
                new Vector3(100f, -15f, -850f),
                new Vector3(-100f, -12f, -820f),
            };
            foreach (Vector3 home in sharkHomes)
            {
                Spawn(Kind.Shark, home,
                    30f + (float)rng.NextDouble() * 20f,
                    0.06f + (float)rng.NextDouble() * 0.03f,
                    home.y - 3f + (float)rng.NextDouble() * 6f,
                    1f, 0.3f, rng);
            }
            // Whales, deep.
            Spawn(Kind.Whale, new Vector3(-150f, -80f, -850f),
                60f, 0.03f, -80f, 4f, 0.15f, rng);
            Spawn(Kind.Whale, new Vector3(200f, -100f, -900f),
                60f, 0.025f, -100f, 5f, 0.12f, rng);
            // Birds over the mainland towns + world centre.
            Vector3[] birdHomes = new Vector3[]
            {
                new Vector3(-600f, 40f, -600f),
                new Vector3(600f, 50f, -500f),
                new Vector3(0f, 45f, 600f),
                new Vector3(0f, 60f, 0f),
            };
            for (int i = 0; i < 10; i++)
            {
                Vector3 home = birdHomes[i % birdHomes.Length];
                Spawn(Kind.Bird, home,
                    60f + (float)rng.NextDouble() * 40f,
                    0.12f + (float)rng.NextDouble() * 0.08f,
                    home.y - 10f + (float)rng.NextDouble() * 20f,
                    3f, 0.6f, rng);
            }
            // Pterodactyls: mainland + a pair orbiting the sky station.
            Spawn(Kind.Pterodactyl, new Vector3(0f, 120f, 0f),
                100f, 0.05f, 120f, 6f, 0.25f, rng);
            Spawn(Kind.Pterodactyl, new Vector3(0f, 210f, 0f),
                25f, 0.08f, 210f, 4f, 0.3f, rng);
            Spawn(Kind.Pterodactyl, new Vector3(-600f, 100f, -600f),
                90f, 0.05f, 100f, 5f, 0.25f, rng);
            Spawn(Kind.Pterodactyl, new Vector3(600f, 110f, -500f),
                90f, 0.05f, 110f, 5f, 0.25f, rng);
            // Sky flyers circling the sky station (hangar-view traffic).
            for (int i = 0; i < 4; i++)
            {
                Spawn(Kind.SkyFlyer, new Vector3(0f, 200f, 0f),
                    30f + i * 5f,
                    0.14f + i * 0.02f,
                    195f + i * 10f,
                    2f, 0.4f, rng);
            }
            // Submersibles circling the deep-water station pad.
            for (int i = 0; i < 3; i++)
            {
                Spawn(Kind.Submersible, new Vector3(-150f, -9975f, -950f),
                    25f + i * 5f,
                    0.10f + i * 0.02f,
                    -9985f + i * 12f,
                    2f, 0.3f, rng);
            }
        }

        private void Spawn(Kind kind, Vector3 centre, float radius, float angularSpeed,
            float baseY, float bobAmp, float bobFreq, System.Random rng)
        {
            GameObject go = new GameObject("Creature_" + kind + "_" + creatures.Count);
            go.transform.SetParent(transform, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = meshes[kind];
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = materials[kind];
            // No collider, no health, no AI — ambient by construction.
            Creature c = new Creature();
            c.transform = go.transform;
            c.centre = centre;
            c.radius = radius;
            c.angularSpeed = angularSpeed;
            c.phase = (float)rng.NextDouble() * Mathf.PI * 2f;
            c.baseY = baseY;
            c.bobAmp = bobAmp;
            c.bobFreq = bobFreq;
            creatures.Add(c);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            for (int i = 0; i < creatures.Count; i++)
            {
                Creature c = creatures[i];
                float angle = c.phase + elapsed * c.angularSpeed;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                Vector3 pos = new Vector3(
                    c.centre.x + cos * c.radius,
                    c.baseY + Mathf.Sin(elapsed * c.bobFreq + c.phase) * c.bobAmp,
                    c.centre.z + sin * c.radius);
                c.transform.position = pos;
                // Face the direction of travel: d/dAngle = (-sin, 0, cos).
                float yaw = Mathf.Atan2(-sin, cos) * Mathf.Rad2Deg;
                c.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }
    }
}
