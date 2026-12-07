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
    /// COURSES (build #221, 2026-12-07, Jesse — the CD2 tracks are
    /// gone with the CD2 meshes): the stunt park's own two courses
    /// (plan coords; world = origin + plan*1; north = -Z):
    ///   "Park Loop" — 9 gates, driving, starting on the east leg
    ///   (1200, 1100) heading north: spiral entry -> deck jump ->
    ///   big-air -> banked turn exit -> loop top -> half-loop top ->
    ///   half-pipe -> slalom -> finish. 5:00, target 2,500/gate.
    ///   "Sky Loop" — 14 rings, FLYING, starting above the west leg
    ///   (300, 1150, y 90) heading north: 8 rings climbing 90 ->
    ///   210 m then diving 210 -> 90 m, then 6 slalom rings
    ///   alternating +/- 30 m lateral at 120-180 m. 1:15, NO score
    ///   target (a flying run earns no ground tricks — the clean
    ///   run itself is the win, +10,000 flat, the old sky course's
    ///   pattern). NOT a true vertical loop: the gate normals are
    ///   horizontal-only (YawNormal), so a vertical loop would need
    ///   the plane-crossing pass rule — a follow-up if Jesse wants it.
    ///
    /// GATE PASS RULE (build #103 — a DELIBERATE change from #28's
    /// plane-crossing rule, to be read with it): the gate counts when
    /// the player's position ENTERS the trigger box (3D overlap, like
    /// CD2's trigger). Per-frame inside-test is safe (4.5 m deep vs
    /// at most 1.4 m/frame at 84 m/s). A plane crossing outside the box
    /// does NOT fail the run — the player can circle back and jump
    /// through it. Rationale: half the gates' box bottoms are above
    /// ground level, so high gates REQUIRE ramp launches — that IS
    /// the stunt-race design. The run still fails on takeoff /
    /// landing (mode change) / leaving the area / docking / timer out.
    ///
    /// GATE HEIGHTS: each gate carries a plan Y — the trigger box's
    /// cube y (the box centre is cube_y + 27.5, the box spans
    /// centre +/- 35.95). The ring visual is a vertical torus (the sky
    /// course's BuildTorusMesh): radius = half-width, centre at the
    /// box centre. Next gate gold, upcoming cyan, passed green.
    ///
    /// POPUP GATING: the popup only opens in the stunt area, with
    /// the area built, for a course whose mode matches the player's
    /// (driving player -> driving course, flying player -> flying
    /// course). The player reaches the area through the StuntGate;
    /// a fly-in without the gate never sees a popup.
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

        // 2026-12-07 (build #221): NPCs drive — they must never be
        // given the flying course (they cannot fly rings at 90-210 m).
        // The driving courses are the FIRST DrivingCourseCount entries
        // of Courses, so NpcAI picks Random.Range(0, DrivingCourseCount).
        public static int DrivingCourseCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Courses.Length; i++)
                {
                    if (!Courses[i].Flying)
                    {
                        n++;
                    }
                }
                return n;
            }
        }

        public static bool CourseIsFlying(int courseIndex)
        {
            if (courseIndex < 0 || courseIndex >= Courses.Length)
            {
                return false;
            }
            return Courses[courseIndex].Flying;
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

        private const int TargetPointsPerGate = 2500;
        private const int BonusScoreStep = 10000;
        private const int BonusCashPerStep = 1000;

        // --- course definitions (plan coords) ---

        private struct GateDef
        {
            public float X, Z;      // plan position
            public float PlanY;     // trigger cube y; box centre = PlanY + 27.5
            public float Yaw;       // travel direction (0 S, 90 E, 180 N, 270 W)
            public float HalfWidth; // corridor half-width (m) == ring radius
        }

        private struct CourseDef
        {
            public string Name;
            public float StartX, StartZ, StartYaw;
            public float StartY;    // absolute world Y of the start (10 = arena floor, 90 = sky)
            public bool Flying;     // true = a flying course (rings in the air)
            public float TimeSeconds;
            public bool HasScoreTarget; // false = clean run pays flat, no target
            public GateDef[] Gates;
        }

        // Yaw 180 = north (-Z), 90 = east (+X), 0 = south (+Z), 270 = west.
        // Park Loop gate order follows the driving circuit clockwise
        // (see StuntParkLayout): spiral entry -> deck jump -> big-air
        // -> banked turn exit -> loop top -> half-loop top -> half-pipe
        // -> slalom -> finish. Sky Loop gates run north above the west
        // leg: climb 90 -> 210, dive 210 -> 90, then slalom.
        private static readonly CourseDef[] Courses = new CourseDef[]
        {
            new CourseDef
            {
                Name = "Park Loop", StartX = 1200f, StartZ = 1100f, StartYaw = 180f,
                StartY = 10f, Flying = false, TimeSeconds = 300f, HasScoreTarget = true,
                Gates = new GateDef[]
                {
                    // Spiral entry (1325, 850): heading south into the helix.
                    new GateDef { X = 1325f, Z = 850f, PlanY = -7.5f, Yaw = 0f, HalfWidth = 12f },
                    // Deck jump (1275, 795): mid-air off the 30 m deck, y ~ 33.
                    new GateDef { X = 1275f, Z = 795f, PlanY = 5.5f, Yaw = 180f, HalfWidth = 10f },
                    // Big-air (885, 300): mid-gap, y ~ 25.
                    new GateDef { X = 885f, Z = 300f, PlanY = -2.5f, Yaw = 270f, HalfWidth = 12f },
                    // Banked turn exit (300, 360): heading south.
                    new GateDef { X = 300f, Z = 360f, PlanY = -7.5f, Yaw = 0f, HalfWidth = 12f },
                    // Loop top (300, 700): y = 40.
                    new GateDef { X = 300f, Z = 700f, PlanY = 12.5f, Yaw = 0f, HalfWidth = 10f },
                    // Half-loop top (300, 1000): y = 40, exits flying south.
                    new GateDef { X = 300f, Z = 1000f, PlanY = 12.5f, Yaw = 0f, HalfWidth = 10f },
                    // Half-pipe (600, 1200): heading east across the pipe.
                    new GateDef { X = 600f, Z = 1200f, PlanY = -7.5f, Yaw = 90f, HalfWidth = 12f },
                    // Slalom (950, 1200): mid-slalom, heading east.
                    new GateDef { X = 950f, Z = 1200f, PlanY = -7.5f, Yaw = 90f, HalfWidth = 8f },
                    // Finish (1200, 1100): back at the start, heading north.
                    new GateDef { X = 1200f, Z = 1100f, PlanY = -7.5f, Yaw = 180f, HalfWidth = 12f },
                }
            },
            new CourseDef
            {
                Name = "Sky Loop", StartX = 300f, StartZ = 1150f, StartYaw = 180f,
                StartY = 90f, Flying = true, TimeSeconds = 75f, HasScoreTarget = false,
                Gates = new GateDef[]
                {
                    // Climb: 90 -> 210 m (PlanY = ringY - 27.5).
                    new GateDef { X = 300f, Z = 1050f, PlanY = 92.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 300f, Z = 950f, PlanY = 122.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 300f, Z = 850f, PlanY = 152.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 300f, Z = 750f, PlanY = 182.5f, Yaw = 180f, HalfWidth = 12f },
                    // Dive: 210 -> 90 m.
                    new GateDef { X = 300f, Z = 650f, PlanY = 152.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 300f, Z = 550f, PlanY = 122.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 300f, Z = 450f, PlanY = 92.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 300f, Z = 350f, PlanY = 62.5f, Yaw = 180f, HalfWidth = 12f },
                    // Slalom: alternating +/- 30 m lateral, 120-180 m.
                    new GateDef { X = 270f, Z = 300f, PlanY = 92.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 330f, Z = 260f, PlanY = 122.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 270f, Z = 220f, PlanY = 92.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 330f, Z = 180f, PlanY = 122.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 270f, Z = 140f, PlanY = 92.5f, Yaw = 180f, HalfWidth = 12f },
                    new GateDef { X = 330f, Z = 100f, PlanY = 122.5f, Yaw = 180f, HalfWidth = 12f },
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
        // mars"): the race gates sit inside the CD2 rect, which is
        // ALSO Mars land (Mars = Terran +60000 X, WorldForX(x >=
        // 50000) = Mars). The rings are built once in Awake, so a
        // player flying over Mars saw all the cyan rings. They are
        // NOT deleted: a Terran player who entered through the
        // StuntGate still needs them (they are the only gate
        // visuals). Instead they render only for a stunt-area
        // player physically inside the rect — and (build #221) only
        // on Terran (see UpdateRingVisibility). Cached so SetActive
        // runs only on a change, not every frame.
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
                // stunt area, docks, pauses, changes mode (lands /
                // takes off), or another modal takes over.
                bool dismiss = vc == null || popupCourse < 0 || !CanPrompt(popupCourse)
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
            if (vc == null)
            {
                return;
            }
            // Nearest course whose mode matches the player's
            // (driving player -> driving course, flying player ->
            // flying course) — a driving player on the ground
            // below the Sky Loop start must never be offered it,
            // and a flying player above the Park Loop start must
            // never be offered that one.
            int nearest = -1;
            float nearestDist = PopupRadius;
            for (int i = 0; i < Courses.Length; i++)
            {
                if (!CanPrompt(i))
                {
                    continue;
                }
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
                // 2026-12-07 (build #221): the start Y is explicit
                // in the def — the arena floor (10) for a driving
                // course, the sky (90) for a flying one. GroundHeight
                // would return the floor for both (the flying start
                // is in the air, not on the ground).
                courseStarts[c] = new Vector3(sx, def.StartY, sz);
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
                    // visual sits at the box centre (radius = half-width).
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
            // 2026-12-07 (build #221, Part A — the #209 fix did not
            // hold): the world check. #209 gated on the flag + the
            // rect, but the flag is set by the Terran gate transit
            // and cleared ONLY by the return gate — a player who
            // gates in, then travels to Mars (jumpgate/Khador never
            // clears the flag), then stands on Mars land inside the
            // rect satisfied all three #209 conditions and the rings
            // rendered on Mars. PlayerInStuntArea is flag AND
            // CurrentWorld == Terran (the #213 pattern), so the
            // rings render only for a Terran player actually in
            // the stunt area.
            bool show = vc != null && StuntArea.PlayerInStuntArea()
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
            // wrong world. 2026-12-07 (build #221, Part A): the
            // world check — a stale flag on Mars must not start a
            // run (see UpdateRingVisibility).
            if (!StuntArea.PlayerInStuntArea() || !StuntArea.IsBuilt)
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
            // The player drives/flies the course manually — drop any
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
            CourseDef def = Courses[course];
            if (def.Flying)
            {
                // Flying course: be flying at the start (the popup
                // only opens while flying — this is belt and braces).
                // TeleportPlayer does not snap to ground, so the
                // player stays airborne at the start altitude.
                if (vc.IsDiving)
                {
                    vc.ExitDiveToFly();
                }
                if (!vc.IsFlying)
                {
                    vc.ToggleFly();
                }
            }
            else
            {
                // Ground course: land first if somehow flying (the popup
                // never opens while flying — this is belt and braces).
                if (vc.IsDiving)
                {
                    vc.ExitDiveToFly();
                }
                if (vc.IsFlying)
                {
                    vc.ToggleFly();
                }
            }
            Vector3 start = courseStarts[course];
            float yaw = def.StartYaw;
            JumpGateSystem.TeleportPlayer(start, yaw, false);
            runActive = true;
            activeCourse = course;
            nextGate = 0;
            runTimeLeft = def.TimeSeconds;
            lastStatusString = null;
            int target = def.HasScoreTarget
                ? courseGates[course].Length * TargetPointsPerGate
                : 0;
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
            if (def.HasScoreTarget)
            {
                ShowToast(def.Name + " — " + courseGates[course].Length
                    + " gates, " + FormatTime(def.TimeSeconds) + " — score "
                    + target.ToString("N0") + " stunt points!", 3f);
            }
            else
            {
                ShowToast(def.Name + " — " + courseGates[course].Length
                    + " rings, " + FormatTime(def.TimeSeconds)
                    + " — fly through every ring in order!", 3f);
            }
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
            CourseDef def = Courses[activeCourse];
            if (def.Flying)
            {
                // Flying course: landing is not flying it.
                if (!vc.IsFlying)
                {
                    FailRun("Course failed — landed");
                    return;
                }
            }
            else
            {
                // Driving course: taking off is not driving it.
                if (vc.IsFlying)
                {
                    FailRun("Course failed — took off");
                    return;
                }
            }
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                FailRun("Course failed");
                return;
            }
            // Build #29: run timer — running out fails the run.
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
            // — the player must drive/fly through them in order). The gate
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
            CourseDef def = Courses[activeCourse];
            if (!def.HasScoreTarget)
            {
                // Flying course: no score target (a flying run earns
                // no ground tricks) — the clean run itself is the
                // win, +10,000 flat, the old sky course's pattern.
                if (StuntScoring.Instance != null)
                {
                    StuntScoring.Instance.EndCourseRun(true);
                }
                ShowToast("COURSE COMPLETE — +10,000 credits!", 4f);
                EndRun();
                return;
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
            if (Courses[activeCourse].HasScoreTarget && StuntScoring.Instance != null)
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

        private bool CanPrompt(int courseIndex)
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
            // 2026-12-07 (build #221): the course's mode must match
            // the player's — a driving course needs a driving player,
            // a flying course needs a flying player. Diving prompts
            // for neither (underwater is not the stunt area).
            if (vc.IsDiving)
            {
                return false;
            }
            if (courseIndex < 0 || courseIndex >= Courses.Length)
            {
                return false;
            }
            if (Courses[courseIndex].Flying != vc.IsFlying)
            {
                return false;
            }
            // 2026-12-07 (build #221, Part A): the world check —
            // a stale flag on Mars must not offer a run (see
            // UpdateRingVisibility).
            if (!StuntArea.PlayerInStuntArea() || !StuntArea.IsBuilt)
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
                CourseDef def = Courses[courseIndex];
                if (def.HasScoreTarget)
                {
                    int target = courseGates[courseIndex].Length * TargetPointsPerGate;
                    questionText.text = def.Name + "\n"
                        + courseGates[courseIndex].Length
                        + " gates — 10,000 credits for a clean run.\n"
                        + FormatTime(def.TimeSeconds) + " on the clock, target "
                        + target.ToString("N0")
                        + " stunt points.\nDrive through every gate in order — miss one and the run fails.";
                }
                else
                {
                    questionText.text = def.Name + "\n"
                        + courseGates[courseIndex].Length
                        + " rings — 10,000 credits for a clean run.\n"
                        + FormatTime(def.TimeSeconds)
                        + " on the clock.\nFly through every ring in order — miss one and the run fails.";
                }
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
