using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Groundfire
{
    /// <summary>
    /// Build #541 (Jesse, 2026-12-24): "Need double the
    /// framerate ability, lagging."
    ///
    /// Root cause found first: nothing in the project ever set
    /// Application.targetFrameRate. On Android Unity's platform
    /// default caps the game at 30 fps no matter how fast the
    /// phone is, so Jesse's 120 Hz S25 Ultra was being held to
    /// 30. This governor now:
    ///
    /// 1. Raises the frame-rate cap to the display's own refresh
    ///    rate (clamped 60..120) and keeps vSync off, so the
    ///    game can actually run at 60-120 fps.
    /// 2. Adapts URP render scale / MSAA on a quality ladder so
    ///    heavy scenes (Black Hole arena, towns, 60-fighter
    ///    fights) hold a smooth frame rate instead of lagging:
    ///    sustained fps under the floor steps DOWN one rung
    ///    (render scale first, then MSAA 4x -> 2x -> 1x);
    ///    sustained headroom steps back UP, so quiet scenes
    ///    return to full resolution + 4x MSAA on their own.
    ///    Very high-resolution phones start one or two rungs
    ///    down instead of spending their first seconds lagging
    ///    at full QHD+ with HDR + 4x MSAA.
    /// 3. Caps Time.maximumDeltaTime at 0.1 s (Unity default
    ///    0.333 s): after a hitch the physics/AI catch-up burst
    ///    was up to a third of a second of steps in one frame,
    ///    which reads as a second, worse stutter.
    ///
    /// No gameplay content changes. Hitches (loading, travel,
    /// save writes) and paused time never trigger a step down:
    /// frames longer than 0.25 s are ignored and sampling
    /// pauses while timeScale is 0.
    /// </summary>
    public class PerformanceGovernor : MonoBehaviour
    {
        // Quality ladder, best first: (URP render scale, MSAA).
        private static readonly float[] LadderScale =
            { 1.00f, 0.92f, 0.85f, 0.78f, 0.70f, 0.63f, 0.56f, 0.45f, 0.38f };
        private static readonly int[] LadderMsaa =
            { 4, 4, 2, 2, 2, 1, 1, 1, 1 };

        private const float SampleWindowSeconds = 0.3f; // v652 whole-game FPS: faster reaction
        private const float ChangeCooldownSeconds = 0.5f; // v652
        private const float HitchFrameSeconds = 0.25f;

        private static PerformanceGovernor instance;

        private UniversalRenderPipelineAsset urpAsset;
        private int ladderLevel;
        private float refreshRate = 60f;
        private float sampleTime;
        private int sampleFrames;
        private float cooldownUntil;
        private int headroomWindows;
        private float nextMemCheckAt;
        private float nextMemReliefAt;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            // Frame-rate cap: the display's own refresh rate.
            // Screen.currentResolution can report 0 very early
            // on some Android builds; 60 is the safe floor.
            double refresh = 0.0;
            try
            {
                refresh = Screen.currentResolution
                    .refreshRateRatio.value;
            }
            catch
            {
                refresh = 0.0;
            }
            int cap = refresh > 1.0
                ? Mathf.Clamp(Mathf.RoundToInt((float)refresh),
                    60, 120)
                : 60;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = cap;
            Time.maximumDeltaTime = 0.05f; // v653: max ~2 physics steps after a hitch (was 0.1 = 5-step catch-up spiral)

            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("PerformanceGovernor");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PerformanceGovernor>();
            instance.refreshRate = cap;
        }

        public static string RungLabel
        {
            get
            {
                return instance == null ? "Gov -"
                    : "Gov " + instance.ladderLevel + "/"
                    + (LadderScale.Length - 1) + " x"
                    + LadderScale[instance.ladderLevel]
                        .ToString("0.00");
            }
        }

        private void Start()
        {
            urpAsset = GraphicsSettings.currentRenderPipeline
                as UniversalRenderPipelineAsset;
            if (urpAsset == null)
            {
                urpAsset = QualitySettings.renderPipeline
                    as UniversalRenderPipelineAsset;
            }
            // Start rung by pixel count: full-res HDR + 4x MSAA
            // at QHD+ (4M+ px) is the heaviest common case.
            long pixels = (long)Screen.width * Screen.height;
            ladderLevel = pixels > 3500000L ? 2
                : pixels > 2200000L ? 1 : 0;
            ApplyLadder();
            cooldownUntil = Time.unscaledTime + 2f;
            Debug.Log("[Performance] cap " + refreshRate
                + " fps, " + Screen.width + "x" + Screen.height
                + ", ladder rung " + ladderLevel
                + " (renderScale " + LadderScale[ladderLevel]
                + ", MSAA " + LadderMsaa[ladderLevel] + "x)");
        }

        private void ApplyLadder()
        {
            if (urpAsset == null)
            {
                return;
            }
            urpAsset.renderScale = LadderScale[ladderLevel];
            urpAsset.msaaSampleCount = LadderMsaa[ladderLevel];
        }

        private void Update()
        {
            if (urpAsset == null || Time.timeScale <= 0f)
            {
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f)
            {
                return;
            }
            if (dt > HitchFrameSeconds)
            {
                // v653 (Jesse video 2026-12-31): sustained
                // ~233 ms frames (4 fps stretches, render
                // already pixelated = CPU-bound) were IGNORED
                // here as loading hitches, so the governor
                // never bottomed out, then 60 fps bursts
                // stepped it back UP and the render-target
                // realloc hitched again. Count a hitch frame
                // as a severe sample instead: clamp it into
                // the window so fps reads low and quality
                // drops/stays down.
                dt = HitchFrameSeconds;
            }
            sampleTime += dt;
            sampleFrames++;
            if (sampleTime < SampleWindowSeconds)
            {
                return;
            }
            float fps = sampleFrames / sampleTime;
            sampleTime = 0f;
            sampleFrames = 0;
            if (Time.unscaledTime < cooldownUntil)
            {
                return;
            }
            float floorFps = Mathf.Min(52f, refreshRate * 0.85f);
            float headroomFps = Mathf.Min(72f, refreshRate * 0.96f);
            if (fps < floorFps
                && ladderLevel < LadderScale.Length - 1)
            {
                // Severe shortfall (Jesse video 2026-12-28:
                // 11-31 fps): drop two rungs at once and
                // re-check sooner instead of ~15 s to bottom.
                int steps = fps < 25f ? 4
                    : fps < floorFps * 0.6f ? 2 : 1;
                ladderLevel = Mathf.Min(ladderLevel + steps,
                    LadderScale.Length - 1);
                headroomWindows = 0;
                ApplyLadder();
                cooldownUntil = Time.unscaledTime
                    + (steps > 1 ? 0.4f
                        : ChangeCooldownSeconds);
                Debug.Log("[Performance] " + fps.ToString("0")
                    + " fps: stepped down to rung " + ladderLevel
                    + " (renderScale " + LadderScale[ladderLevel]
                    + ", MSAA " + LadderMsaa[ladderLevel] + "x)");
            }
            else if (fps > headroomFps && ladderLevel > 0)
            {
                // Two good windows in a row before stepping
                // back up, so borderline scenes don't oscillate.
                headroomWindows++;
                if (headroomWindows >= 8) // v653: ~2.4 s sustained headroom before stepping up (was 2 windows; oscillation realloc-hitched)
                {
                    ladderLevel--;
                    headroomWindows = 0;
                    ApplyLadder();
                    cooldownUntil = Time.unscaledTime
                        + ChangeCooldownSeconds;
                    Debug.Log("[Performance] " + fps.ToString("0")
                        + " fps: stepped up to rung " + ladderLevel
                        + " (renderScale "
                        + LadderScale[ladderLevel]
                        + ", MSAA " + LadderMsaa[ladderLevel]
                        + "x)");
                }
            }
            else
            {
                headroomWindows = 0;
            }
            // v631 (Jesse video 2026-12-30): long high-
            // activity fights eventually crashed. If the
            // managed heap grows large, unload unused assets
            // and collect, at most once per 30 s, so memory
            // is reclaimed before the OS kills the game.
            if (Time.unscaledTime >= nextMemCheckAt)
            {
                nextMemCheckAt = Time.unscaledTime + 5f;
                long heap = System.GC.GetTotalMemory(false);
                if (heap > 700L * 1024L * 1024L
                    && Time.unscaledTime >= nextMemReliefAt)
                {
                    nextMemReliefAt = Time.unscaledTime + 30f;
                    Debug.Log("[Performance] heap "
                        + (heap / (1024 * 1024))
                        + " MB: unloading unused assets");
                    Resources.UnloadUnusedAssets();
                    System.GC.Collect();
                }
            }
        }
    }
}
