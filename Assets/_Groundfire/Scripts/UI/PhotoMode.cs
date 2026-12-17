using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Photo mode / action freeze (2026-11-30, Jesse — "the way Galaxy
    /// on Fire 2 does it"). FREEZE (HUD button next to PAUSE, or the
    /// PHOTO MODE row in the pause menu) freezes the action so the
    /// player can look around and take screenshots:
    ///
    /// - Enter: Time.timeScale = 0. Everything driven by scaled time
    ///   stops — the player vehicle (VehicleController returns early
    ///   on dt &lt;= 0), NPCs (NpcAI / RaiderAI use Time.deltaTime),
    ///   missiles, turrets, crush-depth ticks, the day/night cycle,
    ///   autopilot, mission timers (MissionManager checks timeScale).
    ///   The camera stays live: ChaseCamera runs on unscaled time
    ///   while photo mode is active, and free-look is forced on, so
    ///   touch-anywhere drag orbits (pinch zooms) around the frozen
    ///   vehicle. Music pauses (PauseMenu pattern); the HUD toast
    ///   runs on unscaled timers, so it still shows and fades.
    /// - SCREENSHOT: hides every UI element, lets one frame render
    ///   clean, captures it, and saves the PNG. On Android it goes
    ///   to the public gallery via MediaStore (Pictures/Groundfire/)
    ///   — no storage permission needed for the app's own images on
    ///   API 29+ — with a fallback to Application.persistentDataPath
    ///   if the MediaStore insert fails. A toast says where it went.
    /// - BACK: unfreezes and returns to the game exactly where it
    ///   was — same camera mode (free-look is restored to whatever
    ///   it was before entering), same vehicle state, gameplay
    ///   running again.
    ///
    /// Safety: Update exits photo mode cleanly if the world leaves
    /// its context (garage opens, main menu shows, dialogue opens,
    /// pause menu opens, player vehicle gone). OnDestroy restores
    /// timeScale = 1 if the object is ever destroyed mid-freeze
    /// (e.g. a scene reload from the death/autosave path), so the
    /// game can never soft-lock at timeScale 0.
    /// </summary>
    public class PhotoMode : MonoBehaviour
    {
        private static PhotoMode instance;
        public static PhotoMode Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("PhotoMode");
                    instance = go.AddComponent<PhotoMode>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>Creates the singleton if the scene did not (HUD calls this at boot).</summary>
        public static void EnsureExists()
        {
            PhotoMode mode = Instance;
        }

        /// <summary>True while a photo session is active (timeScale 0, camera live).</summary>
        public static bool IsPhotoModeActive
        {
            get { return instance != null && instance.IsActive; }
        }

        public bool IsActive { get; private set; }

        private GameObject canvasObj;
        private bool wasFreeLook;
        private bool capturing;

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

        private void OnDestroy()
        {
            // Safety net: never leave the game frozen if this object
            // is destroyed mid-session (scene reload on death/load).
            if (IsActive)
            {
                Time.timeScale = 1f;
            }
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (!IsActive)
            {
                return;
            }
            // The garage, main menu, dialogue, or pause menu taking
            // over ends the session cleanly instead of fighting it.
            if (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
            {
                Exit();
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                Exit();
                return;
            }
            if (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
            {
                Exit();
                return;
            }
            if (DialogueUI.IsDialogueOpen)
            {
                Exit();
                return;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                Exit();
                return;
            }
        }

        /// <summary>
        /// Freeze the action and open the photo session. Guards: not
        /// over the pause menu / garage / dialogue / main menu, and
        /// only with a live player vehicle in the world.
        /// </summary>
        public void Enter()
        {
            if (IsActive)
            {
                return;
            }
            if (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
            {
                return;
            }
            if (GarageUI.Instance != null && GarageUI.Instance.IsOpen)
            {
                return;
            }
            if (MainMenuUI.IsCreated && MainMenuUI.Instance.IsShowing)
            {
                return;
            }
            if (DialogueUI.IsDialogueOpen)
            {
                return;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return;
            }
            ChaseCamera camera = FindFirstObjectByType<ChaseCamera>();
            if (camera == null)
            {
                return;
            }

            // Build #397 (Jesse 2026-12-17): freezing for a photo
            // in space showed the land plane — reapply the
            // space/ground visibility split at freeze time so a
            // world built since the last safety-net pass (or any
            // slab the name collection missed) is hidden before
            // the shot, not up to a second after it.
            SpaceVisibility.Reapply();
            GroundVisibility.Reapply();
            IsActive = true;
            // Free-look on for the session (touch-anywhere orbit);
            // restored to whatever it was on exit.
            wasFreeLook = camera.FreeLookEnabled;
            camera.SetFreeLook(true);
            Time.timeScale = 0f;
            AudioManager.PauseMusic();
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(false);
            }
            SetVisible(true);
            if (HUD.IsCreated)
            {
                HUD.Instance.ShowMessage("Action frozen — drag anywhere to look around", 3f);
            }
        }

        /// <summary>
        /// Unfreeze and return to the game exactly where it was:
        /// same camera mode (free-look restored), same vehicle,
        /// gameplay running again.
        /// </summary>
        public void Exit()
        {
            if (!IsActive)
            {
                return;
            }
            IsActive = false;
            Time.timeScale = 1f;
            AudioManager.ResumeMusic();
            ChaseCamera camera = FindFirstObjectByType<ChaseCamera>();
            if (camera != null)
            {
                camera.SetFreeLook(wasFreeLook);
            }
            SetVisible(false);
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(InputProvider.UsingTouch);
            }
        }

        public void Toggle()
        {
            if (IsActive)
            {
                Exit();
            }
            else
            {
                Enter();
            }
        }

        /// <summary>Static convenience for exit hooks (garage / death paths).</summary>
        public static void ExitIfActive()
        {
            if (IsPhotoModeActive)
            {
                Instance.Exit();
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        private void OnScreenshotClicked()
        {
            if (capturing)
            {
                return;
            }
            AudioManager.PlayClick();
            StartCoroutine(CaptureScreenshotRoutine());
        }

        private void OnBackClicked()
        {
            AudioManager.PlayClick();
            Exit();
        }

        /// <summary>
        /// Clean capture: hide every UI element, let one frame render
        /// without them (WaitForEndOfFrame is frame-based, so it still
        /// runs at timeScale 0), capture that frame, save it, then
        /// restore the UI. If the session ended mid-capture (garage /
        /// death), the UI stays hidden — Exit() already restored the
        /// game — and only the toast is skipped.
        /// </summary>
        private IEnumerator CaptureScreenshotRoutine()
        {
            capturing = true;
            SetVisible(false);
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHudVisible(false);
            }
            yield return new WaitForEndOfFrame();

            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            byte[] png = null;
            if (tex != null)
            {
                png = tex.EncodeToPNG();
                Destroy(tex);
            }
            string savedTo = null;
            if (png != null && png.Length > 0)
            {
                savedTo = SaveScreenshotPng(png);
            }

            if (IsActive)
            {
                SetVisible(true);
                if (HUD.IsCreated)
                {
                    HUD.Instance.SetHudVisible(true);
                }
            }
            capturing = false;
            if (HUD.IsCreated)
            {
                if (savedTo != null)
                {
                    HUD.Instance.ShowMessage("Screenshot saved: " + savedTo, 3f);
                }
                else
                {
                    HUD.Instance.ShowMessage("Screenshot failed — nothing saved.", 3f);
                }
            }
        }

        /// <summary>
        /// Screenshot filename: Groundfire_yyyy-MM-dd_HH-mm-ss.png.
        /// Android first tries the public gallery (MediaStore,
        /// Pictures/Groundfire/); anything else — or a MediaStore
        /// failure — falls back to persistentDataPath.
        /// </summary>
        private string SaveScreenshotPng(byte[] png)
        {
            string fileName = "Groundfire_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".png";
            if (Application.platform == RuntimePlatform.Android)
            {
                string galleryPath = TrySaveToMediaStore(fileName, png);
                if (galleryPath != null)
                {
                    return galleryPath;
                }
            }
            string fallbackPath = Path.Combine(Application.persistentDataPath, fileName);
            try
            {
                File.WriteAllBytes(fallbackPath, png);
                return fallbackPath;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PhotoMode] Screenshot save failed: " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// Public-gallery save on Android via MediaStore (API 29+:
        /// no storage permission needed for the app's own images).
        /// Returns the gallery-relative path on success, null on any
        /// failure (caller falls back to persistentDataPath).
        /// </summary>
        private string TrySaveToMediaStore(string fileName, byte[] png)
        {
            try
            {
                AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null)
                {
                    return null;
                }
                AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver");
                if (resolver == null)
                {
                    return null;
                }

                AndroidJavaObject values = new AndroidJavaObject("android.content.ContentValues");
                values.Call<AndroidJavaObject>("put", "display_name", fileName);
                values.Call<AndroidJavaObject>("put", "mime_type", "image/png");
                values.Call<AndroidJavaObject>("put", "relative_path", "Pictures/Groundfire");

                AndroidJavaClass mediaImages = new AndroidJavaClass("android.provider.MediaStore$Images$Media");
                AndroidJavaObject externalUri = mediaImages.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                AndroidJavaObject uri = resolver.Call<AndroidJavaObject>("insert", externalUri, values);
                if (uri == null)
                {
                    return null;
                }

                AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri);
                if (stream == null)
                {
                    return null;
                }
                try
                {
                    stream.Call("write", png);
                    stream.Call("flush");
                }
                finally
                {
                    stream.Call("close");
                }
                return "Pictures/Groundfire/" + fileName;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PhotoMode] MediaStore save failed, falling back: " + e.Message);
                return null;
            }
        }

        // ---------- code-built UI (legacy UnityEngine.UI only, PauseMenu style) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("PhotoCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Top-centre label — no dim: the scene stays fully
            // visible, that is the point of photo mode.
            Text title = CreateText(canvasObj.transform, "PhotoTitle",
                "ACTION FROZEN — drag anywhere to look around", 26,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(0f, -56f);
            titleRect.offsetMax = new Vector2(0f, -12f);

            // Bottom-centre row: SCREENSHOT (teal, wide) + BACK
            // (amber, PauseMenu style). Both are Buttons, so the
            // touch-anywhere orbit rule leaves them alone.
            Button shotButton = CreateButton(canvasObj.transform, "ButtonScreenshot",
                "SCREENSHOT", 22, new Color(0.05f, 0.55f, 0.60f, 0.95f));
            RectTransform shotRect = shotButton.GetComponent<RectTransform>();
            shotRect.anchorMin = new Vector2(0.5f, 0f);
            shotRect.anchorMax = new Vector2(0.5f, 0f);
            shotRect.anchoredPosition = new Vector2(-130f, 48f);
            shotRect.sizeDelta = new Vector2(220f, 64f);
            shotButton.onClick.AddListener(OnScreenshotClicked);

            Button backButton = CreateButton(canvasObj.transform, "ButtonBack",
                "BACK", 24, new Color(0.85f, 0.55f, 0.10f, 1f));
            RectTransform backRect = backButton.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(0.5f, 0f);
            backRect.anchorMax = new Vector2(0.5f, 0f);
            backRect.anchoredPosition = new Vector2(110f, 48f);
            backRect.sizeDelta = new Vector2(140f, 64f);
            backButton.onClick.AddListener(OnBackClicked);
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

        private static Button CreateButton(Transform parent, string name, string label,
            int fontSize, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = new Color(
                Mathf.Min(1f, color.r + 0.15f), Mathf.Min(1f, color.g + 0.13f),
                Mathf.Min(1f, color.b + 0.10f), color.a);
            colors.pressedColor = new Color(
                color.r * 0.75f, color.g * 0.75f, color.b * 0.75f, color.a);
            button.colors = colors;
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
