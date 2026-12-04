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
    /// COURSES (plan SU; world = origin + plan*1 (build #87: 1 SU is 1 m); north = -Z):
    ///   1 Spine Sprint — entry spine, 6 gates north along x 0.
    ///   2 Ramp Field Run — west column of the ramp field, 4 gates
    ///     (big_ramp, car_ramp, small_ramp_half, finish).
    ///   3 Loop Run — the two big loops, 4 gates (entry + exit each).
    ///   4 HugeRamp Climb — staircase 1 (x 301), 5 gates up the slope.
    ///   5 Gap Run — under gap deck 2, 4 gates east along z -164/-150.
    ///   6 Race Gates — the middle three checkpoint_plane banners, 3.
    ///   7 Ring Run — small ring, mid-point, big ring, finish, 4.
    ///   8 Train Line Run — east along the rails, 3 gates.
    ///   9 Volcano Lap — a lap around the volcano pool, 4 gates.
    ///
    /// GATE PASS RULE (the sky course's plane-crossing rule, adapted
    /// for ground gates): crossing a gate's plane in the travel
    /// direction counts only when the player is inside the gate's
    /// corridor — horizontal distance from the gate centre at most
    /// the half-width, and height inside the gate's band
    /// (surface - 100 m .. top + 400 m, generous so kicker launches
    /// and ramp air still count). Crossing outside the corridor is
    /// a miss and the run fails. Driving around a gate without
    /// crossing its plane does not fail — the player can turn around
    /// and try again. A run also fails if the player takes off
    /// (these are DRIVING courses — flying over the gates is not
    /// driving them), leaves the stunt area, or docks mid-run.
    ///
    /// GATE HEIGHTS: each gate carries a plan Y (the expected driving
    /// height in SU, 0 = ground). The runtime reads the driving
    /// surface under the gate with the y-aware GroundHeight.At, seeded
    /// with that height — the same surface the vehicle actually drives
    /// on, so a gate on a ramp, a staircase or a deck sits on its
    /// surface and a gate under an elevated deck sits on the ground
    /// below it. The ring visual is a vertical torus (the sky course's
    /// BuildTorusMesh): radius = half-width, centre half-width above
    /// the surface so the ring stands on the ground like an arch.
    /// Next gate gold, upcoming cyan, passed green.
    ///
    /// THE GAP DECKS ARE NOT JUMPABLE BY DRIVING (found while
    /// designing course 5): the deck-1 gap is 36 m wide and the decks
    /// sit 24 m up; at 48 m/s (84 boosted) a car crosses 36 m in
    /// 0.75 s (0.43 s) but drops only ~2.8 m (~0.9 m) in that time —
    /// and landing on deck 2 would need to GAIN 24 m, which the crest
    /// launch never gives off a flat deck edge — so no driving line
    /// spans the gap. Course 5 therefore runs on the ground UNDER gap
    /// deck 2, through the gap's shadow, with the decks overhead. A future build could
    /// add a real jump (kicker + launch) if Jesse wants the decks
    /// themselves driven.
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
        private const float CourseTimeSeconds = 300f;
        private const int TargetPointsPerGate = 2500;
        private const int BonusScoreStep = 10000;
        private const int BonusCashPerStep = 1000;

        // Height band slack around a gate (metres): the player must be
        // inside [surface - 100, top + 400] at the crossing — generous
        // so kicker launches and ramp air still count, tight enough
        // that flying over a gate does not (and takeoff fails the run
        // outright anyway).
        private const float GateBandBelow = 100f;
        private const float GateBandAbove = 400f;

        // --- course definitions (plan SU) ---

        private struct GateDef
        {
            public float X, Z;      // plan position
            public float PlanY;     // expected driving height (SU, 0 = ground)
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
        private static readonly CourseDef[] Courses = new CourseDef[]
        {
            new CourseDef
            {
                Name = "SPINE SPRINT",
                StartX = 0f, StartZ = 460f, StartYaw = 180f,
                Gates = new GateDef[]
                {
                    new GateDef { X = 0f, Z = 400f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 0f, Z = 320f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 0f, Z = 240f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 0f, Z = 160f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 0f, Z = 80f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 0f, Z = 0f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                },
            },
            new CourseDef
            {
                Name = "RAMP FIELD RUN",
                StartX = -560f, StartZ = 460f, StartYaw = 180f,
                Gates = new GateDef[]
                {
                    // big_ramp (-520, 400): gate at the ramp midpoint
                    // (local z 16, profile ~7.8 SU).
                    new GateDef { X = -520f, Z = 384f, PlanY = 8f, Yaw = 180f, HalfWidth = 2.5f },
                    // car_ramp (-520, 280): tiny ramp, gate at its centre.
                    new GateDef { X = -520f, Z = 280f, PlanY = 3f, Yaw = 180f, HalfWidth = 2.5f },
                    // small_ramp_half (-520, 160): midpoint (local z 8,
                    // profile ~2.3 SU).
                    new GateDef { X = -520f, Z = 144f, PlanY = 2f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = -520f, Z = 60f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                },
            },
            new CourseDef
            {
                Name = "LOOP RUN",
                StartX = 0f, StartZ = -80f, StartYaw = 180f,
                Gates = new GateDef[]
                {
                    // big_looping 1 at (0, -160): entry gate on the
                    // ground at the loop's bottom point; the loop lock
                    // engages just before the crossing.
                    new GateDef { X = 0f, Z = -160f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    // Exit gate 80 SU past the loop's bottom point.
                    new GateDef { X = 0f, Z = -240f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    // big_looping 2 at (0, -320).
                    new GateDef { X = 0f, Z = -320f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    // Finish 60 SU past loop 2 — clear of gap deck 1,
                    // whose south slab edge is at z -400.
                    new GateDef { X = 0f, Z = -380f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                },
            },
            new CourseDef
            {
                Name = "HUGERAMP CLIMB",
                StartX = 301f, StartZ = 560f, StartYaw = 180f,
                Gates = new GateDef[]
                {
                    // Staircase 1 (x 301): slope 105 SU over z 480->160.
                    // Gate 1 sits past the kicker landing zone (the
                    // base kicker at z 512 launches the player onto the
                    // slope around z 466 — a gate at z 480 would be
                    // crossed mid-air, above its band). Heights are the
                    // slope height at each z: 105 * (480 - z) / 320.
                    new GateDef { X = 301f, Z = 440f, PlanY = 13f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 301f, Z = 360f, PlanY = 39f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 301f, Z = 280f, PlanY = 66f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 301f, Z = 200f, PlanY = 92f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 301f, Z = 160f, PlanY = 105f, Yaw = 180f, HalfWidth = 2.5f },
                },
            },
            new CourseDef
            {
                Name = "GAP RUN",
                StartX = 246f, StartZ = -164f, StartYaw = 90f,
                Gates = new GateDef[]
                {
                    // Under gap deck 2 (slabs at y 24 SU, 24 m up):
                    // west group, the gap shadow (corona at (356, -150)),
                    // east group, finish. All on the ground.
                    new GateDef { X = 310f, Z = -164f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                    new GateDef { X = 356f, Z = -150f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                    new GateDef { X = 402f, Z = -164f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                    new GateDef { X = 466f, Z = -164f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                },
            },
            new CourseDef
            {
                Name = "RACE GATES",
                StartX = -320f, StartZ = -540f, StartYaw = 90f,
                Gates = new GateDef[]
                {
                    // The middle three checkpoint_plane banners
                    // (z -540). Wider corridor (7.5 m) — the banners
                    // are 40 m wide; the rings mark the gate.
                    new GateDef { X = -240f, Z = -540f, PlanY = 0f, Yaw = 90f, HalfWidth = 7.5f },
                    new GateDef { X = 0f, Z = -540f, PlanY = 0f, Yaw = 90f, HalfWidth = 7.5f },
                    new GateDef { X = 240f, Z = -540f, PlanY = 0f, Yaw = 90f, HalfWidth = 7.5f },
                },
            },
            new CourseDef
            {
                Name = "RING RUN",
                StartX = 490f, StartZ = 200f, StartYaw = 180f,
                Gates = new GateDef[]
                {
                    // Small ring centre (490, 30), mid-point, big ring
                    // centre (490, -340), finish.
                    new GateDef { X = 490f, Z = 30f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 490f, Z = -160f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 490f, Z = -340f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = 490f, Z = -520f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                },
            },
            new CourseDef
            {
                Name = "TRAIN LINE RUN",
                StartX = -440f, StartZ = 520f, StartYaw = 90f,
                Gates = new GateDef[]
                {
                    // East along the rails. The train spans x -634..-476,
                    // so the start (and gate 1) sit east of it.
                    new GateDef { X = -200f, Z = 520f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                    new GateDef { X = 80f, Z = 520f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                    new GateDef { X = 360f, Z = 520f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                },
            },
            new CourseDef
            {
                Name = "VOLCANO LAP",
                StartX = -500f, StartZ = -380f, StartYaw = 0f,
                Gates = new GateDef[]
                {
                    // A lap around the volcano pool (-560, -500):
                    // east edge southbound, south edge westbound, west
                    // edge northbound, north edge eastbound (finish).
                    new GateDef { X = -500f, Z = -500f, PlanY = 0f, Yaw = 0f, HalfWidth = 2.5f },
                    new GateDef { X = -560f, Z = -560f, PlanY = 0f, Yaw = 270f, HalfWidth = 2.5f },
                    new GateDef { X = -620f, Z = -500f, PlanY = 0f, Yaw = 180f, HalfWidth = 2.5f },
                    new GateDef { X = -560f, Z = -440f, PlanY = 0f, Yaw = 90f, HalfWidth = 2.5f },
                },
            },
        };

        // --- runtime gate data (built in Awake) ---

        private struct Gate
        {
            public Vector3 Centre;   // world, ring centre (surface + halfWidth)
            public Vector3 Normal;   // horizontal travel direction
            public float HalfWidth;
            public float SurfaceY;
            public float TopY;       // SurfaceY + 2 * HalfWidth
        }

        private Gate[][] courseGates;
        private Vector3[] courseStarts;
        private GameObject[][] ringObjects;
        private MeshRenderer[][] ringRenderers;
        private Material matIdle;
        private Material matNext;
        private Material matPassed;

        // --- run state ---
        private bool runActive;
        private int activeCourse = -1;
        private int nextGate;
        private float prevPlaneDist;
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
                    // The driving surface under the gate, seeded with
                    // the definition's expected height: a ramp / slope /
                    // deck gate reads its surface, a gate under an
                    // elevated deck reads the ground below it (the deck
                    // only counts when at or above it).
                    float surfaceY = GroundHeight.At(gx, gz, StuntArea.WorldY(gd.PlanY));
                    Gate gate = new Gate();
                    gate.Normal = YawNormal(gd.Yaw);
                    gate.HalfWidth = gd.HalfWidth;
                    gate.SurfaceY = surfaceY;
                    gate.TopY = surfaceY + 2f * gd.HalfWidth;
                    gate.Centre = new Vector3(gx, surfaceY + gd.HalfWidth, gz);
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
            Gate first = courseGates[course][0];
            prevPlaneDist = Vector3.Dot(first.Centre - start, first.Normal);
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
            // Plane crossing for the next gate only (gates are
            // sequential — the player must drive through them in
            // order). plane > 0: gate still ahead; plane <= 0:
            // crossed. Only the forward (+ to -) crossing counts;
            // a backward crossing is the player going the wrong
            // way and is ignored. The crossing counts only inside
            // the gate's corridor (horizontal distance from the
            // centre at most the half-width) and height band
            // (surface - 100 m .. top + 400 m) — crossing outside
            // either is a miss.
            Gate gate = courseGates[activeCourse][nextGate];
            Vector3 toGate = gate.Centre - vc.transform.position;
            float plane = Vector3.Dot(toGate, gate.Normal);
            if (prevPlaneDist > 0f && plane <= 0f)
            {
                Vector3 lateral = toGate - gate.Normal * plane;
                float horiz = Mathf.Sqrt(lateral.x * lateral.x + lateral.z * lateral.z);
                float py = vc.transform.position.y;
                if (horiz <= gate.HalfWidth
                    && py >= gate.SurfaceY - GateBandBelow
                    && py <= gate.TopY + GateBandAbove)
                {
                    PassGate();
                }
                else
                {
                    FailRun("Missed a gate — course failed");
                    return;
                }
            }
            prevPlaneDist = plane;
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
