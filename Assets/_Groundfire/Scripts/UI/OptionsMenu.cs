using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Options menu (2026-12-01, Jesse): the game's settings panel —
    /// movement input (virtual-joystick buttons or gyroscope tilt
    /// steering) and audio (music / sound volume sliders + mute
    /// toggles). One shared panel, opened from the main menu and
    /// from the pause menu (same pattern as the mod browser: it
    /// opens over the caller, and CLOSE reveals the caller again;
    /// from pause the game stays paused, timeScale 0).
    ///
    /// Own canvas (sortingOrder 100: above the pause menu 40 and
    /// the main menu 60, below the mod browser 110 and the save
    /// slot picker 120 — it never opens at the same time as those).
    /// Singleton, code-built UI (legacy UnityEngine.UI only), no
    /// art assets. Every choice persists in PlayerPrefs the moment
    /// it changes (the game's settings pattern, like AUTODOCK) and
    /// applies live — no Apply button, no restart.
    ///
    /// Controls: BUTTONS (default) is the current virtual joystick;
    /// GYROSCOPE hides the stick and steers by tilt instead
    /// (MobileControls.SetMovementInput; the tilt maps onto the
    /// same steer/throttle InputProvider reads, so driving /
    /// flying / diving all respond). CALIBRATE GYRO re-centres the
    /// tilt — the phone's current tilt becomes level. A device with
    /// no gyroscope falls back to Buttons and the gyro row says so.
    ///
    /// Audio: the sliders write AudioManager.MusicVolume /
    /// SfxVolume (0..1); the mute toggles write MusicMuted /
    /// SfxMuted. Muting keeps the slider value, so unmuting
    /// restores it. The SFX channel covers every one-shot plus the
    /// engine hum; music covers every track (menu, default,
    /// per-vehicle, per-mod). The MUSIC toggle (build #177) picks
    /// the music source — VEHICLE (the equipped vehicle's own
    /// track, the default) or GAME DEFAULT (the world's default
    /// track even when the vehicle has its own) — via
    /// AudioManager.MusicGameDefault; it applies live in-game and
    /// never touches the menu track.
    ///
    /// Auto target (build #206, Jesse): two independent toggles,
    /// DESTINATION (the lock target) and MINING ASTEROIDS, each
    /// ON / OFF on its own via AutoTargetSettings; both default
    /// ON. They apply live to the turrets' acquire and the main
    /// guns' aim assist — see AutoTargetSettings for what each
    /// one does.
    ///
    /// Auto building maneuvering (2026-12-15, Jesse, build
    /// #392 / v384): one full-width ON / OFF toggle via
    /// BuildingManeuverSettings, default ON. OFF stops the
    /// ship auto-steering around buildings; the swept
    /// stop-and-slide backstop stays (see that class).
    ///
    /// Sound page (2026-12-18, Jesse, build #402): PAGE 2 of
    /// this panel (SOUND button beside CLOSE in Page 1's
    /// bottom row, PAGE 1 button in Page 2's bottom row —
    /// moved in line with the other buttons, build #404) —
    /// one 0-100% slider per
    /// major sound-effect category (AudioManager.SoundCategory:
    /// primary / secondary / turret / auto fire / enemy fire, driving,
    /// flying, boost, explosions, impacts, voices, UI clicks,
    /// rewards, water/diving, ambience, seasonal, special FX),
    /// two columns (nine + eight). Each persists in PlayerPrefs the
    /// moment it moves, defaults to 100%, and multiplies under
    /// the Page 1 SOUND master slider / mute. Sliders are
    /// silent — no preview sounds, so the main menu stays free
    /// of gameplay SFX (paging buttons keep the usual UI click).
    /// RESET ALL 100% restores every category. Build #417
    /// (Jesse 2026-12-19): an ENEMY FIRE SOUND ON / OFF toggle
    /// button sits in the free cell under the right slider
    /// column — OFF silences enemy shots, slider value kept.
    ///
    /// Control scheme (2026-12-02, build #49, Jesse): a picker
    /// with one preset per source game — Groundfire (today's
    /// scheme, the default), Galaxy on Fire 1, Galaxy on Fire 2,
    /// Galaxy on Fire 3: Manticore, Space Commander, Crash Drive 2
    /// (MobileControls.ControlScheme). Tapping one persists it in
    /// PlayerPrefs and applies it live through
    /// MobileControls.SetControlScheme (layout, steering input,
    /// fire behaviour); the BUTTONS / GYROSCOPE toggle above stays
    /// as a live steering override and shows the scheme's steering
    /// after a pick.
    /// </summary>
    public class OptionsMenu : MonoBehaviour
    {
        private static OptionsMenu instance;
        public static OptionsMenu Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("OptionsMenu");
                    instance = go.AddComponent<OptionsMenu>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>True while the options panel is open.</summary>
        public bool IsShowing { get; private set; }

        private static readonly Color panelColor = new Color(0.07f, 0.08f, 0.10f, 0.97f);
        private static readonly Color buttonColor = new Color(0.85f, 0.55f, 0.10f, 1f);
        private static readonly Color buttonHighlighted = new Color(1f, 0.68f, 0.20f, 1f);
        private static readonly Color buttonPressed = new Color(0.65f, 0.42f, 0.08f, 1f);
        private static readonly Color unselectedColor = new Color(0.16f, 0.16f, 0.19f, 1f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1f);
        private static readonly Color mutedColor = new Color(0.65f, 0.65f, 0.62f, 1f);
        private static readonly Color titleColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color sliderTrackColor = new Color(0.05f, 0.06f, 0.08f, 1f);
        private static readonly Color sliderFillColor = new Color(0.85f, 0.55f, 0.10f, 1f);

        private GameObject optionsObj;
        private Button buttonsButton;
        private Button gyroButton;
        private Button calibrateButton;
        private Text gyroStatusText;
        private Slider musicSlider;
        private Slider sfxSlider;
        private Text musicValueText;
        private Text sfxValueText;
        private Button muteMusicButton;
        private Button muteSfxButton;
        private Text muteMusicLabel;
        private Text muteSfxLabel;
        // 2026-12-06 (Jesse, build #177): music source toggle —
        // the equipped vehicle's own track or the game's default
        // music (see AudioManager.MusicGameDefault).
        private Button musicSourceButton;
        private Text musicSourceLabel;
        // 2026-12-07 (Jesse, build #206): auto-target toggles —
        // DESTINATION (the lock target) and MINING ASTEROIDS,
        // each on/off on its own (see AutoTargetSettings).
        private Button autoTargetDestButton;
        private Text autoTargetDestLabel;
        private Button autoTargetMiningButton;
        private Text autoTargetMiningLabel;
        // 2026-12-15 (Jesse, build #392 / v384): auto building
        // maneuvering toggle (see BuildingManeuverSettings).
        private Button buildingManeuverButton;
        private Text buildingManeuverLabel;
        // 2026-12-02 (build #50): last gyro-ready state seen, so
        // Update can flip the status line the moment calibration
        // lands instead of waiting for the next tap.
        private bool lastGyroReady;
        // 2026-12-02 (build #49): control-scheme picker — six
        // buttons in MobileControls.ControlScheme enum order
        // (Groundfire, GOF 1, GOF 2, GOF 3, Space Commander,
        // Crash Drive 2) plus the one-line description of the
        // selected scheme.
        private Button[] schemeButtons;
        private Text schemeDescText;
        // 2026-12-18 (Jesse, build #402): Page 2 SOUND — the
        // page container (covers Page 1 while shown), one slider
        // + % readout per AudioManager.SoundCategory.
        private GameObject soundPageObj;
        private Slider[] soundSliders;
        private Text[] soundValueTexts;
        // 2026-12-19 (Jesse, build #417): enemy fire sound
        // on/off toggle on Page 2 SOUND.
        private Button enemyFireToggleButton;
        private Text enemyFireToggleLabel;
        // 2026-12-28 (Jesse): RAM/FPS readout on/off toggle,
        // bottom row centre (see RamFpsReadout). Default OFF.
        private Button ramFpsToggleButton;
        private Text ramFpsToggleLabel;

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
            optionsObj.SetActive(false);
            IsShowing = false;
        }

        /// <summary>Opens the panel. Values are refreshed on every
        /// open so the sliders, toggles and movement buttons always
        /// show the persisted choice.</summary>
        public void Show()
        {
            // Always open on Page 1 (the SOUND page is one tap).
            SetSoundPageShowing(false);
            Refresh();
            if (optionsObj != null)
            {
                optionsObj.SetActive(true);
            }
            IsShowing = true;
        }

        /// <summary>Hides the panel. Nothing is written on close —
        /// every choice already persisted when it was tapped.</summary>
        public void Hide()
        {
            if (optionsObj != null)
            {
                optionsObj.SetActive(false);
            }
            IsShowing = false;
        }

        private void Update()
        {
            // 2026-12-02 (build #50): the gyro calibration lands
            // asynchronously (Update poll in MobileControls) while
            // this panel is open — flip the status line from
            // "calibrating…" to the ready text the moment it lands.
            // Refresh is idempotent, and this only fires on change.
            if (IsShowing)
            {
                bool ready = MobileControls.GyroReady;
                if (ready != lastGyroReady)
                {
                    lastGyroReady = ready;
                    Refresh();
                }
            }
        }

        private void OnCloseClicked()
        {
            Hide();
        }

        // 2026-12-18 (Jesse, build #402): paging between Page 1
        // (controls / audio master / schemes) and Page 2 SOUND
        // (per-category volumes). Page 2 is an opaque sheet over
        // Page 1 inside the same panel, so no Page 1 button can
        // be tapped through it and nothing overlaps.
        private void SetSoundPageShowing(bool showing)
        {
            if (soundPageObj != null)
            {
                soundPageObj.SetActive(showing);
            }
            if (showing)
            {
                RefreshSoundPage();
            }
        }

        private void OnSoundPageClicked()
        {
            SetSoundPageShowing(true);
        }

        private void OnOptionsPageClicked()
        {
            SetSoundPageShowing(false);
        }

        private void OnSoundSliderChanged(int categoryIndex, float value)
        {
            // Silent on purpose: no preview blast, so opening
            // this from the main menu plays no gameplay SFX.
            AudioManager.SetSoundVolume(
                (AudioManager.SoundCategory)categoryIndex, value);
            if (soundValueTexts != null
                && categoryIndex < soundValueTexts.Length
                && soundValueTexts[categoryIndex] != null)
            {
                soundValueTexts[categoryIndex].text =
                    Mathf.RoundToInt(value * 100f) + "%";
            }
        }

        private void OnEnemyFireToggleClicked()
        {
            AudioManager.EnemyFireEnabled =
                !AudioManager.EnemyFireEnabled;
            RefreshSoundPage();
        }

        private void OnResetSoundClicked()
        {
            for (int i = 0; i < AudioManager.SoundCategoryCount; i++)
            {
                AudioManager.SetSoundVolume(
                    (AudioManager.SoundCategory)i, 1f);
            }
            AudioManager.EnemyFireEnabled = true;
            RefreshSoundPage();
        }

        private void RefreshSoundPage()
        {
            if (enemyFireToggleLabel != null)
            {
                enemyFireToggleLabel.text = "ENEMY FIRE SOUND: "
                    + (AudioManager.EnemyFireEnabled ? "ON" : "OFF");
            }
            SetToggleButton(enemyFireToggleButton,
                AudioManager.EnemyFireEnabled);
            if (soundSliders == null)
            {
                return;
            }
            for (int i = 0; i < soundSliders.Length; i++)
            {
                float value = AudioManager.GetSoundVolume(
                    (AudioManager.SoundCategory)i);
                if (soundSliders[i] != null)
                {
                    // Fires OnSoundSliderChanged with the same
                    // value — idempotent, like the Page 1 sliders.
                    soundSliders[i].value = value;
                }
                if (soundValueTexts[i] != null)
                {
                    soundValueTexts[i].text =
                        Mathf.RoundToInt(value * 100f) + "%";
                }
            }
        }

        private void OnMovementButtonsClicked()
        {
            MobileControls.SetMovementInput(MobileControls.MovementInput.Buttons);
            Refresh();
        }

        private void OnMovementGyroClicked()
        {
            MobileControls.SetMovementInput(MobileControls.MovementInput.Gyroscope);
            Refresh();
        }

        private void OnCalibrateClicked()
        {
            // 2026-12-02 (build #50): CalibrateGyro reports whether
            // a reading actually landed — no more claiming success
            // when the sensor has not produced one yet.
            bool ok = MobileControls.CalibrateGyro();
            if (gyroStatusText != null)
            {
                gyroStatusText.text = ok
                    ? "Calibrated — this tilt is now level."
                    : "No gyro reading yet — hold still a moment and tap CALIBRATE again.";
            }
        }

        // 2026-12-02 (build #49): control-scheme picker — one
        // handler per button (the file's named-method pattern),
        // all through the same pick path: persist + apply live,
        // then refresh the highlights and description.
        private void OnSchemeClicked(MobileControls.ControlScheme scheme)
        {
            MobileControls.SetControlScheme(scheme);
            Refresh();
        }

        private void OnSchemeGroundfireClicked()
        {
            OnSchemeClicked(MobileControls.ControlScheme.Groundfire);
        }

        private void OnSchemeGof1Clicked()
        {
            OnSchemeClicked(MobileControls.ControlScheme.GalaxyOnFire1);
        }

        private void OnSchemeGof2Clicked()
        {
            OnSchemeClicked(MobileControls.ControlScheme.GalaxyOnFire2);
        }

        private void OnSchemeGof3Clicked()
        {
            OnSchemeClicked(MobileControls.ControlScheme.GalaxyOnFire3);
        }

        private void OnSchemeSpaceCommanderClicked()
        {
            OnSchemeClicked(MobileControls.ControlScheme.SpaceCommander);
        }

        private void OnSchemeCrashDrive2Clicked()
        {
            OnSchemeClicked(MobileControls.ControlScheme.CrashDrive2);
        }

        private void OnMusicSliderChanged(float value)
        {
            AudioManager.MusicVolume = value;
            if (musicValueText != null)
            {
                musicValueText.text = Mathf.RoundToInt(value * 100f) + "%";
            }
        }

        private void OnSfxSliderChanged(float value)
        {
            AudioManager.SfxVolume = value;
            if (sfxValueText != null)
            {
                sfxValueText.text = Mathf.RoundToInt(value * 100f) + "%";
            }
        }

        private void OnMuteMusicClicked()
        {
            AudioManager.MusicMuted = !AudioManager.MusicMuted;
            Refresh();
        }

        private void OnMuteSfxClicked()
        {
            AudioManager.SfxMuted = !AudioManager.SfxMuted;
            Refresh();
        }

        // 2026-12-06 (Jesse, build #177): flip the music source
        // between the vehicle's own track and the game's default
        // music. Persists in PlayerPrefs and applies live (the
        // AudioManager crossfades to the new track in-game).
        private void OnMusicSourceClicked()
        {
            AudioManager.MusicGameDefault = !AudioManager.MusicGameDefault;
            Refresh();
        }

        // 2026-12-07 (Jesse, build #206): flip one auto-target
        // toggle. Persists in PlayerPrefs and applies live (the
        // turrets' next acquire and the guns' next shot read it).
        private void OnAutoTargetDestClicked()
        {
            AutoTargetSettings.Destination = !AutoTargetSettings.Destination;
            Refresh();
        }

        private void OnAutoTargetMiningClicked()
        {
            AutoTargetSettings.Mining = !AutoTargetSettings.Mining;
            Refresh();
        }

        // 2026-12-15 (Jesse, build #392 / v384): flip auto
        // building maneuvering. Persists in PlayerPrefs and
        // applies live (the next movement frame reads it; OFF
        // zeroes any in-flight avoidance signal at once).
        private void OnBuildingManeuverClicked()
        {
            BuildingManeuverSettings.Enabled =
                !BuildingManeuverSettings.Enabled;
            Refresh();
        }

        // 2026-12-28 (Jesse): flip the RAM/FPS readout.
        // Persists in PlayerPrefs and applies live.
        private void OnRamFpsToggleClicked()
        {
            RamFpsReadout.Enabled = !RamFpsReadout.Enabled;
            Refresh();
        }

        private void Refresh()
        {
            bool gyroSupported = MobileControls.GyroscopeSupported;
            bool gyroMode = MobileControls.CurrentMovementInput == MobileControls.MovementInput.Gyroscope;
            SetToggleButton(buttonsButton, !gyroMode);
            SetToggleButton(gyroButton, gyroMode);
            if (gyroButton != null)
            {
                // No gyro on the device: the button reads dead and
                // cannot be picked (SetMovementInput would fall back
                // to Buttons anyway).
                gyroButton.interactable = gyroSupported;
            }
            if (calibrateButton != null)
            {
                calibrateButton.interactable = gyroSupported && gyroMode;
            }
            if (gyroStatusText != null)
            {
                if (!gyroSupported)
                {
                    gyroStatusText.text = "This device has no gyroscope — buttons only.";
                }
                else if (gyroMode && !MobileControls.GyroReady)
                {
                    // 2026-12-02 (build #50): the calibration lands
                    // asynchronously — say so instead of leaving the
                    // player guessing why tilting does nothing yet.
                    gyroStatusText.text = "Gyro: calibrating — hold the phone still a moment…";
                }
                else if (gyroMode)
                {
                    // 2026-12-02 (build #50): calibrate in the hold
                    // you play in. The old "hold it upright" line
                    // was the trap: calibrated upright but played
                    // reclined, the ship sat at +0.8 constant
                    // throttle before any input.
                    gyroStatusText.text = "Tilt the phone to steer: roll to turn, push forward to speed up. In the sky, tilt back to climb and forward to descend; return to level to level out. Hold the phone how you will play and tap CALIBRATE to set level.";
                }
                else
                {
                    gyroStatusText.text = "Buttons: steer with the left stick.";
                }
            }
            // 2026-12-02 (build #49): scheme picker — the selected
            // button reads orange, the rest dark (the same toggle
            // language as BUTTONS / GYROSCOPE above); the line under
            // the grid names what the selected scheme changes.
            if (schemeButtons != null)
            {
                for (int i = 0; i < schemeButtons.Length; i++)
                {
                    SetToggleButton(schemeButtons[i],
                        (MobileControls.ControlScheme)i == MobileControls.CurrentControlScheme);
                }
            }
            if (schemeDescText != null)
            {
                schemeDescText.text = MobileControls.ControlSchemeDescription(
                    MobileControls.CurrentControlScheme);
            }
            if (musicSlider != null)
            {
                // Setting value fires onValueChanged, which writes
                // the same value back — idempotent.
                musicSlider.value = AudioManager.MusicVolume;
            }
            if (sfxSlider != null)
            {
                sfxSlider.value = AudioManager.SfxVolume;
            }
            if (musicValueText != null)
            {
                musicValueText.text = Mathf.RoundToInt(AudioManager.MusicVolume * 100f) + "%";
            }
            if (sfxValueText != null)
            {
                sfxValueText.text = Mathf.RoundToInt(AudioManager.SfxVolume * 100f) + "%";
            }
            if (muteMusicLabel != null)
            {
                muteMusicLabel.text = "MUTE MUSIC: " + (AudioManager.MusicMuted ? "ON" : "OFF");
            }
            if (muteSfxLabel != null)
            {
                muteSfxLabel.text = "MUTE SOUND: " + (AudioManager.SfxMuted ? "ON" : "OFF");
            }
            // 2026-12-06 (Jesse, build #177): the music-source
            // toggle names the current choice — VEHICLE (the
            // equipped vehicle's own track) or GAME DEFAULT (the
            // world's default track even when the vehicle has one).
            if (musicSourceLabel != null)
            {
                musicSourceLabel.text = "MUSIC: " + (AudioManager.MusicGameDefault ? "GAME DEFAULT" : "VEHICLE");
            }
            // 2026-12-07 (Jesse, build #206): the auto-target
            // toggles name their own state — DESTINATION (the lock
            // target) and MINING ASTEROIDS, each ON or OFF on its
            // own. Both default ON.
            if (autoTargetDestLabel != null)
            {
                autoTargetDestLabel.text = "DESTINATION: " + (AutoTargetSettings.Destination ? "ON" : "OFF");
            }
            if (autoTargetMiningLabel != null)
            {
                autoTargetMiningLabel.text = "MINING ASTEROIDS: " + (AutoTargetSettings.Mining ? "ON" : "OFF");
            }
            // 2026-12-15 (Jesse, build #392 / v384): the auto
            // building maneuvering toggle names its state.
            // Default ON.
            if (buildingManeuverLabel != null)
            {
                buildingManeuverLabel.text =
                    "AUTO BUILDING MANEUVERING: "
                    + (BuildingManeuverSettings.Enabled ? "ON" : "OFF");
            }
            if (ramFpsToggleLabel != null)
            {
                ramFpsToggleLabel.text =
                    "RAM/FPS: " + (RamFpsReadout.Enabled ? "ON" : "OFF");
            }
            // 2026-12-02 (build #50): keep the Update flip in sync
            // so opening the panel never triggers a spurious refresh.
            lastGyroReady = MobileControls.GyroReady;
        }

        // Selected toggle = bright orange, unselected = dark (same
        // toggle language as the pause menu's INVERT PITCH row and
        // the save picker's active-slot highlight).
        private void SetToggleButton(Button button, bool selected)
        {
            if (button == null)
            {
                return;
            }
            Color color = selected ? buttonColor : unselectedColor;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = selected ? buttonHighlighted : new Color(0.25f, 0.25f, 0.28f, 1f);
            colors.pressedColor = buttonPressed;
            button.colors = colors;
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("OptionsMenuCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            optionsObj = new GameObject("Options", typeof(RectTransform));
            optionsObj.transform.SetParent(canvasObj.transform, false);
            RectTransform optionsRect = optionsObj.GetComponent<RectTransform>();
            optionsRect.anchorMin = Vector2.zero;
            optionsRect.anchorMax = Vector2.one;
            optionsRect.offsetMin = Vector2.zero;
            optionsRect.offsetMax = Vector2.zero;
            Image optionsDim = optionsObj.AddComponent<Image>();
            optionsDim.color = new Color(0f, 0f, 0f, 0.70f);

            GameObject panelGO = new GameObject("OptionsPanel", typeof(RectTransform));
            panelGO.transform.SetParent(optionsObj.transform, false);
            Image panelImage = panelGO.AddComponent<Image>();
            panelImage.color = panelColor;
            RectTransform panelRect = panelGO.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(480f, 690f);

            // Rows are top-anchored inside the 480x690 panel (the
            // PauseMenu pattern): y is measured down from the panel
            // top, x from the panel's left edge (480 wide). 690 tall
            // leaves 15 px top/bottom on the 720 reference — the
            // rows were compacted again in build #392 / v384 for
            // the AUTO BUILDING MANEUVERING toggle under AUTO
            // TARGET (CLOSE now ends at 662);
            // scheme section (build #49) needed the room, and the
            // audio rows below it are 38 px instead of 46 with
            // 6 px gaps (build #177 needed the room for the
            // music-source row). Build #206 tightened every row
            // again to make room for the AUTO TARGET section at
            // the bottom: title 40, controls rows 40, gyro status
            // 24, scheme label 20, scheme rows 38, scheme desc 24,
            // audio label 20, audio rows 34 — all gaps still 6 px;
            // CLOSE ends at 684, 6 px from the panel bottom.
            Text title = CreateText(panelGO.transform, "OPTIONS", 34, titleColor, TextAnchor.MiddleCenter);
            PlaceTop(title.rectTransform, 16f, 464f, 10f, 44f);

            Text controlsLabel = CreateText(panelGO.transform, "CONTROLS", 20, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(controlsLabel.rectTransform, 16f, 464f, 48f, 66f);

            buttonsButton = CreateButton(panelGO.transform, "BUTTONS", 22);
            PlaceTop(buttonsButton.GetComponent<RectTransform>(), 16f, 228f, 70f, 106f);
            buttonsButton.onClick.AddListener(OnMovementButtonsClicked);

            gyroButton = CreateButton(panelGO.transform, "GYROSCOPE", 22);
            PlaceTop(gyroButton.GetComponent<RectTransform>(), 232f, 464f, 70f, 106f);
            gyroButton.onClick.AddListener(OnMovementGyroClicked);

            calibrateButton = CreateButton(panelGO.transform, "CALIBRATE GYRO", 22);
            PlaceTop(calibrateButton.GetComponent<RectTransform>(), 16f, 464f, 110f, 146f);
            calibrateButton.onClick.AddListener(OnCalibrateClicked);

            gyroStatusText = CreateText(panelGO.transform, string.Empty, 16, mutedColor, TextAnchor.UpperLeft);
            PlaceTop(gyroStatusText.rectTransform, 16f, 464f, 150f, 172f);

            // 2026-12-02 (build #49): CONTROL SCHEME picker — one
            // preset per source game, two rows of three (144 px
            // wide, 8 px gaps, 16 pt labels — "CRASH DRIVE 2" is
            // the longest and fits). The selected button reads
            // orange; the line under the grid describes it.
            Text schemeLabel = CreateText(panelGO.transform, "CONTROL SCHEME", 20, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(schemeLabel.rectTransform, 16f, 464f, 176f, 194f);

            schemeButtons = new Button[6];
            schemeButtons[0] = CreateButton(panelGO.transform, "GROUNDFIRE", 16);
            PlaceTop(schemeButtons[0].GetComponent<RectTransform>(), 16f, 160f, 198f, 232f);
            schemeButtons[0].onClick.AddListener(OnSchemeGroundfireClicked);
            schemeButtons[1] = CreateButton(panelGO.transform, "GOF 1", 16);
            PlaceTop(schemeButtons[1].GetComponent<RectTransform>(), 168f, 312f, 198f, 232f);
            schemeButtons[1].onClick.AddListener(OnSchemeGof1Clicked);
            schemeButtons[2] = CreateButton(panelGO.transform, "GOF 2", 16);
            PlaceTop(schemeButtons[2].GetComponent<RectTransform>(), 320f, 464f, 198f, 232f);
            schemeButtons[2].onClick.AddListener(OnSchemeGof2Clicked);
            schemeButtons[3] = CreateButton(panelGO.transform, "GOF 3", 16);
            PlaceTop(schemeButtons[3].GetComponent<RectTransform>(), 16f, 160f, 236f, 270f);
            schemeButtons[3].onClick.AddListener(OnSchemeGof3Clicked);
            schemeButtons[4] = CreateButton(panelGO.transform, "SPACE CMDR", 16);
            PlaceTop(schemeButtons[4].GetComponent<RectTransform>(), 168f, 312f, 236f, 270f);
            schemeButtons[4].onClick.AddListener(OnSchemeSpaceCommanderClicked);
            schemeButtons[5] = CreateButton(panelGO.transform, "CRASH DRIVE 2", 16);
            PlaceTop(schemeButtons[5].GetComponent<RectTransform>(), 320f, 464f, 236f, 270f);
            schemeButtons[5].onClick.AddListener(OnSchemeCrashDrive2Clicked);

            schemeDescText = CreateText(panelGO.transform, string.Empty, 14, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(schemeDescText.rectTransform, 16f, 464f, 274f, 294f);

            Text audioLabel = CreateText(panelGO.transform, "AUDIO", 20, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(audioLabel.rectTransform, 16f, 464f, 298f, 316f);

            musicSlider = CreateSliderRow(panelGO.transform, "MUSIC", 320f, 350f, out musicValueText);
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            sfxSlider = CreateSliderRow(panelGO.transform, "SOUND", 354f, 384f, out sfxValueText);
            sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);

            muteMusicButton = CreateButton(panelGO.transform, "MUTE MUSIC: OFF", 22);
            PlaceTop(muteMusicButton.GetComponent<RectTransform>(), 16f, 464f, 388f, 420f);
            muteMusicLabel = muteMusicButton.GetComponentInChildren<Text>();
            muteMusicButton.onClick.AddListener(OnMuteMusicClicked);

            muteSfxButton = CreateButton(panelGO.transform, "MUTE SOUND: OFF", 22);
            PlaceTop(muteSfxButton.GetComponent<RectTransform>(), 16f, 464f, 424f, 456f);
            muteSfxLabel = muteSfxButton.GetComponentInChildren<Text>();
            muteSfxButton.onClick.AddListener(OnMuteSfxClicked);

            // 2026-12-06 (Jesse, build #177): music source — one
            // full-width toggle like MUTE MUSIC above; the label
            // names the current choice. VEHICLE = the equipped
            // vehicle's own track (today's behaviour, the default);
            // GAME DEFAULT = the world's default track even when
            // the vehicle has its own.
            musicSourceButton = CreateButton(panelGO.transform, "MUSIC: VEHICLE", 22);
            PlaceTop(musicSourceButton.GetComponent<RectTransform>(), 16f, 464f, 460f, 492f);
            musicSourceLabel = musicSourceButton.GetComponentInChildren<Text>();
            musicSourceButton.onClick.AddListener(OnMusicSourceClicked);

            // 2026-12-07 (Jesse, build #206): AUTO TARGET — two
            // independent toggles, one row, half-width each (the
            // BUTTONS / GYROSCOPE pattern): DESTINATION (the lock
            // target) and MINING ASTEROIDS. 16 pt like the scheme
            // buttons — "MINING ASTEROIDS: OFF" is the longest
            // label and fits the half-width slot. Each names its
            // own state (ON / OFF); both default ON.
            Text autoTargetLabel = CreateText(panelGO.transform, "AUTO TARGET", 20, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(autoTargetLabel.rectTransform, 16f, 464f, 496f, 514f);

            autoTargetDestButton = CreateButton(panelGO.transform, "DESTINATION: ON", 16);
            PlaceTop(autoTargetDestButton.GetComponent<RectTransform>(), 16f, 228f, 518f, 554f);
            autoTargetDestLabel = autoTargetDestButton.GetComponentInChildren<Text>();
            autoTargetDestButton.onClick.AddListener(OnAutoTargetDestClicked);

            autoTargetMiningButton = CreateButton(panelGO.transform, "MINING ASTEROIDS: ON", 16);
            PlaceTop(autoTargetMiningButton.GetComponent<RectTransform>(), 232f, 464f, 518f, 554f);
            autoTargetMiningLabel = autoTargetMiningButton.GetComponentInChildren<Text>();
            autoTargetMiningButton.onClick.AddListener(OnAutoTargetMiningClicked);

            // 2026-12-15 (Jesse, build #392 / v384): AUTO
            // BUILDING MANEUVERING — one full-width toggle
            // under AUTO TARGET (rows above compacted to fit;
            // no rect overlaps another, CLOSE keeps its own
            // row). 18 pt: the ON/OFF label fits the width.
            Text buildingManeuverSectionLabel = CreateText(panelGO.transform, "BUILDINGS", 20, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(buildingManeuverSectionLabel.rectTransform, 16f, 464f, 560f, 578f);

            buildingManeuverButton = CreateButton(panelGO.transform, "AUTO BUILDING MANEUVERING: ON", 18);
            PlaceTop(buildingManeuverButton.GetComponent<RectTransform>(), 16f, 464f, 582f, 618f);
            buildingManeuverLabel = buildingManeuverButton.GetComponentInChildren<Text>();
            buildingManeuverButton.onClick.AddListener(OnBuildingManeuverClicked);

            // 2026-12-18 (Jesse, build #404): SOUND > in line
            // with the other buttons — bottom row beside CLOSE,
            // the BUTTONS / GYROSCOPE half-width pattern (edges
            // 16 / 464 like every full-width row above), instead
            // of the old top-right corner slot.
            // 2026-12-28 (Jesse): bottom row is now thirds
            // (the CONTROL SCHEME grid edges 16 / 464) so the
            // RAM/FPS readout toggle sits centre between CLOSE
            // and SOUND > — no row moves, no rect overlaps.
            Button closeButton = CreateButton(panelGO.transform, "CLOSE", 20);
            PlaceTop(closeButton.GetComponent<RectTransform>(), 16f, 122f, 624f, 662f);
            closeButton.onClick.AddListener(OnCloseClicked);

            ramFpsToggleButton = CreateButton(panelGO.transform, "RAM/FPS: OFF", 16);
            PlaceTop(ramFpsToggleButton.GetComponent<RectTransform>(), 128f, 234f, 624f, 662f);
            ramFpsToggleLabel = ramFpsToggleButton.GetComponentInChildren<Text>();
            ramFpsToggleButton.onClick.AddListener(OnRamFpsToggleClicked);

            Button customControlsButton = CreateButton(panelGO.transform, "CUSTOM CONTROLS", 13);
            PlaceTop(customControlsButton.GetComponent<RectTransform>(), 240f, 296f, 624f, 662f);
            Button modTutorialsButton = CreateButton(panelGO.transform, "MOD TUTORIALS", 11);
            PlaceTop(modTutorialsButton.GetComponent<RectTransform>(), 300f, 356f, 624f, 662f);
            modTutorialsButton.onClick.AddListener(() => ModTutorials.Instance.Open());
            customControlsButton.onClick.AddListener(() => CustomControls.Instance.Open());
            Button soundPageButton = CreateButton(panelGO.transform, "SOUND >", 20);
            PlaceTop(soundPageButton.GetComponent<RectTransform>(), 362f, 464f, 624f, 662f);
            soundPageButton.onClick.AddListener(OnSoundPageClicked);

            BuildSoundPage(panelGO.transform);
        }

        // 2026-12-18 (Jesse, build #402): Page 2 SOUND — an
        // opaque sheet filling the panel (built last, so it
        // draws and raycasts over Page 1), title on the top row,
        // seventeen category sliders in two
        // columns (nine + eight; each cell 216 wide, 56 tall:
        // label + % line over the slider), RESET + CLOSE below
        // row. Every rect is disjoint; the sheet hides Page 1's
        // CLOSE, so Page 2 carries its own.
        private void BuildSoundPage(Transform panel)
        {
            soundPageObj = new GameObject("SoundPage", typeof(RectTransform));
            soundPageObj.transform.SetParent(panel, false);
            RectTransform sheetRect = soundPageObj.GetComponent<RectTransform>();
            sheetRect.anchorMin = Vector2.zero;
            sheetRect.anchorMax = Vector2.one;
            sheetRect.offsetMin = Vector2.zero;
            sheetRect.offsetMax = Vector2.zero;
            Image sheet = soundPageObj.AddComponent<Image>();
            sheet.color = panelColor;

            Text title = CreateText(soundPageObj.transform, "SOUND", 34, titleColor, TextAnchor.MiddleCenter);
            PlaceTop(title.rectTransform, 16f, 464f, 10f, 44f);

            Text hint = CreateText(soundPageObj.transform,
                "Each slider sits under the Page 1 SOUND master volume.",
                14, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(hint.rectTransform, 16f, 464f, 48f, 74f);

            int count = AudioManager.SoundCategoryCount;
            soundSliders = new Slider[count];
            soundValueTexts = new Text[count];
            for (int i = 0; i < count; i++)
            {
                int column = i / 9;
                int row = i % 9;
                float x = column == 0 ? 16f : 248f;
                float y = 80f + row * 60f;
                soundSliders[i] = CreateSoundSlider(
                    soundPageObj.transform,
                    AudioManager.SoundCategoryLabel(
                        (AudioManager.SoundCategory)i),
                    x, y, out soundValueTexts[i]);
                int categoryIndex = i;
                soundSliders[i].onValueChanged.AddListener(
                    delegate(float value)
                    {
                        OnSoundSliderChanged(categoryIndex, value);
                    });
            }

            // 2026-12-19 (Jesse, build #417): enemy fire sound
            // ON / OFF toggle in the free cell under the right
            // slider column (right column has eight sliders,
            // ending y 556; left ends y 616; bottom row y 628)
            // — disjoint from every slider and button.
            enemyFireToggleButton = CreateButton(
                soundPageObj.transform, "ENEMY FIRE SOUND: ON", 16);
            PlaceTop(enemyFireToggleButton.GetComponent<RectTransform>(),
                248f, 464f, 564f, 612f);
            enemyFireToggleLabel =
                enemyFireToggleButton.GetComponentInChildren<Text>();
            enemyFireToggleButton.onClick.AddListener(
                OnEnemyFireToggleClicked);

            // 2026-12-18 (Jesse, build #404): < PAGE 1 in line
            // with the other buttons — bottom row thirds (the
            // CONTROL SCHEME grid edges 16 / 464), RESET left,
            // return centre, CLOSE right.
            Button resetButton = CreateButton(soundPageObj.transform, "RESET ALL 100%", 16);
            PlaceTop(resetButton.GetComponent<RectTransform>(), 16f, 160f, 628f, 666f);
            resetButton.onClick.AddListener(OnResetSoundClicked);

            Button optionsPageButton = CreateButton(soundPageObj.transform, "< PAGE 1", 20);
            PlaceTop(optionsPageButton.GetComponent<RectTransform>(), 168f, 312f, 628f, 666f);
            optionsPageButton.onClick.AddListener(OnOptionsPageClicked);

            Button closeButton = CreateButton(soundPageObj.transform, "CLOSE", 22);
            PlaceTop(closeButton.GetComponent<RectTransform>(), 320f, 464f, 628f, 666f);
            closeButton.onClick.AddListener(OnCloseClicked);

            soundPageObj.SetActive(false);
        }

        // One Page 2 category cell: label left + % right on the
        // top line, slider under it. Cell is 216 x 56 at (x, y)
        // in panel coordinates (PlaceTop space).
        private Slider CreateSoundSlider(Transform parent, string label,
            float x, float y, out Text valueText)
        {
            GameObject cellGO = new GameObject(label + "Cell", typeof(RectTransform));
            cellGO.transform.SetParent(parent, false);
            PlaceTop(cellGO.GetComponent<RectTransform>(), x, x + 216f, y, y + 56f);

            Text labelText = CreateText(cellGO.transform, label, 15, textColor, TextAnchor.MiddleLeft);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 1f);
            labelRect.anchorMax = new Vector2(0f, 1f);
            labelRect.pivot = new Vector2(0f, 1f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(162f, 22f);

            valueText = CreateText(cellGO.transform, "100%", 15, textColor, TextAnchor.MiddleRight);
            RectTransform valueRect = valueText.rectTransform;
            valueRect.anchorMin = new Vector2(1f, 1f);
            valueRect.anchorMax = new Vector2(1f, 1f);
            valueRect.pivot = new Vector2(1f, 1f);
            valueRect.anchoredPosition = Vector2.zero;
            valueRect.sizeDelta = new Vector2(52f, 22f);

            GameObject sliderGO = new GameObject(label + "Slider", typeof(RectTransform));
            sliderGO.transform.SetParent(cellGO.transform, false);
            RectTransform sliderRect = sliderGO.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0f);
            sliderRect.anchorMax = new Vector2(1f, 0f);
            sliderRect.offsetMin = new Vector2(0f, 2f);
            sliderRect.offsetMax = new Vector2(0f, 30f);

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.transition = Selectable.Transition.None;

            GameObject bgGO = new GameObject("Background", typeof(RectTransform));
            bgGO.transform.SetParent(sliderGO.transform, false);
            Image bgImage = bgGO.AddComponent<Image>();
            bgImage.color = sliderTrackColor;
            RectTransform bgRect = bgGO.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            GameObject fillAreaGO = new GameObject("FillArea", typeof(RectTransform));
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform fillAreaRect = fillAreaGO.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(8f, 6f);
            fillAreaRect.offsetMax = new Vector2(-8f, -6f);

            GameObject fillGO = new GameObject("Fill", typeof(RectTransform));
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            Image fillImage = fillGO.AddComponent<Image>();
            fillImage.color = sliderFillColor;
            RectTransform fillRect = fillGO.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            slider.fillRect = fillRect;

            GameObject handleAreaGO = new GameObject("HandleArea", typeof(RectTransform));
            handleAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform handleAreaRect = handleAreaGO.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 6f);
            handleAreaRect.offsetMax = new Vector2(-8f, -6f);

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            Image handleImage = handleGO.AddComponent<Image>();
            handleImage.color = textColor;
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(26f, 32f);
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;

            return slider;
        }

        // Top-anchored placement inside the panel: xMin/xMax from the
        // panel's left edge, yTop/yBottom down from the panel top.
        private static void PlaceTop(RectTransform rect, float xMin, float xMax, float yTop, float yBottom)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(xMin, -yBottom);
            rect.offsetMax = new Vector2(xMax - 480f, -yTop);
        }

        // One volume row: a label on the left, a slider in the
        // middle, a % readout on the right. Returns the Slider; the
        // % Text comes out through valueText.
        private Slider CreateSliderRow(Transform parent, string label, float yTop, float yBottom, out Text valueText)
        {
            GameObject rowGO = new GameObject(label + "Row", typeof(RectTransform));
            rowGO.transform.SetParent(parent, false);
            PlaceTop(rowGO.GetComponent<RectTransform>(), 16f, 464f, yTop, yBottom);

            Text labelText = CreateText(rowGO.transform, label, 22, textColor, TextAnchor.MiddleLeft);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0.5f);
            labelRect.anchorMax = new Vector2(0f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(100f, 40f);

            valueText = CreateText(rowGO.transform, "100%", 22, textColor, TextAnchor.MiddleRight);
            RectTransform valueRect = valueText.rectTransform;
            valueRect.anchorMin = new Vector2(1f, 0.5f);
            valueRect.anchorMax = new Vector2(1f, 0.5f);
            valueRect.pivot = new Vector2(1f, 0.5f);
            valueRect.anchoredPosition = Vector2.zero;
            valueRect.sizeDelta = new Vector2(68f, 40f);

            GameObject sliderGO = new GameObject(label + "Slider", typeof(RectTransform));
            sliderGO.transform.SetParent(rowGO.transform, false);
            RectTransform sliderRect = sliderGO.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0f);
            sliderRect.anchorMax = new Vector2(1f, 1f);
            sliderRect.offsetMin = new Vector2(108f, 4f);
            sliderRect.offsetMax = new Vector2(-76f, -4f);

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.transition = Selectable.Transition.None;

            GameObject bgGO = new GameObject("Background", typeof(RectTransform));
            bgGO.transform.SetParent(sliderGO.transform, false);
            Image bgImage = bgGO.AddComponent<Image>();
            bgImage.color = sliderTrackColor;
            RectTransform bgRect = bgGO.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            GameObject fillAreaGO = new GameObject("FillArea", typeof(RectTransform));
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform fillAreaRect = fillAreaGO.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(8f, 6f);
            fillAreaRect.offsetMax = new Vector2(-8f, -6f);

            GameObject fillGO = new GameObject("Fill", typeof(RectTransform));
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            Image fillImage = fillGO.AddComponent<Image>();
            fillImage.color = sliderFillColor;
            RectTransform fillRect = fillGO.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            slider.fillRect = fillRect;

            GameObject handleAreaGO = new GameObject("HandleArea", typeof(RectTransform));
            handleAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform handleAreaRect = handleAreaGO.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(8f, 6f);
            handleAreaRect.offsetMax = new Vector2(-8f, -6f);

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            Image handleImage = handleGO.AddComponent<Image>();
            handleImage.color = textColor;
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(30f, 44f);
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImage;

            return slider;
        }

        private static Font UiFont()
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Text CreateText(Transform parent, string content, int fontSize, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject("Text", typeof(RectTransform));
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

        private static Button CreateButton(Transform parent, string label, int fontSize)
        {
            GameObject go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = buttonColor;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = buttonColor;
            colors.highlightedColor = buttonHighlighted;
            colors.pressedColor = buttonPressed;
            button.colors = colors;
            // Button click SFX (same as the pause menu's buttons).
            button.onClick.AddListener(AudioManager.PlayClick);

            Text labelText = CreateText(go.transform, label, fontSize, textColor, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
