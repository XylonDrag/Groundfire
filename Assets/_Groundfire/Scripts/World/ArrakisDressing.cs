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
// credits in CreditsUI): WindTrap by Danylo Tyupa, SandDunePatch
// by Helindu, SandwormWavebe by Wavebe, SandwormSolodovnykov by
// solodovnykov — all CC-BY-4.0 Sketchfab, supplied by Jesse. The
// ornithopter / harvester NPCs reuse the garage vehicles
// (VehicleBuilder.BuildDisplayVehicle: visual only, no
// controller/collider — ambient NPCs, not combat targets).
//
// Placement is deterministic (seeded) and town/road-clear.
// Movers only update while the player is on Arrakis.
using System.Collections.Generic;
using UnityEngine;

namespace Groundfire
{
    public class ArrakisDressing : MonoBehaviour
    {
        private static bool s_built;
        private static float s_offsetX;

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
            public Vector3 Target;     // local, harvesters
            public bool HasTarget;
            // Ornithopter orbit
            public bool Orbit;
            public Vector3 OrbitCentre; // local
            public float OrbitRadius;
            public float OrbitAngle;
            public float OrbitAlt;
            public float OrbitDir;
        }

        private readonly List<Mover> movers = new List<Mover>();
        private System.Random rng;

        public static void EnsureBuilt(WorldId world)
        {
            if (world != WorldId.Arrakis || s_built)
            {
                return;
            }
            s_offsetX = WorldData.WorldOffsetFor(WorldId.Arrakis);
            GameObject go = new GameObject("ArrakisDressing");
            ArrakisDressing dressing = go.AddComponent<ArrakisDressing>();
            dressing.Build(go.transform);
            s_built = true;
            Debug.Log("[ArrakisDressing] Arrakis dressing built (wind traps, dune patches, sandworms, ornithopter + harvester NPCs).");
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
            mat.SetFloat("_Smoothness", 0.35f);
            // Source materials are double-sided (Sketchfab);
            // keep both faces so thin sheets never hole.
            mat.SetFloat("_Cull", 0f);
            return mat;
        }

