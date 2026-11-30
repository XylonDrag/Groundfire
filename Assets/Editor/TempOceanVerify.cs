// TempOceanVerify.cs — TEMPORARY headless verify for the ocean /
// bridge / rig / sky station / water station / creatures work
// (2026-11-29). DELETE from Assets/Editor/ after the run — it is
// not part of the game. Pattern: TempCityVerify.cs — fresh scene,
// builders' private Awake invoked via reflection (Awake does NOT
// fire on AddComponent in batchmode), results to
// ~/workspace/gof2_ground/ocean_work/ocean_verify_result.txt.
//
// Run headless:
//   LD_PRELOAD=~/workspace/unity/no_chown.so \
//   ~/workspace/unity/hub_attempt/cli/bin/unity -batchmode -nographics \
//     -projectPath ~/workspace/gof2_ground/Groundfire \
//     -executeMethod Groundfire.TempOceanVerify.Run -quit
// (Only when no Unity process / build holds the Library lock.)

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Groundfire
{
    public static class TempOceanVerify
    {
        private static readonly List<string> lines = new List<string>();
        private static int failures;

        private static void Check(bool ok, string label, string detail)
        {
            lines.Add("[OceanVerify] " + (ok ? "OK   " : "FAIL ") + label + " " + detail);
            if (!ok)
            {
                failures++;
            }
        }

        private static void InvokeAwake(Type type)
        {
            GameObject go = new GameObject(type.Name + "_Verify");
            go.AddComponent(type);
            MethodInfo awake = type.GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            awake.Invoke(go.GetComponent(type), null);
        }

        [MenuItem("Groundfire/Temp Ocean Verify")]
        public static void Run()
        {
            lines.Clear();
            failures = 0;
            try
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                // Dependency order: terrain first (its Awake Ensures the
                // ocean + creature spawners), then their Awakes, then
                // roads + towns (the bridge joins the southern loop).
                InvokeAwake(typeof(TerrainGenerator));
                InvokeAwake(typeof(OceanBuilder));
                InvokeAwake(typeof(CreatureSpawner));
                InvokeAwake(typeof(RoadBuilder));
                InvokeAwake(typeof(TownBuilder));

                // --- 1. Water plane -------------------------------------
                GameObject ocean = GameObject.Find("Ocean");
                if (ocean == null)
                {
                    Check(false, "WATER", "GameObject 'Ocean' MISSING");
                }
                else
                {
                    MeshFilter f = ocean.GetComponent<MeshFilter>();
                    MeshRenderer r = ocean.GetComponent<MeshRenderer>();
                    Bounds b = (f != null && f.sharedMesh != null)
                        ? f.sharedMesh.bounds : new Bounds();
                    // Mesh bounds are local; the plane is axis-aligned
                    // at the builder root, so local == world here.
                    Check(r != null && r.sharedMaterial != null, "WATER",
                        "material=" + (r != null && r.sharedMaterial != null
                            ? r.sharedMaterial.name : "NULL"));
                    Check(Mathf.Abs(b.min.x + 1200f) < 1f && Mathf.Abs(b.max.x - 1200f) < 1f
                        && Mathf.Abs(b.min.z + 1200f) < 1f && Mathf.Abs(b.max.z + 705f) < 1f,
                        "WATER", "bounds x[" + b.min.x.ToString("F0") + "," + b.max.x.ToString("F0")
                        + "] z[" + b.min.z.ToString("F0") + "," + b.max.z.ToString("F0")
                        + "] (expect x +-1200, z -705..-1200)");
                    Check(Mathf.Abs(ocean.transform.position.y - OceanBuilder.WaterY) < 0.01f,
                        "WATER", "plane y=" + ocean.transform.position.y.ToString("F2")
                        + " (expect WaterY " + OceanBuilder.WaterY.ToString("F1") + ")");
                }

                // --- 2. Bridge + join -----------------------------------
                GameObject deck = GameObject.Find("BridgeDeck");
                Check(deck != null, "BRIDGE", "GameObject 'BridgeDeck' "
                    + (deck != null ? "present" : "MISSING"));
                if (deck != null)
                {
                    MeshFilter f = deck.GetComponent<MeshFilter>();
                    Bounds b = (f != null && f.sharedMesh != null)
                        ? f.sharedMesh.bounds : new Bounds();
                    Check(Mathf.Abs(b.min.z + 830f) < 2f && Mathf.Abs(b.max.z + 680f) < 2f,
                        "BRIDGE", "deck z[" + b.min.z.ToString("F0") + "," + b.max.z.ToString("F0")
                        + "] (expect -830..-680)");
                    Check(Mathf.Abs(b.max.y - OceanBuilder.BridgeDeckY) < 0.1f,
                        "BRIDGE", "deck top y=" + b.max.y.ToString("F2")
                        + " (expect " + OceanBuilder.BridgeDeckY.ToString("F1") + ")");
                }
                Check(Mathf.Abs(RoadBuilder.DistanceToRoad(new Vector3(0f, 0f, -550f))) < 0.1f,
                    "BRIDGE", "join point (0,-550) distToRoad="
                    + RoadBuilder.DistanceToRoad(new Vector3(0f, 0f, -550f)).ToString("F2")
                    + " (expect ~0 — the join is ON the southern loop leg)");
                Check(RoadBuilder.IsOnRoad(new Vector3(0f, OceanBuilder.BridgeDeckY, -750f)),
                    "BRIDGE", "IsOnRoad(0,6,-750)="
                    + RoadBuilder.IsOnRoad(new Vector3(0f, OceanBuilder.BridgeDeckY, -750f))
                    + " (deck must read as road)");
                Check(Mathf.Abs(GroundHeight.At(0f, -750f) - OceanBuilder.BridgeDeckY) < 0.01f,
                    "BRIDGE", "GroundHeight.At(0,-750)=" + GroundHeight.At(0f, -750f).ToString("F2")
                    + " (deck wins over the seabed below)");
                Check(Mathf.Abs(OceanBuilder.BridgeDeckHeightAt(-680f)
                    - TerrainGenerator.SampleHeight(0f, -680f)) < 0.05f,
                    "BRIDGE", "deck ramp starts at the approach height "
                    + OceanBuilder.BridgeDeckHeightAt(-680f).ToString("F2") + " m");

                // --- 3. Rig / sky / water station geometry -------------
                GameObject rig = GameObject.Find("OilRig");
                GameObject sky = GameObject.Find("SkyStation");
                GameObject water = GameObject.Find("WaterStation");
                Check(rig != null, "RIG", "GameObject 'OilRig' " + (rig != null ? "present" : "MISSING"));
                Check(sky != null, "SKY", "GameObject 'SkyStation' " + (sky != null ? "present" : "MISSING"));
                Check(water != null, "WATER-STATION", "GameObject 'WaterStation' "
                    + (water != null ? "present" : "MISSING"));
                Check(Mathf.Abs(GroundHeight.At(0f, -850f) - 6f) < 0.01f,
                    "RIG", "GroundHeight.At(0,-850)=" + GroundHeight.At(0f, -850f).ToString("F2")
                    + " (expect rig deck +6)");
                Check(Mathf.Abs(GroundHeight.At(0f, 0f) - 200f) < 0.01f,
                    "SKY", "GroundHeight.At(0,0)=" + GroundHeight.At(0f, 0f).ToString("F2")
                    + " (expect sky pad +200)");
                Check(Mathf.Abs(GroundHeight.At(-150f, -950f) + 998f) < 0.01f,
                    "WATER-STATION", "GroundHeight.At(-150,-950)=" + GroundHeight.At(-150f, -950f).ToString("F2")
                    + " (expect water pad -998)");
                float deckY;
                Check(OceanBuilder.TryDeckHeight(0f, -850f, out deckY) && Mathf.Abs(deckY - 6f) < 0.01f,
                    "RIG", "TryDeckHeight(0,-850)=" + deckY.ToString("F2"));
                Check(OceanBuilder.TryDeckHeight(0f, 0f, out deckY) && Mathf.Abs(deckY - 200f) < 0.01f,
                    "SKY", "TryDeckHeight(0,0)=" + deckY.ToString("F2"));
                Check(OceanBuilder.TryDeckHeight(-150f, -950f, out deckY) && Mathf.Abs(deckY + 998f) < 0.01f,
                    "WATER-STATION", "TryDeckHeight(-150,-950)=" + deckY.ToString("F2"));
                // A deck ABOVE the water must never count as a dive
                // floor (a diver under the bridge would teleport up).
                Check(OceanBuilder.TryDeckHeight(0f, -750f, out deckY) && Mathf.Abs(deckY - 6f) < 0.01f,
                    "DIVE-FLOOR", "TryDeckHeight(0,-750) bridge deck=" + deckY.ToString("F2")
                    + " (above WaterY — FollowDive must ignore it)");

                // --- 4. Seabed / trench (SampleHeight + heightmap) ------
                Check(Mathf.Abs(TerrainGenerator.SampleHeight(0f, -710f) - 0.53f) < 0.5f,
                    "SEABED", "SampleHeight(0,-710)=" + TerrainGenerator.SampleHeight(0f, -710f).ToString("F2")
                    + " (beach just south of the shore, expect ~0.5)");
                Check(Mathf.Abs(TerrainGenerator.SampleHeight(0f, -850f) + 17.27f) < 0.5f,
                    "SEABED", "SampleHeight(0,-850)=" + TerrainGenerator.SampleHeight(0f, -850f).ToString("F2")
                    + " (rig legs, expect ~-17.3)");
                Check(Mathf.Abs(TerrainGenerator.SampleHeight(-150f, -950f) + 1000f) < 0.5f,
                    "SEABED", "SampleHeight(-150,-950)=" + TerrainGenerator.SampleHeight(-150f, -950f).ToString("F2")
                    + " (trench floor / water pad, expect -1000)");
                Check(TerrainGenerator.SampleHeight(300f, 300f) > -30f,
                    "SEABED", "SampleHeight(300,300)=" + TerrainGenerator.SampleHeight(300f, 300f).ToString("F2")
                    + " (mainland must stay land)");
                // Shore band: the beach at the plane's north edge must
                // be above the water everywhere (no ponds on land).
                float worstBerm = float.MaxValue;
                float worstX = 0f;
                for (float x = -990f; x <= 990f; x += 30f)
                {
                    float h = TerrainGenerator.SampleHeight(x, -705f);
                    if (h < worstBerm)
                    {
                        worstBerm = h;
                        worstX = x;
                    }
                }
                Check(worstBerm > -1f, "BERM", "worst h(-705)=" + worstBerm.ToString("F2")
                    + " at x=" + worstX.ToString("F0") + " (expect > -1)");
                Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
                if (terrain != null)
                {
                    float t1 = terrain.SampleHeight(new Vector3(-150f, 0f, -950f));
                    float t2 = terrain.SampleHeight(new Vector3(300f, 0f, 300f));
                    Check(Mathf.Abs(t1 - TerrainGenerator.SampleHeight(-150f, -950f)) < 0.1f,
                        "HEIGHTMAP", "Terrain.SampleHeight(-150,-950)=" + t1.ToString("F2")
                        + " vs SampleHeight (diff must be < 0.1 — 16-bit step is 0.017 m)");
                    Check(Mathf.Abs(t2 - TerrainGenerator.SampleHeight(300f, 300f)) < 0.1f,
                        "HEIGHTMAP", "Terrain.SampleHeight(300,300)=" + t2.ToString("F2")
                        + " vs SampleHeight");
                }
                else
                {
                    Check(false, "HEIGHTMAP", "no Terrain component in the verify scene");
                }

                // --- 5. Ocean / deck predicates -------------------------
                Check(OceanBuilder.IsInOcean(new Vector3(0f, -5f, -800f)),
                    "OCEAN", "IsInOcean(0,-5,-800)=true (underwater, south of shore)");
                Check(!OceanBuilder.IsInOcean(new Vector3(0f, 10f, -800f)),
                    "OCEAN", "IsInOcean(0,10,-800)=false (above the surface)");
                Check(!OceanBuilder.IsInOcean(new Vector3(0f, -5f, -600f)),
                    "OCEAN", "IsInOcean(0,-5,-600)=false (north of the shore)");
                Check(OceanBuilder.IsOnStructureDeck(new Vector3(0f, 7f, -850f)),
                    "DECK", "IsOnStructureDeck rig (0,7,-850)=true");
                Check(OceanBuilder.IsOnStructureDeck(new Vector3(0f, 7f, -750f)),
                    "DECK", "IsOnStructureDeck bridge (0,7,-750)=true");
                Check(OceanBuilder.IsOnStructureDeck(new Vector3(0f, 201f, 0f)),
                    "DECK", "IsOnStructureDeck sky pad (0,201,0)=true");
                Check(OceanBuilder.IsOnStructureDeck(new Vector3(-150f, -997f, -950f)),
                    "DECK", "IsOnStructureDeck water pad (-150,-997,-950)=true");
                Check(!OceanBuilder.IsOnStructureDeck(new Vector3(300f, 5f, 300f)),
                    "DECK", "IsOnStructureDeck mainland (300,5,300)=false");

                // --- 6. Garage zones (stations) -------------------------
                CheckZone(TownId.OilRig, 20f);
                CheckZone(TownId.SkyStation, 15f);
                CheckZone(TownId.WaterStation, 15f);
                // Town zones still exist (the station work must not
                // have disturbed them).
                foreach (TownId town in new TownId[]
                    { TownId.Dusthaven, TownId.IronFlats, TownId.Rustport })
                {
                    GameObject townRoot = GameObject.Find(town.ToString());
                    Transform zoneT = townRoot != null ? townRoot.transform.Find("GarageZone") : null;
                    Check(zoneT != null, "TOWN-ZONE", town + " GarageZone "
                        + (zoneT != null ? "present" : "MISSING"));
                }

                // --- 7. Creatures ---------------------------------------
                Check(CreatureSpawner.CreatureCount == 38,
                    "CREATURES", "CreatureCount=" + CreatureSpawner.CreatureCount
                    + " (expect 38: 12 fish + 3 sharks + 2 whales + 10 birds"
                    + " + 4 pterodactyls + 4 sky flyers + 3 submersibles)");
                Check(GameObject.Find("Creature_Fish_0") != null, "CREATURES", "Creature_Fish_0 present");
                Check(GameObject.Find("Creature_Shark_0") != null, "CREATURES", "Creature_Shark_0 present");
                Check(GameObject.Find("Creature_Whale_0") != null, "CREATURES", "Creature_Whale_0 present");
                Check(GameObject.Find("Creature_Bird_0") != null, "CREATURES", "Creature_Bird_0 present");
                Check(GameObject.Find("Creature_Pterodactyl_0") != null, "CREATURES", "Creature_Pterodactyl_0 present");
                Check(GameObject.Find("Creature_SkyFlyer_0") != null, "CREATURES", "Creature_SkyFlyer_0 present");
                Check(GameObject.Find("Creature_Submersible_0") != null, "CREATURES", "Creature_Submersible_0 present");
                // Neutrality is structural: creatures have no collider,
                // no VehicleHealth, no NpcAI — the verify proves it by
                // counting components across all creature roots.
                int creatureBad = 0;
                foreach (GameObject go in UnityEngine.Object.FindObjectsOfType<GameObject>())
                {
                    if (!go.name.StartsWith("Creature_"))
                    {
                        continue;
                    }
                    if (go.GetComponent<Collider>() != null
                        || go.GetComponent<VehicleHealth>() != null
                        || go.GetComponent<NpcAI>() != null)
                    {
                        creatureBad++;
                        lines.Add("[OceanVerify] CREATURE-NEUTRALITY " + go.name
                            + " has a collider/health/NpcAI — must have none");
                    }
                }
                Check(creatureBad == 0, "CREATURE-NEUTRALITY",
                    creatureBad + " creature objects with combat components (expect 0)");

                // --- 8. Materials + object totals -----------------------
                int nullMaterials = 0;
                int totalVerts = 0;
                int totalTris = 0;
                int oceanVerts = 0;
                foreach (MeshRenderer renderer in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
                {
                    if (renderer.sharedMaterial == null)
                    {
                        nullMaterials++;
                        lines.Add("[OceanVerify] NULL MATERIAL on " + renderer.gameObject.name);
                    }
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null)
                    {
                        totalVerts += filter.sharedMesh.vertexCount;
                        totalTris += filter.sharedMesh.triangles.Length / 3;
                        if (ocean != null
                            && (renderer.gameObject == ocean
                                || renderer.gameObject.transform.IsChildOf(ocean.transform)))
                        {
                            oceanVerts += filter.sharedMesh.vertexCount;
                        }
                    }
                }
                Check(nullMaterials == 0, "MATERIALS", "nullMaterials=" + nullMaterials
                    + " totalVerts=" + totalVerts + " totalTris=" + totalTris
                    + " oceanVerts=" + oceanVerts);
            }
            catch (Exception ex)
            {
                failures++;
                lines.Add("[OceanVerify] EXCEPTION " + ex.GetType().Name + ": " + ex.Message);
                lines.Add(ex.StackTrace);
            }
            lines.Add("[OceanVerify] FAILURES=" + failures);
            string outPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "workspace/gof2_ground/ocean_work/ocean_verify_result.txt");
            File.WriteAllLines(outPath, lines.ToArray());
            foreach (string line in lines)
            {
                Debug.Log(line);
            }
            Debug.Log("[OceanVerify] wrote " + outPath + " FAILURES=" + failures);
        }

        private static void CheckZone(TownId town, float expectRadius)
        {
            GameObject zoneObject = GameObject.Find("GarageZone_" + town);
            if (zoneObject == null)
            {
                Check(false, "STATION-ZONE", "GarageZone_" + town + " MISSING");
                return;
            }
            GarageZone zone = zoneObject.GetComponent<GarageZone>();
            if (zone == null)
            {
                Check(false, "STATION-ZONE", "GarageZone_" + town + " has no GarageZone component");
                return;
            }
            Check(zone.Town == town && Mathf.Abs(zone.Radius - expectRadius) < 0.01f,
                "STATION-ZONE", "GarageZone_" + town + " town=" + zone.Town
                + " radius=" + zone.Radius.ToString("F1") + " at " + zoneObject.transform.position
                + " (expect " + town + " / " + expectRadius.ToString("F0") + " m)");
        }
    }
}
