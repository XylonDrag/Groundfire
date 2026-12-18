using UnityEngine;

namespace Groundfire
{
    /// <summary>
    /// World-space objective marker (W4, DESIGN.md §5).
    /// A code-built diamond (quad mesh, flat yellow URP Unlit material) that
    /// billboards toward the camera, bobs and pulses over the tracked
    /// mission's objective, plus the HUD compass tick + distance readout
    /// (the distance line is written through HUD.SetObjective).
    ///
    /// Driven by MissionManager: MissionManager.RefreshObjectives() calls
    /// RefreshFromMissions(), which picks MissionManager.TrackedMission.
    /// Bounty missions have no fixed target in §5, so the marker points at
    /// the mission's hunt area (a raider spawn point — see DEVIATIONS.md).
    /// Hidden while a garage / dialogue / main menu is open.
    /// </summary>
    public class ObjectiveMarker : MonoBehaviour
    {
        private static ObjectiveMarker instance;
        public static ObjectiveMarker Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("ObjectiveMarker");
                    instance = go.AddComponent<ObjectiveMarker>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        private GameObject diamond;
        private MeshRenderer diamondRenderer;
        private Camera cachedCamera;
        private float bobTime;
        private float lineTimer;

        private Vector3 objectivePos = Vector3.zero;
        private string objectiveLabel = string.Empty;
        private bool hasObjective;

        /// <summary>Current objective world position (HUD compass reads this).</summary>
        public Vector3 CurrentObjectivePosition { get { return objectivePos; } }

        public bool HasObjective { get { return hasObjective; } }

        public string CurrentObjectiveLabel { get { return objectiveLabel; } }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            WorldData.OnOriginShifted += OnOriginShifted407;
            BuildDiamond();
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            objectivePos.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


        private void BuildDiamond()
        {
            diamond = new GameObject("Diamond");
            diamond.transform.SetParent(transform, false);

            Mesh mesh = new Mesh();
            mesh.name = "ObjectiveDiamond";
            mesh.vertices = new Vector3[]
            {
                new Vector3(-1f, 0f, 0f),
                new Vector3(0f, 1f, 0f),
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, -1f, 0f),
            };
            mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
            mesh.normals = new Vector3[]
            {
                Vector3.back, Vector3.back, Vector3.back, Vector3.back,
            };
            mesh.RecalculateBounds();

            MeshFilter filter = diamond.AddComponent<MeshFilter>();
            filter.mesh = mesh;
            diamondRenderer = diamond.AddComponent<MeshRenderer>();
            // URP only (retarget 2026-11-27): never the Built-in "Standard"
            // shader. Check the shader BEFORE constructing the material —
            // new Material(null) throws. W6 fix: the colour must go in
            // _BaseColor (URP Unlit/Lit read that, not _Color, so the old
            // material.color assignment left the diamond white).
            Shader diamondShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (diamondShader == null)
            {
                diamondShader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (diamondShader == null)
            {
                Debug.LogWarning("[ObjectiveMarker] No URP shader found; objective diamond disabled.");
                diamondRenderer.enabled = false;
                return;
            }
            Material material = new Material(diamondShader);
            material.SetColor("_BaseColor", new Color(1f, 0.8f, 0.1f, 1f));
            diamondRenderer.material = material;
            diamondRenderer.enabled = false;
        }

        private void Update()
        {
            if (!hasObjective || diamondRenderer == null)
            {
                return;
            }
            if (ShouldHide())
            {
                diamondRenderer.enabled = false;
                return;
            }
            // Build #385: no diamond for a cross-world
            // objective (it would sit 540 km away).
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.PlayerVehicle != null
                && Mathf.Abs(objectivePos.x
                    - gm.PlayerVehicle.transform.position.x) > 10000f)
            {
                diamondRenderer.enabled = false;
                lineTimer += Time.deltaTime;
                if (lineTimer >= 0.25f)
                {
                    lineTimer = 0f;
                    UpdateObjectiveLine();
                }
                return;
            }

            if (cachedCamera == null)
            {
                cachedCamera = Camera.main;
                if (cachedCamera == null)
                {
                    diamondRenderer.enabled = false;
                    return;
                }
            }

