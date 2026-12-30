using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Main menu (W4, DESIGN.md §8). Singleton, builds its Canvas IN CODE:
    /// title "GROUNDFIRE", Continue (only if any save slot is occupied),
    /// New Game, Quit.
    ///
    /// 2026-11-29 (splash screens): the menu background is the
    /// main-menu splash art (Resources/Splash/groundfire_splash_
    /// mainmenu, GROUNDFIRE title baked in). 2026-11-30 (Jesse:
    /// "splash page to be full screen"): the art was re-rendered
    /// in LANDSCAPE 2048x1152 and is now shown full-screen cover
    /// (16:9, exactly the 1280x720 reference aspect — no pillars,
    /// no letterboxing, no stretch). When the art loads, the
    /// code-drawn title is hidden (it would duplicate the baked
    /// one); if the art is missing, the title stays as fallback.
    /// A subtle dark scrim sits behind the button column so the
    /// buttons stay readable over the art.
    ///
    /// 2026-11-29 (save slots): CONTINUE and NEW GAME no longer act
    /// directly — both open the SaveSlotUI slot-select screen (15
    /// slots; slot 1 is the original groundfire_save.json). Load and
    /// New Game into a slot go through StartNewGameInSlot / the slot
    /// UI's LoadSlot path, which set the active slot first.
    ///
    /// 2026-12-04 (build #107, Jesse): RESUME sits directly under
    /// CONTINUE and loads the dock autosave DIRECTLY — no slot
    /// picker — via GameManager.LoadGameFromAutosave (restores the
    /// active slot to the autosave's source slot, so later manual
    /// saves go back there). It is greyed out (BeveledButtonStyle
    /// disabled sprite) when no valid autosave exists, so it can
    /// never be tapped into an error; a load that fails anyway
    /// (corrupt file) leaves the menu up and re-greys the button.
    /// 2026-12-26 (Jesse): that button is now labelled RESUME
    /// AUTOSAVE and RESUME CRASH SAVE sits directly under it,
    /// loading the 60-second crash save the same direct way via
    /// GameManager.LoadGameFromCrashSave, greyed out when no
    /// valid crash save exists. The 10-button stack is 32-tall
    /// buttons on a 35 px pitch so the last button still clears
    /// the footer on 21:9 and no button covers another.
    ///
    /// Shown on start; hides when play begins. W6 must add a MainMenuUI
    /// GameObject to MainScene (like every other manager) — a scene-placed
    /// instance auto-shows from Start(). If MainMenuUI is created lazily
    /// through Instance mid-game it does NOT auto-show (showOnStart is
    /// cleared in the Instance getter), so a stray Instance access can
    /// never pop the menu up over gameplay.
    ///
    /// New Game calls GameManager.StartNewGame() (W1's name — NOT "NewGame").
    /// StartNewGame resets credits/reputation/vehicles but NOT missions or
    /// story: MainMenuUI resets those itself (MissionManager.ResetForNewGame
    /// + StoryManager.SetStoryStepForLoad(0)) before playing the intro.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        private static MainMenuUI instance;
        public static MainMenuUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("MainMenuUI");
                    instance = go.AddComponent<MainMenuUI>();
                    // Lazily created mid-game: never auto-show (see class notes).
                    instance.showOnStart = false;
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public bool IsShowing { get; private set; }

        [SerializeField] private bool showOnStart = true;

        public const string MainMenuArtPath = "Splash/groundfire_splash_mainmenu";

        private GameObject canvasObj;
        private GameObject quitConfirmObj;
        private Button continueButton;
        private Button resumeAutosaveButton;
        private Button resumeCrashButton;
        private Text titleText;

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

        private void Start()
        {
            if (showOnStart)
            {
                Show();
            }
        }

        public void Show()
        {
            IsShowing = true;
            // 2026-12-18 (build #404): never reopen with the
            // quit confirmation still up.
            OnQuitCancelled();
            // 2026-12-01 (Jesse): entering the menu starts his
            // "Ground Fire" menu track (was: stop the music, menu
            // silent). Leaving the menu (Hide) starts the gameplay
            // track as before.
            AudioManager.StartMenuMusic();
            if (continueButton != null)
            {
                // 2026-11-29 (save slots): enabled when ANY slot holds a save.
                continueButton.interactable = SaveSystem.AnySave();
            }
            if (resumeAutosaveButton != null)
            {
                // 2026-12-04 (build #107): RESUME AUTOSAVE is
                // offered only when a VALID autosave exists —
                // HasAutosave parses the file, so a corrupt
                // autosave greys it out too.
                resumeAutosaveButton.interactable = SaveSystem.HasAutosave();
            }
            if (resumeCrashButton != null)
            {
                // 2026-12-26 (Jesse): RESUME CRASH SAVE likewise —
                // only when a VALID crash save exists.
                resumeCrashButton.interactable = SaveSystem.HasCrashSave();
            }
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(false);
            }
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(false);
            }
            SetVisible(true);
        }

        public void Hide()
        {
            IsShowing = false;
            OnQuitCancelled();
            SetVisible(false);
            // v6: leaving the menu starts the battle music loop.
            AudioManager.StartMusic();
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(true);
            }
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

        private void OnContinueClicked()
        {
            // 2026-11-29 (save slots): CONTINUE opens the slot-select
            // screen in Load mode — the load itself happens there
            // (SaveSlotUI.LoadSlot), which sets the active slot first.
            SaveSlotUI.Instance.ShowForLoad(false);
        }

        /// <summary>
        /// 2026-12-04 (build #107, Jesse): RESUME AUTOSAVE loads
        /// the dock autosave DIRECTLY — no slot picker.
        /// 2026-12-26 (Jesse): RESUME CRASH SAVE does the same
        /// for the 60-second crash save. Same loading-screen
        /// pattern as SaveSlotUI's autosave/crash rows, but from
        /// this menu: the load runs behind the loading screen,
        /// then the menu hides and play starts at that save's
        /// position. Each button is disabled when no valid save
        /// of its kind exists, so this path is only reachable
        /// with one — a load that fails anyway (corrupt file)
        /// leaves the menu up and re-greys both buttons.
        /// </summary>
        private void OnResumeAutosaveClicked()
        {
            StartCoroutine(LoadResumeDirectly(false));
        }

        private void OnResumeCrashClicked()
        {
            StartCoroutine(LoadResumeDirectly(true));
        }

        private IEnumerator LoadResumeDirectly(bool crashSave)
        {
            bool loaded = false;
            yield return LoadingScreen.Run(() =>
            {
                GameManager gameManager = GameManager.Instance;
                loaded = gameManager != null && (crashSave
                    ? gameManager.LoadGameFromCrashSave()
                    : gameManager.LoadGameFromAutosave());
            }, crashSave ? "Loading crash save…" : "Loading autosave…");
            if (!loaded)
            {
                Debug.LogWarning(crashSave
                    ? "[MainMenuUI] RESUME CRASH SAVE: the crash save could not be loaded."
                    : "[MainMenuUI] RESUME AUTOSAVE: the autosave could not be loaded.");
                if (resumeAutosaveButton != null)
                {
                    resumeAutosaveButton.interactable = SaveSystem.HasAutosave();
                }
                if (resumeCrashButton != null)
                {
                    resumeCrashButton.interactable = SaveSystem.HasCrashSave();
                }
                yield break;
            }
            Hide();
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage(
                    crashSave ? "Loaded crash save." : "Loaded autosave.", 3f);
            }
        }

        private void OnNewGameClicked()
        {
            // 2026-11-29 (save slots): NEW GAME opens the slot-select
            // screen in New Game mode — the fresh game starts there
            // (StartNewGameInSlot), which sets the active slot first.
            SaveSlotUI.Instance.ShowForNewGame();
        }

        /// <summary>
        /// Starts a fresh game in the given slot (called by SaveSlotUI
        /// after the player picks a slot — and confirms an overwrite
        /// when the slot was occupied). The slot becomes active, so
        /// the immediate save below — and every later save — writes
        /// to it. Same reset order as the old direct New Game flow.
        /// </summary>
        public void StartNewGameInSlot(int slot)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.StartNewGameInSlot(slot);
            }
            // StartNewGame resets credits/reputation/vehicles only — clear
            // any missions/story left over from a previous session, so the
            // intro chain starts clean at step 1.
            if (MissionManager.IsCreated)
            {
                MissionManager.Instance.ResetForNewGame();
            }
            if (StoryManager.IsCreated)
            {
                StoryManager.Instance.SetStoryStepForLoad(0);
            }
            // Save the fresh state right away, so the slot shows
            // occupied immediately and a quit before the first
            // autosave cannot lose the slot choice.
            if (gameManager != null)
            {
                gameManager.SaveGame();
            }
            Hide();
            StoryManager.Instance.PlayIntro();
        }

        private void OnQuitClicked()
        {
            // 2026-12-18 (Jesse, build #404): confirmation box
            // first — YES quits, NO cancels (BuildQuitConfirm).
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


        // 2026-12-19 (build #418, Jesse): STORY opens the
        // story section — Keith T. Maxwell's bio and the
        // entire story, with a PLAY button (Paloma reads it).
        // 2026-12-29 (Jesse): MULTIPLAYER on the main menu with
        // the other buttons, same style — opens multiplayer
        // setup as its own page. No top-right in-game button.
        private void OnMultiplayerClicked()
        {
            // 2026-12-30 (Jesse screenshot): multiplayer is its
            // own page, not an overlay — hide this menu (buttons
            // and all) while it is up; BACK brings the menu back.
            SetVisible(false);
            MultiplayerPrototype.OpenSetupPage(delegate { SetVisible(true); });
        }

        private void OnStoryClicked()
        {
            StoryMenuUI.Instance.Show();
        }

        private void OnModsClicked()
        {
            ModBrowserUI.Instance.Show();
        }

        private void OnCreditsClicked()
        {
            CreditsUI.Instance.Show();
        }

        private void OnOptionsClicked()
        {
            OptionsMenu.Instance.Show();
        }

        private void OnModelSettingsClicked()
        {
            ModelSettingsMenu.Instance.Show();
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("MainMenuCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(canvasObj.transform, false);
            Image backdropImage = backdrop.AddComponent<Image>();
            backdropImage.color = new Color(0.06f, 0.05f, 0.04f, 1f);
            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            // 2026-11-30 (Jesse: full-screen splash): landscape art
            // 2048x1152, shown full-screen cover — stretched to the
            // whole canvas (16:9, exactly the reference aspect, so
            // no distortion and no pillars). RawImage + Texture2D,
            // the project's established pattern (no Sprite imports
            // exist in the tree). If the texture is missing the
            // RawImage shows nothing and the menu falls back to the
            // dark backdrop + code-drawn title.
            Texture2D splashArt = Resources.Load<Texture2D>(MainMenuArtPath);
            GameObject splashGO = new GameObject("SplashImage");
            splashGO.transform.SetParent(canvasObj.transform, false);
            RawImage splashImage = splashGO.AddComponent<RawImage>();
            splashImage.texture = splashArt;
            splashImage.color = Color.white;
            RectTransform splashRect = splashGO.GetComponent<RectTransform>();
            splashRect.anchorMin = Vector2.zero;
            splashRect.anchorMax = Vector2.one;
            splashRect.offsetMin = Vector2.zero;
            splashRect.offsetMax = Vector2.zero;

            titleText = CreateText(canvasObj.transform, "Title", "GROUNDFIRE", 84,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -130f);
            titleRect.sizeDelta = new Vector2(900f, 110f);
            // The art carries the GROUNDFIRE title baked in — hide
            // the code-drawn duplicate while the art is showing.
            if (splashArt != null && titleText != null)
            {
                titleText.gameObject.SetActive(false);
            }

            Text subtitle = CreateText(canvasObj.transform, "Subtitle",
                "A ground, sky, underwater, space based Galaxy on Fire 2 - Expansion", 19,
                new Color(0.85f, 0.82f, 0.75f, 1f), TextAnchor.MiddleCenter);
            RectTransform subtitleRect = subtitle.rectTransform;
            // 2026-12-30 (Jesse): new subtitle, smaller so the
            // longer line fits; anchored to centre just above
            // the taller button stack, using the room near
            // the top of the screen.
            subtitleRect.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleRect.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleRect.anchoredPosition = new Vector2(0f, 172f);
            subtitleRect.sizeDelta = new Vector2(1100f, 28f);

            // 2026-11-29 (splash): subtle dark scrim behind the
            // button column so the buttons stay readable over the
            // art. Drawn before the buttons, so it sits under them.
            GameObject scrimGO = new GameObject("ButtonScrim");
            scrimGO.transform.SetParent(canvasObj.transform, false);
            Image scrimImage = scrimGO.AddComponent<Image>();
            scrimImage.color = new Color(0f, 0f, 0f, 0.45f);
            scrimImage.raycastTarget = false;
            RectTransform scrimRect = scrimGO.GetComponent<RectTransform>();
            scrimRect.anchorMin = new Vector2(0.5f, 0.5f);
            scrimRect.anchorMax = new Vector2(0.5f, 0.5f);
            scrimRect.anchoredPosition = new Vector2(0f, -59f);
            scrimRect.sizeDelta = new Vector2(440f, 440f);

            // 2026-11-30 (Jesse, screenshot): the button stack
            // used to run to y -290 with 64-tall buttons — on wide
            // phones (19.5:9) the canvas is only ~652 reference
            // units tall, so the CREDITS button sat on the bottom
            // hint text. Stack is now 56-tall buttons on a 68 px
            // pitch, shifted up: CREDITS bottom clears the footer
            // on 16:9, 19.5:9 and 21:9, and CONTINUE top clears
            // the subtitle.
            // 2026-12-01 (Jesse): OPTIONS joins the stack (6th
            // button) — the stack tightens to 52-tall buttons on a
            // 62 px pitch so OPTIONS bottom still clears the footer
            // on 19.5:9, and the scrim grows to 378 to cover it.
            // 2026-12-01 (Jesse): MODEL SETTINGS joins the stack
            // (7th button) — the stack tightens again, to 44-tall
            // buttons on a 52 px pitch: MODEL SETTINGS bottom sits
            // at -274, 12 units clear of the footer top on 19.5:9
            // (-286) and 2 clear on 21:9 (-276); CONTINUE top at
            // 82 still clears the subtitle bottom (96 on 19.5:9).
            // The scrim recentres to -96 at 360 tall to cover the
            // whole 7-button stack.
            // 2026-12-04 (build #107, Jesse): RESUME joins the
            // stack (8th button, directly under CONTINUE) — the
            // stack tightens again, to 40-tall buttons on a 44 px
            // pitch: MODEL SETTINGS bottom sits at -268, 18 units
            // clear of the footer top on 19.5:9 (-286) and 8 clear
            // on 21:9 (-276); CONTINUE top stays at 80 and still
            // clears the subtitle bottom (94 on 19.5:9, 85 on
            // 21:9). The scrim recentres to -93 at 360 tall to
            // cover the whole 8-button stack (80..-268).
            // 2026-12-30 (Jesse): taller single column —
            // 32-tall buttons on a 39 px pitch (was 28/31),
            // stack moved up into the room under the title
            // so mis-taps are less likely. CONTINUE top 152
            // clears the subtitle bottom (158); MODEL
            // SETTINGS bottom -270 clears the footer.
            continueButton = CreateButton(canvasObj.transform, "ContinueButton", "CONTINUE", 22);
            RectTransform continueRect = continueButton.GetComponent<RectTransform>();
            continueRect.anchorMin = new Vector2(0.5f, 0.5f);
            continueRect.anchorMax = new Vector2(0.5f, 0.5f);
            continueRect.anchoredPosition = new Vector2(0f, 136f);
            continueRect.sizeDelta = new Vector2(340f, 32f);
            continueButton.onClick.AddListener(OnContinueClicked);

            // 2026-12-04 (build #107, Jesse): RESUME AUTOSAVE —
            // loads the dock autosave directly, no slot picker.
            // Same gold pill as the rest; greyed out
            // (BeveledButtonStyle disabled sprite) when no valid
            // autosave exists — interactable is set in Show().
            // 2026-12-26 (Jesse): renamed from RESUME, with
            // RESUME CRASH SAVE directly under it. The stack is
            // now 10 buttons, 32-tall on a 35 px pitch: CONTINUE
            // top stays at 76 and MODEL SETTINGS bottom sits at
            // -271, still clear of the footer top on 21:9 (-276);
            // the scrim (87..-273) still covers the whole stack.
            resumeAutosaveButton = CreateButton(canvasObj.transform, "ResumeAutosaveButton", "RESUME AUTOSAVE", 22);
            RectTransform resumeAutosaveRect = resumeAutosaveButton.GetComponent<RectTransform>();
            resumeAutosaveRect.anchorMin = new Vector2(0.5f, 0.5f);
            resumeAutosaveRect.anchorMax = new Vector2(0.5f, 0.5f);
            resumeAutosaveRect.anchoredPosition = new Vector2(0f, 97f);
            resumeAutosaveRect.sizeDelta = new Vector2(340f, 32f);
            resumeAutosaveButton.onClick.AddListener(OnResumeAutosaveClicked);

            // 2026-12-26 (Jesse): RESUME CRASH SAVE — loads the
            // 60-second crash save directly, no slot picker;
            // greyed out when no valid crash save exists.
            resumeCrashButton = CreateButton(canvasObj.transform, "ResumeCrashButton", "RESUME CRASH SAVE", 22);
            RectTransform resumeCrashRect = resumeCrashButton.GetComponent<RectTransform>();
            resumeCrashRect.anchorMin = new Vector2(0.5f, 0.5f);
            resumeCrashRect.anchorMax = new Vector2(0.5f, 0.5f);
            resumeCrashRect.anchoredPosition = new Vector2(0f, 58f);
            resumeCrashRect.sizeDelta = new Vector2(340f, 32f);
            resumeCrashButton.onClick.AddListener(OnResumeCrashClicked);

            Button newGameButton = CreateButton(canvasObj.transform, "NewGameButton", "NEW GAME", 22);
            RectTransform newGameRect = newGameButton.GetComponent<RectTransform>();
            newGameRect.anchorMin = new Vector2(0.5f, 0.5f);
            newGameRect.anchorMax = new Vector2(0.5f, 0.5f);
            newGameRect.anchoredPosition = new Vector2(0f, 19f);
            newGameRect.sizeDelta = new Vector2(340f, 32f);
            newGameButton.onClick.AddListener(OnNewGameClicked);

            // 2026-12-29 (Jesse): MULTIPLAYER joins the stack
            // below NEW GAME, same gold-pill style/size as every
            // other menu button. The 11-button stack is 28-tall
            // on a 31 px pitch (CONTINUE top 78, MODEL SETTINGS
            // bottom -260) so no button covers another and the
            // last still clears the footer on 21:9. Opens the
            // multiplayer setup page.
            Button multiplayerButton = CreateButton(canvasObj.transform, "MultiplayerButton", "MULTIPLAYER", 22);
            RectTransform multiplayerRect = multiplayerButton.GetComponent<RectTransform>();
            multiplayerRect.anchorMin = new Vector2(0.5f, 0.5f);
            multiplayerRect.anchorMax = new Vector2(0.5f, 0.5f);
            multiplayerRect.anchoredPosition = new Vector2(0f, -20f);
            multiplayerRect.sizeDelta = new Vector2(340f, 32f);
            multiplayerButton.onClick.AddListener(OnMultiplayerClicked);

            // 2026-12-19 (build #418, Jesse): STORY joins the
            // stack (9th button, below NEW GAME) — the stack
            // tightens to 34-tall buttons on a 38 px pitch:
            // CONTINUE top at 76 still clears the subtitle,
            // MODEL SETTINGS bottom at -262 clears the footer
            // top on 21:9 (-276). Scrim unchanged (87..-273).
            Button storyButton = CreateButton(canvasObj.transform, "StoryButton", "STORY", 22);
            RectTransform storyRect = storyButton.GetComponent<RectTransform>();
            storyRect.anchorMin = new Vector2(0.5f, 0.5f);
            storyRect.anchorMax = new Vector2(0.5f, 0.5f);
            storyRect.anchoredPosition = new Vector2(0f, -59f);
            storyRect.sizeDelta = new Vector2(340f, 32f);
            storyButton.onClick.AddListener(OnStoryClicked);

            Button quitButton = CreateButton(canvasObj.transform, "QuitButton", "QUIT", 22);
            RectTransform quitRect = quitButton.GetComponent<RectTransform>();
            quitRect.anchorMin = new Vector2(0.5f, 0.5f);
            quitRect.anchorMax = new Vector2(0.5f, 0.5f);
            quitRect.anchoredPosition = new Vector2(0f, -98f);
            quitRect.sizeDelta = new Vector2(340f, 32f);
            quitButton.onClick.AddListener(OnQuitClicked);

            // 2026-11-28: mod browser (mod system) — below QUIT.
            Button modsButton = CreateButton(canvasObj.transform, "ModsButton", "MODS", 22);
            RectTransform modsRect = modsButton.GetComponent<RectTransform>();
            modsRect.anchorMin = new Vector2(0.5f, 0.5f);
            modsRect.anchorMax = new Vector2(0.5f, 0.5f);
            modsRect.anchoredPosition = new Vector2(0f, -137f);
            modsRect.sizeDelta = new Vector2(340f, 32f);
            modsButton.onClick.AddListener(OnModsClicked);

            // 2026-11-29: credits (authors of every downloaded asset +
            // non-commercial / fan-made content) — below MODS.
            Button creditsButton = CreateButton(canvasObj.transform, "CreditsButton", "CREDITS", 22);
            RectTransform creditsRect = creditsButton.GetComponent<RectTransform>();
            creditsRect.anchorMin = new Vector2(0.5f, 0.5f);
            creditsRect.anchorMax = new Vector2(0.5f, 0.5f);
            creditsRect.anchoredPosition = new Vector2(0f, -176f);
            creditsRect.sizeDelta = new Vector2(340f, 32f);
            creditsButton.onClick.AddListener(OnCreditsClicked);

            // 2026-12-01 (Jesse): options (movement input + audio) —
            // below CREDITS, same style. Opens the shared OptionsMenu
            // over this menu.
            Button optionsButton = CreateButton(canvasObj.transform, "OptionsButton", "OPTIONS", 22);
            RectTransform optionsRect = optionsButton.GetComponent<RectTransform>();
            optionsRect.anchorMin = new Vector2(0.5f, 0.5f);
            optionsRect.anchorMax = new Vector2(0.5f, 0.5f);
            optionsRect.anchoredPosition = new Vector2(0f, -215f);
            optionsRect.sizeDelta = new Vector2(340f, 32f);
            optionsButton.onClick.AddListener(OnOptionsClicked);

            // 2026-12-01 (Jesse): model settings (paint + scale for
            // every built-in model, one by one) — below OPTIONS, same
            // style. Opens the ModelSettingsMenu over this menu.
            Button modelSettingsButton = CreateButton(canvasObj.transform, "ModelSettingsButton", "MODEL SETTINGS", 22);
            RectTransform modelSettingsRect = modelSettingsButton.GetComponent<RectTransform>();
            modelSettingsRect.anchorMin = new Vector2(0.5f, 0.5f);
            modelSettingsRect.anchorMax = new Vector2(0.5f, 0.5f);
            modelSettingsRect.anchoredPosition = new Vector2(0f, -254f);
            modelSettingsRect.sizeDelta = new Vector2(340f, 32f);
            modelSettingsButton.onClick.AddListener(OnModelSettingsClicked);

            Text footer = CreateText(canvasObj.transform, "Footer",
                "Touch controls  •  Drive with the left stick, FIRE with the right thumb", 16,
                new Color(0.6f, 0.6f, 0.58f, 1f), TextAnchor.MiddleCenter);
            RectTransform footerRect = footer.rectTransform;
            footerRect.anchorMin = new Vector2(0.5f, 0f);
            footerRect.anchorMax = new Vector2(0.5f, 0f);
            footerRect.anchoredPosition = new Vector2(0f, 24f);
            footerRect.sizeDelta = new Vector2(900f, 24f);


            // Build #491 (Jesse 2026-12-22): creator card,
            // bottom-left — Jesse's Batman profile picture and
            // exact creator name.
            Texture2D creatorTex = Resources.Load<Texture2D>("Creator/JesseBatman");
            if (creatorTex != null)
            {
                GameObject creatorGO = new GameObject("CreatorPortrait");
                creatorGO.transform.SetParent(canvasObj.transform, false);
                RawImage creatorImage = creatorGO.AddComponent<RawImage>();
                creatorImage.texture = creatorTex;
                creatorImage.raycastTarget = false;
                RectTransform creatorRect = creatorGO.GetComponent<RectTransform>();
                creatorRect.anchorMin = Vector2.zero;
                creatorRect.anchorMax = Vector2.zero;
                creatorRect.pivot = Vector2.zero;
                creatorRect.anchoredPosition = new Vector2(18f, 18f);
                creatorRect.sizeDelta = new Vector2(96f, 96f);
            }
            Text creatorText = CreateText(canvasObj.transform, "CreatorName",
                "Creator\nJesse Middleton A.K.A. Batman", 17,
                new Color(1f, 0.85f, 0.4f, 1f), TextAnchor.LowerLeft);
            RectTransform creatorTextRect = creatorText.rectTransform;
            creatorTextRect.anchorMin = Vector2.zero;
            creatorTextRect.anchorMax = Vector2.zero;
            creatorTextRect.pivot = Vector2.zero;
            creatorTextRect.anchoredPosition = new Vector2(124f, 18f);
            creatorTextRect.sizeDelta = new Vector2(340f, 56f);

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
            go.AddComponent<Image>();
            Button button = go.AddComponent<Button>();
            // 2026-11-30 (Jesse, GoF2 screenshots): beveled contour
            // face — rounded corners, orange gradient, bright top
            // highlight, dark bottom shadow, thin light border.
            // SpriteSwap states live in BeveledButtonStyle; the
            // old flat ColorBlock tints are not used.
            BeveledButtonStyle.Apply(button);
            // v6: button click SFX (covers Continue / New Game / Quit).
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
