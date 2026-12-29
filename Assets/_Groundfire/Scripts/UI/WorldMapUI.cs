using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// WORLD MAP (build 36, Jesse): a top-down (x/z) schematic of the
    /// homeworld the player is standing in — "where you are on a map
    /// in relation to the whole world that you are in".
    ///
    /// Full-screen overlay in the galaxy-map picker's style (own
    /// Canvas, dim blocker that closes on tap, X close button, title):
    /// the ocean rect as the background, the land rect drawn on it
    /// with its shoreline edge, every town and station in the current
    /// world as a dot + name label coloured by the same kind rules
    /// the HUD station markers use (HUD.StationMarkerColor), a live
    /// player arrow showing position AND heading, the autopilot
    /// destination (gold ◆) and the tracked mission target (gold ★,
    /// the build-32 language). The jump gate and the stunt area sit
    /// outside the drawn rect, so they are labelled edge markers,
    /// never fake positions inside it. The CD2 stunt area (build #103:
    /// the exact LVL1 copy, plan origin world x 60000, rect x
    /// 60,000–61,500, z 0–1,500) is ~54 km east of the ocean's east
    /// edge — drawing it to scale would crush the homeworld to a
    /// sliver, so it is an edge marker instead ("STUNT AREA ▶"); the
    /// Terran stunt gate itself (-450, -450) IS inside the land rect
    /// and gets a real dot ("STUNT AREA", build 92 — Jesse named the
    /// gate).
    ///
    /// TAP-TO-TRAVEL (build 92, Jesse): tapping a dot or its
    /// label offers travel there ("Travel to X?") — towns go
    /// through TargetLockSystem.EngageTown, everything else
    /// through EngageDestination with the matching row from
    /// GetAutopilotDestinations (the stunt gate by its
    /// IsStuntGate flag, the jump gate by IsInterWorldGate,
    /// the target range and space stations by position).
    /// A tap on empty map does nothing. The prompt bar hides
    /// on close, on world change, and on ✕.
    /// Does NOT pause the game (same as the galaxy map).
    ///
    /// WIRING (MobileControls.cs, build 36): the WORLD MAP button
    /// calls Toggle() (closing the galaxy map first); the GALAXY MAP
    /// button / OpenGalaxyMap closes this map first; SetVisible(false)
    /// closes it with the rest of the modals; IsPickerOpen() counts
    /// it open (ring-course prompts hold while any modal is open).
    /// The map button poll (show = !ButtonsHidden && !GarageOpen)
    /// is what hides the button with HIDE BUTTONS — the same
    /// pattern as the MAP button, NOT the hideableButtons list.
    /// </summary>
    public class WorldMapUI : MonoBehaviour
    {
        private static WorldMapUI instance;
        public static WorldMapUI Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("WorldMapUI");
                    instance = go.AddComponent<WorldMapUI>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        public bool IsOpen { get { return mapRoot != null && mapRoot.activeSelf; } }

        // Build #356: while the garage is open the touch canvas
        // is hidden (flight HUD off), so a map opened from the
        // station screen parents to the garage canvas instead
        // and returns to the touch canvas on Close.
        private bool parentedToGarage;

        // Panel 1180x664 on the 1280x720 reference canvas
        // (2026-12-25, Jesse: clean up the world maps so the
        // locations don't look so clustered — the old 800x640
        // panel squeezed every label inside the ocean rect).
        // Map area: 16 px side padding, title + subtitle eat
        // 70 px at the top, legend 30 px at the bottom →
        // 1148 x 564. The ocean rect (10000 x 7700 m) fits at
        // scale 0.0732 → 732 x 564 px, leaving ~208 px of panel
        // margin on each side for labels to spread into; the
        // land rect (6000 x 3700) lands centred (2000 m ocean
        // margin on every side, so both rects share a centre).
        private const float PanelWidth = 1180f;
        private const float PanelHeight = 664f;
        private const float MapAreaSidePad = 16f;
        private const float MapAreaTop = 70f;
        private const float MapAreaBottom = 30f;
        private const float OceanWidthM = 10000f;
        private const float OceanHeightM = 7700f;
        private const float DotSize = 10f;
        private const int LabelFontSize = 12;
        private const float LabelHeight = 17f;
        private const float LabelGap = 6f;

        private static readonly Color PanelColor = new Color(0.08f, 0.10f, 0.14f, 0.95f);
        private static readonly Color OceanColor = new Color(0.05f, 0.16f, 0.28f, 1f);
        private static readonly Color LandColor = new Color(0.23f, 0.27f, 0.20f, 1f);
        private static readonly Color LandEdgeColor = new Color(0.55f, 0.60f, 0.42f, 1f);
        private static readonly Color AccentColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.80f, 0.10f, 1f);
        private static readonly Color PaleGoldColor = new Color(1f, 0.90f, 0.55f, 1f);
        private static readonly Color StuntGateColor = new Color(1f, 0.25f, 0.80f, 1f);
        private static readonly Color TargetRangeColor = new Color(1f, 0.55f, 0.20f, 1f);
        private static readonly Color GateEdgeColor = new Color(0.60f, 0.90f, 1f, 1f);
        private static readonly Color OffMapColor = new Color(0.70f, 0.70f, 0.70f, 1f);

        private GameObject mapRoot;
        private Text subtitleText;
        private RectTransform mapAreaRect;
        private RectTransform oceanRect;
        private float mapScale;
        private float mapPixelW;
        private float mapPixelH;
        private float mapAreaHalfW;
        private float mapAreaHalfH;
        private WorldId shownWorld = WorldId.Terran;
        private float shownWorldOffsetX;

        // Per-open dot/label objects (rebuilt on Open + world change).
        private readonly List<GameObject> dotObjects = new List<GameObject>();
        private readonly List<LabelEntry> labelEntries = new List<LabelEntry>();

        // 2026-12-04 (build #92, Jesse): tap-to-travel targets,
        // rebuilt with the dots on Open + world change.
        private enum TapKind { Town, StuntGate, InterWorldGate, Place }

        private struct TapTarget
        {
            public string displayName;
            public Vector3 worldPos;
            public TapKind kind;
            public TownId? town; // only when kind == Town
            public Vector2 dotPos; // map coords of the dot / label centre
            public RectTransform labelRect; // live rect — DeoverlapLabels moves it
            public bool isEdge;
        }

        private readonly List<TapTarget> tapTargets = new List<TapTarget>();
        private TapTarget pendingTarget;
        private bool hasPendingTarget;

        // Travel prompt bar (built once with the chrome).
        private GameObject travelPromptRoot;
        private Text travelPromptLabel;

        // Live markers, built once with the chrome, repositioned.
        private Text playerArrowText;
        private Text playerYouText;
        private RectTransform playerArrowRect;
        private Text destMarkerText;
        private Text destLabelText;
        private Text missionMarkerText;
        private Text missionLabelText;
        private string lastDestLabel = "\u0001";
        private string lastMissionLabel = "\u0001";

        private float markerTimer;
        private float worldCheckTimer;

        // Build #413 (Jesse: WORLD MAP froze the game on a new
        // game): towns grouped by world, built once. A rebuild
        // used to scan all 13,051 TownIds (Enum.GetValues
        // boxing + the WorldOf range chain) on every open.
        private static Dictionary<WorldId, List<TownId>> townsByWorld;

        private static List<TownId> TownsOf(WorldId world)
        {
            if (townsByWorld == null)
            {
                townsByWorld = new Dictionary<WorldId, List<TownId>>();
                int count = WorldData.TownIdCount; // v612: include unnamed Stranger/Tortuga/Eden towns
                for (int t = 0; t < count; t++)
                {
                    TownId town = (TownId)t;
                    WorldId w = WorldData.WorldOf(town);
                    List<TownId> list;
                    if (!townsByWorld.TryGetValue(w, out list))
                    {
                        list = new List<TownId>();
                        townsByWorld[w] = list;
                    }
                    list.Add(town);
                }
            }
            List<TownId> result;
            return townsByWorld.TryGetValue(world, out result)
                ? result : new List<TownId>();
        }

        // Build #413: label width without Text.preferredWidth
        // (that forces a text-layout pass per label while the
        // map is opening). Arial at these sizes averages
        // ~0.58 em per glyph; de-overlap only needs an
        // approximation, and the tap hit area tolerates it.
        private static float EstimateLabelWidth(string text, int fontSize)
        {
            int len = text != null ? text.Length : 0;
            return Mathf.Max(24f, len * fontSize * 0.58f + 6f);
        }

        private struct LabelEntry
        {
            public Text label;
            public RectTransform rect;
            public RectTransform dotRect;
            public Vector2 dotPos;
            public Vector2 preferredPos;
            public bool labelOnLeft;
            public bool centered;
            public bool isEdge;
            public float width;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        /// <summary>Open the map for the world the player is in.
        /// Builds the chrome on first use; false if the build
        /// throws (caller toasts "WORLD MAP unavailable").</summary>
        public bool Open()
        {
            // 2026-12-04 (build 83): tap diagnostic — a logcat
            // line proves the tap reached the map.
            Debug.Log("[WorldMapUI] Open");
            if (IsOpen)
            {
                return true;
            }
            if (mapRoot == null)
            {
                try
                {
                    Build();
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[WorldMapUI] Build failed: "
                        + e.GetType().Name + ": " + e.Message);
                    Debug.LogException(e);
                    if (mapRoot != null)
                    {
                        Destroy(mapRoot);
                        mapRoot = null;
                    }
                    return false;
                }
            }
            if (mapRoot == null)
            {
                return false;
            }
            shownWorld = CurrentPlayerWorld();
            // 2026-12-04 (build 84): the dots / subtitle /
            // markers are decorative — a failure there must not
            // kill the open. RebuildDots is per-town guarded too,
            // so one bad town skips its dot. Open the map even
            // when the rebuild fails (the player arrow and the
            // map chrome are the point) and log the failure,
            // instead of returning false and letting the caller
            // toast "WORLD MAP unavailable" with no map.
            try
            {
                RebuildDots();
                UpdateSubtitle();
                RefreshMarkers(true);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[WorldMapUI] Open rebuild failed (map still opens): "
                    + e.GetType().Name + ": " + e.Message);
                Debug.LogException(e);
            }
            // Build #356: from the station screen the touch
            // canvas is hidden with the flight HUD, so the map
            // (a touch-canvas child) could never show. Parent it
            // to the garage canvas while the garage is open —
            // same 1280x720 scaler, so the layout is identical —
            // and back on Close. From the HUD nothing changes.
            if (GarageUI.GarageOpen && GarageUI.Instance != null
                && GarageUI.Instance.GarageCanvasTransform != null)
            {
                mapRoot.transform.SetParent(
                    GarageUI.Instance.GarageCanvasTransform, false);
                parentedToGarage = true;
            }
            mapRoot.SetActive(true);
            // 2026-12-04 (build 85): open-success line — the
            // next device test proves open-vs-fail in logcat.
            Debug.Log("[WorldMapUI] WORLD MAP opened");
            return true;
        }

        public void Close()
        {
            HideTravelPrompt();
            if (mapRoot != null)
            {
                mapRoot.SetActive(false);
                // Build #356: back to the touch canvas (see Open).
                if (parentedToGarage && MobileControls.Instance != null
                    && MobileControls.Instance.TouchCanvasTransform != null)
                {
                    mapRoot.transform.SetParent(
                        MobileControls.Instance.TouchCanvasTransform, false);
                }
                parentedToGarage = false;
            }
            if (MobileControls.Instance != null)
            {
                MobileControls.Instance.SetTouchCanvasAboveGarage(false);
            }
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private WorldId CurrentPlayerWorld()
        {
            // Build #413: CurrentWorld is authoritative (every
            // travel funnel assigns it, and the floating origin
            // keys off it). Deriving the world from render-space
            // x could disagree during an origin shift / new-game
            // spawn and retrigger a full RebuildDots every
            // 0.5 s — destroy + recreate ~70 UI objects forever,
            // which reads as a frozen game.
            return GameManager.CurrentWorld;
        }

        private void Update()
        {
            if (mapRoot == null || !mapRoot.activeSelf)
            {
                return;
            }
            UpdatePlayerArrow();
            markerTimer += Time.unscaledDeltaTime;
            if (markerTimer >= 0.25f)
            {
                markerTimer = 0f;
                RefreshMarkers(false);
            }
            worldCheckTimer += Time.unscaledDeltaTime;
            if (worldCheckTimer >= 0.5f)
            {
                worldCheckTimer = 0f;
                WorldId now = CurrentPlayerWorld();
                if (now != shownWorld)
                {
                    shownWorld = now;
                    // 2026-12-04 (build 84): guarded like Open —
                    // a rebuild failure here must not kill the
                    // live map update (the per-town guard in
                    // RebuildDots makes a throw unlikely).
                    try
                    {
                        RebuildDots();
                        UpdateSubtitle();
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("[WorldMapUI] world-change rebuild failed: "
                            + e.GetType().Name + ": " + e.Message);
                    }
                }
            }
        }

        // ---------- chrome (galaxy-map picker shape) ----------
        // 2026-12-04 (build 85): the map is a plain child of the
        // touch canvas (no own canvas) — the same revert as the
        // DEST/KAHDOR/GALAXY MAP pickers (see MobileControls.
        // BuildDestPicker). The map itself is new in build 36, so
        // it has no "worked before" state; it gets the revert
        // because it shares the failing own-canvas shape and the
        // same "…unavailable" toast as the pickers. The
        // garage-covering problem is solved by raising the touch
        // canvas while the map is open (see Open / Close).

        private void Build()
        {
            mapRoot = new GameObject("WorldMap");
            Transform touchCanvas = MobileControls.Instance != null
                ? MobileControls.Instance.TouchCanvasTransform : null;
            if (touchCanvas == null)
            {
                throw new System.InvalidOperationException(
                    "WorldMapUI: touch canvas unavailable");
            }
            mapRoot.transform.SetParent(touchCanvas, false);
            RectTransform rootRect = mapRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Dim blocker: taps outside the panel close the map.
            GameObject blockerObj = new GameObject("WorldMapBlocker");
            blockerObj.transform.SetParent(mapRoot.transform, false);
            Image blockerImage = blockerObj.AddComponent<Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0.45f);
            RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
            blockerRect.anchorMin = Vector2.zero;
            blockerRect.anchorMax = Vector2.one;
            blockerRect.offsetMin = Vector2.zero;
            blockerRect.offsetMax = Vector2.zero;
            Button blockerButton = blockerObj.AddComponent<Button>();
            blockerButton.onClick.AddListener(Close);

            // Centred panel.
            GameObject panelObj = new GameObject("WorldMapPanel");
            panelObj.transform.SetParent(mapRoot.transform, false);
            Image panelImage = panelObj.AddComponent<Image>();
            panelImage.color = PanelColor;
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            panelRect.anchoredPosition = Vector2.zero;

            Text titleText = CreateLabel(panelObj.transform, "WORLD MAP", 22);
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -8f);
            titleRect.sizeDelta = new Vector2(0f, 32f);

            subtitleText = CreateLabel(panelObj.transform, string.Empty, 14);
            subtitleText.color = AccentColor;
            RectTransform subRect = subtitleText.rectTransform;
            subRect.anchorMin = new Vector2(0f, 1f);
            subRect.anchorMax = new Vector2(1f, 1f);
            subRect.pivot = new Vector2(0.5f, 1f);
            subRect.anchoredPosition = new Vector2(0f, -42f);
            subRect.sizeDelta = new Vector2(0f, 20f);

            // X button, top-right of the panel — plain builder
            // (Image + Button + Text, no label measuring, no baked
            // style), the build-24 lesson from the DEST/KAHDOR/MAP
            // pickers: the measuring path used to kill the open.
            Button closeButton = CreateCloseButton(panelObj.transform, "WorldMapClose");
            RectTransform closeRect = closeButton.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-10f, -10f);
            closeButton.onClick.AddListener(Close);

            // Legend, bottom of the panel.
            Text legendText = CreateLabel(panelObj.transform,
                "Amber towns · Blue sky · Cyan water · Violet deep · Orange mine · ★ Mission · ◆ Destination", 12);
            legendText.color = new Color(0.80f, 0.82f, 0.85f, 1f);
            RectTransform legendRect = legendText.rectTransform;
            legendRect.anchorMin = new Vector2(0f, 0f);
            legendRect.anchorMax = new Vector2(1f, 0f);
            legendRect.pivot = new Vector2(0.5f, 0f);
            legendRect.anchoredPosition = new Vector2(0f, 8f);
            legendRect.sizeDelta = new Vector2(0f, 20f);

            // Map area: full width inside the panel, title above,
            // legend below. The ocean rect fits here (see header).
            GameObject mapAreaObj = new GameObject("WorldMapArea");
            mapAreaObj.transform.SetParent(panelObj.transform, false);
            mapAreaRect = mapAreaObj.AddComponent<RectTransform>();
            mapAreaRect.anchorMin = Vector2.zero;
            mapAreaRect.anchorMax = Vector2.one;
            mapAreaRect.offsetMin = new Vector2(MapAreaSidePad, MapAreaBottom);
            mapAreaRect.offsetMax = new Vector2(-MapAreaSidePad, -MapAreaTop);
            float areaW = PanelWidth - MapAreaSidePad * 2f;
            float areaH = PanelHeight - MapAreaTop - MapAreaBottom;
            mapAreaHalfW = areaW * 0.5f;
            mapAreaHalfH = areaH * 0.5f;
            mapScale = Mathf.Min(areaW / OceanWidthM, areaH / OceanHeightM);
            mapPixelW = OceanWidthM * mapScale;
            mapPixelH = OceanHeightM * mapScale;

            // Ocean background (the whole drawn rect).
            GameObject oceanObj = new GameObject("Ocean");
            oceanObj.transform.SetParent(mapAreaRect, false);
            Image oceanImage = oceanObj.AddComponent<Image>();
            oceanImage.color = OceanColor;
            oceanRect = oceanObj.GetComponent<RectTransform>();
            oceanRect.anchorMin = new Vector2(0.5f, 0.5f);
            oceanRect.anchorMax = new Vector2(0.5f, 0.5f);
            oceanRect.pivot = new Vector2(0.5f, 0.5f);
            oceanRect.sizeDelta = new Vector2(mapPixelW, mapPixelH);
            oceanRect.anchoredPosition = Vector2.zero;

            // Land rect, centred in the ocean rect (2000 m margin
            // on every side), with a pale edge so the shoreline
            // reads as a line, not a colour step.
            float landW = (WorldData.LandMaxX - WorldData.LandMinX) * mapScale;
            float landH = (WorldData.LandMaxZ - WorldData.LandMinZ) * mapScale;
            GameObject edgeObj = new GameObject("LandEdge");
            edgeObj.transform.SetParent(mapAreaRect, false);
            Image edgeImage = edgeObj.AddComponent<Image>();
            edgeImage.color = LandEdgeColor;
            RectTransform edgeRect = edgeObj.GetComponent<RectTransform>();
            edgeRect.anchorMin = new Vector2(0.5f, 0.5f);
            edgeRect.anchorMax = new Vector2(0.5f, 0.5f);
            edgeRect.pivot = new Vector2(0.5f, 0.5f);
            edgeRect.sizeDelta = new Vector2(landW + 6f, landH + 6f);
            edgeRect.anchoredPosition = Vector2.zero;
            GameObject landObj = new GameObject("Land");
            landObj.transform.SetParent(mapAreaRect, false);
            Image landImage = landObj.AddComponent<Image>();
            landImage.color = LandColor;
            RectTransform landRect = landObj.GetComponent<RectTransform>();
            landRect.anchorMin = new Vector2(0.5f, 0.5f);
            landRect.anchorMax = new Vector2(0.5f, 0.5f);
            landRect.pivot = new Vector2(0.5f, 0.5f);
            landRect.sizeDelta = new Vector2(landW, landH);
            landRect.anchoredPosition = Vector2.zero;

            // Live markers, built once, repositioned in Update.
            playerArrowText = CreateLabel(mapAreaRect, "▲", 26);
            playerArrowText.color = Color.white;
            AddOutline(playerArrowText);
            playerArrowRect = playerArrowText.rectTransform;
            playerArrowRect.anchorMin = new Vector2(0.5f, 0.5f);
            playerArrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            playerArrowRect.pivot = new Vector2(0.5f, 0.5f);
            playerArrowRect.sizeDelta = new Vector2(30f, 30f);
            playerYouText = CreateLabel(mapAreaRect, "YOU", 12);
            AddOutline(playerYouText);
            RectTransform youRect = playerYouText.rectTransform;
            youRect.anchorMin = new Vector2(0.5f, 0.5f);
            youRect.anchorMax = new Vector2(0.5f, 0.5f);
            youRect.pivot = new Vector2(0.5f, 0.5f);
            youRect.sizeDelta = new Vector2(60f, 16f);

            destMarkerText = CreateLabel(mapAreaRect, "◆", 22);
            destMarkerText.color = GoldColor;
            AddOutline(destMarkerText);
            RectTransform destRect = destMarkerText.rectTransform;
            destRect.anchorMin = new Vector2(0.5f, 0.5f);
            destRect.anchorMax = new Vector2(0.5f, 0.5f);
            destRect.pivot = new Vector2(0.5f, 0.5f);
            destRect.sizeDelta = new Vector2(26f, 26f);
            destLabelText = CreateLabel(mapAreaRect, string.Empty, LabelFontSize);
            destLabelText.color = PaleGoldColor;
            AddOutline(destLabelText);
            destLabelText.alignment = TextAnchor.MiddleLeft;
            RectTransform destLabelRect = destLabelText.rectTransform;
            destLabelRect.anchorMin = new Vector2(0.5f, 0.5f);
            destLabelRect.anchorMax = new Vector2(0.5f, 0.5f);
            destLabelRect.pivot = new Vector2(0f, 0.5f);
            destLabelRect.sizeDelta = new Vector2(10f, LabelHeight);

            missionMarkerText = CreateLabel(mapAreaRect, "★", 24);
            missionMarkerText.color = GoldColor;
            AddOutline(missionMarkerText);
            RectTransform missionRect = missionMarkerText.rectTransform;
            missionRect.anchorMin = new Vector2(0.5f, 0.5f);
            missionRect.anchorMax = new Vector2(0.5f, 0.5f);
            missionRect.pivot = new Vector2(0.5f, 0.5f);
            missionRect.sizeDelta = new Vector2(28f, 28f);
            missionLabelText = CreateLabel(mapAreaRect, string.Empty, LabelFontSize);
            missionLabelText.color = PaleGoldColor;
            AddOutline(missionLabelText);
            missionLabelText.alignment = TextAnchor.MiddleLeft;
            RectTransform missionLabelRect = missionLabelText.rectTransform;
            missionLabelRect.anchorMin = new Vector2(0.5f, 0.5f);
            missionLabelRect.anchorMax = new Vector2(0.5f, 0.5f);
            missionLabelRect.pivot = new Vector2(0f, 0.5f);
            missionLabelRect.sizeDelta = new Vector2(10f, LabelHeight);

            // 2026-12-04 (build #92, Jesse): tap-to-travel —
            // a transparent catcher over the whole map area
            // (last child, so it sits above the dots and labels,
            // which are raycastTarget=false and need no clicks).
            // A tap on a dot / label offers travel there; a tap
            // on empty map does nothing (the dim blocker outside
            // the panel still closes the map).
            GameObject catcherObj = new GameObject("MapTapCatcher");
            catcherObj.transform.SetParent(mapAreaRect, false);
            Image catcherImage = catcherObj.AddComponent<Image>();
            catcherImage.color = new Color(0f, 0f, 0f, 0f);
            RectTransform catcherRect = catcherObj.GetComponent<RectTransform>();
            catcherRect.anchorMin = Vector2.zero;
            catcherRect.anchorMax = Vector2.one;
            catcherRect.offsetMin = Vector2.zero;
            catcherRect.offsetMax = Vector2.zero;
            MapTapHandler tapHandler = catcherObj.AddComponent<MapTapHandler>();
            tapHandler.map = this;

            // 2026-12-04 (build #92, Jesse): the tap-to-travel
            // prompt bar — "Travel to X?" with TRAVEL / ✕. A
            // panel child, added after the map area, so its
            // buttons sit above the tap catcher. Hidden until a
            // dot is tapped; hidden again on close / ✕ / travel.
            GameObject promptObj = new GameObject("TravelPrompt");
            promptObj.transform.SetParent(panelObj.transform, false);
            Image promptImage = promptObj.AddComponent<Image>();
            promptImage.color = new Color(0.14f, 0.16f, 0.22f, 0.97f);
            RectTransform promptRect = promptObj.GetComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.5f, 0f);
            promptRect.anchorMax = new Vector2(0.5f, 0f);
            promptRect.pivot = new Vector2(0.5f, 0f);
            promptRect.sizeDelta = new Vector2(560f, 48f);
            promptRect.anchoredPosition = new Vector2(0f, 36f);
            travelPromptRoot = promptObj;

            travelPromptLabel = CreateLabel(promptObj.transform, string.Empty, 18);
            travelPromptLabel.alignment = TextAnchor.MiddleLeft;
            RectTransform promptLabelRect = travelPromptLabel.rectTransform;
            promptLabelRect.anchorMin = new Vector2(0f, 0f);
            promptLabelRect.anchorMax = new Vector2(0f, 1f);
            promptLabelRect.pivot = new Vector2(0f, 0.5f);
            promptLabelRect.anchoredPosition = new Vector2(14f, 0f);
            promptLabelRect.sizeDelta = new Vector2(340f, 0f);

            Button travelButton = CreatePromptButton(promptObj.transform, "TRAVEL");
            RectTransform travelRect = travelButton.GetComponent<RectTransform>();
            travelRect.anchorMin = new Vector2(1f, 0.5f);
            travelRect.anchorMax = new Vector2(1f, 0.5f);
            travelRect.pivot = new Vector2(1f, 0.5f);
            travelRect.anchoredPosition = new Vector2(-58f, 0f);
            travelRect.sizeDelta = new Vector2(110f, 36f);
            travelButton.onClick.AddListener(OnTravelTapped);

            Button promptCloseButton = CreatePromptButton(promptObj.transform, "✕");
            RectTransform promptCloseRect = promptCloseButton.GetComponent<RectTransform>();
            promptCloseRect.anchorMin = new Vector2(1f, 0.5f);
            promptCloseRect.anchorMax = new Vector2(1f, 0.5f);
            promptCloseRect.pivot = new Vector2(1f, 0.5f);
            promptCloseRect.anchoredPosition = new Vector2(-8f, 0f);
            promptCloseRect.sizeDelta = new Vector2(40f, 36f);
            promptCloseButton.onClick.AddListener(OnPromptCloseTapped);

            promptObj.SetActive(false);

            mapRoot.SetActive(false);
        }

        private void UpdateSubtitle()
        {
            if (subtitleText == null)
            {
                return;
            }
            // 2026-12-04 (build #92): the tap-to-travel hint
            // rides in the subtitle — the legend is already
            // full at 12 pt.
            // 2026-12-08 (build #257 — three new worlds): the
            // new worlds get their own subtitles; Terran reads
            // "EDEN PRIME" (build #259 renamed the Terran
            // Homeworld — the display name only).
            // 2026-12-08 (build #264): Kaamo gets its own
            // subtitle too.
            // build #390 (Dune system): Dune planets read their
            // own name; Earth too (it read EDEN PRIME before).
            if (WorldData.IsGenericPlanetWorld(shownWorld))
            {
                subtitleText.text = DuneData.NameFor(shownWorld).ToUpperInvariant()
                    + " — tap a dot to travel";
                return;
            }
            if (shownWorld == WorldId.Earth)
            {
                subtitleText.text = "EARTH — tap a dot to travel";
                return;
            }
            subtitleText.text = shownWorld == WorldId.Void
                ? "VOID HOMEWORLD — tap a dot to travel"
                : shownWorld == WorldId.Vossk
                ? "VOSSK HOMEWORLD — tap a dot to travel"
                : shownWorld == WorldId.Mars
                ? "MARTIAN PRIME HOMEWORLD — tap a dot to travel"
                : shownWorld == WorldId.Nivelian
                ? "NIVELIAN HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Midorian
                ? "MIDORIAN PLANET — tap a dot to travel"
                : shownWorld == WorldId.Pirate
                ? "PIRATE HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Octopod
                ? "OCTOPOD HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Grey
                ? "GREY HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Bobolian
                ? "BOBOLIAN HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Ceti
                ? "CETI HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Leonid
                ? "LEONID HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Occular
                ? "OCCULAR HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.OldOnes
                ? "OLD ONES HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Kaamo
                ? "KAAMO WORLD — tap a dot to travel"
                : shownWorld == WorldId.Water
                ? "WATER WORLD — tap a dot to travel"
                : shownWorld == WorldId.Vossk2
                ? "VOSSK HOMEWORLD — tap a dot to travel"
                : shownWorld == WorldId.Nivelian2
                ? "NIVELIAN HOME WORLD — tap a dot to travel"
                : shownWorld == WorldId.Midorian2
                ? "MIDORIAN PLANET — tap a dot to travel"
                : shownWorld == WorldId.Pirate2
                ? "PIRATE HOME WORLD — tap a dot to travel"
                // 2026-12-12 (build #377 — Sol planet worlds):
                // the seven Sol planet worlds get their own
                // subtitles too.
                : shownWorld == WorldId.Mercury
                ? "MERCURY — tap a dot to travel"
                : shownWorld == WorldId.Venus
                ? "VENUS — tap a dot to travel"
                : shownWorld == WorldId.Jupiter
                ? "JUPITER — tap a dot to travel"
                : shownWorld == WorldId.Saturn
                ? "SATURN — tap a dot to travel"
                : shownWorld == WorldId.Uranus
                ? "URANUS — tap a dot to travel"
                : shownWorld == WorldId.Neptune
                ? "NEPTUNE — tap a dot to travel"
                : shownWorld == WorldId.Pluto
                ? "PLUTO — tap a dot to travel"
                : "EDEN PRIME — tap a dot to travel";
        }

        // ---------- dots (rebuilt on Open + world change) ----------

        private void RebuildDots()
        {
            for (int i = dotObjects.Count - 1; i >= 0; i--)
            {
                if (dotObjects[i] != null)
                {
                    Destroy(dotObjects[i]);
                }
            }
            dotObjects.Clear();
            labelEntries.Clear();
            // 2026-12-04 (build #92): the dots moved — any
            // pending travel target is stale with them.
            tapTargets.Clear();
            HideTravelPrompt();
            shownWorldOffsetX = WorldData.WorldOffsetFor(shownWorld);
            if (mapAreaRect == null)
            {
                return;
            }

            // Every town and station in this world, from TownId —
            // the same positions the game builds from, so the map
            // can never disagree with the world. Mine stations are
            // underground but they ARE in the world (same x/z as
            // the sky pad for Mine Central — the label de-overlap
            // below staggers them apart) — in Terran, where the
            // mine exists. 2026-12-07 (build #202 — Jesse: no
            // mine in Vossk or Void): those worlds' mine towns
            // have no mine to mark, so their dots are skipped
            // below — a dot there would point at empty rock.
            // 2026-12-05 (build #151 — Void homeworld): the loop
            // stopped at 44 — the 22 Void towns (44..65) never
            // got dots, so the Void map showed no towns at all.
            // 2026-12-07 (build #228): the same bug for Mars —
            // the loop stopped at 66, so the 22 Mars towns
            // (66..87) never got dots and the Mars map showed no
            // towns at all. The loop now covers all 88 TownIds;
            // the Mars built-town skip below keeps dots to the
            // towns that actually exist there.
            // 2026-12-07 (build #253): the same bug class a third
            // time — the loop stopped at 88, so the 12 new
            // underwater stations (88..99) never got dots. The
            // loop now covers all 100 TownIds; the new stations
            // are water stations, so no skip applies to them —
            // they get dots like the existing water stations.
            // 2026-12-08 (build #257): the same bug class a
            // fourth time — the loop stopped at 100, so the 74
            // new towns (100..173) never got dots. The loop then
            // covered all 174 TownIds; the mine skip below keeps
            // dots to the towns that actually exist in the new
            // worlds.
            // 2026-12-08 (build #260): the same bug class a
            // fifth time - the loop stopped at 174, so the 154
            // new towns (174..327) never got dots. The loop now
            // covers all 328 TownIds; the mine skip below keeps
            // dots to the towns that actually exist in the new
            // worlds.
            // 2026-12-08 (build #264): the same bug class a
            // sixth time - the loop stopped at 328, so the 22
            // new towns (328..349) never got dots. The loop now
            // covers all 350 TownIds; the mine skip below keeps
            // dots to the towns that actually exist in the new
            // worlds.
            // 2026-12-08 (build #266): the same bug class a
            // seventh time - the loop stopped at 350, so the 22
            // new towns (350..371) never got dots. The loop now
            // covers all 372 TownIds; the Water built-town
            // skip below keeps dots to the 19 underwater
            // stations that actually exist in Water World.
            // 2026-12-08 (build #306): the same bug class an
            // eighth time - the loop stopped at 372, so the 66
            // new towns (372..437) never got dots. The loop now
            // covers all 438 TownIds.
            // 2026-12-09 (build #307): the same bug class a
            // ninth time - the loop stopped at 438, so the 120
            // new towns (438..557) never got dots. The loop now
            // covers all 558 TownIds.
            // 2026-12-09 (build #307 — five Water oil rigs,
            // Jesse 01:11 EST): the same bug class a tenth time
            // - the loop stopped at 558, so the 5 new rigs
            // (558..562) never got dots.
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // same bug class an eleventh time - the loop
            // stopped at 563, so the 196 new towns (563..758)
            // never got dots. The loop now covers all 759
            // TownIds; the built-town skip below keeps dots to
            // the towns that actually exist in the Sol planet
            // worlds.
            // 2026-12-14 (build #384): twelfth time — Earth towns
            // 759-786 had no dots. Enum-derived, never stale again.
            // Build #413: only this world's towns (cached) —
            // never the full 13,051-town scan again.
            List<TownId> shownTowns = TownsOf(shownWorld);
            for (int t = 0; t < shownTowns.Count; t++)
            {
                TownId town = shownTowns[t];
                // 2026-12-07 (build #202 — Jesse: no mine in
                // Vossk or Void): skip those worlds' mine towns —
                // there is no mine entrance, tunnel or garage at
                // them to travel to. Terran keeps its mine dots.
                if ((shownWorld == WorldId.Void || shownWorld == WorldId.Vossk)
                    && WorldData.IsMineTown(town))
                {
                    continue;
                }
                // 2026-12-07 (build #228): Mars only builds its
                // 8 ground towns + SkyStation (WorldData: no
                // ocean, no water/deep stations, no oil rig, no
                // mine) — a dot for any other Mars town would
                // point at empty rock, the same reason #202
                // skips the Void/Vossk mine towns above.
                if (shownWorld == WorldId.Mars && !IsMarsBuiltTown(town))
                {
                    continue;
                }
                // 2026-12-08 (build #257 — Jesse: no mine in the
                // new worlds): Nivelian / Midorian / Pirate build
                // their ground towns + SkyStation (TownBuilder),
                // OilRig + the main WaterStation (OceanBuilder).
                // 2026-12-08 (build #306): the water/deep
                // stations ARE built now — all 15 ocean stations
                // per world (OceanStations.Ensure<World> wired
                // in the *World.cs step lists) — so their dots
                // point at real stations. Only the mine towns
                // stay dormant by design, so a dot for one of
                // those would point at empty rock — the same
                // reason #202 skips the Void/Vossk mine towns
                // above.
                // 2026-12-08 (build #260): the seven new worlds
                // (Octopod, Grey, Bobolian, Ceti, Leonid,
                // Occular, Old Ones) build the same set - see
                // IsNewWorldBuiltTown.
                // 2026-12-08 (build #264): Kaamo builds the same
                // set - see IsNewWorldBuiltTown.
                // 2026-12-08 (build #266): Water builds ONLY its
                // 19 underwater stations (350-368) - no ground
                // towns, no OilRig, no SkyStation, no mine -
                // see IsBuild266BuiltTown.
                if ((shownWorld == WorldId.Nivelian || shownWorld == WorldId.Midorian
                        || shownWorld == WorldId.Pirate || shownWorld == WorldId.Octopod
                        || shownWorld == WorldId.Grey || shownWorld == WorldId.Bobolian
                        || shownWorld == WorldId.Ceti || shownWorld == WorldId.Leonid
                        || shownWorld == WorldId.Occular || shownWorld == WorldId.OldOnes
                        || shownWorld == WorldId.Kaamo || shownWorld == WorldId.Water
                        || shownWorld == WorldId.Vossk2 || shownWorld == WorldId.Nivelian2
                        || shownWorld == WorldId.Midorian2 || shownWorld == WorldId.Pirate2
                        // 2026-12-12 (build #377 — Sol planet
                        // worlds): the seven Sol planet worlds
                        // build the same set - see
                        // IsNewWorldBuiltTown.
                        || shownWorld == WorldId.Mercury || shownWorld == WorldId.Venus
                        || shownWorld == WorldId.Jupiter || shownWorld == WorldId.Saturn
                        || shownWorld == WorldId.Uranus || shownWorld == WorldId.Neptune
                        || shownWorld == WorldId.Pluto
                        // build #390 (Dune system): Dune planets
                        // build the same set; mine slots dormant.
                        || WorldData.IsGenericPlanetWorld(shownWorld))
                    && !IsNewWorldBuiltTown(town, shownWorld))
                {
                    continue;
                }
                // 2026-12-04 (build 84): each town's dot is
                // guarded on its own — one bad town skips its dot
                // instead of killing the whole map.
                try
                {
                    Vector3 pos = WorldData.TownPos(town);
                    string name = MissionText.TownName(town);
                    AddDot(pos, name, StationColor(name, pos), town);
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[WorldMapUI] dot skipped for town " + town + ": "
                        + e.GetType().Name + ": " + e.Message);
                }
            }

            // 2026-12-24 (build #514, Jesse): no stunt gate dot —
            // the stunt area and its jump gate are removed.

            // 2026-12-02 (build #46 — target practice range): a
            // real dot inside the land rect in both worlds (the
            // range centre is on land at (1800, -300) /
            // (21800, -300), same position the DEST entry routes
            // to, so the map can never disagree with the world).
            // 2026-12-05 (build #151 — Void homeworld): NO dot in
            // Void — there is no Void range (no TargetRange
            // EnsureVoid; the DEST row is withheld for the same
            // reason, build #145), and the dot would mark an empty
            // field at (41800, -300).
            // 2026-12-06 (build #186 — Martian Prime): NO dot in
            // Mars either — there is no Mars range (no TargetRange
            // EnsureMars). A Mars range is a follow-up, not part
            // of this build.
            // 2026-12-08 (build #257 — Jesse: no Target Range in
            // the new worlds): NO dot in Nivelian / Midorian /
            // Pirate either — there is no range there, and the dot
            // would mark an empty field. Terran and Vossk keep
            // their dots (the condition is now an explicit
            // allow-list, so a future world gets no dot by
            // default instead of by exclusion).
            if (shownWorld == WorldId.Terran || shownWorld == WorldId.Vossk)
            {
                AddDot(TargetRange.RangeCentreFor(shownWorld), "TARGET RANGE", TargetRangeColor, TapKind.Place);
            }

            // Jump gate: off-map east in both worlds (Terran
            // 8800, Vossk 28800). Labelled edge marker, never a
            // fake position inside the rect.
            Vector3 jumpPos = JumpGateSystem.InterWorldGatePosition
                + new Vector3(shownWorldOffsetX, 0f, 0f);
            AddEdgeMarker(jumpPos,
                TargetLockSystem.InterWorldGateDestinationName(shownWorld),
                GateEdgeColor, TapKind.InterWorldGate);

            // Build #514: no stunt-area edge marker either.

            // Space + Moon stations, only while in space (the
            // same visibility rule as the DEST list): their
            // positions are off the drawn rect, so edge markers.
            if (JumpGateSystem.IsInSpace)
            {
                List<TargetLockSystem.AutopilotDestination> dests =
                    TargetLockSystem.GetAutopilotDestinations();
                if (dests != null)
                {
                    for (int i = 0; i < dests.Count; i++)
                    {
                        TargetLockSystem.AutopilotDestination dest = dests[i];
                        if (dest.Kind != TargetLockSystem.StationKind.Space
                            || dest.IsJumpgate || dest.IsMission)
                        {
                            continue;
                        }
                        AddEdgeMarker(dest.Position, dest.Name,
                            StationColor(dest.Name, dest.Position), TapKind.Place);
                    }
                }
            }

            SpreadCoincidentDots();
            DeoverlapLabels();
            AddLeaderLines();
        }

        /// <summary>2026-12-07 (build #228): the Mars towns
        /// that are actually built — the 8 ground towns plus
        /// SkyStation (Phobos). Everything else in the Mars
        /// mirror (oil rig, water/deep stations, mine towns)
        /// has no zone, no garage and no building.</summary>
        private static bool IsMarsBuiltTown(TownId town)
        {
            if (town == TownId.MarsSkyStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(WorldId.Mars);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #257): the new worlds' built towns —
        // ground towns + SkyStation (TownBuilder.Is*BuiltTown),
        // OilRig + the main WaterStation (OceanBuilder) + all
        // fourteen side/deep stations (OceanStations, build
        // #306). The mine towns are dormant — none of those
        // get dots.
        // 2026-12-08 (build #260): the seven new worlds build
        // the same set; their ground-town test reads
        // GroundTownsFor directly (IsBuild260BuiltTown) —
        // TownBuilder has no Is*BuiltTown for them.
        private static bool IsNewWorldBuiltTown(TownId town, WorldId world)
        {
            // 2026-12-08 (build #306): the six #253 stations of
            // every ocean world are built now (OceanStations
            // Ensure<World> wired in the *World.cs step lists),
            // so they get dots like the main WaterStation.
            if (IsBuild306OceanStation(town, world))
            {
                return true;
            }
            // build #390 (Dune system): same built set by slot —
            // sky 4, oil rig 3, main water 5, ground towns.
            if (WorldData.IsGenericPlanetWorld(world))
            {
                return IsBuild260BuiltTown(town, world,
                    WorldData.GenericTown(world, 4),
                    WorldData.GenericTown(world, 3),
                    WorldData.GenericTown(world, 5));
            }
            if (world == WorldId.Nivelian)
            {
                return TownBuilder.IsNivelianBuiltTown(town)
                    || town == TownId.NivelianOilRig
                    || town == TownId.NivelianWaterStation;
            }
            if (world == WorldId.Midorian)
            {
                return TownBuilder.IsMidorianBuiltTown(town)
                    || town == TownId.MidorianOilRig
                    || town == TownId.MidorianWaterStation;
            }
            if (world == WorldId.Octopod)
            {
                return IsBuild260BuiltTown(town, world, TownId.OctopodSkyStation, TownId.OctopodOilRig, TownId.OctopodWaterStation);
            }
            if (world == WorldId.Grey)
            {
                return IsBuild260BuiltTown(town, world, TownId.GreySkyStation, TownId.GreyOilRig, TownId.GreyWaterStation);
            }
            if (world == WorldId.Bobolian)
            {
                return IsBuild260BuiltTown(town, world, TownId.BobolianSkyStation, TownId.BobolianOilRig, TownId.BobolianWaterStation);
            }
            if (world == WorldId.Ceti)
            {
                return IsBuild260BuiltTown(town, world, TownId.CetiSkyStation, TownId.CetiOilRig, TownId.CetiWaterStation);
            }
            if (world == WorldId.Leonid)
            {
                return IsBuild260BuiltTown(town, world, TownId.LeonidSkyStation, TownId.LeonidOilRig, TownId.LeonidWaterStation);
            }
            if (world == WorldId.Occular)
            {
                return IsBuild260BuiltTown(town, world, TownId.OccularSkyStation, TownId.OccularOilRig, TownId.OccularWaterStation);
            }
            if (world == WorldId.OldOnes)
            {
                return IsBuild260BuiltTown(town, world, TownId.OldOnesSkyStation, TownId.OldOnesOilRig, TownId.OldOnesWaterStation);
            }
            if (world == WorldId.Kaamo)
            {
                return IsBuild264BuiltTown(town, world, TownId.KaamoSkyStation, TownId.KaamoOilRig, TownId.KaamoWaterStation);
            }
            // 2026-12-09 (build #307): the four copy worlds
            // build the same set as the #260 worlds — the
            // generic helper covers Pirate2's 16 ground towns
            // too (it iterates GroundTownsFor(world)).
            if (world == WorldId.Vossk2)
            {
                return IsBuild260BuiltTown(town, world, TownId.Vossk2SkyStation, TownId.Vossk2OilRig, TownId.Vossk2WaterStation);
            }
            if (world == WorldId.Nivelian2)
            {
                return IsBuild260BuiltTown(town, world, TownId.Nivelian2SkyStation, TownId.Nivelian2OilRig, TownId.Nivelian2WaterStation);
            }
            if (world == WorldId.Midorian2)
            {
                return IsBuild260BuiltTown(town, world, TownId.Midorian2SkyStation, TownId.Midorian2OilRig, TownId.Midorian2WaterStation);
            }
            if (world == WorldId.Pirate2)
            {
                return IsBuild260BuiltTown(town, world, TownId.Pirate2SkyStation, TownId.Pirate2OilRig, TownId.Pirate2WaterStation);
            }
            // 2026-12-12 (build #377 — Sol planet worlds): the
            // seven Sol planet worlds build the same set as
            // the #260 worlds — the generic helper covers
            // their 8 ground towns (it iterates
            // GroundTownsFor(world)).
            if (world == WorldId.Mercury)
            {
                return IsBuild260BuiltTown(town, world, TownId.MercurySkyStation, TownId.MercuryOilRig, TownId.MercuryWaterStation);
            }
            if (world == WorldId.Venus)
            {
                return IsBuild260BuiltTown(town, world, TownId.VenusSkyStation, TownId.VenusOilRig, TownId.VenusWaterStation);
            }
            if (world == WorldId.Jupiter)
            {
                return IsBuild260BuiltTown(town, world, TownId.JupiterSkyStation, TownId.JupiterOilRig, TownId.JupiterWaterStation);
            }
            if (world == WorldId.Saturn)
            {
                return IsBuild260BuiltTown(town, world, TownId.SaturnSkyStation, TownId.SaturnOilRig, TownId.SaturnWaterStation);
            }
            if (world == WorldId.Uranus)
            {
                return IsBuild260BuiltTown(town, world, TownId.UranusSkyStation, TownId.UranusOilRig, TownId.UranusWaterStation);
            }
            if (world == WorldId.Neptune)
            {
                return IsBuild260BuiltTown(town, world, TownId.NeptuneSkyStation, TownId.NeptuneOilRig, TownId.NeptuneWaterStation);
            }
            if (world == WorldId.Pluto)
            {
                return IsBuild260BuiltTown(town, world, TownId.PlutoSkyStation, TownId.PlutoOilRig, TownId.PlutoWaterStation);
            }
            if (world == WorldId.Water)
            {
                return IsBuild266BuiltTown(town) || IsWaterOilRig(town);
            }
            return TownBuilder.IsPirateBuiltTown(town)
                || town == TownId.PirateOilRig
                || town == TownId.PirateWaterStation;
        }

        // 2026-12-08 (build #260): the seven new worlds' built
        // towns — ground towns + SkyStation + OilRig + the main
        // WaterStation (the #257 set). The ground-town test reads
        // GroundTownsFor directly, the same test
        // TownBuilder.Is*BuiltTown runs for the #257 worlds.
        private static bool IsBuild260BuiltTown(TownId town, WorldId world,
            TownId skyStation, TownId oilRig, TownId waterStation)
        {
            if (town == skyStation || town == oilRig || town == waterStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(world);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #264): the Kaamo World's built
        // towns — ground towns + SkyStation + OilRig + the main
        // WaterStation (the #257 set). Same shape as
        // IsBuild260BuiltTown above.
        private static bool IsBuild264BuiltTown(TownId town, WorldId world,
            TownId skyStation, TownId oilRig, TownId waterStation)
        {
            if (town == skyStation || town == oilRig || town == waterStation)
            {
                return true;
            }
            TownId[] ground = WorldData.GroundTownsFor(world);
            for (int i = 0; i < ground.Length; i++)
            {
                if (ground[i] == town)
                {
                    return true;
                }
            }
            return false;
        }

        // 2026-12-08 (build #306): the six #253 stations per
        // ocean world — WaterStationFarNorth + the five Deep
        // stations — all built now, so all get map dots. The
        // 66 are contiguous (TownIds 372-437), so one range
        // check + the WorldOf test covers all eleven worlds.
        // 2026-12-09 (build #307): the four copy worlds add
        // 24 more ocean stations (6 each), but their ranges
        // are NOT contiguous with the #306 block — each copy's
        // 22/30-town main block sits between the #306 block
        // and its own ocean block (Vossk2 main 438-459, ocean
        // 460-465, and so on). A single upper bound of 557
        // would misclassify those main-block towns — including
        // the dormant mine slots — as built ocean stations, so
        // each copy ocean block gets its own range check.
        // 2026-12-12 (build #377 — Sol planet worlds): the
        // seven Sol planet worlds add 42 more ocean stations
        // (6 each, slots 22-27 of each 28-slot block), each
        // with its own range check the same way.
        private static bool IsBuild306OceanStation(TownId town, WorldId world)
        {
            // build #390 (Dune system): far-ocean slots 22-27.
            if (WorldData.IsGenericTown(town))
            {
                return WorldData.GenericTownSlot(town) >= 22
                    && WorldData.WorldOf(town) == world;
            }
            return (town >= TownId.NivelianWaterStationFarNorth
                && town <= TownId.KaamoDeepStationFarSouth
                || town >= TownId.Vossk2WaterStationFarNorth
                && town <= TownId.Vossk2DeepStationFarSouth
                || town >= TownId.Nivelian2WaterStationFarNorth
                && town <= TownId.Nivelian2DeepStationFarSouth
                || town >= TownId.Midorian2WaterStationFarNorth
                && town <= TownId.Midorian2DeepStationFarSouth
                || town >= TownId.Pirate2WaterStationFarNorth
                && town <= TownId.Pirate2DeepStationFarSouth
                || town >= TownId.MercuryWaterStationFarNorth
                && town <= TownId.MercuryDeepStationFarSouth
                || town >= TownId.VenusWaterStationFarNorth
                && town <= TownId.VenusDeepStationFarSouth
                || town >= TownId.JupiterWaterStationFarNorth
                && town <= TownId.JupiterDeepStationFarSouth
                || town >= TownId.SaturnWaterStationFarNorth
                && town <= TownId.SaturnDeepStationFarSouth
                || town >= TownId.UranusWaterStationFarNorth
                && town <= TownId.UranusDeepStationFarSouth
                || town >= TownId.NeptuneWaterStationFarNorth
                && town <= TownId.NeptuneDeepStationFarSouth
                || town >= TownId.PlutoWaterStationFarNorth
                && town <= TownId.PlutoDeepStationFarSouth)
                && WorldData.WorldOf(town) == world;
        }

        // 2026-12-08 (build #266): the Water World's built
        // towns — its 19 underwater stations (TownIds
        // 350-368) and nothing else. No ground towns, no
        // OilRig, no SkyStation (the world has no land for
        // any of them) and the 3 mine slots are dormant, so
        // none of those get dots.
        private static bool IsBuild266BuiltTown(TownId town)
        {
            return town >= TownId.WaterAbyss && town <= TownId.WaterNadir;
        }

        // 2026-12-09 (build #307 — five Water oil rigs, Jesse
        // 01:11 EST): the surface rigs (TownIds 558-562) are
        // built stations, so they get dots like the underwater
        // stations — surface, not ocean stations, so they are
        // NOT covered by IsBuild306OceanStation above (its
        // bound stays 557) and need this own check.
        private static bool IsWaterOilRig(TownId town)
        {
            return town >= TownId.WaterOilRig && town <= TownId.WaterOilRigFarNorth;
        }

        private void AddDot(Vector3 worldPos, string name, Color color, TownId town)
        {
            AddDotCore(worldPos, name, color, TapKind.Town, town);
        }

        private void AddDot(Vector3 worldPos, string name, Color color, TapKind kind)
        {
            AddDotCore(worldPos, name, color, kind, null);
        }

        private void AddDotCore(Vector3 worldPos, string name, Color color, TapKind kind, TownId? town)
        {
            Vector2 p = MapTransform(worldPos);
            GameObject dotObj = new GameObject("Dot_" + name);
            dotObj.transform.SetParent(mapAreaRect, false);
            Image dotImage = dotObj.AddComponent<Image>();
            dotImage.sprite = GoF2RoundButtonStyle.Centre;
            dotImage.color = color;
            dotImage.raycastTarget = false;
            RectTransform dotRect = dotObj.GetComponent<RectTransform>();
            dotRect.anchorMin = new Vector2(0.5f, 0.5f);
            dotRect.anchorMax = new Vector2(0.5f, 0.5f);
            dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.sizeDelta = new Vector2(DotSize, DotSize);
            dotRect.anchoredPosition = p;
            dotObjects.Add(dotObj);

            Text label = CreateLabel(mapAreaRect, name, LabelFontSize);
            AddOutline(label);
            label.alignment = TextAnchor.MiddleLeft;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            float width = EstimateLabelWidth(name, LabelFontSize);
            labelRect.sizeDelta = new Vector2(width, LabelHeight);
            // 2026-12-25 (Jesse, world-map cleanup): labels
            // radiate outward — west-half dots label to the
            // left, east-half dots to the right, into the
            // panel margins — instead of nearly every label
            // stacking left of its dot over the land.
            bool onLeft = p.x < 0f;
            labelRect.pivot = onLeft ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
            label.alignment = onLeft ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            float lx = onLeft
                ? p.x - DotSize * 0.5f - LabelGap
                : p.x + DotSize * 0.5f + LabelGap;
            labelRect.anchoredPosition = new Vector2(lx, p.y);
            labelEntries.Add(new LabelEntry
            {
                label = label,
                rect = labelRect,
                dotRect = dotRect,
                dotPos = p,
                preferredPos = labelRect.anchoredPosition,
                labelOnLeft = onLeft,
                centered = false,
                isEdge = false,
                width = width,
            });
            dotObjects.Add(label.gameObject);

            // 2026-12-04 (build #92): tap-to-travel — the dot
            // and its label are one target. The label rect is
            // read live at tap time (DeoverlapLabels moves it),
            // so the stored RectTransform stays correct.
            tapTargets.Add(new TapTarget
            {
                displayName = name,
                worldPos = worldPos,
                kind = kind,
                town = town,
                dotPos = p,
                labelRect = labelRect,
                isEdge = false,
            });
        }

        private void AddEdgeMarker(Vector3 worldPos, string name, Color color, TapKind kind)
        {
            // Clamp the point into the drawn rect (inset 18 px),
            // then label it with an arrow in the direction of the
            // real position — the marker sits on the edge, the
            // arrow says which way to go.
            float ox = WorldData.OceanMinXFor(shownWorld);
            float oz = WorldData.OceanMinZFor(shownWorld);
            float ex = WorldData.OceanMaxXFor(shownWorld);
            float ez = WorldData.OceanMaxZFor(shownWorld);
            float cx = Mathf.Clamp(worldPos.x, ox, ex);
            float cz = Mathf.Clamp(worldPos.z, oz, ez);
            Vector2 p = MapTransform(new Vector3(cx, 0f, cz));
            float inset = 18f;
            p.x = Mathf.Clamp(p.x, -mapPixelW * 0.5f + inset, mapPixelW * 0.5f - inset);
            p.y = Mathf.Clamp(p.y, -mapPixelH * 0.5f + inset, mapPixelH * 0.5f - inset);
            string arrow;
            float dx = worldPos.x - cx;
            float dz = worldPos.z - cz;
            if (Mathf.Abs(dx) >= Mathf.Abs(dz))
            {
                arrow = dx > 0f ? " ▶" : " ◀";
            }
            else
            {
                arrow = dz > 0f ? " ▲" : " ▼";
            }
            string text = name + arrow;
            Text label = CreateLabel(mapAreaRect, text, LabelFontSize);
            label.color = color;
            AddOutline(label);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(EstimateLabelWidth(text, LabelFontSize), LabelHeight);
            labelRect.anchoredPosition = p;
            dotObjects.Add(label.gameObject);
            // 2026-12-25 (Jesse, world-map cleanup): edge
            // markers take part in label de-overlap too.
            labelEntries.Add(new LabelEntry
            {
                label = label,
                rect = labelRect,
                dotRect = null,
                dotPos = p,
                preferredPos = p,
                labelOnLeft = false,
                centered = true,
                isEdge = true,
                width = EstimateLabelWidth(text, LabelFontSize),
            });

            // 2026-12-04 (build #92): tap-to-travel — the edge
            // marker is its own target; the label IS the hit
            // area (no dot). worldPos is the REAL position
            // (off-map), never the clamped marker position, so
            // the destination match below sees the true point.
            tapTargets.Add(new TapTarget
            {
                displayName = name,
                worldPos = worldPos,
                kind = kind,
                town = null,
                dotPos = p,
                labelRect = labelRect,
                isEdge = true,
            });
        }

        /// <summary>Label de-overlap, 2D relaxation (2026-12-25,
        /// Jesse: clean up the world maps so locations don't look
        /// so clustered). The old sweep only ever pushed labels
        /// UP, all on the same side of their dots, clamped inside
        /// the ocean rect — a cluster became one tall pile of
        /// names far from the dots they belonged to. Now: labels
        /// start on the outward side of their dot (west half
        /// labels left, east half right, into the panel margins
        /// the wider panel gives), edge markers take part too,
        /// and overlapping label boxes push each other apart
        /// along whichever axis needs the smaller move, with a
        /// gentle spring back toward each label's home spot
        /// beside its dot. The last passes drop the spring so
        /// no two labels are left overlapping. Bounds are the
        /// whole map area (panel margins included), not just
        /// the ocean rect.</summary>
        private void DeoverlapLabels()
        {
            int n = labelEntries.Count;
            if (n == 0)
            {
                return;
            }
            Vector2[] centers = new Vector2[n];
            Vector2[] homes = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                centers[i] = LabelCenter(labelEntries[i]);
                homes[i] = PreferredLabelCenter(labelEntries[i]);
            }
            for (int iter = 0; iter < 120; iter++)
            {
                if (iter < 70)
                {
                    for (int i = 0; i < n; i++)
                    {
                        centers[i] += (homes[i] - centers[i]) * 0.015f;
                    }
                }
                for (int i = 0; i < n; i++)
                {
                    for (int j = i + 1; j < n; j++)
                    {
                        float dx = centers[j].x - centers[i].x;
                        float dy = centers[j].y - centers[i].y;
                        float minDx = (labelEntries[i].width
                            + labelEntries[j].width) * 0.5f + 10f;
                        float minDy = LabelHeight + 6f;
                        float overlapX = minDx - Mathf.Abs(dx);
                        float overlapY = minDy - Mathf.Abs(dy);
                        if (overlapX <= 0f || overlapY <= 0f)
                        {
                            continue;
                        }
                        if (overlapY <= overlapX)
                        {
                            float sign = dy > 0f ? 1f
                                : dy < 0f ? -1f
                                : (i % 2 == 0 ? 1f : -1f);
                            float push = overlapY * 0.5f + 0.01f;
                            centers[i].y -= sign * push;
                            centers[j].y += sign * push;
                        }
                        else
                        {
                            float sign = dx > 0f ? 1f
                                : dx < 0f ? -1f
                                : (i % 2 == 0 ? 1f : -1f);
                            float push = overlapX * 0.5f + 0.01f;
                            centers[i].x -= sign * push;
                            centers[j].x += sign * push;
                        }
                    }
                }
                for (int i = 0; i < n; i++)
                {
                    float halfW = labelEntries[i].width * 0.5f;
                    centers[i].x = Mathf.Clamp(centers[i].x,
                        -mapAreaHalfW + halfW + 2f,
                        mapAreaHalfW - halfW - 2f);
                    centers[i].y = Mathf.Clamp(centers[i].y,
                        -mapAreaHalfH + LabelHeight * 0.5f + 2f,
                        mapAreaHalfH - LabelHeight * 0.5f - 2f);
                }
            }
            for (int i = 0; i < n; i++)
            {
                SetLabelCenter(labelEntries[i], centers[i]);
            }
        }

        /// <summary>Coincident / near-coincident dots (sky pad,
        /// mine, water and deep stations sharing one x/z, the
        /// desert cluster) used to draw as one stacked blob.
        /// Fan each tight group out in a small ring around its
        /// true centre so every location gets its own visible
        /// dot; labels and tap targets move with their dot,
        /// and the leader lines below tie displaced labels
        /// back to their dots.</summary>
        private void SpreadCoincidentDots()
        {
            int n = labelEntries.Count;
            bool[] assigned = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (assigned[i] || labelEntries[i].isEdge)
                {
                    continue;
                }
                List<int> group = new List<int>();
                for (int j = 0; j < n; j++)
                {
                    if (assigned[j] || labelEntries[j].isEdge)
                    {
                        continue;
                    }
                    if (Vector2.Distance(labelEntries[i].dotPos,
                            labelEntries[j].dotPos) <= 9f)
                    {
                        group.Add(j);
                    }
                }
                if (group.Count < 2)
                {
                    assigned[i] = true;
                    continue;
                }
                Vector2 centroid = Vector2.zero;
                for (int k = 0; k < group.Count; k++)
                {
                    centroid += labelEntries[group[k]].dotPos;
                }
                centroid /= group.Count;
                float radius = Mathf.Min(18f, 6f + group.Count * 2f);
                for (int k = 0; k < group.Count; k++)
                {
                    int idx = group[k];
                    float angle = (-90f + 360f * k / group.Count)
                        * Mathf.Deg2Rad;
                    Vector2 fanned = centroid + new Vector2(
                        Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    LabelEntry entry = labelEntries[idx];
                    entry.dotPos = fanned;
                    if (entry.dotRect != null)
                    {
                        entry.dotRect.anchoredPosition = fanned;
                    }
                    // Fan the labels radially around the cluster
                    // too — homes all beside one shared dot are
                    // what made the pile. De-overlap then only
                    // has to tidy, not excavate.
                    Vector2 dir = new Vector2(
                        Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 labelCenter = centroid
                        + dir * (78f + group.Count * 4f);
                    entry.labelOnLeft = dir.x < 0f;
                    if (entry.rect != null)
                    {
                        entry.rect.pivot = entry.labelOnLeft
                            ? new Vector2(1f, 0.5f)
                            : new Vector2(0f, 0.5f);
                        entry.preferredPos = entry.labelOnLeft
                            ? new Vector2(
                                labelCenter.x + entry.width * 0.5f,
                                labelCenter.y)
                            : new Vector2(
                                labelCenter.x - entry.width * 0.5f,
                                labelCenter.y);
                        entry.rect.anchoredPosition = entry.preferredPos;
                    }
                    if (entry.label != null)
                    {
                        entry.label.alignment = entry.labelOnLeft
                            ? TextAnchor.MiddleRight
                            : TextAnchor.MiddleLeft;
                    }
                    labelEntries[idx] = entry;
                    assigned[idx] = true;
                    for (int t = 0; t < tapTargets.Count; t++)
                    {
                        if (tapTargets[t].labelRect == entry.rect)
                        {
                            TapTarget target = tapTargets[t];
                            target.dotPos = fanned;
                            tapTargets[t] = target;
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>A thin leader line from a dot to its label
        /// whenever de-overlap moved the label away from the
        /// dot, so a staggered cluster still reads as
        /// dot → name pairs instead of a pile of names.</summary>
        private void AddLeaderLines()
        {
            for (int i = 0; i < labelEntries.Count; i++)
            {
                LabelEntry entry = labelEntries[i];
                if (entry.isEdge)
                {
                    continue;
                }
                Vector2 center = LabelCenter(entry);
                Vector2 nearest = new Vector2(
                    Mathf.Clamp(entry.dotPos.x,
                        center.x - entry.width * 0.5f,
                        center.x + entry.width * 0.5f),
                    Mathf.Clamp(entry.dotPos.y,
                        center.y - LabelHeight * 0.5f,
                        center.y + LabelHeight * 0.5f));
                if (Vector2.Distance(entry.dotPos, nearest) < 20f)
                {
                    continue;
                }
                AddLeaderLine(entry.dotPos, nearest);
            }
        }

        private void AddLeaderLine(Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length < 1f)
            {
                return;
            }
            GameObject lineObj = new GameObject("LeaderLine");
            lineObj.transform.SetParent(mapAreaRect, false);
            Image lineImage = lineObj.AddComponent<Image>();
            lineImage.color = new Color(1f, 1f, 1f, 0.35f);
            lineImage.raycastTarget = false;
            RectTransform lineRect = lineObj.GetComponent<RectTransform>();
            lineRect.anchorMin = new Vector2(0.5f, 0.5f);
            lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            lineRect.pivot = new Vector2(0f, 0.5f);
            lineRect.sizeDelta = new Vector2(length, 2f);
            lineRect.anchoredPosition = from;
            lineRect.localEulerAngles = new Vector3(0f, 0f,
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            // Above the ocean/land, below dots, labels and the
            // live markers (the first three children).
            if (mapAreaRect.childCount > 3)
            {
                lineObj.transform.SetSiblingIndex(3);
            }
            dotObjects.Add(lineObj);
        }

        /// <summary>A label's centre in map-area coords, from
        /// its anchored pivot: left-side labels pivot on their
        /// right edge, right-side labels on their left, edge
        /// markers on their centre.</summary>
        private static Vector2 LabelCenter(LabelEntry entry)
        {
            Vector2 ap = entry.rect.anchoredPosition;
            if (entry.centered)
            {
                return ap;
            }
            return entry.labelOnLeft
                ? new Vector2(ap.x - entry.width * 0.5f, ap.y)
                : new Vector2(ap.x + entry.width * 0.5f, ap.y);
        }

        private static Vector2 PreferredLabelCenter(LabelEntry entry)
        {
            Vector2 ap = entry.preferredPos;
            if (entry.centered)
            {
                return ap;
            }
            return entry.labelOnLeft
                ? new Vector2(ap.x - entry.width * 0.5f, ap.y)
                : new Vector2(ap.x + entry.width * 0.5f, ap.y);
        }

        private static void SetLabelCenter(LabelEntry entry, Vector2 center)
        {
            if (entry.centered)
            {
                entry.rect.anchoredPosition = center;
                return;
            }
            entry.rect.anchoredPosition = entry.labelOnLeft
                ? new Vector2(center.x + entry.width * 0.5f, center.y)
                : new Vector2(center.x - entry.width * 0.5f, center.y);
        }

        /// <summary>Left edge of a label's rect.</summary>
        private static float LabelX0(LabelEntry entry)
        {
            return LabelCenter(entry).x - entry.width * 0.5f;
        }

        /// <summary>World (x, z) → anchored position in the map
        /// area (centre-anchored, north = up).</summary>
        private Vector2 MapTransform(Vector3 worldPos)
        {
            float ox = WorldData.OceanMinXFor(shownWorld);
            float oz = WorldData.OceanMinZFor(shownWorld);
            float px = (worldPos.x - ox) * mapScale - mapPixelW * 0.5f;
            float py = (worldPos.z - oz) * mapScale - mapPixelH * 0.5f;
            return new Vector2(px, py);
        }

        // ---------- tap-to-travel (build #92, Jesse) ----------

        /// <summary>Click forwarder for the map-area tap
        /// catcher (the DEST rows' DestRowTapHandler shape):
        /// IPointerClickHandler only fires on a tap, not a
        /// drag, so a swipe across the map never trips travel.</summary>
        private class MapTapHandler : MonoBehaviour, IPointerClickHandler
        {
            public WorldMapUI map;

            public void OnPointerClick(PointerEventData eventData)
            {
                if (map != null)
                {
                    map.OnMapAreaTapped(eventData);
                }
            }
        }

        private void OnMapAreaTapped(PointerEventData eventData)
        {
            if (mapAreaRect == null || eventData == null)
            {
                return;
            }
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapAreaRect, eventData.position, eventData.pressEventCamera, out local))
            {
                return;
            }
            TapTarget? best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < tapTargets.Count; i++)
            {
                TapTarget target = tapTargets[i];
                float score;
                if (!TapHit(target, local, out score))
                {
                    continue;
                }
                if (score < bestScore)
                {
                    bestScore = score;
                    best = target;
                }
            }
            // A tap on empty map does nothing — the dim
            // blocker outside the panel still closes the map.
            if (best.HasValue)
            {
                ShowTravelPrompt(best.Value);
            }
        }

        /// <summary>Hit test for one target: the dot (22 px
        /// touch slop) or its label's live rect; edge markers
        /// are label-only. Score is the distance to the dot /
        /// label centre — the nearest hit wins when labels
        /// overlap.</summary>
        private bool TapHit(TapTarget target, Vector2 p, out float score)
        {
            score = float.MaxValue;
            if (target.isEdge)
            {
                if (!LabelHit(target.labelRect, p, 10f))
                {
                    return false;
                }
                score = Vector2.Distance(p, target.labelRect.anchoredPosition);
                return true;
            }
            float d = Vector2.Distance(p, target.dotPos);
            if (d <= 22f)
            {
                score = d;
                return true;
            }
            if (LabelHit(target.labelRect, p, 8f))
            {
                score = d;
                return true;
            }
            return false;
        }

        /// <summary>A label's rect in map-area coords, from
        /// its live anchored position + pivot (DeoverlapLabels
        /// moves labels after RebuildDots, so the rect is read
        /// at tap time, never cached).</summary>
        private static bool LabelHit(RectTransform rt, Vector2 p, float pad)
        {
            if (rt == null)
            {
                return false;
            }
            Vector2 ap = rt.anchoredPosition;
            Vector2 size = rt.sizeDelta;
            Vector2 pivot = rt.pivot;
            float x0 = ap.x - pivot.x * size.x - pad;
            float x1 = ap.x + (1f - pivot.x) * size.x + pad;
            float y0 = ap.y - pivot.y * size.y - pad;
            float y1 = ap.y + (1f - pivot.y) * size.y + pad;
            return p.x >= x0 && p.x <= x1 && p.y >= y0 && p.y <= y1;
        }

        private void ShowTravelPrompt(TapTarget target)
        {
            pendingTarget = target;
            hasPendingTarget = true;
            if (travelPromptLabel != null)
            {
                travelPromptLabel.text = "Travel to " + target.displayName + "?";
            }
            if (travelPromptRoot != null)
            {
                travelPromptRoot.SetActive(true);
            }
        }

        private void HideTravelPrompt()
        {
            hasPendingTarget = false;
            if (travelPromptRoot != null)
            {
                travelPromptRoot.SetActive(false);
            }
        }

        private void OnPromptCloseTapped()
        {
            AudioManager.PlayClick();
            HideTravelPrompt();
        }

        private void OnTravelTapped()
        {
            AudioManager.PlayClick();
            if (!hasPendingTarget)
            {
                return;
            }
            TapTarget target = pendingTarget;
            HideTravelPrompt();
            Close();
            // Build #366 (Jesse): same leave-first rule as the
            // galaxy map — travel chosen on the map from a
            // station or garage leaves (the LEAVE path) before
            // the travel action starts. No-op in flight.
            if (GarageUI.GarageOpen && GarageUI.Instance != null)
            {
                GarageUI.Instance.CloseGarage();
            }
            TravelTo(target);
        }

        /// <summary>Engage travel to a tapped target through
        /// the existing mechanisms — towns through
        /// EngageTown (the mission board's tap-to-travel,
        /// build 30), everything else through
        /// EngageDestination with the matching row from
        /// GetAutopilotDestinations. Guards and toasts are
        /// the destinations' own (garage open, no vehicle,
        /// underground) — the map never invents a route.</summary>
        private void TravelTo(TapTarget target)
        {
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            if (lockSystem == null)
            {
                if (HUD.IsCreated)
                {
                    HUD.Instance.ShowMessage("DEST unavailable", 1.5f);
                }
                return;
            }
            if (target.kind == TapKind.Town && target.town.HasValue)
            {
                lockSystem.EngageTown(target.town.Value);
                return;
            }
            List<TargetLockSystem.AutopilotDestination> dests =
                TargetLockSystem.GetAutopilotDestinations();
            TargetLockSystem.AutopilotDestination? match = null;
            if (dests != null)
            {
                for (int i = 0; i < dests.Count; i++)
                {
                    TargetLockSystem.AutopilotDestination d = dests[i];
                    if (target.kind == TapKind.StuntGate && d.IsStuntGate)
                    {
                        match = d;
                        break;
                    }
                    if (target.kind == TapKind.InterWorldGate && d.IsInterWorldGate)
                    {
                        match = d;
                        break;
                    }
                    // Target range + space stations: no flag of
                    // their own, so match by position. 150 m is
                    // generous (garage zones are 25 m) and the
                    // list holds one row per position, so the
                    // first match is the only match.
                    if (target.kind == TapKind.Place
                        && Vector3.Distance(d.Position, target.worldPos) < 150f)
                    {
                        match = d;
                        break;
                    }
                }
            }
            if (match.HasValue)
            {
                lockSystem.EngageDestination(match.Value);
                return;
            }
            if (HUD.IsCreated)
            {
                if (target.kind == TapKind.InterWorldGate)
                {
                    HUD.Instance.ShowMessage("The jump gate is only reachable from space", 2.5f);
                }
                else
                {
                    HUD.Instance.ShowMessage("No route to " + target.displayName, 2f);
                }
            }
        }

        /// <summary>Station-kind colours — the HUD's
        /// StationMarkerColor values, copied so the map and the
        /// HUD markers always agree (Vossk reads green whatever
        /// its kind, build 21).</summary>
        private static Color StationColor(string name, Vector3 position)
        {
            // 2026-12-06 (build #174): town names no longer carry
            // a " — Vossk" / " — Void" suffix (Vossk towns are GoF2
            // station names, Void towns are invented names), so the
            // world is read from the position instead — WorldForX
            // is the established position→world map (x >= 30000
            // Void, x >= 10000 Vossk, else Terran). The exact-name
            // matches below still apply to the Terran names.
            WorldId stationWorld = WorldData.WorldForX(position.x);
            bool isVossk = stationWorld == WorldId.Vossk;
            bool isVoid = stationWorld == WorldId.Void;
            bool isMars = stationWorld == WorldId.Mars;
            string baseName = name;
            if (isVossk)
            {
                return new Color(0.30f, 0.95f, 0.45f, 1f);
            }
            if (isVoid)
            {
                return new Color(0.75f, 0.13f, 0.50f, 1f);
            }
            // 2026-12-06 (build #186 — Martian Prime): every Mars
            // station marker reads rust orange, whatever its kind.
            if (isMars)
            {
                return new Color(1.00f, 0.45f, 0.12f, 1f);
            }
            if (baseName == "Moon Station")
            {
                return new Color(0.92f, 0.93f, 0.96f, 1f);
            }
            if (baseName == "Space Station")
            {
                return new Color(0.55f, 1f, 0.60f, 1f);
            }
            if (baseName == "Sky Station")
            {
                return new Color(0.55f, 0.85f, 1f, 1f);
            }
            if (baseName == "Mine Central" || baseName == "West Drift"
                || baseName == "East Drift"
                || baseName == TargetLockSystem.MineExitDestinationName)
            {
                return new Color(1f, 0.55f, 0.15f, 1f);
            }
            if (baseName.IndexOf("Deep", System.StringComparison.Ordinal) >= 0)
            {
                return new Color(0.72f, 0.55f, 1f, 1f);
            }
            if (baseName.IndexOf("Water", System.StringComparison.Ordinal) >= 0
                || position.y < -1f)
            {
                return new Color(0.35f, 0.80f, 1f, 1f);
            }
            return AccentColor;
        }

        // ---------- live markers ----------

        private void UpdatePlayerArrow()
        {
            if (playerArrowText == null)
            {
                return;
            }
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null)
            {
                playerArrowText.gameObject.SetActive(false);
                playerYouText.gameObject.SetActive(false);
                return;
            }
            Transform t = gm.PlayerVehicle.transform;
            Vector3 pos = t.position;
            float ox = WorldData.OceanMinXFor(shownWorld);
            float oz = WorldData.OceanMinZFor(shownWorld);
            float ex = WorldData.OceanMaxXFor(shownWorld);
            float ez = WorldData.OceanMaxZFor(shownWorld);
            bool onMap = pos.x >= ox && pos.x <= ex && pos.z >= oz && pos.z <= ez;
            Vector2 p = MapTransform(pos);
            float inset = 14f;
            p.x = Mathf.Clamp(p.x, -mapPixelW * 0.5f + inset, mapPixelW * 0.5f - inset);
            p.y = Mathf.Clamp(p.y, -mapPixelH * 0.5f + inset, mapPixelH * 0.5f - inset);
            if ((playerArrowRect.anchoredPosition - p).sqrMagnitude > 0.01f)
            {
                playerArrowRect.anchoredPosition = p;
            }
            // Yaw 0 faces +z (north, up on the map); yaw 90 faces
            // +x (east, right). The arrow glyph points up at
            // rotation 0, so rotate it by −yaw.
            float yaw = t.eulerAngles.y;
            playerArrowRect.localEulerAngles = new Vector3(0f, 0f, -yaw);
            playerArrowText.color = onMap ? Color.white : OffMapColor;
            if (!playerArrowText.gameObject.activeSelf)
            {
                playerArrowText.gameObject.SetActive(true);
            }
            RectTransform youRect = playerYouText.rectTransform;
            Vector2 youPos = new Vector2(p.x, p.y - 22f);
            if ((youRect.anchoredPosition - youPos).sqrMagnitude > 0.01f)
            {
                youRect.anchoredPosition = youPos;
            }
            string youText = onMap ? "YOU" : "YOU — OFF MAP";
            if (playerYouText.text != youText)
            {
                playerYouText.text = youText;
            }
            if (!playerYouText.gameObject.activeSelf)
            {
                playerYouText.gameObject.SetActive(true);
            }
        }

        private void RefreshMarkers(bool force)
        {
            Vector3? destPos = null;
            string destName = null;
            TargetLockSystem targetLock = TargetLockSystem.Instance;
            GameManager gm = GameManager.Instance;
            bool autopilotActive = gm != null && gm.PlayerVehicle != null
                && gm.PlayerVehicle.GetComponent<VehicleController>() != null
                && gm.PlayerVehicle.GetComponent<VehicleController>().IsAutopilotActive;
            if (targetLock != null && targetLock.HasStationLock && autopilotActive)
            {
                destPos = targetLock.StationTargetPosition;
                destName = LookupDestinationName(destPos.Value);
            }

            Vector3? missionPos = null;
            string missionLabel = null;
            if (ObjectiveMarker.IsCreated)
            {
                ObjectiveMarker objective = ObjectiveMarker.Instance;
                if (objective != null && objective.HasObjective)
                {
                    missionPos = objective.CurrentObjectivePosition;
                    missionLabel = objective.CurrentObjectiveLabel;
                    if (missionLabel != null && missionLabel.Length > 30)
                    {
                        missionLabel = missionLabel.Substring(0, 27) + "...";
                    }
                }
            }

            // One point for both: show only the mission star.
            if (destPos.HasValue && missionPos.HasValue
                && Vector3.Distance(destPos.Value, missionPos.Value) < 150f)
            {
                destPos = null;
                destName = null;
            }

            if (destMarkerText != null)
            {
                bool showDest = destPos.HasValue;
                if (destMarkerText.gameObject.activeSelf != showDest)
                {
                    destMarkerText.gameObject.SetActive(showDest);
                }
                if (destLabelText.gameObject.activeSelf != showDest)
                {
                    destLabelText.gameObject.SetActive(showDest);
                }
                if (showDest)
                {
                    destMarkerText.rectTransform.anchoredPosition =
                        MapTransform(destPos.Value);
                    string text = "DEST: " + (destName ?? "DEST");
                    if (force || text != lastDestLabel)
                    {
                        lastDestLabel = text;
                        destLabelText.text = text;
                        destLabelText.rectTransform.sizeDelta =
                            new Vector2(EstimateLabelWidth(text, LabelFontSize), LabelHeight);
                    }
                    destLabelText.rectTransform.anchoredPosition =
                        MapTransform(destPos.Value) + new Vector2(16f, 0f);
                }
            }
            if (missionMarkerText != null)
            {
                bool showMission = missionPos.HasValue;
                if (missionMarkerText.gameObject.activeSelf != showMission)
                {
                    missionMarkerText.gameObject.SetActive(showMission);
                }
                if (missionLabelText.gameObject.activeSelf != showMission)
                {
                    missionLabelText.gameObject.SetActive(showMission);
                }
                if (showMission)
                {
                    missionMarkerText.rectTransform.anchoredPosition =
                        MapTransform(missionPos.Value);
                    string text = missionLabel ?? string.Empty;
                    if (force || text != lastMissionLabel)
                    {
                        lastMissionLabel = text;
                        missionLabelText.text = text;
                        missionLabelText.rectTransform.sizeDelta =
                            new Vector2(EstimateLabelWidth(text, LabelFontSize), LabelHeight);
                    }
                    missionLabelText.rectTransform.anchoredPosition =
                        MapTransform(missionPos.Value) + new Vector2(16f, 0f);
                }
            }
        }

        private static string LookupDestinationName(Vector3 position)
        {
            List<TargetLockSystem.AutopilotDestination> dests =
                TargetLockSystem.GetAutopilotDestinations();
            if (dests != null)
            {
                for (int i = 0; i < dests.Count; i++)
                {
                    if (Vector3.Distance(dests[i].Position, position) < 1f)
                    {
                        return dests[i].Name;
                    }
                }
            }
            return null;
        }

        // ---------- small builders (self-contained) ----------

        /// <summary>Self-contained label builder (same pattern as
        /// SkyRingCourse.CreateLabel): Arial, white, MiddleCenter,
        /// not a raycast target.</summary>
        private static Text CreateLabel(Transform parent, string text, int fontSize)
        {
            GameObject labelObj = new GameObject("WorldMapLabel");
            labelObj.transform.SetParent(parent, false);
            Text label = labelObj.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.text = text;
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private static void AddOutline(Text label)
        {
            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1f, -1f);
        }

        /// <summary>Plain text button (Image + Button + Text,
        /// no label measuring) for the travel prompt bar —
        /// the build-24 lesson, same shape as the close
        /// button below. The caller sets the size.</summary>
        private static Button CreatePromptButton(Transform parent, string text)
        {
            GameObject buttonObj = new GameObject("PromptButton_" + text);
            buttonObj.transform.SetParent(parent, false);
            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.22f, 0.28f, 1f);
            buttonImage.sprite = GoF2RoundButtonStyle.Centre;
            Button button = buttonObj.AddComponent<Button>();
            GameObject textObj = new GameObject("Label");
            textObj.transform.SetParent(buttonObj.transform, false);
            Text label = textObj.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.text = text;
            label.fontSize = 18;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>Plain 44x44 close button (Image + Button +
        /// Text "X", no label measuring) — the build-24 lesson:
        /// the measuring path used to kill the open.</summary>
        private static Button CreateCloseButton(Transform parent, string name)
        {
            GameObject buttonObj = new GameObject(name);
            buttonObj.transform.SetParent(parent, false);
            Image buttonImage = buttonObj.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.22f, 0.28f, 1f);
            buttonImage.sprite = GoF2RoundButtonStyle.Centre;
            Button button = buttonObj.AddComponent<Button>();
            RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(44f, 44f);
            GameObject textObj = new GameObject("X");
            textObj.transform.SetParent(buttonObj.transform, false);
            Text text = textObj.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = "X";
            text.fontSize = 20;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return button;
        }
    }
}
