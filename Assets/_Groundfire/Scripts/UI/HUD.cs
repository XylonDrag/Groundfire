using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Groundfire
{
    /// <summary>
    /// HUD (W4, DESIGN.md §8 + §10). Singleton, builds its Canvas IN CODE
    /// (legacy UnityEngine.UI only): speed, HP bar, fuel bar, credits,
    /// cargo, reputation, mission tracker (up to 3, with Abandon buttons),
    /// compass strip (N/E/S/W + objective tick), crosshair, garage prompt,
    /// damage-flash vignette, message toasts, world-bounds warning.
    /// 2026-11-30 (item 10): a SHIELD bar sits above the HULL bar in
    /// the drive panel (hidden when no shield is fitted).
    ///
    /// Android-only scope (2026-11-27): there are NO desktop key hints in
    /// this HUD. Nothing here reads Input directly; the tracker Abandon
    /// buttons call MissionManager, and MISSIONS (MobileControls) toggles
    /// the tracker panel via ToggleTrackerPanel().
    ///
    /// §10 API: ShowMessage(string, float), SetObjective(string),
    /// DamageFlash(). Extras for other workers: RefreshTracker(),
    /// ToggleTrackerPanel(), SetTrackerExpanded(bool), ShowGaragePrompt(bool),
    /// ShowBoundsWarning(bool), ShowVehicleDestroyed(), HideVehicleDestroyed(),
    /// SetHUDVisible(bool). The objective line is owned by ObjectiveMarker
    /// (distance readout); SetObjective is its write path.
    /// Max HP is tracked as the highest Health observed — §10 exposes no
    /// max-HP accessor (see DEVIATIONS.md). Fuel capacity is 100 (§2).
    /// 2026-11-29: the hull bar now uses the vehicle's TRUE max health
    /// (VehicleController.Data.MaxHealth, armor upgrades baked in) for its
    /// full scale, with a "HULL current / max" readout and GoF2-style
    /// green -> yellow -> red coloring; the observed-max is kept only as
    /// a fallback if Data is ever null.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        private static HUD instance;
        public static HUD Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("HUD");
                    instance = go.AddComponent<HUD>();
                }
                return instance;
            }
        }

        public static bool IsCreated { get { return instance != null; } }

        private GameObject canvasObj;
        private GameObject trackerPanel;
        // Build #439 (Jesse): the MISSIONS tracker starts
        // closed — it opens only when the user presses the
        // MISSIONS button (ToggleTrackerPanel), and closes on
        // the next press.
        private bool trackerExpanded = false;

        private Text speedText;
        // 2026-12-05 (build #126, Jesse): speedometer — the true
        // speed is MEASURED from the vehicle's actual displacement
        // per frame, not read from VehicleController.Speed. Speed is
        // a commanded along-path scalar: it misses the hill-jump
        // vertical velocity, the dodge lateral burst (18 m/s) and
        // the maneuver lateral slide, all of which are real
        // displacement the player feels. Displacement magnitude is
        // the 3D speed (climb / dive / jump vertical included) in
        // every mode — drive, fly, dive, space — and both worlds,
        // because the HUD is shared and the measurement is
        // mode-blind. Teleports (jump gate, respawn, moon wrap)
        // move thousands of metres in one frame; anything over
        // TeleportSpeedGuard m/s is a teleport, not speed, so the
        // last good value is held for that one frame.
        private const float TeleportSpeedGuard = 500f;
        private Vector3 lastSpeedPos;
        private float lastSpeedTime;
        private float lastTrueSpeed;
        private bool speedMeasureReady;
        private Text creditsText;
        private Text cargoText;
        private Text repText;
        private Image hullFill;
        private Text hullLabelText;
        private Text hullValueText;
        // 2026-11-30 (cluster C, item 10): shield bar alongside the
        // HULL bar — same drive panel, shield row above hull (shield
        // is the outer layer, matching the damage order). Hidden when
        // no shield is fitted (ShieldPoolMax 0).
        private Image shieldFill;
        private Text shieldLabelText;
        private Text shieldValueText;
        // Build #449 (Jesse): ARMOUR bar between SHIELD and HULL —
        // the damage order shield -> armour -> hull made visible.
        // The panel had no armour row, so hull damage after the
        // unseen armour pool emptied looked like armour was skipped.
        private Image armourFill;
        private Text armourLabelText;
        private Text armourValueText;
        // 2026-12-02 (Jesse): the drive panel hugs its content —
        // with no shield fitted the whole SHIELD section is blank
        // space, so the panel shrinks (148 -> 106) and the HULL row
        // moves up to meet the speed row. drivePanelRect /
        // garagePromptRect are kept so RefreshReadouts can re-lay
        // out when a shield is fitted or removed; the bool caches
        // the last applied state so the layout is only touched on
        // change.
        private RectTransform drivePanelRect;
        private RectTransform garagePromptRect;
        private bool drivePanelHasShield;
        private bool drivePanelHasArmour;
        private Text objectiveText;
        private Text toastText;
        // Build #463 (Jesse): voice profile picture — a small
        // 84x84 portrait shown while an AI voice speaks in flight
        // (the Void-incursion announcer beside its toast, Keith
        // on dock arrival / undock). Display-only (raycastTarget
        // false), top-centre-left under the toast band
        // (x 280..364, top -176..-260 in the 1280x720 reference):
        // clear of the left button column, HIDE BUTTONS above and
        // the centred status lines' text. Station-control and
        // repair-engineer lines play while docked, where this HUD
        // is hidden, so those show in the garage instead
        // (GarageUI.ShowVoicePortrait).
        private RawImage voicePortraitImage;
        private Coroutine voicePortraitRoutine;
        private readonly System.Collections.Generic.Dictionary<string, Texture2D>
            voicePortraitCache =
                new System.Collections.Generic.Dictionary<string, Texture2D>();
        // 2026-12-08 (build #304, Jesse): the Void radio-call overlay —
        // the Void agent portrait + purple glyph text, floating directly
        // on the game view with NO panel, border, or background rectangle
        // (Jesse, 2026-12-08: "Without it, just the character and
        // text"). The portrait keeps its own baked-in dark backing —
        // that is part of the portrait image, not a panel. Both images
        // are display-only (raycastTarget false) and live in an
        // invisible positioning container (voidCallRoot — a bare
        // RectTransform, no Image), shown/hidden as one unit.
        private GameObject voidCallRoot;
        private RawImage voidCallPortraitImage;
        private RawImage voidCallTextImage;
        private Texture2D voidCallPortraitTexture;
        private Texture2D voidCallTextTexture;
        private bool voidCallPortraitWarned;
        private bool voidCallTextWarned;
        // 1280x720 reference space: top-centre, 8 px below the toast
        // band (toast bottom -168), portrait left, text right.
        // v562 (Jesse): show the full Void profile picture
        // without cutting it off — the portrait is tall
        // (276x720), so the overlay is sized to its exact
        // aspect (92x240) instead of squeezing it into the
        // old 61x160 slot.
        private const float VoidCallWidth = 651f;
        private const float VoidCallHeight = 240f;
        private const float VoidCallTopOffset = -176f;
        private Text lockText;
        private Text diveText;
        private Text crushText;
        // Build #416 (Jesse): persistent radiation-damage line
        // at the top, written by EquipmentSystems while gamma /
        // supernova radiation is damaging the ship.
        private Text radiationText;
        // Build #417 (Jesse): Void Boss HP bar, shown for the
        // whole battle while the boss is alive (UpdateBossHp).
        private GameObject bossHpPanel;
        private Text bossHpText;
        private Image bossHpFill;
        private Text altText;
        private Text targetText;
        // 2026-12-08 (build #275, Jesse): hooked-fish distance,
        // written every frame by OceanFishing while a harpoon hunt
        // runs — see SetHuntStatus below.
        private Text huntText;
        private Text garagePromptText;
        private Text boundsText;
        private Image flashImage;
        // 2026-11-30 (Jesse): centre crosshair — the gun fires along
        // the camera-centre ray, so this marks the aim point. Kept as
        // a field so Update() can tint it on lock and hide it while
        // paused / destroyed; the two bools cache the last applied
        // state so the colour / active flag are only touched on change.
        private Text crosshairText;
        private RectTransform crosshairRect;
        private bool crosshairVisible = true;
        private bool crosshairLocked;
        // Build #403 sight lock-on: closing brackets + LOCKING %
        // around the crosshair while dwell progress builds.
        private readonly Text[] sightLockBrackets = new Text[4];
        private Text sightLockPercentText;
        private float sightLockShownProgress = -1f;
        private bool crosshairManualAim;
        private Vector2 crosshairViewport = new Vector2(0.5f, 0.5f);
        private GameObject destroyedPanel;
        private Text destroyedText;
        // Build #392 (Jesse): sky-ceiling YES/NO prompt — its
        // own modal canvas (sortingOrder 123, above the flight
        // controls 50 and the DEST/WINGMEN pickers 120-122,
        // below the save picker 130 and loading screen 200),
        // built lazily on first show. The full-screen dim
        // raycast-blocks every button under it while it is up,
        // so no underlying button can be tapped through it;
        // YES/NO are separated half-width buttons inside the
        // box and never overlap each other.
        private GameObject skyCeilingCanvasObj;
        // Build #403: system jumpgate prev/next prompt.
        private GameObject systemGateCanvasObj;
        private Text systemGatePrevLabel;
        private Text systemGateNextLabel;
        // Build #430 (Jesse): gate-route guidance — title +
        // prev/next buttons/nodes kept so the choice toward
        // the Galaxy Map destination can be starred and
        // highlighted at every gate prompt.
        private Text systemGateTitleLabel;
        private Button systemGatePrevButton;
        private Button systemGateNextButton;
        private Button systemGatePrevNodeButton;
        private Button systemGateNextNodeButton;
        // Build #403 mini-map nodes (prev / current / next).
        private Text systemGatePrevNodeLabel;
        private Text systemGateNextNodeLabel;
        private Text systemGateCurrentNodeLabel;
        private Image systemGatePrevDot;
        private Image systemGateNextDot;
        private Image systemGateCurrentDot;
        private System.Func<bool> systemGatePrev;
        private System.Func<bool> systemGateNext;
        private System.Action systemGateCancel;
        // Build #417 (Jesse): nearby-planet section of the
        // system-gate prompt — other member planets of the
        // current system, 8 per page (4x2), < > paging.
        private const int SystemGatePlanetsPerPage = 8;
        private Button[] systemGatePlanetButtons;
        private Text[] systemGatePlanetLabels;
        private Text systemGatePlanetHeader;
        private Button systemGatePlanetPrevPage;
        private Button systemGatePlanetNextPage;
        private WorldId[] systemGatePlanets;
        private string[] systemGatePlanetNames;
        private int systemGatePlanetPage;
        private System.Func<WorldId, bool> systemGatePlanetTravel;
        public bool IsSystemGatePromptOpen
        {
            get
            {
                return systemGateCanvasObj != null
                    && systemGateCanvasObj.activeSelf;
            }
        }
        private Text skyCeilingHintText;
        private System.Func<bool> skyCeilingYes;
        private System.Action skyCeilingNo;
        public bool IsSkyCeilingPromptOpen
        {
            get
            {
                return skyCeilingCanvasObj != null
                    && skyCeilingCanvasObj.activeSelf;
            }
        }

        // Compass strip (pooled labels, repositioned — no per-frame allocs).
        private RectTransform compassPanelRect;
        private Text compassNorth;
        private Text compassEast;
        private Text compassSouth;
        private Text compassWest;
        private Text compassObjective;
        private const float CompassHalfWidth = 190f;
        private const float CompassVisibleDegrees = 65f;

        // Tracker rows (pooled, 3 max).
        private Text[] trackerTexts = new Text[3];
        private Button[] trackerAbandonButtons = new Button[3];
        private GameObject[] trackerRows = new GameObject[3];

        // Station markers (GoF2-style, 2026-11-30, Jesse): every
        // station gets a name label near it while on screen, and
        // clamps to the screen edge (with a direction arrow) when
        // it goes out of view — the way Galaxy on Fire 2 does it.
        // Pooled like the compass labels: a fixed set of Text
        // objects, repositioned per frame, never allocated per
        // frame. The list itself comes from the LIVE autopilot
        // list (TargetLockSystem.GetAutopilotDestinations — the
        // same source as the DEST picker), refreshed once a
        // second; the jump gate is skipped (not a station).
        private const int MaxStationMarkers = 32;
        // Build #406 (Jesse, Kappa Aquarian label flood): cap how
        // many destination labels draw at once. Kappa has 8 towns
        // + 15 ocean stations, all within the old 25 km range, so
        // 23+ full-length labels flooded the screen. Now the
        // nearest 12 draw (on-screen first), at most 6 of them
        // edge arrows, nothing past 9 km, fading with distance.
        // DEST/Khador still list everything.
        private const int MaxVisibleStationMarkers = 12;
        private const int MaxEdgeStationMarkers = 6;
        private const float StationMarkerMaxDistance = 9000f;
        private const float StationMarkerRefreshInterval = 1f;
        private const float StationMarkerTextInterval = 0.25f;
        private const float StationMarkerEdgeMargin = 64f;
        private const float StationMarkerHideDistance = 100f;
        private Canvas hudCanvas;

        // 2026-12-05 (build #130, Jesse — radar on land and in
        // space): the radar scope lives in its own component
        // (RadarScope) but parents its panel to this canvas, so it
        // hides with the garage / menu / photo mode exactly like
        // the rest of the HUD. HUD owns nothing else about it.
        public Canvas HudCanvas { get { return hudCanvas; } }
        private Camera markerCamera;
        private GameObject[] markerObjs = new GameObject[MaxStationMarkers];
        private Text[] markerTexts = new Text[MaxStationMarkers];
        private string[] markerLastText = new string[MaxStationMarkers];
        // Build #383 (flicker round 4): identity of the destination
        // each pooled slot currently shows, so a slot whose station
        // changed recomposes its text the same frame instead of
        // wearing the old station's name at the new station's
        // position until the 4 Hz text refresh.
        private string[] markerSlotKey = new string[MaxStationMarkers];
        // 2026-11-30 marker spacing: screen positions (px) of the
        // visible markers this frame, for the de-overlap pass.
        private float[] markerPosX = new float[MaxStationMarkers];
        private float[] markerPosY = new float[MaxStationMarkers];
        private bool[] markerVisible = new bool[MaxStationMarkers];
        private float[] markerDist = new float[MaxStationMarkers];
        private bool[] markerOnScreen = new bool[MaxStationMarkers];
        private bool[] markerShow = new bool[MaxStationMarkers];
        private System.Collections.Generic.List<TargetLockSystem.AutopilotDestination> markerStations;
        private float markerRefreshTimer;
        private float markerTextTimer;
        // The zone the marker list was last built for — a flip
        // forces an immediate rebuild (see UpdateStationMarkers).
        private bool markerInSpace;

        // Mission markers (GoF2-style, 2026-12-02 build 32,
        // Jesse — "Where is the old relay?"): every ACTIVE
        // mission gets a name label, same pattern as the station
        // markers above (pooled Texts, on-screen position +
        // edge-clamped with a direction arrow + distance), so a
        // mission target is findable from anywhere in the world
        // — not just when the 3.6 m tracked diamond happens to
        // be on screen. Max 3: MissionManager.MaxActiveMissions.
        // Tracked mission = gold "★", the others pale gold "◆".
        // A separate pool from the stations so the two sets can
        // be de-overlapped against each other (see
        // SeparateMissionMarkers) instead of piling up.
        private const int MaxMissionMarkers = 3;
        private GameObject[] missionMarkerObjs = new GameObject[MaxMissionMarkers];
        private Text[] missionMarkerTexts = new Text[MaxMissionMarkers];
        private string[] missionMarkerLastText = new string[MaxMissionMarkers];
        private float[] missionMarkerPosX = new float[MaxMissionMarkers];
        private float[] missionMarkerPosY = new float[MaxMissionMarkers];
        private bool[] missionMarkerVisible = new bool[MaxMissionMarkers];
        private System.Collections.Generic.List<MissionInstance> missionMarkerMissions;
        private float missionMarkerRefreshTimer;
        private float missionMarkerTextTimer;

        // Sonar scope (2026-12-05, build #129 — Jesse: sonar
        // while diving). A dive-only panel: player at the centre,
        // live blips at true relative bearing + horizontal
        // distance, each labelled with what it is. Stations from
        // the live autopilot list (underwater ones only), NPCs
        // from GetAllLiveNpcs (underwater ones only), animals
        // from CreatureSpawner.CollectWaterContacts (water kinds
        // only). Range 1000 m, heading-up (bow = up). Pooled
        // like the station markers: fixed blip + label Texts,
        // repositioned per refresh, never allocated per frame.
        // The panel sits in the one free rect that clears every
        // diving-visible button in every control scheme at
        // 1280x720 (x 256-460, y 210-380 — see check 6 in
        // hud_layout_check.py).
        private GameObject sonarPanel;
        private RectTransform sonarSweepRect;
        private const float SonarRange = 1000f;
        private const int MaxSonarContacts = 40;
        private const int MaxSonarLabels = 8;
        private const float SonarLabelMinGap = 24f;
        private const float SonarRefreshInterval = 0.25f;
        private const float SonarSweepDegreesPerSecond = 60f;
        private const float SonarPanelWidth = 204f;
        private const float SonarPanelHeight = 170f;
        private const float SonarScopeRadius = 70f;
        private const float SonarPlotRadius = 66f;
        private readonly Vector2 sonarScopeCentre = new Vector2(102f, 76f);
        private readonly Color sonarStationColor = new Color(0.25f, 0.85f, 1f, 1f);
        private readonly Color sonarNpcColor = new Color(1f, 0.5f, 0.2f, 1f);
        private readonly Color sonarAnimalColor = new Color(0.6f, 1f, 0.5f, 1f);
        private readonly Color sonarSweepColor = new Color(0.2f, 1f, 0.4f, 0.45f);
        private GameObject[] sonarBlipObjs = new GameObject[MaxSonarContacts];
        private Text[] sonarBlipTexts = new Text[MaxSonarContacts];
        private GameObject[] sonarLabelObjs = new GameObject[MaxSonarContacts];
        private Text[] sonarLabelTexts = new Text[MaxSonarContacts];
        private string[] sonarLabelLastText = new string[MaxSonarContacts];
        private float sonarRefreshTimer;
        private float sonarStationTimer;
        private float sonarSweepAngle;
        private bool sonarVisible;
        private static Texture2D sonarScopeTexture;
        private readonly List<TargetLockSystem.AutopilotDestination> sonarStations =
            new List<TargetLockSystem.AutopilotDestination>();
        private readonly List<CreatureSpawner.WaterCreatureContact> sonarCreatures =
            new List<CreatureSpawner.WaterCreatureContact>();
        private readonly List<SonarContact> sonarContacts = new List<SonarContact>();
        private readonly List<SonarContact> sonarPlotted = new List<SonarContact>();
        private readonly float[] sonarLabelX = new float[MaxSonarContacts];
        private readonly float[] sonarLabelY = new float[MaxSonarContacts];

        private struct SonarContact
        {
            public int Rank;        // 0 station, 1 NPC, 2 animal
            public string Label;
            public Vector3 Position;
            public float Distance;  // horizontal metres from the player
            public Color Color;
        }

        /// <summary>
        /// 2026-12-05 (build #129 — Jesse: sonar while diving).
        /// The player is diving iff their vehicle is in dive
        /// mode (IsDiving — the dive controller's own state,
        /// not merely near water) and not in space. Used for
        /// the sonar panel (show while diving, hide on surface /
        /// fly / drive). The pause + garage states are handled
        /// by the callers (pause returns early in Update,
        /// garage deactivates the canvas).
        /// </summary>
        private bool IsSonarVisible(VehicleController vehicle)
        {
            return vehicle != null && vehicle.IsDiving && !JumpGateSystem.IsInSpace;
        }

        private float refreshTimer;
        private float toastTimer;
        private float flashAlpha;
        private float maxHpObserved;

        private static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.09f, 0.62f);
        private static readonly Color TextColor = new Color(0.93f, 0.93f, 0.90f, 1f);
        private static readonly Color AccentColor = new Color(1f, 0.72f, 0.15f, 1f);
        private static readonly Color HpColor = new Color(0.25f, 0.85f, 0.30f, 1f);
        private static readonly Color HullYellowColor = new Color(1f, 0.85f, 0.15f, 1f);
        private static readonly Color HullRedColor = new Color(1f, 0.20f, 0.15f, 1f);
        private static readonly Color ShieldColor = new Color(0.25f, 0.65f, 1f, 1f);
        // 2026-11-30 (Jesse): armour-bar colour — bronze, distinct
        // from the shield's cyan and the hull's green/yellow/red.
        // There is no armour colour anywhere else in the tree, so
        // this is the one definition (player + target meters share it).
        private static readonly Color ArmourColor = new Color(0.85f, 0.55f, 0.25f, 1f);
        private static readonly Color CrosshairColor = new Color(1f, 1f, 1f, 0.95f);
        private static readonly Color CrosshairLockedColor = new Color(1f, 0.25f, 0.15f, 1f);
        private static readonly Color CrosshairManualAimColor = new Color(0.15f, 0.85f, 1.00f, 1f);

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            BuildUI();
            WorldData.OnOriginShifted += OnOriginShifted407;
            // PauseMenu is hidden UI with no auto-show; make sure it exists
            // so InputProvider.PausePressed has a reader from boot.
            PauseMenu.EnsureExists();
            // PhotoMode is the same shape (hidden UI, no auto-show);
            // make sure it exists so the FREEZE button has a target.
            PhotoMode.EnsureExists();
        }

        // Build #407 / v399 (Jesse: floating-origin relayout):
        // cached render positions ride the origin shift.
        private void OnOriginShifted407(float deltaX)
        {
            markerStations = null; // rebuild in new render space
        }

        private void OnDestroy()
        {
            WorldData.OnOriginShifted -= OnOriginShifted407;
        }


        private void Update()
        {
            if (canvasObj == null || !canvasObj.activeSelf)
            {
                return;
            }

            // Toast + damage flash timers (real time so they still fade
            // if the world is paused).
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastText != null)
                {
                    toastText.gameObject.SetActive(false);
                }
            }
            if (flashAlpha > 0f)
            {
                flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 1.4f);
                if (flashImage != null)
                {
                    Color c = flashImage.color;
                    c.a = flashAlpha;
                    flashImage.color = c;
                }
            }

            UpdateCompass();
            UpdateBossHp();
            UpdateCrosshair();
            UpdateStationMarkers();
            UpdateMissionMarkers();
            UpdateSonar(); // build #129: dive-only sonar scope.

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 0.2f)
            {
                refreshTimer = 0f;
                RefreshReadouts();
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the centre crosshair. It lives on the
        /// HUD canvas, so the garage / main menu / photo mode hide it
        /// with the rest of the HUD (SetHUDVisible / SetHudVisible
        /// deactivate the canvas, and Update() early-returns while it
        /// is inactive). The pause menu leaves the canvas up, so the
        /// crosshair is hidden explicitly while paused — and while
        /// there is no live player vehicle (destroyed / not yet
        /// spawned) there is nothing to aim at. Red while an NPC is
        /// locked (TargetLockSystem.HasNpcLock), white otherwise.
        /// 2026-12-01 (Jesse): manual aim — cyan and following the
        /// dragged aim point while the TARGET toggle is on.
        /// Colour / active flag are only touched when the state
        /// changes, so this costs nothing on a steady frame.
        /// </summary>
        private void UpdateCrosshair()
        {
            if (crosshairText == null)
            {
                return;
            }
            bool visible = true;
            if (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
            {
                visible = false;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                visible = false;
            }
            if (visible != crosshairVisible)
            {
                crosshairVisible = visible;
                crosshairText.gameObject.SetActive(visible);
            }
            if (!visible)
            {
                UpdateSightLockReticle(null);
                return;
            }
            // 2026-12-01 (Jesse): manual aim — the crosshair
            // follows the dragged aim point instead of sitting at
            // screen centre, and turns cyan (the TARGET button's
            // colour) while manual aim holds it; the lock red only
            // shows when manual aim is off. Position / colour are
            // only touched when the state changes, so this costs
            // nothing on a steady frame.
            bool manualAim = MobileControls.ManualAimOn;
            Vector2 aimViewport = MobileControls.ManualAimViewport;
            if (manualAim != crosshairManualAim || aimViewport != crosshairViewport)
            {
                crosshairManualAim = manualAim;
                crosshairViewport = aimViewport;
                if (crosshairRect != null)
                {
                    crosshairRect.anchoredPosition = manualAim
                        ? new Vector2((aimViewport.x - 0.5f) * Screen.width,
                            (aimViewport.y - 0.5f) * Screen.height)
                        : Vector2.zero;
                }
            }
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            bool locked = lockSystem != null && lockSystem.HasAnyLock;
            if (locked != crosshairLocked)
            {
                crosshairLocked = locked;
            }
            // Build #404 (Jesse): crosshair red while locked,
            // normal when unlocked — lock red wins over
            // manual-aim cyan.
            Color wantedColor = locked ? CrosshairLockedColor
                : manualAim ? CrosshairManualAimColor
                : CrosshairColor;
            if (crosshairText.color != wantedColor)
            {
                crosshairText.color = wantedColor;
            }
            UpdateSightLockReticle(lockSystem);
        }

        /// <summary>Build #403: sight lock-on reticle — four
        /// corner brackets close from 92 px to 40 px around the
        /// crosshair as dwell progress builds, with LOCKING %
        /// under it. Pure display (raycastTarget off via
        /// CreateText defaults are untouched — Texts never block
        /// buttons here), follows manual aim like the crosshair.</summary>
        private void UpdateSightLockReticle(TargetLockSystem lockSystem)
        {
            float progress = lockSystem != null && lockSystem.IsSightLocking
                ? lockSystem.SightLockProgress01 : 0f;
            bool show = progress > 0f;
            if (sightLockPercentText != null
                && sightLockPercentText.gameObject.activeSelf != show)
            {
                sightLockPercentText.gameObject.SetActive(show);
            }
            for (int i = 0; i < sightLockBrackets.Length; i++)
            {
                if (sightLockBrackets[i] != null
                    && sightLockBrackets[i].gameObject.activeSelf != show)
                {
                    sightLockBrackets[i].gameObject.SetActive(show);
                }
            }
            if (!show)
            {
                sightLockShownProgress = -1f;
                return;
            }
            if (Mathf.Abs(progress - sightLockShownProgress) < 0.005f
                && sightLockPercentText != null)
            {
                return;
            }
            sightLockShownProgress = progress;
            Vector2 centre = crosshairRect != null
                ? crosshairRect.anchoredPosition : Vector2.zero;
            float gap = Mathf.Lerp(92f, 40f, progress);
            string[] glyphs = { "[", "]", "[", "]" };
            Vector2[] offsets =
            {
                new Vector2(-gap, gap), new Vector2(gap, gap),
                new Vector2(-gap, -gap), new Vector2(gap, -gap)
            };
            for (int i = 0; i < sightLockBrackets.Length; i++)
            {
                Text bracket = sightLockBrackets[i];
                if (bracket == null)
                {
                    continue;
                }
                bracket.text = glyphs[i];
                bracket.rectTransform.anchoredPosition = centre + offsets[i];
            }
            if (sightLockPercentText != null)
            {
                sightLockPercentText.text = "LOCKING "
                    + Mathf.RoundToInt(progress * 100f) + "%";
                sightLockPercentText.rectTransform.anchoredPosition =
                    centre + new Vector2(0f, -72f);
            }
        }

        /// <summary>
        /// 2026-11-30 (Jesse): GoF2-style station markers. Every
        /// station from the live autopilot list gets a coloured
        /// name label: while it is on screen the label floats
        /// just above the station's projected position; when it
        /// goes out of view the label clamps to the screen edge
        /// in the station's direction, with a direction arrow, so
        /// the player can always find every station. Same
        /// visibility rules as the crosshair — the markers are
        /// children of the HUD canvas, so garage / main menu /
        /// photo mode hide them with the rest of the HUD, and
        /// they are hidden explicitly while paused or with no
        /// live player vehicle. Zone gating (2026-12-01, Jesse):
        /// in space only the space stations and the jump gate
        /// show; anywhere else the space stations stay hidden
        /// and everything else shows, and the jump gate has no
        /// marker at all (not visible from land or ocean).
        /// Underwater and the mine are not-space, so they follow
        /// the land rule. The zone test is
        /// JumpGateSystem.IsInSpace — the same flag the jump, the
        /// autopilot and the moon drive use — never a second
        /// position test. The moon counts as space (the
        /// flag is only cleared by jumping home or by the
        /// grounded-in-the-ground-world safety net, which the
        /// moon at x 8750 never trips), so the Moon Station
        /// marker stays visible while standing on the moon.
        /// Positions update every frame (no allocation — only
        /// anchoredPosition writes); the name/distance text
        /// refreshes at 4 Hz and is only written when it changes.
        /// Markers closer than StationMarkerHideDistance are
        /// hidden — at that range the station itself (and the
        /// garage prompt) is what the player looks at.
        /// </summary>
        private void UpdateStationMarkers()
        {
            bool show = true;
            if (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
            {
                show = false;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                show = false;
            }
            if (markerCamera == null)
            {
                markerCamera = Camera.main;
            }
            if (markerCamera == null)
            {
                show = false;
            }
            if (!show)
            {
                HideAllStationMarkers();
                return;
            }

            // Zone flip: rebuild the marker list immediately
            // instead of waiting for the 1 s refresh, so a jump
            // never shows the other zone's stations for a frame.
            // State-based (not event-based), so a flip that
            // happened while the HUD was hidden is still caught
            // on the next visible frame.
            if (JumpGateSystem.IsInSpace != markerInSpace)
            {
                markerInSpace = JumpGateSystem.IsInSpace;
                markerStations = null;
            }
            markerRefreshTimer += Time.unscaledDeltaTime;
            if (markerRefreshTimer >= StationMarkerRefreshInterval
                || markerStations == null)
            {
                markerRefreshTimer = 0f;
                RefreshStationMarkerList();
            }
            if (markerStations == null || markerStations.Count == 0)
            {
                HideAllStationMarkers();
                return;
            }

            markerTextTimer += Time.unscaledDeltaTime;
            bool refreshText = false;
            if (markerTextTimer >= StationMarkerTextInterval)
            {
                markerTextTimer = 0f;
                refreshText = true;
            }

            Vector3 playerPos = gameManager.PlayerVehicle.transform.position;
            float scale = hudCanvas != null ? hudCanvas.scaleFactor : 1f;
            if (scale <= 0f)
            {
                scale = 1f;
            }
            float halfW = Screen.width * 0.5f;
            float halfH = Screen.height * 0.5f;
            float margin = StationMarkerEdgeMargin;
            float minX = -halfW + margin;
            float maxX = halfW - margin;
            float minY = -halfH + 140f * scale;
            float maxY = halfH - margin;

            int count = Mathf.Min(markerStations.Count, MaxStationMarkers);
            // Build #406: choose which labels draw before drawing
            // any — nearest first, on-screen ahead of edge arrows
            // at similar range, capped (see constants above).
            for (int i = 0; i < count; i++)
            {
                Vector3 p = markerStations[i].Position;
                markerDist[i] = Vector3.Distance(playerPos, p);
                Vector3 s = markerCamera.WorldToScreenPoint(p);
                markerOnScreen[i] = s.z >= 0f
                    && s.x >= margin && s.x <= Screen.width - margin
                    && s.y >= margin && s.y <= Screen.height - margin;
                markerShow[i] = false;
            }
            int shown = 0;
            int edgeShown = 0;
            for (int pick = 0; pick < count
                    && shown < MaxVisibleStationMarkers; pick++)
            {
                int best = -1;
                float bestScore = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    if (markerShow[i]
                        || markerDist[i] < StationMarkerHideDistance
                        || markerDist[i] > StationMarkerMaxDistance)
                    {
                        continue;
                    }
                    if (!markerOnScreen[i]
                        && edgeShown >= MaxEdgeStationMarkers)
                    {
                        continue;
                    }
                    float score = markerDist[i]
                        + (markerOnScreen[i] ? 0f : 4000f);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = i;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                markerShow[best] = true;
                shown++;
                if (!markerOnScreen[best])
                {
                    edgeShown++;
                }
            }
            for (int i = 0; i < count; i++)
            {
                TargetLockSystem.AutopilotDestination dest = markerStations[i];
                float dist = markerDist[i];
                if (!markerShow[i])
                {
                    markerObjs[i].SetActive(false);
                    markerVisible[i] = false;
                    continue;
                }
                if (dist < StationMarkerHideDistance)
                {
                    markerObjs[i].SetActive(false);
                    markerVisible[i] = false;
                    continue;
                }
                Vector3 sp = markerCamera.WorldToScreenPoint(dest.Position);
                bool behind = sp.z < 0f;
                if (behind)
                {
                    // Behind the camera: WorldToScreenPoint mirrors
                    // the point, so flip it to the true direction.
                    sp.x = Screen.width - sp.x;
                    sp.y = Screen.height - sp.y;
                }
                float dx = sp.x - halfW;
                float dy = sp.y - halfH;
                bool onScreen = !behind
                    && sp.x >= margin && sp.x <= Screen.width - margin
                    && sp.y >= margin && sp.y <= Screen.height - margin;
                string glyph;
                if (onScreen)
                {
                    glyph = "◆";
                }
                else if (Mathf.Abs(dx) > Mathf.Abs(dy))
                {
                    glyph = dx > 0f ? "▶" : "◀";
                }
                else
                {
                    glyph = dy > 0f ? "▲" : "▼";
                }
                bool firstShow = !markerObjs[i].activeSelf;
                string slotKey = StationMarkerKey(dest);
                bool identityChanged = markerSlotKey[i] != slotKey;
                if (identityChanged)
                {
                    markerSlotKey[i] = slotKey;
                    markerLastText[i] = null;
                }
                // Set the text BEFORE clamping: the clamp below
                // needs the label's real width (see halfLabelW).
                if (refreshText || firstShow || identityChanged)
                {
                    // 2026-12-02 (Jesse): HIDE LABELS — words
                    // hidden means the glyph alone: the diamond /
                    // arrow still marks the destination, the name
                    // and distance are gone. The clamp below reads
                    // the label's real width, so a glyph-only
                    // label centres on a much narrower rect.
                    string text = MobileControls.DestinationLabelsHidden
                        ? glyph
                        : glyph + " " + ShortMarkerName(dest.Name) + "\n"
                            + Mathf.RoundToInt(dist).ToString("N0") + " m";
                    if (text != markerLastText[i])
                    {
                        markerLastText[i] = text;
                        markerTexts[i].text = text;
                    }
                    // Colour follows the station kind (fixed per
                    // station, so it only needs setting with the
                    // text, not every frame).
                    Color markerColor =
                        StationMarkerColor(dest.Name, dest.Position);
                    // Build #406: fade far labels so the nearest
                    // destinations read first.
                    markerColor.a = Mathf.Lerp(1f, 0.35f,
                        Mathf.InverseLerp(2500f,
                            StationMarkerMaxDistance, dist));
                    markerTexts[i].color = markerColor;
                }
                // 2026-12-01 (Jesse): edge-clamped markers clipped
                // ("Moon Sta" — screenshot 212): the label is
                // centred on the clamped point, so a long name ran
                // past the screen edge. Clamp the CENTRE by the
                // label's own half-width (from the runtime font,
                // capped at the 150 px rect half-width), so the
                // whole label stays on screen.
                float halfLabelW = Mathf.Min(
                    markerTexts[i].preferredWidth * 0.5f + 4f, 150f) * scale;
                float cx = Mathf.Clamp(dx, minX + halfLabelW, maxX - halfLabelW);
                // Build #406: keep markers below the top HUD
                // lines (objective / TARGET) they overlapped.
                float cy = Mathf.Clamp(dy, minY, maxY - 110f * scale);
                if (onScreen)
                {
                    // Float the label just above the station point
                    // so it never covers the station itself; the
                    // raise honours the top-HUD clamp above (it
                    // used maxY, putting labels over the buttons).
                    cy = Mathf.Min(cy + 36f, maxY - 110f * scale);
                }
                markerObjs[i].SetActive(true);
                RectTransform rect = markerTexts[i].rectTransform;
                rect.anchoredPosition = new Vector2(cx / scale, cy / scale);
                markerPosX[i] = cx;
                markerPosY[i] = cy;
                markerVisible[i] = true;
            }
            // 2026-11-30: spread markers that clamped onto the
            // same screen-edge point before the frame is drawn.
            SeparateStationMarkers(count, minY, maxY - 110f * scale, scale);
            for (int i = count; i < MaxStationMarkers; i++)
            {
                markerObjs[i].SetActive(false);
            }
        }

        /// <summary>
        /// 2026-11-30: stations in the same direction clamp to
        /// the same screen-edge point and pile onto one another
        /// (the water stations south of Canopy). Markers sharing
        /// an x-band get a minimum 46 px vertical gap, so each
        /// label stays readable. Positions are the screen-px
        /// values the main loop stored; only markers this pass
        /// moved get their rect re-set.
        /// </summary>
        private void SeparateStationMarkers(int count, float minY, float maxY, float scale)
        {
            const float minGap = 46f;
            const float xBand = 140f;
            int[] order = new int[count];
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                if (markerVisible[i])
                {
                    order[n++] = i;
                }
            }
            // Build #394: second pass — labels on-screen in a
            // giant hull's high view pile in 2D, not just in an
            // x-band. Nudge apart until no pair overlaps.
            for (int pass = 0; pass < 4; pass++)
            {
                bool moved = false;
                for (int a = 0; a < n; a++)
                {
                    for (int b = a + 1; b < n; b++)
                    {
                        float dx = markerPosX[order[b]] - markerPosX[order[a]];
                        float dy = markerPosY[order[b]] - markerPosY[order[a]];
                        if (Mathf.Abs(dx) < 150f && Mathf.Abs(dy) < minGap)
                        {
                            markerPosY[order[b]] = Mathf.Clamp(
                                markerPosY[order[a]] + minGap, minY, maxY);
                            moved = true;
                        }
                    }
                }
                if (!moved) break;
            }
            for (int a = 0; a < n; a++)
            {
                markerTexts[order[a]].rectTransform.anchoredPosition =
                    new Vector2(markerPosX[order[a]] / scale,
                        markerPosY[order[a]] / scale);
            }
            for (int a = 1; a < n; a++)
            {
                int key = order[a];
                int b = a - 1;
                while (b >= 0 && (markerPosY[order[b]] > markerPosY[key]
                    || (markerPosY[order[b]] == markerPosY[key] && order[b] > key)))
                {
                    order[b + 1] = order[b];
                    b--;
                }
                order[b + 1] = key;
            }
            for (int a = 0; a < n; a++)
            {
                int i = order[a];
                float y = markerPosY[i];
                for (int b = 0; b < a; b++)
                {
                    int j = order[b];
                    if (Mathf.Abs(markerPosX[i] - markerPosX[j]) > xBand)
                    {
                        continue;
                    }
                    if (Mathf.Abs(y - markerPosY[j]) < minGap)
                    {
                        y = markerPosY[j] + minGap;
                    }
                }
                if (y > maxY)
                {
                    y = maxY;
                }
                if (y < minY)
                {
                    y = minY;
                }
                if (y != markerPosY[i])
                {
                    markerPosY[i] = y;
                    markerTexts[i].rectTransform.anchoredPosition =
                        new Vector2(markerPosX[i] / scale, y / scale);
                }
                else
                {
                    markerPosY[i] = y;
                }
            }
        }

        /// <summary>
        /// 2026-12-02 (build 32, Jesse — "Where is the old
        /// relay?"): one edge-clamped label per ACTIVE mission —
        /// the station-marker pattern (UpdateStationMarkers),
        /// fed from MissionManager.ActiveMissions instead of the
        /// autopilot list. Every mission with a location gets
        /// one: Scan targetPos, Bounty hunt area, Delivery
        /// destination town, story second-phase position (all
        /// through MissionInstance.TargetPosition()). The tracked
        /// mission reads gold "★", the others pale gold "◆";
        /// the world-space diamond stays tracked-only.
        /// Same hide rules as the station markers (pause, no
        /// live vehicle, no camera); the garage / dialogue /
        /// main menu hide the whole canvas, so Update() never
        /// runs there at all. Labels hide within 100 m like the
        /// stations — up close the diamond + objective line are
        /// the pointer. HIDE LABELS (MobileControls) shows the
        /// glyph alone, like the station markers.
        /// </summary>
        private void UpdateMissionMarkers()
        {
            bool show = true;
            if (PauseMenu.IsCreated && PauseMenu.Instance.IsOpen)
            {
                show = false;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                show = false;
            }
            if (markerCamera == null)
            {
                markerCamera = Camera.main;
            }
            if (markerCamera == null)
            {
                show = false;
            }
            if (!show)
            {
                HideAllMissionMarkers();
                return;
            }
            missionMarkerRefreshTimer += Time.unscaledDeltaTime;
            if (missionMarkerRefreshTimer >= StationMarkerRefreshInterval
                || missionMarkerMissions == null)
            {
                missionMarkerRefreshTimer = 0f;
                RefreshMissionMarkerList();
            }
            if (missionMarkerMissions == null || missionMarkerMissions.Count == 0)
            {
                HideAllMissionMarkers();
                return;
            }

            missionMarkerTextTimer += Time.unscaledDeltaTime;
            bool refreshText = false;
            if (missionMarkerTextTimer >= StationMarkerTextInterval)
            {
                missionMarkerTextTimer = 0f;
                refreshText = true;
            }

            Vector3 playerPos = gameManager.PlayerVehicle.transform.position;
            float scale = hudCanvas != null ? hudCanvas.scaleFactor : 1f;
            if (scale <= 0f)
            {
                scale = 1f;
            }
            float halfW = Screen.width * 0.5f;
            float halfH = Screen.height * 0.5f;
            float margin = StationMarkerEdgeMargin;
            float minX = -halfW + margin;
            float maxX = halfW - margin;
            float minY = -halfH + 140f * scale;
            float maxY = halfH - margin;

            MissionInstance tracked = MissionManager.Instance != null
                ? MissionManager.Instance.TrackedMission : null;
            int count = Mathf.Min(missionMarkerMissions.Count, MaxMissionMarkers);
            for (int i = 0; i < count; i++)
            {
                MissionInstance mission = missionMarkerMissions[i];
                if (mission == null)
                {
                    missionMarkerObjs[i].SetActive(false);
                    missionMarkerVisible[i] = false;
                    continue;
                }
                Vector3 target = mission.TargetPosition();
                // Build #527 (v519, Jesse): Vex mission target
                // icon — the step-7 marker follows live Vex
                // himself (not the static spawn point), reads
                // VEX in purple, and never hides up close, so
                // his fly-by passes always carry the icon.
                bool isVexMission = mission.isStory
                    && mission.storyStep == 7;
                if (isVexMission)
                {
                    System.Collections.Generic.List<NpcAI> live =
                        NpcSpawner.GetAllLiveNpcs();
                    for (int n = 0; n < live.Count; n++)
                    {
                        if (live[n] != null && live[n].IsVex)
                        {
                            target = live[n].transform.position;
                            break;
                        }
                    }
                }
                float dist = Vector3.Distance(playerPos, target);
                if (!isVexMission && dist < StationMarkerHideDistance)
                {
                    missionMarkerObjs[i].SetActive(false);
                    missionMarkerVisible[i] = false;
                    continue;
                }
                Vector3 sp = markerCamera.WorldToScreenPoint(target);
                bool behind = sp.z < 0f;
                if (behind)
                {
                    sp.x = Screen.width - sp.x;
                    sp.y = Screen.height - sp.y;
                }
                float dx = sp.x - halfW;
                float dy = sp.y - halfH;
                bool onScreen = !behind
                    && sp.x >= margin && sp.x <= Screen.width - margin
                    && sp.y >= margin && sp.y <= Screen.height - margin;
                bool isTracked = tracked != null && tracked.id == mission.id;
                string glyph = isTracked ? "★" : "◆";
                if (!onScreen)
                {
                    // Off screen the glyph becomes the direction
                    // arrow (the colour still says tracked gold
                    // vs untracked pale gold).
                    if (Mathf.Abs(dx) > Mathf.Abs(dy))
                    {
                        glyph = dx > 0f ? "▶" : "◀";
                    }
                    else
                    {
                        glyph = dy > 0f ? "▲" : "▼";
                    }
                }
                bool firstShow = !missionMarkerObjs[i].activeSelf;
                if (refreshText || firstShow)
                {
                    // Build #406: cross-world objectives say so
                    // (same rule as the objective line) instead
                    // of a raw offset distance like 59,454 m
                    // that disagreed with "other world" above.
                    string distText = Mathf.Abs(target.x - playerPos.x)
                            > 10000f
                        ? "other world"
                        : Mathf.RoundToInt(dist).ToString("N0") + " m";
                    string text = MobileControls.DestinationLabelsHidden
                        ? glyph
                        : glyph + " " + (isVexMission ? "VEX" : mission.title)
                            + "\n" + distText;
                    if (text != missionMarkerLastText[i])
                    {
                        missionMarkerLastText[i] = text;
                        missionMarkerTexts[i].text = text;
                    }
                    missionMarkerTexts[i].color = isVexMission
                        ? new Color(0.85f, 0.40f, 1f, 1f)
                        : isTracked
                        ? AccentColor
                        : new Color(1f, 0.85f, 0.35f, 1f);
                }
                float halfLabelW = Mathf.Min(
                    missionMarkerTexts[i].preferredWidth * 0.5f + 4f, 150f) * scale;
                float cx = Mathf.Clamp(dx, minX + halfLabelW, maxX - halfLabelW);
                // Build #406: keep markers below the top HUD
                // lines (objective / TARGET) they overlapped.
                float cy = Mathf.Clamp(dy, minY, maxY - 110f * scale);
                if (onScreen)
                {
                    cy = Mathf.Min(cy + 36f, maxY - 110f * scale);
                }
                missionMarkerObjs[i].SetActive(true);
                RectTransform rect = missionMarkerTexts[i].rectTransform;
                rect.anchoredPosition = new Vector2(cx / scale, cy / scale);
                missionMarkerPosX[i] = cx;
                missionMarkerPosY[i] = cy;
                missionMarkerVisible[i] = true;
            }
            SeparateMissionMarkers(count, minY, maxY - 110f * scale, scale);
            for (int i = count; i < MaxMissionMarkers; i++)
            {
                missionMarkerObjs[i].SetActive(false);
            }
        }

        // 2026-12-05 (build #129 — Jesse: sonar while diving).
        // A dive-only scope on the HUD: player at the centre,
        // live blips at true relative bearing + horizontal
        // distance, each labelled with what it is. Heading-up
        // (bow = up). Range 1000 m, rings at 250 / 500 / 750 /
        // 1000 m. The panel is a plain HUD panel, not a
        // full-screen takeover — the player still sees and drives.
        private void BuildSonar()
        {
            sonarPanel = CreatePanel(canvasObj.transform, "SonarPanel", PanelColor);
            RectTransform panelRect = sonarPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(0f, 0f);
            panelRect.pivot = new Vector2(0f, 0f);
            panelRect.anchoredPosition = new Vector2(256f, 210f);
            panelRect.sizeDelta = new Vector2(SonarPanelWidth, SonarPanelHeight);

            Text sonarHeaderText = CreateText(sonarPanel.transform, "SonarHeader",
                "SONAR - 1 km", 16, TextColor, TextAnchor.MiddleCenter);
            RectTransform headerRect = sonarHeaderText.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.offsetMin = new Vector2(0f, -22f);
            headerRect.offsetMax = new Vector2(0f, -2f);

            GameObject scopeObj = new GameObject("SonarScope");
            scopeObj.transform.SetParent(sonarPanel.transform, false);
            RawImage sonarScopeImage = scopeObj.AddComponent<RawImage>();
            sonarScopeImage.texture = SonarScopeTexture();
            sonarScopeImage.raycastTarget = false;
            RectTransform scopeRect = scopeObj.GetComponent<RectTransform>();
            scopeRect.anchorMin = new Vector2(0f, 0f);
            scopeRect.anchorMax = new Vector2(0f, 0f);
            scopeRect.pivot = new Vector2(0f, 0f);
            scopeRect.anchoredPosition = sonarScopeCentre - new Vector2(SonarScopeRadius, SonarScopeRadius);
            scopeRect.sizeDelta = new Vector2(SonarScopeRadius * 2f, SonarScopeRadius * 2f);

            GameObject sweepObj = new GameObject("SonarSweep");
            sweepObj.transform.SetParent(sonarPanel.transform, false);
            Image sweepImage = sweepObj.AddComponent<Image>();
            sweepImage.color = sonarSweepColor;
            sweepImage.raycastTarget = false;
            sonarSweepRect = sweepObj.GetComponent<RectTransform>();
            sonarSweepRect.anchorMin = new Vector2(0f, 0f);
            sonarSweepRect.anchorMax = new Vector2(0f, 0f);
            sonarSweepRect.pivot = new Vector2(0.5f, 0f);
            sonarSweepRect.anchoredPosition = sonarScopeCentre;
            sonarSweepRect.sizeDelta = new Vector2(2f, SonarScopeRadius);

            Text sonarPlayerText = CreateText(sonarPanel.transform, "SonarPlayer",
                "▲", 16, TextColor, TextAnchor.MiddleCenter);
            sonarPlayerText.rectTransform.anchoredPosition = sonarScopeCentre;
            sonarPlayerText.rectTransform.sizeDelta = new Vector2(20f, 20f);

            for (int i = 0; i < MaxSonarContacts; i++)
            {
                Text blip = CreateText(sonarPanel.transform, "SonarBlip" + i,
                    "●", 16, sonarAnimalColor, TextAnchor.MiddleCenter);
                Outline blipOutline = blip.gameObject.AddComponent<Outline>();
                blipOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
                blipOutline.effectDistance = new Vector2(1f, -1f);
                blip.rectTransform.sizeDelta = new Vector2(20f, 20f);
                blip.gameObject.SetActive(false);
                sonarBlipObjs[i] = blip.gameObject;
                sonarBlipTexts[i] = blip;

                Text label = CreateText(sonarPanel.transform, "SonarLabel" + i,
                    string.Empty, 13, sonarAnimalColor, TextAnchor.MiddleCenter);
                Outline labelOutline = label.gameObject.AddComponent<Outline>();
                labelOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
                labelOutline.effectDistance = new Vector2(1f, -1f);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.rectTransform.sizeDelta = new Vector2(100f, 18f);
                label.gameObject.SetActive(false);
                sonarLabelObjs[i] = label.gameObject;
                sonarLabelTexts[i] = label;
                sonarLabelLastText[i] = null;
            }

            sonarPanel.SetActive(false);
        }

        private static Texture2D SonarScopeTexture()
        {
            if (sonarScopeTexture != null)
            {
                return sonarScopeTexture;
            }
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color ring = new Color(0.15f, 0.9f, 0.35f, 0.85f);
            Color faint = new Color(0.15f, 0.9f, 0.35f, 0.35f);
            int half = size / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = clear;
                    // Range rings at 250 / 500 / 750 / 1000 m.
                    if (Mathf.Abs(r - 126f) < 1.5f)
                    {
                        c = ring;
                    }
                    else if (Mathf.Abs(r - 94.5f) < 1.2f
                        || Mathf.Abs(r - 63f) < 1.2f
                        || Mathf.Abs(r - 31.5f) < 1.2f)
                    {
                        c = faint;
                    }
                    else if ((Mathf.Abs(dx) < 1f || Mathf.Abs(dy) < 1f) && r <= 126f)
                    {
                        c = faint;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            sonarScopeTexture = tex;
            return tex;
        }

        private void UpdateSonar()
        {
            GameManager gameManager = GameManager.Instance;
            VehicleController vehicle = gameManager != null ? gameManager.PlayerVehicle : null;
            // 2026-12-05 (build #163, Jesse): SONAR toggle — the
            // sonar box hides while MobileControls.SonarHidden is
            // set, even while diving. The contacts are
            // re-collected live on the next refresh, so the scope
            // is current the moment it is shown again. Gated here
            // (every frame), so the restored state lands on the
            // first Update after the HUD is created.
            bool diving = IsSonarVisible(vehicle) && !MobileControls.SonarHidden;
            if (!diving)
            {
                if (sonarVisible)
                {
                    sonarVisible = false;
                    if (sonarPanel != null)
                    {
                        sonarPanel.SetActive(false);
                    }
                }
                return;
            }
            if (sonarPanel == null)
            {
                return;
            }
            if (!sonarVisible)
            {
                sonarVisible = true;
                sonarPanel.SetActive(true);
                sonarRefreshTimer = 0f;
                sonarStationTimer = 0f;
            }
            // Sweep rotates every frame (cosmetic only — the
            // blips are live positions, never sweep-gated, so a
            // contact shows the moment it is in range).
            sonarSweepAngle += SonarSweepDegreesPerSecond * Time.deltaTime;
            if (sonarSweepAngle >= 360f)
            {
                sonarSweepAngle -= 360f;
            }
            if (sonarSweepRect != null)
            {
                sonarSweepRect.localEulerAngles = new Vector3(0f, 0f, -sonarSweepAngle);
            }
            sonarRefreshTimer += Time.unscaledDeltaTime;
            if (sonarRefreshTimer >= SonarRefreshInterval)
            {
                sonarRefreshTimer = 0f;
                RefreshSonar(vehicle);
            }
        }

        private void RefreshSonar(VehicleController vehicle)
        {
            Vector3 playerPos = vehicle.transform.position;
            Vector3 fwd = vehicle.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f)
            {
                fwd = Vector3.forward;
            }
            fwd.Normalize();
            // Stations refresh at 1 Hz (same cadence as the
            // station markers — the list holds static positions,
            // so a slow refresh is exact, not stale).
            sonarStationTimer += SonarRefreshInterval;
            if (sonarStationTimer >= 1f || sonarStations.Count == 0)
            {
                sonarStationTimer = 0f;
                sonarStations.Clear();
                sonarStations.AddRange(TargetLockSystem.GetAutopilotDestinations());
            }
            sonarContacts.Clear();
            // Stations: the underwater ones in range (ocean +
            // mine + south water station — all below WaterY;
            // towns, the sky station and the space station sit
            // above it). The far world's stations are 20,000 m
            // away, so the range test keeps them out without a
            // world test.
            for (int i = 0; i < sonarStations.Count; i++)
            {
                TargetLockSystem.AutopilotDestination dest = sonarStations[i];
                if (dest.Position.y >= OceanBuilder.WaterY)
                {
                    continue;
                }
                AddSonarContact(0, dest.Name, dest.Position, playerPos, sonarStationColor);
            }
            // NPCs: live ones currently under the water. Water
            // NPCs swim at y -5..-250 m (NpcAI.WaterDiveTopY /
            // WaterDiveBottomY), so the depth test catches them;
            // a flyer or driver that happens to dip under the
            // surface plots too, which is the correct reading.
            List<NpcAI> npcs = NpcSpawner.GetAllLiveNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcAI npc = npcs[i];
                if (npc == null || npc.transform == null)
                {
                    continue;
                }
                Vector3 pos = npc.transform.position;
                if (pos.y >= OceanBuilder.WaterY)
                {
                    continue;
                }
                string label = VehicleData.Get(npc.Vehicle).DisplayName;
                if (npc.IsRaider)
                {
                    label = "Raider " + label;
                }
                AddSonarContact(1, label, pos, playerPos, sonarNpcColor);
            }
            // Animals: the water population (fish / shark / whale
            // / submersible) — all underwater by construction.
            CreatureSpawner.CollectWaterContacts(GameManager.CurrentWorld, sonarCreatures);
            for (int i = 0; i < sonarCreatures.Count; i++)
            {
                CreatureSpawner.WaterCreatureContact c = sonarCreatures[i];
                if (c.Transform == null)
                {
                    continue;
                }
                AddSonarContact(2, c.Label, c.Transform.position, playerPos, sonarAnimalColor);
            }
            // Stations first, then NPCs, then animals; nearest
            // first inside each rank — so a station 900 m out is
            // never crowded off the scope by a fish school.
            sonarContacts.Sort(delegate (SonarContact a, SonarContact b)
            {
                int r = a.Rank.CompareTo(b.Rank);
                return r != 0 ? r : a.Distance.CompareTo(b.Distance);
            });
            sonarPlotted.Clear();
            int plotCount = Mathf.Min(sonarContacts.Count, MaxSonarContacts);
            for (int i = 0; i < plotCount; i++)
            {
                sonarPlotted.Add(sonarContacts[i]);
            }
            // Plot: heading-up, player at the scope centre.
            int labelsShown = 0;
            bool labelsHidden = MobileControls.DestinationLabelsHidden;
            for (int i = 0; i < MaxSonarContacts; i++)
            {
                bool show = i < plotCount;
                sonarBlipObjs[i].SetActive(show);
                sonarLabelObjs[i].SetActive(false);
                if (!show)
                {
                    continue;
                }
                SonarContact contact = sonarPlotted[i];
                Vector3 toTarget = contact.Position - playerPos;
                toTarget.y = 0f;
                float angle = Vector3.SignedAngle(fwd, toTarget.normalized, Vector3.up);
                float r = contact.Distance / SonarRange * SonarPlotRadius;
                float bx = Mathf.Sin(angle * Mathf.Deg2Rad) * r;
                float by = Mathf.Cos(angle * Mathf.Deg2Rad) * r;
                sonarBlipTexts[i].color = contact.Color;
                sonarBlipTexts[i].rectTransform.anchoredPosition =
                    sonarScopeCentre + new Vector2(bx, by);
                // Labels: in plot order (stations / NPCs first,
                // nearest first), skip any label that would land
                // on top of one already placed — the blip still
                // shows, so a fish school reads as a cluster of
                // dots under one "Fish" label. HIDE LABELS hides
                // the scope labels too (blips stay).
                bool showLabel = !labelsHidden && labelsShown < MaxSonarLabels;
                if (showLabel)
                {
                    float lx = sonarScopeCentre.x + bx;
                    float ly = sonarScopeCentre.y + by + 11f;
                    for (int j = 0; j < labelsShown; j++)
                    {
                        if (Mathf.Abs(lx - sonarLabelX[j]) < SonarLabelMinGap
                            && Mathf.Abs(ly - sonarLabelY[j]) < SonarLabelMinGap)
                        {
                            showLabel = false;
                            break;
                        }
                    }
                    if (showLabel)
                    {
                        if (sonarLabelLastText[i] != contact.Label)
                        {
                            sonarLabelLastText[i] = contact.Label;
                            sonarLabelTexts[i].text = contact.Label;
                        }
                        float halfW = Mathf.Min(
                            sonarLabelTexts[i].preferredWidth * 0.5f + 2f, 50f);
                        lx = Mathf.Clamp(lx, halfW, SonarPanelWidth - halfW);
                        ly = Mathf.Clamp(ly, 10f, SonarPanelHeight - 10f);
                        sonarLabelTexts[i].color = contact.Color;
                        sonarLabelTexts[i].rectTransform.anchoredPosition =
                            new Vector2(lx, ly);
                        sonarLabelObjs[i].SetActive(true);
                        sonarLabelX[labelsShown] = lx;
                        sonarLabelY[labelsShown] = ly;
                        labelsShown++;
                    }
                }
            }
        }

        private void AddSonarContact(int rank, string label, Vector3 pos, Vector3 playerPos, Color color)
        {
            Vector3 flat = pos - playerPos;
            flat.y = 0f;
            float dist = flat.magnitude;
            if (dist > SonarRange)
            {
                return;
            }
            SonarContact contact = new SonarContact();
            contact.Rank = rank;
            contact.Label = label;
            contact.Position = pos;
            contact.Distance = dist;
            contact.Color = color;
            sonarContacts.Add(contact);
        }

        /// <summary>
        /// 2026-12-02 (build 32): the mission-marker de-overlap
        /// pass — same 46 px / 140 px rule as
        /// SeparateStationMarkers, then one cross-set pass: a
        /// mission label that clamped onto a visible station
        /// label (a delivery to a town that already has a station
        /// marker, the usual case) is pushed 46 px above it, so
        /// the two never pile onto one point.
        /// </summary>
        private void SeparateMissionMarkers(int count, float minY, float maxY, float scale)
        {
            const float minGap = 46f;
            const float xBand = 140f;
            int[] order = new int[count];
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                if (missionMarkerVisible[i])
                {
                    order[n++] = i;
                }
            }
            for (int a = 1; a < n; a++)
            {
                int key = order[a];
                int b = a - 1;
                while (b >= 0 && (missionMarkerPosY[order[b]] > missionMarkerPosY[key]
                    || (missionMarkerPosY[order[b]] == missionMarkerPosY[key] && order[b] > key)))
                {
                    order[b + 1] = order[b];
                    b--;
                }
                order[b + 1] = key;
            }
            for (int a = 0; a < n; a++)
            {
                int i = order[a];
                float y = missionMarkerPosY[i];
                for (int b = 0; b < a; b++)
                {
                    int j = order[b];
                    if (Mathf.Abs(missionMarkerPosX[i] - missionMarkerPosX[j]) > xBand)
                    {
                        continue;
                    }
                    if (Mathf.Abs(y - missionMarkerPosY[j]) < minGap)
                    {
                        y = missionMarkerPosY[j] + minGap;
                    }
                }
                if (y > maxY)
                {
                    y = maxY;
                }
                if (y < minY)
                {
                    y = minY;
                }
                if (y != missionMarkerPosY[i])
                {
                    missionMarkerPosY[i] = y;
                    missionMarkerTexts[i].rectTransform.anchoredPosition =
                        new Vector2(missionMarkerPosX[i] / scale, y / scale);
                }
                else
                {
                    missionMarkerPosY[i] = y;
                }
            }
            // Cross-set: mission labels vs the station labels
            // placed this frame (UpdateStationMarkers runs
            // first). A mission label sharing an x-band with a
            // station label is pushed above it.
            for (int i = 0; i < count; i++)
            {
                if (!missionMarkerVisible[i])
                {
                    continue;
                }
                float y = missionMarkerPosY[i];
                for (int j = 0; j < MaxStationMarkers; j++)
                {
                    if (!markerVisible[j])
                    {
                        continue;
                    }
                    if (Mathf.Abs(missionMarkerPosX[i] - markerPosX[j]) > xBand)
                    {
                        continue;
                    }
                    if (Mathf.Abs(y - markerPosY[j]) < minGap)
                    {
                        y = markerPosY[j] + minGap;
                    }
                }
                if (y > maxY)
                {
                    y = maxY;
                }
                if (y < minY)
                {
                    y = minY;
                }
                if (y != missionMarkerPosY[i])
                {
                    missionMarkerPosY[i] = y;
                    missionMarkerTexts[i].rectTransform.anchoredPosition =
                        new Vector2(missionMarkerPosX[i] / scale, y / scale);
                }
            }
        }

        private void RefreshMissionMarkerList()
        {
            if (missionMarkerMissions == null)
            {
                missionMarkerMissions =
                    new System.Collections.Generic.List<MissionInstance>();
            }
            missionMarkerMissions.Clear();
            MissionManager manager = MissionManager.Instance;
            if (manager == null)
            {
                return;
            }
            for (int i = 0; i < manager.ActiveMissions.Count; i++)
            {
                // Every active mission has a location by
                // construction (MissionInstance.TargetPosition);
                // a null entry is skipped, never drawn at the
                // origin.
                if (manager.ActiveMissions[i] != null)
                {
                    missionMarkerMissions.Add(manager.ActiveMissions[i]);
                }
            }
        }

        private void HideAllMissionMarkers()
        {
            for (int i = 0; i < MaxMissionMarkers; i++)
            {
                if (missionMarkerObjs[i] != null)
                {
                    missionMarkerObjs[i].SetActive(false);
                }
            }
        }

        /// <summary>
        /// Rebuilds the cached marker list from the live autopilot
        /// list (same source as the DEST picker). The jump gate is
        /// not a station and is skipped; everything else — towns,
        /// rig, sky station, water stations, deep stations, space
        /// dock, moon station, mine stations, and any garage a later
        /// change adds — shows up with no code change.
        ///
        /// 2026-11-30 mine: a marker must never point down through
        /// 500 m of rock with no explanation. While the player is
        /// underground the mine stations mark their real pads; on
        /// the surface the marker for a mine station points at the
        /// mine mouth instead (same name, distance to the mouth) —
        /// the way in is what the player needs to find. Identified
        /// by position (y = -500 m inside the underground area),
        /// not by name, so it survives a rename.
        /// </summary>
        private void RefreshStationMarkerList()
        {
            System.Collections.Generic.List<TargetLockSystem.AutopilotDestination> all =
                TargetLockSystem.GetAutopilotDestinations();
            if (markerStations == null)
            {
                markerStations = new System.Collections.Generic.List<TargetLockSystem.AutopilotDestination>();
            }
            // Build #383 (flicker round 4 — Jesse v374 Kaamo:
            // destination labels flicker/teleport in flight).
            // GetAutopilotDestinations is nearest-first, so the
            // 1 s refresh reordered this list whenever two
            // stations' distances crossed, and the pooled labels
            // are addressed by INDEX: slot i silently became a
            // different station, jumping to its projection while
            // still wearing the old name/distance for up to
            // 0.25 s. Keep the previous order for destinations
            // that are still present (new ones append in
            // nearest-first order), so a slot keeps its station
            // across refreshes; the identity check in
            // UpdateStationMarkers covers the remaining swaps
            // (zone flips, stations entering/leaving the cap).
            System.Collections.Generic.List<string> previousKeys =
                new System.Collections.Generic.List<string>();
            for (int i = 0; i < markerStations.Count; i++)
            {
                previousKeys.Add(StationMarkerKey(markerStations[i]));
            }
            markerStations.Clear();
            if (all == null)
            {
                return;
            }
            // 2026-12-01 (Jesse): zone visibility, one Kind
            // filter on the game's own classification (see
            // TargetLockSystem.StationKind). In space only the
            // space stations show — the Space Station, the Moon
            // Station and the jump gate (return gate). Anywhere
            // else the space stations stay hidden and everything
            // else shows. The gate has no row in the source list
            // outside space at all (Jesse: not visible from land
            // or ocean), so there is nothing to filter here — the
            // Kind test below is only what keeps the space
            // stations out of the land list. Underground there is
            // no gate row in the source list at all, so nothing
            // shows there.
            bool inSpace = JumpGateSystem.IsInSpace;
            // On the surface all three mine stations are reached
            // through the one mouth, so they would stack three
            // labels on the same point — keep just the first (Mine
            // Central, nearest-first in the live list) and skip the
            // other two until the player is underground, where all
            // three mark their own pads.
            bool mineMarkerAdded = false;
            System.Collections.Generic.List<string> seenKeys =
                new System.Collections.Generic.List<string>();
            for (int i = 0; i < all.Count; i++)
            {
                // Build #406: never label the same destination
                // twice (duplicate rows stacked identical labels).
                string dedupeKey = StationMarkerKey(all[i]);
                if (seenKeys.Contains(dedupeKey))
                {
                    continue;
                }
                seenKeys.Add(dedupeKey);
                if (inSpace
                    && all[i].Kind != TargetLockSystem.StationKind.Space)
                {
                    continue;
                }
                if (!inSpace
                    && all[i].Kind == TargetLockSystem.StationKind.Space)
                {
                    continue;
                }
                if (IsMineStation(all[i].Position) && !MineGateway.IsUnderground)
                {
                    if (mineMarkerAdded)
                    {
                        continue;
                    }
                    mineMarkerAdded = true;
                    // 2026-12-02 (galaxy map, build 18 — Vossk
                    // copy): the mouth is the STATION's world's —
                    // (40, ground) in Terran, (20040, ground) in
                    // Vossk. The Terran static would point a Vossk
                    // mine marker 20 km west, at the wrong mouth.
                    Vector2 mouthXZ = MineGateway.SurfaceEntranceXZFor(
                        WorldData.WorldForX(all[i].Position.x));
                    float groundY = TerrainGenerator.SampleHeight(mouthXZ.x, mouthXZ.y);
                    markerStations.Add(new TargetLockSystem.AutopilotDestination
                    {
                        Name = all[i].Name,
                        Position = new Vector3(mouthXZ.x, groundY, mouthXZ.y),
                        IsJumpgate = false,
                        IsInterWorldGate = all[i].IsInterWorldGate,
                        Kind = all[i].Kind,
                        World = all[i].World,
                        IsMineExit = all[i].IsMineExit
                    });
                    continue;
                }
                markerStations.Add(all[i]);
            }
            if (previousKeys.Count > 0 && markerStations.Count > 1)
            {
                // Stable insertion sort by previous slot index;
                // destinations not seen before keep their
                // nearest-first order after the known ones.
                for (int a = 1; a < markerStations.Count; a++)
                {
                    TargetLockSystem.AutopilotDestination keyDest = markerStations[a];
                    int keyRank = previousKeys.IndexOf(StationMarkerKey(keyDest));
                    if (keyRank < 0)
                    {
                        keyRank = previousKeys.Count + a;
                    }
                    int b = a - 1;
                    while (b >= 0)
                    {
                        int rankB = previousKeys.IndexOf(
                            StationMarkerKey(markerStations[b]));
                        if (rankB < 0)
                        {
                            rankB = previousKeys.Count + b;
                        }
                        if (rankB <= keyRank)
                        {
                            break;
                        }
                        markerStations[b + 1] = markerStations[b];
                        b--;
                    }
                    markerStations[b + 1] = keyDest;
                }
            }
        }

        // Stable identity for a pooled station-marker slot: name +
        // world + rounded position (the mine-mouth substitution
        // keeps the station name at the mouth position, so the
        // position term separates same-name stations).
        // Build #406: marker names stay short. Long generated
        // town names ("Kappa Aquarian / mysterious marine
        // species Port") keep their first two words + suffix
        // ("Kappa Aquarian Port"); anything else overlong is
        // truncated. DEST/Khador keep the full name.
        private static string ShortMarkerName(string name)
        {
            if (name == null || name.Length <= 30)
            {
                return name;
            }
            string[] words = name.Split(' ');
            string last = words[words.Length - 1];
            if (words.Length >= 4 && (last == "Port" || last == "Landing"
                || last == "District" || last == "Reach"
                || last == "Harbor" || last == "Prime"
                || last == "Market" || last == "Heights"
                || last == "Station" || last == "Outpost"))
            {
                return words[0] + " " + words[1] + " " + last;
            }
            return name.Substring(0, 29) + "\u2026";
        }

        private static string StationMarkerKey(
            TargetLockSystem.AutopilotDestination dest)
        {
            return dest.Name + "|" + (int)dest.World + "|"
                + Mathf.RoundToInt(dest.Position.x) + ","
                + Mathf.RoundToInt(dest.Position.y) + ","
                + Mathf.RoundToInt(dest.Position.z);
        }

        /// <summary>
        /// True for a mine-station pad: on the underground floor
        /// (-500 m) inside the underground area. No other station
        /// sits at exactly that height in that rect (the water
        /// station is at -1000 m, the deep stations deeper still,
        /// the towns at -7 m and up).
        /// </summary>
        private static bool IsMineStation(Vector3 position)
        {
            // 2026-12-02 (galaxy map, build 18 — Vossk copy): the
            // underground-area test is per-world — the Terran
            // |x| ≤ 1000 test returns false for Vossk mine pads at
            // x ≈ 20000, so the Vossk mine markers would never get
            // the mouth substitution above.
            return position.y == MineGateway.UndergroundFloorY
                && MineGateway.IsInsideUndergroundAreaFor(position.x, position.z,
                    WorldData.WorldForX(position.x));
        }

        private void HideAllStationMarkers()
        {
            for (int i = 0; i < MaxStationMarkers; i++)
            {
                if (markerObjs[i] != null)
                {
                    markerObjs[i].SetActive(false);
                }
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): HIDE LABELS — force the marker
        /// text to recompose on the next frame, so flipping the
        /// toggle takes effect at once instead of waiting for the
        /// 4 Hz text refresh. Called by MobileControls when the
        /// toggle is tapped; markers created after a flip already
        /// read the static flag on their first show.
        /// </summary>
        public void InvalidateStationMarkerText()
        {
            markerTextTimer = StationMarkerTextInterval;
            // 2026-12-02 (build 32): the mission markers read
            // the same HIDE LABELS flag — a flip recomposes
            // them on the next frame too.
            missionMarkerTextTimer = StationMarkerTextInterval;
        }

        /// <summary>
        /// Colour per station kind. Classified here (by name, with
        /// a position fallback) rather than in TargetLockSystem so
        /// the autopilot code is untouched — the names are assigned
        /// in BuildStationList, and new towns fall through to
        /// Ground while new underwater stations land on Water/Deep
        /// by name. Red is deliberately NOT used (NPC lock red);
        /// amber is the HUD accent (towns), cyan is the dive line
        /// (water), violet reads as deep water, green is the space
        /// dock, moonlight grey is the moon.
        /// </summary>
        private static Color StationMarkerColor(string name, Vector3 position)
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
            // 2026-12-02 (galaxy map, build 21 — Vossk green theme):
            // every Vossk station marker reads green, whatever its
            // kind — the HUD chrome stays gold, only the markers
            // (and the galaxy map row) go green.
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
            // 2026-11-30 mine: gateway amber — deeper orange than
            // the towns' accent amber, so a mine marker reads as
            // the mine at a glance. Checked before the water
            // fallback below (position.y < -1), or the underground
            // pads would come out cyan like the dive stations.
            // 2026-12-01: the mine exit rides with them — it is
            // the mine's way out, not a dive target.
            if (baseName == "Mine Central" || baseName == "West Drift" || baseName == "East Drift"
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

        // ---------- §10 API ----------

        /// <summary>§10 API. Toast message for `seconds` (replaces any current toast).</summary>
        public void ShowMessage(string message, float seconds)
        {
            if (toastText == null)
            {
                return;
            }
            // 2026-12-04 (build 109): draw the toast above every
            // other HUD element — the MISSIONS tracker panel and the
            // HIDE/SHOW pills are later siblings and used to cover
            // it. The toast never blocks touches (raycastTarget is
            // false — see CreateText), so this only changes paint
            // order, never input.
            toastText.rectTransform.SetAsLastSibling();
            toastText.text = message ?? string.Empty;
            toastText.gameObject.SetActive(true);
            toastTimer = Mathf.Max(0.5f, seconds);
        }

        /// <summary>Build #463 (Jesse): show a voice's profile
        /// picture for `seconds`, starting after `delaySeconds`
        /// (the docking-voice scheduler passes each line's start
        /// offset so the picture matches the spoken line). A new
        /// call replaces the current picture. Missing texture =
        /// no picture, never a crash.</summary>
        public void ShowVoicePortrait(string resource, float seconds,
            float delaySeconds)
        {
            if (string.IsNullOrEmpty(resource))
            {
                return;
            }
            if (voicePortraitRoutine != null)
            {
                StopCoroutine(voicePortraitRoutine);
            }
            voicePortraitRoutine = StartCoroutine(
                VoicePortraitRoutine(resource,
                    Mathf.Max(0.5f, seconds),
                    Mathf.Max(0f, delaySeconds)));
        }

        private System.Collections.IEnumerator VoicePortraitRoutine(
            string resource, float seconds, float delaySeconds)
        {
            if (delaySeconds > 0f)
            {
                yield return new WaitForSecondsRealtime(delaySeconds);
            }
            if (voicePortraitImage == null)
            {
                BuildVoicePortrait();
            }
            Texture2D texture;
            if (!voicePortraitCache.TryGetValue(resource, out texture))
            {
                texture = Resources.Load<Texture2D>(resource);
                voicePortraitCache[resource] = texture;
            }
            if (voicePortraitImage == null || texture == null)
            {
                voicePortraitRoutine = null;
                yield break;
            }
            voicePortraitImage.texture = texture;
            voicePortraitImage.gameObject.SetActive(true);
            voicePortraitImage.rectTransform.SetAsLastSibling();
            yield return new WaitForSecondsRealtime(seconds);
            if (voicePortraitImage != null)
            {
                voicePortraitImage.gameObject.SetActive(false);
            }
            voicePortraitRoutine = null;
        }

        private void BuildVoicePortrait()
        {
            if (canvasObj == null)
            {
                return;
            }
            GameObject portraitObj = new GameObject("VoicePortrait");
            portraitObj.transform.SetParent(canvasObj.transform, false);
            voicePortraitImage = portraitObj.AddComponent<RawImage>();
            voicePortraitImage.raycastTarget = false;
            RectTransform rect = portraitObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(-318f, -176f);
            rect.sizeDelta = new Vector2(84f, 84f);
            portraitObj.SetActive(false);
        }

        /// <summary>Build #417 (Jesse): hide the toast now if
        /// it contains the given text — the supernova radiation
        /// notice is Ginoya only and must not linger on screen
        /// after leaving Ginoya space.</summary>
        public void ClearToastContaining(string text)
        {
            if (toastText != null && toastText.gameObject.activeSelf
                && toastText.text != null
                && toastText.text.IndexOf(text,
                    System.StringComparison.Ordinal) >= 0)
            {
                toastTimer = 0f;
                toastText.gameObject.SetActive(false);
            }
        }

        /// <summary>2026-12-08 (build #304, Jesse): the Void radio-call
        /// overlay — the Void agent portrait (left) and the purple Void
        /// glyph text (right), floating directly on the game view with
        /// NO panel, border, or background rectangle. Built lazily on
        /// first show; textures load lazily with a one-time warning
        /// each if missing (never a crash — a missing texture just
        /// leaves that image blank). Drawn above every other HUD
        /// element (SetAsLastSibling, like the toast) and display-only
        /// (raycastTarget false on every element), so it never blocks
        /// taps. Position (1280x720 reference): top-centre, top edge
        /// 176 px below the top — 8 px below the toast band, 24 px
        /// above the centre crosshair, 10 px clear of TURRET (the
        /// text image clears it by 20 px), 6 px clear of TASK at the
        /// portrait's bottom edge. The portrait clears the tracker
        /// panel; the text image's transparent right end crosses the
        /// tracker's left edge, where only magenta glyphs draw over
        /// it. The portrait's top 22 px overlap HIDE BUTTONS' top
        /// edge — display-only and transient (the vocal's ~7.7 s),
        /// taps pass through, same precedent as the toast. PAY/REFUSE
        /// sit inside the rect but are Pirate-only and never
        /// co-visible with this Void-only overlay.</summary>
        public void ShowVoidCall()
        {
            if (voidCallRoot == null)
            {
                BuildVoidCallPanel();
            }
            if (voidCallRoot == null)
            {
                return;
            }
            voidCallRoot.transform.SetAsLastSibling();
            voidCallRoot.SetActive(true);
        }

        public void HideVoidCall()
        {
            if (voidCallRoot != null && voidCallRoot.activeSelf)
            {
                voidCallRoot.SetActive(false);
            }
        }

        /// <summary>
        /// Build #392 (Jesse): "once the user hits a thousand
        /// meters have a display pop up that asks do you want
        /// to fly to space yes or no. And then do the
        /// appropriate action." VehicleController owns the
        /// trigger/repeat logic; this is only the display.
        /// YES runs onYes: returning true (the space jump
        /// started) closes the prompt; returning false (jump
        /// unavailable — cooldown, garage, pause) keeps it up
        /// with a hint so Jesse can retry or tap NO. NO runs
        /// onNo and closes. False when already open.
        /// </summary>
        public bool ShowSkyCeilingPrompt(
            System.Func<bool> onYes, System.Action onNo)
        {
            if (IsSkyCeilingPromptOpen)
            {
                return false;
            }
            if (skyCeilingCanvasObj == null)
            {
                BuildSkyCeilingPrompt();
            }
            if (skyCeilingCanvasObj == null)
            {
                return false;
            }
            skyCeilingYes = onYes;
            skyCeilingNo = onNo;
            if (skyCeilingHintText != null)
            {
                skyCeilingHintText.text =
                    "YES flies to orbit. NO stays in the sky.";
            }
            skyCeilingCanvasObj.SetActive(true);
            return true;
        }

        public void HideSkyCeilingPrompt()
        {
            skyCeilingYes = null;
            skyCeilingNo = null;
            if (skyCeilingCanvasObj != null)
            {
                skyCeilingCanvasObj.SetActive(false);
            }
        }


        /// <summary>Build #403 (Jesse): system jumpgate prompt —
        /// PREVIOUS SYSTEM / NEXT SYSTEM / CANCEL, stacked
        /// separated buttons in a modal box (dim blocks flight
        /// buttons under it; no button covers another).
        /// Build #417 (Jesse): plus a nearby planet in the same
        /// system — every other member planet of the current
        /// system, tap to jump to its space area.</summary>
        public bool ShowSystemGatePrompt(
            int prevIndex, int currentIndex, int nextIndex,
            System.Func<bool> onPrev, System.Func<bool> onNext,
            System.Func<WorldId, bool> onPlanet,
            System.Action onCancel)
        {
            if (IsSystemGatePromptOpen)
            {
                return false;
            }
            if (systemGateCanvasObj == null)
            {
                BuildSystemGatePrompt();
            }
            if (systemGateCanvasObj == null)
            {
                return false;
            }
            systemGatePrev = onPrev;
            systemGateNext = onNext;
            systemGatePlanetTravel = onPlanet;
            systemGateCancel = onCancel;
            GalaxyTravel.SystemInfo prevSys =
                GalaxyTravel.Systems[prevIndex];
            GalaxyTravel.SystemInfo currentSys =
                GalaxyTravel.Systems[currentIndex];
            GalaxyTravel.SystemInfo nextSys =
                GalaxyTravel.Systems[nextIndex];
            systemGatePrevLabel.text =
                "PREVIOUS SYSTEM\n" + prevSys.Name;
            systemGateNextLabel.text =
                "NEXT SYSTEM\n" + nextSys.Name;
            // Build #430 (Jesse): route guidance — star and
            // highlight the choice toward the destination
            // picked on the Galaxy Map, mark the other as
            // not toward it. No guidance = prompt as before.
            systemGatePrevLabel.fontSize = 24;
            systemGateNextLabel.fontSize = 24;
            systemGatePrevNodeLabel.fontSize = 24;
            systemGateNextNodeLabel.fontSize = 24;
            if (systemGateTitleLabel != null)
            {
                systemGateTitleLabel.text = "System Jumpgate";
            }
            SetSystemGateButtonColor(systemGatePrevButton,
                new Color(0.10f, 0.30f, 0.55f, 1f));
            SetSystemGateButtonColor(systemGateNextButton,
                new Color(0.12f, 0.45f, 0.20f, 1f));
            SetSystemGateButtonColor(systemGatePrevNodeButton,
                new Color(0.08f, 0.16f, 0.30f, 1f));
            SetSystemGateButtonColor(systemGateNextNodeButton,
                new Color(0.08f, 0.24f, 0.12f, 1f));
            WorldId? guidance = JumpGateSystem.GateGuidanceTarget;
            if (guidance.HasValue)
            {
                string destName =
                    GalaxyTravel.DisplayName(guidance.Value);
                int jumps;
                int direction = JumpGateSystem.GateGuidanceDirection(
                    currentIndex, guidance.Value, out jumps);
                if (systemGateTitleLabel != null)
                {
                    systemGateTitleLabel.text =
                        "System Jumpgate — route to " + destName;
                }
                systemGatePrevLabel.fontSize = 20;
                systemGateNextLabel.fontSize = 20;
                systemGatePrevNodeLabel.fontSize = 20;
                systemGateNextNodeLabel.fontSize = 20;
                string jumpsText = jumps + (jumps == 1
                    ? " jump left" : " jumps left");
                Color gold = new Color(0.85f, 0.55f, 0.10f, 1f);
                Color dim = new Color(0.10f, 0.11f, 0.14f, 1f);
                if (direction > 0)
                {
                    systemGateNextLabel.text +=
                        "\n★ CHOOSE THIS — toward " + destName
                        + " (" + jumpsText + ")";
                    systemGatePrevLabel.text +=
                        "\n(not toward " + destName + ")";
                    SetSystemGateButtonColor(systemGateNextButton, gold);
                    SetSystemGateButtonColor(systemGateNextNodeButton, gold);
                    SetSystemGateButtonColor(systemGatePrevButton, dim);
                    SetSystemGateButtonColor(systemGatePrevNodeButton, dim);
                }
                else if (direction < 0)
                {
                    systemGatePrevLabel.text +=
                        "\n★ CHOOSE THIS — toward " + destName
                        + " (" + jumpsText + ")";
                    systemGateNextLabel.text +=
                        "\n(not toward " + destName + ")";
                    SetSystemGateButtonColor(systemGatePrevButton, gold);
                    SetSystemGateButtonColor(systemGatePrevNodeButton, gold);
                    SetSystemGateButtonColor(systemGateNextButton, dim);
                    SetSystemGateButtonColor(systemGateNextNodeButton, dim);
                }
                else
                {
                    int destSystem = GalaxyTravel.SystemIndexFor(
                        guidance.Value);
                    string note = destSystem == currentIndex
                        ? "\n(★ " + destName
                            + " is below — NEARBY PLANET)"
                        : "\n(no jumpgate in "
                            + GalaxyTravel.Systems[destSystem].Name
                            + " — nearest gate is here)";
                    systemGatePrevLabel.text += note;
                    systemGateNextLabel.text += note;
                    SetSystemGateButtonColor(systemGatePrevButton, dim);
                    SetSystemGateButtonColor(systemGateNextButton, dim);
                    SetSystemGateButtonColor(systemGatePrevNodeButton, dim);
                    SetSystemGateButtonColor(systemGateNextNodeButton, dim);
                }
            }
            // Mini-map: tap a system node to travel there.
            systemGatePrevNodeLabel.text = "PREVIOUS\n"
                + prevSys.Name + "\n" + prevSys.Members.Length
                + (prevSys.Members.Length == 1
                    ? " planet" : " planets");
            systemGateCurrentNodeLabel.text = "YOU ARE HERE\n"
                + currentSys.Name + "\n"
                + currentSys.Members.Length
                + (currentSys.Members.Length == 1
                    ? " planet" : " planets");
            systemGateNextNodeLabel.text = "NEXT\n"
                + nextSys.Name + "\n" + nextSys.Members.Length
                + (nextSys.Members.Length == 1
                    ? " planet" : " planets");
            systemGatePrevDot.color = prevSys.AccentColor;
            systemGateCurrentDot.color = currentSys.AccentColor;
            systemGateNextDot.color = nextSys.AccentColor;
            // Build #417: nearby planets = the current system's
            // other members (not NeighborPlanetsFor's cross-
            // system union — this gate stays in-system).
            System.Collections.Generic.List<WorldId> planets =
                new System.Collections.Generic.List<WorldId>();
            System.Collections.Generic.List<string> planetNames =
                new System.Collections.Generic.List<string>();
            for (int i = 0; i < currentSys.Members.Length; i++)
            {
                if (currentSys.Members[i] == GameManager.CurrentWorld)
                {
                    continue;
                }
                planets.Add(currentSys.Members[i]);
                string memberName = i < currentSys.MemberNames.Length
                    ? currentSys.MemberNames[i]
                    : currentSys.Members[i].ToString();
                int bracket = memberName.IndexOf(" [");
                planetNames.Add(bracket > 0
                    ? memberName.Substring(0, bracket) : memberName);
            }
            systemGatePlanets = planets.ToArray();
            systemGatePlanetNames = planetNames.ToArray();
            systemGatePlanetPage = 0;
            // Build #430: open on the page holding the route
            // destination planet, so the starred choice is
            // visible without paging.
            if (guidance.HasValue)
            {
                for (int i = 0; i < systemGatePlanets.Length; i++)
                {
                    if (systemGatePlanets[i] == guidance.Value)
                    {
                        systemGatePlanetPage =
                            i / SystemGatePlanetsPerPage;
                        break;
                    }
                }
            }
            RefreshSystemGatePlanets();
            systemGateCanvasObj.SetActive(true);
            return true;
        }

        public void HideSystemGatePrompt()
        {
            systemGatePrev = null;
            systemGateNext = null;
            systemGatePlanetTravel = null;
            systemGatePlanets = null;
            systemGatePlanetNames = null;
            systemGateCancel = null;
            if (systemGateCanvasObj != null)
            {
                systemGateCanvasObj.SetActive(false);
            }
        }

        private void BuildSystemGatePrompt()
        {
            systemGateCanvasObj = new GameObject("SystemGatePromptCanvas");
            systemGateCanvasObj.transform.SetParent(transform, false);
            Canvas canvas = systemGateCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 124;
            CanvasScaler scaler =
                systemGateCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            systemGateCanvasObj.AddComponent<GraphicRaycaster>();
            GameObject dimObj = new GameObject("SystemGateDim");
            dimObj.transform.SetParent(systemGateCanvasObj.transform, false);
            Image dim = dimObj.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            dim.raycastTarget = true;
            RectTransform dimRect = dimObj.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;
            GameObject boxObj = CreatePanel(
                systemGateCanvasObj.transform, "SystemGateBox",
                new Color(0.05f, 0.06f, 0.09f, 0.97f));
            boxObj.GetComponent<Image>().raycastTarget = true;
            RectTransform boxRect = boxObj.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.anchoredPosition = Vector2.zero;
            // Build #417: 580 -> 680 tall for the nearby-planet
            // section; every row re-spaced, all rects disjoint
            // (title y305, nodes y160 h150, system buttons y35
            // h76, planet header y-34, planet grid y-92/-156
            // h56, cancel y-248 h76).
            boxRect.sizeDelta = new Vector2(920f, 680f);
            Text title = CreateText(boxObj.transform, "SystemGateTitle",
                "System Jumpgate", 32, AccentColor, TextAnchor.MiddleCenter);
            systemGateTitleLabel = title; // build #430 guidance
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 305f);
            title.rectTransform.sizeDelta = new Vector2(572f, 44f);
            // Build #403 mini-map (Jesse): previous / current /
            // next systems on a line, current marked between;
            // tap prev/next node to travel. All rects disjoint:
            // nodes y115 h160, buttons y-45 h84, cancel y-150.
            GameObject lineObj = CreatePanel(boxObj.transform,
                "SystemGateMapLine",
                new Color(0.45f, 0.50f, 0.60f, 1f));
            RectTransform lineRect =
                lineObj.GetComponent<RectTransform>();
            lineRect.anchorMin = new Vector2(0.5f, 0.5f);
            lineRect.anchorMax = new Vector2(0.5f, 0.5f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.anchoredPosition = new Vector2(0f, 205f);
            lineRect.sizeDelta = new Vector2(610f, 6f);
            Button prevNode = CreateSkyCeilingButton(boxObj.transform,
                "SystemGatePrevNode", "PREVIOUS",
                new Color(0.08f, 0.16f, 0.30f, 1f), 0f);
            systemGatePrevNodeButton = prevNode; // build #430
            PlaceSystemGateButton(prevNode, -305f, 160f, 250f, 150f,
                out systemGatePrevNodeLabel);
            systemGatePrevDot = CreateSystemGateDot(
                prevNode.transform, "SystemGatePrevDot");
            prevNode.onClick.AddListener(() =>
            {
                if (systemGatePrev != null && systemGatePrev())
                {
                    HideSystemGatePrompt();
                }
            });
            GameObject currentObj = CreatePanel(boxObj.transform,
                "SystemGateCurrentNode",
                new Color(0.16f, 0.14f, 0.08f, 1f));
            RectTransform currentRect =
                currentObj.GetComponent<RectTransform>();
            currentRect.anchorMin = new Vector2(0.5f, 0.5f);
            currentRect.anchorMax = new Vector2(0.5f, 0.5f);
            currentRect.pivot = new Vector2(0.5f, 0.5f);
            currentRect.anchoredPosition = new Vector2(0f, 160f);
            currentRect.sizeDelta = new Vector2(220f, 150f);
            systemGateCurrentNodeLabel = CreateText(
                currentObj.transform, "Label", "YOU ARE HERE", 24,
                Color.white, TextAnchor.MiddleCenter);
            systemGateCurrentNodeLabel.rectTransform.anchorMin =
                Vector2.zero;
            systemGateCurrentNodeLabel.rectTransform.anchorMax =
                Vector2.one;
            systemGateCurrentNodeLabel.rectTransform.offsetMin =
                Vector2.zero;
            systemGateCurrentNodeLabel.rectTransform.offsetMax =
                Vector2.zero;
            systemGateCurrentDot = CreateSystemGateDot(
                currentObj.transform, "SystemGateCurrentDot");
            Button nextNode = CreateSkyCeilingButton(boxObj.transform,
                "SystemGateNextNode", "NEXT",
                new Color(0.08f, 0.24f, 0.12f, 1f), 0f);
            systemGateNextNodeButton = nextNode; // build #430
            PlaceSystemGateButton(nextNode, 305f, 160f, 250f, 150f,
                out systemGateNextNodeLabel);
            systemGateNextDot = CreateSystemGateDot(
                nextNode.transform, "SystemGateNextDot");
            nextNode.onClick.AddListener(() =>
            {
                if (systemGateNext != null && systemGateNext())
                {
                    HideSystemGatePrompt();
                }
            });
            Button prev = CreateSkyCeilingButton(boxObj.transform,
                "SystemGatePrev", "PREVIOUS SYSTEM",
                new Color(0.10f, 0.30f, 0.55f, 1f), 0f);
            systemGatePrevButton = prev; // build #430
            PlaceSystemGateButton(prev, -215f, 35f, 400f, 76f,
                out systemGatePrevLabel);
            prev.onClick.AddListener(() =>
            {
                if (systemGatePrev != null && systemGatePrev())
                {
                    HideSystemGatePrompt();
                }
            });
            Button next = CreateSkyCeilingButton(boxObj.transform,
                "SystemGateNext", "NEXT SYSTEM",
                new Color(0.12f, 0.45f, 0.20f, 1f), 0f);
            systemGateNextButton = next; // build #430
            PlaceSystemGateButton(next, 215f, 35f, 400f, 76f,
                out systemGateNextLabel);
            next.onClick.AddListener(() =>
            {
                if (systemGateNext != null && systemGateNext())
                {
                    HideSystemGatePrompt();
                }
            });
            // Build #417 (Jesse): nearby planet in this system.
            systemGatePlanetHeader = CreateText(boxObj.transform,
                "SystemGatePlanetHeader",
                "NEARBY PLANET IN THIS SYSTEM", 24,
                AccentColor, TextAnchor.MiddleCenter);
            systemGatePlanetHeader.rectTransform.anchorMin =
                new Vector2(0.5f, 0.5f);
            systemGatePlanetHeader.rectTransform.anchorMax =
                new Vector2(0.5f, 0.5f);
            systemGatePlanetHeader.rectTransform.anchoredPosition =
                new Vector2(0f, -34f);
            systemGatePlanetHeader.rectTransform.sizeDelta =
                new Vector2(640f, 40f);
            Text pageLabel;
            systemGatePlanetPrevPage = CreateSkyCeilingButton(
                boxObj.transform, "SystemGatePlanetPrevPage", "<",
                new Color(0.14f, 0.18f, 0.28f, 1f), 0f);
            PlaceSystemGateButton(systemGatePlanetPrevPage,
                -395f, -34f, 90f, 44f, out pageLabel);
            systemGatePlanetPrevPage.onClick.AddListener(() =>
            {
                if (systemGatePlanetPage > 0)
                {
                    systemGatePlanetPage--;
                    RefreshSystemGatePlanets();
                }
            });
            systemGatePlanetNextPage = CreateSkyCeilingButton(
                boxObj.transform, "SystemGatePlanetNextPage", ">",
                new Color(0.14f, 0.18f, 0.28f, 1f), 0f);
            PlaceSystemGateButton(systemGatePlanetNextPage,
                395f, -34f, 90f, 44f, out pageLabel);
            systemGatePlanetNextPage.onClick.AddListener(() =>
            {
                int pages = systemGatePlanets == null ? 1
                    : (systemGatePlanets.Length
                        + SystemGatePlanetsPerPage - 1)
                        / SystemGatePlanetsPerPage;
                if (systemGatePlanetPage < pages - 1)
                {
                    systemGatePlanetPage++;
                    RefreshSystemGatePlanets();
                }
            });
            systemGatePlanetButtons =
                new Button[SystemGatePlanetsPerPage];
            systemGatePlanetLabels =
                new Text[SystemGatePlanetsPerPage];
            for (int i = 0; i < SystemGatePlanetsPerPage; i++)
            {
                int slot = i;
                Button planet = CreateSkyCeilingButton(boxObj.transform,
                    "SystemGatePlanet" + i, "Planet",
                    new Color(0.10f, 0.22f, 0.34f, 1f), 0f);
                PlaceSystemGateButton(planet,
                    -330f + (i % 4) * 220f,
                    i < 4 ? -92f : -156f, 200f, 56f,
                    out systemGatePlanetLabels[i]);
                systemGatePlanetLabels[i].fontSize = 20;
                systemGatePlanetButtons[i] = planet;
                planet.onClick.AddListener(() =>
                {
                    int index = systemGatePlanetPage
                        * SystemGatePlanetsPerPage + slot;
                    if (systemGatePlanets != null
                        && index < systemGatePlanets.Length
                        && systemGatePlanetTravel != null
                        && systemGatePlanetTravel(
                            systemGatePlanets[index]))
                    {
                        HideSystemGatePrompt();
                    }
                });
            }
            Button cancel = CreateSkyCeilingButton(boxObj.transform,
                "SystemGateCancel", "CANCEL",
                new Color(0.45f, 0.16f, 0.12f, 1f), 0f);
            Text cancelLabel;
            PlaceSystemGateButton(cancel, 0f, -248f, 520f, 76f,
                out cancelLabel);
            cancel.onClick.AddListener(() =>
            {
                System.Action onCancel = systemGateCancel;
                HideSystemGatePrompt();
                if (onCancel != null)
                {
                    onCancel();
                }
            });
        }

        // Build #417: fill the nearby-planet grid for the
        // current page; unused slots and unneeded page buttons
        // hide (never overlap — hidden buttons take no taps).
        private void RefreshSystemGatePlanets()
        {
            int count = systemGatePlanets == null
                ? 0 : systemGatePlanets.Length;
            int pages = count == 0 ? 1
                : (count + SystemGatePlanetsPerPage - 1)
                    / SystemGatePlanetsPerPage;
            if (systemGatePlanetPage >= pages)
            {
                systemGatePlanetPage = pages - 1;
            }
            if (systemGatePlanetHeader != null)
            {
                systemGatePlanetHeader.text = count == 0
                    ? "NEARBY PLANET — none in this system"
                    : "NEARBY PLANET IN THIS SYSTEM"
                        + (pages > 1
                            ? "  (" + (systemGatePlanetPage + 1)
                                + "/" + pages + ")"
                            : "");
            }
            if (systemGatePlanetPrevPage != null)
            {
                systemGatePlanetPrevPage.gameObject.SetActive(
                    pages > 1 && systemGatePlanetPage > 0);
                systemGatePlanetNextPage.gameObject.SetActive(
                    pages > 1 && systemGatePlanetPage < pages - 1);
            }
            if (systemGatePlanetButtons == null)
            {
                return;
            }
            for (int i = 0; i < systemGatePlanetButtons.Length; i++)
            {
                int index = systemGatePlanetPage
                    * SystemGatePlanetsPerPage + i;
                bool show = index < count;
                systemGatePlanetButtons[i].gameObject.SetActive(show);
                if (show)
                {
                    // Build #430: star + highlight the route
                    // destination planet; reset every other
                    // slot so a reused prompt never keeps a
                    // stale star.
                    bool isDestination =
                        JumpGateSystem.GateGuidanceTarget.HasValue
                        && systemGatePlanets[index]
                            == JumpGateSystem.GateGuidanceTarget.Value;
                    systemGatePlanetLabels[i].text = isDestination
                        ? "★ " + systemGatePlanetNames[index]
                            + "\n— your destination"
                        : systemGatePlanetNames[index];
                    systemGatePlanetLabels[i].fontSize =
                        isDestination ? 18 : 20;
                    SetSystemGateButtonColor(
                        systemGatePlanetButtons[i], isDestination
                            ? new Color(0.85f, 0.55f, 0.10f, 1f)
                            : new Color(0.10f, 0.22f, 0.34f, 1f));
                }
            }
        }

        // Build #430: recolour a system-gate prompt button
        // (its Image carries the fill; Button colors are the
        // white press tint from CreateSkyCeilingButton).
        private static void SetSystemGateButtonColor(
            Button button, Color color)
        {
            if (button == null)
            {
                return;
            }
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }

        private static void PlaceSystemGateButton(
            Button button, float x, float y, float w, float h,
            out Text label)
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            label = button.GetComponentInChildren<Text>();
            label.fontSize = 24;
        }

        // Accent-coloured system dot at the top of a mini-map
        // node (raycast off so the node button takes the tap).
        private static Image CreateSystemGateDot(
            Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = false;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 52f);
            rect.sizeDelta = new Vector2(36f, 36f);
            return image;
        }

        private void BuildSkyCeilingPrompt()
        {
            skyCeilingCanvasObj = new GameObject("SkyCeilingPromptCanvas");
            skyCeilingCanvasObj.transform.SetParent(transform, false);
            Canvas canvas = skyCeilingCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 123;
            CanvasScaler scaler =
                skyCeilingCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            skyCeilingCanvasObj.AddComponent<GraphicRaycaster>();

            // Full-screen dim: modal blocker (raycast on), so
            // flight buttons under it cannot be tapped through.
            GameObject dimObj = new GameObject("SkyCeilingDim");
            dimObj.transform.SetParent(skyCeilingCanvasObj.transform, false);
            Image dim = dimObj.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            dim.raycastTarget = true;
            RectTransform dimRect = dimObj.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            // Centred box 620x300 (1280x720 reference).
            GameObject boxObj = CreatePanel(
                skyCeilingCanvasObj.transform, "SkyCeilingBox",
                new Color(0.05f, 0.06f, 0.09f, 0.97f));
            boxObj.GetComponent<Image>().raycastTarget = true;
            RectTransform boxRect = boxObj.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0.5f);
            boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.anchoredPosition = Vector2.zero;
            boxRect.sizeDelta = new Vector2(620f, 300f);

            Text title = CreateText(boxObj.transform, "SkyCeilingTitle",
                "ALT 1,000 — climb to space?", 26, AccentColor,
                TextAnchor.MiddleCenter);
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.anchoredPosition = new Vector2(0f, 112f);
            titleRect.sizeDelta = new Vector2(572f, 40f);

            Text question = CreateText(boxObj.transform, "SkyCeilingQuestion",
                "Do you want to fly to space?", 36, TextColor,
                TextAnchor.MiddleCenter);
            RectTransform questionRect = question.rectTransform;
            questionRect.anchorMin = new Vector2(0.5f, 0.5f);
            questionRect.anchorMax = new Vector2(0.5f, 0.5f);
            questionRect.anchoredPosition = new Vector2(0f, 52f);
            questionRect.sizeDelta = new Vector2(572f, 52f);

            skyCeilingHintText = CreateText(boxObj.transform,
                "SkyCeilingHint",
                "YES flies to orbit. NO stays in the sky.", 20,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform hintRect = skyCeilingHintText.rectTransform;
            hintRect.anchorMin = new Vector2(0.5f, 0.5f);
            hintRect.anchorMax = new Vector2(0.5f, 0.5f);
            hintRect.anchoredPosition = new Vector2(0f, -6f);
            hintRect.sizeDelta = new Vector2(572f, 36f);

            // YES / NO: 272x84 each, 28 px gap, 24 px box
            // margins — separated, neither covers the other.
            Button yes = CreateSkyCeilingButton(boxObj.transform,
                "SkyCeilingYes", "YES",
                new Color(0.12f, 0.45f, 0.20f, 1f), -150f);
            yes.onClick.AddListener(() =>
            {
                if (skyCeilingYes != null && skyCeilingYes())
                {
                    HideSkyCeilingPrompt();
                }
                else if (skyCeilingHintText != null)
                {
                    skyCeilingHintText.text =
                        "Space jump unavailable right now — "
                        + "try YES again, or tap NO.";
                }
            });
            Button no = CreateSkyCeilingButton(boxObj.transform,
                "SkyCeilingNo", "NO",
                new Color(0.45f, 0.16f, 0.14f, 1f), 150f);
            no.onClick.AddListener(() =>
            {
                System.Action onNo = skyCeilingNo;
                HideSkyCeilingPrompt();
                if (onNo != null)
                {
                    onNo();
                }
            });

            skyCeilingCanvasObj.SetActive(false);
        }

        private Button CreateSkyCeilingButton(Transform parent,
            string name, string label, Color color, float centreX)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            button.colors = colors;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(centreX, -86f);
            rect.sizeDelta = new Vector2(272f, 84f);
            Text labelText = CreateText(go.transform, "Label", label, 30,
                Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        private void BuildVoidCallPanel()
        {
            if (canvasObj == null)
            {
                return;
            }
            if (voidCallPortraitTexture == null && !voidCallPortraitWarned)
            {
                voidCallPortraitTexture = Resources.Load<Texture2D>("VoidCall/VoidAgentPortrait");
                if (voidCallPortraitTexture == null)
                {
                    Debug.LogWarning("[HUD] VoidCall/VoidAgentPortrait not found — Void call shows the text only.");
                    voidCallPortraitWarned = true;
                }
            }
            if (voidCallTextTexture == null && !voidCallTextWarned)
            {
                voidCallTextTexture = Resources.Load<Texture2D>("VoidCall/VoidAgentText");
                if (voidCallTextTexture == null)
                {
                    Debug.LogWarning("[HUD] VoidCall/VoidAgentText not found — Void call shows the portrait only.");
                    voidCallTextWarned = true;
                }
            }
            // No panel, no border, no background rectangle (Jesse,
            // 2026-12-08) — a bare positioning container only. It
            // carries no Image component, so nothing paints behind
            // the portrait and text.
            voidCallRoot = new GameObject("VoidCall");
            voidCallRoot.transform.SetParent(canvasObj.transform, false);
            RectTransform rootRect = voidCallRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 1f);
            rootRect.anchorMax = new Vector2(0.5f, 1f);
            rootRect.pivot = new Vector2(0.5f, 1f);
            rootRect.anchoredPosition = new Vector2(0f, VoidCallTopOffset);
            rootRect.sizeDelta = new Vector2(VoidCallWidth, VoidCallHeight);

            GameObject portraitObj = new GameObject("VoidCallPortrait");
            portraitObj.transform.SetParent(voidCallRoot.transform, false);
            voidCallPortraitImage = portraitObj.AddComponent<RawImage>();
            voidCallPortraitImage.texture = voidCallPortraitTexture;
            // Full picture, never cropped (Jesse v562).
            voidCallPortraitImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            voidCallPortraitImage.raycastTarget = false;
            RectTransform portraitRect = portraitObj.GetComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0f, 0f);
            portraitRect.anchorMax = new Vector2(0f, 0f);
            portraitRect.pivot = new Vector2(0f, 0f);
            portraitRect.anchoredPosition = new Vector2(10f, 0f);
            portraitRect.sizeDelta = new Vector2(92f, 240f);

            GameObject textObj = new GameObject("VoidCallText");
            textObj.transform.SetParent(voidCallRoot.transform, false);
            voidCallTextImage = textObj.AddComponent<RawImage>();
            voidCallTextImage.texture = voidCallTextTexture;
            voidCallTextImage.raycastTarget = false;
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(0f, 0f);
            textRect.pivot = new Vector2(0f, 0f);
            textRect.anchoredPosition = new Vector2(112f, 93f);
            textRect.sizeDelta = new Vector2(529f, 54f);

            voidCallRoot.SetActive(false);
        }

        /// <summary>
        /// 2026-11-30 (photo mode): hide/show the whole HUD canvas —
        /// photo mode hides it for clean screenshots, then restores
        /// it. Update() already early-returns while the canvas is
        /// inactive, so hiding is safe mid-frame.
        /// </summary>
        public void SetHudVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        /// <summary>
        /// 2026-11-29 (lock-on missiles): the missile lock status line,
        /// written every frame by VehicleMissileSystem. `locked` = red
        /// "LOCKED — …", acquiring = yellow "LOCKING… …". Pass null or
        /// empty to hide the line. Never a toast — it updates live
        /// while the player aims.
        /// </summary>
        public void SetLockStatus(string status, bool locked)
        {
            if (lockText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                lockText.gameObject.SetActive(false);
                return;
            }
            lockText.text = status;
            lockText.color = locked
                ? new Color(1f, 0.35f, 0.15f, 1f)
                : new Color(1f, 0.85f, 0.15f, 1f);
            lockText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 2026-11-29 (ocean diving): the dive depth line, written
        /// every frame by VehicleController while diving ("DIVING —
        /// 123 m", cyan). Mirrors SetLockStatus: pass null or empty
        /// to hide the line. Never a toast — it updates live while
        /// the player is under water.
        /// </summary>
        public void SetDiveStatus(string status)
        {
            if (diveText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                diveText.gameObject.SetActive(false);
                return;
            }
            diveText.text = status;
            diveText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the crush-depth warning line, written
        /// every frame by CrushDepth while diving outside the safe
        /// depth band ("PRESSURE! 12,400 m past safe depth — ASCEND!",
        /// red; "RADIATION! …", orange). Mirrors SetDiveStatus: pass
        /// null or empty to hide the line. Never a toast — it updates
        /// live while the player is out of band.
        /// </summary>
        public void SetCrushStatus(string status, bool isPressure)
        {
            if (crushText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                crushText.gameObject.SetActive(false);

            // Build #416 (Jesse): radiation-damage line, under
            // the crush line in the top-centre status stack
            // (crush is -268..-298, so -300..-330 clears it and
            // stays above the crosshair, whose top edge is at
            // -332). Shows only while radiation is damaging
            // the ship (EquipmentSystems writes it every frame).
            radiationText = CreateText(canvasObj.transform,
                "RadiationStatus", string.Empty, 22,
                new Color(1f, 0.45f, 0.10f, 1f),
                TextAnchor.MiddleCenter);
            RectTransform radiationRect = radiationText.rectTransform;
            radiationRect.anchorMin = new Vector2(0.5f, 1f);
            radiationRect.anchorMax = new Vector2(0.5f, 1f);
            radiationRect.anchoredPosition = new Vector2(0f, -300f);
            radiationRect.sizeDelta = new Vector2(900f, 30f);
            Outline radiationOutline =
                radiationText.gameObject.AddComponent<Outline>();
            radiationOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            radiationOutline.effectDistance = new Vector2(2f, -2f);
            radiationText.gameObject.SetActive(false);

            // Build #417 (Jesse: Void boss HP visible on screen
            // during the battle): persistent boss HP panel.
            // Build #426 (Jesse: boss HP bar up near the top):
            // moved from (0,-278) 540x52 mid-screen above the
            // crosshair to (-90,-62) 540x44 — directly under
            // the compass strip (compass y 668-708, panel top
            // 658: 10 px gap), shifted left of centre so the
            // panel (x 280-820) clears WORLD MAP (x 837-957)
            // by 17 px and the stats panel (ends x 262) by
            // 18 px; panel bottom 614 clears the HIDE BUTTONS /
            // HIDE LABELS / SONAR row (top 602) by 12 px and
            // the LOCK line (top 595) below. The objective /
            // toast text lines share this band and draw after
            // (on top of) the panel; both are transient in the
            // boss battle. Display-only: CreatePanel/CreateText
            // leave raycastTarget off, and the fill bar does
            // too. Hidden until UpdateBossHp finds a live boss.
            bossHpPanel = CreatePanel(canvasObj.transform,
                "BossHpPanel", PanelColor);
            RectTransform bossHpRect =
                bossHpPanel.GetComponent<RectTransform>();
            bossHpRect.anchorMin = new Vector2(0.5f, 1f);
            bossHpRect.anchorMax = new Vector2(0.5f, 1f);
            bossHpRect.pivot = new Vector2(0.5f, 1f);
            bossHpRect.anchoredPosition = new Vector2(-90f, -62f);
            bossHpRect.sizeDelta = new Vector2(540f, 44f);
            bossHpText = CreateText(bossHpPanel.transform,
                "BossHpText", string.Empty, 20,
                new Color(1f, 0.45f, 0.75f, 1f),
                TextAnchor.MiddleCenter);
            AnchorTextFull(bossHpText, 8f, -1f, -8f, -23f);
            Outline bossHpOutline =
                bossHpText.gameObject.AddComponent<Outline>();
            bossHpOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            bossHpOutline.effectDistance = new Vector2(2f, -2f);
            bossHpFill = CreateBar(bossHpPanel.transform,
                "BossHpBar", new Color(1f, 0.30f, 0.65f, 1f),
                18f, 4f);
            bossHpPanel.SetActive(false);
                return;
            }
            crushText.text = status;
            crushText.color = isPressure
                ? new Color(1f, 0.20f, 0.15f, 1f)
                : new Color(1f, 0.60f, 0.15f, 1f);
            crushText.gameObject.SetActive(true);
        }

        /// <summary>
        /// Build #416 (Jesse): the radiation-damage line at the
        /// top, written every frame by EquipmentSystems while
        /// gamma-zone / Ginoya supernova radiation is damaging
        /// the ship ("RADIATION DAMAGE — taking 6.0 HP/s",
        /// orange-red). Mirrors SetCrushStatus: pass null or
        /// empty to hide the line. Never a toast — it stays up
        /// for exactly as long as the damage does.
        /// </summary>
        public void SetRadiationStatus(string status)
        {
            if (radiationText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                radiationText.gameObject.SetActive(false);
                return;
            }
            if (radiationText.text != status)
            {
                radiationText.text = status;
            }
            radiationText.gameObject.SetActive(true);
        }

        /// <summary>
        /// Build #417 (Jesse: Void boss HP visible on screen
        /// during the battle): every frame, while the Void
        /// Dragon Boss is alive, show its current / max HP and
        /// percentage over a pink fill bar. Reads the live
        /// boss VehicleHealth directly (pools are zeroed on
        /// the boss, so Health is the whole 1,000,000 HP).
        /// Hidden the moment there is no live boss — defeated,
        /// destroyed, despawned on leaving, or never spawned.
        /// The garage deactivates the HUD canvas, so it never
        /// shows docked either.
        /// </summary>
        private void UpdateBossHp()
        {
            if (bossHpPanel == null)
            {
                return;
            }
            // v661 (Jesse): bar persisted on Stranger planet
            // after Khador-leaving Void Boss undefeated. Gate
            // on actually being in Void Boss space, not just
            // a live boss existing somewhere in the scene.
            bool inBossSpace = GameManager.CurrentWorld
                    == WorldId.VoidBoss
                && JumpGateSystem.IsInSpace;
            NpcAI boss = inBossSpace ? VoidBoss.LiveBoss : null;
            VehicleHealth health = boss != null
                ? boss.GetComponent<VehicleHealth>() : null;
            if (boss == null || VoidBoss.Defeated
                || health == null || health.Destroyed
                || health.Health <= 0f)
            {
                if (bossHpPanel.activeSelf)
                {
                    bossHpPanel.SetActive(false);
                }
                return;
            }
            float max = VoidBoss.BossMaxHealth;
            float current = Mathf.Clamp(health.Health, 0f, max);
            float fraction = max > 0f ? current / max : 0f;
            string label = "VOID DRAGON BOSS — "
                + Mathf.CeilToInt(current).ToString("N0")
                + " / " + Mathf.RoundToInt(max).ToString("N0")
                + " HP (" + Mathf.RoundToInt(fraction * 100f)
                + "%)";
            if (bossHpText.text != label)
            {
                bossHpText.text = label;
            }
            bossHpFill.fillAmount = fraction;
            if (!bossHpPanel.activeSelf)
            {
                bossHpPanel.SetActive(true);
            }
        }

        /// <summary>
        /// 2026-11-29 (Jesse): the altimeter line, written every
        /// frame by VehicleController while flying ("ALT — 127 m",
        /// white). Mirrors SetDiveStatus: pass null or empty to hide
        /// the line. Never a toast — it updates live while the player
        /// is in the air.
        /// </summary>
        public void SetAltitudeStatus(string status)
        {
            if (altText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                altText.gameObject.SetActive(false);
                return;
            }
            altText.text = status;
            altText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 2026-11-30 (Jesse): the target-distance gauge, written
        /// every frame by TargetLockSystem while a target is locked
        /// ("TARGET — Dusthaven 1,240 m", metres to the locked NPC
        /// or station). Mirrors SetAltitudeStatus: pass null or
        /// empty to hide the line. Never a toast — it updates live
        /// while the lock holds.
        /// </summary>
        public void SetTargetStatus(string status)
        {
            if (targetText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                targetText.gameObject.SetActive(false);
                return;
            }
            targetText.text = status;
            targetText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 2026-12-08 (build #275, Jesse): the hooked-fish distance,
        /// written every frame by OceanFishing while a harpoon hunt
        /// is running ("FISH — Anglerfish 87 m", metres to the hooked
        /// fish, same "N0" + " m" format as the target-distance gauge).
        /// Mirrors SetTargetStatus: pass null or empty to hide the line.
        /// Never a toast — it updates live while the hunt runs.
        /// </summary>
        public void SetHuntStatus(string status)
        {
            if (huntText == null)
            {
                return;
            }
            if (string.IsNullOrEmpty(status))
            {
                huntText.gameObject.SetActive(false);
                return;
            }
            huntText.text = status;
            huntText.gameObject.SetActive(true);
        }

        /// <summary>
        /// §10 API. Objective line (tracked mission + distance). Written by
        /// ObjectiveMarker; MissionManager does not write it directly.
        /// </summary>
        public void SetObjective(string objective)
        {
            if (objectiveText == null)
            {
                return;
            }
            objectiveText.text = objective ?? string.Empty;
            objectiveText.gameObject.SetActive(!string.IsNullOrEmpty(objective));
        }

        /// <summary>§10 API. Red damage-flash vignette.</summary>
        public void DamageFlash()
        {
            flashAlpha = 0.55f;
            if (flashImage != null)
            {
                Color c = flashImage.color;
                c.a = flashAlpha;
                flashImage.color = c;
            }
        }

        // ---------- extras for other workers ----------

        /// <summary>Rebuilds the 3 tracker rows from MissionManager.ActiveMissions.</summary>
        public void RefreshTracker()
        {
            if (trackerRows[0] == null)
            {
                return;
            }
            MissionManager manager = MissionManager.Instance;
            for (int i = 0; i < 3; i++)
            {
                if (manager != null && i < manager.ActiveMissions.Count)
                {
                    MissionInstance mission = manager.ActiveMissions[i];
                    trackerRows[i].SetActive(true);
                    // 2026-12-02 (Jesse): HIDE BUTTONS — the ✕ hides
                    // with the rest of the buttons even if this HUD
                    // was built after the toggle was applied (Awake
                    // order is undefined, so this refresh is the
                    // backstop for MobileControls' direct call).
                    trackerAbandonButtons[i].gameObject.SetActive(!MobileControls.ButtonsHidden);
                    // 2026-12-02 (build 32): the tracked mission
                    // reads "▶" — the player can see which mission
                    // the diamond, the objective line, the compass
                    // tick and AUTO are following.
                    bool isTracked = manager.TrackedMission != null
                        && manager.TrackedMission.id == mission.id;
                    trackerTexts[i].text = (isTracked ? "▶ " : "")
                        + (mission.isStory ? "★ " : "")
                        + mission.ProgressText();
                    MissionInstance captured = mission;
                    trackerAbandonButtons[i].onClick.RemoveAllListeners();
                    trackerAbandonButtons[i].onClick.AddListener(
                        delegate { manager.AbandonMission(captured.id); });
                }
                else
                {
                    trackerRows[i].SetActive(false);
                }
            }
        }

        /// <summary>
        /// 2026-12-02 (build 32, Jesse): tap a tracker row in
        /// gameplay — track that mission AND travel to its target
        /// (same as the hangar board row). The Abandon ✕ keeps
        /// working on its own button, never covered by the tap
        /// zone. A row whose mission completed since the panel
        /// was built is a no-op (the row hides on the next
        /// RefreshTracker).
        /// </summary>
        private void OnTrackerRowTapped(int rowIndex)
        {
            MissionManager manager = MissionManager.Instance;
            if (manager == null || rowIndex < 0
                || rowIndex >= manager.ActiveMissions.Count)
            {
                return;
            }
            MissionInstance mission = manager.ActiveMissions[rowIndex];
            manager.SetTrackedMission(mission);
            TargetLockSystem lockSystem = TargetLockSystem.Instance;
            if (lockSystem == null)
            {
                ShowMessage("AUTOPILOT UNAVAILABLE", 1.5f);
                return;
            }
            lockSystem.EngageMission(mission);
        }

        /// <summary>Called by MobileControls MISSIONS button.</summary>
        public void ToggleTrackerPanel()
        {
            SetTrackerExpanded(!trackerExpanded);
        }

        public void SetTrackerExpanded(bool expanded)
        {
            trackerExpanded = expanded;
            if (trackerPanel != null)
            {
                trackerPanel.SetActive(expanded);
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): HIDE BUTTONS toggle — the tracker
        /// panel's Abandon ✕ buttons are buttons, so they hide with
        /// the rest of the gameplay buttons; the panel text stays
        /// readable. Called from MobileControls. Rows with no mission
        /// stay hidden via their row GameObject either way.
        /// </summary>
        public void SetTrackerButtonsVisible(bool visible)
        {
            if (trackerAbandonButtons == null)
            {
                return;
            }
            for (int i = 0; i < trackerAbandonButtons.Length; i++)
            {
                if (trackerAbandonButtons[i] != null)
                {
                    trackerAbandonButtons[i].gameObject.SetActive(visible);
                }
            }
        }

        public bool IsTrackerExpanded { get { return trackerExpanded; } }

        /// <summary>Called by GarageZone (W1) when the player enters/leaves a garage zone.</summary>
        public void ShowGaragePrompt(bool show)
        {
            if (garagePromptText != null)
            {
                garagePromptText.gameObject.SetActive(show);
            }
        }

        /// <summary>Called by WorldBounds (W1) past |x|,|z| 950.</summary>
        public void ShowBoundsWarning(bool show)
        {
            if (boundsText != null)
            {
                boundsText.gameObject.SetActive(show);
            }
        }

        /// <summary>§7: vehicle destroyed panel. Hide via HideVehicleDestroyed() on respawn.</summary>
        public void ShowVehicleDestroyed()
        {
            if (destroyedPanel != null)
            {
                destroyedPanel.SetActive(true);
            }
        }

        public void HideVehicleDestroyed()
        {
            if (destroyedPanel != null)
            {
                destroyedPanel.SetActive(false);
            }
        }

        /// <summary>Hide the whole HUD (main menu) / show it again.</summary>
        public void SetHUDVisible(bool visible)
        {
            if (canvasObj != null)
            {
                canvasObj.SetActive(visible);
            }
        }

        public bool IsHUDVisible
        {
            get { return canvasObj != null && canvasObj.activeSelf; }
        }

        // ---------- per-frame readouts ----------

        /// <summary>Build #126 (Jesse): the speedometer's true
        /// speed — the vehicle's actual displacement magnitude over
        /// the time since the last readout, in m/s. 3D: climb,
        /// dive, hill-jump vertical and dodge / maneuver lateral
        /// displacement are all real movement, so they count. A
        /// teleport (jump gate, respawn, moon wrap) displaces
        /// thousands of metres in one frame; a reading over
        /// TeleportSpeedGuard is held at the last good value for
        /// that one frame instead of flashing a huge number. The
        /// first call only arms the measurement and returns 0.
        /// RefreshReadouts runs every 0.2 s, so the number updates
        /// 5 times a second — the average speed over the last
        /// 0.2 s, which is what a speedometer shows.</summary>
        private float MeasureTrueSpeed(VehicleController vehicle)
        {
            float now = Time.time;
            Vector3 pos = vehicle.transform.position;
            if (!speedMeasureReady)
            {
                lastSpeedPos = pos;
                lastSpeedTime = now;
                lastTrueSpeed = 0f;
                speedMeasureReady = true;
                return 0f;
            }
            float dt = now - lastSpeedTime;
            if (dt <= 0.0001f)
            {
                return lastTrueSpeed;
            }
            float measured = (pos - lastSpeedPos).magnitude / dt;
            lastSpeedPos = pos;
            lastSpeedTime = now;
            if (measured > TeleportSpeedGuard)
            {
                return lastTrueSpeed;
            }
            lastTrueSpeed = measured;
            return measured;
        }

        private void RefreshReadouts()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }

            // 2026-12-05 (build #163, Jesse — correction of #156):
            // the #156 speed gate is gone — the speedometer always
            // shows now. The speed measurement (MeasureTrueSpeed)
            // is untouched; only the visibility gate is removed.

            if (creditsText != null)
            {
                creditsText.text = gameManager.Credits + " cr";
            }
            if (repText != null)
            {
                repText.text = "Rep " + gameManager.Reputation;
            }

            EconomyManager economy = EconomyManager.Instance;
            if (cargoText != null && economy != null)
            {
                cargoText.text = "Cargo " + economy.CargoUsed + "/" + economy.CargoCapacity;
            }

            VehicleController vehicle = gameManager.PlayerVehicle;
            if (vehicle == null)
            {
                // 2026-12-05 (build #126): no vehicle — show 0
                // instead of leaving the last speed frozen on
                // screen (the old code returned here without
                // touching the text).
                if (speedText != null)
                {
                    speedText.text = "0 m/s";
                }
                return;
            }
            if (speedText != null)
            {
                // 2026-12-05 (build #126): true speed in m/s, the
                // game's own unit — measured displacement, so it
                // is right in every mode (drive / fly / dive /
                // space) and both worlds; the old Speed * 3.6
                // km/h was the commanded along-path scalar and
                // under-read jumps, dodges and maneuver slides.
                int ms = Mathf.RoundToInt(MeasureTrueSpeed(vehicle));
                speedText.text = ms + " m/s";
            }
            if (vehicle.Health > maxHpObserved)
            {
                maxHpObserved = vehicle.Health;
            }
            // 2026-11-29: hull integrity, GoF2-style — the bar's full
            // scale is the vehicle's TRUE max health (Data.MaxHealth,
            // armor upgrades baked in), so it reads correctly from the
            // first second of play; the observed-max is only a fallback
            // if Data is ever null. Numbers + color follow the bar.
            float maxHull = (vehicle.Data != null && vehicle.Data.MaxHealth > 0f)
                ? vehicle.Data.MaxHealth
                : Mathf.Max(maxHpObserved, vehicle.Health);
            float hullFrac = maxHull > 0f
                ? Mathf.Clamp01(vehicle.Health / maxHull) : 1f;
            if (hullFill != null)
            {
                hullFill.fillAmount = hullFrac;
                hullFill.color = HullColorFor(hullFrac);
            }
            if (hullValueText != null)
            {
                hullValueText.text = Mathf.RoundToInt(vehicle.Health)
                    + " / " + Mathf.RoundToInt(maxHull);
            }
            // 2026-11-30 (item 10): shield pool, same panel, above
            // the hull — the bar the player watches drain first.
            // Hidden entirely when no shield is fitted.
            VehicleHealth playerHealth = vehicle.GetComponent<VehicleHealth>();
            float shieldMax = playerHealth != null ? playerHealth.ShieldPoolMax : 0f;
            float shieldCur = playerHealth != null ? playerHealth.ShieldPool : 0f;
            bool hasShield = shieldMax > 0f;
            // Build #449 (Jesse): armour pool, between shield and
            // hull — destroyed after the shield, before the hull.
            float armourMax = playerHealth != null ? playerHealth.ArmourPoolMax : 0f;
            float armourCur = playerHealth != null ? playerHealth.ArmourPool : 0f;
            bool hasArmour = armourMax > 0f;
            if (armourFill != null)
            {
                armourFill.transform.parent.gameObject.SetActive(hasArmour);
            }
            if (armourLabelText != null)
            {
                armourLabelText.gameObject.SetActive(hasArmour);
            }
            if (armourValueText != null)
            {
                armourValueText.gameObject.SetActive(hasArmour);
            }
            if (hasArmour)
            {
                if (armourFill != null)
                {
                    armourFill.fillAmount = Mathf.Clamp01(armourCur / armourMax);
                }
                if (armourValueText != null)
                {
                    armourValueText.text = Mathf.RoundToInt(armourCur)
                        + " / " + Mathf.RoundToInt(armourMax);
                }
            }
            if (shieldFill != null)
            {
                shieldFill.transform.parent.gameObject.SetActive(hasShield);
            }
            if (shieldLabelText != null)
            {
                shieldLabelText.gameObject.SetActive(hasShield);
            }
            if (shieldValueText != null)
            {
                shieldValueText.gameObject.SetActive(hasShield);
            }
            // 2026-12-02 (Jesse): compact drive panel — with no
            // shield the SHIELD section is 42 px of blank panel, so
            // the panel shrinks and the HULL row moves up (same 4 px
            // gaps throughout). Only re-lays out when the fitted
            // state changes.
            if (hasShield != drivePanelHasShield
                || hasArmour != drivePanelHasArmour)
            {
                drivePanelHasShield = hasShield;
                drivePanelHasArmour = hasArmour;
                ApplyDrivePanelLayout(hasShield, hasArmour);
            }
            if (hasShield)
            {
                if (shieldFill != null)
                {
                    shieldFill.fillAmount = Mathf.Clamp01(shieldCur / shieldMax);
                }
                if (shieldValueText != null)
                {
                    shieldValueText.text = Mathf.RoundToInt(shieldCur)
                        + " / " + Mathf.RoundToInt(shieldMax);
                }
            }
        }

        /// <summary>
        /// 2026-12-02 (Jesse): drive-panel height follows the
        /// fitted shield — 148 px with a shield, 106 px without
        /// (the SHIELD text + bar are 42 px). The bars are anchored
        /// to the panel bottom so they never move; only the HULL
        /// label / value (top-anchored) move up 42 px, keeping the
        /// same 4 px gaps: speed 4-34, HULL text 42-64, hull bar
        /// 68-84, fuel 88-102. The garage prompt rides with the
        /// panel top (178 full, 136 compact).
        /// </summary>
        private void ApplyDrivePanelLayout(bool hasShield, bool hasArmour)
        {
            // Build #449 (Jesse): SHIELD / ARMOUR / HULL rows in
            // damage order. Each fitted pool adds its 42 px
            // section; the panel hugs its content as before.
            int pools = (hasShield ? 1 : 0) + (hasArmour ? 1 : 0);
            float height = 88f + 42f * pools;
            if (drivePanelRect != null)
            {
                drivePanelRect.sizeDelta = new Vector2(340f, height);
            }
            // Hull text sits below the pool sections.
            float hullTop = -42f - 42f * pools;
            float hullBottom = hullTop - 22f;
            if (hullLabelText != null)
            {
                AnchorTextFull(hullLabelText, 12f, hullTop, -180f, hullBottom);
            }
            if (hullValueText != null)
            {
                AnchorTextFull(hullValueText, 180f, hullTop, -12f, hullBottom);
            }
            // Pool rows, top first: shield, then armour. Text
            // 22 px, bar 16 px, 4 px gaps (the shield row's
            // original geometry, repeated per pool).
            int row = 0;
            if (hasShield)
            {
                LayoutPoolRow(shieldLabelText, shieldValueText, shieldFill, row);
                row++;
            }
            if (hasArmour)
            {
                LayoutPoolRow(armourLabelText, armourValueText, armourFill, row);
                row++;
            }
            if (garagePromptRect != null)
            {
                garagePromptRect.anchoredPosition =
                    new Vector2(0f, 118f + 42f * pools);
            }
        }

        private void LayoutPoolRow(Text label, Text value, Image fill, int row)
        {
            float textTop = -38f - 42f * row;
            if (label != null)
            {
                AnchorTextFull(label, 12f, textTop, -180f, textTop - 22f);
            }
            if (value != null)
            {
                AnchorTextFull(value, 180f, textTop, -12f, textTop - 22f);
            }
            if (fill != null)
            {
                // Bar is bottom-anchored; its distance from the
                // panel bottom depends on the rows below it, so
                // anchor it from the top instead via offsets on a
                // top-anchored rect (same 12 px side margins).
                RectTransform barRect =
                    fill.transform.parent.GetComponent<RectTransform>();
                barRect.anchorMin = new Vector2(0f, 1f);
                barRect.anchorMax = new Vector2(1f, 1f);
                barRect.offsetMin = new Vector2(12f, textTop - 42f);
                barRect.offsetMax = new Vector2(-12f, textTop - 26f);
            }
        }

        /// <summary>
        /// 2026-11-29: GoF2-style hull color — green above half, yellow
        /// down to a quarter, red below that.
        /// </summary>
        private static Color HullColorFor(float frac)
        {
            if (frac > 0.5f)
            {
                return HpColor;
            }
            if (frac > 0.25f)
            {
                return HullYellowColor;
            }
            return HullRedColor;
        }

        private void UpdateCompass()
        {
            if (compassPanelRect == null)
            {
                return;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                compassPanelRect.gameObject.SetActive(false);
                return;
            }
            compassPanelRect.gameObject.SetActive(true);

            Transform playerTransform = gameManager.PlayerVehicle.transform;
            Vector3 forward = playerTransform.forward;
            // Heading: 0 = +Z (north, Rustport), 90 = +X (east).
            float heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            PlaceCompassLabel(compassNorth, 0f, heading);
            PlaceCompassLabel(compassEast, 90f, heading);
            PlaceCompassLabel(compassSouth, 180f, heading);
            PlaceCompassLabel(compassWest, 270f, heading);

            if (ObjectiveMarker.IsCreated && ObjectiveMarker.Instance.HasObjective)
            {
                Vector3 playerPos = playerTransform.position;
                Vector3 target = ObjectiveMarker.Instance.CurrentObjectivePosition;
                float bearing = Mathf.Atan2(target.x - playerPos.x, target.z - playerPos.z)
                    * Mathf.Rad2Deg;
                PlaceCompassLabel(compassObjective, bearing, heading);
                compassObjective.gameObject.SetActive(true);
            }
            else if (compassObjective != null)
            {
                compassObjective.gameObject.SetActive(false);
            }
        }

        private void PlaceCompassLabel(Text label, float cardinalHeading, float heading)
        {
            if (label == null)
            {
                return;
            }
            float relative = Mathf.DeltaAngle(heading, cardinalHeading);
            if (Mathf.Abs(relative) > CompassVisibleDegrees)
            {
                label.gameObject.SetActive(false);
                return;
            }
            label.gameObject.SetActive(true);
            RectTransform rect = label.rectTransform;
            rect.anchoredPosition = new Vector2(
                relative / CompassVisibleDegrees * CompassHalfWidth, 0f);
        }

        // ---------- code-built UI (legacy UnityEngine.UI only) ----------

        private void BuildUI()
        {
            canvasObj = new GameObject("HUDCanvas");
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            hudCanvas = canvas;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // 2026-12-05 (build #130): the radar scope builds its
            // panel on this canvas NOW — early sibling, so the
            // station markers, toasts and other HUD text draw above
            // it. RadarScope updates itself; HUD owns nothing else
            // about it.
            RadarScope.EnsureExists();

            // Damage-flash vignette (fullscreen, never intercepts touches).
            GameObject flashObj = new GameObject("DamageFlash");
            flashObj.transform.SetParent(canvasObj.transform, false);
            flashImage = flashObj.AddComponent<Image>();
            flashImage.color = new Color(1f, 0.1f, 0.1f, 0f);
            flashImage.raycastTarget = false;
            RectTransform flashRect = flashObj.GetComponent<RectTransform>();
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = Vector2.zero;
            flashRect.offsetMax = Vector2.zero;

            // Crosshair (centre) — 2026-11-30 (Jesse): the gun fires
            // along the camera-centre ray (VehicleWeapon.FireShot:
            // cam.ViewportPointToRay(0.5, 0.5)), so the crosshair sits
            // at screen centre. The old "+" was a thin white glyph at
            // 36 pt with no outline — unreadable against bright sky /
            // desert — so it is bigger now with a black outline, and
            // turns red while an NPC is locked (see UpdateCrosshair).
            crosshairText = CreateText(canvasObj.transform, "Crosshair", "+", 48,
                CrosshairColor, TextAnchor.MiddleCenter);
            Outline crossOutline = crosshairText.gameObject.AddComponent<Outline>();
            crossOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            crossOutline.effectDistance = new Vector2(2f, -2f);
            RectTransform crossRect = crosshairText.rectTransform;
            crossRect.anchorMin = new Vector2(0.5f, 0.5f);
            crossRect.anchorMax = new Vector2(0.5f, 0.5f);
            crossRect.sizeDelta = new Vector2(56f, 56f);
            crosshairRect = crossRect;

            // Build #403 sight lock-on reticle (hidden until a
            // dwell is building; see UpdateSightLockReticle).
            Color sightColor = new Color(1f, 0.85f, 0.15f, 1f);
            for (int i = 0; i < sightLockBrackets.Length; i++)
            {
                Text bracket = CreateText(canvasObj.transform,
                    "SightLockBracket" + i, "[", 40, sightColor,
                    TextAnchor.MiddleCenter);
                bracket.raycastTarget = false;
                Outline bracketOutline =
                    bracket.gameObject.AddComponent<Outline>();
                bracketOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
                bracketOutline.effectDistance = new Vector2(2f, -2f);
                RectTransform bracketRect = bracket.rectTransform;
                bracketRect.anchorMin = new Vector2(0.5f, 0.5f);
                bracketRect.anchorMax = new Vector2(0.5f, 0.5f);
                bracketRect.sizeDelta = new Vector2(44f, 44f);
                bracket.gameObject.SetActive(false);
                sightLockBrackets[i] = bracket;
            }
            sightLockPercentText = CreateText(canvasObj.transform,
                "SightLockPercent", "LOCKING 0%", 20, sightColor,
                TextAnchor.MiddleCenter);
            sightLockPercentText.raycastTarget = false;
            Outline percentOutline =
                sightLockPercentText.gameObject.AddComponent<Outline>();
            percentOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            percentOutline.effectDistance = new Vector2(2f, -2f);
            RectTransform percentRect = sightLockPercentText.rectTransform;
            percentRect.anchorMin = new Vector2(0.5f, 0.5f);
            percentRect.anchorMax = new Vector2(0.5f, 0.5f);
            percentRect.sizeDelta = new Vector2(220f, 28f);
            sightLockPercentText.gameObject.SetActive(false);

            // Top-left: credits / reputation / cargo.
            GameObject statsPanel = CreatePanel(canvasObj.transform, "StatsPanel", PanelColor);
            RectTransform statsRect = statsPanel.GetComponent<RectTransform>();
            statsRect.anchorMin = new Vector2(0f, 1f);
            statsRect.anchorMax = new Vector2(0f, 1f);
            statsRect.offsetMin = new Vector2(12f, -108f);
            statsRect.offsetMax = new Vector2(262f, -12f);
            creditsText = CreateText(statsPanel.transform, "Credits", "0 cr", 24,
                AccentColor, TextAnchor.MiddleLeft);
            AnchorTextFull(creditsText, 8f, -8f, -8f, -62f);
            repText = CreateText(statsPanel.transform, "Rep", "Rep 10", 20,
                TextColor, TextAnchor.MiddleLeft);
            AnchorTextFull(repText, 8f, -38f, -8f, -66f);
            cargoText = CreateText(statsPanel.transform, "Cargo", "Cargo 0/6", 20,
                TextColor, TextAnchor.MiddleLeft);
            AnchorTextFull(cargoText, 8f, -66f, -8f, -92f);

            // Top-centre: compass strip.
            GameObject compassObj = CreatePanel(canvasObj.transform, "Compass", PanelColor);
            compassPanelRect = compassObj.GetComponent<RectTransform>();
            compassPanelRect.anchorMin = new Vector2(0.5f, 1f);
            compassPanelRect.anchorMax = new Vector2(0.5f, 1f);
            compassPanelRect.pivot = new Vector2(0.5f, 1f);
            compassPanelRect.anchoredPosition = new Vector2(0f, -12f);
            compassPanelRect.sizeDelta = new Vector2(420f, 40f);
            compassNorth = CreateCompassLabel(compassObj.transform, "N");
            compassEast = CreateCompassLabel(compassObj.transform, "E");
            compassSouth = CreateCompassLabel(compassObj.transform, "S");
            compassWest = CreateCompassLabel(compassObj.transform, "W");
            compassObjective = CreateCompassLabel(compassObj.transform, "◆");
            compassObjective.color = AccentColor;
            compassObjective.fontSize = 26;

            // Objective line under the compass.
            objectiveText = CreateText(canvasObj.transform, "Objective", string.Empty, 20,
                AccentColor, TextAnchor.MiddleCenter);
            RectTransform objectiveRect = objectiveText.rectTransform;
            objectiveRect.anchorMin = new Vector2(0.5f, 1f);
            objectiveRect.anchorMax = new Vector2(0.5f, 1f);
            objectiveRect.anchoredPosition = new Vector2(0f, -72f);
            objectiveRect.sizeDelta = new Vector2(700f, 28f);
            // 2026-12-10 (build #330 — Jesse: TARGET/LOCKED text
            // unreadable on bright white terrain): the floating
            // top-centre status labels get the same black outline
            // as the toast/crosshair, so they stay readable on any
            // background — snow, white sand, bright sky. Same text,
            // same colours, just the outline behind it.
            Outline objectiveOutline = objectiveText.gameObject.AddComponent<Outline>();
            objectiveOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            objectiveOutline.effectDistance = new Vector2(2f, -2f);
            objectiveText.gameObject.SetActive(false);

            // Toasts under the objective line.
            toastText = CreateText(canvasObj.transform, "Toast", string.Empty, 22,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform toastRect = toastText.rectTransform;
            toastRect.anchorMin = new Vector2(0.5f, 1f);
            toastRect.anchorMax = new Vector2(0.5f, 1f);
            toastRect.anchoredPosition = new Vector2(0f, -104f);
            // 2026-12-04 (build 109): the build-failure toast is a
            // long message (~180 chars) — the old 800x30 rect wrapped
            // it and clipped every line after the first, so the
            // exception detail was never readable, and the MISSIONS
            // tracker panel + HIDE/SHOW pills (later siblings) drew
            // over the rest. 1200 wide x 64 tall holds two wrapped
            // lines; vertical overflow lets a third line draw rather
            // than clip. A dark outline keeps the near-white text
            // readable over the bright sky as well as over dark panels.
            // Position (-104) is unchanged, so no layout-script impact.
            toastRect.sizeDelta = new Vector2(1200f, 64f);
            toastText.verticalOverflow = VerticalWrapMode.Overflow;
            Outline toastOutline = toastText.gameObject.AddComponent<Outline>();
            toastOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            toastOutline.effectDistance = new Vector2(2f, -2f);
            toastText.gameObject.SetActive(false);

            // 2026-11-29: missile lock status, under the toast line
            // (compass bottom is -52, objective -72..-100, toast
            // -104..-134, so -140..-170 clears them all).
            lockText = CreateText(canvasObj.transform, "LockStatus", string.Empty, 20,
                new Color(1f, 0.85f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform lockRect = lockText.rectTransform;
            lockRect.anchorMin = new Vector2(0.5f, 1f);
            lockRect.anchorMax = new Vector2(0.5f, 1f);
            lockRect.anchoredPosition = new Vector2(0f, -140f);
            lockRect.sizeDelta = new Vector2(800f, 30f);
            Outline lockOutline = lockText.gameObject.AddComponent<Outline>();
            lockOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            lockOutline.effectDistance = new Vector2(2f, -2f);
            lockText.gameObject.SetActive(false);

            // 2026-11-29: dive depth line, under the lock line
            // (lock is -140..-170, so -172..-202 clears it).
            diveText = CreateText(canvasObj.transform, "DiveStatus", string.Empty, 20,
                new Color(0.35f, 0.80f, 1f, 1f), TextAnchor.MiddleCenter);
            RectTransform diveRect = diveText.rectTransform;
            diveRect.anchorMin = new Vector2(0.5f, 1f);
            diveRect.anchorMax = new Vector2(0.5f, 1f);
            diveRect.anchoredPosition = new Vector2(0f, -172f);
            diveRect.sizeDelta = new Vector2(800f, 30f);
            Outline diveOutline = diveText.gameObject.AddComponent<Outline>();
            diveOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            diveOutline.effectDistance = new Vector2(2f, -2f);
            diveText.gameObject.SetActive(false);

            // 2026-11-29 (Jesse): altimeter line, under the dive line
            // (dive is -172..-202, so -204..-234 clears it). Shows
            // only while flying; the dive line takes over under water.
            altText = CreateText(canvasObj.transform, "AltitudeStatus", string.Empty, 20,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform altRect = altText.rectTransform;
            altRect.anchorMin = new Vector2(0.5f, 1f);
            altRect.anchorMax = new Vector2(0.5f, 1f);
            altRect.anchoredPosition = new Vector2(0f, -204f);
            altRect.sizeDelta = new Vector2(800f, 30f);
            Outline altOutline = altText.gameObject.AddComponent<Outline>();
            altOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            altOutline.effectDistance = new Vector2(2f, -2f);
            altText.gameObject.SetActive(false);

            // 2026-11-30 (Jesse): target-distance gauge, under the
            // altimeter line (alt is -204..-234, so -236..-266
            // clears it). Shows only while a target is locked.
            targetText = CreateText(canvasObj.transform, "TargetStatus", string.Empty, 20,
                new Color(1f, 0.72f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform targetRect = targetText.rectTransform;
            targetRect.anchorMin = new Vector2(0.5f, 1f);
            targetRect.anchorMax = new Vector2(0.5f, 1f);
            targetRect.anchoredPosition = new Vector2(0f, -236f);
            targetRect.sizeDelta = new Vector2(800f, 30f);
            Outline targetOutline = targetText.gameObject.AddComponent<Outline>();
            targetOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            targetOutline.effectDistance = new Vector2(2f, -2f);
            targetText.gameObject.SetActive(false);

            // 2026-11-30 (Jesse): crush-depth warning line, under the
            // target line (target is -236..-266, so -268..-298 clears
            // it). Shows only while diving outside the safe depth band.
            crushText = CreateText(canvasObj.transform, "CrushStatus", string.Empty, 20,
                new Color(1f, 0.20f, 0.15f, 1f), TextAnchor.MiddleCenter);
            RectTransform crushRect = crushText.rectTransform;
            crushRect.anchorMin = new Vector2(0.5f, 1f);
            crushRect.anchorMax = new Vector2(0.5f, 1f);
            crushRect.anchoredPosition = new Vector2(0f, -268f);
            crushRect.sizeDelta = new Vector2(800f, 30f);
            Outline crushOutline = crushText.gameObject.AddComponent<Outline>();
            crushOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            crushOutline.effectDistance = new Vector2(2f, -2f);
            crushText.gameObject.SetActive(false);

            // 2026-12-08 (build #275, Jesse): hooked-fish distance,
            // written every frame by OceanFishing while a harpoon
            // hunt runs ("FISH — Anglerfish 87 m"). Slot: the free
            // centre band under the RightStick and above the garage
            // prompt — top -480..-510 (y 210..240 from the bottom),
            // 320 wide (x 480..800). It clears the GoF3 RightStick
            // (540..660, 290..410) by 50 px, the garage prompt
            // (340..940, 163..193) by 17 px, the drive panel top
            // (160) by 50 px, the target panel bottom (312) by
            // 72 px, the crosshair bottom (332) by 92 px, the sonar
            // panel (ends x 460) by 20 px and TASK (starts x 908)
            // by 108 px. It overlaps the AIR / GROUND / SPACE
            // radial row-2 rects (cy 250) — those are modal and
            // UpdateManeuverButtons forces every radial closed on
            // a mode change, so they are never open while diving
            // (the only time a hunt runs); the WATER radials, the
            // only ones openable while diving, sit at cy 430, 150 px
            // clear. Longest string ("FISH — Goliath shrimp 150 m")
            // is 267 px at 20 pt, so 320 holds it. Colour is the
            // harpoon-beam pale blue.
            huntText = CreateText(canvasObj.transform, "HuntStatus", string.Empty, 20,
                new Color(0.6f, 0.9f, 1f, 1f), TextAnchor.MiddleCenter);
            RectTransform huntRect = huntText.rectTransform;
            huntRect.anchorMin = new Vector2(0.5f, 1f);
            huntRect.anchorMax = new Vector2(0.5f, 1f);
            huntRect.anchoredPosition = new Vector2(0f, -480f);
            huntRect.sizeDelta = new Vector2(320f, 30f);
            Outline huntOutline = huntText.gameObject.AddComponent<Outline>();
            huntOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            huntOutline.effectDistance = new Vector2(2f, -2f);
            huntText.gameObject.SetActive(false);

            // World-bounds warning, centre screen.
            boundsText = CreateText(canvasObj.transform, "BoundsWarning",
                "Turn back — edge of the Dustlands", 24,
                new Color(1f, 0.4f, 0.3f, 1f), TextAnchor.MiddleCenter);
            RectTransform boundsRect = boundsText.rectTransform;
            boundsRect.anchorMin = new Vector2(0.5f, 0.5f);
            boundsRect.anchorMax = new Vector2(0.5f, 0.5f);
            boundsRect.anchoredPosition = new Vector2(0f, 120f);
            boundsRect.sizeDelta = new Vector2(700f, 32f);
            boundsText.gameObject.SetActive(false);

            // Top-right: mission tracker (below the touch PAUSE button).
            // 2026-12-01 (Jesse): widened 360 -> 440 — the longest
            // delivery title ("Deliver 25 K'mirkk Toad Mutagen  0/25",
            // ~305 px at 18 pt) wrapped and clipped in the 276 px
            // text column. The 440 panel leaves a 356 px column.
            // It stays clear of everything beside it: FREEZE /
            // PAUSE sit above it (panel top 84, buttons end at 80),
            // the speed slider is at a different height (panel
            // bottom 468, slider top 360), and TURRET's top edge
            // (463) keeps its 5 px gap under the panel's bottom.
            // Build #439 (Jesse: autopilot above FLY): the panel
            // shifts 108 px left (right edge 1268 -> 1160) so the
            // AUTO button at (1212,520) sits 10 px clear of it
            // above FLY, covering no mission row or Abandon
            // button. Width/height/text column unchanged; left
            // edge 720 stays clear of SONAR (right edge 664.6)
            // and the stunt radial options (right edge 697).
            trackerPanel = CreatePanel(canvasObj.transform, "TrackerPanel", PanelColor);
            RectTransform trackerRect = trackerPanel.GetComponent<RectTransform>();
            trackerRect.anchorMin = new Vector2(1f, 1f);
            trackerRect.anchorMax = new Vector2(1f, 1f);
            trackerRect.pivot = new Vector2(1f, 1f);
            trackerRect.anchoredPosition = new Vector2(-120f, -84f);
            trackerRect.sizeDelta = new Vector2(440f, 168f);
            Text trackerTitle = CreateText(trackerPanel.transform, "TrackerTitle",
                "MISSIONS", 18, AccentColor, TextAnchor.MiddleLeft);
            AnchorTextFull(trackerTitle, 10f, -6f, -10f, -30f);
            for (int i = 0; i < 3; i++)
            {
                GameObject row = new GameObject("TrackerRow" + i);
                row.transform.SetParent(trackerPanel.transform, false);
                RectTransform rowRect = row.AddComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.offsetMin = new Vector2(10f, -68f - i * 42f);
                rowRect.offsetMax = new Vector2(-10f, -32f - i * 42f);
                trackerRows[i] = row;

                trackerTexts[i] = CreateText(row.transform, "RowText", string.Empty, 18,
                    TextColor, TextAnchor.MiddleLeft);
                RectTransform textRect = trackerTexts[i].rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = new Vector2(1f, 1f);
                textRect.offsetMin = new Vector2(0f, 0f);
                textRect.offsetMax = new Vector2(-64f, 0f);

                trackerAbandonButtons[i] = CreateSmallButton(row.transform, "Abandon", "✕");
                RectTransform buttonRect =
                    trackerAbandonButtons[i].GetComponent<RectTransform>();
                buttonRect.anchorMin = new Vector2(1f, 0f);
                buttonRect.anchorMax = new Vector2(1f, 1f);
                buttonRect.offsetMin = new Vector2(-56f, 2f);
                buttonRect.offsetMax = new Vector2(-2f, -2f);
                // 2026-12-02 (build 32, Jesse): the row is
                // tappable — tap to track that mission AND travel
                // to its target (same as the hangar board row).
                // The tap zone covers ONLY the text area (right
                // edge 64 px from the row's right edge, the same
                // inset the text uses), so it never covers the
                // Abandon ✕ (x -56..-2). Same pointer-down/up
                // within 24 px pattern as the mission board rows.
                GameObject tapZone = new GameObject("RowTap");
                tapZone.transform.SetParent(row.transform, false);
                RectTransform tapRect = tapZone.AddComponent<RectTransform>();
                tapRect.anchorMin = Vector2.zero;
                tapRect.anchorMax = Vector2.one;
                tapRect.offsetMin = Vector2.zero;
                tapRect.offsetMax = new Vector2(-64f, 0f);
                Image tapImage = tapZone.AddComponent<Image>();
                tapImage.color = new Color(0f, 0f, 0f, 0f);
                tapImage.raycastTarget = true;
                int capturedRow = i;
                TrackerRowTapHandler tapHandler = tapZone.AddComponent<TrackerRowTapHandler>();
                tapHandler.onTap = delegate { OnTrackerRowTapped(capturedRow); };
                row.SetActive(false);
            }
            // The panel opens in its expanded/collapsed state;
            // RefreshTracker never touches panel visibility, so
            // this plus SetTrackerExpanded are the only paths
            // that set it.
            trackerPanel.SetActive(trackerExpanded);

            // Bottom-centre: speed + shield + hull integrity (GoF2-style) + fuel.
            // 2026-11-29: taller panel (104, was 84) to fit the "HULL
            // current / max" readout above the hull bar, like Galaxy on
            // Fire 2. 2026-11-30 (item 10): taller again (148) for the
            // SHIELD row above the hull — shield is the outer layer,
            // matching the damage order. Rows from the panel top:
            // speed 4-34, SHIELD text 38-60, shield bar 64-80, HULL
            // text 84-106, hull bar 110-126, fuel 130-144.
            // 2026-12-02 (Jesse): the panel hugs its content — with
            // no shield fitted the SHIELD rows are 42 px of blank
            // panel, so it starts compact (106) with the HULL row
            // moved up to 42-64; RefreshReadouts grows it back to
            // 148 when a shield is fitted. The bars are anchored to
            // the panel bottom so they never move; only the HULL
            // label / value (top-anchored) move. Compact rows:
            // speed 4-34, HULL text 42-64, hull bar 68-84, fuel
            // 88-102 — the same 4 px gaps and 4 px padding as the
            // full layout.
            GameObject drivePanel = CreatePanel(canvasObj.transform, "DrivePanel", PanelColor);
            RectTransform driveRect = drivePanel.GetComponent<RectTransform>();
            driveRect.anchorMin = new Vector2(0.5f, 0f);
            driveRect.anchorMax = new Vector2(0.5f, 0f);
            driveRect.pivot = new Vector2(0.5f, 0f);
            driveRect.anchoredPosition = new Vector2(0f, 12f);
            driveRect.sizeDelta = new Vector2(340f, 88f);
            drivePanelRect = driveRect;
            speedText = CreateText(drivePanel.transform, "Speed", "0 m/s", 28,
                TextColor, TextAnchor.MiddleCenter);
            AnchorTextFull(speedText, 8f, -4f, -8f, -34f);
            shieldLabelText = CreateText(drivePanel.transform, "ShieldLabel", "SHIELD", 18,
                ShieldColor, TextAnchor.MiddleLeft);
            AnchorTextFull(shieldLabelText, 12f, -38f, -180f, -60f);
            shieldValueText = CreateText(drivePanel.transform, "ShieldValue", "0 / 0", 18,
                TextColor, TextAnchor.MiddleRight);
            AnchorTextFull(shieldValueText, 180f, -38f, -12f, -60f);
            shieldFill = CreateBar(drivePanel.transform, "ShieldBar", ShieldColor, 84f, 68f);
            // Hidden until the first readout finds a fitted shield
            // (RefreshReadouts owns visibility from then on).
            shieldFill.transform.parent.gameObject.SetActive(false);
            shieldLabelText.gameObject.SetActive(false);
            shieldValueText.gameObject.SetActive(false);
            // Build #449 (Jesse): ARMOUR row between SHIELD and
            // HULL, bronze like the target meters. Hidden until
            // the first readout finds fitted armour.
            armourLabelText = CreateText(drivePanel.transform, "ArmourLabel", "ARMOUR", 18,
                ArmourColor, TextAnchor.MiddleLeft);
            AnchorTextFull(armourLabelText, 12f, -80f, -180f, -102f);
            armourValueText = CreateText(drivePanel.transform, "ArmourValue", "0 / 0", 18,
                TextColor, TextAnchor.MiddleRight);
            AnchorTextFull(armourValueText, 180f, -80f, -12f, -102f);
            armourFill = CreateBar(drivePanel.transform, "ArmourBar", ArmourColor, 42f, 26f);
            armourFill.transform.parent.gameObject.SetActive(false);
            armourLabelText.gameObject.SetActive(false);
            armourValueText.gameObject.SetActive(false);
            hullLabelText = CreateText(drivePanel.transform, "HullLabel", "HULL", 18,
                AccentColor, TextAnchor.MiddleLeft);
            AnchorTextFull(hullLabelText, 12f, -42f, -180f, -64f);
            hullValueText = CreateText(drivePanel.transform, "HullValue", "0 / 0", 18,
                TextColor, TextAnchor.MiddleRight);
            AnchorTextFull(hullValueText, 180f, -42f, -12f, -64f);
            // Build #454 (Jesse): ONE hull bar. The unlabeled
            // blue fuel bar that sat under the hull bar read as
            // a second health bar, and since build #436 fuel
            // never drains so it was permanently full anyway.
            // Removed; the hull bar now sits at the panel
            // bottom and the panel is 18 px shorter.
            hullFill = CreateBar(drivePanel.transform, "HullBar", HpColor, 20f, 4f);

            // Garage prompt, just above the drive panel (compact
            // panel top is at 12 + 106 = 118; prompt centre 136
            // keeps it clear — 178 when the shield layout is up).
            garagePromptText = CreateText(canvasObj.transform, "GaragePrompt",
                "Tap INTERACT — Enter Hangar", 22, AccentColor, TextAnchor.MiddleCenter);
            RectTransform promptRect = garagePromptText.rectTransform;
            promptRect.anchorMin = new Vector2(0.5f, 0f);
            promptRect.anchorMax = new Vector2(0.5f, 0f);
            promptRect.anchoredPosition = new Vector2(0f, 118f);
            promptRect.sizeDelta = new Vector2(600f, 30f);
            garagePromptRect = promptRect;
            garagePromptText.gameObject.SetActive(false);

            // Vehicle-destroyed overlay.
            destroyedPanel = CreatePanel(canvasObj.transform, "DestroyedPanel",
                new Color(0.10f, 0.02f, 0.02f, 0.88f));
            RectTransform destroyedRect = destroyedPanel.GetComponent<RectTransform>();
            destroyedRect.anchorMin = new Vector2(0.5f, 0.5f);
            destroyedRect.anchorMax = new Vector2(0.5f, 0.5f);
            destroyedRect.sizeDelta = new Vector2(520f, 140f);
            destroyedText = CreateText(destroyedPanel.transform, "DestroyedText",
                "Vehicle destroyed — respawning at the nearest hangar…", 22,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform destroyedTextRect = destroyedText.rectTransform;
            destroyedTextRect.anchorMin = Vector2.zero;
            destroyedTextRect.anchorMax = Vector2.one;
            destroyedTextRect.offsetMin = new Vector2(16f, 16f);
            destroyedTextRect.offsetMax = new Vector2(-16f, -16f);
            destroyedPanel.SetActive(false);

            // Station markers (GoF2-style, 2026-11-30, Jesse):
            // pooled name labels, one per station, built last so
            // they render above the other HUD panels. Two lines
            // ("◆ Name" / "1,240 m"), black outline like the
            // crosshair, centred on the station point (raised
            // 36 px while on screen — see UpdateStationMarkers).
            // raycastTarget is already false (CreateText); the
            // markers never intercept touches.
            for (int i = 0; i < MaxStationMarkers; i++)
            {
                Text marker = CreateText(canvasObj.transform,
                    "StationMarker" + i, string.Empty, 20,
                    TextColor, TextAnchor.MiddleCenter);
                Outline markerOutline =
                    marker.gameObject.AddComponent<Outline>();
                markerOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
                markerOutline.effectDistance = new Vector2(2f, -2f);
                RectTransform markerRect = marker.rectTransform;
                markerRect.anchorMin = new Vector2(0.5f, 0.5f);
                markerRect.anchorMax = new Vector2(0.5f, 0.5f);
                markerRect.sizeDelta = new Vector2(300f, 56f);
                marker.horizontalOverflow = HorizontalWrapMode.Overflow;
                marker.gameObject.SetActive(false);
                markerObjs[i] = marker.gameObject;
                markerTexts[i] = marker;
                markerLastText[i] = null;
            }

            // Mission markers (2026-12-02, build 32): the same
            // pooled labels as the station markers above, built
            // last so they render above them.
            for (int i = 0; i < MaxMissionMarkers; i++)
            {
                Text missionMarker = CreateText(canvasObj.transform,
                    "MissionMarker" + i, string.Empty, 20,
                    TextColor, TextAnchor.MiddleCenter);
                Outline missionOutline =
                    missionMarker.gameObject.AddComponent<Outline>();
                missionOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
                missionOutline.effectDistance = new Vector2(2f, -2f);
                RectTransform missionRect = missionMarker.rectTransform;
                missionRect.anchorMin = new Vector2(0.5f, 0.5f);
                missionRect.anchorMax = new Vector2(0.5f, 0.5f);
                missionRect.sizeDelta = new Vector2(300f, 56f);
                missionMarker.horizontalOverflow = HorizontalWrapMode.Overflow;
                missionMarker.gameObject.SetActive(false);
                missionMarkerObjs[i] = missionMarker.gameObject;
                missionMarkerTexts[i] = missionMarker;
                missionMarkerLastText[i] = null;
            }

            // 2026-12-05 (build #129 — Jesse: sonar while diving).
            // Built last so the scope draws above the other HUD
            // panels; it hides itself unless the player is diving.
            BuildSonar();
        }

        private Image CreateBar(Transform parent, string name, Color fillColor,
            float top, float bottom)
        {
            GameObject bgObj = new GameObject(name + "Bg");
            bgObj.transform.SetParent(parent, false);
            Image bg = bgObj.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.6f);
            bg.raycastTarget = false;
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(1f, 0f);
            bgRect.offsetMin = new Vector2(12f, bottom);
            bgRect.offsetMax = new Vector2(-12f, top);

            GameObject fillObj = new GameObject(name + "Fill");
            fillObj.transform.SetParent(bgObj.transform, false);
            Image fill = fillObj.AddComponent<Image>();
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            return fill;
        }

        private Text CreateCompassLabel(Transform parent, string content)
        {
            Text label = CreateText(parent, "Compass" + content, content, 22,
                TextColor, TextAnchor.MiddleCenter);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(36f, 36f);
            return label;
        }

        private static void AnchorTextFull(Text text, float left, float top, float right, float bottom)
        {
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go;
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

        private static Button CreateSmallButton(Transform parent, string name, string label)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.55f, 0.15f, 0.12f, 1f);
            Button button = go.AddComponent<Button>();
            Text labelText = CreateText(go.transform, "Label", label, 18,
                Color.white, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>
        /// 2026-12-02 (build 32): tap (not scroll) detection for
        /// tracker rows — the same pointer-down / pointer-up
        /// within 24 px pattern the mission board rows use
        /// (MissionBoardUI.MissionRowTapHandler). A thumb tap
        /// drifts a few pixels; a drag moves far more.
        /// </summary>
        private class TrackerRowTapHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action onTap;
            private Vector2 downPosition;
            private bool down;

            private const float TapMaxMovementPx = 24f;

            public void OnPointerDown(PointerEventData eventData)
            {
                downPosition = eventData.position;
                down = true;
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (!down)
                {
                    return;
                }
                down = false;
                if (onTap != null
                    && Vector2.Distance(downPosition, eventData.position) <= TapMaxMovementPx)
                {
                    onTap();
                }
            }
        }
    }
}
