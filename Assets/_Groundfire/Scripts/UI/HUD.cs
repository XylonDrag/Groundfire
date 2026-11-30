using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// HUD (W4, DESIGN.md §8 + §10). Singleton, builds its Canvas IN CODE
    /// (legacy UnityEngine.UI only): speed, HP bar, fuel bar, credits,
    /// cargo, reputation, mission tracker (up to 3, with Abandon buttons),
    /// compass strip (N/E/S/W + objective tick), crosshair, garage prompt,
    /// damage-flash vignette, message toasts, world-bounds warning.
    ///
    /// Android-only scope (2026-11-27): there are NO desktop key hints in
    /// this HUD. Nothing here reads Input directly; the tracker Abandon
    /// buttons call MissionManager, and MISSIONS (MobileControls) toggles
    /// the tracker panel via ToggleTrackerPanel().
    ///
    /// §10 API: ShowMessage(string, float), SetObjective(string),
    /// DamageFlash(). Extras for other workers: RefreshTracker(),
    /// ToggleTrackerPanel(), SetTrackerExpanded(bool), ShowGaragePrompt(bool),
    /// ShowBoundsWarning(bool), ShowVehicleDestroyed(), HideVehicleDestroyed(),
    /// SetHUDVisible(bool). The objective line is owned by ObjectiveMarker
    /// (distance readout); SetObjective is its write path.
    /// Max HP is tracked as the highest Health observed — §10 exposes no
    /// max-HP accessor (see DEVIATIONS.md). Fuel capacity is 100 (§2).
    /// 2026-11-29: the hull bar now uses the vehicle's TRUE max health
    /// (VehicleController.Data.MaxHealth, armor upgrades baked in) for its
    /// full scale, with a "HULL current / max" readout and GoF2-style
    /// green -> yellow -> red coloring; the observed-max is kept only as
    /// a fallback if Data is ever null.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        private static HUD instance;
        public static HUD Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("HUD");
                    instance = go.AddComponent<HUD>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        private GameObject canvasObj;
        private GameObject trackerPanel;
        private bool trackerExpanded = true;

        private Text speedText;
        private Text creditsText;
        private Text cargoText;
        private Text repText;
        private Image hullFill;
        private Text hullLabelText;
        private Text hullValueText;
        private Image fuelFill;
        private Text objectiveText;
        private Text toastText;
        private Text lockText;
        private Text diveText;
        private Text altText;
        private Text targetText;
        private Text garagePromptText;
        private Text boundsText;
        private Image flashImage;
        private GameObject destroyedPanel;
        private Text destroyedText;

        // Compass strip (pooled labels, repositioned — no per-frame allocs).
        private RectTransform compassPanelRect;
        private Text compassNorth;
        private Text compassEast;
        private Text compassSouth;
        private Text compassWest;
        private Text compassObjective;
        private const float CompassHalfWidth = 190f;
        private const float CompassVisibleDegrees = 65f;

        // Tracker rows (pooled, 3 max).
        private Text[] trackerTexts = new Text[3];
        private Button[] trackerAbandonButtons = new Button[3];
        private GameObject[] trackerRows = new GameObject[3];

        private float refreshTimer;
        private float toastTimer;
        private float flashAlpha;
        private float maxHpObserved;

        private static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.09f, 0.62f);
        private static readonly Color TextColor = new Color(0.93f, 0.93f, 0.90f, 1f);
        private static readonly Color AccentColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color HpColor = new Color(0.25f, 0.85f, 0.30f, 1f);
        private static readonly Color HullYellowColor = new Color(1f, 0.85f, 0.15f, 1f);
        private static readonly Color HullRedColor = new Color(1f, 0.20f, 0.15f, 1f);
        private static readonly Color FuelColor = new Color(0.20f, 0.60f, 1f, 1f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildUI();
            // PauseMenu is hidden UI with no auto-show; make sure it exists
            // so InputProvider.PausePressed has a reader from boot.
            PauseMenu.EnsureExists();
        }

        private void Update()
        {
            if (canvasObj == null || !canvasObj.activeSelf)
            {
                return;
            }

            // Toast + damage flash timers (real time so they still fade
            // if the world is paused).
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastText != null)
                {
                    toastText.gameObject.SetActive(false);
                }
            }
            if (flashAlpha > 0f)
            {
                flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 1.4f);
                if (flashImage != null)
                {
                    Color c = flashImage.color;
                    c.a = flashAlpha;
                    flashImage.color = c;
                }
            }

            UpdateCompass();

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 0.2f)
            {
                refreshTimer = 0f;
                RefreshReadouts();
            }
        }

        // ---------- §10 API ----------

        /// <summary>§10 API. Toast message for `seconds` (replaces any current toast).</summary>
        public void ShowMessage(string message, float seconds)
        {
            if (toastText == null)
            {
                return;
            }
            toastText.text = message ?? string.Empty;
            toastText.gameObject.SetActive(true);
            toastTimer = Mathf.Max(0.5f, seconds);
        }

        /// <summary>
        /// 2026-11-29 (lock-on missiles): the missile lock status line,
        /// written every frame by VehicleMissileSystem. `locked` = red
        /// "LOCKED — …", acquiring = yellow "LOCKING… …". Pass null or
        /// empty to hide the line. Never a toast — it updates live
        /// while the player aims.
        /// </summary>
        public void SetLockStatus(string status, bool locked)
        {
            if (lockText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                lockText.gameObject.SetActive(false);
                return;
            }
            lockText.text = status;
            lockText.color = locked
                ? new Color(1f, 0.35f, 0.15f, 1f)
                : new Color(1f, 0.85f, 0.15f, 1f);
            lockText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 2026-11-29 (ocean diving): the dive depth line, written
        /// every frame by VehicleController while diving ("DIVING —
        /// 123 m", cyan). Mirrors SetLockStatus: pass null or empty
        /// to hide the line. Never a toast — it updates live while
        /// the player is under water.
        /// </summary>
        public void SetDiveStatus(string status)
        {
            if (diveText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                diveText.gameObject.SetActive(false);
                return;
            }
            diveText.text = status;
            diveText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 2026-11-29 (Jesse): the altimeter line, written every
        /// frame by VehicleController while flying ("ALT — 127 m",
        /// white). Mirrors SetDiveStatus: pass null or empty to hide
        /// the line. Never a toast — it updates live while the player
        /// is in the air.
        /// </summary>
        public void SetAltitudeStatus(string status)
        {
            if (altText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                altText.gameObject.SetActive(false);
                return;
            }
            altText.text = status;
            altText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the target-distance gauge, written
        /// every frame by TargetLockSystem while a target is locked
        /// ("TARGET — Dusthaven 1,240 m", metres to the locked NPC
        /// or station). Mirrors SetAltitudeStatus: pass null or
        /// empty to hide the line. Never a toast — it updates live
        /// while the lock holds.
        /// </summary>
        public void SetTargetStatus(string status)
        {
            if (targetText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                targetText.gameObject.SetActive(false);
                return;
            }
            targetText.text = status;
            targetText.gameObject.SetActive(true);
        }

        /// <summary>
        /// §10 API. Objective line (tracked mission + distance). Written by
        /// ObjectiveMarker; MissionManager does not write it directly.
        /// </summary>
        public void SetObjective(string objective)
        {
            if (objectiveText == null)
            {
                return;
            }
            objectiveText.text = objective ?? string.Empty;
            objectiveText.gameObject.SetActive(!string.IsNullOrEmpty(objective));
        }

        /// <summary>§10 API. Red damage-flash vignette.</summary>
        public void DamageFlash()
        {
            flashAlpha = 0.55f;
            if (flashImage != null)
            {
                Color c = flashImage.color;
                c.a = flashAlpha;
                flashImage.color = c;
            }
        }

        // ---------- extras for other workers ----------

        /// <summary>Rebuilds the 3 tracker rows from MissionManager.ActiveMissions.</summary>
        public void RefreshTracker()
        {
            if (trackerRows[0] == null)
            {
                return;
            }
            MissionManager manager = MissionManager.Instance;
            for (int i = 0; i < 3; i++)
            {
                if (manager != null && i < manager.ActiveMissions.Count)
                {
                    MissionInstance mission = manager.ActiveMissions[i];
                    trackerRows[i].SetActive(true);
                    trackerTexts[i].text = (mission.isStory ? "★ " : "")
                        + mission.ProgressText();
                    MissionInstance captured = mission;
                    trackerAbandonButtons[i].onClick.RemoveAllListeners();
                    trackerAbandonButtons[i].onClick.AddListener(
                        delegate { manager.AbandonMission(captured.id); });
                }
                else
                {
                    trackerRows[i].SetActive(false);
                }
            }
        }

        /// <summary>Called by MobileControls MISSIONS button.</summary>
        public void ToggleTrackerPanel()
        {
            SetTrackerExpanded(!trackerExpanded);
        }

        public void SetTrackerExpanded(bool expanded)
        {
            trackerExpanded = expanded;
            if (trackerPanel != null)
            {
                trackerPanel.SetActive(expanded);
            }
        }

        public bool IsTrackerExpanded { get { return trackerExpanded; } }

        /// <summary>Called by GarageZone (W1) when the player enters/leaves a garage zone.</summary>
        public void ShowGaragePrompt(bool show)
        {
            if (garagePromptText != null)
            {
                garagePromptText.gameObject.SetActive(show);
            }
        }

        /// <summary>Called by WorldBounds (W1) past |x|,|z| 950.</summary>
        public void ShowBoundsWarning(bool show)
        {
            if (boundsText != null)
            {
                boundsText.gameObject.SetActive(show);
            }
        }

        /// <summary>§7: vehicle destroyed panel. Hide via HideVehicleDestroyed() on respawn.</summary>
        public void ShowVehicleDestroyed()
        {
            if (destroyedPanel != null)
            {
                destroyedPanel.SetActive(true);
            }
        }

        public void HideVehicleDestroyed()
        {
            if (destroyedPanel != null)
            {
                destroyedPanel.SetActive(false);
            }
        }

        /// <summary>Hide the whole HUD (main menu) / show it again.</summary>
        public void SetHUDVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        public bool IsHUDVisible
        {
            get { return canvasObj != null && canvasObj.activeSelf; }
        }

        // ---------- per-frame readouts ----------

        private void RefreshReadouts()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }

            if (creditsText != null)
            {
                creditsText.text = gameManager.Credits + " cr";
            }
            if (repText != null)
            {
                repText.text = "Rep " + gameManager.Reputation;
            }

            EconomyManager economy = EconomyManager.Instance;
            if (cargoText != null && economy != null)
            {
                cargoText.text = "Cargo " + economy.CargoUsed + "/" + economy.CargoCapacity;
            }

            VehicleController vehicle = gameManager.PlayerVehicle;
            if (vehicle == null)
            {
                return;
            }
            if (speedText != null)
            {
                int kmh = Mathf.RoundToInt(vehicle.Speed * 3.6f);
                speedText.text = kmh + " km/h";
            }
            if (vehicle.Health > maxHpObserved)
            {
                maxHpObserved = vehicle.Health;
            }
            // 2026-11-29: hull integrity, GoF2-style — the bar's full
            // scale is the vehicle's TRUE max health (Data.MaxHealth,
            // armor upgrades baked in), so it reads correctly from the
            // first second of play; the observed-max is only a fallback
            // if Data is ever null. Numbers + color follow the bar.
            float maxHull = (vehicle.Data != null && vehicle.Data.MaxHealth > 0f)
                ? vehicle.Data.MaxHealth
                : Mathf.Max(maxHpObserved, vehicle.Health);
            float hullFrac = maxHull > 0f
                ? Mathf.Clamp01(vehicle.Health / maxHull) : 1f;
            if (hullFill != null)
            {
                hullFill.fillAmount = hullFrac;
                hullFill.color = HullColorFor(hullFrac);
            }
            if (hullValueText != null)
            {
                hullValueText.text = Mathf.RoundToInt(vehicle.Health)
                    + " / " + Mathf.RoundToInt(maxHull);
            }
            if (fuelFill != null)
            {
                fuelFill.fillAmount = Mathf.Clamp01(vehicle.Fuel / 100f);
            }
        }

        /// <summary>
        /// 2026-11-29: GoF2-style hull color — green above half, yellow
        /// down to a quarter, red below that.
        /// </summary>
        private static Color HullColorFor(float frac)
        {
            if (frac > 0.5f)
            {
                return HpColor;
            }
            if (frac > 0.25f)
            {
                return HullYellowColor;
            }
            return HullRedColor;
        }

        private void UpdateCompass()
        {
            if (compassPanelRect == null)
            {
                return;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                compassPanelRect.gameObject.SetActive(false);
                return;
            }
            compassPanelRect.gameObject.SetActive(true);

            Transform playerTransform = gameManager.PlayerVehicle.transform;
            Vector3 forward = playerTransform.forward;
            // Heading: 0 = +Z (north, Rustport), 90 = +X (east).
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            PlaceCompassLabel(compassNorth, 0f, heading);
            PlaceCompassLabel(compassEast, 90f, heading);
            PlaceCompassLabel(compassSouth, 180f, heading);
            PlaceCompassLabel(compassWest, 270f, heading);

            if (ObjectiveMarker.IsCreated && ObjectiveMarker.Instance.HasObjective)
            {
                Vector3 playerPos = playerTransform.position;
                Vector3 target = ObjectiveMarker.Instance.CurrentObjectivePosition;
                float bearing = Mathf.Atan2(target.x - playerPos.x, target.z - playerPos.z)
                    * Mathf.Rad2Deg;
                PlaceCompassLabel(compassObjective, bearing, heading);
                compassObjective.gameObject.SetActive(true);
            }
            else if (compassObjective != null)
            {
                compassObjective.gameObject.SetActive(false);
            }
        }

        private void PlaceCompassLabel(Text label, float cardinalHeading, float heading)
        {
            if (label == null)
            {
                return;
            }
            float relative = Mathf.DeltaAngle(heading, cardinalHeading);
            if (Mathf.Abs(relative) > CompassVisibleDegrees)
            {
                label.gameObject.SetActive(false);
                return;
            }
            label.gameObject.SetActive(true);
            RectTransform rect = label.rectTransform;
            rect.anchoredPosition = new Vector2(
                relative / CompassVisibleDegrees * CompassHalfWidth, 0f);
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("HUDCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Damage-flash vignette (fullscreen, never intercepts touches).
            GameObject flashObj = new GameObject("DamageFlash");
            flashObj.transform.SetParent(canvasObj.transform, false);
            flashImage = flashObj.AddComponent<Image>();
            flashImage.color = new Color(1f, 0.1f, 0.1f, 0f);
            flashImage.raycastTarget = false;
            RectTransform flashRect = flashObj.GetComponent<RectTransform>();
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = Vector2.zero;
            flashRect.offsetMax = Vector2.zero;

            // Crosshair (centre).
            Text crosshair = CreateText(canvasObj.transform, "Crosshair", "+", 36,
                new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter);
            RectTransform crossRect = crosshair.rectTransform;
            crossRect.anchorMin = new Vector2(0.5f, 0.5f);
            crossRect.anchorMax = new Vector2(0.5f, 0.5f);
            crossRect.sizeDelta = new Vector2(40f, 40f);

            // Top-left: credits / reputation / cargo.
            GameObject statsPanel = CreatePanel(canvasObj.transform, "StatsPanel", PanelColor);
            RectTransform statsRect = statsPanel.GetComponent<RectTransform>();
            statsRect.anchorMin = new Vector2(0f, 1f);
            statsRect.anchorMax = new Vector2(0f, 1f);
            statsRect.offsetMin = new Vector2(12f, -108f);
            statsRect.offsetMax = new Vector2(262f, -12f);
            creditsText = CreateText(statsPanel.transform, "Credits", "0 cr", 24,
                AccentColor, TextAnchor.MiddleLeft);
            AnchorTextFull(creditsText, 8f, -8f, -8f, -62f);
            repText = CreateText(statsPanel.transform, "Rep", "Rep 10", 20,
                TextColor, TextAnchor.MiddleLeft);
            AnchorTextFull(repText, 8f, -38f, -8f, -66f);
            cargoText = CreateText(statsPanel.transform, "Cargo", "Cargo 0/6", 20,
                TextColor, TextAnchor.MiddleLeft);
            AnchorTextFull(cargoText, 8f, -66f, -8f, -92f);

            // Top-centre: compass strip.
            GameObject compassObj = CreatePanel(canvasObj.transform, "Compass", PanelColor);
            compassPanelRect = compassObj.GetComponent<RectTransform>();
            compassPanelRect.anchorMin = new Vector2(0.5f, 1f);
            compassPanelRect.anchorMax = new Vector2(0.5f, 1f);
            compassPanelRect.pivot = new Vector2(0.5f, 1f);
            compassPanelRect.anchoredPosition = new Vector2(0f, -12f);
            compassPanelRect.sizeDelta = new Vector2(420f, 40f);
            compassNorth = CreateCompassLabel(compassObj.transform, "N");
            compassEast = CreateCompassLabel(compassObj.transform, "E");
            compassSouth = CreateCompassLabel(compassObj.transform, "S");
            compassWest = CreateCompassLabel(compassObj.transform, "W");
            compassObjective = CreateCompassLabel(compassObj.transform, "◆");
            compassObjective.color = AccentColor;
            compassObjective.fontSize = 26;

            // Objective line under the compass.
            objectiveText = CreateText(canvasObj.transform, "Objective", string.Empty, 20,
                AccentColor, TextAnchor.MiddleCenter);
            RectTransform objectiveRect = objectiveText.rectTransform;
            objectiveRect.anchorMin = new Vector2(0.5f, 1f);
            objectiveRect.anchorMax = new Vector2(0.5f, 1f);
            objectiveRect.anchoredPosition = new Vector2(0f, -72f);
            objectiveRect.sizeDelta = new Vector2(700f, 28f);
            objectiveText.gameObject.SetActive(false);

            // Toasts under the objective line.
            toastText = CreateText(canvasObj.transform, "Toast", string.Empty, 22,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform toastRect = toastText.rectTransform;
            toastRect.anchorMin = new Vector2(0.5f, 1f);
            toastRect.anchorMax = new Vector2(0.5f, 1f);
            toastRect.anchoredPosition = new Vector2(0f, -104f);
            toastRect.sizeDelta = new Vector2(800f, 30f);
            toastText.gameObject.SetActive(false);

            // 2026-11-29: missile lock status, under the toast line
            // (compass bottom is -52, objective -72..-100, toast
            // -104..-134, so -140..-170 clears them all).
            lockText = CreateText(canvasObj.transform, "LockStatus", string.Empty, 20,
                new Color(1f, 0.85f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform lockRect = lockText.rectTransform;
            lockRect.anchorMin = new Vector2(0.5f, 1f);
            lockRect.anchorMax = new Vector2(0.5f, 1f);
            lockRect.anchoredPosition = new Vector2(0f, -140f);
            lockRect.sizeDelta = new Vector2(800f, 30f);
            lockText.gameObject.SetActive(false);

            // 2026-11-29: dive depth line, under the lock line
            // (lock is -140..-170, so -172..-202 clears it).
            diveText = CreateText(canvasObj.transform, "DiveStatus", string.Empty, 20,
                new Color(0.35f, 0.80f, 1f, 1f), TextAnchor.MiddleCenter);
            RectTransform diveRect = diveText.rectTransform;
            diveRect.anchorMin = new Vector2(0.5f, 1f);
            diveRect.anchorMax = new Vector2(0.5f, 1f);
            diveRect.anchoredPosition = new Vector2(0f, -172f);
            diveRect.sizeDelta = new Vector2(800f, 30f);
            diveText.gameObject.SetActive(false);

            // 2026-11-29 (Jesse): altimeter line, under the dive line
            // (dive is -172..-202, so -204..-234 clears it). Shows
            // only while flying; the dive line takes over under water.
            altText = CreateText(canvasObj.transform, "AltitudeStatus", string.Empty, 20,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform altRect = altText.rectTransform;
            altRect.anchorMin = new Vector2(0.5f, 1f);
            altRect.anchorMax = new Vector2(0.5f, 1f);
            altRect.anchoredPosition = new Vector2(0f, -204f);
            altRect.sizeDelta = new Vector2(800f, 30f);
            altText.gameObject.SetActive(false);

            // 2026-11-30 (Jesse): target-distance gauge, under the
            // altimeter line (alt is -204..-234, so -236..-266
            // clears it). Shows only while a target is locked.
            targetText = CreateText(canvasObj.transform, "TargetStatus", string.Empty, 20,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform targetRect = targetText.rectTransform;
            targetRect.anchorMin = new Vector2(0.5f, 1f);
            targetRect.anchorMax = new Vector2(0.5f, 1f);
            targetRect.anchoredPosition = new Vector2(0f, -236f);
            targetRect.sizeDelta = new Vector2(800f, 30f);
            targetText.gameObject.SetActive(false);

            // World-bounds warning, centre screen.
            boundsText = CreateText(canvasObj.transform, "BoundsWarning",
                "Turn back — edge of the Dustlands", 24,
                new Color(1f, 0.4f, 0.3f, 1f), TextAnchor.MiddleCenter);
            RectTransform boundsRect = boundsText.rectTransform;
            boundsRect.anchorMin = new Vector2(0.5f, 0.5f);
            boundsRect.anchorMax = new Vector2(0.5f, 0.5f);
            boundsRect.anchoredPosition = new Vector2(0f, 120f);
            boundsRect.sizeDelta = new Vector2(700f, 32f);
            boundsText.gameObject.SetActive(false);

            // Top-right: mission tracker (below the touch PAUSE button).
            trackerPanel = CreatePanel(canvasObj.transform, "TrackerPanel", PanelColor);
            RectTransform trackerRect = trackerPanel.GetComponent<RectTransform>();
            trackerRect.anchorMin = new Vector2(1f, 1f);
            trackerRect.anchorMax = new Vector2(1f, 1f);
            trackerRect.pivot = new Vector2(1f, 1f);
            trackerRect.anchoredPosition = new Vector2(-12f, -84f);
            trackerRect.sizeDelta = new Vector2(360f, 168f);
            Text trackerTitle = CreateText(trackerPanel.transform, "TrackerTitle",
                "MISSIONS", 18, AccentColor, TextAnchor.MiddleLeft);
            AnchorTextFull(trackerTitle, 10f, -6f, -10f, -30f);
            for (int i = 0; i < 3; i++)
            {
                GameObject row = new GameObject("TrackerRow" + i);
                row.transform.SetParent(trackerPanel.transform, false);
                RectTransform rowRect = row.AddComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.offsetMin = new Vector2(10f, -68f - i * 42f);
                rowRect.offsetMax = new Vector2(-10f, -32f - i * 42f);
                trackerRows[i] = row;

                trackerTexts[i] = CreateText(row.transform, "RowText", string.Empty, 18,
                    TextColor, TextAnchor.MiddleLeft);
                RectTransform textRect = trackerTexts[i].rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = new Vector2(1f, 1f);
                textRect.offsetMin = new Vector2(0f, 0f);
                textRect.offsetMax = new Vector2(-64f, 0f);

                trackerAbandonButtons[i] = CreateSmallButton(row.transform, "Abandon", "✕");
                RectTransform buttonRect =
                    trackerAbandonButtons[i].GetComponent<RectTransform>();
                buttonRect.anchorMin = new Vector2(1f, 0f);
                buttonRect.anchorMax = new Vector2(1f, 1f);
                buttonRect.offsetMin = new Vector2(-56f, 2f);
                buttonRect.offsetMax = new Vector2(-2f, -2f);
                row.SetActive(false);
            }

            // Bottom-centre: speed + hull integrity (GoF2-style) + fuel.
            // 2026-11-29: taller panel (104, was 84) to fit the "HULL
            // current / max" readout above the hull bar, like Galaxy on
            // Fire 2. Rows from the panel bottom: fuel 6-20, hull bar
            // 24-40, HULL text 44-66, speed 68-100.
            GameObject drivePanel = CreatePanel(canvasObj.transform, "DrivePanel", PanelColor);
            RectTransform driveRect = drivePanel.GetComponent<RectTransform>();
            driveRect.anchorMin = new Vector2(0.5f, 0f);
            driveRect.anchorMax = new Vector2(0.5f, 0f);
            driveRect.pivot = new Vector2(0.5f, 0f);
            driveRect.anchoredPosition = new Vector2(0f, 12f);
            driveRect.sizeDelta = new Vector2(340f, 104f);
            speedText = CreateText(drivePanel.transform, "Speed", "0 km/h", 28,
                TextColor, TextAnchor.MiddleCenter);
            AnchorTextFull(speedText, 8f, -4f, -8f, -34f);
            hullLabelText = CreateText(drivePanel.transform, "HullLabel", "HULL", 18,
                AccentColor, TextAnchor.MiddleLeft);
            AnchorTextFull(hullLabelText, 12f, -38f, -180f, -60f);
            hullValueText = CreateText(drivePanel.transform, "HullValue", "0 / 0", 18,
                TextColor, TextAnchor.MiddleRight);
            AnchorTextFull(hullValueText, 180f, -38f, -12f, -60f);
            hullFill = CreateBar(drivePanel.transform, "HullBar", HpColor, 40f, 24f);
            fuelFill = CreateBar(drivePanel.transform, "FuelBar", FuelColor, 20f, 6f);

            // Garage prompt, just above the drive panel (panel top is
            // at 12 + 104 = 116; prompt centre 134 keeps it clear).
            garagePromptText = CreateText(canvasObj.transform, "GaragePrompt",
                "Tap INTERACT — Enter Garage", 22, AccentColor, TextAnchor.MiddleCenter);
            RectTransform promptRect = garagePromptText.rectTransform;
            promptRect.anchorMin = new Vector2(0.5f, 0f);
            promptRect.anchorMax = new Vector2(0.5f, 0f);
            promptRect.anchoredPosition = new Vector2(0f, 134f);
            promptRect.sizeDelta = new Vector2(600f, 30f);
            garagePromptText.gameObject.SetActive(false);

            // Vehicle-destroyed overlay.
            destroyedPanel = CreatePanel(canvasObj.transform, "DestroyedPanel",
                new Color(0.10f, 0.02f, 0.02f, 0.88f));
            RectTransform destroyedRect = destroyedPanel.GetComponent<RectTransform>();
            destroyedRect.anchorMin = new Vector2(0.5f, 0.5f);
            destroyedRect.anchorMax = new Vector2(0.5f, 0.5f);
            destroyedRect.sizeDelta = new Vector2(520f, 140f);
            destroyedText = CreateText(destroyedPanel.transform, "DestroyedText",
                "Vehicle destroyed — respawning at the nearest garage…", 22,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform destroyedTextRect = destroyedText.rectTransform;
            destroyedTextRect.anchorMin = Vector2.zero;
            destroyedTextRect.anchorMax = Vector2.one;
            destroyedTextRect.offsetMin = new Vector2(16f, 16f);
            destroyedTextRect.offsetMax = new Vector2(-16f, -16f);
            destroyedPanel.SetActive(false);
        }

        private Image CreateBar(Transform parent, string name, Color fillColor,
            float top, float bottom)
        {
            GameObject bgObj = new GameObject(name + "Bg");
            bgObj.transform.SetParent(parent, false);
            Image bg = bgObj.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.6f);
            bg.raycastTarget = false;
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(1f, 0f);
            bgRect.offsetMin = new Vector2(12f, bottom);
            bgRect.offsetMax = new Vector2(-12f, top);

            GameObject fillObj = new GameObject(name + "Fill");
            fillObj.transform.SetParent(bgObj.transform, false);
            Image fill = fillObj.AddComponent<Image>();
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            return fill;
        }

        private Text CreateCompassLabel(Transform parent, string content)
        {
            Text label = CreateText(parent, "Compass" + content, content, 22,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(36f, 36f);
            return label;
        }

        private static void AnchorTextFull(Text text, float left, float top, float right, float bottom)
        {
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go;
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateText(Transform parent, string name, string content,
            int fontSize, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = UiFont();
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateSmallButton(Transform parent, string name, string label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.55f, 0.15f, 0.12f, 1f);
            Button button = go.AddComponent<Button>();
            Text labelText = CreateText(go.transform, "Label", label, 18,
                Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
