using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Mission board tab (W4, DESIGN.md §5). Builds its panel IN CODE and is
    /// embedded as a tab inside GarageUI (W3) — GarageUI does NOT own a
    /// separate canvas for it.
    ///
    /// Integration contract for GarageUI (W3):
    ///   MissionBoardUI.Instance.BuildInto(tabContentTransform, town);
    ///       — call once per garage open (it destroys any previous board
    ///         content and rebuilds). tabContentTransform is the tab's
    ///         content RectTransform inside GarageUI's canvas.
    ///   MissionBoardUI.Instance.Refresh(town);
    ///       — rebuilds the rows from MissionManager.BoardMissions(town)
    ///         WITHOUT re-rolling the board (safe to call after Accept /
    ///         Abandon or whenever the tab is shown).
    ///   MissionBoardUI.Instance.CurrentTown — the town the board is showing.
    /// Accept buttons call MissionManager.AcceptMission; Abandon buttons
    /// call MissionManager.AbandonMission. Both refresh this board.
    /// </summary>
    public class MissionBoardUI : MonoBehaviour
    {
        private static MissionBoardUI instance;
        public static MissionBoardUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("MissionBoardUI");
                    instance = go.AddComponent<MissionBoardUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public TownId CurrentTown { get; private set; }

        private Transform boardParent;
        private GameObject boardRoot;
        private GameObject rowsContainer;

        private static readonly Color PanelColor = new Color(0.09f, 0.10f, 0.12f, 0.95f);
        private static readonly Color RowColor = new Color(0.16f, 0.18f, 0.22f, 1f);
        private static readonly Color StoryRowColor = new Color(0.30f, 0.20f, 0.08f, 1f);
        private static readonly Color AccentColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color TextColor = new Color(0.92f, 0.92f, 0.88f, 1f);
        private static readonly Color MutedColor = new Color(0.65f, 0.65f, 0.62f, 1f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        /// <summary>
        /// GarageUI calls this to embed the board in its Missions tab.
        /// Idempotent: rebuilds from scratch each call.
        /// </summary>
        public void BuildInto(Transform parent, TownId town)
        {
            boardParent = parent;
            CurrentTown = town;
            if (boardRoot != null)
            {
                Destroy(boardRoot);
                boardRoot = null;
                rowsContainer = null;
            }
            if (parent == null)
            {
                return;
            }

            boardRoot = new GameObject("MissionBoard");
            boardRoot.transform.SetParent(parent, false);
            RectTransform rootRect = boardRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            Image rootImage = boardRoot.AddComponent<Image>();
            rootImage.color = PanelColor;
            rootImage.raycastTarget = false;

            Text header = CreateText(boardRoot.transform, "BoardHeader",
                "MISSION BOARD — " + MissionText.TownName(town).ToUpper(), 26,
                AccentColor, TextAnchor.MiddleLeft);
            RectTransform headerRect = header.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.offsetMin = new Vector2(16f, -56f);
            headerRect.offsetMax = new Vector2(-16f, -8f);

            // Scrollable rows: board (3) + active missions.
            GameObject scrollObj = new GameObject("BoardScroll");
            scrollObj.transform.SetParent(boardRoot.transform, false);
            RectTransform scrollRect = scrollObj.AddComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(0f, 0f);
            scrollRect.anchorMax = new Vector2(1f, 1f);
            scrollRect.offsetMin = new Vector2(8f, 8f);
            scrollRect.offsetMax = new Vector2(-8f, -64f);
            // Build #520 (Jesse: mission board scrolling
            // trouble): NO nested ScrollRect. The board sits
            // inside GarageUI's content scroll; two same-axis
            // ScrollRects fought over the drag (and with 9
            // board rows since build #518 the board must
            // scroll). The board now sizes its host to its
            // full row height (see RebuildRows) and the
            // garage's one outer scroll does all scrolling.

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollObj.transform, false);
            RectTransform viewportRect = viewport.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0f);
            viewportImage.raycastTarget = false;

            rowsContainer = new GameObject("Rows");
            rowsContainer.transform.SetParent(viewport.transform, false);
            RectTransform rowsRect = rowsContainer.AddComponent<RectTransform>();
            rowsRect.anchorMin = new Vector2(0f, 1f);
            rowsRect.anchorMax = new Vector2(1f, 1f);
            rowsRect.offsetMin = new Vector2(0f, 0f);
            rowsRect.offsetMax = new Vector2(0f, 0f);
            rowsRect.pivot = new Vector2(0.5f, 1f);
            VerticalLayoutGroup layout = rowsContainer.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = rowsContainer.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RebuildRows();
        }

        /// <summary>
        /// Rebuilds the rows from the cached board. Does NOT re-roll the
        /// board — call MissionManager.GenerateBoard(town) for a new board.
        /// </summary>
        public void Refresh(TownId town)
        {
            CurrentTown = town;
            if (boardRoot == null || boardParent == null)
            {
                return;
            }
            RebuildRows();
        }

        private void RebuildRows()
        {
            if (rowsContainer == null)
            {
                return;
            }
            for (int i = rowsContainer.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(rowsContainer.transform.GetChild(i).gameObject);
            }

            MissionManager manager = MissionManager.Instance;
            if (manager == null)
            {
                return;
            }

            // Active missions first, with Abandon. Rows are tappable
            // (2026-12-02, build 30): tap to travel to the mission's
            // destination hangar — build 32: to the mission's
            // TARGET (scan point / hunt area / delivery town).
            if (manager.ActiveMissions.Count > 0)
            {
                CreateSectionLabel("ACTIVE (" + manager.ActiveMissions.Count + "/3)");
                for (int i = 0; i < manager.ActiveMissions.Count; i++)
                {
                    MissionInstance mission = manager.ActiveMissions[i];
                    MissionInstance captured = mission;
                    CreateRow(mission.title, mission.description,
                        "+" + mission.reward + " cr  •  " + mission.ProgressText(),
                        MissionLocationLabel(mission.type, mission.from,
                            mission.to, mission.TargetPosition()),
                        mission.isStory, "ABANDON", delegate { OnAbandonClicked(captured.id); },
                        false, delegate { OnActiveMissionRowTapped(captured); },
                        delegate { OnMissionMapClicked(MissionLocationWorld(
                            captured.type, captured.from, captured.to,
                            captured.TargetPosition())); });
                }
            }

            // Deep ocean boards (2026-12-02): progress toward the
            // "Merc for a Day" gate (3 completed ocean contracts).
            if (DeepOceanMissions.IsOceanTown(CurrentTown))
            {
                int done = manager.OceanMissionsCompleted;
                string mercLine = done >= DeepOceanMissions.MercRequiredCompletions
                    ? "'MERC FOR A DAY' IS ON THE BOARD — MERC RATES, MERC WORK."
                    : "'MERC FOR A DAY' UNLOCKS AFTER "
                        + (DeepOceanMissions.MercRequiredCompletions - done)
                        + " MORE OCEAN CONTRACT(S).";
                CreateSectionLabel("OCEAN CONTRACTS COMPLETED: " + done + "/"
                    + DeepOceanMissions.MercRequiredCompletions + "  •  " + mercLine);
            }

            // Board offers for this town.
            CreateSectionLabel("AVAILABLE IN " + MissionText.TownName(CurrentTown).ToUpper());
            System.Collections.Generic.List<MissionTemplate> board =
                manager.BoardMissions(CurrentTown);
            if (board == null || board.Count == 0)
            {
                CreateSectionLabel("No missions posted right now.");
            }
            else
            {
                for (int i = 0; i < board.Count; i++)
                {
                    MissionTemplate template = board[i];
                    bool alreadyActive = IsActive(template.id);
                    bool logFull = manager.ActiveMissions.Count >= MissionManager.MaxActiveMissions;
                    string buttonLabel = alreadyActive ? "ACTIVE"
                        : (logFull ? "LOG FULL" : "ACCEPT");
                    // Deep ocean boards show fee + salary + difficulty
                    // (design doc §2.2); land boards keep the old line.
                    string meta = (template.deposit > 0 || template.difficulty > 0)
                        ? DeepOceanMissions.BoardMeta(template)
                        : MissionText.TypeName(template.type) + "  •  +" + template.reward + " cr";
                    MissionTemplate captured = template;
                    CreateRow((template.isStory || template.isSpecial ? "★ " : "") + template.title,
                        template.description,
                        meta,
                        MissionLocationLabel(template.type, template.from,
                            template.to, TemplateTargetPosition(template)),
                        template.isStory || template.isSpecial, buttonLabel,
                        delegate { OnAcceptClicked(captured); },
                        alreadyActive || logFull, null,
                        delegate { OnMissionMapClicked(MissionLocationWorld(
                            captured.type, captured.from, captured.to,
                            TemplateTargetPosition(captured))); });
                }
            }
            SizeHostToRows();
        }

        // Build #520: host height = header + every row, so
        // the garage outer scroll can reach the last row.
        private void SizeHostToRows()
        {
            if (boardParent == null || rowsContainer == null)
            {
                return;
            }
            float height = 64f + 16f;
            int count = rowsContainer.transform.childCount;
            for (int i = 0; i < count; i++)
            {
                LayoutElement element = rowsContainer.transform
                    .GetChild(i).GetComponent<LayoutElement>();
                height += element != null
                    ? element.preferredHeight : 108f;
                if (i > 0) height += 10f;
            }
            LayoutElement host = boardParent
                .GetComponent<LayoutElement>();
            if (host == null)
            {
                host = boardParent.gameObject
                    .AddComponent<LayoutElement>();
            }
            host.minHeight = height;
            host.preferredHeight = height;
        }

        private bool IsActive(string missionId)
        {
            MissionManager manager = MissionManager.Instance;
            if (manager == null)
            {
                return false;
            }
            for (int i = 0; i < manager.ActiveMissions.Count; i++)
            {
                if (manager.ActiveMissions[i].id == missionId)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnAcceptClicked(MissionTemplate template)
        {
            if (MissionManager.Instance == null)
            {
                return;
            }
            if (MissionManager.Instance.AcceptMission(template))
            {
                Refresh(CurrentTown);
            }
        }

        private void OnAbandonClicked(string missionId)
        {
            if (MissionManager.Instance == null)
            {
                return;
            }
            MissionManager.Instance.AbandonMission(missionId);
            Refresh(CurrentTown);
        }

        /// <summary>
        /// 2026-12-02 (build 30, Jesse): tap an accepted mission to
        /// travel to its destination hangar. Already AT the
        /// destination hangar: no pointless trip — settle anything
        /// deliverable right now (cargo bought after docking) and
        /// show the mission's status. Otherwise: close the hangar
        /// and engage the autopilot to the mission's destination
        /// town through the same EngageStation path DEST uses
        /// (mode-aware, so land → Oil Rig flies the water
        /// crossing). A cross-world destination is refused with a
        /// toast by EngageTown — use the jump gate or Kahdor.
        /// 2026-12-02 (build 32, Jesse): the tap travels to THAT
        /// mission's TARGET, not just its town — a Scan goes to
        /// the scan point, a Bounty to the hunt area; only a
        /// Delivery goes to the town (the build-30 behaviour
        /// above, unchanged). Tapping also tracks the mission.
        /// Already AT the target (standing inside the scan circle
        /// / near the hunt area): no trip — close the hangar and
        /// show the status instead, so the scan can run.
        /// </summary>
        private void OnActiveMissionRowTapped(MissionInstance mission)
        {
            if (mission == null || MissionManager.Instance == null)
            {
                return;
            }
            // The tap tracks the mission as well as travelling
            // to it — the diamond, the objective line, the HUD
            // markers and AUTO all follow the tapped mission.
            MissionManager.Instance.SetTrackedMission(mission);
            // Fetched once: the Delivery branch and the Scan /
            // Bounty tail below both engage through it (a second
            // declaration in the same method is CS0136).
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            TownId here = CurrentTown;
            if (GarageUI.Instance != null)
            {
                here = GarageUI.Instance.CurrentGarageTown;
            }
            if (mission.type == MissionType.Delivery)
            {
                if (mission.to == here)
                {
                    MissionManager.Instance.TrySettleDeliveries(here);
                    if (!MissionManager.Instance.IsMissionActive(mission.id))
                    {
                        // Completed by the settle — CompleteMission
                        // already toasted the reward.
                        Refresh(CurrentTown);
                        return;
                    }
                    if (HUD.Instance != null)
                    {
                        HUD.Instance.ShowMessage(mission.ProgressText()
                            + " — already at " + MissionText.TownName(here), 3f);
                    }
                    return;
                }
                if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                {
                    GarageUI.Instance.CloseGarage();
                }
                if (lockSystem == null)
                {
                    if (HUD.Instance != null)
                    {
                        HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                    }
                    return;
                }
                lockSystem.EngageTown(mission.to);
                return;
            }

            // Scan / Bounty: the target is a point, not a town.
            // (Build 30's town check would have called every one
            // of these "already at destination" — a Scan's to IS
            // its board town — so the type check above comes
            // first.) A cross-world target is refused BEFORE the
            // garage closes, so the player is not left standing
            // outside with nowhere to go.
            Vector3 target = mission.TargetPosition();
            if (WorldData.WorldForX(target.x) != GameManager.CurrentWorld)
            {
                if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage(mission.title
                        + " is in the other homeworld — use the jump gate or Kahdor.", 3f);
                }
                return;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && gameManager.PlayerVehicle != null)
            {
                Vector3 playerPos = gameManager.PlayerVehicle.transform.position;
                bool alreadyThere;
                if (mission.type == MissionType.Scan)
                {
                    // The scan circle is 2D (see OnScanProgress).
                    float dx = playerPos.x - target.x;
                    float dz = playerPos.z - target.z;
                    alreadyThere = dx * dx + dz * dz
                        <= MissionManager.ScanRadius * MissionManager.ScanRadius;
                }
                else
                {
                    // Bounty hunt area — no radius of its own, so
                    // "there" is a 100 m arrival, the same band
                    // the HUD markers use as close.
                    alreadyThere = Vector3.Distance(playerPos, target) <= 100f;
                }
                if (alreadyThere)
                {
                    if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                    {
                        GarageUI.Instance.CloseGarage();
                    }
                    if (HUD.Instance != null)
                    {
                        HUD.Instance.ShowMessage(mission.ProgressText()
                            + " — already at the target", 3f);
                    }
                    return;
                }
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                GarageUI.Instance.CloseGarage();
            }
            if (lockSystem == null)
            {
                if (HUD.Instance != null)
                {
                    HUD.Instance.ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                }
                return;
            }
            lockSystem.EngageMission(mission);
        }

        private void CreateSectionLabel(string text)
        {
            Text label = CreateText(rowsContainer.transform, "Section", text, 20,
                MutedColor, TextAnchor.MiddleLeft);
            RectTransform rect = label.rectTransform;
            rect.sizeDelta = new Vector2(0f, 30f);
            LayoutElement element = label.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 30f;
        }

        // Build #526 (Jesse): every mission row (active and
        // available, every hangar's mission tab) shows its
        // location and a MAP button. MAP opens Explore
        // Galaxy at that location with the normal travel
        // channels (normal space / jump gates / Khador).
        private static bool IsTownDestination(MissionType type)
        {
            return type == MissionType.Delivery
                || type == MissionType.CommodityRequest
                || type == MissionType.PassengerTransport
                || type == MissionType.BlockadeRun
                || type == MissionType.Escort;
        }

        private static Vector3 TemplateTargetPosition(
            MissionTemplate template)
        {
            return IsTownDestination(template.type)
                ? WorldData.TownPos(template.to)
                : template.targetPos;
        }

        private static WorldId MissionLocationWorld(
            MissionType type, TownId from, TownId to,
            Vector3 targetPos)
        {
            if (IsTownDestination(type))
            {
                return WorldData.WorldOf(to);
            }
            if (targetPos != Vector3.zero)
            {
                return WorldData.WorldForX(targetPos.x);
            }
            return WorldData.WorldOf(to);
        }

        private static string MissionLocationLabel(
            MissionType type, TownId from, TownId to,
            Vector3 targetPos)
        {
            WorldId world = MissionLocationWorld(
                type, from, to, targetPos);
            string worldName = GalaxyTravel.DisplayName(world);
            if (IsTownDestination(type))
            {
                return "Location: " + MissionText.TownName(to)
                    + ", " + worldName;
            }
            return "Location: " + worldName + " (target area)";
        }

        private void OnMissionMapClicked(WorldId world)
        {
            if (!MobileControls.IsCreated
                || !MobileControls.Instance
                    .OpenGalaxyMapAtMission(world))
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage(
                        "GALAXY MAP unavailable", 1.5f);
                }
            }
        }

        private void CreateRow(string title, string description, string meta,
            string location,
            bool isStory, string buttonLabel, UnityEngine.Events.UnityAction onClick,
            bool buttonDisabled = false, System.Action onRowTap = null,
            System.Action onMapTap = null)
        {
            GameObject row = new GameObject("MissionRow");
            row.transform.SetParent(rowsContainer.transform, false);
            Image rowImage = row.AddComponent<Image>();
            rowImage.color = isStory ? StoryRowColor : RowColor;
            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = 132f; // build #526: location line + MAP

            Text titleText = CreateText(row.transform, "Title", title, 22,
                isStory ? AccentColor : TextColor, TextAnchor.UpperLeft);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(12f, -34f);
            titleRect.offsetMax = new Vector2(-140f, -6f);

            Text descText = CreateText(row.transform, "Desc", description, 18,
                MutedColor, TextAnchor.UpperLeft);
            RectTransform descRect = descText.rectTransform;
            descRect.anchorMin = new Vector2(0f, 0f);
            descRect.anchorMax = new Vector2(1f, 1f);
            descRect.offsetMin = new Vector2(12f, 56f);
            descRect.offsetMax = new Vector2(-140f, -38f);

            Text metaText = CreateText(row.transform, "Meta", meta, 18,
                AccentColor, TextAnchor.LowerLeft);
            RectTransform metaRect = metaText.rectTransform;
            metaRect.anchorMin = new Vector2(0f, 0f);
            metaRect.anchorMax = new Vector2(0.7f, 0f);
            metaRect.offsetMin = new Vector2(12f, 6f);
            metaRect.offsetMax = new Vector2(0f, 30f);

            // Build #526: location line above the meta line.
            Text locationText = CreateText(row.transform, "Location",
                location, 17, new Color(0.55f, 0.80f, 1f, 1f),
                TextAnchor.LowerLeft);
            RectTransform locationRect = locationText.rectTransform;
            locationRect.anchorMin = new Vector2(0f, 0f);
            locationRect.anchorMax = new Vector2(0.7f, 0f);
            locationRect.offsetMin = new Vector2(12f, 30f);
            locationRect.offsetMax = new Vector2(0f, 54f);

            Button button = CreateButton(row.transform, "RowButton", buttonLabel, 20);
            RectTransform buttonRect = button.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(1f, 1f);
            buttonRect.anchorMax = new Vector2(1f, 1f);
            buttonRect.offsetMin = new Vector2(-128f, -62f);
            buttonRect.offsetMax = new Vector2(-12f, -10f);
            button.interactable = !buttonDisabled;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            // Build #526: MAP under ACCEPT / ABANDON — never
            // covers it (rows are 132 tall: button 70..122,
            // MAP 10..62 from the bottom).
            if (onMapTap != null)
            {
                Button mapButton = CreateButton(
                    row.transform, "MapButton", "MAP", 20);
                RectTransform mapRect =
                    mapButton.GetComponent<RectTransform>();
                mapRect.anchorMin = new Vector2(1f, 0f);
                mapRect.anchorMax = new Vector2(1f, 0f);
                mapRect.offsetMin = new Vector2(-128f, 10f);
                mapRect.offsetMax = new Vector2(-12f, 62f);
                Image mapImage = mapButton.GetComponent<Image>();
                mapImage.color = new Color(0.10f, 0.35f, 0.55f, 1f);
                ColorBlock mapColors = mapButton.colors;
                mapColors.normalColor = mapImage.color;
                mapColors.highlightedColor =
                    new Color(0.16f, 0.50f, 0.75f, 1f);
                mapColors.pressedColor =
                    new Color(0.06f, 0.22f, 0.38f, 1f);
                mapButton.colors = mapColors;
                System.Action capturedMap = onMapTap;
                mapButton.onClick.AddListener(
                    delegate { capturedMap(); });
            }

            if (onRowTap != null)
            {
                // 2026-12-02 (build 30): the row itself is tappable
                // (tap-to-travel for accepted missions) — but the
                // tap zone is a separate child covering ONLY the
                // text area (right edge 140 px from the row's right
                // edge, the same inset the texts use), so it never
                // covers the ABANDON / ACCEPT button (x -128..-12).
                // A tap on the button hits the button; a tap on
                // the text hits this zone. The DestRowTapHandler
                // pattern (pointer-down + pointer-up within 24 px)
                // is used instead of a Button click, because inside
                // a ScrollRect a thumb tap that drifts a few pixels
                // scrolls the list and a Button click never fires
                // (the DEST picker hit the same bug, 2026-12-01).
                GameObject tapZone = new GameObject("RowTap");
                tapZone.transform.SetParent(row.transform, false);
                RectTransform tapRect = tapZone.AddComponent<RectTransform>();
                tapRect.anchorMin = Vector2.zero;
                tapRect.anchorMax = Vector2.one;
                tapRect.offsetMin = Vector2.zero;
                tapRect.offsetMax = new Vector2(-140f, 0f);
                Image tapImage = tapZone.AddComponent<Image>();
                tapImage.color = new Color(0f, 0f, 0f, 0f);
                tapImage.raycastTarget = true;
                MissionRowTapHandler tapHandler = tapZone.AddComponent<MissionRowTapHandler>();
                tapHandler.onTap = onRowTap;
            }
        }

        // ---------- code-built UI helpers (legacy UnityEngine.UI only) ----------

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

        private static Button CreateButton(Transform parent, string name, string label, int fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.85f, 0.55f, 0.10f, 1f);
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.85f, 0.55f, 0.10f, 1f);
            colors.highlightedColor = new Color(1f, 0.68f, 0.20f, 1f);
            colors.pressedColor = new Color(0.65f, 0.42f, 0.08f, 1f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 1f);
            button.colors = colors;

            Text labelText = CreateText(go.transform, "Label", label, fontSize,
                Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>
        /// 2026-12-02 (build 30): tap (not scroll) detection for
        /// mission rows inside the board's ScrollRect — the same
        /// pointer-down / pointer-up within 24 px pattern the DEST
        /// picker uses (MobileControls.DestRowTapHandler), copied
        /// here so the mission board does not depend on that
        /// private nested class. A thumb tap drifts a few pixels;
        /// a scroll moves far more.
        /// </summary>
        private class MissionRowTapHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action onTap;
            private Vector2 downPosition;
            private bool down;

            private const float TapMaxMovementPx = 24f;

            public void OnPointerDown(PointerEventData eventData)
            {
                downPosition = eventData.position;
                down = true;
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (!down)
                {
                    return;
                }
                down = false;
                if (onTap != null
                    && Vector2.Distance(downPosition, eventData.position) <= TapMaxMovementPx)
                {
                    onTap();
                }
            }
        }
    }
}
