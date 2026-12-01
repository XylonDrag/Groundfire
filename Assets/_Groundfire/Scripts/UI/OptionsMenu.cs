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
    /// per-vehicle, per-mod).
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

        private void OnCloseClicked()
        {
            Hide();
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
            MobileControls.CalibrateGyro();
            if (gyroStatusText != null)
            {
                gyroStatusText.text = "Calibrated — this tilt is now level.";
            }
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
                else if (gyroMode)
                {
                    gyroStatusText.text = "Tilt the phone to steer: roll to turn, tilt forward to speed up. Hold it upright and tap CALIBRATE to set level.";
                }
                else
                {
                    gyroStatusText.text = "Buttons: steer with the left stick.";
                }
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
            panelRect.sizeDelta = new Vector2(480f, 580f);

            // Rows are top-anchored inside the 480x580 panel (the
            // PauseMenu pattern): y is measured down from the panel
            // top, x from the panel's left edge (480 wide).
            Text title = CreateText(panelGO.transform, "OPTIONS", 34, titleColor, TextAnchor.MiddleCenter);
            PlaceTop(title.rectTransform, 16f, 464f, 12f, 64f);

            Text controlsLabel = CreateText(panelGO.transform, "CONTROLS", 20, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(controlsLabel.rectTransform, 16f, 464f, 70f, 96f);

            buttonsButton = CreateButton(panelGO.transform, "BUTTONS", 22);
            PlaceTop(buttonsButton.GetComponent<RectTransform>(), 16f, 228f, 102f, 154f);
            buttonsButton.onClick.AddListener(OnMovementButtonsClicked);

            gyroButton = CreateButton(panelGO.transform, "GYROSCOPE", 22);
            PlaceTop(gyroButton.GetComponent<RectTransform>(), 232f, 464f, 102f, 154f);
            gyroButton.onClick.AddListener(OnMovementGyroClicked);

            calibrateButton = CreateButton(panelGO.transform, "CALIBRATE GYRO", 22);
            PlaceTop(calibrateButton.GetComponent<RectTransform>(), 16f, 464f, 160f, 212f);
            calibrateButton.onClick.AddListener(OnCalibrateClicked);

            gyroStatusText = CreateText(panelGO.transform, string.Empty, 16, mutedColor, TextAnchor.UpperLeft);
            PlaceTop(gyroStatusText.rectTransform, 16f, 464f, 218f, 252f);

            Text audioLabel = CreateText(panelGO.transform, "AUDIO", 20, mutedColor, TextAnchor.MiddleLeft);
            PlaceTop(audioLabel.rectTransform, 16f, 464f, 258f, 284f);

            musicSlider = CreateSliderRow(panelGO.transform, "MUSIC", 290f, 342f, out musicValueText);
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            sfxSlider = CreateSliderRow(panelGO.transform, "SOUND", 348f, 400f, out sfxValueText);
            sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);

            muteMusicButton = CreateButton(panelGO.transform, "MUTE MUSIC: OFF", 22);
            PlaceTop(muteMusicButton.GetComponent<RectTransform>(), 16f, 464f, 406f, 458f);
            muteMusicLabel = muteMusicButton.GetComponentInChildren<Text>();
            muteMusicButton.onClick.AddListener(OnMuteMusicClicked);

            muteSfxButton = CreateButton(panelGO.transform, "MUTE SOUND: OFF", 22);
            PlaceTop(muteSfxButton.GetComponent<RectTransform>(), 16f, 464f, 464f, 516f);
            muteSfxLabel = muteSfxButton.GetComponentInChildren<Text>();
            muteSfxButton.onClick.AddListener(OnMuteSfxClicked);

            Button closeButton = CreateButton(panelGO.transform, "CLOSE", 22);
            PlaceTop(closeButton.GetComponent<RectTransform>(), 16f, 464f, 522f, 574f);
            closeButton.onClick.AddListener(OnCloseClicked);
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
