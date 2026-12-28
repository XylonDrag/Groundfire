using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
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
    /// Load mode: tap an occupied row and a LOAD / CANCEL
    /// confirmation shows the slot and its detail line first
    /// (2026-12-15, Jesse) — nothing loads on the row tap itself;
    /// confirming loads it (it becomes the active slot). The
    /// autosave row confirms the same way. Export mode is a pick,
    /// not a load, and does not confirm. New Game mode: tap an
    /// empty row to start fresh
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
    ///
    /// 2026-12-01 (Jesse): save IMPORT / EXPORT, Load mode only.
    /// IMPORT and EXPORT buttons sit under the slot list. EXPORT
    /// arms export mode — tap an occupied slot to copy its file to
    /// "<persistentDataPath>/SaveExports/" (the autosave row never
    /// exports); a taken name gets _2, _3 … before ".json". IMPORT
    /// lists the .json files in that folder; the picked file is
    /// validated before anything is written, then the shared
    /// SaveSlotPicker (pick-only mode) chooses the target slot: an
    /// empty slot asks once, an occupied slot asks TWICE, and any
    /// No cancels with nothing written. A successful import makes
    /// the target slot active, like SaveGameToSlot.
    /// 2026-12-07 (build 220, Jesse): the slot, autosave and
    /// import rows are tapped through SlotRowTapHandler
    /// (pointer-down / pointer-up within the tap threshold), NOT
    /// Button.onClick — the rows live in ScrollRects and a thumb
    /// tap that drifts a few pixels scrolls the list under the
    /// finger, so pointer-up lands on another row and the click
    /// never fires. This is the same defect build 203 fixed in
    /// SaveSlotPicker.cs (and that Jesse reported again in
    /// 2026-12-07: saving over a slot "still not working" in the
    /// hangar and in gameplay) — the load-screen rows were never
    /// fixed, only the save picker was. The row Button stays for
    /// its pressed-state visuals only. The threshold is 24 UI px
    /// times the canvas scale factor (see TapThresholdPx), so the
    /// tolerance is the same physical distance on every screen.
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
        private Canvas slotCanvas;
        private CanvasScaler canvasScaler;
        private GameObject contentObj;
        private GameObject confirmObj;
        private Text confirmText;
        private Text confirmYesLabel;
        private Text confirmNoLabel;
        private Action pendingConfirmYes;
        private Action pendingConfirmNo;
        private Text headerText;
        private Text statusText;
        private Font defaultFont;
        private Mode currentMode;
        private bool returnToPause;
        // Build #369 (Jesse): opened from the hangar LOAD button.
        // The garage canvas (100) sits above this screen's usual
        // order (70), so a garage open raises it to 125 — above
        // the garage, below the save picker (130) the import flow
        // opens and the loading screen (200). Cancel returns to
        // the station screen still docked; a successful load
        // closes the old hangar before applying the save.
        private bool returnToGarage;

        // 2026-12-01 (Jesse): save import/export, Load mode only.
        private GameObject footerObj;
        // Build #480 (Jesse): external-folder row under IMPORT/EXPORT.
        private GameObject externalFooterObj;
        private Text exportPathText;
        private Button exportButton;
        private Text exportButtonLabel;
        private bool exportMode;
        private GameObject importObj;
        private GameObject importContentObj;
        private Text importHintText;
        private string pendingImportFileName;
        private string pendingImportJson;

        private static readonly Color panelColor = new Color(0.10f, 0.10f, 0.12f, 0.97f);
        private static readonly Color dimColor = new Color(0.0f, 0.0f, 0.0f, 0.70f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color goldColor = new Color(1.0f, 0.72f, 0.15f, 1.0f);
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);
        private static readonly Color rowColor = new Color(0.16f, 0.17f, 0.20f, 1.0f);
        private static readonly Color emptyRowColor = new Color(0.12f, 0.12f, 0.14f, 1.0f);
        private static readonly Color autosaveRowColor = new Color(0.13f, 0.20f, 0.28f, 1.0f);
        // Build #523 (Jesse): crash-save row, red-tinted so it
        // cannot be mistaken for the autosave or a slot.
        private static readonly Color crashSaveRowColor = new Color(0.28f, 0.15f, 0.13f, 1.0f);
        private static readonly Color mutedColor = new Color(0.65f, 0.65f, 0.62f, 1.0f);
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
            Show(Mode.Load, fromPause, false);
        }

        /// <summary>Build #369 (Jesse): LOAD from the hangar
        /// bottom bar — the same load screen/slots/flow as the
        /// main menu, raised above the garage canvas.</summary>
        public void ShowForLoadFromGarage()
        {
            Show(Mode.Load, false, true);
        }

        public void ShowForNewGame()
        {
            Show(Mode.NewGame, false, false);
        }

        private void Show(Mode mode, bool fromPause, bool fromGarage)
        {
            currentMode = mode;
            returnToPause = fromPause;
            returnToGarage = fromGarage;
            if (slotCanvas != null)
            {
                slotCanvas.sortingOrder = fromGarage ? 125 : 70;
            }
            SetExportMode(false);
            ClearPendingImport();
            HideConfirm();
            if (importObj != null)
            {
                importObj.SetActive(false);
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
            // Import/export exist in Load mode only — New Game has
            // no save to export and no slot to import into.
            if (footerObj != null)
            {
                footerObj.SetActive(mode == Mode.Load);
            }
            if (externalFooterObj != null)
            {
                externalFooterObj.SetActive(mode == Mode.Load);
            }
            RefreshExportPathText();
            if (exportPathText != null)
            {
                exportPathText.gameObject.SetActive(mode == Mode.Load);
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
            // Build #369: cancelling a hangar load simply reveals
            // the station screen underneath, still docked.
            returnToGarage = false;
            if (slotCanvas != null)
            {
                slotCanvas.sortingOrder = 70;
            }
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
            if (canvasScaler != null && canvasScaler.scaleFactor > 0f)
            {
                return 24f * canvasScaler.scaleFactor;
            }
            return 24f;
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
                // Build #523 (Jesse): CRASH SAVE directly below
                // the autosave — overwritten every 60 seconds of
                // gameplay, loadable/exportable like a slot, never
                // a manual-save or new-game target.
                BuildCrashSaveRow(SaveSystem.PeekCrashSave());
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
            // 2026-12-07 (build 220, Jesse): no onClick — the row
            // lives in a ScrollRect and a tap that drifts scrolls
            // the list, so the click never fires. Tapped through
            // SlotRowTapHandler below; the Button keeps its
            // pressed-state visuals only. The click SFX plays from
            // the tap, once per tap, never on a scroll.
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
                : "Empty — dock at a hangar or station to create one";
            Text detailText = CreateText(rowGO.transform, detail, 17, textColor, TextAnchor.MiddleLeft);
            RectTransform detailRect = detailText.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0.5f);
            detailRect.offsetMin = new Vector2(14f, 2f);
            detailRect.offsetMax = new Vector2(-14f, 0f);

            SlotRowTapHandler tapHandler =
                rowGO.AddComponent<SlotRowTapHandler>();
            tapHandler.tapMaxMovementPx = TapThresholdPx();
            tapHandler.onTap = () =>
            {
                AudioManager.PlayClick();
                OnAutosaveClicked(occupied);
            };
        }

        private void OnAutosaveClicked(bool occupied)
        {
            if (exportMode)
            {
                // The autosave is not a slot — it can never export.
                statusText.text = "The autosave cannot be exported — pick a numbered slot.";
                return;
            }
            if (!occupied)
            {
                statusText.text = "No autosave yet — dock at a hangar or station.";
                return;
            }
            // 2026-12-15 (Jesse): confirm before loading — the
            // row tap alone never loads. Cancel changes nothing.
            if (pendingConfirmYes != null)
            {
                return;
            }
            SaveData data = SaveSystem.PeekAutosave();
            ShowConfirm("Load the autosave?\n"
                + SlotDetailLine(data)
                + "\n\nUnsaved progress will be lost.",
                "LOAD", "CANCEL",
                () => LoadAutosave(),
                null);
        }

        /// <summary>Build #523 (Jesse): the CRASH SAVE row below
        /// the autosave — same shape, red-tinted. Tap loads it
        /// (confirmed); in export mode the tap exports it
        /// (internal SaveExports or the external folder).</summary>
        private void BuildCrashSaveRow(SaveData data)
        {
            bool occupied = data != null;
            GameObject rowGO = new GameObject("CrashSaveRow", typeof(RectTransform));
            rowGO.transform.SetParent(contentObj.transform, false);
            Image rowImage = rowGO.AddComponent<Image>();
            rowImage.color = crashSaveRowColor;
            Button button = rowGO.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = crashSaveRowColor;
            colors.highlightedColor = new Color(0.42f, 0.24f, 0.20f, 1.0f);
            colors.pressedColor = new Color(0.10f, 0.11f, 0.13f, 1.0f);
            button.colors = colors;
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 64f;
            rowSize.flexibleWidth = 1f;

            Text titleText = CreateText(rowGO.transform, "CRASH SAVE", 22, goldColor, TextAnchor.MiddleLeft);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.5f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(14f, 0f);
            titleRect.offsetMax = new Vector2(-14f, -2f);

            string detail = occupied
                ? SlotDetailLine(data) + "  \u2022  Saved every 60 seconds"
                : "Empty \u2014 written every 60 seconds while playing";
            Text detailText = CreateText(rowGO.transform, detail, 17, textColor, TextAnchor.MiddleLeft);
            RectTransform detailRect = detailText.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0.5f);
            detailRect.offsetMin = new Vector2(14f, 2f);
            detailRect.offsetMax = new Vector2(-14f, 0f);

            SlotRowTapHandler tapHandler =
                rowGO.AddComponent<SlotRowTapHandler>();
            tapHandler.tapMaxMovementPx = TapThresholdPx();
            tapHandler.onTap = () =>
            {
                AudioManager.PlayClick();
                OnCrashSaveClicked(occupied);
            };
        }

        private void OnCrashSaveClicked(bool occupied)
        {
            if (exportMode)
            {
                ExportCrashSave();
                return;
            }
            if (!occupied)
            {
                statusText.text = "No crash save yet \u2014 it is written every 60 seconds while playing.";
                return;
            }
            if (pendingConfirmYes != null)
            {
                return;
            }
            SaveData data = SaveSystem.PeekCrashSave();
            ShowConfirm("Load the crash save?\n"
                + SlotDetailLine(data)
                + "\n\nUnsaved progress will be lost.",
                "LOAD", "CANCEL",
                () => LoadCrashSave(),
                null);
        }

        /// <summary>Build #523: export the crash save — external
        /// folder when chosen (overwrite confirmed), otherwise the
        /// internal SaveExports folder, exactly like a slot.</summary>
        private void ExportCrashSave()
        {
            if (!SaveSystem.HasCrashSave())
            {
                statusText.text = "No crash save yet \u2014 nothing to export.";
                return;
            }
            if (ExternalFolderIO.FolderReady)
            {
                string name = SaveSystem.CrashSaveFileName;
                if (ExternalFolderIO.Exists(
                    ExternalFolderIO.SavesSubFolder, name))
                {
                    ShowConfirm(name + " already exists in "
                        + ExternalFolderIO.FolderDisplayName
                        + "/Groundfire/Saves. Overwrite it?",
                        "OVERWRITE", "CANCEL",
                        () => DoExportCrashSaveExternal(true),
                        () => { statusText.text = "Export cancelled."; });
                    return;
                }
                DoExportCrashSaveExternal(false);
                return;
            }
            string exportedName;
            if (!SaveSystem.ExportCrashSaveToFolder(out exportedName))
            {
                statusText.text = "No crash save yet \u2014 nothing to export.";
                return;
            }
            SetExportMode(false);
            statusText.text = "Exported " + exportedName + " to SaveExports.";
            ShowHudToast("Exported " + exportedName + ".");
        }

        private void DoExportCrashSaveExternal(bool overwrite)
        {
            string message;
            bool ok = ExternalFolderIO.ExportCrashSave(
                overwrite, out message);
            if (ok)
            {
                SetExportMode(false);
                ShowHudToast(message);
            }
            statusText.text = message;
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
            // 2026-12-07 (build 220, Jesse): no onClick — the row
            // lives in a ScrollRect and a tap that drifts scrolls
            // the list, so the click never fires. Tapped through
            // SlotRowTapHandler below; the Button keeps its
            // pressed-state visuals only. The click SFX plays from
            // the tap, once per tap, never on a scroll.
            LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
            rowSize.minHeight = 64f;
            rowSize.flexibleWidth = 1f;

            string title = "SLOT " + slot;
            // Build #501 (Jesse): the bundled maxed save seeded
            // into slot 15 names itself on the LOAD screen.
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

            SlotRowTapHandler tapHandler =
                rowGO.AddComponent<SlotRowTapHandler>();
            tapHandler.tapMaxMovementPx = TapThresholdPx();
            tapHandler.onTap = () =>
            {
                AudioManager.PlayClick();
                OnSlotClicked(capturedSlot, occupied);
            };
        }

        private void OnSlotClicked(int slot, bool occupied)
        {
            if (currentMode == Mode.Load)
            {
                if (exportMode)
                {
                    // Export mode: the row is a pick, not a load.
                    ExportSlot(slot);
                    return;
                }
                if (!occupied)
                {
                    statusText.text = "Slot " + slot + " is empty.";
                    return;
                }
                // 2026-12-15 (Jesse): confirm before loading —
                // the row tap alone never loads, so a stray tap
                // cannot throw away unsaved progress. Cancel
                // changes nothing. (Export mode above is a pick,
                // not a load, and stays confirm-free.)
                if (pendingConfirmYes != null)
                {
                    return;
                }
                SaveData loadData = SaveSystem.PeekSlot(slot);
                int loadSlot = slot;
                ShowConfirm("Load slot " + slot + "?\n"
                    + SlotDetailLine(loadData)
                    + "\n\nUnsaved progress will be lost.",
                    "LOAD", "CANCEL",
                    () => LoadSlot(loadSlot),
                    null);
                return;
            }
            // New Game mode.
            if (!occupied)
            {
                StartNewGameInSlot(slot);
                return;
            }
            // Occupied: ask for overwrite confirmation first.
            SaveData data = SaveSystem.PeekSlot(slot);
            int capturedSlot = slot;
            ShowConfirm("Slot " + slot + " already has a save:\n"
                + SlotDetailLine(data)
                + "\n\nOverwrite it with a new game?",
                "OVERWRITE", "CANCEL",
                () => StartNewGameInSlot(capturedSlot),
                null);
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
            bool wasGarage = returnToGarage;
            bool garageClosed = false;
            yield return LoadingScreen.Run(() =>
            {
                GameManager gameManager = GameManager.Instance;
                // Build #369: a hangar load closes the old hangar
                // cleanly BEFORE the save applies (only once the
                // slot is known readable), so the loaded state —
                // docked saves re-open their own hangar — never
                // fights the old visit's UI/HUD/hangar view.
                if (wasGarage && SaveSystem.PeekSlot(slot) != null
                    && GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                {
                    GarageUI.Instance.CloseGarageForLoad();
                    garageClosed = true;
                }
                loaded = gameManager != null && gameManager.LoadGameFromSlot(slot);
            }, "Loading save…");
            if (!loaded)
            {
                if (garageClosed)
                {
                    returnToGarage = false;
                }
                statusText.text = "Slot " + slot + " could not be loaded — the save may be corrupt.";
                yield break;
            }
            bool wasPause = returnToPause;
            returnToPause = false;
            returnToGarage = false;
            if (slotCanvas != null)
            {
                slotCanvas.sortingOrder = 70;
            }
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
            else if (!wasGarage && MainMenuUI.IsCreated)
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
            bool wasGarage = returnToGarage;
            bool garageClosed = false;
            yield return LoadingScreen.Run(() =>
            {
                GameManager gameManager = GameManager.Instance;
                // Build #369: same hangar close as the slot load
                // above, once the autosave is known readable.
                if (wasGarage && SaveSystem.PeekAutosave() != null
                    && GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                {
                    GarageUI.Instance.CloseGarageForLoad();
                    garageClosed = true;
                }
                loaded = gameManager != null && gameManager.LoadGameFromAutosave();
            }, "Loading autosave…");
            if (!loaded)
            {
                if (garageClosed)
                {
                    returnToGarage = false;
                }
                statusText.text = "The autosave could not be loaded — it may be corrupt.";
                yield break;
            }
            bool wasPause = returnToPause;
            returnToPause = false;
            returnToGarage = false;
            if (slotCanvas != null)
            {
                slotCanvas.sortingOrder = 70;
            }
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
            else if (!wasGarage && MainMenuUI.IsCreated)
            {
                MainMenuUI.Instance.Hide();
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Loaded autosave.", 3f);
            }
        }

        /// <summary>Build #523 (Jesse): loads the crash save
        /// behind the loading screen, mirroring the autosave load
        /// (hangar close first when opened from a hangar).</summary>
        private void LoadCrashSave()
        {
            StartCoroutine(LoadCrashSaveWithLoading());
        }

        private IEnumerator LoadCrashSaveWithLoading()
        {
            bool loaded = false;
            bool wasGarage = returnToGarage;
            bool garageClosed = false;
            yield return LoadingScreen.Run(() =>
            {
                GameManager gameManager = GameManager.Instance;
                if (wasGarage && SaveSystem.PeekCrashSave() != null
                    && GarageUI.Instance != null && GarageUI.Instance.IsOpen)
                {
                    GarageUI.Instance.CloseGarageForLoad();
                    garageClosed = true;
                }
                loaded = gameManager != null && gameManager.LoadGameFromCrashSave();
            }, "Loading crash save\u2026");
            if (!loaded)
            {
                if (garageClosed)
                {
                    returnToGarage = false;
                }
                statusText.text = "The crash save could not be loaded \u2014 it may be corrupt.";
                yield break;
            }
            bool wasPause = returnToPause;
            returnToPause = false;
            returnToGarage = false;
            if (slotCanvas != null)
            {
                slotCanvas.sortingOrder = 70;
            }
            IsShowing = false;
            SetVisible(false);
            if (wasPause)
            {
                Time.timeScale = 1f;
                AudioManager.ResumeMusic();
                if (MobileControls.IsCreated)
                {
                    MobileControls.Instance.SetVisible(InputProvider.UsingTouch);
                }
            }
            else if (!wasGarage && MainMenuUI.IsCreated)
            {
                MainMenuUI.Instance.Hide();
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Loaded crash save.", 3f);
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

        // ---------- two-button confirm (shared) ----------
        //
        // One confirm box, caller-supplied labels and actions.
        // New Game overwrite is one caller; save import is the
        // other (one confirm into an empty slot, two in sequence
        // into an occupied one). Either action may be null — the
        // box just closes. The Yes action runs AFTER the box hides,
        // so a Yes that opens a second confirm (the occupied-slot
        // double confirm) never stacks two boxes.

        private void ShowConfirm(string text, string yesLabel, string noLabel, Action onYes, Action onNo)
        {
            pendingConfirmYes = onYes;
            pendingConfirmNo = onNo;
            confirmText.text = text;
            if (confirmYesLabel != null)
            {
                confirmYesLabel.text = yesLabel;
            }
            if (confirmNoLabel != null)
            {
                confirmNoLabel.text = noLabel;
            }
            confirmObj.SetActive(true);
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

        // ---------- save export (2026-12-01, Jesse) ----------

        private void OnExportButtonClicked()
        {
            if (currentMode != Mode.Load)
            {
                return;
            }
            if (exportMode)
            {
                // Second tap cancels export mode.
                SetExportMode(false);
                statusText.text = "Tap a save to load it.";
                return;
            }
            SetExportMode(true);
            statusText.text = "Tap an occupied slot or the crash save to export it. Tap EXPORT again to cancel.";
        }

        private void SetExportMode(bool on)
        {
            exportMode = on;
            if (exportButtonLabel != null)
            {
                exportButtonLabel.text = on ? "CANCEL EXPORT" : "EXPORT";
            }
        }

        private void ExportSlot(int slot)
        {
            // Build #480 (Jesse): with an external folder chosen,
            // EXPORT writes there (Groundfire/Saves), confirming
            // before overwriting; without one, the original
            // SaveExports folder is used exactly as before.
            if (ExternalFolderIO.FolderReady)
            {
                string name = SaveSystem.FileNameForSlot(slot);
                if (SaveSystem.PeekSlot(slot) == null)
                {
                    statusText.text = "Slot " + slot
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
                        () => { statusText.text = "Export cancelled."; });
                    return;
                }
                DoExportSlotExternal(slot, false);
                return;
            }
            string exportedName;
            if (!SaveSystem.ExportSlotToFolder(slot, out exportedName))
            {
                statusText.text = "Slot " + slot + " is empty — nothing to export.";
                return;
            }
            SetExportMode(false);
            statusText.text = "Exported " + exportedName + " to SaveExports.";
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
            statusText.text = message;
        }

        // ---------- external folder (build #480, Jesse) ----------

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
            statusText.text = "Opening the folder picker…";
            ExternalFolderIO.PickFolder(delegate (bool ok, string msg)
            {
                statusText.text = ok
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
                statusText.text = "Choose an external folder first.";
                return;
            }
            System.Collections.Generic.List<string> conflicts;
            string message;
            ExternalFolderIO.ExportAllSaves(false, out conflicts,
                out message);
            if (conflicts.Count > 0)
            {
                ShowConfirm(conflicts.Count + " save file(s) already exist in "
                    + ExternalFolderIO.FolderDisplayName
                    + "/Groundfire/Saves:\n" + string.Join(", ", conflicts)
                    + "\n\nOverwrite them?",
                    "OVERWRITE", "CANCEL",
                    () =>
                    {
                        System.Collections.Generic.List<string> again;
                        string done;
                        ExternalFolderIO.ExportAllSaves(true, out again,
                            out done);
                        statusText.text = done;
                        ShowHudToast(done);
                    },
                    () => { statusText.text = message
                        + " Existing files kept."; });
                return;
            }
            statusText.text = message;
            ShowHudToast(message);
        }

        private void OnImportFolderClicked()
        {
            // Build #504 (Jesse): no folder chosen yet — open the
            // system folder picker right here, then list the saves
            // in it automatically once a folder is picked.
            if (!ExternalFolderIO.FolderReady)
            {
                statusText.text = "Pick the folder your save is in\u2026";
                ExternalFolderIO.PickFolder(delegate (bool ok, string msg)
                {
                    RefreshExportPathText();
                    if (ok)
                    {
                        OnImportFolderClicked();
                    }
                    else
                    {
                        statusText.text = msg;
                    }
                });
                return;
            }
            SetExportMode(false);
            System.Collections.Generic.List<ExternalFolderIO.Entry> entries =
                ExternalFolderIO.ListImportableSaves();
            if (entries.Count == 0)
            {
                statusText.text = "No save files found in "
                    + ExternalFolderIO.FolderDisplayName
                    + " or its Groundfire/Saves folder.";
                return;
            }
            if (importHintText != null)
            {
                importHintText.text = "Files in "
                    + ExternalFolderIO.FolderDisplayName
                    + " (and its Groundfire/Saves folder)"
                    + " — tap one to import it.";
            }
            RebuildExternalImportRows(entries);
            importObj.SetActive(true);
        }

        private void RebuildExternalImportRows(
            System.Collections.Generic.List<ExternalFolderIO.Entry> entries)
        {
            string[] names = new string[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                names[i] = (string.IsNullOrEmpty(entries[i].SubFolder)
                    ? "" : entries[i].SubFolder + "/") + entries[i].Name;
            }
            // v588 (Jesse): pass the external entries straight
            // into the row builder. The old rebind loop walked
            // transform children right after RebuildImportRows
            // Destroy()ed the previous rows — Destroy is
            // deferred, so it rebound the dying rows and the
            // new rows kept the internal SaveExports handler,
            // importing from the internal folder instead of
            // the chosen external folder.
            RebuildImportRows(names, entries);
        }

        private void OnExternalImportFilePicked(ExternalFolderIO.Entry entry)
        {
            HideImportPanel();
            string error;
            string json = ExternalFolderIO.ReadValidatedSave(entry, out error);
            if (string.IsNullOrEmpty(json))
            {
                statusText.text = "Not imported — " + error + ".";
                return;
            }
            pendingImportFileName = entry.Name;
            pendingImportJson = json;
            // Build #523 (Jesse): groundfire_save_crash.json
            // imports straight into the crash-save slot.
            if (SaveSystem.IsCrashSaveFileName(entry.Name))
            {
                OnImportCrashSavePicked();
                return;
            }
            // Build #504 (Jesse): groundfire_save_slot14/15.json
            // imports straight into the slot it names (the usual
            // overwrite confirmations still apply).
            int namedSlot = ExternalFolderIO.SlotFromSaveFileName(entry.Name);
            if (namedSlot > 0)
            {
                OnImportTargetPicked(namedSlot);
                return;
            }
            SaveSlotPicker.Instance.ShowPickSlot(OnImportTargetPicked);
        }

        // ---------- save import (2026-12-01, Jesse) ----------

        private void OnImportButtonClicked()
        {
            if (currentMode != Mode.Load)
            {
                return;
            }
            SetExportMode(false);
            string[] files = SaveSystem.ListExportFiles();
            if (files == null || files.Length == 0)
            {
                statusText.text = "No exported saves found — export a save first.";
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

        private void HideImportPanel()
        {
            if (importObj != null)
            {
                importObj.SetActive(false);
            }
        }

        /// <summary>Import file rows; entries null = internal
        /// SaveExports files, otherwise the chosen external
        /// folder's entries in the same order (v588).</summary>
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
                    entries != null && i < entries.Count
                        ? entries[i] : null;
                GameObject rowGO = new GameObject("ImportFileRow", typeof(RectTransform));
                rowGO.transform.SetParent(importContentObj.transform, false);
                Image rowImage = rowGO.AddComponent<Image>();
                rowImage.color = rowColor;
                Button button = rowGO.AddComponent<Button>();
                ColorBlock colors = button.colors;
                colors.normalColor = rowColor;
                colors.highlightedColor = new Color(0.26f, 0.28f, 0.33f, 1.0f);
                colors.pressedColor = new Color(0.10f, 0.11f, 0.13f, 1.0f);
                button.colors = colors;
                // 2026-12-07 (build 220, Jesse): no onClick — the
                // rows live in a ScrollRect and a tap that drifts
                // scrolls the list, so the click never fires.
                // Tapped through SlotRowTapHandler below; the
                // Button keeps its pressed-state visuals only.
                // The click SFX plays from the tap, once per tap,
                // never on a scroll.
                LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
                rowSize.minHeight = 56f;
                rowSize.flexibleWidth = 1f;

                Text fileText = CreateText(rowGO.transform, captured, 18, textColor, TextAnchor.MiddleLeft);
                RectTransform fileRect = fileText.rectTransform;
                fileRect.anchorMin = Vector2.zero;
                fileRect.anchorMax = Vector2.one;
                fileRect.offsetMin = new Vector2(14f, 0f);
                fileRect.offsetMax = new Vector2(-14f, 0f);

                SlotRowTapHandler tapHandler =
                    rowGO.AddComponent<SlotRowTapHandler>();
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

        /// <summary>
        /// A file was picked. It is validated BEFORE anything is
        /// written and before the target slot is even asked for, so
        /// a bad file can never reach a slot — or waste the player
        /// on confirmations for a file that will be rejected.
        /// </summary>
        private void OnImportFilePicked(string fileName)
        {
            HideImportPanel();
            string json = null;
            try
            {
                json = File.ReadAllText(SaveSystem.ExportFolderPath + "/" + fileName);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveSlotUI] Could not read import file: " + e.Message);
            }
            SaveData data;
            if (string.IsNullOrEmpty(json) || !SaveSystem.TryValidateSaveJson(json, out data))
            {
                statusText.text = "Not a valid Groundfire save — " + fileName + " was not imported.";
                return;
            }
            pendingImportFileName = fileName;
            pendingImportJson = json;
            // Build #523 (Jesse): groundfire_save_crash.json
            // imports straight into the crash-save slot.
            if (SaveSystem.IsCrashSaveFileName(fileName))
            {
                OnImportCrashSavePicked();
                return;
            }
            SaveSlotPicker.Instance.ShowPickSlot(OnImportTargetPicked);
        }

        /// <summary>Build #523 (Jesse): a crash-save file was
        /// picked — confirm (twice when a crash save already
        /// exists, like an occupied slot), then write it into
        /// the crash-save slot. Active slot unchanged.</summary>
        private void OnImportCrashSavePicked()
        {
            string fileName = pendingImportFileName;
            if (string.IsNullOrEmpty(fileName)
                || string.IsNullOrEmpty(pendingImportJson))
            {
                return;
            }
            SaveData existing = SaveSystem.PeekCrashSave();
            if (existing == null)
            {
                ShowConfirm("Import " + fileName + " into the crash save?",
                    "YES", "NO",
                    () => DoImportCrashSave(),
                    ClearPendingImport);
                return;
            }
            ShowConfirm("The crash save already holds:\n"
                + SlotDetailLine(existing)
                + "\n\nImporting will OVERWRITE it.",
                "YES", "NO",
                () => ShowConfirm("Are you sure? The existing crash save "
                    + "will be permanently replaced and cannot be recovered.",
                    "YES", "NO",
                    () => DoImportCrashSave(),
                    ClearPendingImport),
                ClearPendingImport);
        }

        private void DoImportCrashSave()
        {
            string fileName = pendingImportFileName;
            string json = pendingImportJson;
            ClearPendingImport();
            if (string.IsNullOrEmpty(json)
                || !SaveSystem.ImportCrashSave(json))
            {
                statusText.text = "Import failed \u2014 the file could not be written.";
                return;
            }
            RebuildRows();
            statusText.text = "Imported " + fileName + " into the crash save.";
            ShowHudToast("Imported " + fileName + " into the crash save.");
        }

        /// <summary>
        /// The target slot was picked (CLOSE on the picker cancels
        /// with no callback, so reaching here always means a slot
        /// was chosen). Empty slot: one confirmation. Occupied
        /// slot: DOUBLE confirmation, in sequence — the import
        /// proceeds only if the player taps Yes on BOTH. Any No
        /// cancels cleanly and nothing is written.
        /// </summary>
        private void OnImportTargetPicked(int slot)
        {
            string fileName = pendingImportFileName;
            if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(pendingImportJson))
            {
                return;
            }
            SaveData existing = SaveSystem.PeekSlot(slot);
            if (existing == null)
            {
                ShowConfirm("Import " + fileName + " into slot " + slot + "?",
                    "YES", "NO",
                    () => DoImport(slot),
                    ClearPendingImport);
                return;
            }
            ShowConfirm("Slot " + slot + " already has a save:\n"
                + SlotDetailLine(existing)
                + "\n\nImporting will OVERWRITE it.",
                "YES", "NO",
                () => ShowConfirm("Are you sure? The existing save in slot " + slot
                    + " will be permanently replaced and cannot be recovered.",
                    "YES", "NO",
                    () => DoImport(slot),
                    ClearPendingImport),
                ClearPendingImport);
        }

        private void DoImport(int slot)
        {
            string fileName = pendingImportFileName;
            string json = pendingImportJson;
            ClearPendingImport();
            if (string.IsNullOrEmpty(json) || !SaveSystem.ImportSaveToSlot(json, slot))
            {
                statusText.text = "Import failed — the file could not be written.";
                return;
            }
            // Same semantics as SaveGameToSlot: the imported slot
            // becomes the active slot, so later saves follow it.
            SaveSystem.SetActiveSlot(slot);
            RebuildRows();
            statusText.text = "Imported " + fileName + " into slot " + slot + ".";
            ShowHudToast("Imported " + fileName + " into slot " + slot + ".");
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
            string line = vehicle + "  •  " + data.credits + " cr  •  " + LocationNameForSave(data) + "  •  " + story;
            string saved = FormatSavedTime(data.lastSavedUtc);
            if (!string.IsNullOrEmpty(saved))
            {
                line += "  •  Saved " + saved;
            }
            return line;
        }

        /// <summary>Build #391 (Jesse — load saved game): where a
        /// save was made, in words. A space-station dock twins the
        /// slot-0 ground town (EarthDusthaven), so the raw enum read
        /// as a ground town and the correct space restore looked
        /// wrong. Docked + in space = "<World> Station"; otherwise
        /// the town enum spaced out. Display only — the save format
        /// is unchanged.</summary>
        private static string LocationNameForSave(SaveData data)
        {
            if (data.dockedInHangar && data.isInSpace)
            {
                switch (data.currentWorld)
                {
                    case WorldId.Terran: return "Space Station";
                    case WorldId.Vossk: return "N'arrki";
                    case WorldId.Void: return "Zhar'vox";
                    case WorldId.Mars: return "Lowell";
                    case WorldId.Kaamo: return "Kaamo Club";
                    case WorldId.Water: return "Aqua";
                    case WorldId.Pirate:
                    case WorldId.Pirate2: return "Pirate Outpost";
                    default:
                        return GalaxyTravel.DisplayName(data.currentWorld) + " Station";
                }
            }
            if (data.isInSpace)
            {
                return GalaxyTravel.DisplayName(data.currentWorld) + " space";
            }
            string raw = data.currentTown.ToString();
            System.Text.StringBuilder spaced = new System.Text.StringBuilder(raw.Length + 4);
            for (int i = 0; i < raw.Length; i++)
            {
                if (i > 0 && char.IsUpper(raw[i]) && char.IsLower(raw[i - 1]))
                {
                    spaced.Append(' ');
                }
                spaced.Append(raw[i]);
            }
            return spaced.ToString();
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
            slotCanvas = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the main menu (60), below the garage (100).
            // Build #369: a hangar LOAD raises this to 125 in Show.
            canvas.sortingOrder = 70;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasScaler = scaler;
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

            BuildFooterRow(mainGO.transform);
            BuildExternalFooterRow(mainGO.transform);

            statusText = CreateText(mainGO.transform, string.Empty, 18,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleCenter);
            LayoutElement statusSize = statusText.gameObject.AddComponent<LayoutElement>();
            statusSize.minHeight = 26f;
            statusSize.flexibleWidth = 1f;

            // 2026-12-01 (Jesse): where the exported files live, so
            // the player can find them in a file manager. Load mode
            // only (hidden in New Game mode, like the footer row).
            exportPathText = CreateText(mainGO.transform,
                "Exports: " + SaveSystem.ExportFolderDisplayPath, 15,
                mutedColor, TextAnchor.MiddleCenter);
            LayoutElement pathSize = exportPathText.gameObject.AddComponent<LayoutElement>();
            pathSize.minHeight = 22f;
            pathSize.flexibleWidth = 1f;

            BuildConfirmPanel();
            BuildImportPanel();
        }

        /// <summary>
        /// IMPORT / EXPORT row under the slot list (Load mode only).
        /// Same button style as the rest of the screen.
        /// </summary>
        private void BuildFooterRow(Transform parent)
        {
            footerObj = new GameObject("ImportExportRow", typeof(RectTransform));
            footerObj.transform.SetParent(parent, false);
            HorizontalLayoutGroup footerLayout = footerObj.AddComponent<HorizontalLayoutGroup>();
            footerLayout.spacing = 12f;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = true;
            footerLayout.childForceExpandHeight = false;
            LayoutElement footerSize = footerObj.AddComponent<LayoutElement>();
            footerSize.minHeight = 56f;
            footerSize.flexibleWidth = 1f;

            Button importButton = CreateButton(footerObj.transform, "IMPORT", 20, buttonNormal, OnImportButtonClicked);
            LayoutElement importSize = importButton.gameObject.AddComponent<LayoutElement>();
            importSize.flexibleWidth = 1f;
            importSize.minHeight = 56f;

            exportButton = CreateButton(footerObj.transform, "EXPORT", 20, buttonNormal, OnExportButtonClicked);
            exportButtonLabel = exportButton.GetComponentInChildren<Text>();
            LayoutElement exportSize = exportButton.gameObject.AddComponent<LayoutElement>();
            exportSize.flexibleWidth = 1f;
            exportSize.minHeight = 56f;
        }

        /// <summary>
        /// Build #480 (Jesse): CHOOSE FOLDER / EXPORT ALL /
        /// IMPORT FOLDER row under IMPORT/EXPORT (Load mode only).
        /// Flexible widths share the row — no button covers another.
        /// </summary>
        private void BuildExternalFooterRow(Transform parent)
        {
            externalFooterObj = new GameObject(
                "ExternalFolderRow", typeof(RectTransform));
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
            AddYellowScrollbar(scrollGO, scroll, viewportRect);
        }

        /// <summary>
        /// 2026-12-15 (Jesse): the yellow scrollbar on the save
        /// and load screens — same gold thumb on a dark track as
        /// the DEST/Khador pickers (MobileControls), always
        /// visible, draggable by touch. The viewport gives up a
        /// 34 px strip on its right so the bar sits beside the
        /// rows, never over a row or any button (CLOSE above,
        /// IMPORT/EXPORT below are outside the scroll area).
        /// Shared with SaveSlotPicker so both screens match.
        /// </summary>
        public static void AddYellowScrollbar(GameObject scrollGO, ScrollRect scroll, RectTransform viewportRect)
        {
            viewportRect.offsetMax = new Vector2(-34f, 0f);

            GameObject barGO = new GameObject("YellowScrollbar",
                typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            barGO.transform.SetParent(scrollGO.transform, false);
            RectTransform barRect = barGO.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(1f, 0.5f);
            barRect.offsetMin = new Vector2(-28f, 0f);
            barRect.offsetMax = new Vector2(-4f, 0f);
            Image trackImage = barGO.GetComponent<Image>();
            trackImage.color = new Color(0.16f, 0.18f, 0.24f, 0.90f);
            Scrollbar scrollbar = barGO.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            GameObject slidingGO = new GameObject("Sliding Area", typeof(RectTransform));
            slidingGO.transform.SetParent(barGO.transform, false);
            RectTransform slidingRect = slidingGO.GetComponent<RectTransform>();
            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;
            slidingRect.offsetMin = Vector2.zero;
            slidingRect.offsetMax = Vector2.zero;

            GameObject handleGO = new GameObject("Handle",
                typeof(RectTransform), typeof(Image));
            handleGO.transform.SetParent(slidingGO.transform, false);
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            Image handleImage = handleGO.GetComponent<Image>();
            handleImage.color = new Color(0.85f, 0.68f, 0.25f, 1f);
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            ColorBlock colors = scrollbar.colors;
            colors.normalColor = new Color(0.85f, 0.68f, 0.25f, 1f);
            colors.highlightedColor = new Color(0.95f, 0.78f, 0.35f, 1f);
            colors.pressedColor = new Color(0.85f, 0.55f, 0.10f, 0.90f);
            colors.disabledColor = new Color(0.40f, 0.42f, 0.48f, 0.80f);
            scrollbar.colors = colors;

            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 0f;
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
            // 620x300 (was 560x260): the import overwrite confirm
            // carries a full detail line plus the warning, and the
            // text must not truncate.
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

            // Labels are re-written per use by ShowConfirm (the
            // buttons say OVERWRITE/CANCEL for New Game, YES/NO for
            // import), so both handlers are the shared generic pair.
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

        /// <summary>
        /// Import file list: a centred box over a full-screen dim,
        /// same pattern as the confirm box. Rows are the .json files
        /// in the export folder; tap one to pick it. The panel is
        /// only ever opened when the folder is non-empty.
        /// </summary>
        private void BuildImportPanel()
        {
            importObj = new GameObject("ImportPanel", typeof(RectTransform));
            importObj.transform.SetParent(canvasObj.transform, false);
            RectTransform importRect = importObj.GetComponent<RectTransform>();
            importRect.anchorMin = Vector2.zero;
            importRect.anchorMax = Vector2.one;
            importRect.offsetMin = Vector2.zero;
            importRect.offsetMax = Vector2.zero;
            Image importDim = importObj.AddComponent<Image>();
            importDim.color = new Color(0f, 0f, 0f, 0.60f);

            GameObject panelGO = CreatePanel(importObj.transform, panelColor, "ImportBox");
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(640f, 440f);
            VerticalLayoutGroup panelLayout = panelGO.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 10f;
            panelLayout.padding = new RectOffset(16, 16, 16, 16);
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            Text titleText = CreateText(panelGO.transform, "IMPORT SAVE — CHOOSE FILE", 24, goldColor, TextAnchor.MiddleCenter);
            LayoutElement titleSize = titleText.gameObject.AddComponent<LayoutElement>();
            titleSize.minHeight = 34f;
            titleSize.flexibleWidth = 1f;

            importHintText = CreateText(panelGO.transform, "Files in SaveExports — tap one to import it.", 17, mutedColor, TextAnchor.MiddleCenter);
            LayoutElement hintSize = importHintText.gameObject.AddComponent<LayoutElement>();
            hintSize.minHeight = 24f;
            hintSize.flexibleWidth = 1f;

            GameObject scrollGO = new GameObject("ImportScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(panelGO.transform, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 120f;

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

            importContentObj = new GameObject("Content", typeof(RectTransform));
            importContentObj.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = importContentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = importContentObj.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = importContentObj.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            AddYellowScrollbar(scrollGO, scroll, viewportRect);

            Button closeButton = CreateButton(panelGO.transform, "CLOSE", 20, buttonNormal, HideImportPanel);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minHeight = 56f;
            closeSize.flexibleWidth = 1f;

            importObj.SetActive(false);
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

        /// <summary>
        /// 2026-12-07 (build 220, Jesse): the tap handler for the
        /// slot, autosave and import-file rows — the same pattern
        /// build 203 put in SaveSlotPicker.cs, copied here so the
        /// load-screen rows do not depend on that private nested
        /// class. A thumb tap drifts a few pixels; a scroll moves
        /// far more. Pointer-up is always delivered to the object
        /// that took pointer-down, so this records the down
        /// position and fires on up whenever the finger barely
        /// moved — a tap, not a scroll — however far the list
        /// glided underneath. A real scroll (finger moved past
        /// the threshold) fires nothing. The threshold is 24 UI
        /// px times the canvas scale factor (see TapThresholdPx),
        /// set on the handler when the row is built; the 24f
        /// default keeps the behaviour at reference resolution.
        /// </summary>
        private class SlotRowTapHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action onTap;
            private Vector2 downPosition;
            private bool down;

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
