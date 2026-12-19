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
            Time.timeScale = 0f;
            // v6: pausing pauses the battle music.
            AudioManager.PauseMusic();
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
            Time.timeScale = 1f;
            // v6: resuming resumes the battle music.
            AudioManager.ResumeMusic();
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
            // Leave time running again before handing over to the menu.
            IsOpen = false;
            OnQuitCancelled();
            Time.timeScale = 1f;
            SetVisible(false);
            MainMenuUI.Instance.Show();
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
            quitConfirmObj = new GameObject("QuitConfirm");
            quitConfirmObj.transform.SetParent(canvasObj.transform, false);
            RectTransform confirmRect = quitConfirmObj.AddComponent<RectTransform>();
            confirmRect.anchorMin = Vector2.zero;
            confirmRect.anchorMax = Vector2.one;
            confirmRect.offsetMin = Vector2.zero;
            confirmRect.offsetMax = Vector2.zero;

            GameObject dim = new GameObject("QuitConfirmDim");
            dim.transform.SetParent(quitConfirmObj.transform, false);
            Image dimImage = dim.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.65f);
            RectTransform dimRect = dim.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject panel = new GameObject("QuitConfirmPanel");
            panel.transform.SetParent(quitConfirmObj.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.08f, 0.10f, 0.98f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(520f, 240f);

            Text question = CreateText(panel.transform, "QuitQuestion",
                "Quit game?", 34,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform questionRect = question.rectTransform;
            questionRect.anchorMin = new Vector2(0.5f, 0.5f);
            questionRect.anchorMax = new Vector2(0.5f, 0.5f);
            questionRect.anchoredPosition = new Vector2(0f, 60f);
            questionRect.sizeDelta = new Vector2(440f, 56f);

            Button yesButton = CreateButton(panel.transform, "QuitYesButton", "YES", 24);
            RectTransform yesRect = yesButton.GetComponent<RectTransform>();
            yesRect.anchorMin = new Vector2(0.5f, 0.5f);
            yesRect.anchorMax = new Vector2(0.5f, 0.5f);
            yesRect.anchoredPosition = new Vector2(-110f, -55f);
            yesRect.sizeDelta = new Vector2(190f, 56f);
            yesButton.onClick.AddListener(OnQuitConfirmed);

            Button noButton = CreateButton(panel.transform, "QuitNoButton", "NO", 24);
            RectTransform noRect = noButton.GetComponent<RectTransform>();
            noRect.anchorMin = new Vector2(0.5f, 0.5f);
            noRect.anchorMax = new Vector2(0.5f, 0.5f);
            noRect.anchoredPosition = new Vector2(110f, -55f);
            noRect.sizeDelta = new Vector2(190f, 56f);
            noButton.onClick.AddListener(OnQuitCancelled);

            quitConfirmObj.SetActive(false);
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
            panelRect.sizeDelta = new Vector2(420f, 764f);

            Text title = CreateText(panel.transform, "Title", "PAUSED", 34,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(16f, -64f);
            titleRect.offsetMax = new Vector2(-16f, -12f);

            string[] labels = new string[] { "RESUME", "SAVE", "LOAD", "MODS", "MAIN MENU", "QUIT" };
            for (int i = 0; i < labels.Length; i++)
            {
                Button button = CreateButton(panel.transform, "Button" + labels[i],
                    labels[i], 24);
                RectTransform buttonRect = button.GetComponent<RectTransform>();
                buttonRect.anchorMin = new Vector2(0f, 1f);
                buttonRect.anchorMax = new Vector2(1f, 1f);
                buttonRect.offsetMin = new Vector2(40f, -124f - i * 48f);
                buttonRect.offsetMax = new Vector2(-40f, -80f - i * 48f);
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
            invertRect.offsetMin = new Vector2(40f, -412f);
            invertRect.offsetMax = new Vector2(-40f, -368f);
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
            dayNightRect.offsetMin = new Vector2(40f, -460f);
            dayNightRect.offsetMax = new Vector2(-40f, -416f);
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
            photoRect.offsetMin = new Vector2(40f, -508f);
            photoRect.offsetMax = new Vector2(-40f, -464f);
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
            optionsRect.offsetMin = new Vector2(40f, -556f);
            optionsRect.offsetMax = new Vector2(-40f, -512f);
            optionsButton.onClick.AddListener(OnOptionsClicked);

            // 2026-11-30 (item 8): faction standing display — no
            // standings display existed anywhere, so the pause menu
            // carries it (GoF2 shows faction status on the docked
            // Status screen; the pause menu is Groundfire's
            // equivalent stop). One line per faction: name, signed
            // standing, status band (FactionData.StatusOf).
            // Refreshed every time the menu opens (Show).
            standingsText = CreateText(panel.transform, "FactionStanding",
                string.Empty, 14,
                new Color(0.80f, 0.80f, 0.78f, 1f), TextAnchor.UpperLeft);
            RectTransform standingsRect = standingsText.rectTransform;
            standingsRect.anchorMin = new Vector2(0f, 1f);
            standingsRect.anchorMax = new Vector2(1f, 1f);
            standingsRect.offsetMin = new Vector2(40f, -706f);
            standingsRect.offsetMax = new Vector2(-40f, -562f);

            statusText = CreateText(panel.transform, "Status", string.Empty, 18,
                new Color(0.65f, 0.65f, 0.62f, 1f), TextAnchor.MiddleCenter);
            RectTransform statusRect = statusText.rectTransform;
            statusRect.anchorMin = new Vector2(0f, 0f);
            statusRect.anchorMax = new Vector2(1f, 0f);
            statusRect.offsetMin = new Vector2(16f, 8f);
            statusRect.offsetMax = new Vector2(-16f, 36f);

            BuildQuitConfirm();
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
