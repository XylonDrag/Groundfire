using System;
using System.IO;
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
    /// 2026-12-06 (Jesse): tapping an OCCUPIED slot asked first —
    /// a confirmation dialog showed the slot's detail line and
    /// OVERWRITE / CANCEL buttons (build #192). 2026-12-07
    /// (build 231, Jesse): the dialog never appeared on the
    /// phone, so the flow was reverted to save-at-once.
    /// 2026-12-15 (Jesse): confirmation is back and supersedes
    /// save-at-once — tapping an occupied slot (the active slot
    /// included) shows the slot and its detail line with
    /// OVERWRITE / CANCEL, and nothing is written until
    /// OVERWRITE is tapped. Empty slots still save on the tap.
    /// Pick-only (import) mode is unchanged: the caller owns
    /// its confirmations.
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
    ///
    /// 2026-12-23 (build #493, Jesse): the SAVE screen carries
    /// all the same export options as the LOAD screen — IMPORT /
    /// EXPORT, CHOOSE FOLDER / EXPORT ALL SAVES / IMPORT FROM
    /// FOLDER, plus the external-folder status line, in the same
    /// order and button style. The handlers mirror SaveSlotUI's
    /// Load-mode flow exactly (same ExternalFolderIO / SaveSystem
    /// calls, same overwrite confirmations: export-to-folder and
    /// export-all confirm before overwriting, import validates
    /// first, an empty target slot asks once and an occupied one
    /// twice). EXPORT arms export mode — the next slot tap
    /// exports that slot instead of saving; IMPORT picks a file,
    /// then the same rows become the target-slot chooser (CLOSE
    /// there returns to the save screen). Pick-only mode (the
    /// load screen's import chooser) hides the footer rows, so
    /// the options never nest inside themselves.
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
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);
        private static readonly Color closeColor = new Color(0.50f, 0.18f, 0.16f, 1.0f);

        private GameObject pickerObj;
        private CanvasScaler pickerScaler;
        private Transform pickerContent;
        private Text pickerTitleText;
        private Text pickerStatusText;
        private Action<int> onSaved;
        // 2026-12-01 (Jesse, save import): pick-only mode — the
        // picker reports the tapped slot through onPicked and saves
        // nothing. Set by ShowPickSlot, cleared by Hide.
        private bool pickOnly;
        private Action<int> onPicked;
        // 2026-12-15 (Jesse): overwrite confirmation state.
        private GameObject confirmObj;
        private Text confirmText;
        private int pendingOverwriteSlot;
        // Build #493 (Jesse): generic confirm labels/actions, so
        // the import/export flows share the overwrite box.
        private Text confirmYesLabel;
        private Text confirmNoLabel;
        private Action pendingConfirmYes;
        private Action pendingConfirmNo;
        // Build #493 (Jesse): import/export footer, same options
        // as the load screen (SaveSlotUI Load mode).
        private GameObject footerObj;
        private GameObject externalFooterObj;
        private Text exportPathText;
        private Text exportButtonLabel;
        private bool exportMode;
        private GameObject importObj;
        private GameObject importContentObj;
        private Text importHintText;
        private bool importTargetMode;
        private string pendingImportFileName;
        private string pendingImportJson;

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
            ResetImportExportState();
            SetFooterVisible(true);
            if (pickerTitleText != null)
            {
                pickerTitleText.text = "SAVE GAME — CHOOSE SLOT";
            }
            if (pickerStatusText != null)
            {
                pickerStatusText.text = "Tap a slot to save there. Saving over an existing save asks first.";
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
            ResetImportExportState();
            // Pick-only is the load screen's import target
            // chooser — no import/export footer inside it.
            SetFooterVisible(false);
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
            HideOverwriteConfirm();
            ResetImportExportState();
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
            // 2026-12-15 (Jesse): the yellow scrollbar, same as
            // the load screen (shared builder).
            SaveSlotUI.AddYellowScrollbar(scrollGO, scroll, viewportRect);
            pickerContent = contentGO.transform;

            // Build #493 (Jesse): IMPORT / EXPORT and the
            // external-folder row, same as the load screen,
            // between the slot list and the status line. The
            // vertical layout gives each row its own height, so
            // no button covers another; the slot list shrinks.
            BuildFooterRow(panelGO.transform);
            BuildExternalFooterRow(panelGO.transform);

            Text statusText = CreateText(panelGO.transform,
                "Tap a slot to save there. Saving over an existing save asks first.",
                18, mutedColor, TextAnchor.MiddleCenter);
            pickerStatusText = statusText;
            LayoutElement statusSize = statusText.gameObject.AddComponent<LayoutElement>();
            statusSize.minHeight = 26f;
            statusSize.flexibleWidth = 1f;

            exportPathText = CreateText(panelGO.transform, string.Empty,
                15, mutedColor, TextAnchor.MiddleCenter);
            LayoutElement pathSize = exportPathText.gameObject.AddComponent<LayoutElement>();
            pathSize.minHeight = 22f;
            pathSize.flexibleWidth = 1f;
            RefreshExportPathText();

            BuildConfirmPanel(canvasObj.transform);
            BuildImportPanel(canvasObj.transform);
        }

        /// <summary>
        /// 2026-12-15 (Jesse): overwrite confirmation — a centred
        /// box over a full-screen dim on the picker canvas, above
        /// the slot list. The dim's Image raycasts, so row taps
        /// cannot reach the list while it is up; OVERWRITE and
        /// CANCEL are full-width halves, far apart. Same shape
        /// as SaveSlotUI's confirm box (620x300).
        /// </summary>
        private void BuildConfirmPanel(Transform canvasTransform)
        {
            confirmObj = new GameObject("SaveConfirmPanel", typeof(RectTransform));
            confirmObj.transform.SetParent(canvasTransform, false);
            RectTransform confirmRect = confirmObj.GetComponent<RectTransform>();
            confirmRect.anchorMin = Vector2.zero;
            confirmRect.anchorMax = Vector2.one;
            confirmRect.offsetMin = Vector2.zero;
            confirmRect.offsetMax = Vector2.zero;
            Image confirmDim = confirmObj.AddComponent<Image>();
            confirmDim.color = new Color(0f, 0f, 0f, 0.60f);

            GameObject panelGO = CreatePanel(confirmObj.transform, panelColor, "SaveConfirmBox");
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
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

            Button overwriteButton = CreateButton(buttonsGO.transform, "OVERWRITE", 20,
                new Color(0.75f, 0.20f, 0.12f, 1f), OnConfirmYesClicked);
            confirmYesLabel = overwriteButton.GetComponentInChildren<Text>();
            LayoutElement overwriteSize = overwriteButton.gameObject.AddComponent<LayoutElement>();
            overwriteSize.flexibleWidth = 1f;
            overwriteSize.minHeight = 56f;

            Button cancelButton = CreateButton(buttonsGO.transform, "CANCEL", 20,
                new Color(0.22f, 0.24f, 0.28f, 1f), OnConfirmNoClicked);
            confirmNoLabel = cancelButton.GetComponentInChildren<Text>();
            LayoutElement cancelSize = cancelButton.gameObject.AddComponent<LayoutElement>();
            cancelSize.flexibleWidth = 1f;
            cancelSize.minHeight = 56f;

            confirmObj.SetActive(false);
        }

        private void ShowOverwriteConfirm(int slot, SaveData data)
        {
            // Build #507 (Jesse): capture the slot in a local.
            // The Yes closure used to read pendingOverwriteSlot,
            // but OnConfirmYesClicked hides the confirm first
            // and HideOverwriteConfirm zeroes that field — so
            // OVERWRITE silently saved nothing, on slot 1 and
            // every other occupied slot. (Empty slots saved on
            // the tap, which hid the bug.) The local capture
            // cannot be cleared out from under the closure.
            int capturedSlot = slot;
            pendingOverwriteSlot = slot;
            string activeNote = slot == SaveSystem.ActiveSlot
                ? " (the active slot)" : string.Empty;
            ShowConfirm("Slot " + slot + activeNote
                + " already has a save:\n"
                + SaveSlotUI.SlotDetailLine(data)
                + "\n\nOverwrite it with the current game?",
                "OVERWRITE", "CANCEL",
                () => SaveToSlot(capturedSlot),
                null);
        }

        /// <summary>Build #493 (Jesse): the shared confirm box,
        /// same shape/labels as SaveSlotUI's. Any No runs the
        /// no-action (may be null) and writes nothing.</summary>
        private void ShowConfirm(string text, string yesLabel,
            string noLabel, Action onYes, Action onNo)
        {
            confirmText.text = text;
            if (confirmYesLabel != null)
            {
                confirmYesLabel.text = yesLabel;
            }
            if (confirmNoLabel != null)
            {
                confirmNoLabel.text = noLabel;
            }
            pendingConfirmYes = onYes;
            pendingConfirmNo = onNo;
            confirmObj.SetActive(true);
        }

        private void HideOverwriteConfirm()
        {
            if (confirmObj != null)
            {
                confirmObj.SetActive(false);
            }
            pendingOverwriteSlot = 0;
            pendingConfirmYes = null;
            pendingConfirmNo = null;
        }

        private void OnConfirmYesClicked()
        {
            Action yes = pendingConfirmYes;
            HideOverwriteConfirm();
            if (yes != null)
            {
                yes();
            }
        }

        private void OnConfirmNoClicked()
        {
            // Nothing written; the picker stays open underneath.
            Action no = pendingConfirmNo;
            HideOverwriteConfirm();
            if (no != null)
            {
                no();
            }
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
            // Build #501 (Jesse): same own-everything label as
            // the LOAD screen, so saving over the bundled
            // maxed save in slot 15 is a knowing choice.
            if (slot == SaveSystem.BundledSaveSlot
                && SaveSystem.IsOwnEverythingSave(data))
            {
                title += "  —  OWN EVERYTHING (MAXED)";
            }
            // Build #502 (Jesse): bundled starter save, slot 14.
            if (slot == SaveSystem.StarterSaveSlot
                && SaveSystem.IsStarterSave(data))
            {
                title += "  —  STARTER + CREDITS";
            }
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
            // Build #493 (Jesse): import target / export picks
            // route before the save flow; a confirm already up
            // drops any tap in flight (its dim blocks the rows).
            if (confirmObj != null && confirmObj.activeSelf)
            {
                return;
            }
            if (importTargetMode)
            {
                OnImportTargetPicked(slot);
                return;
            }
            if (exportMode)
            {
                ExportSlot(slot);
                return;
            }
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
            // 2026-12-15 (Jesse): saving over an existing save
            // asks first — supersedes the build #231 save-at-once
            // flow. (The confirm-up guard is at the top.)
            SaveData existing = SaveSystem.PeekSlot(slot);
            if (existing != null)
            {
                ShowOverwriteConfirm(slot, existing);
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
            if (gameManager == null
                || !gameManager.SaveGameToSlot(slot))
            {
                // Build #507 (Jesse): a failed write must not
                // report "saved". Stay open, rows refreshed,
                // so the player can retry or pick another slot.
                if (pickerStatusText != null)
                {
                    pickerStatusText.text = "Saving to slot " + slot
                        + " failed — nothing was overwritten. "
                        + "Tap a slot to try again.";
                }
                RebuildRows();
                return;
            }
            Action<int> callback = onSaved;
            Hide();
            if (callback != null)
            {
                callback(slot);
            }
        }

        private void OnCloseClicked()
        {
            // Build #493 (Jesse): CLOSE while choosing an import
            // target cancels the import and returns to the save
            // screen, like CLOSE on the load screen's picker
            // returns to the load screen.
            if (importTargetMode)
            {
                ExitImportTargetMode("Import cancelled.");
                return;
            }
            Hide();
        }

        // ---------- import / export (build #493, Jesse) ----------
        // The same options as the load screen (SaveSlotUI Load
        // mode), mirrored handler for handler so both screens
        // behave identically: same folders, same validations,
        // same confirmations, same status wording.

        private void ResetImportExportState()
        {
            SetExportMode(false);
            importTargetMode = false;
            ClearPendingImport();
            if (importObj != null)
            {
                importObj.SetActive(false);
            }
        }

        private void SetFooterVisible(bool visible)
        {
            if (footerObj != null)
            {
                footerObj.SetActive(visible);
            }
            if (externalFooterObj != null)
            {
                externalFooterObj.SetActive(visible);
            }
            if (exportPathText != null)
            {
                exportPathText.gameObject.SetActive(visible);
                if (visible)
                {
                    RefreshExportPathText();
                }
            }
        }

        private void SetExportMode(bool on)
        {
            exportMode = on;
            if (exportButtonLabel != null)
            {
                exportButtonLabel.text = on ? "CANCEL EXPORT" : "EXPORT";
            }
        }

        private void OnExportButtonClicked()
        {
            if (exportMode)
            {
                // Second tap cancels export mode.
                SetExportMode(false);
                pickerStatusText.text =
                    "Tap a slot to save there. Saving over an existing save asks first.";
                return;
            }
            SetExportMode(true);
            pickerStatusText.text =
                "Tap an occupied slot to export it. Tap EXPORT again to cancel.";
        }

        private void ExportSlot(int slot)
        {
            // With an external folder chosen, EXPORT writes there
            // (Groundfire/Saves), confirming before overwriting;
            // without one, the SaveExports folder is used.
            if (ExternalFolderIO.FolderReady)
            {
                string name = SaveSystem.FileNameForSlot(slot);
                if (SaveSystem.PeekSlot(slot) == null)
                {
                    pickerStatusText.text = "Slot " + slot
                        + " is empty — nothing to export.";
                    return;
                }
                if (ExternalFolderIO.Exists(
                    ExternalFolderIO.SavesSubFolder, name))
                {
                    ShowConfirm(name + " already exists in "
                        + ExternalFolderIO.FolderDisplayName
                        + "/Groundfire/Saves. Overwrite it?",
                        "OVERWRITE", "CANCEL",
                        () => DoExportSlotExternal(slot, true),
                        () => { pickerStatusText.text = "Export cancelled."; });
                    return;
                }
                DoExportSlotExternal(slot, false);
                return;
            }
            string exportedName;
            if (!SaveSystem.ExportSlotToFolder(slot, out exportedName))
            {
                pickerStatusText.text = "Slot " + slot
                    + " is empty — nothing to export.";
                return;
            }
            SetExportMode(false);
            pickerStatusText.text = "Exported " + exportedName
                + " to SaveExports.";
            ShowHudToast("Exported " + exportedName + ".");
        }

        private void DoExportSlotExternal(int slot, bool overwrite)
        {
            string message;
            bool ok = ExternalFolderIO.ExportSaveSlot(
                slot, overwrite, out message);
            if (ok)
            {
                SetExportMode(false);
                ShowHudToast(message);
            }
            pickerStatusText.text = message;
        }

        private void RefreshExportPathText()
        {
            if (exportPathText == null)
            {
                return;
            }
            exportPathText.text = ExternalFolderIO.FolderReady
                ? "External folder: " + ExternalFolderIO.FolderDisplayName
                    + " — saves in Groundfire/Saves, mods in Groundfire/Mods"
                : ExternalFolderIO.HasFolder
                    ? "External folder access lost — CHOOSE FOLDER again. "
                        + "Exports: " + SaveSystem.ExportFolderDisplayPath
                    : "Exports: " + SaveSystem.ExportFolderDisplayPath
                        + " — or CHOOSE FOLDER for your own folder";
        }

        private void OnChooseFolderClicked()
        {
            pickerStatusText.text = "Opening the folder picker…";
            ExternalFolderIO.PickFolder(delegate (bool ok, string msg)
            {
                pickerStatusText.text = ok
                    ? "External folder set to " + msg
                        + ". EXPORT and IMPORT FOLDER now use it."
                    : msg;
                RefreshExportPathText();
            });
        }

        private void OnExportAllClicked()
        {
            if (!ExternalFolderIO.FolderReady)
            {
                pickerStatusText.text = "Choose an external folder first.";
                return;
            }
            System.Collections.Generic.List<string> conflicts;
            string message;
            ExternalFolderIO.ExportAllSaves(false, out conflicts,
                out message);
            if (conflicts.Count > 0)
            {
                ShowConfirm(conflicts.Count
                    + " save file(s) already exist in "
                    + ExternalFolderIO.FolderDisplayName
                    + "/Groundfire/Saves:\n"
                    + string.Join(", ", conflicts)
                    + "\n\nOverwrite them?",
                    "OVERWRITE", "CANCEL",
                    () =>
                    {
                        System.Collections.Generic.List<string> again;
                        string done;
                        ExternalFolderIO.ExportAllSaves(true, out again,
                            out done);
                        pickerStatusText.text = done;
                        ShowHudToast(done);
                    },
                    () => { pickerStatusText.text = message
                        + " Existing files kept."; });
                return;
            }
            pickerStatusText.text = message;
            ShowHudToast(message);
        }

        private void OnImportButtonClicked()
        {
            SetExportMode(false);
            string[] files = SaveSystem.ListExportFiles();
            if (files == null || files.Length == 0)
            {
                pickerStatusText.text =
                    "No exported saves found — export a save first.";
                return;
            }
            if (importHintText != null)
            {
                importHintText.text =
                    "Files in SaveExports — tap one to import it.";
            }
            RebuildImportRows(files, null);
            importObj.SetActive(true);
        }

        private void OnImportFolderClicked()
        {
            // Build #504 (Jesse): no folder chosen yet — open the
            // system folder picker right here, then list the saves
            // in it automatically once a folder is picked.
            if (!ExternalFolderIO.FolderReady)
            {
                pickerStatusText.text = "Pick the folder your save is in\u2026";
                ExternalFolderIO.PickFolder(delegate (bool ok, string msg)
                {
                    RefreshExportPathText();
                    if (ok)
                    {
                        OnImportFolderClicked();
                    }
                    else
                    {
                        pickerStatusText.text = msg;
                    }
                });
                return;
            }
            SetExportMode(false);
            System.Collections.Generic.List<ExternalFolderIO.Entry> entries =
                ExternalFolderIO.ListImportableSaves();
            if (entries.Count == 0)
            {
                pickerStatusText.text = "No save files found in "
                    + ExternalFolderIO.FolderDisplayName
                    + " or its Groundfire/Saves folder.";
                return;
            }
            if (importHintText != null)
            {
                importHintText.text = "Files in "
                    + ExternalFolderIO.FolderDisplayName
                    + " (and its Groundfire/Saves folder) — tap one to import it.";
            }
            string[] names = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                names[i] = (string.IsNullOrEmpty(entries[i].SubFolder)
                    ? "" : entries[i].SubFolder + "/") + entries[i].Name;
            }
            RebuildImportRows(names, entries);
            importObj.SetActive(true);
        }

        private void HideImportPanel()
        {
            if (importObj != null)
            {
                importObj.SetActive(false);
            }
        }

        /// <summary>Import file rows; entries null = SaveExports
        /// files, otherwise the external-folder entries in the
        /// same order as fileNames.</summary>
        private void RebuildImportRows(string[] fileNames,
            System.Collections.Generic.List<ExternalFolderIO.Entry> entries)
        {
            for (int i = importContentObj.transform.childCount - 1; i >= 0; i--)
            {
                Destroy(importContentObj.transform.GetChild(i).gameObject);
            }
            for (int i = 0; i < fileNames.Length; i++)
            {
                string captured = fileNames[i];
                ExternalFolderIO.Entry capturedEntry =
                    entries != null && i < entries.Count ? entries[i] : null;
                GameObject rowGO = new GameObject("ImportFileRow",
                    typeof(RectTransform));
                rowGO.transform.SetParent(importContentObj.transform, false);
                Image rowImage = rowGO.AddComponent<Image>();
                rowImage.color = rowColor;
                Button button = rowGO.AddComponent<Button>();
                button.colors = ButtonColorBlock(rowColor);
                // Rows live in a ScrollRect: tapped through the
                // tap handler, Button for visuals only (build 203).
                LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
                rowSize.minHeight = 56f;
                rowSize.flexibleWidth = 1f;

                Text fileText = CreateText(rowGO.transform, captured, 18,
                    textColor, TextAnchor.MiddleLeft);
                RectTransform fileRect = fileText.rectTransform;
                fileRect.anchorMin = Vector2.zero;
                fileRect.anchorMax = Vector2.one;
                fileRect.offsetMin = new Vector2(14f, 0f);
                fileRect.offsetMax = new Vector2(-14f, 0f);

                SaveSlotRowTapHandler tapHandler =
                    rowGO.AddComponent<SaveSlotRowTapHandler>();
                tapHandler.tapMaxMovementPx = TapThresholdPx();
                tapHandler.onTap = () =>
                {
                    AudioManager.PlayClick();
                    if (capturedEntry != null)
                    {
                        OnExternalImportFilePicked(capturedEntry);
                    }
                    else
                    {
                        OnImportFilePicked(captured);
                    }
                };
            }
        }

        /// <summary>A SaveExports file was picked. Validated
        /// BEFORE anything is written and before the target slot
        /// is asked for, exactly as on the load screen.</summary>
        private void OnImportFilePicked(string fileName)
        {
            HideImportPanel();
            string json = null;
            try
            {
                json = File.ReadAllText(
                    SaveSystem.ExportFolderPath + "/" + fileName);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSlotPicker] Could not read import file: "
                    + e.Message);
            }
            SaveData data;
            if (string.IsNullOrEmpty(json)
                || !SaveSystem.TryValidateSaveJson(json, out data))
            {
                pickerStatusText.text = "Not a valid Groundfire save — "
                    + fileName + " was not imported.";
                return;
            }
            BeginImportTargetPick(fileName, json);
        }

        private void OnExternalImportFilePicked(ExternalFolderIO.Entry entry)
        {
            HideImportPanel();
            string error;
            string json = ExternalFolderIO.ReadValidatedSave(entry, out error);
            if (string.IsNullOrEmpty(json))
            {
                pickerStatusText.text = "Not imported — " + error + ".";
                return;
            }
            BeginImportTargetPick(entry.Name, json);
        }

        /// <summary>The rows become the import target chooser —
        /// the same rows, footer hidden so nothing nests, CLOSE
        /// returns to the save screen.</summary>
        private void BeginImportTargetPick(string fileName, string json)
        {
            pendingImportFileName = fileName;
            pendingImportJson = json;
            importTargetMode = true;
            // Build #523 (Jesse): groundfire_save_crash.json
            // imports straight into the crash-save slot (internal
            // SaveExports and external folder alike), with the
            // same confirmations as the load screen.
            if (SaveSystem.IsCrashSaveFileName(fileName))
            {
                SetFooterVisible(false);
                OnImportCrashSavePicked();
                return;
            }
            // Build #504 (Jesse): groundfire_save_slot14/15.json
            // imports straight into the slot it names (the usual
            // overwrite confirmations still apply).
            int namedSlot = ExternalFolderIO.SlotFromSaveFileName(fileName);
            if (namedSlot > 0)
            {
                SetFooterVisible(false);
                OnImportTargetPicked(namedSlot);
                return;
            }
            SetFooterVisible(false);
            if (pickerTitleText != null)
            {
                pickerTitleText.text = "IMPORT — CHOOSE TARGET SLOT";
            }
            pickerStatusText.text = "Tap a slot to import "
                + fileName + " into. Importing into an occupied slot "
                + "will overwrite it.";
            RebuildRows();
        }

        private void OnImportCrashSavePicked()
        {
            string fileName = pendingImportFileName;
            if (string.IsNullOrEmpty(fileName)
                || string.IsNullOrEmpty(pendingImportJson))
            {
                ExitImportTargetMode("Import cancelled.");
                return;
            }
            SaveData existing = SaveSystem.PeekCrashSave();
            if (existing == null)
            {
                ShowConfirm("Import " + fileName
                    + " into the crash save?",
                    "YES", "NO",
                    () => DoImportCrashSave(),
                    () => ExitImportTargetMode("Import cancelled."));
                return;
            }
            ShowConfirm("The crash save already holds:\n"
                + SaveSlotUI.SlotDetailLine(existing)
                + "\n\nImporting will OVERWRITE it.",
                "YES", "NO",
                () => ShowConfirm("Are you sure? The existing crash "
                    + "save will be permanently replaced and cannot "
                    + "be recovered.",
                    "YES", "NO",
                    () => DoImportCrashSave(),
                    () => ExitImportTargetMode("Import cancelled.")),
                () => ExitImportTargetMode("Import cancelled."));
        }

        private void DoImportCrashSave()
        {
            string fileName = pendingImportFileName;
            string json = pendingImportJson;
            if (string.IsNullOrEmpty(json)
                || !SaveSystem.ImportCrashSave(json))
            {
                ExitImportTargetMode(
                    "Import failed \u2014 the file could not be written.");
                return;
            }
            ExitImportTargetMode("Imported " + fileName
                + " into the crash save.");
            ShowHudToast("Imported " + fileName
                + " into the crash save.");
        }

        private void ExitImportTargetMode(string status)
        {
            importTargetMode = false;
            ClearPendingImport();
            if (pickerTitleText != null)
            {
                pickerTitleText.text = "SAVE GAME — CHOOSE SLOT";
            }
            SetFooterVisible(true);
            pickerStatusText.text = status;
            RebuildRows();
        }

        /// <summary>Empty target: one confirmation. Occupied:
        /// DOUBLE confirmation, in sequence — any No cancels
        /// cleanly and nothing is written (load-screen flow).</summary>
        private void OnImportTargetPicked(int slot)
        {
            string fileName = pendingImportFileName;
            if (string.IsNullOrEmpty(fileName)
                || string.IsNullOrEmpty(pendingImportJson))
            {
                return;
            }
            SaveData existing = SaveSystem.PeekSlot(slot);
            if (existing == null)
            {
                ShowConfirm("Import " + fileName + " into slot "
                    + slot + "?",
                    "YES", "NO",
                    () => DoImport(slot),
                    () => ExitImportTargetMode("Import cancelled."));
                return;
            }
            ShowConfirm("Slot " + slot + " already has a save:\n"
                + SaveSlotUI.SlotDetailLine(existing)
                + "\n\nImporting will OVERWRITE it.",
                "YES", "NO",
                () => ShowConfirm("Are you sure? The existing save in slot "
                    + slot + " will be permanently replaced and cannot "
                    + "be recovered.",
                    "YES", "NO",
                    () => DoImport(slot),
                    () => ExitImportTargetMode("Import cancelled.")),
                () => ExitImportTargetMode("Import cancelled."));
        }

        private void DoImport(int slot)
        {
            string fileName = pendingImportFileName;
            string json = pendingImportJson;
            if (string.IsNullOrEmpty(json)
                || !SaveSystem.ImportSaveToSlot(json, slot))
            {
                ExitImportTargetMode(
                    "Import failed — the file could not be written.");
                return;
            }
            // Same semantics as SaveGameToSlot: the imported slot
            // becomes the active slot, so later saves follow it.
            SaveSystem.SetActiveSlot(slot);
            ExitImportTargetMode("Imported " + fileName
                + " into slot " + slot + ".");
            ShowHudToast("Imported " + fileName
                + " into slot " + slot + ".");
        }

        private void ClearPendingImport()
        {
            pendingImportFileName = null;
            pendingImportJson = null;
        }

        private void ShowHudToast(string message)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(message, 3f);
            }
        }

        /// <summary>IMPORT / EXPORT row under the slot list —
        /// same labels, heights and spacing as the load screen.</summary>
        private void BuildFooterRow(Transform parent)
        {
            footerObj = new GameObject("ImportExportRow",
                typeof(RectTransform));
            footerObj.transform.SetParent(parent, false);
            HorizontalLayoutGroup footerLayout =
                footerObj.AddComponent<HorizontalLayoutGroup>();
            footerLayout.spacing = 12f;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = true;
            footerLayout.childForceExpandHeight = false;
            LayoutElement footerSize = footerObj.AddComponent<LayoutElement>();
            footerSize.minHeight = 56f;
            footerSize.flexibleWidth = 1f;

            Button importButton = CreateButton(footerObj.transform,
                "IMPORT", 20, buttonNormal, OnImportButtonClicked);
            LayoutElement importSize =
                importButton.gameObject.AddComponent<LayoutElement>();
            importSize.flexibleWidth = 1f;
            importSize.minHeight = 56f;

            Button exportButton = CreateButton(footerObj.transform,
                "EXPORT", 20, buttonNormal, OnExportButtonClicked);
            exportButtonLabel = exportButton.GetComponentInChildren<Text>();
            LayoutElement exportSize =
                exportButton.gameObject.AddComponent<LayoutElement>();
            exportSize.flexibleWidth = 1f;
            exportSize.minHeight = 56f;
        }

        /// <summary>CHOOSE FOLDER / EXPORT ALL SAVES / IMPORT
        /// FROM FOLDER row — same as the load screen. Flexible
        /// widths share the row, no button covers another.</summary>
        private void BuildExternalFooterRow(Transform parent)
        {
            externalFooterObj = new GameObject("ExternalFolderRow",
                typeof(RectTransform));
            externalFooterObj.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout =
                externalFooterObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            LayoutElement size =
                externalFooterObj.AddComponent<LayoutElement>();
            size.minHeight = 56f;
            size.flexibleWidth = 1f;

            Button choose = CreateButton(externalFooterObj.transform,
                "CHOOSE FOLDER", 18, buttonNormal, OnChooseFolderClicked);
            LayoutElement chooseSize =
                choose.gameObject.AddComponent<LayoutElement>();
            chooseSize.flexibleWidth = 1f;
            chooseSize.minHeight = 56f;

            Button exportAll = CreateButton(externalFooterObj.transform,
                "EXPORT ALL SAVES", 18, buttonNormal, OnExportAllClicked);
            LayoutElement exportAllSize =
                exportAll.gameObject.AddComponent<LayoutElement>();
            exportAllSize.flexibleWidth = 1f;
            exportAllSize.minHeight = 56f;

            Button importFolder = CreateButton(externalFooterObj.transform,
                "IMPORT FROM FOLDER", 18, buttonNormal,
                OnImportFolderClicked);
            LayoutElement importFolderSize =
                importFolder.gameObject.AddComponent<LayoutElement>();
            importFolderSize.flexibleWidth = 1f;
            importFolderSize.minHeight = 56f;
        }

        /// <summary>Import file list: centred box over a
        /// full-screen dim on the picker canvas, same 640x440
        /// shape as the load screen's.</summary>
        private void BuildImportPanel(Transform canvasTransform)
        {
            importObj = new GameObject("ImportPanel",
                typeof(RectTransform));
            importObj.transform.SetParent(canvasTransform, false);
            RectTransform importRect = importObj.GetComponent<RectTransform>();
            importRect.anchorMin = Vector2.zero;
            importRect.anchorMax = Vector2.one;
            importRect.offsetMin = Vector2.zero;
            importRect.offsetMax = Vector2.zero;
            Image importDim = importObj.AddComponent<Image>();
            importDim.color = new Color(0f, 0f, 0f, 0.60f);

            GameObject panelGO = CreatePanel(importObj.transform,
                panelColor, "ImportBox");
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(640f, 440f);
            VerticalLayoutGroup panelLayout =
                panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 10f;
            panelLayout.padding = new RectOffset(16, 16, 16, 16);
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            Text titleText = CreateText(panelGO.transform,
                "IMPORT SAVE — CHOOSE FILE", 24, messageColor,
                TextAnchor.MiddleCenter);
            LayoutElement titleSize =
                titleText.gameObject.AddComponent<LayoutElement>();
            titleSize.minHeight = 34f;
            titleSize.flexibleWidth = 1f;

            importHintText = CreateText(panelGO.transform,
                "Files in SaveExports — tap one to import it.", 17,
                mutedColor, TextAnchor.MiddleCenter);
            LayoutElement hintSize =
                importHintText.gameObject.AddComponent<LayoutElement>();
            hintSize.minHeight = 24f;
            hintSize.flexibleWidth = 1f;

            GameObject scrollGO = new GameObject("ImportScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(panelGO.transform, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize =
                scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 120f;

            GameObject viewportGO = new GameObject("Viewport",
                typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect =
                viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportGO.AddComponent<RectMask2D>();

            importContentObj = new GameObject("Content",
                typeof(RectTransform));
            importContentObj.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect =
                importContentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout =
                importContentObj.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter =
                importContentObj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            SaveSlotUI.AddYellowScrollbar(scrollGO, scroll, viewportRect);

            Button closeButton = CreateButton(panelGO.transform, "CLOSE",
                20, buttonNormal, HideImportPanel);
            LayoutElement closeSize =
                closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minHeight = 56f;
            closeSize.flexibleWidth = 1f;

            importObj.SetActive(false);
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
