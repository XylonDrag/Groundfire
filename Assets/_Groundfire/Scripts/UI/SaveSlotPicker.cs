using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Save slot picker — the shared "SAVE GAME — CHOOSE SLOT" modal
    /// (2026-12-01, Jesse).
    ///
    /// Extracted from GarageUI (2026-12-01): the hangar SAVE button
    /// opened this picker on the garage canvas; the pause menu's SAVE
    /// button needed the same chooser during gameplay, and the picker
    /// must exist exactly once — so it lives here, on its own canvas
    /// (sortingOrder 130: above the pause menu 40, the slot-select
    /// screen 70, the garage 100, the mod browser 110 and the whole
    /// sortingOrder 120 group), and both
    /// callers use it through Show(onSaved).
    ///
    /// Behaviour: 15 rows (slots 1–15), each showing occupancy from
    /// SaveSystem.PeekSlot with the same detail line as the
    /// slot-select screen (SaveSlotUI.SlotDetailLine: vehicle,
    /// credits, town, story, last-saved time) and "— ACTIVE" on the
    /// current slot, highlighted so a one-tap save to it still works.
    /// Tapping a row saves there via GameManager.SaveGameToSlot
    /// (Save-As: the picked slot becomes the active slot, later saves
    /// follow it) and reports the slot back to the caller through
    /// onSaved — the caller owns the confirmation text ("Game saved
    /// to slot N." in the garage message bar, HUD toast + status line
    /// in the pause menu). CLOSE cancels with nothing written. The
    /// picker never touches the autosave file or any slot but the one
    /// tapped; story completion still calls AutosaveGame() only.
    ///
    /// 2026-12-06 (Jesse): tapping an OCCUPIED slot asks first —
    /// a confirmation dialog shows the slot's detail line and
    /// OVERWRITE / CANCEL buttons (same pattern as the New Game
    /// overwrite confirm on SaveSlotUI). The active slot counts as
    /// occupied, so re-saving to it asks too. CANCEL writes nothing
    /// and leaves the picker open; an empty slot still saves at
    /// once with no dialog.
    ///
    /// 2026-12-01 (Jesse): pick-only mode for save import —
    /// ShowPickSlot(onPicked) reports the tapped slot and saves
    /// nothing; the caller owns the overwrite confirmations.
    ///
    /// 2026-12-07 (build 203, Jesse): rows are tapped through
    /// SaveSlotRowTapHandler (pointer-down / pointer-up within
    /// 24 px), NOT Button.onClick — the rows live in a ScrollRect
    /// and a thumb tap that drifts a few pixels scrolls the list
    /// under the finger, so pointer-up lands on another row and
    /// the click never fires (the overwrite dialog never appeared
    /// and no save happened). Same fix the DEST picker got on
    /// 2026-12-01 and the mission board copied in build 30. The
    /// row Button stays for its pressed-state visuals only.
    ///
    /// 2026-12-07 (build 220, Jesse): saving over a slot STILL
    /// did not work on the phone, in the hangar or in gameplay,
    /// with #203's fix in the build (red Mars sky proves v214+).
    /// The harness proves the flow is correct when driven — so the
    /// failure is in the runtime tap delivery, and two things were
    /// wrong with it. (1) The 24 px threshold is SCREEN pixels,
    /// but the canvas scales 1280x720 up ~2.2x on Jesse's phone,
    /// so 24 px is only ~11 UI px there (~1.2 mm of thumb drift)
    /// — far tighter than the 24 UI px the DEST fix was tuned for.
    /// The threshold is now 24 UI px times the canvas scale factor
    /// (see TapThresholdPx), so the tolerance is the same physical
    /// distance on every screen. (2) The picker canvas sat at
    /// sortingOrder 120, tied with the touch canvas (when raised),
    /// the LoadoutPanel and the DEST picker — any of those sitting
    /// at 120 could intercept the picker's taps. The picker is
    /// modal, so its canvas is now 130: above the whole 120 group,
    /// below StuntCourses 140 and the LoadingScreen 200.
    /// </summary>
    public class SaveSlotPicker : MonoBehaviour
    {
        private static SaveSlotPicker instance;
        public static SaveSlotPicker Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("SaveSlotPicker");
                    instance = go.AddComponent<SaveSlotPicker>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>True while the picker modal is open.</summary>
        public bool IsShowing { get; private set; }

        // Colours copied from GarageUI so the picker looks identical
        // wherever it opens.
        private static readonly Color panelColor = new Color(0.10f, 0.10f, 0.12f, 0.97f);
        private static readonly Color rowColor = new Color(0.16f, 0.16f, 0.19f, 1.0f);
        private static readonly Color rowSelectedColor = new Color(0.25f, 0.35f, 0.45f, 1.0f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color mutedColor = new Color(0.65f, 0.65f, 0.62f, 1.0f);
        private static readonly Color messageColor = new Color(1.0f, 0.85f, 0.30f, 1.0f);
        private static readonly Color buttonHighlighted = new Color(0.32f, 0.35f, 0.42f, 1.0f);
        private static readonly Color buttonPressed = new Color(0.15f, 0.17f, 0.21f, 1.0f);
        private static readonly Color buttonDisabled = new Color(0.13f, 0.13f, 0.14f, 1.0f);
        private static readonly Color closeColor = new Color(0.50f, 0.18f, 0.16f, 1.0f);
        private static readonly Color overwriteColor = new Color(0.75f, 0.20f, 0.12f, 1.0f);
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);

        private GameObject pickerObj;
        private Transform pickerCanvasTransform;
        private CanvasScaler pickerScaler;
        private Transform pickerContent;
        private Text pickerTitleText;
        private Text pickerStatusText;
        private Action<int> onSaved;
        // 2026-12-06 (Jesse): overwrite confirmation — same pattern
        // as SaveSlotUI's confirm box. The Yes action runs AFTER the
        // box hides, so a Yes that saves never stacks UI.
        private GameObject confirmObj;
        private Text confirmText;
        private Text confirmYesLabel;
        private Text confirmNoLabel;
        private Action pendingConfirmYes;
        private Action pendingConfirmNo;
        // 2026-12-01 (Jesse, save import): pick-only mode — the
        // picker reports the tapped slot through onPicked and saves
        // nothing. Set by ShowPickSlot, cleared by Hide.
        private bool pickOnly;
        private Action<int> onPicked;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            pickerObj.SetActive(false);
            IsShowing = false;
        }

        /// <summary>
        /// 2026-12-07 (build 220, Jesse): the tap-drift allowance
        /// in SCREEN pixels. The 24 px in build 203 was meant as
        /// 24 UI/reference pixels, but the canvas scales the UI up
        /// (about 2.2x on Jesse's phone), so a flat 24 px is only
        /// ~11 UI px there — about 1.2 mm of thumb drift, and a
        /// tap that drifts past it silently does nothing. Multiply
        /// by the canvas scale factor so the tolerance is 24 UI px
        /// on every screen (about 53 px on his phone). Read fresh
        /// from the scaler on every row build, so a resolution
        /// change between builds is picked up.
        /// </summary>
        private float TapThresholdPx()
        {
            if (pickerScaler != null && pickerScaler.scaleFactor > 0f)
            {
                return 24f * pickerScaler.scaleFactor;
            }
            return 24f;
        }

        /// <summary>
        /// Opens the picker. Rows are rebuilt on every open so
        /// occupancy is fresh. onSaved (may be null) is invoked with
        /// the picked slot after the save, once the picker is hidden.
        /// </summary>
        public void Show(Action<int> onSavedCallback)
        {
            onSaved = onSavedCallback;
            pickOnly = false;
            onPicked = null;
            HideConfirm();
            if (pickerTitleText != null)
            {
                pickerTitleText.text = "SAVE GAME — CHOOSE SLOT";
            }
            if (pickerStatusText != null)
            {
                pickerStatusText.text = "Tap a slot to save there. Saving to a different slot makes it the active slot.";
            }
            RebuildRows();
            if (pickerObj != null)
            {
                pickerObj.SetActive(true);
            }
            IsShowing = true;
        }

        /// <summary>
        /// Opens the picker as a slot CHOOSER (2026-12-01, Jesse —
        /// save import): rows only report the tapped slot through
        /// onPicked; nothing is saved. CLOSE cancels with no
        /// callback. The title and status line say import, not save.
        /// </summary>
        public void ShowPickSlot(Action<int> onPickedCallback)
        {
            onPicked = onPickedCallback;
            pickOnly = true;
            onSaved = null;
            HideConfirm();
            if (pickerTitleText != null)
            {
                pickerTitleText.text = "IMPORT — CHOOSE TARGET SLOT";
            }
            if (pickerStatusText != null)
            {
                pickerStatusText.text = "Tap a slot to import into. Importing into an occupied slot will overwrite it.";
            }
            RebuildRows();
            if (pickerObj != null)
            {
                pickerObj.SetActive(true);
            }
            IsShowing = true;
        }

        /// <summary>Hides the picker with nothing written.</summary>
        public void Hide()
        {
            HideConfirm();
            if (pickerObj != null)
            {
                pickerObj.SetActive(false);
            }
            IsShowing = false;
            onSaved = null;
            pickOnly = false;
            onPicked = null;
        }

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("SaveSlotPickerCanvas");
            pickerCanvasTransform = canvasObj.transform;
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // 2026-12-07 (build 220, Jesse): sortingOrder 130.
            // Above the pause menu (40), the slot-select screen
            // (70), the garage (100) and the mod browser (110) —
            // and above the whole sortingOrder 120 group (touch
            // canvas when raised, LoadoutPanel, DEST picker), so
            // no tied canvas can intercept this modal picker's
            // taps. Still below StuntCourses 140 and the
            // LoadingScreen 200.
            canvas.sortingOrder = 130;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            pickerScaler = scaler;
            canvasObj.AddComponent<GraphicRaycaster>();

            pickerObj = new GameObject("SavePicker", typeof(RectTransform));
            pickerObj.transform.SetParent(canvasObj.transform, false);
            RectTransform pickerRect = pickerObj.GetComponent<RectTransform>();
            pickerRect.anchorMin = Vector2.zero;
            pickerRect.anchorMax = Vector2.one;
            pickerRect.offsetMin = Vector2.zero;
            pickerRect.offsetMax = Vector2.zero;
            Image pickerDim = pickerObj.AddComponent<Image>();
            pickerDim.color = new Color(0f, 0f, 0f, 0.70f);

            GameObject panelGO = CreatePanel(pickerObj.transform, panelColor, "SavePickerPanel");
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.08f, 0.05f);
            panelRect.anchorMax = new Vector2(0.92f, 0.95f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            VerticalLayoutGroup panelLayout = panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 6f;
            panelLayout.padding = new RectOffset(14, 14, 12, 12);
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // Header row: title + CLOSE (cancels, saves nothing).
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(panelGO.transform, false);
            HorizontalLayoutGroup headerLayout = headerGO.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 56f;
            headerSize.flexibleWidth = 1f;

            Text pickerTitleText = CreateText(headerGO.transform, "SAVE GAME — CHOOSE SLOT", 30, messageColor, TextAnchor.MiddleLeft);
            this.pickerTitleText = pickerTitleText;
            LayoutElement pickerTitleSize = pickerTitleText.gameObject.AddComponent<LayoutElement>();
            pickerTitleSize.flexibleWidth = 1f;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20, closeColor, OnCloseClicked);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 140f;
            closeSize.minHeight = 56f;

            // Scrollable slot list (RectMask2D, not stencil Mask —
            // fix3: the stencil Mask hid all scroll content on the phone).
            GameObject scrollGO = new GameObject("SavePickerScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(panelGO.transform, false);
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
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            pickerContent = contentGO.transform;

            Text statusText = CreateText(panelGO.transform,
                "Tap a slot to save there. Saving to a different slot makes it the active slot.",
                18, mutedColor, TextAnchor.MiddleCenter);
            pickerStatusText = statusText;
            LayoutElement statusSize = statusText.gameObject.AddComponent<LayoutElement>();
            statusSize.minHeight = 26f;
            statusSize.flexibleWidth = 1f;

            BuildConfirmPanel();
        }

        private void RebuildRows()
        {
            if (pickerContent == null)
            {
                return;
            }
            for (int i = pickerContent.childCount - 1; i >= 0; i--)
            {
                Destroy(pickerContent.GetChild(i).gameObject);
            }
            for (int slot = 1; slot <= SaveSystem.SlotCount; slot++)
            {
                SaveData data = SaveSystem.PeekSlot(slot);
                BuildRow(slot, data);
            }
        }

        private void BuildRow(int slot, SaveData data)
        {
            bool occupied = data != null;
            bool isActive = slot == SaveSystem.ActiveSlot;
            Color rowBg = isActive ? rowSelectedColor : (occupied ? rowColor : buttonDisabled);
            int capturedSlot = slot;
            GameObject rowGO = new GameObject("SaveSlotRow" + slot, typeof(RectTransform));
            rowGO.transform.SetParent(pickerContent, false);
            Image rowImage = rowGO.AddComponent<Image>();
            rowImage.color = rowBg;
            // The row Button stays for its pressed-state visuals
            // only (no onClick listener — see the tap handler at
            // the end of this method).
            Button button = rowGO.AddComponent<Button>();
            button.colors = ButtonColorBlock(rowBg);
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 64f;
            rowSize.flexibleWidth = 1f;

            string title = "SLOT " + slot;
            if (isActive)
            {
                title += "  —  ACTIVE";
            }
            Text titleText = CreateText(rowGO.transform, title, 22, messageColor, TextAnchor.MiddleLeft);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.5f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(14f, 0f);
            titleRect.offsetMax = new Vector2(-14f, -2f);

            string detail = occupied ? SaveSlotUI.SlotDetailLine(data) : "Empty";
            Text detailText = CreateText(rowGO.transform, detail, 17, textColor, TextAnchor.MiddleLeft);
            RectTransform detailRect = detailText.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0.5f);
            detailRect.offsetMin = new Vector2(14f, 2f);
            detailRect.offsetMax = new Vector2(-14f, 0f);

            // 2026-12-07 (build 203, Jesse): the rows live in a
            // ScrollRect, and a thumb tap that drifts a few pixels
            // scrolls the list under the finger, so pointer-up
            // lands on another row (or empty space) and the
            // Button's click never fires — the overwrite dialog
            // never appeared and no save happened at all. The tap
            // handler below fires on the row that took
            // pointer-down whenever the finger barely moved — a
            // tap, not a scroll — however far the list glided
            // underneath. The Button keeps its pressed-state
            // visuals only (no onClick listener, so nothing
            // double-fires). Same pattern the DEST picker uses
            // (MobileControls.DestRowTapHandler, 2026-12-01) and
            // the mission board copied (build 30). The click SFX
            // plays from the tap (once per tap, never on a scroll).
            SaveSlotRowTapHandler tapHandler =
                rowGO.AddComponent<SaveSlotRowTapHandler>();
            // 2026-12-07 (build 220, Jesse): the tap threshold
            // scales with the canvas — see TapThresholdPx.
            tapHandler.tapMaxMovementPx = TapThresholdPx();
            tapHandler.onTap = () =>
            {
                AudioManager.PlayClick();
                OnSlotPicked(capturedSlot);
            };
        }

        private void OnSlotPicked(int slot)
        {
            if (pickOnly)
            {
                // Chooser mode (save import): report the slot, save
                // nothing. The caller owns the overwrite confirms.
                Action<int> pickCallback = onPicked;
                Hide();
                if (pickCallback != null)
                {
                    pickCallback(slot);
                }
                return;
            }
            // 2026-12-06 (Jesse): an occupied slot asks first —
            // the dialog shows what is in the slot, OVERWRITE saves
            // over it, CANCEL writes nothing and leaves the picker
            // open. The active slot counts as occupied, so re-saving
            // to it asks too. An empty slot saves at once.
            SaveData existing = SaveSystem.PeekSlot(slot);
            if (existing != null)
            {
                int capturedSlot = slot;
                ShowConfirm("Slot " + slot + " already has a save:\n"
                    + SaveSlotUI.SlotDetailLine(existing)
                    + "\n\nOverwrite it with the current game?",
                    "OVERWRITE", "CANCEL",
                    () => SaveToSlot(capturedSlot),
                    null);
                return;
            }
            SaveToSlot(slot);
        }

        /// <summary>
        /// Writes the current game to the slot (Save-As: the picked
        /// slot becomes the active slot — see
        /// GameManager.SaveGameToSlot), hides the picker, and reports
        /// the slot back to the caller.
        /// </summary>
        private void SaveToSlot(int slot)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                // Save-As: the picked slot becomes the active slot
                // first (see GameManager.SaveGameToSlot) — later saves
                // follow it. Writes only this slot.
                gameManager.SaveGameToSlot(slot);
            }
            Action<int> callback = onSaved;
            Hide();
            if (callback != null)
            {
                callback(slot);
            }
        }

        // ---------- overwrite confirmation (2026-12-06, Jesse) ----------
        // One confirm box, caller-supplied labels and actions. The
        // Yes action runs AFTER the box hides, so a Yes that saves
        // never stacks UI. Either action may be null — the box just
        // closes. Same pattern as SaveSlotUI's confirm box.

        private void ShowConfirm(string text, string yesLabel, string noLabel, Action onYes, Action onNo)
        {
            pendingConfirmYes = onYes;
            pendingConfirmNo = onNo;
            if (confirmText != null)
            {
                confirmText.text = text;
            }
            if (confirmYesLabel != null)
            {
                confirmYesLabel.text = yesLabel;
            }
            if (confirmNoLabel != null)
            {
                confirmNoLabel.text = noLabel;
            }
            if (confirmObj != null)
            {
                confirmObj.SetActive(true);
            }
        }

        private void HideConfirm()
        {
            if (confirmObj != null)
            {
                confirmObj.SetActive(false);
            }
            pendingConfirmYes = null;
            pendingConfirmNo = null;
        }

        private void OnConfirmYesClicked()
        {
            Action yes = pendingConfirmYes;
            HideConfirm();
            if (yes != null)
            {
                yes();
            }
        }

        private void OnConfirmNoClicked()
        {
            Action no = pendingConfirmNo;
            HideConfirm();
            if (no != null)
            {
                no();
            }
        }

        private void BuildConfirmPanel()
        {
            confirmObj = new GameObject("ConfirmPanel", typeof(RectTransform));
            confirmObj.transform.SetParent(pickerCanvasTransform, false);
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
            // 620x300 (same as SaveSlotUI's confirm box): the detail
            // line plus the warning must not truncate.
            panelRect.sizeDelta = new Vector2(620f, 300f);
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

            Button yesButton = CreateButton(buttonsGO.transform, "OVERWRITE", 20, overwriteColor, OnConfirmYesClicked);
            confirmYesLabel = yesButton.GetComponentInChildren<Text>();
            LayoutElement overwriteSize = yesButton.gameObject.AddComponent<LayoutElement>();
            overwriteSize.flexibleWidth = 1f;
            overwriteSize.minHeight = 56f;

            Button noButton = CreateButton(buttonsGO.transform, "CANCEL", 20, buttonNormal, OnConfirmNoClicked);
            confirmNoLabel = noButton.GetComponentInChildren<Text>();
            LayoutElement cancelSize = noButton.gameObject.AddComponent<LayoutElement>();
            cancelSize.flexibleWidth = 1f;
            cancelSize.minHeight = 56f;

            confirmObj.SetActive(false);
        }

        private void OnCloseClicked()
        {
            Hide();
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject panelGO = new GameObject(name, typeof(RectTransform));
            panelGO.transform.SetParent(parent, false);
            Image image = panelGO.AddComponent<Image>();
            image.color = color;
            return panelGO;
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private Text CreateText(Transform parent, string text, int fontSize, Color color, TextAnchor anchor)
        {
            GameObject textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(parent, false);
            Text uiText = textGO.AddComponent<Text>();
            uiText.font = UiFont();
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
            GameObject buttonGO = new GameObject("Button", typeof(RectTransform));
            buttonGO.transform.SetParent(parent, false);
            Image image = buttonGO.AddComponent<Image>();
            image.color = normalColor;
            Button button = buttonGO.AddComponent<Button>();
            button.colors = ButtonColorBlock(normalColor);
            // v6: button click SFX.
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = CreateText(buttonGO.transform, label, fontSize, textColor, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        private ColorBlock ButtonColorBlock(Color normal)
        {
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = normal;
            colors.highlightedColor = buttonHighlighted;
            colors.pressedColor = buttonPressed;
            colors.disabledColor = buttonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            return colors;
        }

        /// <summary>
        /// 2026-12-07 (build 203): tap (not scroll) detection for
        /// save-picker rows inside the picker's ScrollRect — the
        /// same pointer-down / pointer-up within 24 px pattern the
        /// DEST picker uses (MobileControls.DestRowTapHandler,
        /// 2026-12-01) and the mission board copied (build 30),
        /// copied here so the picker does not depend on that
        /// private nested class. A thumb tap drifts a few pixels;
        /// a scroll moves far more. Pointer-up is always delivered
        /// to the object that took pointer-down, so this records
        /// the down position and fires on up whenever the finger
        /// barely moved — a tap, not a scroll — however far the
        /// list glided underneath. A real scroll (finger moved
        /// past the threshold) fires nothing.
        /// </summary>
        private class SaveSlotRowTapHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action onTap;
            private Vector2 downPosition;
            private bool down;

            // 2026-12-07 (build 220, Jesse): was a const 24f —
            // 24 SCREEN pixels, only ~11 UI px on a phone whose
            // canvas scales 2.2x, so a thumb tap drifting more
            // than ~1.2 mm silently did nothing. Set from the
            // picker's TapThresholdPx (24 UI px times the canvas
            // scale factor) when the row is built; the 24f default
            // keeps the behaviour at reference resolution.
            public float tapMaxMovementPx = 24f;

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
                    && Vector2.Distance(downPosition, eventData.position) <= tapMaxMovementPx)
                {
                    onTap();
                }
            }
        }
    }
}