            bobTime += Time.deltaTime;
            float groundY = TerrainGenerator.SampleHeight(objectivePos.x, objectivePos.z);
            Vector3 pos = new Vector3(objectivePos.x,
                groundY + 5f + Mathf.Sin(bobTime * 2f) * 0.6f, objectivePos.z);
            diamond.transform.position = pos;
            diamond.transform.LookAt(cachedCamera.transform.position, Vector3.up);
            // 2026-12-02 (build 32, Jesse — the relay diamond was
            // invisible from afar): the tracked diamond is bigger
            // (3.6 m base, was 2.6 m) — it is the tracked mission's
            // highlight now that every active mission also gets a
            // HUD edge label, so the diamond must read as the
            // "this one" marker, not one more small speck.
            float pulse = 3.6f + Mathf.Sin(bobTime * 3f) * 0.5f;
            diamond.transform.localScale = new Vector3(pulse, pulse, pulse);
            diamondRenderer.enabled = true;

            // Distance readout on the HUD objective line, at 4 Hz.
            lineTimer += Time.deltaTime;
            if (lineTimer >= 0.25f)
            {
                lineTimer = 0f;
                UpdateObjectiveLine();
            }
        }

        private bool ShouldHide()
        {
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return true;
            }
            if (DialogueUI.Instance != null && DialogueUI.Instance.IsShowing)
            {
                return true;
            }
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsShowing)
            {
                return true;
            }
            return false;
        }

        private void UpdateObjectiveLine()
        {
            if (HUD.Instance == null || string.IsNullOrEmpty(objectiveLabel))
            {
                return;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                HUD.Instance.SetObjective(objectiveLabel);
                return;
            }
            Vector3 playerPos = gameManager.PlayerVehicle.transform.position;
            float dx = objectivePos.x - playerPos.x;
            float dz = objectivePos.z - playerPos.z;
            // Build #385: worlds sit at +20,000 m X offsets
            // (Earth +540,000) — an objective in another
            // world read as "Smuggler's Trail — 540064 m".
            // Cross-world objectives say so instead.
            if (Mathf.Abs(dx) > 10000f)
            {
                HUD.Instance.SetObjective(objectiveLabel + "  —  other world");
                return;
            }
            int distance = Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dz * dz));
            HUD.Instance.SetObjective(objectiveLabel + "  —  " + distance + " m");
        }

        /// <summary>Public API for MissionManager / HUD: set a raw objective.</summary>
        public void SetObjective(Vector3 worldPos, string label)
        {
            objectivePos = worldPos;
            objectiveLabel = label ?? string.Empty;
            hasObjective = true;
            lineTimer = 1f;
        }

        /// <summary>Public API: point the marker at one mission.</summary>
        public void SetObjectiveForMission(MissionInstance mission)
        {
            if (mission == null)
            {
                ClearObjective();
                return;
            }
            // 2026-12-02 (build 32): the position comes from
            // MissionInstance.TargetPosition() — the same helper
            // the HUD mission markers and the autopilot read, so
            // the diamond, the labels and the travel target can
            // never disagree about where a mission is.
            Vector3 pos = mission.TargetPosition();
            string label = mission.title;
            if (mission.hasSecondPhase && mission.secondPhaseActive)
            {
                label = mission.secondPhaseLabel;
            }
            SetObjective(pos, label);
        }

        /// <summary>Public API: clear the marker and the HUD objective line.</summary>
        public void ClearObjective()
        {
            hasObjective = false;
            objectiveLabel = string.Empty;
            if (diamondRenderer != null)
            {
                diamondRenderer.enabled = false;
            }
            if (HUD.Instance != null)
            {
                HUD.Instance.SetObjective(string.Empty);
            }
        }

        /// <summary>
        /// Called by MissionManager whenever the active list / tracked
        /// mission changes. Picks MissionManager.TrackedMission.
        /// </summary>
        public void RefreshFromMissions()
        {
            MissionManager manager = MissionManager.Instance;
            if (manager == null || manager.TrackedMission == null)
            {
                ClearObjective();
                return;
            }
            SetObjectiveForMission(manager.TrackedMission);
        }
    }
}
