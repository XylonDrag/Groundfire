using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// In-game loading screen (2026-11-29, Jesse): shows the loading
    /// splash art while a New Game / Load runs, with a progress bar
    /// and LOADING text drawn by the game over the art's dark lower
    /// third (the bar is NOT baked into the art).
    ///
    /// How it works: the game is a single scene (MainScene) and the
    /// world builds synchronously in Awake/Start, so no code-built
    /// screen can paint before the first frame — the Unity splash /
    /// main menu cover app startup instead. The paintable loading
    /// moments are the New Game / Load transitions out of the save
    /// slot screen, so that is where this screen is used: SaveSlotUI
    /// starts Run() as a coroutine, which shows the screen, yields
    /// one frame so it actually paints, runs the load work, then
    /// hides. The screen blocks input while shown (full-screen
    /// GraphicRaycaster + backdrop) and hides cleanly — nothing is
    /// left active afterwards.
    ///
    /// The art is landscape 2048x1152 (2026-11-30: re-rendered
    /// from the portrait original at Jesse's "full screen"
    /// request) and the game is landscape
    /// (defaultScreenOrientation = LandscapeLeft, reference
    /// 1280x720), so the art is shown full-screen cover — 16:9,
    /// exactly the reference aspect, no pillars, no distortion.
    /// RawImage + Texture2D, the project's established pattern
    /// (no Sprite imports exist in the tree). If the texture is
    /// missing, the screen still works: dark backdrop + bar +
    /// LOADING text, no crash.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public const string LoadingArtPath = "Splash/groundfire_splash_loading";

        private static LoadingScreen instance;
        public static LoadingScreen Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("LoadingScreen");
                    instance = go.AddComponent<LoadingScreen>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        /// <summary>
        /// The last exception a Run / RunAsync work step threw, as
        /// "ExceptionType: message" (truncated for toast use — the
        /// full exception still goes to the log at the record site),
        /// or null when the last run succeeded. Callers that must
        /// tell a build failure from a success read this after the
        /// yield (their own result flags stay the primary signal;
        /// this is the diagnostic net for throws that escape the
        /// work's own handling — the v88 Vossk bounce died exactly
        /// there, with no toast and no LastBuildError).
        /// </summary>
        public static string LastError { get; private set; }

        /// <summary>One-line "Type: message" for a failure, cut to
        /// toast length. The builder / stage name is prepended by
        /// the caller (see VosskWorld.FormatStepError).</summary>
        internal static string FormatError(System.Exception e)
        {
            if (e == null)
            {
                return "Unknown error";
            }
            string message = e.Message ?? string.Empty;
            if (message.Length > 120)
            {
                message = message.Substring(0, 120) + "…";
            }
            return e.GetType().Name + ": " + message;
        }

        public bool IsShowing { get; private set; }

        private GameObject canvasObj;
        private Image barFill;
        private Text statusText;
        private Text loadingLabel;
        private Text errorText;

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

        /// <summary>
        /// Shows the loading screen with the given status line and
        /// the bar at a small staged value. The bar cannot animate
        /// while the load work runs (no frames render during
        /// synchronous work) — callers set progress at stages only
        /// when their work is split across frames.
        /// </summary>
        public void Show(string status)
        {
            IsShowing = true;
            ResetErrorState();
            SetProgress(0.25f, status);
            SetVisible(true);
        }

        /// <summary>
        /// 2026-12-09 (build #314 — the v312 save/load failure):
        /// a load that throws used to hide and leave the menu up
        /// with no sign of what failed — the error lived only in
        /// LastError / logcat, which Jesse cannot read on his
        /// phone. Show the failure on the screen itself (red
        /// exception + "tap anywhere to return") and hold it
        /// until WaitForErrorDismiss returns, so the exact error
        /// is readable / screenshot-able on the device.
        /// </summary>
        public void ShowError(string error)
        {
            try
            {
                if (loadingLabel != null)
                {
                    loadingLabel.text = "LOAD FAILED";
                }
                if (barFill != null)
                {
                    barFill.fillAmount = 0f;
                    barFill.color = new Color(0.85f, 0.15f, 0.10f, 1f);
                }
                if (statusText != null)
                {
                    statusText.gameObject.SetActive(false);
                }
                if (errorText != null)
                {
                    errorText.text = (error ?? "Unknown error")
                        + "\nTap anywhere to return to the menu.";
                    errorText.gameObject.SetActive(true);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[LoadingScreen] ShowError failed: " + FormatError(e));
            }
        }

        /// <summary>
        /// 2026-12-09 (build #314): waits for the player to tap
        /// the error away, or 30 s — so the error screen can
        /// never stick. The 0.5 s minimum keeps a rapid
        /// double-tap on the slot from dismissing the error
        /// before it is readable. Polled input, not a UI button:
        /// the backdrop blocks raycasts, so a Button here would
        /// never fire. realtimeSinceStartup, so the timeout
        /// works even if the game is paused.
        /// </summary>
        public IEnumerator WaitForErrorDismiss()
        {
            float shownAt = Time.realtimeSinceStartup;
            while (true)
            {
                float shownFor = Time.realtimeSinceStartup - shownAt;
                if (shownFor > 0.5f)
                {
                    if (Input.GetMouseButtonDown(0))
                    {
                        yield break;
                    }
                    if (Input.touchCount > 0
                        && Input.GetTouch(0).phase == TouchPhase.Began)
                    {
                        yield break;
                    }
                }
                if (shownFor > 30f)
                {
                    yield break;
                }
                yield return null;
            }
        }

        private void ResetErrorState()
        {
            if (errorText != null)
            {
                errorText.gameObject.SetActive(false);
            }
            if (statusText != null)
            {
                statusText.gameObject.SetActive(true);
            }
            if (loadingLabel != null)
            {
                loadingLabel.text = "LOADING";
            }
            if (barFill != null)
            {
                barFill.color = new Color(0.85f, 0.55f, 0.10f, 1f);
            }
        }

        public void SetProgress(float progress, string status)
        {
            if (barFill != null)
            {
                barFill.fillAmount = Mathf.Clamp01(progress);
            }
            if (statusText != null && status != null)
            {
                statusText.text = status;
            }
        }

        public void Hide()
        {
            IsShowing = false;
            SetVisible(false);
        }

        /// <summary>
        /// Coroutine wrapper for a load: show the screen, yield one
        /// frame so it paints, run the (synchronous) work, yield one
        /// frame, hide. Start it on the caller's MonoBehaviour:
        /// StartCoroutine(LoadingScreen.Run(() => { ... }, "Loading…")).
        ///
        /// 2026-12-02 (build 24 — the Vossk build hang): the work
        /// used to run bare, so a throw inside it killed this
        /// coroutine with the screen still up — the player sat on
        /// a frozen loading screen ("Building the Vossk
        /// homeworld…") with no way out. The screen now ALWAYS
        /// hides (finally), and the exception is logged here.
        /// The exception is NOT rethrown: a caller cannot catch
        /// across a yield (C# forbids yield inside a try with a
        /// catch), so a rethrow would kill the caller's coroutine
        /// before its own failure handling (e.g. the save slot's
        /// "could not be loaded" line, or the trip's
        /// LastBuildError check). Callers detect the failure
        /// through their own result flags, and through
        /// LastError (2026-12-04, build 89 — the swallow used to
        /// be silent except for the log, so a caller that had to
        /// act on the failure had no signal to read).
        /// 2026-12-09 (build #314 — the v312 save/load failure):
        /// the swallow was still invisible on the phone
        /// (LastError only in logcat), so a failed load now
        /// shows the error on the screen itself until tapped
        /// (or 30 s) — see ShowError / WaitForErrorDismiss.
        /// </summary>
        public static IEnumerator Run(Action work, string status)
        {
            LastError = null;
            Instance.Show(status);
            // One frame so the splash + bar actually render before
            // the synchronous load work blocks the main thread.
            yield return null;
            bool failed = false;
            try
            {
                if (work != null)
                {
                    work();
                }
            }
            catch (System.Exception e)
            {
                LastError = FormatError(e);
                Debug.LogException(e);
                failed = true;
            }
            if (failed)
            {
                // 2026-12-09 (build #314 — the v312 save/load
                // failure): the throw used to hide here and leave
                // the menu up with no sign of what failed, so the
                // exact exception was invisible on the phone.
                // Show it on the screen until tapped (or 30 s)
                // so Jesse can read / screenshot it and report
                // it. Driven manually (MoveNext in a try) like
                // RunAsync: a throw in the dismiss wait is
                // caught and the screen still hides (the build-24
                // guarantee), and the yield stays outside the
                // try — C# forbids yield inside a try with a
                // catch.
                Instance.ShowError(LastError);
                IEnumerator dismiss = Instance.WaitForErrorDismiss();
                while (true)
                {
                    bool moved;
                    try
                    {
                        moved = dismiss.MoveNext();
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[LoadingScreen] Error dismiss wait failed: "
                            + FormatError(e));
                        break;
                    }
                    if (!moved)
                    {
                        break;
                    }
                    yield return dismiss.Current;
                }
            }
            HideSafely();
            yield return null;
        }

        /// <summary>
        /// Coroutine wrapper for a load that is itself a coroutine
        /// (the Vossk world build, split across frames so the bar
        /// moves and the game never sits frozen on one frame — see
        /// VosskWorld.EnsureBuiltAsync). Same hide guarantee as
        /// Run: the screen always hides, even if the work throws.
        /// <para>
        /// 2026-12-04 (build 89 — the v88 Vossk bounce): the work
        /// used to be yielded directly ("yield return work"), so a
        /// throw inside it propagated out of the yield and killed
        /// the caller's coroutine before its failure handling — the
        /// gate's LastBuildError check never ran, the player sat
        /// in Terran with no toast and no diagnosis. The work is
        /// now driven manually (MoveNext in a try): its own yields
        /// pass straight through (null / WaitForSeconds / nested
        /// IEnumerator), a throw is recorded in LastError and
        /// swallowed, and the screen always hides (finally). A
        /// caller cannot catch across a yield, so this wrapper is
        /// the only guard around a build step's throw path: don't
        /// inline a bare yield return of the work elsewhere.
        /// </para>
        /// </summary>
        public static IEnumerator RunAsync(IEnumerator work, string status)
        {
            LastError = null;
            Instance.Show(status);
            // One frame so the splash + bar actually render before
            // the work starts.
            yield return null;
            System.IDisposable disposable = work as System.IDisposable;
            try
            {
                if (work != null)
                {
                    while (true)
                    {
                        bool moved;
                        try
                        {
                            moved = work.MoveNext();
                        }
                        catch (System.Exception e)
                        {
                            LastError = FormatError(e);
                            Debug.LogException(e);
                            break;
                        }
                        if (!moved)
                        {
                            break;
                        }
                        yield return work.Current;
                    }
                }
            }
            finally
            {
                if (disposable != null)
                {
                    disposable.Dispose();
                }
                HideSafely();
            }
            yield return null;
        }

        /// <summary>Hide the screen; a failure to hide is logged,
        /// never thrown (a throwing finally would mask the work's
        /// own error).</summary>
        private static void HideSafely()
        {
            try
            {
                Instance.Hide();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[LoadingScreen] Hide failed: " + FormatError(e));
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        private void BuildUI()
        {
            canvasObj = new GameObject("LoadingCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above everything: garage (100), slot UI (70), menu (60).
            canvas.sortingOrder = 200;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Dark backdrop — behind the art; only visible if
            // the art texture is missing.
            GameObject backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(canvasObj.transform, false);
            Image backdropImage = backdrop.AddComponent<Image>();
            backdropImage.color = new Color(0.05f, 0.04f, 0.04f, 1f);
            RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            // 2026-11-30 (Jesse: full-screen splash): landscape
            // art 2048x1152, full-screen cover.
            Texture2D art = Resources.Load<Texture2D>(LoadingArtPath);
            GameObject artGO = new GameObject("SplashImage");
            artGO.transform.SetParent(canvasObj.transform, false);
            RawImage artImage = artGO.AddComponent<RawImage>();
            artImage.texture = art;
            artImage.color = Color.white;
            RectTransform artRect = artGO.GetComponent<RectTransform>();
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.offsetMin = Vector2.zero;
            artRect.offsetMax = Vector2.zero;

            // LOADING + bar + status sit in the art's dark lower
            // third (bottom 240 of the 720-tall image -> anchored
            // y -360..-120, centred).
            loadingLabel = CreateText(canvasObj.transform, "LoadingLabel", "LOADING", 26,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform loadingRect = loadingLabel.rectTransform;
            loadingRect.anchorMin = new Vector2(0.5f, 0.5f);
            loadingRect.anchorMax = new Vector2(0.5f, 0.5f);
            loadingRect.anchoredPosition = new Vector2(0f, -205f);
            loadingRect.sizeDelta = new Vector2(400f, 34f);

            GameObject barBgGO = new GameObject("ProgressBarBg");
            barBgGO.transform.SetParent(canvasObj.transform, false);
            Image barBg = barBgGO.AddComponent<Image>();
            barBg.color = new Color(0.10f, 0.10f, 0.12f, 0.95f);
            RectTransform barBgRect = barBgGO.GetComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0.5f, 0.5f);
            barBgRect.anchorMax = new Vector2(0.5f, 0.5f);
            barBgRect.anchoredPosition = new Vector2(0f, -250f);
            barBgRect.sizeDelta = new Vector2(340f, 16f);

            GameObject barFillGO = new GameObject("ProgressBarFill");
            barFillGO.transform.SetParent(barBgGO.transform, false);
            barFill = barFillGO.AddComponent<Image>();
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillOrigin = 0;
            barFill.fillAmount = 0.25f;
            barFill.color = new Color(0.85f, 0.55f, 0.10f, 1f);
            RectTransform barFillRect = barFillGO.GetComponent<RectTransform>();
            barFillRect.anchorMin = Vector2.zero;
            barFillRect.anchorMax = Vector2.one;
            barFillRect.offsetMin = Vector2.zero;
            barFillRect.offsetMax = Vector2.zero;

            statusText = CreateText(canvasObj.transform, "StatusText", string.Empty, 18,
                new Color(0.85f, 0.82f, 0.75f, 1f), TextAnchor.MiddleCenter);
            RectTransform statusRect = statusText.rectTransform;
            statusRect.anchorMin = new Vector2(0.5f, 0.5f);
            statusRect.anchorMax = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = new Vector2(0f, -295f);
            statusRect.sizeDelta = new Vector2(600f, 26f);

            // 2026-12-09 (build #314): the load-failure text —
            // red, wide, wraps to ~3 lines (the error is up to
            // ~140 chars). Hidden by default; ShowError fills
            // it and hides the status line. Centred at -310 so
            // it clears the bar above (-250) and stays on screen.
            errorText = CreateText(canvasObj.transform, "ErrorText", string.Empty, 20,
                new Color(1f, 0.35f, 0.30f, 1f), TextAnchor.MiddleCenter);
            RectTransform errorRect = errorText.rectTransform;
            errorRect.anchorMin = new Vector2(0.5f, 0.5f);
            errorRect.anchorMax = new Vector2(0.5f, 0.5f);
            errorRect.anchoredPosition = new Vector2(0f, -310f);
            errorRect.sizeDelta = new Vector2(1000f, 80f);
            errorText.gameObject.SetActive(false);
        }

        private static Text CreateText(Transform parent, string name, string content,
            int fontSize, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchor;
            text.text = content;
            text.raycastTarget = false;
            return text;
        }
    }
}
