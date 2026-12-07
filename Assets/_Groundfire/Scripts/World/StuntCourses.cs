using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-02 (Jesse): Crash Drive 2 stunt courses — ring-style
    /// ground courses in the stunt area, one per zone (build #28).
    /// Same shape as the build #15 sky ring course (SkyRingCourse):
    /// driving near a course start (within 500 m) pops a YES / NO
    /// popup; YES teleports the player to the course start (grounded,
    /// facing gate 1), disengages the autopilot, and the run begins.
    /// Gates are sequential — the next gate is the only one that
    /// counts. Passing ALL gates without missing one is a clean run:
    /// +10,000 credits (repeatable — every clean run pays, the sky
    /// course's pattern). Build #29 adds the 5-minute timer and a
    /// stunt-score target (2,500 points per gate): the timer running
    /// out fails the run, and beating the target on a clean run pays
    /// a bonus of floor(score / 10,000) x 1,000 credits (CD2's
    /// Event_Stunt reward). The stunt points themselves come from
    /// StuntScoring (spins, flips, airtime, drift, gaps, clean
    /// landings — banked continuously at banked / 50 cash).
    ///
    /// COURSES (build #103, 2026-12-04, Jesse): the 9 invented #28
    /// courses are GONE — replaced by CD2 Level One's own two race
    /// tracks (plan SU; world = origin + plan*1; north = -Z):
    ///   RaceTrack1 — 11 gates, starting near Spawnpoint1 (1052, 332).
    ///   RaceTrack2 — 12 gates, starting at (510, 426).
    /// Gate order: First CheckPoint first, then greedy nearest-neighbour
    /// (a RECONSTRUCTION — the hierarchy's RaceTrack children order is
    /// not the race order: First CheckPoint 1 is 4th in it). Gate jumps
    /// 93-355 m, a coherent track. Each gate's trigger is CD2's own
    /// BoxCollider: centre (0, 27.5, 0), size (40, 71.9, 4.5) — 40 wide
    /// x 71.9 tall x 4.5 deep, centred 27.5 m above the cube origin —
    /// plus the child Plane banner (40 x 56.8). Start = gate 1 moved
    /// back ~40 m along the gate-1 -> gate-2 direction, on the ground,
    /// facing gate 1.
    ///
    /// GATE PASS RULE (build #103 — a DELIBERATE change from #28's
    /// plane-crossing rule, to be read with it): the gate counts when
    /// the player's position ENTERS the trigger box (3D overlap, like
    /// CD2's trigger). Per-frame inside-test is safe (4.5 m deep vs
    /// at most 1.4 m/frame at 84 m/s). A plane crossing outside the box
    /// does NOT fail the run — the player can circle back and jump
    /// through it. Rationale: half the gates' box bottoms are above
    /// ground level (cube_y up to 49.4 m), so high gates REQUIRE ramp
    /// launches — that IS the stunt-race design. The run still fails
    /// on takeoff / leaving the area / docking / timer out.
    ///
    /// GATE HEIGHTS: each gate carries a plan Y — the trigger CUBE's
    /// y (the box centre is cube_y + 27.5, the box spans
    /// centre +/- 35.95). The ring visual is a vertical torus (the sky
    /// course's BuildTorusMesh): radius = half-width (20 m), centre at
    /// the box centre — it sits inside the banner's span. Next gate
    /// gold, upcoming cyan, passed green.
    ///
    /// POPUP GATING: the popup only opens in the stunt area, on the
    /// ground (not flying, not diving), with the area built. The
    /// player reaches the area through the StuntGate; a fly-in without
    /// the gate never sees a popup.
    /// </summary>
    public class StuntCourses : MonoBehaviour
    {
        public static StuntCourses Instance { get; private set; }

        public static void Ensure()
        {
            if (Instance != null)
            {
                return;
            }
            GameObject go = new GameObject("StuntCourses");
            Instance = go.AddComponent<StuntCourses>();
        }

        // Build #103 (NPC stunt driving): the race-gate world (x, z)
        // positions for a course, in gate order — null when the courses
        // are not built yet (the caller falls back to normal wandering).
        public static int CourseCount
        {
            get { return Courses.Length; }
        }

        public static string CourseName(int courseIndex)
        {
            if (courseIndex < 0 || courseIndex >= Courses.Length)
            {
                return null;
            }
            return Courses[courseIndex].Name;
        }

        public static Vector2[] RaceGatePositions(int courseIndex)
        {
            if (Instance == null || courseIndex < 0
                || courseIndex >= Courses.Length)
            {
                return null;
            }
            Gate[] gates = Instance.courseGates[courseIndex];
            if (gates == null)
            {
                return null;
            }
            Vector2[] positions = new Vector2[gates.Length];
            for (int i = 0; i < gates.Length; i++)
            {
                positions[i] = new Vector2(gates[i].Centre.x, gates[i].Centre.z);
            }
            return positions;
        }

        public const int RewardCredits = 10000;

        // Popup / run radii (metres — player-scale, not area-scale:
        // the sky course uses the same 500 m since build #34, and the
        // nearest course start is 134 m away, so the nearest-wins
        // selection below keeps them from fighting).
        private const float PopupRadius = 500f;
        private const float PopupDismissDistance = 1200f;
        private const float RepromptClearDistance = 1000f;

        // Build #29: 5-minute run timer + stunt-score target.
        // Target = 2,500 points per gate (CD2's default event goal
        // is 10,000 for a 2-minute event; a 5-minute course run
        // scales it by gates). Bonus on a clean run that beats the
        // target: floor(score / 10,000) x 1,000 credits (CD2's
        // Event_Stunt reward formula, §8.3).
        // Real trigger box depth (CD2: 4.5 m) — half of it, for the
        // box-entry test in RunUpdate.
        private const float TriggerBoxHalfDepth = 2.25f;

        private const float CourseTimeSeconds = 300f;
        private const int TargetPointsPerGate = 2500;
        private const int BonusScoreStep = 10000;
        private const int BonusCashPerStep = 1000;

        // --- course definitions (plan SU) ---

        private struct GateDef
        {
            public float X, Z;      // plan position
            public float PlanY;     // trigger cube y (SU); box centre = PlanY + 27.5
            public float Yaw;       // travel direction (0 S, 90 E, 180 N, 270 W)
            public float HalfWidth; // corridor half-width (m) == ring radius
        }

        private struct CourseDef
        {
            public string Name;
            public float StartX, StartZ, StartYaw;
            public GateDef[] Gates;
        }

        // Yaw 180 = north (-Z), 90 = east (+X), 0 = south (+Z), 270 = west.
        // Gate order is the reconstruction (see the header).
        private static readonly CourseDef[] Courses = new CourseDef[]
        {
            new CourseDef
            {
                Name = "RaceTrack1", StartX = 1092.49f, StartZ = 327.09f, StartYaw = -82.56f,
                Gates = new GateDef[]
                {
                    new GateDef { X = 1052.83f, Z = 332.27f, PlanY = 34.81f, Yaw = -82.56f, HalfWidth = 20f },
                    new GateDef { X = 933.75f, Z = 347.82f, PlanY = 30.19f, Yaw = 58.50f, HalfWidth = 20f },
                    new GateDef { X = 1156.41f, Z = 484.26f, PlanY = 29.19f, Yaw = 21.79f, HalfWidth = 20f },
                    new GateDef { X = 1221.73f, Z = 647.62f, PlanY = 34.91f, Yaw = -38.71f, HalfWidth = 20f },
                    new GateDef { X = 1098.72f, Z = 801.12f, PlanY = 34.91f, Yaw = -37.72f, HalfWidth = 20f },
                    new GateDef { X = 889.37f, Z = 1071.79f, PlanY = 33.96f, Yaw = -81.63f, HalfWidth = 20f },
                    new GateDef { X = 648.60f, Z = 1107.19f, PlanY = 30.86f, Yaw = -122.42f, HalfWidth = 20f },
                    new GateDef { X = 349.24f, Z = 917.10f, PlanY = 14.10f, Yaw = -161.18f, HalfWidth = 20f },
                    new GateDef { X = 300.64f, Z = 774.52f, PlanY = 28.59f, Yaw = 146.72f, HalfWidth = 20f },
                    new GateDef { X = 388.32f, Z = 640.95f, PlanY = 27.26f, Yaw = 117.14f, HalfWidth = 20f },
                    new GateDef { X = 689.29f, Z = 486.68f, PlanY = 28.26f, Yaw = 117.14f, HalfWidth = 20f },
                }
            },
            new CourseDef
            {
                Name = "RaceTrack2", StartX = 528.52f, StartZ = 461.93f, StartYaw = -152.41f,
                Gates = new GateDef[]
                {
                    new GateDef { X = 509.99f, Z = 426.48f, PlanY = 27.87f, Yaw = -152.41f, HalfWidth = 20f },
                    new GateDef { X = 443.49f, Z = 299.24f, PlanY = 21.12f, Yaw = -99.82f, HalfWidth = 20f },
                    new GateDef { X = 351.61f, Z = 283.34f, PlanY = 21.12f, Yaw = -16.19f, HalfWidth = 20f },
                    new GateDef { X = 285.85f, Z = 509.77f, PlanY = 21.12f, Yaw = -27.60f, HalfWidth = 20f },
                    new GateDef { X = 195.54f, Z = 682.55f, PlanY = 26.65f, Yaw = 34.69f, HalfWidth = 20f },
                    new GateDef { X = 338.56f, Z = 889.14f, PlanY = 13.18f, Yaw = 54.45f, HalfWidth = 20f },
                    new GateDef { X = 609.27f, Z = 1082.57f, PlanY = 35.63f, Yaw = 78.02f, HalfWidth = 20f },
                    new GateDef { X = 743.43f, Z = 1111.04f, PlanY = 29.62f, Yaw = 125.49f, HalfWidth = 20f },
                    new GateDef { X = 908.83f, Z = 993.10f, PlanY = 49.44f, Yaw = 169.83f, HalfWidth = 20f },
                    new GateDef { X = 940.08f, Z = 818.83f, PlanY = 31.25f, Yaw = -131.89f, HalfWidth = 20f },
                    new GateDef { X = 777.93f, Z = 673.37f, PlanY = 22.58f, Yaw = -128.90f, HalfWidth = 20f },
                    new GateDef { X = 626.58f, Z = 551.26f, PlanY = 27.18f, Yaw = -128.90f, HalfWidth = 20f },
                }
            },
        };

        // --- runtime gate data (built in Awake) ---

        private struct Gate
        {
            public Vector3 Centre;   // world, ring centre (surface + halfWidth)
            public Vector3 Normal;   // horizontal travel direction
            public float HalfWidth;
            public float SurfaceY;   // trigger box bottom (= BottomY)
            public float BottomY;    // box bottom (cube y + 27.5 - 35.95)
            public float TopY;       // box top (cube y + 27.5 + 35.95)
        }

        private Gate[][] courseGates;
        private Vector3[] courseStarts;
        private GameObject[][] ringObjects;
        private MeshRenderer[][] ringRenderers;
        private Material matIdle;
        private Material matNext;
        private Material matPassed;

        // Build #209 (Jesse — "remove all the blue rings from
        // mars"): the 23 race gates sit at x 60196..61222, z
        // 283..1111 — inside the CD2 rect, which is ALSO Mars
        // land (Mars = Terran +60000 X, WorldForX(x >= 50000)
        // = Mars). The rings are built once in Awake, so a
        // player flying over Mars saw all 23 cyan rings. They
        // are NOT deleted: a Terran player who entered through
        // the StuntGate still needs them (they are the only gate
        // visuals). Instead they render only for a stunt-area
        // player physically inside the rect — IsInStuntArea is
        // set only by the Terran gate transit / a Terran save in
        // the rect, never by flying in from Mars — so on Mars
        // they are never rendered. Cached so SetActive runs
        // only on a change, not every frame.
        private bool ringsVisible;

        // --- run state ---
        private bool runActive;
        private int activeCourse = -1;
        private int nextGate;
        private float runTimeLeft;
        private string lastStatusString;

        // --- popup state ---
        private GameObject popupObj;
        private Text statusText;
        private Text questionText;
        private bool popupOpen;
        private int popupCourse = -1;
        private int declinedCourse = -1;

        private void Awake()
        {
            Instance = this;
            matIdle = WorldMaterials.GetEmissive(new Color(0.2f, 1.6f, 2.0f));
            matNext = WorldMaterials.GetEmissive(new Color(1.0f, 0.8f, 0.25f));
            matPassed = WorldMaterials.GetEmissive(new Color(0.25f, 1.0f, 0.35f));
            BuildGates();
            BuildRings();
            // Build #209: rings start hidden — Update() shows
            // them only for a stunt-area player inside the rect,
            // so a Mars fly-over never sees them.
            ringsVisible = false;
            SetRingsActive(false);
            BuildUI();
            if (statusText != null)
            {
                statusText.gameObject.SetActive(false);
            }
            if (popupObj != null)
            {
                popupObj.SetActive(false);
            }
        }

        private void Update()
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle
                : null;
            // Build #209: evaluated every frame, in every state
            // (popup open, run active, idle) — the rings follow
            // the stunt-area state, not the run state.
            UpdateRingVisibility(vc);
            if (popupOpen)
            {
                // Auto-dismiss if the player drives away, leaves the
                // stunt area, docks, pauses, or another modal takes over.
                bool dismiss = vc == null || !CanPrompt()
                    || Vector3.Distance(vc.transform.position, courseStarts[popupCourse])
                        > PopupDismissDistance;
                if (dismiss)
                {
                    ClosePopupInternal();
                }
                return;
            }
            if (runActive)
            {
                RunUpdate();
                return;
            }
            // Idle: a declined course stops declining once the
            // player has driven away from its start.
            if (declinedCourse >= 0 && vc != null
                && Vector3.Distance(vc.transform.position, courseStarts[declinedCourse])
                    > RepromptClearDistance)
            {
                declinedCourse = -1;
            }
            if (vc == null || !CanPrompt())
            {
                return;
            }
            int nearest = -1;
            float nearestDist = PopupRadius;
            for (int i = 0; i < Courses.Length; i++)
            {
                float d = Vector3.Distance(vc.transform.position, courseStarts[i]);
                if (d <= nearestDist)
                {
                    nearestDist = d;
                    nearest = i;
                }
            }
            if (nearest >= 0 && nearest != declinedCourse)
            {
                OpenPopup(nearest);
            }
        }

        // --- geometry ---

        private static Vector3 YawNormal(float yawDeg)
        {
            float th = yawDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(th), 0f, Mathf.Cos(th));
        }

        private void BuildGates()
        {
            courseGates = new Gate[Courses.Length][];
            courseStarts = new Vector3[Courses.Length];
            for (int c = 0; c < Courses.Length; c++)
            {
                CourseDef def = Courses[c];
                float sx = StuntArea.WorldX(def.StartX);
                float sz = StuntArea.WorldZ(def.StartZ);
                float sy = GroundHeight.At(sx, sz, 0f);
                courseStarts[c] = new Vector3(sx, sy, sz);
                Gate[] gates = new Gate[def.Gates.Length];
                for (int g = 0; g < def.Gates.Length; g++)
                {
                    GateDef gd = def.Gates[g];
                    float gx = StuntArea.WorldX(gd.X);
                    float gz = StuntArea.WorldZ(gd.Z);
                    // Build #103: the REAL trigger box — CD2's own
                    // BoxCollider, centre (0, 27.5, 0), size (40, 71.9,
                    // 4.5): 40 wide x 71.9 tall x 4.5 deep, centred
                    // 27.5 m above the cube origin (PlanY). The ring
                    // visual sits at the box centre (radius 20 m).
                    float centreY = StuntArea.WorldY(gd.PlanY + 27.5f);
                    Gate gate = new Gate();
                    gate.Normal = YawNormal(gd.Yaw);
                    gate.HalfWidth = gd.HalfWidth;
                    gate.BottomY = centreY - 35.95f;
                    gate.SurfaceY = gate.BottomY;
                    gate.TopY = centreY + 35.95f;
                    gate.Centre = new Vector3(gx, centreY, gz);
                    gates[g] = gate;
                }
                courseGates[c] = gates;
            }
        }

        private readonly System.Collections.Generic.Dictionary<float, Mesh> meshByRadius =
            new System.Collections.Generic.Dictionary<float, Mesh>();

        private void BuildRings()
        {
            ringObjects = new GameObject[Courses.Length][];
            ringRenderers = new MeshRenderer[Courses.Length][];
            for (int c = 0; c < Courses.Length; c++)
            {
                Gate[] gates = courseGates[c];
                ringObjects[c] = new GameObject[gates.Length];
                ringRenderers[c] = new MeshRenderer[gates.Length];
                for (int g = 0; g < gates.Length; g++)
                {
                    float radius = gates[g].HalfWidth;
                    Mesh torus;
                    if (!meshByRadius.TryGetValue(radius, out torus))
                    {
                        // Tube = 10% of the radius — the sky course's
                        // ratio (12 m ring, 1.2 m tube). The old 2 m
                        // floor was a blob on a 2.5 m ring (build #87:
                        // HalfWidth went 100 m -> 2.5 m with the rescale).
                        float tube = radius * 0.1f;
                        torus = JumpGateSystem.BuildTorusMesh(radius, tube, 28, 10);
                        meshByRadius[radius] = torus;
                    }
                    GameObject ring = new GameObject("StuntCourse_" + Courses[c].Name.Replace(" ", "")
                        + "_Gate" + (g + 1).ToString("00"));
                    ring.transform.position = gates[g].Centre;
                    ring.transform.rotation = Quaternion.LookRotation(gates[g].Normal);
                    MeshFilter filter = ring.AddComponent<MeshFilter>();
                    filter.mesh = torus;
                    MeshRenderer renderer = ring.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = matIdle;
                    ringObjects[c][g] = ring;
                    ringRenderers[c][g] = renderer;
                }
            }
        }

        private void UpdateRingMaterials()
        {
            for (int c = 0; c < Courses.Length; c++)
            {
                for (int g = 0; g < courseGates[c].Length; g++)
                {
                    if (ringRenderers[c][g] == null)
                    {
                        continue;
                    }
                    Material mat = matIdle;
                    if (runActive && c == activeCourse)
                    {
                        if (g < nextGate)
                        {
                            mat = matPassed;
                        }
                        else if (g == nextGate)
                        {
                            mat = matNext;
                        }
                    }
                    ringRenderers[c][g].sharedMaterial = mat;
                }
            }
        }

        // Build #209: the rings render only for a stunt-area
        // player physically inside the CD2 rect. Both halves
        // are load-bearing — the flag alone would still show
        // the rings to a gate entrant who flew out over Mars
        // (the flag is sticky until the return gate), and the
        // rect alone would show them to any Mars player flying
        // over it (the rect IS Mars land). Together: a Mars
        // fly-over never sees them; a Terran CD2 entrant always
        // does; a gate entrant who leaves the rect sees them go
        // out and come back on re-entry. Material updates keep
        // running on the hidden rings (UpdateRingMaterials),
        // so a re-activated ring shows the right colour.
        private void SetRingsActive(bool active)
        {
            if (ringObjects == null)
            {
                return;
            }
            for (int c = 0; c < ringObjects.Length; c++)
            {
                if (ringObjects[c] == null)
                {
                    continue;
                }
                for (int g = 0; g < ringObjects[c].Length; g++)
                {
                    if (ringObjects[c][g] != null)
                    {
                        ringObjects[c][g].SetActive(active);
                    }
                }
            }
        }

        private void UpdateRingVisibility(VehicleController vc)
        {
            bool show = vc != null && StuntGate.IsInStuntArea
                && StuntArea.Contains(vc.transform.position.x, vc.transform.position.z);
            if (show == ringsVisible)
            {
                return;
            }
            ringsVisible = show;
            SetRingsActive(show);
        }

        // --- run ---

        public void StartRun()
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle
                : null;
            if (vc == null || popupCourse < 0)
            {
                return;
            }
            // The courses live in the stunt area — a YES tap from
            // anywhere else (it cannot normally happen: the popup
            // only opens there) is refused, not teleported into the
            // wrong world.
            if (!StuntGate.IsInStuntArea || !StuntArea.IsBuilt)
            {
                ShowToast("The course is in the stunt area", 2f);
                return;
            }
            int course = popupCourse;
            ClosePopupInternal();
            MobileControls controls = MobileControls.Instance;
            if (controls != null)
            {
                controls.ClosePickers();
            }
            LoadoutPanel.HideIfOpen();
            // The player drives the course manually — drop any
            // autopilot + station lock first, and clear a latched
            // STOP so the drive cannot stall on it.
            if (vc.IsAutopilotActive)
            {
                vc.DisengageAutopilot();
            }
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            if (lockSystem != null)
            {
                lockSystem.ClearLock();
            }
            MobileControls.ClearStopLatch();
            // Ground courses: land first if somehow flying (the popup
            // never opens while flying — this is belt and braces).
            if (vc.IsDiving)
            {
                vc.ExitDiveToFly();
            }
            if (vc.IsFlying)
            {
                vc.ToggleFly();
            }
            Vector3 start = courseStarts[course];
            float yaw = Courses[course].StartYaw;
            JumpGateSystem.TeleportPlayer(start, yaw, false);
            runActive = true;
            activeCourse = course;
            nextGate = 0;
            runTimeLeft = CourseTimeSeconds;
            lastStatusString = null;
            int target = courseGates[course].Length * TargetPointsPerGate;
            if (StuntScoring.Instance != null)
            {
                StuntScoring.Instance.BeginCourseRun(target);
            }
            declinedCourse = -1;
            UpdateRingMaterials();
            if (statusText != null)
            {
                statusText.gameObject.SetActive(true);
            }
            UpdateStatusText();
            ShowToast(Courses[course].Name + " — " + courseGates[course].Length
                + " gates, 5:00 — score " + target.ToString("N0") + " stunt points!", 3f);
        }

        private void RunUpdate()
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle
                : null;
            if (vc == null || vc.Health <= 0f)
            {
                // Destroyed mid-run: the death flow owns the
                // screen — end the run silently, no toast.
                EndRun();
                return;
            }
            if (GarageUI.GarageOpen)
            {
                FailRun("Course failed — docked mid-run");
                return;
            }
            if (!StuntArea.Contains(vc.transform.position.x, vc.transform.position.z))
            {
                FailRun("Course failed — left the stunt area");
                return;
            }
            if (vc.IsFlying)
            {
                // Driving courses: taking off is not driving them.
                FailRun("Course failed — took off");
                return;
            }
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                FailRun("Course failed");
                return;
            }
            // Build #29: 5-minute timer — running out fails the run.
            runTimeLeft -= Time.deltaTime;
            if (runTimeLeft <= 0f)
            {
                runTimeLeft = 0f;
                UpdateStatusText();
                FailRun("Out of time — course failed");
                return;
            }
            UpdateStatusText();
            // Box entry for the next gate only (gates are sequential
            // — the player must drive through them in order). The gate
            // counts when the player's position is INSIDE the real
            // trigger box (40 wide x 71.9 tall x 4.5 deep): lateral
            // distance from the centre at most the half-width, along
            // distance at most 2.25 m, height inside the box. A pass
            // outside the box is NOT a fail — the player circles back
            // and jumps through it (see the header: half the boxes sit
            // above ground level, so high gates need ramp launches).
            Gate gate = courseGates[activeCourse][nextGate];
            Vector3 toGate = gate.Centre - vc.transform.position;
            float along = Vector3.Dot(toGate, gate.Normal);
            Vector3 lateral = toGate - gate.Normal * along;
            float horiz = Mathf.Sqrt(lateral.x * lateral.x + lateral.z * lateral.z);
            float py = vc.transform.position.y;
            if (Mathf.Abs(along) <= TriggerBoxHalfDepth
                && horiz <= gate.HalfWidth
                && py >= gate.BottomY && py <= gate.TopY)
            {
                PassGate();
            }
        }

        private void PassGate()
        {
            nextGate++;
            if (nextGate >= courseGates[activeCourse].Length)
            {
                CompleteRun();
                return;
            }
            ShowToast("Gate " + nextGate + "/" + courseGates[activeCourse].Length, 1.5f);
            UpdateRingMaterials();
            UpdateStatusText();
        }

        private void CompleteRun()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                // AddCredits plays the reward chime.
                gameManager.AddCredits(RewardCredits);
            }
            // Build #29: the run's stunt score settles here — the
            // open sequence banks at once so the score is final.
            // Beating the target pays CD2's event bonus on top of
            // the clean-run reward; missing it still pays the
            // +10,000 (the clean run is the win — the target is
            // the bonus, not a second fail condition).
            int runScore = 0;
            int target = courseGates[activeCourse].Length * TargetPointsPerGate;
            if (StuntScoring.Instance != null)
            {
                runScore = StuntScoring.Instance.EndCourseRun(true);
            }
            if (runScore >= target)
            {
                int bonus = (runScore / BonusScoreStep) * BonusCashPerStep;
                if (gameManager != null && bonus > 0)
                {
                    gameManager.AddCredits(bonus);
                }
                ShowToast("COURSE COMPLETE — +10,000 credits — TARGET SMASHED +"
                    + bonus.ToString("N0") + "!", 4f);
            }
            else
            {
                ShowToast("COURSE COMPLETE — +10,000 credits (target "
                    + target.ToString("N0") + " missed: " + runScore.ToString("N0") + ")", 4f);
            }
            EndRun();
        }

        private void FailRun(string reason)
        {
            // Build #29: a failed run just forgets the run — the open
            // sequence banks on its own 3 s later, as always (nothing
            // is ever lost).
            if (StuntScoring.Instance != null)
            {
                StuntScoring.Instance.EndCourseRun(false);
            }
            ShowToast(reason, 3f);
            EndRun();
        }

        private void EndRun()
        {
            // Do not re-prompt for the course the player has just
            // finished / failed — the declined flag clears once they
            // drive 1,000 m away from its start.
            declinedCourse = activeCourse;
            runActive = false;
            activeCourse = -1;
            runTimeLeft = 0f;
            lastStatusString = null;
            if (statusText != null)
            {
                statusText.gameObject.SetActive(false);
            }
            UpdateRingMaterials();
        }

        private void UpdateStatusText()
        {
            if (statusText == null || !runActive)
            {
                return;
            }
            string text = Courses[activeCourse].Name + " — GATE "
                + (nextGate + 1) + "/" + courseGates[activeCourse].Length
                + "  —  " + FormatTime(runTimeLeft);
            if (StuntScoring.Instance != null)
            {
                text += "  —  " + StuntScoring.Instance.CourseRunScore.ToString("N0")
                    + "/" + StuntScoring.Instance.CourseRunTarget.ToString("N0");
            }
            if (text != lastStatusString)
            {
                lastStatusString = text;
                statusText.text = text;
            }
        }

        private static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        // --- popup ---

        public static void ClosePopup()
        {
            if (Instance != null)
            {
                Instance.ClosePopupInternal();
            }
        }

        private bool CanPrompt()
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle
                : null;
            if (vc == null)
            {
                return false;
            }
            if (GarageUI.GarageOpen)
            {
                return false;
            }
            MobileControls controls = MobileControls.Instance;
            if (controls == null || !controls.IsVisible)
            {
                return false;
            }
            if (controls.IsPickerOpen())
            {
                return false;
            }
            if (LoadoutPanel.IsOpen)
            {
                return false;
            }
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                return false;
            }
            if (KahdorJump.Instance != null && KahdorJump.Instance.JumpInProgress)
            {
                return false;
            }
            // Ground courses, in the stunt area only: the player must
            // be driving (not flying, not diving) and the area built.
            if (vc.IsFlying || vc.IsDiving)
            {
                return false;
            }
            if (!StuntGate.IsInStuntArea || !StuntArea.IsBuilt)
            {
                return false;
            }
            // Build #209: and physically inside the rect — the
            // flag is sticky until the return gate, so a gate
            // entrant who flew out over Mars and landed within
            // 500 m of a course start would otherwise be
            // re-prompted on Mars land.
            if (!StuntArea.Contains(vc.transform.position.x, vc.transform.position.z))
            {
                return false;
            }
            return true;
        }

        private void OpenPopup(int courseIndex)
        {
            popupCourse = courseIndex;
            popupOpen = true;
            if (questionText != null)
            {
                int target = courseGates[courseIndex].Length * TargetPointsPerGate;
                questionText.text = Courses[courseIndex].Name + "\n"
                    + courseGates[courseIndex].Length
                    + " gates — 10,000 credits for a clean run.\n5:00 on the clock, target "
                    + target.ToString("N0")
                    + " stunt points.\nDrive through every gate in order — miss one and the run fails.";
            }
            if (popupObj != null)
            {
                popupObj.SetActive(true);
            }
        }

        private void ClosePopupInternal()
        {
            popupOpen = false;
            popupCourse = -1;
            if (popupObj != null)
            {
                popupObj.SetActive(false);
            }
        }

        private void OnPopupYes()
        {
            AudioManager.PlayClick();
            StartRun();
        }

        private void OnPopupNo()
        {
            AudioManager.PlayClick();
            declinedCourse = popupCourse;
            ClosePopupInternal();
        }

        private void BuildUI()
        {
            GameObject root = new GameObject("StuntCourseUI");
            root.transform.SetParent(transform, false);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 140;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            RectTransform rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Progress label, top-centre, visible only mid-run.
            statusText = CreateLabel(root.transform, "", 24);
            statusText.color = new Color(1f, 0.80f, 0.25f, 1f);
            RectTransform statusRect = statusText.rectTransform;
            statusRect.anchorMin = new Vector2(0.5f, 1f);
            statusRect.anchorMax = new Vector2(0.5f, 1f);
            statusRect.pivot = new Vector2(0.5f, 1f);
            statusRect.anchoredPosition = new Vector2(0f, -64f);
            // Build #29: widened for the timer + score/target line.
            statusRect.sizeDelta = new Vector2(760f, 36f);

            // Popup root (full-screen, hidden until prompted).
            popupObj = new GameObject("StuntCoursePopup");
            popupObj.transform.SetParent(root.transform, false);
            RectTransform popupRect = popupObj.AddComponent<RectTransform>();
            popupRect.anchorMin = Vector2.zero;
            popupRect.anchorMax = Vector2.one;
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;

            // Dim blocker: taps outside the panel count as NO.
            GameObject blockerObj = new GameObject("StuntCourseBlocker");
            blockerObj.transform.SetParent(popupObj.transform, false);
            Image blockerImage = blockerObj.AddComponent<Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
            RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            Button blockerButton = blockerObj.AddComponent<Button>();
            blockerButton.onClick.AddListener(OnPopupNo);

            // Centred panel (self-destruct dialog shape).
            GameObject panel = new GameObject("StuntCoursePanel");
            panel.transform.SetParent(popupObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 340f);
            panelRect.anchoredPosition = Vector2.zero;

            Text titleText = CreateLabel(panel.transform, "STUNT COURSE", 24);
            titleText.color = new Color(1f, 0.80f, 0.25f, 1f);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -14f);
            titleRect.sizeDelta = new Vector2(0f, 36f);

            questionText = CreateLabel(panel.transform, "", 20);
            RectTransform questionRect = questionText.rectTransform;
            questionRect.anchorMin = new Vector2(0.5f, 0.5f);
            questionRect.anchorMax = new Vector2(0.5f, 0.5f);
            questionRect.pivot = new Vector2(0.5f, 0.5f);
            questionRect.anchoredPosition = new Vector2(0f, 30f);
            questionRect.sizeDelta = new Vector2(520f, 120f);

            Button yesButton = CreatePopupButton(panel.transform, "YES",
                new Color(0.16f, 0.45f, 0.20f, 0.95f));
            RectTransform yesRect = yesButton.GetComponent<RectTransform>();
            yesRect.anchorMin = new Vector2(0.5f, 0f);
            yesRect.anchorMax = new Vector2(0.5f, 0f);
            yesRect.pivot = new Vector2(0.5f, 0.5f);
            yesRect.anchoredPosition = new Vector2(-130f, 52f);
            yesButton.onClick.AddListener(OnPopupYes);

            Button noButton = CreatePopupButton(panel.transform, "NO",
                new Color(0.55f, 0.18f, 0.16f, 0.95f));
            RectTransform noRect = noButton.GetComponent<RectTransform>();
            noRect.anchorMin = new Vector2(0.5f, 0f);
            noRect.anchorMax = new Vector2(0.5f, 0f);
            noRect.pivot = new Vector2(0.5f, 0.5f);
            noRect.anchoredPosition = new Vector2(130f, 52f);
            noButton.onClick.AddListener(OnPopupNo);
        }

        private static void ShowToast(string message, float seconds)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(message, seconds);
            }
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateLabel(Transform parent, string content, int fontSize)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = UiFont();
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreatePopupButton(Transform parent, string label, Color color)
        {
            GameObject go = new GameObject("PopupButton");
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = new Color(
                Mathf.Min(1f, color.r + 0.12f), Mathf.Min(1f, color.g + 0.12f),
                Mathf.Min(1f, color.b + 0.12f), color.a);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.95f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240f, 64f);
            Text labelText = CreateLabel(go.transform, label, 20);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
