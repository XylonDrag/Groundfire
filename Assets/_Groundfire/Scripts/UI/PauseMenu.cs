using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Pause menu (W4, DESIGN.md §8). Singleton, builds its menu IN CODE:
    /// Resume / Save / Load / Mods / Main Menu / Quit, plus (2026-11-29) an
    /// "Invert pitch" toggle for the fly controls.
    ///
    /// 2026-11-29 (save slots): LOAD opens the SaveSlotUI slot-select
    /// screen (15 slots) instead of loading the active slot directly.
    /// 2026-12-01 (Jesse): SAVE opens the shared SaveSlotPicker
    /// (the same 15-slot chooser as the hangar) instead of silently
    /// saving to the active slot; the pause menu stays open after.
    ///
    /// 2026-11-29 (Jesse: "Let the user activate different mods at
    /// anytime in the game"): MODS opens the ModBrowserUI over this
    /// menu — the game stays paused and CLOSE reveals this menu again.
    /// Equipping a mod switches the vehicle in place (GameManager
    /// .SetCurrentModVehicle respawns at the current position/yaw —
    /// no teleport to a garage), and it works repeatedly.
    ///
    /// Opens on InputProvider.PausePressed — the single flag fed by the
    /// touch PAUSE button and, in the editor only, Esc (DESIGN.md §11:
    /// the keyboard path in InputProvider is #if UNITY_EDITOR). This class
    /// never reads Input directly. While open, Time.timeScale = 0 (world
    /// paused, UI live). Save/Load delegate to GameManager.
    /// MobileControls is hidden while paused and restored on resume.
    ///
    /// Build #433 (Jesse, pause-menu screenshot): DOCKED VEHICLES
    /// MAP — an eleventh button below OPTIONS opening a modal
    /// list over this menu of every vehicle the player has left
    /// docked anywhere, with its location, subcategorised like
    /// the hangar vehicle list (VehicleOrigin.FilterCategories).
    /// The game stays paused while it is open (IsOpen stays true,
    /// timeScale stays 0); BACK or the pause key returns here.
    /// Rows are list-only — no teleport, no switch.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        private static PauseMenu instance;
        public static PauseMenu Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("PauseMenu");
                    instance = go.AddComponent<PauseMenu>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>Creates the singleton if the scene did not (HUD calls this at boot).</summary>
        public static void EnsureExists()
        {
            PauseMenu menu = Instance;
        }

        public bool IsOpen { get; private set; }

        // 2026-11-29 (Jesse): "Invert pitch" option — when on, push
        // stick up = descend, pull down = climb while flying. No
        // options screen exists in the game, so the toggle lives here
        // in the pause menu. Persisted in PlayerPrefs (the game's
        // settings pattern — SaveSystem uses PlayerPrefs for its
        // hasSave flag). Default off. Read by VehicleController's
        // fly-pitch mapping; ground driving is untouched.
        public const string InvertPitchKey = "invertPitch";
        public static bool InvertPitch
        {
            get { return PlayerPrefs.GetInt(InvertPitchKey, 0) == 1; }
        }
        public static void SetInvertPitch(bool inverted)
        {
            PlayerPrefs.SetInt(InvertPitchKey, inverted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private GameObject canvasObj;
        private GameObject quitConfirmObj;
        // Build #433 (Jesse): Docked Vehicles Map overlay.
        private GameObject mainMenuConfirmObj;
        private GameObject dockedMapObj;
        // Build #522 (Jesse): mission changer overlay.
        private GameObject missionChangerObj;
        private Transform missionChangerContent;
        private Text missionChangerSubtitle;
        private Button missionReturnButton;
        private Transform dockedMapContent;
        private ScrollRect dockedMapScroll;
        private Text dockedMapSubtitle;
        private readonly List<Button> dockedChipButtons = new List<Button>();
        private readonly List<VehicleOrigin.OriginCategory> dockedChipCategories =
            new List<VehicleOrigin.OriginCategory>();
        private VehicleOrigin.OriginCategory selectedDockedCategory =
            VehicleOrigin.OriginCategory.All;
        private Text statusText;
        private Text standingsText;
        private Text invertPitchLabel;
        private Text dayNightLabel;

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

        private void Update()
        {
            if (InputProvider.PausePressed)
            {
                // 2026-12-18 (build #404): while the quit
                // confirmation is up, the pause key cancels the
                // box only — it must not unpause underneath it.
                if (quitConfirmObj != null && quitConfirmObj.activeSelf)
                {
                    OnQuitCancelled();
                    return;
                }
                // Build #433 (Jesse): same for the main-menu
                // confirmation — the pause key cancels the box
                // only, the game stays paused underneath it.
                if (mainMenuConfirmObj != null && mainMenuConfirmObj.activeSelf)
                {
                    OnMainMenuCancelled();
                    return;
                }
                // Build #433 (Jesse): while the Docked Vehicles
                // Map is up, the pause key closes the map only —
                // it must not unpause underneath it. BACK is the
                // other way back to this menu.
                if (dockedMapObj != null && dockedMapObj.activeSelf)
                {
                    CloseDockedVehiclesMap();
                    return;
                }
                if (missionChangerObj != null && missionChangerObj.activeSelf)
                {
                    CloseMissionChanger();
                    return;
                }
                // Never pause over a dialogue or the main menu.
                if (DialogueUI.IsDialogueOpen)
                {
                    return;
                }
                // Never pause over a photo session — BACK is the way
                // out of that (2026-11-30).
                if (PhotoMode.IsPhotoModeActive)
                {
                    return;
                }
                if (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
                {
                    return;
                }
                // While the mod browser is open over this menu, the
                // pause key must not unpause underneath it — CLOSE is
                // the way back to this menu.
                if (ModBrowserUI.IsCreated && ModBrowserUI.Instance.IsShowing)
                {
                    return;
                }
                // Same for the save slot picker over this menu — the
                // pause key must not unpause underneath it; CLOSE (or
                // a slot tap) is the way back to this menu.
                if (SaveSlotPicker.IsCreated && SaveSlotPicker.Instance.IsShowing)
                {
                    return;
                }
                // Same for the options panel over this menu — CLOSE
                // is the way back to this menu.
                if (OptionsMenu.IsCreated && OptionsMenu.Instance.IsShowing)
                {
                    return;
                }
                Toggle();
            }
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Hide();
            }
            else
            {
                Show();
            }
        }

        public void Show()
        {
            if (IsOpen)
            {
                return;
            }
            IsOpen = true;
            OnQuitCancelled();
            OnMainMenuCancelled();
            Time.timeScale = 0f;
            // v6: pausing pauses the battle music.
            AudioManager.PauseMusic();
            CloseDockedVehiclesMap();
            CloseMissionChanger();
            RefreshStandingsText();
            SetVisible(true);
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(false);
            }
        }

        public void Hide()
        {
            if (!IsOpen)
            {
                return;
            }
            IsOpen = false;
            OnQuitCancelled();
            OnMainMenuCancelled();
            Time.timeScale = 1f;
            // v6: resuming resumes the battle music.
            AudioManager.ResumeMusic();
            CloseDockedVehiclesMap();
            CloseMissionChanger();
            SetVisible(false);
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(InputProvider.UsingTouch);
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        private void OnResumeClicked()
        {
            Hide();
        }

        private void OnSaveClicked()
        {
            // 2026-12-01 (Jesse): SAVE opens the shared slot picker
            // (the same 15-slot chooser as the hangar) instead of
            // silently saving to the active slot. The game stays
            // paused and this menu stays open behind the picker;
            // OnPauseSavePicked reports the save once a slot is
            // tapped, CLOSE cancels with nothing written.
            SaveSlotPicker.Instance.Show(OnPauseSavePicked);
        }

        private void OnPauseSavePicked(int slot)
        {
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Game saved to slot " + slot + ".", 2f);
            }
            if (statusText != null)
            {
                statusText.text = "Saved to slot " + slot + ".";
            }
        }

        private void OnLoadClicked()
        {
            // 2026-11-29 (save slots): LOAD opens the slot-select
            // screen in Load mode. The pause panel hides but the world
            // stays paused (timeScale left at 0) while the player
            // picks a slot; SaveSlotUI re-shows this menu on close, or
            // resumes the game (timeScale 1) on a successful load.
            IsOpen = false;
            SetVisible(false);
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(false);
            }
            SaveSlotUI.Instance.ShowForLoad(true);
        }

        private void OnModsClicked()
        {
            // 2026-11-29 (Jesse): "Let the user activate different
            // mods at anytime in the game." The browser (sortingOrder
            // 110) opens over this menu (40); the game stays paused
            // (IsOpen stays true, timeScale stays 0) and CLOSE reveals
            // this menu again. Equipping a mod switches the vehicle in
            // place — SetCurrentModVehicle respawns at the current
            // position/yaw, no teleport to a garage — and it works
            // repeatedly (mod A now, pause -> MODS -> mod B later).
            ModBrowserUI.Instance.Show();
        }

        private void OnMainMenuClicked()
        {
            // Build #433 (Jesse: "Confirmation main menu
            // pause"): confirmation box first, mirroring the
            // build #404 quit box — YES goes to the main
            // menu, NO returns here with the game still
            // paused, so an accidental tap cannot drop the
            // session. The game stays paused either way
            // until YES.
            if (mainMenuConfirmObj != null)
            {
                mainMenuConfirmObj.SetActive(true);
                mainMenuConfirmObj.transform.SetAsLastSibling();
            }
        }

        private void OnMainMenuConfirmed()
        {
            // Leave time running again before handing over to the menu.
            // (The Void incursion alert stays off on the main
            // menu — the build #417 gate in MainMenuUI /
            // the incursion system is untouched by this.)
            IsOpen = false;
            OnQuitCancelled();
            OnMainMenuCancelled();
            CloseDockedVehiclesMap();
            CloseMissionChanger();
            Time.timeScale = 1f;
            SetVisible(false);
            MainMenuUI.Instance.Show();
        }

        private void OnMainMenuCancelled()
        {
            if (mainMenuConfirmObj != null)
            {
                mainMenuConfirmObj.SetActive(false);
            }
        }

        private void OnQuitClicked()
        {
            // 2026-12-18 (Jesse, build #404): confirmation box
            // first — YES quits, NO cancels (BuildQuitConfirm).
            // The game stays paused either way until YES.
            if (quitConfirmObj != null)
            {
                quitConfirmObj.SetActive(true);
                quitConfirmObj.transform.SetAsLastSibling();
            }
        }
        // 2026-12-18 (Jesse, build #404): Quit Game confirmation
        // box — modal over this menu: full-screen dim (raycast
        // target, so the buttons underneath cannot be tapped
        // while it is up) + centred panel, "Quit game?" with
        // YES / NO side by side (190x56, 30 px gap, disjoint).
        // Built last in BuildUI so it draws on top; starts
        // hidden, QUIT shows it, YES quits, NO cancels.
        private void BuildQuitConfirm()
        {
            quitConfirmObj = BuildConfirmBox("QuitConfirm", "Quit game?",
                OnQuitConfirmed, OnQuitCancelled);
        }

        // Build #433 (Jesse): main-menu confirmation, same box
        // as quit (BuildConfirmBox) with its own question.
        private void BuildMainMenuConfirm()
        {
            mainMenuConfirmObj = BuildConfirmBox("MainMenuConfirm",
                "Go to main menu?",
                OnMainMenuConfirmed, OnMainMenuCancelled);
        }

        private GameObject BuildConfirmBox(string name, string question,
            UnityEngine.Events.UnityAction onYes,
            UnityEngine.Events.UnityAction onNo)
        {
            GameObject confirmObj = new GameObject(name);
            confirmObj.transform.SetParent(canvasObj.transform, false);
            RectTransform confirmRect = confirmObj.AddComponent<RectTransform>();
            confirmRect.anchorMin = Vector2.zero;
            confirmRect.anchorMax = Vector2.one;
            confirmRect.offsetMin = Vector2.zero;
            confirmRect.offsetMax = Vector2.zero;

            GameObject dim = new GameObject(name + "Dim");
            dim.transform.SetParent(confirmObj.transform, false);
            Image dimImage = dim.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.65f);
            RectTransform dimRect = dim.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject panel = new GameObject(name + "Panel");
            panel.transform.SetParent(confirmObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.08f, 0.10f, 0.98f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(520f, 240f);

            Text questionText = CreateText(panel.transform, name + "Question",
                question, 34,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform questionRect = questionText.rectTransform;
            questionRect.anchorMin = new Vector2(0.5f, 0.5f);
            questionRect.anchorMax = new Vector2(0.5f, 0.5f);
            questionRect.anchoredPosition = new Vector2(0f, 60f);
            questionRect.sizeDelta = new Vector2(440f, 56f);

            Button yesButton = CreateButton(panel.transform, name + "YesButton", "YES", 24);
            RectTransform yesRect = yesButton.GetComponent<RectTransform>();
            yesRect.anchorMin = new Vector2(0.5f, 0.5f);
            yesRect.anchorMax = new Vector2(0.5f, 0.5f);
            yesRect.anchoredPosition = new Vector2(-110f, -55f);
            yesRect.sizeDelta = new Vector2(190f, 56f);
            yesButton.onClick.AddListener(onYes);

            Button noButton = CreateButton(panel.transform, name + "NoButton", "NO", 24);
            RectTransform noRect = noButton.GetComponent<RectTransform>();
            noRect.anchorMin = new Vector2(0.5f, 0.5f);
            noRect.anchorMax = new Vector2(0.5f, 0.5f);
            noRect.anchoredPosition = new Vector2(110f, -55f);
            noRect.sizeDelta = new Vector2(190f, 56f);
            noButton.onClick.AddListener(onNo);

            confirmObj.SetActive(false);
            return confirmObj;
        }

        private void OnQuitConfirmed()
        {
            Application.Quit();
        }

        private void OnQuitCancelled()
        {
            if (quitConfirmObj != null)
            {
                quitConfirmObj.SetActive(false);
            }
        }


        private void OnPhotoModeClicked()
        {
            // Leave the pause menu, then freeze: Hide() restores
            // timeScale and the touch controls; PhotoMode.Enter()
            // immediately re-freezes and hides them again for the
            // photo session (2026-11-30, Jesse).
            Hide();
            PhotoMode.Instance.Enter();
        }

        private void OnOptionsClicked()
        {
            // 2026-12-01 (Jesse): the shared OptionsMenu opens over
            // this menu (sortingOrder 100 > 40); the game stays
            // paused (IsOpen stays true, timeScale stays 0) and
            // CLOSE reveals this menu again — same pattern as the
            // mod browser.
            OptionsMenu.Instance.Show();
        }

        // Build #433 (Jesse): DOCKED VEHICLES MAP — opens the
        // modal docked list over this menu. The game stays
        // paused (IsOpen stays true, timeScale stays 0, music
        // stays paused); BACK or the pause key reveals this
        // menu again. Same pattern as MODS / OPTIONS, except
        // the overlay lives on this canvas, built last so it
        // draws on top, with a full-screen dim that blocks
        // taps to the buttons underneath.
        private void OnDockedVehiclesMapClicked()
        {
            RefreshDockedVehiclesMap();
            if (dockedMapObj != null)
            {
                dockedMapObj.SetActive(true);
                dockedMapObj.transform.SetAsLastSibling();
            }
        }

        private void CloseDockedVehiclesMap()
        {
            if (dockedMapObj != null)
            {
                dockedMapObj.SetActive(false);
            }
        }

        private void OnDockedCategoryClicked(
            VehicleOrigin.OriginCategory category)
        {
            selectedDockedCategory = category;
            RefreshDockedVehiclesMap();
        }

        private void OnMissionChangerClicked()
        {
            RefreshMissionChanger();
            if (missionChangerObj != null)
            {
                missionChangerObj.SetActive(true);
                missionChangerObj.transform.SetAsLastSibling();
            }
        }

        private void CloseMissionChanger()
        {
            if (missionChangerObj != null)
                missionChangerObj.SetActive(false);
        }

        private void OnReplayMissionClicked(int step)
        {
            if (MissionManager.Instance != null
                && MissionManager.Instance.StartReplayMission(step))
            {
                Hide();
            }
            else
            {
                RefreshMissionChanger();
            }
        }

        private void OnReturnToCurrentMissionClicked()
        {
            if (MissionManager.Instance != null)
                MissionManager.Instance.ReturnFromReplay(
                    "Returned to your current mission");
            RefreshMissionChanger();
        }

        private void RefreshMissionChanger()
        {
            MissionManager missions = MissionManager.Instance;
            bool replaying = missions != null && missions.IsReplayingMission;
            int completed = StoryManager.Instance != null
                ? StoryManager.Instance.StoryStep : 0;
            if (missionChangerSubtitle != null)
            {
                missionChangerSubtitle.text = replaying
                    ? "Replaying story mission " + missions.ReplayStoryStep
                        + ". Your current mission state is held safe — "
                        + "return to it any time."
                    : completed == 0
                        ? "No completed story missions yet."
                        : "Replay a completed story mission. Your current "
                            + "missions are held safe while you replay.";
            }
            if (missionReturnButton != null)
                missionReturnButton.interactable = replaying;
            if (missionChangerContent == null) return;
            for (int i = missionChangerContent.childCount - 1; i >= 0; i--)
                Destroy(missionChangerContent.GetChild(i).gameObject);
            if (completed == 0)
            {
                AddMissionChangerRow("Finish a story mission and it will "
                    + "appear here for replay.", 0, false);
                return;
            }
            for (int step = 1; step <= completed; step++)
            {
                MissionTemplate template =
                    StoryManager.BuildStoryTemplate(step);
                string title = template != null ? template.title
                    : "Story mission " + step;
                AddMissionChangerRow(step + ". " + title, step, !replaying);
            }
        }

        private void AddMissionChangerRow(string label, int step, bool enabled)
        {
            GameObject row = new GameObject("MissionChangerRow",
                typeof(RectTransform));
            row.transform.SetParent(missionChangerContent, false);
            Image image = row.AddComponent<Image>();
            image.color = new Color(0.10f, 0.11f, 0.14f, 1f);
            image.raycastTarget = false;
            HorizontalLayoutGroup layout =
                row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            LayoutElement rowSize = row.AddComponent<LayoutElement>();
            rowSize.minHeight = 58f;
            rowSize.flexibleWidth = 1f;
            Text text = CreateText(row.transform, "Label", label, 18,
                new Color(0.92f, 0.92f, 0.90f, 1f), TextAnchor.MiddleLeft);
            LayoutElement textSize =
                text.gameObject.AddComponent<LayoutElement>();
            textSize.flexibleWidth = 1f;
            if (step > 0)
            {
                Button replay = CreateButton(row.transform,
                    "ButtonReplay" + step, "REPLAY", 18);
                LayoutElement replaySize =
                    replay.gameObject.AddComponent<LayoutElement>();
                replaySize.minWidth = 150f;
                replaySize.minHeight = 46f;
                replay.interactable = enabled;
                int stepCopy = step;
                replay.onClick.AddListener(delegate
                {
                    OnReplayMissionClicked(stepCopy);
                });
            }
        }

        private static string InvertPitchLabel()
        {
            return "INVERT PITCH: " + (InvertPitch ? "ON" : "OFF");
        }

        /// <summary>
        /// 2026-11-30 (item 8): rebuilds the faction standing block
        /// ("FACTION STANDING" + one line per faction: name,
        /// standing percent — neutral is 50%, the middle —
        /// status band). Called from Show() so the numbers
        /// are current every time the menu opens; standings only
        /// change while playing, never while paused.
        /// </summary>
        private void RefreshStandingsText()
        {
            if (standingsText == null)
            {
                return;
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("FACTION STANDING");
            for (int i = 0; i < FactionData.FactionCount; i++)
            {
                FactionId faction = (FactionId)i;
                int value = FactionStanding.Get(faction);
                sb.Append(FactionData.FactionName(faction));
                sb.Append(": ");
                // Build #417 (Jesse): percent with neutral in
                // the middle at 50% (-100 = 0%, 0 = 50%,
                // +100 = 100%) — same scale as the hangar
                // Faction Status bars.
                sb.Append(Mathf.RoundToInt((value + 100) / 2f));
                sb.Append("%  ");
                sb.Append(FactionData.StatusName(FactionData.StatusOf(value)));
                if (i < FactionData.FactionCount - 1)
                {
                    sb.AppendLine();
                }
            }
            standingsText.text = sb.ToString();
        }

        private void OnInvertPitchClicked()
        {
            SetInvertPitch(!InvertPitch);
            if (invertPitchLabel != null)
            {
                invertPitchLabel.text = InvertPitchLabel();
            }
        }

        // 2026-11-29 (Jesse): day/night lock — cycles AUTO → DAY →
        // NIGHT on each tap; applies immediately via DayNightCycle
        // (snaps the frozen time to the segment middle) and persists
        // in PlayerPrefs under DayNightCycle.DayNightLockKey.
        private void OnDayNightClicked()
        {
            int next = DayNightCycle.LockMode + 1;
            if (next > DayNightCycle.LockNight)
            {
                next = DayNightCycle.LockAuto;
            }
            DayNightCycle.SetLockMode(next);
            if (dayNightLabel != null)
            {
                dayNightLabel.text = DayNightCycle.LockLabel();
            }
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("PauseCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject dim = new GameObject("Dim");
            dim.transform.SetParent(canvasObj.transform, false);
            Image dimImage = dim.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.55f);
            RectTransform dimRect = dim.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject panel = new GameObject("PausePanel");
            panel.transform.SetParent(canvasObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.08f, 0.10f, 0.97f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            // 500 → 552 (2026-11-29): room for the day/night lock row
            // below INVERT PITCH without crowding the bottom status line.
            // 552 → 604 (2026-11-30): room for the PHOTO MODE row below
            // the day/night lock, same 48 px row + 4 px gap.
            // 604 → 764 (2026-11-30, item 8): room for the FACTION
            // STANDING block below PHOTO MODE (header + 9 factions).
            // 764 stays (2026-12-01): the OPTIONS row below PHOTO MODE
            // fits by tightening every row 48 → 44 px on a 48 px pitch
            // instead of growing the panel again (it already fills the
            // phone's height).
            // 764 stays again (build #433, Jesse): the DOCKED
            // VEHICLES MAP row below OPTIONS fits by tightening
            // every row 44 → 40 px on a 44 px pitch and moving
            // the title/standings up — 11 rows, 4 px gaps, no
            // button covers another button or the faction text.
            panelRect.sizeDelta = new Vector2(420f, 764f);

            Text title = CreateText(panel.transform, "Title", "PAUSED", 34,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(16f, -52f);
            titleRect.offsetMax = new Vector2(-16f, -8f);

            string[] labels = new string[] { "RESUME", "SAVE", "LOAD", "MODS", "MAIN MENU", "QUIT" };
            for (int i = 0; i < labels.Length; i++)
            {
                Button button = CreateButton(panel.transform, "Button" + labels[i],
                    labels[i], 24);
                RectTransform buttonRect = button.GetComponent<RectTransform>();
                buttonRect.anchorMin = new Vector2(0f, 1f);
                buttonRect.anchorMax = new Vector2(1f, 1f);
                // Build #433: 40 px rows on a 44 px pitch (was
                // 44 on 48) so the DOCKED VEHICLES MAP row fits.
                buttonRect.offsetMin = new Vector2(40f, -92f - i * 40f);
                buttonRect.offsetMax = new Vector2(-40f, -56f - i * 40f);
                switch (i)
                {
                    case 0: button.onClick.AddListener(OnResumeClicked); break;
                    case 1: button.onClick.AddListener(OnSaveClicked); break;
                    case 2: button.onClick.AddListener(OnLoadClicked); break;
                    case 3: button.onClick.AddListener(OnModsClicked); break;
                    case 4: button.onClick.AddListener(OnMainMenuClicked); break;
                    case 5: button.onClick.AddListener(OnQuitClicked); break;
                    default: break;
                }
            }

            // 2026-11-29: "Invert pitch" toggle row, below QUIT — a
            // state-label button in the same style as the menu
            // buttons (click SFX comes free from CreateButton).
            Button invertButton = CreateButton(panel.transform, "ButtonInvertPitch",
                InvertPitchLabel(), 24);
            RectTransform invertRect = invertButton.GetComponent<RectTransform>();
            invertRect.anchorMin = new Vector2(0f, 1f);
            invertRect.anchorMax = new Vector2(1f, 1f);
            invertRect.offsetMin = new Vector2(40f, -332f);
            invertRect.offsetMax = new Vector2(-40f, -296f);
            invertPitchLabel = invertButton.GetComponentInChildren<Text>();
            invertButton.onClick.AddListener(OnInvertPitchClicked);

            // 2026-11-29: day/night lock toggle row, below INVERT PITCH —
            // same 48 px row, 4 px gap, same style (click SFX comes free
            // from CreateButton). Cycles AUTO → DAY → NIGHT.
            Button dayNightButton = CreateButton(panel.transform, "ButtonDayNight",
                DayNightCycle.LockLabel(), 24);
            RectTransform dayNightRect = dayNightButton.GetComponent<RectTransform>();
            dayNightRect.anchorMin = new Vector2(0f, 1f);
            dayNightRect.anchorMax = new Vector2(1f, 1f);
            dayNightRect.offsetMin = new Vector2(40f, -372f);
            dayNightRect.offsetMax = new Vector2(-40f, -336f);
            dayNightLabel = dayNightButton.GetComponentInChildren<Text>();
            dayNightButton.onClick.AddListener(OnDayNightClicked);

            // 2026-11-30: PHOTO MODE row, below DAY/NIGHT — same 48 px
            // row, 4 px gap, same style (click SFX comes free from
            // CreateButton). Leaves this menu and freezes the action
            // for a photo session (GoF2-style action freeze).
            Button photoButton = CreateButton(panel.transform, "ButtonPhotoMode",
                "PHOTO MODE", 24);
            RectTransform photoRect = photoButton.GetComponent<RectTransform>();
            photoRect.anchorMin = new Vector2(0f, 1f);
            photoRect.anchorMax = new Vector2(1f, 1f);
            photoRect.offsetMin = new Vector2(40f, -412f);
            photoRect.offsetMax = new Vector2(-40f, -376f);
            photoButton.onClick.AddListener(OnPhotoModeClicked);

            // 2026-12-01 (Jesse): OPTIONS row, below PHOTO MODE —
            // same 44 px row, 4 px gap, same style (click SFX comes
            // free from CreateButton). Opens the shared OptionsMenu
            // over this menu; the game stays paused.
            Button optionsButton = CreateButton(panel.transform, "ButtonOptions",
                "OPTIONS", 24);
            RectTransform optionsRect = optionsButton.GetComponent<RectTransform>();
            optionsRect.anchorMin = new Vector2(0f, 1f);
            optionsRect.anchorMax = new Vector2(1f, 1f);
            optionsRect.offsetMin = new Vector2(40f, -452f);
            optionsRect.offsetMax = new Vector2(-40f, -416f);
            optionsButton.onClick.AddListener(OnOptionsClicked);

            // Build #433 (Jesse, pause-menu screenshot): DOCKED
            // VEHICLES MAP row, below OPTIONS — same 40 px row,
            // 4 px gap, same style (click SFX comes free from
            // CreateButton; no gameplay SFX). Opens the modal
            // docked list over this menu; the game stays paused.
            Button dockedMapButton = CreateButton(panel.transform,
                "ButtonDockedVehiclesMap", "DOCKED VEHICLES MAP", 24);
            RectTransform dockedMapRect =
                dockedMapButton.GetComponent<RectTransform>();
            dockedMapRect.anchorMin = new Vector2(0f, 1f);
            dockedMapRect.anchorMax = new Vector2(1f, 1f);
            dockedMapRect.offsetMin = new Vector2(40f, -492f);
            dockedMapRect.offsetMax = new Vector2(-40f, -456f);
            dockedMapButton.onClick.AddListener(OnDockedVehiclesMapClicked);

            // Build #522 (Jesse): MISSION CHANGER row below
            // DOCKED VEHICLES MAP — rows tightened to 36 px on
            // a 40 px pitch so 12 rows fit above the standings
            // block with no overlap.
            Button missionChangerButton = CreateButton(panel.transform,
                "ButtonMissionChanger", "MISSION CHANGER", 24);
            RectTransform missionChangerRect =
                missionChangerButton.GetComponent<RectTransform>();
            missionChangerRect.anchorMin = new Vector2(0f, 1f);
            missionChangerRect.anchorMax = new Vector2(1f, 1f);
            missionChangerRect.offsetMin = new Vector2(40f, -532f);
            missionChangerRect.offsetMax = new Vector2(-40f, -496f);
            missionChangerButton.onClick.AddListener(OnMissionChangerClicked);

            // 2026-11-30 (item 8): faction standing display — no
            // standings display existed anywhere, so the pause menu
            // carries it (GoF2 shows faction status on the docked
            // Status screen; the pause menu is Groundfire's
            // equivalent stop). One line per faction: name, signed
            // standing, status band (FactionData.StatusOf).
            // Refreshed every time the menu opens (Show).
            standingsText = CreateText(panel.transform, "FactionStanding",
                string.Empty, 13,
                new Color(0.80f, 0.80f, 0.78f, 1f), TextAnchor.UpperLeft);
            RectTransform standingsRect = standingsText.rectTransform;
            standingsRect.anchorMin = new Vector2(0f, 1f);
            standingsRect.anchorMax = new Vector2(1f, 1f);
            standingsRect.offsetMin = new Vector2(40f, -700f);
            standingsRect.offsetMax = new Vector2(-40f, -540f);

            statusText = CreateText(panel.transform, "Status", string.Empty, 18,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleCenter);
            RectTransform statusRect = statusText.rectTransform;
            statusRect.anchorMin = new Vector2(0f, 0f);
            statusRect.anchorMax = new Vector2(1f, 0f);
            statusRect.offsetMin = new Vector2(16f, 8f);
            statusRect.offsetMax = new Vector2(-16f, 36f);

            BuildQuitConfirm();
            BuildMainMenuConfirm();
            // Build #433 (Jesse): built last, on top of the
            // quit box's layer order; starts hidden.
            BuildDockedVehiclesMap();
            BuildMissionChanger();
        }

        private void BuildMissionChanger()
        {
            missionChangerObj = new GameObject("MissionChanger");
            missionChangerObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rootRect =
                missionChangerObj.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            Image dim = missionChangerObj.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.65f);

            GameObject panel = new GameObject("MissionChangerPanel");
            panel.transform.SetParent(missionChangerObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.08f, 0.10f, 0.98f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(900f, 620f);
            VerticalLayoutGroup panelLayout =
                panel.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 8f;
            panelLayout.padding = new RectOffset(16, 16, 12, 12);
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            GameObject header = new GameObject("MissionChangerHeader",
                typeof(RectTransform));
            header.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup headerLayout =
                header.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = header.AddComponent<LayoutElement>();
            headerSize.minHeight = 52f;
            headerSize.flexibleWidth = 1f;
            Text title = CreateText(header.transform, "MissionChangerTitle",
                "MISSION CHANGER", 30,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleLeft);
            LayoutElement titleSize =
                title.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;
            Button backButton = CreateButton(header.transform,
                "ButtonMissionChangerBack", "BACK", 20);
            LayoutElement backSize =
                backButton.gameObject.AddComponent<LayoutElement>();
            backSize.minWidth = 150f;
            backSize.minHeight = 52f;
            backButton.onClick.AddListener(CloseMissionChanger);

            missionChangerSubtitle = CreateText(panel.transform,
                "MissionChangerSubtitle", string.Empty, 16,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleLeft);
            LayoutElement subtitleSize =
                missionChangerSubtitle.gameObject.AddComponent<LayoutElement>();
            subtitleSize.minHeight = 36f;
            subtitleSize.flexibleWidth = 1f;

            missionReturnButton = CreateButton(panel.transform,
                "ButtonReturnCurrentMission",
                "RETURN TO CURRENT MISSION", 20);
            LayoutElement returnSize =
                missionReturnButton.gameObject.AddComponent<LayoutElement>();
            returnSize.minHeight = 52f;
            returnSize.flexibleWidth = 1f;
            missionReturnButton.onClick.AddListener(
                OnReturnToCurrentMissionClicked);

            GameObject scrollGO = new GameObject("MissionChangerScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(panel.transform, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 200f;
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
            GameObject contentGO = new GameObject("Content",
                typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;
            VerticalLayoutGroup contentLayout =
                contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 6f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter =
                contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            SaveSlotUI.AddYellowScrollbar(scrollGO, scroll, viewportRect);
            missionChangerContent = contentGO.transform;

            Text footer = CreateText(panel.transform, "MissionChangerFooter",
                "Completing or abandoning a replay also returns you "
                + "to your current mission state.", 15,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleCenter);
            LayoutElement footerSize =
                footer.gameObject.AddComponent<LayoutElement>();
            footerSize.minHeight = 24f;
            footerSize.flexibleWidth = 1f;
            missionChangerObj.SetActive(false);
        }


        // ---------- Docked Vehicles Map (build #433, Jesse) ----------

        /// <summary>One docked vehicle for the map list: display
        /// name, where it is docked, its origin tag, and the
        /// identity the hangar subcategory check needs.</summary>
        private class DockedEntry
        {
            public string Name;
            public string Location;
            public string Origin;
            public VehicleId Id;
            public ModVehicleDef Mod;
        }

        /// <summary>Every vehicle the player has left docked,
        /// anywhere: built-ins from the build #416
        /// VehicleSaveData.dockedTownPlusOne record, mods from
        /// ModManager.DockedTownPlusOne. Mods are read from
        /// AllMods (not the enabled-only Mods list) so a
        /// disabled mod still shows where it is docked. The
        /// vehicle being flown is excluded even if a stale
        /// record remains — for a built-in that means only
        /// when no mod is selected, because CurrentVehicle
        /// keeps naming the built-in left docked when a mod
        /// was switched to. Sorted by location, then name, so
        /// vehicles docked together group together.</summary>
        private static List<DockedEntry> CollectDockedVehicles()
        {
            List<DockedEntry> entries = new List<DockedEntry>();
            GameManager gameManager = GameManager.Instance;
            bool modSelected = !string.IsNullOrEmpty(ModManager.SelectedModId);
            if (gameManager != null && gameManager.OwnedVehicles != null)
            {
                for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
                {
                    VehicleSaveData entry = gameManager.OwnedVehicles[i];
                    if (entry == null || entry.dockedTownPlusOne <= 0)
                    {
                        continue;
                    }
                    if (!modSelected && entry.id == gameManager.CurrentVehicle)
                    {
                        continue;
                    }
                    VehicleData data = VehicleData.Get(entry.id);
                    entries.Add(new DockedEntry
                    {
                        Name = data != null && !string.IsNullOrEmpty(data.DisplayName)
                            ? data.DisplayName : entry.id.ToString(),
                        Location = DockedLocationName(
                            (TownId)(entry.dockedTownPlusOne - 1)),
                        Origin = VehicleOrigin.ForVehicle(entry.id),
                        Id = entry.id,
                        Mod = null
                    });
                }
            }
            List<ModVehicleDef> allMods = ModManager.AllMods;
            if (allMods != null)
            {
                for (int i = 0; i < allMods.Count; i++)
                {
                    ModVehicleDef def = allMods[i];
                    if (def == null || !ModManager.IsOwned(def.Id))
                    {
                        continue;
                    }
                    int docked = ModManager.DockedTownPlusOne(def.Id);
                    if (docked <= 0 || def.Id == ModManager.SelectedModId)
                    {
                        continue;
                    }
                    entries.Add(new DockedEntry
                    {
                        Name = !string.IsNullOrEmpty(def.DisplayName)
                            ? def.DisplayName : def.Id,
                        Location = DockedLocationName((TownId)(docked - 1)),
                        Origin = VehicleOrigin.ForMod(def),
                        Mod = def
                    });
                }
            }
            entries.Sort(delegate (DockedEntry a, DockedEntry b)
            {
                int byLocation = string.Compare(a.Location, b.Location,
                    StringComparison.OrdinalIgnoreCase);
                return byLocation != 0 ? byLocation
                    : string.Compare(a.Name, b.Name,
                        StringComparison.OrdinalIgnoreCase);
            });
            return entries;
        }

        /// <summary>"Town, Planet (System)" for a docked town,
        /// from the same name sources the rest of the game
        /// uses: MissionText.TownName, the town's world via
        /// WorldData.WorldOf, GalaxyTravel.DisplayName for the
        /// planet/world and GalaxyTravel.SystemFor for its
        /// system. A record naming no real town reads
        /// "Unknown location" rather than a raw enum value.</summary>
        private static string DockedLocationName(TownId town)
        {
            if (!Enum.IsDefined(typeof(TownId), town))
            {
                return "Unknown location";
            }
            string townName = MissionText.TownName(town);
            WorldId world = WorldData.WorldOf(town);
            string planet = GalaxyTravel.DisplayName(world);
            string system = GalaxyTravel.SystemFor(world);
            string location = townName;
            if (!string.IsNullOrEmpty(planet) && planet != townName)
            {
                location += ", " + planet;
            }
            if (!string.IsNullOrEmpty(system))
            {
                location += " (" + system + ")";
            }
            return location;
        }

        /// <summary>Hangar subcategory membership, mirrored:
        /// All shows everything; any other category uses the
        /// hangar's own IsInCategory / IsInCategoryForMod, so
        /// cross-origin vehicles (Batman, Babylon 5,
        /// Submarine, the dual-membership pair) count and list
        /// under each of their categories, exactly as in the
        /// hangar. A vehicle in no category (Unknown origin)
        /// shows under All only, also as in the hangar.</summary>
        private static bool DockedMatchesCategory(DockedEntry entry,
            VehicleOrigin.OriginCategory category)
        {
            if (category == VehicleOrigin.OriginCategory.All)
            {
                return true;
            }
            return entry.Mod != null
                ? VehicleOrigin.IsInCategoryForMod(entry.Mod, category)
                : VehicleOrigin.IsInCategory(entry.Id, category);
        }

        private static int DockedCountForCategory(
            List<DockedEntry> entries,
            VehicleOrigin.OriginCategory category)
        {
            int count = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (DockedMatchesCategory(entries[i], category))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>Rebuilds the map list from the live docked
        /// records: subtitle count, subcategory chip labels
        /// with live counts + selected highlight, and the
        /// filtered rows (or the empty-state row). Called on
        /// open and on every category tap; nothing is stored
        /// between opens except the selected category.</summary>
        private void RefreshDockedVehiclesMap()
        {
            List<DockedEntry> entries = CollectDockedVehicles();
            if (dockedMapSubtitle != null)
            {
                dockedMapSubtitle.text = entries.Count == 0
                    ? "No vehicles docked anywhere."
                    : entries.Count + (entries.Count == 1
                        ? " docked vehicle" : " docked vehicles")
                        + " — every hangar, station and town. "
                        + "Pick a category like the hangar.";
            }
            for (int i = 0; i < dockedChipButtons.Count
                && i < dockedChipCategories.Count; i++)
            {
                VehicleOrigin.OriginCategory category = dockedChipCategories[i];
                Text label = dockedChipButtons[i]
                    .GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.text = VehicleOrigin.Label(category) + " ("
                        + DockedCountForCategory(entries, category) + ")";
                }
                SetDockedChipColor(dockedChipButtons[i],
                    category == selectedDockedCategory);
            }
            if (dockedMapContent == null)
            {
                return;
            }
            for (int i = dockedMapContent.childCount - 1; i >= 0; i--)
            {
                Destroy(dockedMapContent.GetChild(i).gameObject);
            }
            int shown = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                DockedEntry entry = entries[i];
                if (!DockedMatchesCategory(entry, selectedDockedCategory))
                {
                    continue;
                }
                string row = entry.Name + "\nDocked at " + entry.Location;
                if (!string.IsNullOrEmpty(entry.Origin))
                {
                    row += "  ·  " + entry.Origin;
                }
                AddDockedRow(row, shown % 2 == 1, 52f, TextAnchor.MiddleLeft);
                shown++;
            }
            if (shown == 0)
            {
                AddDockedRow(entries.Count == 0
                    ? "No docked vehicles. When you switch vehicles at a "
                        + "hangar, the one you leave stays docked there "
                        + "and will show here with its location."
                    : "No docked " + VehicleOrigin.Label(selectedDockedCategory)
                        + " vehicles.",
                    false, 64f, TextAnchor.MiddleCenter);
            }
            if (dockedMapScroll != null)
            {
                dockedMapScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void AddDockedRow(string content, bool alternate,
            float height, TextAnchor anchor)
        {
            GameObject row = new GameObject("DockedRow");
            row.transform.SetParent(dockedMapContent, false);
            Image image = row.AddComponent<Image>();
            image.color = alternate
                ? new Color(0.13f, 0.14f, 0.17f, 1f)
                : new Color(0.10f, 0.11f, 0.14f, 1f);
            image.raycastTarget = false;
            LayoutElement rowSize = row.AddComponent<LayoutElement>();
            rowSize.minHeight = height;
            rowSize.flexibleWidth = 1f;
            Text text = CreateText(row.transform, "Label", content, 16,
                new Color(0.92f, 0.92f, 0.90f, 1f), anchor);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
        }

        private static void SetDockedChipColor(Button button, bool selected)
        {
            Color normal = selected
                ? new Color(0.85f, 0.55f, 0.10f, 1f)
                : new Color(0.16f, 0.16f, 0.19f, 1f);
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = normal;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = selected
                ? new Color(1f, 0.68f, 0.20f, 1f)
                : new Color(0.24f, 0.24f, 0.28f, 1f);
            colors.pressedColor = new Color(0.65f, 0.42f, 0.08f, 1f);
            button.colors = colors;
        }

        /// <summary>Builds the Docked Vehicles Map overlay on
        /// this canvas: full-screen dim (raycast target, so
        /// the pause buttons underneath cannot be tapped), a
        /// centred 1040x660 panel — header (title + BACK),
        /// subtitle, the hangar's origin subcategory chips in
        /// the hangar's own two-row split (first 6, then the
        /// rest; FilterCategories order and Label() names),
        /// the scrollable docked list (RectMask2D, not stencil
        /// Mask — the save picker's phone lesson), and a
        /// list-only footer. Starts hidden.</summary>
        private void BuildDockedVehiclesMap()
        {
            dockedMapObj = new GameObject("DockedVehiclesMap");
            dockedMapObj.transform.SetParent(canvasObj.transform, false);
            RectTransform mapRect = dockedMapObj.AddComponent<RectTransform>();
            mapRect.anchorMin = Vector2.zero;
            mapRect.anchorMax = Vector2.one;
            mapRect.offsetMin = Vector2.zero;
            mapRect.offsetMax = Vector2.zero;
            Image dim = dockedMapObj.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.65f);

            GameObject panel = new GameObject("DockedMapPanel");
            panel.transform.SetParent(dockedMapObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.08f, 0.10f, 0.98f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(1040f, 660f);
            VerticalLayoutGroup panelLayout =
                panel.AddComponent<VerticalLayoutGroup>();
            panelLayout.spacing = 8f;
            panelLayout.padding = new RectOffset(16, 16, 12, 12);
            panelLayout.childControlWidth = true;
            panelLayout.childControlHeight = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            GameObject header = new GameObject("DockedMapHeader",
                typeof(RectTransform));
            header.transform.SetParent(panel.transform, false);
            HorizontalLayoutGroup headerLayout =
                header.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 10f;
            headerLayout.childControlWidth = true;
            headerLayout.childControlHeight = true;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;
            LayoutElement headerSize = header.AddComponent<LayoutElement>();
            headerSize.minHeight = 52f;
            headerSize.flexibleWidth = 1f;

            Text title = CreateText(header.transform, "DockedMapTitle",
                "DOCKED VEHICLES MAP", 30,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleLeft);
            LayoutElement titleSize = title.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;

            Button backButton = CreateButton(header.transform,
                "ButtonDockedMapBack", "BACK", 20);
            LayoutElement backSize =
                backButton.gameObject.AddComponent<LayoutElement>();
            backSize.minWidth = 150f;
            backSize.minHeight = 52f;
            backButton.onClick.AddListener(CloseDockedVehiclesMap);

            dockedMapSubtitle = CreateText(panel.transform,
                "DockedMapSubtitle", string.Empty, 16,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleLeft);
            LayoutElement subtitleSize =
                dockedMapSubtitle.gameObject.AddComponent<LayoutElement>();
            subtitleSize.minHeight = 24f;
            subtitleSize.flexibleWidth = 1f;

            // Subcategories like the hangar: same categories,
            // same order, same 6 + rest two-row split as
            // GarageUI.BuildVehicleFilterBar.
            VehicleOrigin.OriginCategory[] categories =
                VehicleOrigin.FilterCategories;
            for (int row = 0; row < 2; row++)
            {
                GameObject chipRow = new GameObject("DockedChipRow" + row,
                    typeof(RectTransform));
                chipRow.transform.SetParent(panel.transform, false);
                HorizontalLayoutGroup chipLayout =
                    chipRow.AddComponent<HorizontalLayoutGroup>();
                chipLayout.spacing = 6f;
                chipLayout.childControlWidth = true;
                chipLayout.childControlHeight = true;
                chipLayout.childForceExpandWidth = true;
                chipLayout.childForceExpandHeight = true;
                LayoutElement chipRowSize =
                    chipRow.AddComponent<LayoutElement>();
                chipRowSize.minHeight = 48f;
                chipRowSize.flexibleWidth = 1f;
                int start = row == 0 ? 0 : 6;
                int end = row == 0 ? 6 : categories.Length;
                for (int i = start; i < end; i++)
                {
                    VehicleOrigin.OriginCategory category = categories[i];
                    Button chip = CreateButton(chipRow.transform,
                        "DockedChip" + category,
                        VehicleOrigin.Label(category), 14);
                    LayoutElement chipSize =
                        chip.gameObject.AddComponent<LayoutElement>();
                    chipSize.minHeight = 48f;
                    chipSize.flexibleWidth = 1f;
                    VehicleOrigin.OriginCategory categoryCopy = category;
                    chip.onClick.AddListener(delegate
                    {
                        OnDockedCategoryClicked(categoryCopy);
                    });
                    dockedChipButtons.Add(chip);
                    dockedChipCategories.Add(category);
                    SetDockedChipColor(chip,
                        category == selectedDockedCategory);
                }
            }

            GameObject scrollGO = new GameObject("DockedMapScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(panel.transform, false);
            dockedMapScroll = scrollGO.GetComponent<ScrollRect>();
            dockedMapScroll.horizontal = false;
            dockedMapScroll.vertical = true;
            dockedMapScroll.movementType = ScrollRect.MovementType.Clamped;
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 200f;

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

            GameObject contentGO = new GameObject("Content",
                typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout =
                contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 6f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter =
                contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            dockedMapScroll.viewport = viewportRect;
            dockedMapScroll.content = contentRect;
            SaveSlotUI.AddYellowScrollbar(scrollGO, dockedMapScroll,
                viewportRect);
            dockedMapContent = contentGO.transform;

            Text footer = CreateText(panel.transform, "DockedMapFooter",
                "List only: travel to that hangar to switch to the vehicle. "
                + "BACK returns to the pause menu.", 15,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleCenter);
            LayoutElement footerSize =
                footer.gameObject.AddComponent<LayoutElement>();
            footerSize.minHeight = 24f;
            footerSize.flexibleWidth = 1f;

            dockedMapObj.SetActive(false);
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
            button.colors = colors;
            // v6: button click SFX (covers Resume / Save / Load / Mods /
            // Menu / Quit).
            button.onClick.AddListener(AudioManager.PlayClick);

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
