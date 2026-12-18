using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-02 (Jesse): sky ring obstacle course — 15 rings in
    /// a zigzag through the sky, 10,000 credits for a clean run.
    ///
    /// COURSE: a straight run north at x = 1500, z from -500 to
    /// +550 (14 gaps of 75 m = 1,050 m straight-line), y = 120,
    /// rings alternating ±30 m sideways and ±10 m up/down, so each
    /// leg is sqrt(75^2 + 60^2 + 20^2) ≈ 98 m and the flown path
    /// is ≈ 1,373 m. Clearances: nearest town Goldfield (2000, 0)
    /// is 500 m east; the sky station disc (0, 200, 0) and the
    /// jump gate (0, 300, 0) are 1,500 m west; the rings sit 120 m
    /// above open desert, above every town structure. Ring: torus,
    /// 12 m radius, 1.2 m tube (the jump gate's BuildTorusMesh).
    ///
    /// TIMER — 45 s, set for a STOCK ship (no booster, no engine
    /// upgrades): fly speed at full slider = TopSpeed; stock
    /// Batmobile 48 m/s, stock 1989 Batwing 50 m/s (engine +12% /
    /// level, boost x1.75 — the timer assumes neither). Flown
    /// 1,373 m at 48 m/s is 28.6 s at top speed; accel from the
    /// teleport start + 14 turns make a clean stock run ≈ 31–33 s,
    /// and even the slowest stock flyer (Nemesis 40 m/s) clears in
    /// ≈ 37–39 s — 45 s leaves room for wobbles without ever
    /// being free. Faster / upgraded ships just have more margin.
    ///
    /// FLOW: flying within 500 m of the course start (while not
    /// in a run, not docked / paused / in the hangar, not diving,
    /// not in space or the mine) pops "Do you want to start the
    /// obstacle course?" YES / NO. The start is marked by a tall
    /// gold beam so the player can find it from afar. YES
    /// teleports the player to the course start (flying, facing
    /// ring 1), disengages the autopilot, and the run and timer
    /// begin. NO closes the popup and the player keeps flying —
    /// the course does not re-prompt until the player has flown
    /// more than 1,000 m away from the start. Pass ALL 15
    /// rings without missing one AND inside 45 s → +10,000 credits
    /// (repeatable — every clean run pays). Miss a ring or run out
    /// of time → the run fails with a toast; retry via the popup.
    ///
    /// PASS DETECTION: plane-crossing, the Kahdor portal's rule —
    /// crossing a ring's plane (in the travel direction) within
    /// its 12 m inner radius is a pass, crossing outside it is a
    /// miss. Rings are sequential: the next ring is the only one
    /// that counts, so the player must weave through them in
    /// order. Visuals: the next ring is gold, upcoming rings cyan,
    /// passed rings green; progress toasts ("Ring 4/15") and a
    /// countdown timer at the top of the screen during the run.
    /// </summary>
    public class SkyRingCourse : MonoBehaviour
    {
        public static SkyRingCourse Instance { get; private set; }

        public static void Ensure()
        {
            if (Instance != null)
            {
                return;
            }
            GameObject go = new GameObject("SkyRingCourse");
            Instance = go.AddComponent<SkyRingCourse>();
        }

        // --- course geometry ---
        public const int RingCount = 15;
        public const float RingSpacing = 75f;
        public const float RingRadius = 12f;
        public const float RingTube = 1.2f;
        public const float CourseTimeLimit = 45f;
        public const int RewardCredits = 10000;

        // 2026-12-02 (build #34, Jesse): the popup never fired —
        // 70 m spheres around rings that sit ~100 m above normal
        // cruise altitude (fly cruises at 14 m; the nearest a
        // normally-flying player ever gets to a ring centre is
        // 100.6 m). Same radii as the ground courses
        // (StuntCourses): prompt on approach to the course START,
        // dismiss once flown well past it, re-prompt only after
        // leaving and coming back. Head-on, the 500 m zone gives
        // 20.8 s at stock 48 m/s (11.9 s boosted) to read and tap.
        private const float PopupRadius = 500f;
        private const float PopupDismissDistance = 1200f;
        private const float RepromptClearDistance = 1000f;
        private const float StartLeadDistance = 60f;

        // Start beacon: gold pillar over the course start, ground
        // to 300 m, so the start is findable from kilometres away
        // (the 12 m rings are specks at 500 m).
        private const float BeaconRadius = 2.5f;
        private const float BeaconHeight = 300f;

        // Course line: x = 1500, z -500 .. +550, y = 120.
        private static readonly Vector3 CourseBase = new Vector3(1500f, 120f, -500f);
        private const float ZigzagLateral = 30f;
        private const float ZigzagVertical = 10f;

        private Vector3[] ringPositions = new Vector3[RingCount];
        private Vector3[] ringNormals = new Vector3[RingCount];
        private GameObject[] ringObjects = new GameObject[RingCount];
        private MeshRenderer[] ringRenderers = new MeshRenderer[RingCount];
        private Material matIdle;
        private Material matNext;
        private Material matPassed;

        // --- run state ---
        private bool runActive;
        private int nextRing;
        private float runElapsed;
        private float prevPlaneDist;

        // --- popup state ---
        private GameObject popupObj;
        private Text timerText;
        private bool popupOpen;
        // 2026-12-02 (build #34): one decline flag for the whole
        // course, not per ring — the prompt is gated on the course
        // start now, so a per-ring flag has nothing to attach to.
        private bool declined;

        // Course start (the YES teleport destination): ring 1
        // minus the 60 m lead, same expression StartRun uses.
        private Vector3 courseStart;

        private void Awake()
        {
            Instance = this;
            WorldData.OnOriginShifted += OnOriginShifted407;
            matIdle = WorldMaterials.GetEmissive(new Color(0.2f, 1.6f, 2.0f));
            matNext = WorldMaterials.GetEmissive(new Color(1.0f, 0.8f, 0.25f));
            matPassed = WorldMaterials.GetEmissive(new Color(0.25f, 1.0f, 0.35f));
            for (int i = 0; i < RingCount; i++)
            {
                ringPositions[i] = RingPosition(i);
            }
            for (int i = 0; i < RingCount; i++)
            {
                ringNormals[i] = RingNormal(i);
            }
            courseStart = RingPosition(0) - RingNormal(0) * StartLeadDistance;
            BuildRings();
            BuildBeacon();
            BuildUI();
            if (timerText != null)
            {
                timerText.gameObject.SetActive(false);
            }
            if (popupObj != null)
            {
                popupObj.SetActive(false);
            }
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            for (int i = 0; i < ringPositions.Length; i++)
            {
                ringPositions[i].x += deltaX;
            }
            courseStart.x += deltaX;
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


        private void Update()
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle
                : null;
            if (popupOpen)
            {
                // Auto-dismiss if the player flies away, docks,
                // pauses, or another modal takes over. Measured
                // from the course start: flying on through the
                // rings keeps the popup up (ring 15 is ~1,100 m
                // from the start, inside the 1,200 m dismiss).
                bool dismiss = vc == null || !CanPrompt()
                    || Vector3.Distance(vc.transform.position, courseStart)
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
            // Idle: a decline stops declining once the player has
            // flown away from the course start.
            if (declined && vc != null
                && Vector3.Distance(vc.transform.position, courseStart)
                    > RepromptClearDistance)
            {
                declined = false;
            }
            if (vc == null || declined || !CanPrompt())
            {
                return;
            }
            // 2026-12-02 (build #34): prompt on approach to the
            // course START, not on proximity to any ring — the old
            // 70 m ring spheres sat ~100 m above normal cruise
            // altitude and could never fire (see the constants
            // above). One prompt per approach: it opens once on
            // entry, and NO / a finished run blocks it until the
            // player leaves and comes back.
            if (Vector3.Distance(vc.transform.position, courseStart) <= PopupRadius)
            {
                OpenPopup();
            }
        }

        // --- geometry ---

        private static Vector3 RingPosition(int i)
        {
            float z = CourseBase.z + i * RingSpacing;
            float x = CourseBase.x + (i % 2 == 0 ? -ZigzagLateral : ZigzagLateral);
            float y = CourseBase.y + (i % 2 == 0 ? -ZigzagVertical : ZigzagVertical);
            return new Vector3(x, y, z);
        }

        private Vector3 RingNormal(int i)
        {
            Vector3 a = ringPositions[Mathf.Max(0, i - 1)];
            Vector3 b = ringPositions[Mathf.Min(RingCount - 1, i + 1)];
            Vector3 n = b - a;
            return n.sqrMagnitude < 0.001f ? Vector3.forward : n.normalized;
        }

        private void BuildRings()
        {
            Mesh torus = JumpGateSystem.BuildTorusMesh(RingRadius, RingTube, 28, 10);
            for (int i = 0; i < RingCount; i++)
            {
                GameObject ring = new GameObject("RingCourse_Ring" + (i + 1).ToString("00"));
                ring.transform.position = ringPositions[i];
                ring.transform.rotation = Quaternion.LookRotation(ringNormals[i]);
                MeshFilter filter = ring.AddComponent<MeshFilter>();
                filter.mesh = torus;
                MeshRenderer renderer = ring.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = matIdle;
                ringObjects[i] = ring;
                ringRenderers[i] = renderer;
            }
        }

        /// <summary>
        /// 2026-12-02 (build #34, Jesse): a gold pillar over the
        /// course start, ground to 300 m — the start must be
        /// findable from afar, and the 12 m rings are specks at
        /// 500 m. Static world object like the rings themselves
        /// (no per-frame work, no gating — from space or the mine
        /// it is a speck like the rings). The cylinder primitive
        /// carries a collider; it is destroyed so the beam can
        /// never block a trigger, a raycast, or a shot.
        /// </summary>
        private void BuildBeacon()
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "RingCourse_StartBeam";
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = new Vector3(
                courseStart.x, BeaconHeight * 0.5f, courseStart.z);
            beam.transform.localScale = new Vector3(
                BeaconRadius * 2f, BeaconHeight * 0.5f, BeaconRadius * 2f);
            beam.GetComponent<Renderer>().sharedMaterial = matNext;
            Collider beamCollider = beam.GetComponent<Collider>();
            if (beamCollider != null)
            {
                Object.Destroy(beamCollider);
            }
        }

        private void UpdateRingMaterials()
        {
            for (int i = 0; i < RingCount; i++)
            {
                if (ringRenderers[i] == null)
                {
                    continue;
                }
                Material mat = matIdle;
                if (runActive)
                {
                    if (i < nextRing)
                    {
                        mat = matPassed;
                    }
                    else if (i == nextRing)
                    {
                        mat = matNext;
                    }
                }
                ringRenderers[i].sharedMaterial = mat;
            }
        }

        // --- run ---

        public void StartRun()
        {
            VehicleController vc = GameManager.Instance != null
                ? GameManager.Instance.PlayerVehicle
                : null;
            if (vc == null)
            {
                return;
            }
            // The course lives in the ground-world sky — a YES
            // tap from anywhere else (it cannot normally happen:
            // the popup only opens there) is refused, not
            // teleported into the wrong world.
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                ShowToast("The course is in the ground-world sky", 2f);
                return;
            }
            ClosePopupInternal();
            MobileControls controls = MobileControls.Instance;
            if (controls != null)
            {
                controls.ClosePickers();
            }
            LoadoutPanel.HideIfOpen();
            // The player flies the course manually — drop any
            // autopilot + station lock first, and clear a latched
            // STOP so the flight cannot stall on it.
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
            // Dive out first, then take off if grounded — the
            // mode is set before the teleport, the Kahdor jump's
            // order, so no follow step can yank the vehicle back.
            if (vc.IsDiving)
            {
                vc.ExitDiveToFly();
            }
            if (!vc.IsFlying)
            {
                vc.ToggleFly();
            }
            Vector3 normal = RingNormal(0);
            Vector3 start = RingPosition(0) - normal * StartLeadDistance;
            float yaw = Mathf.Atan2(normal.x, normal.z) * Mathf.Rad2Deg;
            JumpGateSystem.TeleportPlayer(start, yaw, false);
            runActive = true;
            nextRing = 0;
            runElapsed = 0f;
            prevPlaneDist = Vector3.Dot(RingPosition(0) - start, normal);
            declined = false;
            UpdateRingMaterials();
            if (timerText != null)
            {
                timerText.gameObject.SetActive(true);
            }
            UpdateTimerText();
            ShowToast("Fly through all 15 rings — 45 seconds!", 3f);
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
            if (JumpGateSystem.IsInSpace || MineGateway.IsUnderground)
            {
                FailRun("Course failed");
                return;
            }
            runElapsed += Time.deltaTime;
            if (runElapsed >= CourseTimeLimit)
            {
                FailRun("Time up — course failed");
                return;
            }
            // Plane crossing for the next ring only (rings are
            // sequential — the player must weave through them in
            // order). plane > 0: ring still ahead; plane <= 0:
            // crossed. Only the forward (+ to -) crossing counts;
            // a backward crossing is the player going the wrong
            // way and is ignored.
            Vector3 toRing = ringPositions[nextRing] - vc.transform.position;
            float plane = Vector3.Dot(toRing, ringNormals[nextRing]);
            if (prevPlaneDist > 0f && plane <= 0f)
            {
                Vector3 lateral = toRing - ringNormals[nextRing] * plane;
                if (lateral.magnitude <= RingRadius)
                {
                    PassRing();
                }
                else
                {
                    FailRun("Missed a ring — course failed");
                    return;
                }
            }
            prevPlaneDist = plane;
            UpdateTimerText();
        }

        private void PassRing()
        {
            nextRing++;
            if (nextRing >= RingCount)
            {
                CompleteRun();
                return;
            }
            ShowToast("Ring " + nextRing + "/" + RingCount, 1.5f);
            UpdateRingMaterials();
        }

        private void CompleteRun()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                // AddCredits plays the reward chime.
                gameManager.AddCredits(RewardCredits);
            }
            ShowToast("COURSE COMPLETE — +10,000 credits", 4f);
            EndRun();
        }

        private void FailRun(string reason)
        {
            ShowToast(reason, 3f);
            EndRun();
        }

        private void EndRun()
        {
            runActive = false;
            // Do not re-prompt the moment the run ends — the
            // player is standing on the course. The decline
            // clears once they fly 1,000 m from the start; a
            // completed run already ends ~1,100 m out, so it
            // clears at once without re-prompting (the player is
            // outside the 500 m prompt radius by then).
            declined = true;
            if (timerText != null)
            {
                timerText.gameObject.SetActive(false);
            }
            UpdateRingMaterials();
        }

        private void UpdateTimerText()
        {
            if (timerText == null)
            {
                return;
            }
            float remaining = Mathf.Max(0f, CourseTimeLimit - runElapsed);
            timerText.text = "RING " + (nextRing + 1) + "/15  —  " + Mathf.CeilToInt(remaining) + "s";
            timerText.color = remaining <= 10f
                ? new Color(1f, 0.30f, 0.25f, 1f)
                : new Color(1f, 0.80f, 0.25f, 1f);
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
            // 2026-12-02 (build #34): no prompt underwater — a
            // sky-course invitation makes no sense to a diver, and
            // the south beach puts a surfaced diver within the
            // 500 m start radius. Flying and driving both prompt;
            // YES takes off and teleports either way.
            if (vc.IsDiving)
            {
                return false;
            }
            return true;
        }

        private void OpenPopup()
        {
            popupOpen = true;
            if (popupObj != null)
            {
                popupObj.SetActive(true);
            }
        }

        private void ClosePopupInternal()
        {
            popupOpen = false;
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
            declined = true;
            ClosePopupInternal();
        }

        private void BuildUI()
        {
            GameObject root = new GameObject("RingCourseUI");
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

            // Countdown timer, top-centre, visible only mid-run.
            timerText = CreateLabel(root.transform, "", 24);
            timerText.color = new Color(1f, 0.80f, 0.25f, 1f);
            RectTransform timerRect = timerText.rectTransform;
            timerRect.anchorMin = new Vector2(0.5f, 1f);
            timerRect.anchorMax = new Vector2(0.5f, 1f);
            timerRect.pivot = new Vector2(0.5f, 1f);
            timerRect.anchoredPosition = new Vector2(0f, -64f);
            timerRect.sizeDelta = new Vector2(400f, 36f);

            // Popup root (full-screen, hidden until prompted).
            popupObj = new GameObject("RingCoursePopup");
            popupObj.transform.SetParent(root.transform, false);
            RectTransform popupRect = popupObj.AddComponent<RectTransform>();
            popupRect.anchorMin = Vector2.zero;
            popupRect.anchorMax = Vector2.one;
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;

            // Dim blocker: taps outside the panel count as NO.
            GameObject blockerObj = new GameObject("RingCourseBlocker");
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
            GameObject panel = new GameObject("RingCoursePanel");
            panel.transform.SetParent(popupObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 340f);
            panelRect.anchoredPosition = Vector2.zero;

            Text titleText = CreateLabel(panel.transform, "OBSTACLE COURSE", 24);
            titleText.color = new Color(1f, 0.80f, 0.25f, 1f);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -14f);
            titleRect.sizeDelta = new Vector2(0f, 36f);

            Text questionText = CreateLabel(panel.transform,
                "Do you want to start the obstacle course?\n15 rings — 45 seconds — 10,000 credits for a clean run.\nThe gold beam marks the course start.", 20);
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
