using UnityEngine;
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
            ScrollRect scroll = scrollObj.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 18f;

            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollObj.transform, false);
            RectTransform viewportRect = viewport.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            // 2026-11-29 fix3: RectMask2D, not stencil-based Mask —
            // the garage's own scroll content drew nothing on Jesse's
            // phone under a Mask (fix2), and this board is embedded in
            // the garage's Missions tab, so it gets the same swap.
            // RectMask2D clips by rect in canvas space, no stencil
            // buffer needed. The viewport Image stays (alpha 0) as the
            // ScrollRect's drag / raycast target.
            viewport.AddComponent<RectMask2D>();
            scroll.viewport = viewportRect;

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
            scroll.content = rowsRect;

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

            // Active missions first, with Abandon.
            if (manager.ActiveMissions.Count > 0)
            {
                CreateSectionLabel("ACTIVE (" + manager.ActiveMissions.Count + "/3)");
                for (int i = 0; i < manager.ActiveMissions.Count; i++)
                {
                    MissionInstance mission = manager.ActiveMissions[i];
                    CreateRow(mission.title, mission.description,
                        "+" + mission.reward + " cr  •  " + mission.ProgressText(),
                        mission.isStory, "ABANDON", delegate { OnAbandonClicked(mission.id); });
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
                        template.isStory || template.isSpecial, buttonLabel,
                        delegate { OnAcceptClicked(captured); },
                        alreadyActive || logFull);
                }
            }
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

        private void CreateSectionLabel(string text)
        {
            Text label = CreateText(rowsContainer.transform, "Section", text, 20,
                MutedColor, TextAnchor.MiddleLeft);
            RectTransform rect = label.rectTransform;
            rect.sizeDelta = new Vector2(0f, 30f);
            LayoutElement element = label.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 30f;
        }

        private void CreateRow(string title, string description, string meta,
            bool isStory, string buttonLabel, UnityEngine.Events.UnityAction onClick,
            bool buttonDisabled = false)
        {
            GameObject row = new GameObject("MissionRow");
            row.transform.SetParent(rowsContainer.transform, false);
            Image rowImage = row.AddComponent<Image>();
            rowImage.color = isStory ? StoryRowColor : RowColor;
            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = 108f;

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
            descRect.offsetMin = new Vector2(12f, 8f);
            descRect.offsetMax = new Vector2(-140f, -38f);

            Text metaText = CreateText(row.transform, "Meta", meta, 18,
                AccentColor, TextAnchor.LowerLeft);
            RectTransform metaRect = metaText.rectTransform;
            metaRect.anchorMin = new Vector2(0f, 0f);
            metaRect.anchorMax = new Vector2(0.7f, 0f);
            metaRect.offsetMin = new Vector2(12f, 6f);
            metaRect.offsetMax = new Vector2(0f, 30f);

            Button button = CreateButton(row.transform, "RowButton", buttonLabel, 20);
            RectTransform buttonRect = button.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(1f, 0.5f);
            buttonRect.anchorMax = new Vector2(1f, 0.5f);
            buttonRect.offsetMin = new Vector2(-128f, -26f);
            buttonRect.offsetMax = new Vector2(-12f, 26f);
            button.interactable = !buttonDisabled;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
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
    }
}