        private GameObject SpawnModel(Transform parent, string resource,
            string name, Vector3 localPos, float yawDeg, float scale)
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
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial =
                ModelMaterial(resource);
            return go;
        }

        private void Build(Transform parent)
        {
            rng = new System.Random(392384);
            BuildWindTraps(parent);
            BuildDunePatches(parent);
            BuildSandworms(parent);
            BuildOrnithopters(parent);
            BuildHarvesters(parent);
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
            // Sink 1.5 m so the base skirt meets sloping sand.
            float y = GroundY(x, z) - 1.5f;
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

        // Sand dune patches level with the ground (Jesse):
        // scattered across the whole map including the old
        // ocean ring, base sunk below the terrain so only the
        // crest field rises out of the desert. Model is
        // 9.86 x 0.84 x 9.86; patches are 150-300 m across.
        // No collider — the terrain height function is the
        // ground truth everywhere (flagged in NOTES_ARRAKIS).
        private void BuildDunePatches(Transform parent)
        {
            List<Vector2> placedAt = new List<Vector2>();
            int placed = 0;
            for (int tries = 0; tries < 3000 && placed < 56; tries++)
            {
                float x = -8600f + (float)rng.NextDouble() * 17200f;
                float z = -6300f + (float)rng.NextDouble() * 14900f;
                if (!ClearOfTowns(x, z, 430f) || !ClearOfRoads(x, z, 190f))
                {
                    continue;
                }
                bool tooClose = false;
                for (int i = 0; i < placedAt.Count; i++)
                {
                    float dx = x - placedAt[i].x;
                    float dz = z - placedAt[i].y;
                    if (dx * dx + dz * dz < 420f * 420f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                {
                    continue;
                }
                float width = 150f + (float)rng.NextDouble() * 150f;
                float scale = width / 9.86f;
                float height = 0.84f * scale;
                float y = GroundY(x, z) - height * 0.55f;
                float yaw = (float)rng.NextDouble() * 360f;
                SpawnModel(parent, "SandDunePatch", "SandDunePatch" + placed,
                    new Vector3(x, y, z), yaw, scale);
                placedAt.Add(new Vector2(x, z));
                placed++;
            }
        }

        // Two sandworm kinds, two of each roaming the land
        // desert. Solodovnykov's is the long body (632 raw,
        // head +Z) scaled to ~200 m, gliding half-buried;
        // Wavebe's is the breaching head in its sand sheet
        // (33.8 raw) scaled to ~88 m across, sheet level with
        // the ground, bobbing as it moves.
        private void BuildSandworms(Transform parent)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = -1800f + i * 3200f;
                float z = 200f + i * 1500f;
                GameObject go = SpawnModel(parent, "SandwormSolodovnykov",
                    "SandwormGreat" + i, new Vector3(x, GroundY(x, z), z),
                    i * 140f, 0.32f);
                if (go != null)
                {
                    movers.Add(new Mover
                    {
                        Root = go.transform,
                        Pos = new Vector3(x, 0f, z),
                        HeadingDeg = i * 140f,
                        Speed = 7f,
                        Phase = i * 2.1f,
                        GroundSink = -7f,
                        BobAmp = 2.5f,
                        BobRate = 0.35f,
                        PitchAmp = 4f,
                    });
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float x = 1500f - i * 3000f;
                float z = -200f + i * 1900f;
                GameObject go = SpawnModel(parent, "SandwormWavebe",
                    "SandwormBreaching" + i, new Vector3(x, GroundY(x, z), z),
                    60f + i * 170f, 2.6f);
                if (go != null)
                {
                    movers.Add(new Mover
                    {
                        Root = go.transform,
                        Pos = new Vector3(x, 0f, z),
                        HeadingDeg = 60f + i * 170f,
                        Speed = 4f,
                        Phase = i * 3.7f,
                        GroundSink = -1.5f,
                        BobAmp = 2f,
                        BobRate = 0.22f,
                        PitchAmp = 2f,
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
                if (ClearOfTowns(x, z, 380f) && ClearOfRoads(x, z, 70f))
                {
                    return new Vector3(x, 0f, z);
                }
            }
            return new Vector3(0f, 0f, 1200f);
        }

        private void Update()
        {
            if (GameManager.CurrentWorld != WorldId.Arrakis)
            {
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
        }

        private void UpdateOrbit(Mover m, float dt, float t)
        {
            m.OrbitAngle += m.OrbitDir * (m.Speed / m.OrbitRadius) * dt;
            float x = m.OrbitCentre.x + Mathf.Cos(m.OrbitAngle) * m.OrbitRadius;
            float z = m.OrbitCentre.z + Mathf.Sin(m.OrbitAngle) * m.OrbitRadius;
            float y = GroundY(x, z) + m.OrbitAlt
                + Mathf.Sin(t * 0.5f + m.Phase) * 4f;
            m.Root.position = new Vector3(x + s_offsetX, y, z);
            // Tangent heading, banked into the turn.
            Vector3 tangent = new Vector3(
                -Mathf.Sin(m.OrbitAngle) * m.OrbitDir, 0f,
                Mathf.Cos(m.OrbitAngle) * m.OrbitDir);
            float yaw = Mathf.Atan2(tangent.x, tangent.z) * Mathf.Rad2Deg;
            m.Root.rotation = Quaternion.Euler(0f, yaw, 0f)
                * Quaternion.Euler(0f, 0f, -18f * m.OrbitDir);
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
            if (m.Pos.x < -2700f || m.Pos.x > 2700f
                || m.Pos.z < -550f || m.Pos.z > 2850f)
            {
                desired = Mathf.Atan2(-m.Pos.x, 1150f - m.Pos.z)
                    * Mathf.Rad2Deg;
            }
            for (int i = 0; i < TownLocal.Length; i++)
            {
                float dx = m.Pos.x - TownLocal[i].x;
                float dz = m.Pos.z - TownLocal[i].z;
                if (dx * dx + dz * dz < 340f * 340f)
                {
                    desired = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    break;
                }
            }
            float turnRate = m.SlopeAlign ? 4f : 7f;
            m.HeadingDeg = Mathf.MoveTowardsAngle(
                m.HeadingDeg, desired, turnRate * dt);
            float rad = m.HeadingDeg * Mathf.Deg2Rad;
            m.Pos += new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad))
                * m.Speed * dt;

            float ground = GroundY(m.Pos.x, m.Pos.z);
            float y = ground + m.GroundSink
                + Mathf.Sin(t * m.BobRate + m.Phase) * m.BobAmp;
            m.Root.position = new Vector3(m.Pos.x + s_offsetX, y, m.Pos.z);

            float pitch = Mathf.Sin(t * m.BobRate + m.Phase + 1.2f)
                * m.PitchAmp;
            float roll = Mathf.Sin(t * m.BobRate * 0.7f + m.Phase) * 2f;
            if (m.SlopeAlign)
            {
                float fore = GroundY(m.Pos.x + Mathf.Sin(rad) * 18f,
                    m.Pos.z + Mathf.Cos(rad) * 18f);
                float aft = GroundY(m.Pos.x - Mathf.Sin(rad) * 18f,
                    m.Pos.z - Mathf.Cos(rad) * 18f);
                pitch = -Mathf.Atan2(fore - aft, 36f) * Mathf.Rad2Deg;
                pitch = Mathf.Clamp(pitch, -10f, 10f);
                roll = 0f;
            }
            m.Root.rotation = Quaternion.Euler(0f, m.HeadingDeg, 0f)
                * Quaternion.Euler(pitch, 0f, roll);
        }
    }
}
