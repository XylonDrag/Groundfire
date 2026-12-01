using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Save-slot select screen (2026-11-29, Jesse): 15 save slots.
    /// Slot 1 is the original groundfire_save.json; slots 2–15 are
    /// groundfire_save_slot02.json … slot15.json (see SaveSystem).
    ///
    /// 2026-11-30 (Jesse): a dedicated AUTOSAVE row sits above the
    /// slots in Load mode only. It shows the dock autosave
    /// (groundfire_save_autosave.json) and loads it like a slot —
    /// but it is NEVER a manual-save target: New Game mode does not
    /// build the row at all, so no new game can start in (or
    /// overwrite) the autosave file, and manual saves go to slots
    /// 1–15 only. Loading the autosave restores the slot it was
    /// written from as the active slot (see
    /// GameManager.LoadGameFromAutosave).
    ///
    /// Two modes: Load (main menu CONTINUE / pause LOAD) and New Game
    /// (main menu NEW GAME). Occupied rows show the vehicle, credits,
    /// town, story progress and last-saved time; empty rows say so.
    /// Load mode: tap an occupied row to load it (it becomes the
    /// active slot). New Game mode: tap an empty row to start fresh
    /// there; tap an occupied row and an overwrite confirmation
    /// appears first — nothing is overwritten without that confirm.
    /// The loaded/started slot becomes the active slot, so every later
    /// save (story step, pause SAVE) writes to it. Garage entry
    /// writes the autosave file instead (see SaveSystem).
    ///
    /// UI: legacy UnityEngine.UI only, built in code (same pattern as
    /// CreditsUI). Arial via GetBuiltinResource, like the rest of the
    /// UI — it resolves on device; in the Editor it throws, which is
    /// the known quirk, not a game bug. ScrollRect + RectMask2D (fix3
    /// lesson: stencil Mask hides scroll content on the phone).
    /// No scene edit needed: the singleton creates itself lazily from
    /// the main menu / pause menu (same as CreditsUI).
    /// </summary>
    public class SaveSlotUI : MonoBehaviour
    {
        public enum Mode { Load, NewGame }

        private static SaveSlotUI instance;
        public static SaveSlotUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("SaveSlotUI");
                    instance = go.AddComponent<SaveSlotUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public bool IsShowing { get; private set; }

        private GameObject canvasObj;
        private GameObject contentObj;
        private GameObject confirmObj;
        private Text confirmText;
        private Text headerText;
        private Text statusText;
        private Font defaultFont;
        private Mode currentMode;
        private bool returnToPause;
        private int pendingSlot = -1;

        private static readonly Color panelColor = new Color(0.10f, 0.10f, 0.12f, 0.97f);
        private static readonly Color dimColor = new Color(0.0f, 0.0f, 0.0f, 0.70f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color goldColor = new Color(1.0f, 0.72f, 0.15f, 1.0f);
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);
        private static readonly Color rowColor = new Color(0.16f, 0.17f, 0.20f, 1.0f);
        private static readonly Color emptyRowColor = new Color(0.12f, 0.12f, 0.14f, 1.0f);
        private static readonly Color autosaveRowColor = new Color(0.13f, 0.20f, 0.28f, 1.0f);
        private static readonly Color overwriteColor = new Color(0.75f, 0.20f, 0.12f, 1.0f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildUI();
            SetVisible(false);
        }

        public void ShowForLoad(bool fromPause)
        {
            Show(Mode.Load, fromPause);
        }

        public void ShowForNewGame()
        {
            Show(Mode.NewGame, false);
        }

        private void Show(Mode mode, bool fromPause)
        {
            currentMode = mode;
            returnToPause = fromPause;
            pendingSlot = -1;
            if (confirmObj != null)
            {
                confirmObj.SetActive(false);
            }
            if (headerText != null)
            {
                headerText.text = mode == Mode.Load ? "LOAD GAME" : "NEW GAME — CHOOSE SLOT";
            }
            if (statusText != null)
            {
                statusText.text = mode == Mode.Load
                    ? "Tap a save to load it."
                    : "Tap an empty slot to start fresh, or an occupied slot to overwrite it.";
            }
            RebuildRows();
            IsShowing = true;
            SetVisible(true);
        }

        /// <summary>
        /// Closes the screen. When opened from the pause menu, the
        /// pause menu comes back (the world stayed paused underneath);
        /// from the main menu the menu is simply underneath.
        /// </summary>
        public void Hide()
        {
            bool backToPause = returnToPause;
            returnToPause = false;
            IsShowing = false;
            SetVisible(false);
            if (backToPause && PauseMenu.IsCreated)
            {
                PauseMenu.Instance.Show();
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        private void RebuildRows()
        {
            for (int i = contentObj.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(contentObj.transform.GetChild(i).gameObject);
            }
            // Load mode only: the autosave row sits above the slots.
            // New Game mode never builds it — no new game can start
            // in (or overwrite) the autosave file.
            if (currentMode == Mode.Load)
            {
                BuildAutosaveRow(SaveSystem.PeekAutosave());
            }
            for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
            {
                SaveData data = SaveSystem.PeekSlot(slot);
                BuildRow(slot, data);
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the distinct AUTOSAVE row — same shape
        /// as a slot row, blue-tinted so it cannot be mistaken for a
        /// slot, loadable in Load mode, never a save target.
        /// </summary>
        private void BuildAutosaveRow(SaveData data)
        {
            bool occupied = data != null;
            GameObject rowGO = new GameObject("AutosaveRow", typeof(RectTransform));
            rowGO.transform.SetParent(contentObj.transform, false);
            Image rowImage = rowGO.AddComponent<Image>();
            rowImage.color = autosaveRowColor;
            Button button = rowGO.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = autosaveRowColor;
            colors.highlightedColor = new Color(0.22f, 0.30f, 0.42f, 1.0f);
            colors.pressedColor = new Color(0.10f, 0.11f, 0.13f, 1.0f);
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 64f;
            rowSize.flexibleWidth = 1f;

            Text titleText = CreateText(rowGO.transform, "AUTOSAVE", 22, goldColor, TextAnchor.MiddleLeft);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.5f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(14f, 0f);
            titleRect.offsetMax = new Vector2(-14f, -2f);

            string detail = occupied
                ? SlotDetailLine(data) + "  •  Dock autosave"
                : "Empty — dock at a garage or station to create one";
            Text detailText = CreateText(rowGO.transform, detail, 17, textColor, TextAnchor.MiddleLeft);
            RectTransform detailRect = detailText.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0.5f);
            detailRect.offsetMin = new Vector2(14f, 2f);
            detailRect.offsetMax = new Vector2(-14f, 0f);

            button.onClick.AddListener(() => OnAutosaveClicked(occupied));
        }

        private void OnAutosaveClicked(bool occupied)
        {
            if (!occupied)
            {
                statusText.text = "No autosave yet — dock at a garage or station.";
                return;
            }
            LoadAutosave();
        }

        private void BuildRow(int slot, SaveData data)
        {
            bool occupied = data != null;
            int capturedSlot = slot;
            GameObject rowGO = new GameObject("SlotRow" + slot, typeof(RectTransform));
            rowGO.transform.SetParent(contentObj.transform, false);
            Image rowImage = rowGO.AddComponent<Image>();
            rowImage.color = occupied ? rowColor : emptyRowColor;
            Button button = rowGO.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = occupied ? rowColor : emptyRowColor;
            colors.highlightedColor = new Color(0.26f, 0.28f, 0.33f, 1.0f);
            colors.pressedColor = new Color(0.10f, 0.11f, 0.13f, 1.0f);
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 64f;
            rowSize.flexibleWidth = 1f;

            string title = "SLOT " + slot;
            if (slot == SaveSystem.ActiveSlot)
            {
                title += "  —  ACTIVE";
            }
            Text titleText = CreateText(rowGO.transform, title, 22, goldColor, TextAnchor.MiddleLeft);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.5f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(14f, 0f);
            titleRect.offsetMax = new Vector2(-14f, -2f);

            string detail = occupied ? SlotDetailLine(data) : "Empty";
            Text detailText = CreateText(rowGO.transform, detail, 17, textColor, TextAnchor.MiddleLeft);
            RectTransform detailRect = detailText.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0.5f);
            detailRect.offsetMin = new Vector2(14f, 2f);
            detailRect.offsetMax = new Vector2(-14f, 0f);

            button.onClick.AddListener(() => OnSlotClicked(capturedSlot, occupied));
        }

        private void OnSlotClicked(int slot, bool occupied)
        {
            if (currentMode == Mode.Load)
            {
                if (!occupied)
                {
                    statusText.text = "Slot " + slot + " is empty.";
                    return;
                }
                LoadSlot(slot);
                return;
            }
            // New Game mode.
            if (!occupied)
            {
                StartNewGameInSlot(slot);
                return;
            }
            // Occupied: ask for overwrite confirmation first.
            pendingSlot = slot;
            SaveData data = SaveSystem.PeekSlot(slot);
            confirmText.text = "Slot " + slot + " already has a save:\n"
                + SlotDetailLine(data)
                + "\n\nOverwrite it with a new game?";
            confirmObj.SetActive(true);
        }

        /// <summary>
        /// Loads a slot behind the loading screen: the screen shows,
        /// paints for one frame, then the load runs and the screen
        /// hides before the world appears (see LoadingScreen.Run).
        /// On failure the screen still hides and the error stays on
        /// this screen's status line.
        /// </summary>
        private void LoadSlot(int slot)
        {
            StartCoroutine(LoadSlotWithLoading(slot));
        }

        private IEnumerator LoadSlotWithLoading(int slot)
        {
            bool loaded = false;
            yield return LoadingScreen.Run(() =>
            {
                GameManager gameManager = GameManager.Instance;
                loaded = gameManager != null && gameManager.LoadGameFromSlot(slot);
            }, "Loading save…");
            if (!loaded)
            {
                statusText.text = "Slot " + slot + " could not be loaded — the save may be corrupt.";
                yield break;
            }
            bool wasPause = returnToPause;
            returnToPause = false;
            IsShowing = false;
            SetVisible(false);
            if (wasPause)
            {
                // The pause menu was hidden (but the world kept paused)
                // when the slot screen opened — resume the game now.
                Time.timeScale = 1f;
                // 2026-11-30 (BTTF fix): the pause menu paused the
                // music on Show, and this branch resumed time but
                // never resumed the music — musicPaused stayed true
                // and UpdateMusic early-returned forever, so no
                // vehicle switch (e.g. to the DeLorean) could ever
                // change the track. Resume it here, mirroring
                // PauseMenu.Hide.
                AudioManager.ResumeMusic();
                if (MobileControls.IsCreated)
                {
                    MobileControls.Instance.SetVisible(InputProvider.UsingTouch);
                }
            }
            else if (MainMenuUI.IsCreated)
            {
                MainMenuUI.Instance.Hide();
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Loaded save — Slot " + slot + ".", 3f);
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): loads the dock autosave behind the
        /// loading screen (same pattern as LoadSlotWithLoading). The
        /// active slot is restored to the slot the autosave was
        /// written from, so later manual saves go back there.
        /// </summary>
        private void LoadAutosave()
        {
            StartCoroutine(LoadAutosaveWithLoading());
        }

        private IEnumerator LoadAutosaveWithLoading()
        {
            bool loaded = false;
            yield return LoadingScreen.Run(() =>
            {
                GameManager gameManager = GameManager.Instance;
                loaded = gameManager != null && gameManager.LoadGameFromAutosave();
            }, "Loading autosave…");
            if (!loaded)
            {
                statusText.text = "The autosave could not be loaded — it may be corrupt.";
                yield break;
            }
            bool wasPause = returnToPause;
            returnToPause = false;
            IsShowing = false;
            SetVisible(false);
            if (wasPause)
            {
                // The pause menu was hidden (but the world kept paused)
                // when the slot screen opened — resume the game now.
                Time.timeScale = 1f;
                // 2026-11-30 (BTTF fix): same as LoadSlotWithLoading —
                // resume the music the pause menu paused, or it stays
                // paused and no vehicle switch can change the track.
                AudioManager.ResumeMusic();
                if (MobileControls.IsCreated)
                {
                    MobileControls.Instance.SetVisible(InputProvider.UsingTouch);
                }
            }
            else if (MainMenuUI.IsCreated)
            {
                MainMenuUI.Instance.Hide();
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Loaded autosave.", 3f);
            }
        }

        private void StartNewGameInSlot(int slot)
        {
            StartCoroutine(StartNewGameWithLoading(slot));
        }

        /// <summary>
        /// New Game behind the loading screen (same pattern as
        /// LoadSlotWithLoading). The slot screen hides first so the
        /// loading screen is the topmost thing while the new game
        /// starts; MainMenuUI.StartNewGameInSlot plays the intro
        /// once the screen hides.
        /// </summary>
        private IEnumerator StartNewGameWithLoading(int slot)
        {
            returnToPause = false;
            IsShowing = false;
            SetVisible(false);
            yield return LoadingScreen.Run(() =>
            {
                if (MainMenuUI.IsCreated)
                {
                    MainMenuUI.Instance.StartNewGameInSlot(slot);
                }
            }, "Starting new game…");
        }

        private void OnOverwriteConfirmed()
        {
            if (confirmObj != null)
            {
                confirmObj.SetActive(false);
            }
            int slot = pendingSlot;
            pendingSlot = -1;
            if (slot >= 1)
            {
                StartNewGameInSlot(slot);
            }
        }

        private void OnOverwriteCancelled()
        {
            if (confirmObj != null)
            {
                confirmObj.SetActive(false);
            }
            pendingSlot = -1;
        }

        private void OnCloseClicked()
        {
            Hide();
        }

        /// <summary>
        /// One-line summary of a slot's save for the row detail
        /// text. Public so the hangar save picker (GarageUI) shows
        /// the same occupancy info as this screen (2026-12-01).
        /// </summary>
        public static string SlotDetailLine(SaveData data)
        {
            string vehicle = VehicleNameForSave(data);
            string story = data.storyStep >= 6 ? "Story complete" : "Story " + data.storyStep + "/6";
            string line = vehicle + "  •  " + data.credits + " cr  •  " + data.currentTown + "  •  " + story;
            string saved = FormatSavedTime(data.lastSavedUtc);
            if (!string.IsNullOrEmpty(saved))
            {
                line += "  •  Saved " + saved;
            }
            return line;
        }

        private static string VehicleNameForSave(SaveData data)
        {
            if (!string.IsNullOrEmpty(data.selectedModVehicle))
            {
                ModVehicleDef def = ModManager.FindDef(data.selectedModVehicle);
                if (def != null)
                {
                    return def.DisplayName;
                }
                return data.selectedModVehicle;
            }
            return VehicleData.Get(data.currentVehicle).DisplayName;
        }

        private static string FormatSavedTime(string lastSavedUtc)
        {
            if (string.IsNullOrEmpty(lastSavedUtc))
            {
                return null;
            }
            DateTime parsed;
            if (DateTime.TryParse(lastSavedUtc, out parsed))
            {
                return parsed.ToString("yyyy-MM-dd HH:mm") + " UTC";
            }
            return lastSavedUtc;
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            canvasObj = new GameObject("SaveSlotCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the main menu (60), below the garage (100).
            canvas.sortingOrder = 70;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Full-screen dim that blocks touches from reaching the menu.
            GameObject dimGO = CreatePanel(canvasObj.transform, dimColor, "Dim");
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            // Centred panel.
            GameObject mainGO = CreatePanel(dimGO.transform, panelColor, "MainPanel");
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0.08f, 0.05f);
            mainRect.anchorMax = new Vector2(0.92f, 0.95f);
            mainRect.offsetMin = Vector2.zero;
            mainRect.offsetMax = Vector2.zero;
            VerticalLayoutGroup mainLayout = mainGO.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 6f;
            mainLayout.padding = new RectOffset(14, 14, 12, 12);
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            // Header row: title + CLOSE.
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(mainGO.transform, false);
            HorizontalLayoutGroup headerLayout = headerGO.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 56f;
            headerSize.flexibleWidth = 1f;

            headerText = CreateText(headerGO.transform, "LOAD GAME", 30, goldColor, TextAnchor.MiddleLeft);
            LayoutElement titleSize = headerText.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20, buttonNormal, OnCloseClicked);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 140f;
            closeSize.minHeight = 56f;

            BuildContentScroll(mainGO.transform);

            statusText = CreateText(mainGO.transform, string.Empty, 18,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleCenter);
            LayoutElement statusSize = statusText.gameObject.AddComponent<LayoutElement>();
            statusSize.minHeight = 26f;
            statusSize.flexibleWidth = 1f;

            BuildConfirmPanel();
        }

        private void BuildContentScroll(Transform parent)
        {
            GameObject scrollGO = new GameObject("ContentScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(parent, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 200f;

            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            // RectMask2D, not stencil Mask — the Mask hid all scroll
            // content on the phone (fix3 root cause, GarageUI).
            viewportGO.AddComponent<RectMask2D>();

            contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentObj.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentObj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
        }

        private void BuildConfirmPanel()
        {
            confirmObj = new GameObject("ConfirmPanel", typeof(RectTransform));
            confirmObj.transform.SetParent(canvasObj.transform, false);
            RectTransform confirmRect = confirmObj.GetComponent<RectTransform>();
            confirmRect.anchorMin = Vector2.zero;
            confirmRect.anchorMax = Vector2.one;
            confirmRect.offsetMin = Vector2.zero;
            confirmRect.offsetMax = Vector2.zero;
            Image confirmDim = confirmObj.AddComponent<Image>();
            confirmDim.color = new Color(0f, 0f, 0f, 0.60f);

            GameObject panelGO = CreatePanel(confirmObj.transform, panelColor, "ConfirmBox");
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(560f, 260f);
            VerticalLayoutGroup panelLayout = panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 10f;
            panelLayout.padding = new RectOffset(16, 16, 16, 16);
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            confirmText = CreateText(panelGO.transform, string.Empty, 20, textColor, TextAnchor.MiddleCenter);
            LayoutElement textSize = confirmText.gameObject.AddComponent<LayoutElement>();
            textSize.flexibleHeight = 1f;
            textSize.flexibleWidth = 1f;

            GameObject buttonsGO = new GameObject("Buttons", typeof(RectTransform));
            buttonsGO.transform.SetParent(panelGO.transform, false);
            HorizontalLayoutGroup buttonsLayout = buttonsGO.AddComponent<HorizontalLayoutGroup>();
            buttonsLayout.spacing = 12f;
            buttonsLayout.childControlWidth = true;
            buttonsLayout.childControlHeight = true;
            buttonsLayout.childForceExpandWidth = true;
            buttonsLayout.childForceExpandHeight = false;
            LayoutElement buttonsSize = buttonsGO.AddComponent<LayoutElement>();
            buttonsSize.minHeight = 56f;
            buttonsSize.flexibleWidth = 1f;

            Button overwriteButton = CreateButton(buttonsGO.transform, "OVERWRITE", 20, overwriteColor, OnOverwriteConfirmed);
            LayoutElement overwriteSize = overwriteButton.gameObject.AddComponent<LayoutElement>();
            overwriteSize.flexibleWidth = 1f;
            overwriteSize.minHeight = 56f;

            Button cancelButton = CreateButton(buttonsGO.transform, "CANCEL", 20, buttonNormal, OnOverwriteCancelled);
            LayoutElement cancelSize = cancelButton.gameObject.AddComponent<LayoutElement>();
            cancelSize.flexibleWidth = 1f;
            cancelSize.minHeight = 56f;

            confirmObj.SetActive(false);
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            return go;
        }

        private Text CreateText(Transform parent, string text, int fontSize, Color color, TextAnchor anchor)
        {
            GameObject textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(parent, false);
            Text uiText = textGO.AddComponent<Text>();
            uiText.font = defaultFont;
            uiText.fontSize = fontSize;
            uiText.color = color;
            uiText.alignment = anchor;
            uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
            uiText.verticalOverflow = VerticalWrapMode.Truncate;
            uiText.text = text;
            uiText.resizeTextForBestFit = false;
            return uiText;
        }

        private Button CreateButton(Transform parent, string label, int fontSize, Color normalColor, UnityAction onClick)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = normalColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = new Color(0.32f, 0.35f, 0.42f, 1.0f);
            colors.pressedColor = new Color(0.15f, 0.17f, 0.21f, 1.0f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 1.0f);
            button.colors = colors;
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = CreateText(go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
