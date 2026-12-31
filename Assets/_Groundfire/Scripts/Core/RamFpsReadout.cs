using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// 2026-12-28 (Jesse): small RAM/FPS readout so he can see
    /// how much memory the game actually uses on his phone
    /// ("How much ram does GroundFire use" / "Yes" to a readout,
    /// then "Add setting to toggle readout on/off").
    ///
    /// Top-left corner, two small lines, raycast-transparent so
    /// it never blocks a button; STOP and every HUD control stay
    /// exactly where they were. Updates twice a second (the
    /// readout itself must not cause the lag it measures).
    /// FPS is averaged over the update window using unscaled
    /// time, so pause/menu still read true.
    ///
    /// Toggle: Options (Settings) bottom row "RAM/FPS: ON/OFF",
    /// persisted in PlayerPrefs, applies live. Default OFF (Jesse, 2026-12-28):
    /// auto off until the user turns it on with the Options
    /// toggle. An explicit toggle choice persists.
    /// </summary>
    public class RamFpsReadout : MonoBehaviour
    {
        private const string PrefsKey = "gf_ram_fps_readout";

        private static RamFpsReadout instance;

        /// <summary>Persisted on/off. Default OFF (see summary).</summary>
        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt(PrefsKey, 0) != 0; }
            set
            {
                PlayerPrefs.SetInt(PrefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (instance != null)
                {
                    instance.ApplyVisibility();
                }
            }
        }

        private GameObject rootObj;
        private Text label;
        private float windowTime;
        private int windowFrames;
        private float shownFps;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("RamFpsReadout");
            instance = go.AddComponent<RamFpsReadout>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildUI();
            ApplyVisibility();
        }

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("RamFpsCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above HUD/menus so it stays readable in Options
            // too; raycast-transparent, so it blocks nothing.
            canvas.sortingOrder = 250;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            rootObj = new GameObject("RamFpsPanel", typeof(RectTransform));
            rootObj.transform.SetParent(canvasObj.transform, false);
            RectTransform rect = rootObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(8f, -8f);
            rect.sizeDelta = new Vector2(340f, 72f);
            Image bg = rootObj.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.45f);
            bg.raycastTarget = false;

            GameObject textObj = new GameObject("RamFpsText", typeof(RectTransform));
            textObj.transform.SetParent(rootObj.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);
            label = textObj.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 18;
            label.color = new Color(0.85f, 1f, 0.85f, 1f);
            label.alignment = TextAnchor.UpperLeft;
            label.raycastTarget = false;
            label.text = "RAM/FPS…";
        }

        private void ApplyVisibility()
        {
            if (rootObj != null)
            {
                rootObj.SetActive(Enabled);
            }
            windowTime = 0f;
            windowFrames = 0;
        }

        private void Update()
        {
            if (!Enabled)
            {
                return;
            }
            windowTime += Time.unscaledDeltaTime;
            windowFrames++;
            if (windowTime < 0.5f)
            {
                return;
            }
            shownFps = windowFrames / windowTime;
            windowTime = 0f;
            windowFrames = 0;

            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            long reserved = Profiler.GetTotalReservedMemoryLong();
            long mono = Profiler.GetMonoUsedSizeLong();
            int deviceMb = SystemInfo.systemMemorySize;

            label.text =
                "FPS " + shownFps.ToString("0")
                + "   RAM " + Mb(allocated) + " / " + Mb(reserved) + " MB\n"
                + "Mono " + Mb(mono) + " MB   Device " + deviceMb + " MB\n"
                + PerformanceGovernor.RungLabel + "\n" + AudioManager.MusicDebug;
        }

        private static string Mb(long bytes)
        {
            return (bytes / (1024f * 1024f)).ToString("0");
        }
    }
}
