using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Garage UI (DESIGN.md section 3). Builds its whole Canvas in code at
    /// Awake (legacy UnityEngine.UI only, no TextMeshPro, no prefabs).
    /// Build #354 (Jesse, 2026-12-11): Galaxy on Fire 2 look and
    /// layout, all features kept. Docking opens a GoF2 station
    /// screen (Hangar / Space Lounge / Map / Missions / Status,
    /// 3D vehicle prominent, cargo + credits bottom bar); Hangar
    /// opens the full-width navy hangar with gold-selected top
    /// tabs (Ship/Vehicle / Store / Mods / Paint / Wingmen /
    /// Services / Storage when owned). Store groups
    /// Vehicles+Weapons+Equipment+Commodities behind category
    /// rows (build #438, Jesse: commodities under Store); Services
    /// opens Upgrades directly (build #436, Jesse: docking fully
    /// auto-repairs free and fuel never runs out, so the Repair
    /// and Refuel sections are removed). Every old builder/action
    /// below is reused, not duplicated.
    /// The Missions tab delegates to MissionBoardUI (W4) — it is embedded
    /// into this garage's content via MissionBoardUI.BuildInto(parent, town);
    /// see ShowMissionsTab. This class never duplicates board logic.
    /// The Mods tab opens the ModBrowserUI overlay (mod system, 2026-11-28).
    ///
    /// Android-only scope (2026-11-27): touch is primary. All buttons are
    /// thumb-sized (min 56 px tall at the 1280x720 reference resolution),
    /// text is sized to read on a phone in landscape, and there are NO
    /// desktop key hints anywhere in this UI. The garage is closed with
    /// the on-screen CLOSE button. No keyboard handling lives here.
    ///
    /// Driving pause: while the garage is open, GarageUI.GarageOpen is
    /// true. VehicleController (W2) must zero driving input while it is
    /// true. The garage canvas (sorting order 100) also sits above the
    /// touch/HUD canvases and its full-screen dim panel blocks touches
    /// from reaching the controls underneath.
    ///
    /// Garage entry saving is NOT done here: GarageZone (W1) calls
    /// GameManager.AutosaveGame() on entry — the dedicated autosave
    /// file only, never slots 1–15. This UI only calls
    /// EconomyManager.RerollPrices(town) once per OpenGarage.
    ///
    /// No Update loop and no per-frame allocations: content is rebuilt
    /// only on tab switches and after actions.
    /// </summary>
    public class GarageUI : MonoBehaviour
    {
        public static GarageUI Instance { get; private set; }

        /// <summary>
        /// True while the garage is open. Read by VehicleController (W2)
        /// to pause driving input; see the class summary.
        /// </summary>
        public static bool GarageOpen { get; private set; }

        /// <summary>DESIGN.md section 10: GarageUI.Instance.IsOpen.</summary>
        public bool IsOpen
        {
            get { return GarageOpen; }
        }

        // 2026-12-08 (build #261 — hangar lounges, Jesse): LOUNGE
        // is appended LAST so every existing tab keeps its index
        // (the tab row builds buttons by (GarageTab)i and the
        // labels array below is positional). Never insert a tab
        // in the middle — the indices are stored nowhere, but the
        // order is the UI order and reordering would shuffle it.
        // 2026-12-08 (build #262 — wingmen store, Jesse): WINGMEN
        // is appended after LOUNGE the same way — the 12th tab.
        private enum GarageTab { Vehicles, Upgrades, Trading, Missions, Mods, Weapons, Equipment, Paint, Lounge, Wingmen, Ship, Status, Cargo }

        private enum UpgradeKind { Engine, Armor, Cargo, Acceleration, Turn, Damage, FireRate, PrimarySlots, SecondarySlots, TurretSlots, EquipmentSlots }

        // Quantities for hangar purchases (build #365, Jesse):
        // 1, 5, 10, or Max (-1). Commodities cap MAX by cargo
        // room; weapons/equipment have no cargo cap, so their
        // MAX is the max affordable, capped per tap so a huge
        // credit balance cannot buy millions of copies at once
        // (hold-to-buy repeats the chosen quantity).
        private const int QtyMax = -1;
        private const int GearQtyMaxCap = 1000;

        // Build #436 (Jesse): no paid-repair / paid-refuel rates
        // — docking fully auto-repairs free and fuel never runs
        // out, so there is nothing to charge for.
        // Build #486 (Jesse): weapons, equipment and commodities
        // sell for the full buy price. Vehicles keep the old
        // 60% sell refund (not part of this change).
        private const float VehicleSellRefundFraction = 0.6f;
        // Build #417: upgrade ceilings/costs live in
        // UpgradeMaxLevelFor / UpgradeCostFor (upgrade everything).

        // Vehicle stats come from VehicleData.Get(id) (W2) — the single
        // source of truth for the DESIGN.md section 2 table, including
        // WithUpgrades(save) for the upgrade-adjusted values.

        // UI colours (flat, high contrast for a phone screen).
        private static readonly Color panelColor = new Color(0.015f, 0.035f, 0.075f, 0.985f);
        private static readonly Color rowColor = new Color(0.035f, 0.075f, 0.13f, 1.0f);
        // Build #486 (Jesse): selected row = light gray (dark
        // text on it, see selectedTextColor).
        private static readonly Color rowSelectedColor = new Color(0.74f, 0.76f, 0.78f, 1.0f);
        private static readonly Color selectedTextColor = new Color(0.05f, 0.08f, 0.12f, 1.0f);
        private static readonly Color dimColor = new Color(0.0f, 0.0f, 0.0f, 0.55f);
        // 2026-12-08 (build #261 — hangar lounges): internal, not
        // private, so LoungeUI (same assembly, no asmdefs) can build
        // lounge rows with the exact garage styling. No behaviour
        // change — the fields are still readonly.
        internal static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color mutedColor = new Color(0.62f, 0.72f, 0.84f, 1.0f);
        private static readonly Color messageColor = new Color(1.0f, 0.85f, 0.30f, 1.0f);
        internal static readonly Color buttonNormal = new Color(0.045f, 0.14f, 0.29f, 1.0f);
        private static readonly Color buttonHighlighted = new Color(0.10f, 0.28f, 0.52f, 1.0f);
        private static readonly Color buttonPressed = new Color(0.55f, 0.36f, 0.08f, 1.0f);
        private static readonly Color buttonDisabled = new Color(0.03f, 0.05f, 0.09f, 1.0f);
        private static readonly Color buyColor = new Color(0.15f, 0.30f, 0.25f, 1.0f);
        private static readonly Color sellColor = new Color(0.55f, 0.35f, 0.12f, 1.0f);
        private static readonly Color closeColor = new Color(0.50f, 0.18f, 0.16f, 1.0f);
        // 2026-11-29: LEAVE button (exits the hangar, same as CLOSE).
        private static readonly Color leaveColor = new Color(0.15f, 0.30f, 0.25f, 1.0f);
        internal static readonly Color tabActiveColor = new Color(0.62f, 0.42f, 0.10f, 1.0f);
        // 2026-11-28: featured-vehicle row background (DeLorean, first
        // row of the Vehicles tab) — distinct gold, vs rowColor grey.
        private static readonly Color featuredRowColor = new Color(0.38f, 0.27f, 0.06f, 1.0f);

        // 2026-11-30 (Jesse): try-before-you-buy — the row of the
        // vehicle currently previewed in the hangar wears
        // the selected light gray (build #486), vs featured
        // gold and row grey.

        // Build #445/#486 (Jesse): Store rows show at a glance
        // what is equipped / owned / selected. Equipped colour
        // follows the set it is fitted in: purple Space, sky
        // blue Sky, tan Ground, teal Underwater; dune gear
        // (spice rig, Dune signature) orange and Terran-mine
        // gear brown, overriding their Ground set. Owned but
        // not equipped stays blue; unowned keeps the plain row
        // colour; a selected row is light gray and overrides
        // every other tint. Legend: AddRowColourLegend.
        private static readonly Color spaceEquippedRowColor = new Color(0.32f, 0.14f, 0.48f, 1.0f);
        private static readonly Color skyEquippedRowColor = new Color(0.10f, 0.42f, 0.68f, 1.0f);
        private static readonly Color groundEquippedRowColor = new Color(0.48f, 0.36f, 0.20f, 1.0f);
        private static readonly Color underwaterEquippedRowColor = new Color(0.0f, 0.42f, 0.42f, 1.0f);
        private static readonly Color duneEquippedRowColor = new Color(0.72f, 0.34f, 0.05f, 1.0f);
        private static readonly Color mineEquippedRowColor = new Color(0.36f, 0.20f, 0.10f, 1.0f);
        private static readonly Color ownedRowColor = new Color(0.05f, 0.14f, 0.32f, 1.0f);

        private Canvas garageCanvas;
        private Image dimImage;
        private HangarView hangarView;
        private Font defaultFont;
        private Text headerText;
        // Build #463 (Jesse): docked voice profile picture —
        // station control / repair engineer while their line
        // plays. Two display-only RawImages sharing one texture:
        // 56x56 in the hangar header row (title shrinks, CLOSE
        // unmoved) and 84x84 right of the station title bar on
        // the station screen (over the hangar view, clear of the
        // title bar and menu). Hidden except while a line speaks.
        private RawImage headerVoicePortrait;
        private RawImage stationVoicePortrait;
        private Coroutine voicePortraitRoutine;
        private readonly System.Collections.Generic.Dictionary<string, Texture2D>
            voicePortraitCache =
                new System.Collections.Generic.Dictionary<string, Texture2D>();
        private Text messageText;
        private Transform contentRoot;
        // 2026-11-29 fix3: the ScrollRect + viewport for the tab
        // content, kept so FinalizeContent can force a layout rebuild,
        // scroll back to the top and log the layout state after every
        // tab build (see BuildContentScroll / FinalizeContent).
        private ScrollRect contentScroll;
        private RectTransform contentViewport;
        private GameObject tradingBar;
        private Text tradingSelectionText;
        private Button qty1Button;
        private Button qty5Button;
        private Button qty10Button;
        private Button qtyMaxButton;
        private Button tradeBuyButton;
        private Button tradeSellButton;
        // 2026-12-07 (Jesse, build #238): hold-to-buy deferral.
        // A hold repeat runs the QUIET buy (store update + live row
        // refresh only — no save, no tab rebuild), so these flags
        // record which stores changed during the hold. FlushHoldBuys
        // (called once when a hold that repeated ends) saves the
        // dirty stores and rebuilds the tab once. A tap never sets
        // them — its full buy saves and refreshes immediately.
        private bool holdDirtyWeapons;
        private bool holdDirtyEquipment;
        private bool holdDirtyTrading;
        // Build #357 (Jesse): buy-overflow tally for the
        // feedback message — a tap plus its hold repeats of the
        // same item report together ("fitted 2, 3 to cargo").
        // Reset on a different item and at hold flush.
        private string buyTallyName;
        private int buyTallyFitted;
        private int buyTallyCargo;
        // Build #496 (Jesse): name of the fitted item a
        // higher-tier buy swapped out (it goes to cargo),
        // for the bought-and-fitted message / tally.
        private string buyTallyReplaced;
        // dirty stores and rebuilds the tab once. A tap never sets
        // them — its full buy saves and refreshes immediately.
        private readonly List<Button> tabButtons = new List<Button>();
        // Build #354 GoF2 shell state. stationMode shows the
        // station menu over the 3D hangar; hangar mode shows the
        // full-width tab panel. Primary tab targets are parallel
        // to tabButtons (Store is a group, Services opens Upgrades
        // directly, Storage is an
        // action opening KaamoClubStorageUI).
        private readonly List<GarageTab> primaryTabTargets = new List<GarageTab>();
        private GameObject stationPanel;
        private GameObject mainPanelGO;
        private GameObject gof2BottomBar;
        private GameObject categoryBar;
        // Build #358 (Jesse, 2026-12-11): category paging on
        // EVERY hangar tab. A tab opens on a full-height category
        // list; tapping a category loads only that category on
        // its own page, with Back (previous level) and Forward
        // (next category, wrapping from last to first) in the
        // fixed page bar. Store has one extra group level
        // (Vehicles/Weapons/Equipment).
        private enum CategoryPageLevel { GroupList, CategoryList, Detail }
        private class CategoryPageEntry
        {
            public string label;
            public string detail;
            public System.Action apply;
            public GarageTab? targetTab;
            public CategoryPageLevel nextLevel;
        }
        private GameObject categoryPageBar;
        private Text categoryPageTitle;
        private Button categoryPageBackButton;
        private Button categoryPageForwardButton;
        private CategoryPageLevel categoryPageLevel = CategoryPageLevel.CategoryList;
        private int categoryPageIndex;
        private readonly List<CategoryPageEntry> categoryPageEntries = new List<CategoryPageEntry>();
        private Button backButton;
        private Button storageTabButton;
        private string autoRepairNote = "";
        // Build #436 (Jesse): male American AI voice 60 s after
        // docking — "Your craft has been repaired and refueled,
        // be safe out there." One play per dock, only if still
        // docked; CloseGarage cancels the timer.
        private const float HangarRepairVoiceDelaySeconds = 60f;
        private Coroutine hangarRepairVoiceTimer;
        private Text stationTitleText;
        private Text stationSystemText;
        private Text bottomCargoText;
        private Text bottomCreditsText;
        private bool stationMode = true;
        // Build #356: flight HUD / touch controls hidden for the
        // whole garage visit by GarageUI itself (not only when
        // HangarView.Show succeeds), prior visibility restored
        // on CloseGarage. The flag guards re-entry (a second
        // OpenGarage at another town must not recapture the
        // already-hidden state as the state to restore).
        private bool garageHudHidden;
        // Build #369: CloseGarageForLoad sets this so the close
        // that precedes a save load does not run the ordinary
        // leave side effects (AUTODOCK pause, re-dock suppression,
        // sky-station takeoff) against the loaded state.
        private bool closingGarageForLoad;
        private bool savedHudVisible = true;
        private bool savedControlsVisible = true;

        // 2026-11-30 (Jesse): origin filter on the Vehicles tab —
        // chips above the list so the user can view ships by origin
        // (one game, Downloaded, Made by Jesse, Built in-game, ...)
        // instead of scrolling all 219. The bar is a fixed sibling
        // of the content scroll (like the trading bar), never a row
        // inside it, so ClearContent never destroys it.
        private GameObject vehicleFilterBar;
        // 2026-12-24 (Jesse): vehicle name search bar above
        // the Vehicles list; reset by OpenGarage.
        private GameObject vehicleSearchBar;
        private InputField vehicleSearchInput;
        private string vehicleSearchText = "";
        private readonly List<Button> vehicleFilterButtons = new List<Button>();
        private readonly List<VehicleOrigin.OriginCategory> vehicleFilterCategories = new List<VehicleOrigin.OriginCategory>();
        private VehicleOrigin.OriginCategory selectedVehicleCategory = VehicleOrigin.OriginCategory.All;

        // 2026-12-03 (Jesse, build #78): ownership filter on the
        // Vehicles tab — All vehicles / Owned / For Sale, a separate
        // dimension from the origin chips that composes with them
        // (Owned + GoF2 = owned GoF2 only). Third row of the filter
        // bar, with live counts (Owned (n) / For Sale (n)). Reset by
        // OpenGarage like the origin filter.
        private VehicleOrigin.OwnershipFilter selectedOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
        private readonly List<Button> ownershipFilterButtons = new List<Button>();
        private readonly List<VehicleOrigin.OwnershipFilter> ownershipFilterValues = new List<VehicleOrigin.OwnershipFilter>();

        // 2026-12-01 (Jesse): ship repaint — the Paint tab's selected
        // SC region slot (0 hull, 1 accent, 2 panels). Survives tab
        // rebuilds; the slot rows highlight it.
        private int paintSelectedSlot;

        // 2026-12-01 (Jesse): 10 paint save slots per ship — the
        // selected save slot (0..9, shown as 1..10). Survives tab
        // rebuilds; the slot row highlights it.
        private int paintSelectedSaveSlot;

        // 2026-12-08 (build #262 — wingmen store, Jesse): the
        // Wingmen tab's purchase state. Survives tab rebuilds (a
        // tap rebuilds the tab); reset by OpenGarage like the
        // other filters. Squad-uniform picks: one race + one ship
        // per purchase — the design's per-wingman pick (§3.3) would
        // need up to 100 race+ship pickers in one scrolling list,
        // which the existing row patterns cannot carry, so every
        // wingman in a purchase flies the picked ship; the
        // BuyWingmen list is built by repeating that pick.
        // wingmanSelectedShip is corrected to the selected race's
        // first eligible ship on every tab build (ShowWingmenTab),
        // so the Duster default below never survives a render.
        private int wingmanBuyQty = 3;
        private SpeciesId wingmanSelectedRace = SpeciesId.Terrans;
        // 2026-12-08 (build #289, Jesse — "All" race for wingmen):
        // true while the "All" race row is picked — the ship list
        // is every flyable ship in the game (WingmanStore.AllShips)
        // instead of one race's eligible ships. "All" is a picker
        // concern only, not a SpeciesId: the stored race on buy is
        // the ship's own race (WingmanStore.RaceForShip), so the
        // roster always holds a valid SpeciesId.
        private bool wingmanRaceAll = false;
        private VehicleId wingmanSelectedShip = VehicleId.Duster;

        // 2026-12-01 (Jesse): ship stats panel — true while the
        // SHIP STATS panel is open on the Vehicles tab (ShowVehiclesTab
        // renders the panel instead of the list). Reset by OpenGarage.
        private bool shipStatsOpen;

        // 2026-12-01 (Jesse): hangar save slot picker — the SAVE
        // button opens the shared SaveSlotPicker (UI/SaveSlotPicker.cs,
        // also used by the pause menu) instead of saving straight to
        // the active slot; rows rebuilt on every open so occupancy is
        // fresh. Tapping a slot saves there and makes it active.
        // (Fields/methods lived here until the 2026-12-01 extraction;
        // nothing is stored on this class anymore.)

        // 2026-11-30 (Jesse): origin filter on the Weapons / Equip /
        // Trading tabs — same idea as the vehicle filter bar, one
        // filter per tab (weaponsFilter / equipmentFilter /
        // tradingFilter), so switching tabs keeps each tab's filter.
        // The bar is a fixed sibling of the content scroll (like the
        // vehicle filter bar and the trading bar), never a row inside
        // it, so ClearContent never destroys it.
        private GameObject itemFilterBar;
        private readonly List<Button> itemFilterButtons = new List<Button>();
        private readonly List<ItemOriginFilter> itemFilterValues = new List<ItemOriginFilter>();
        private ItemOriginFilter weaponsFilter = ItemOriginFilter.All;
        private ItemOriginFilter equipmentFilter = ItemOriginFilter.All;
        private ItemOriginFilter tradingFilter = ItemOriginFilter.All;

        // 2026-12-02 (Jesse, build #33): subcategory filters on the
        // Weapons / Equip / Trading tabs — one horizontally scrolling
        // chip row under the origin chips, one chip per subcategory
        // PRESENT in the current (origin-filtered) list, tapping a
        // chip FILTERS the list to that subcategory so the user never
        // has to scroll through everything. Same fixed-sibling
        // pattern as the origin bars (never a row inside the content,
        // so ClearContent never destroys them). One filter per tab,
        // kept across tab switches like the origin filters, reset by
        // OpenGarage. Null = All.
        private GameObject weaponsSubcatBar;
        private Transform weaponsSubcatContent;
        private GameObject equipmentSubcatBar;
        private Transform equipmentSubcatContent;
        private GameObject tradingSubcatBar;
        private Transform tradingSubcatContent;
        private WeaponRole? selectedWeaponRole = null;
        // Build #486 (Jesse): tapped Store / Ship Stats item
        // row ("weapon|<id>" / "equipment|<id>") — light gray,
        // overriding its equipped / owned tint until another
        // row is tapped. Commodities keep selectedCommodity.
        private string selectedStoreRowKey;
        // Build #417 (Jesse): the slot set being edited in the
        // hangar — Space / Ground / Underwater. Defaults to the
        // active set on every garage visit.
        private SlotEnvironment selectedSlotEnv = SlotEnvironment.Ground;
        /// <summary>Build #467: the slot set being edited,
        /// so hangar turret visuals show the fitted turrets
        /// of the set on screen (set switch updates them).</summary>
        public SlotEnvironment SelectedSlotEnvironment
        {
            get { return selectedSlotEnv; }
        }

        // Build #473 (Jesse): does an item purpose belong to
        // the selected ALL / SPACE / GROUND / SKY /
        // UNDERWATER category? ALL takes everything; an
        // environment takes its own items plus all-purpose
        // items (they fit every set, so they list in every
        // environment — Jewel's call, flagged).
        private bool EnvCategoryMatches(ItemPurpose purpose)
        {
            if (envCategoryAll
                || purpose == ItemPurpose.AllPurpose)
            {
                return true;
            }
            SlotEnvironment required;
            return ItemPurposes.RequiredEnvironment(purpose,
                    out required)
                && required == selectedSlotEnv;
        }

        private bool WeaponMatchesEnvCategory(WeaponDef def)
        {
            return def == null ? envCategoryAll
                : EnvCategoryMatches(
                    ItemPurposes.ForWeapon(def));
        }

        private bool EquipmentMatchesEnvCategory(
            EquipmentDef def)
        {
            return def == null ? envCategoryAll
                : EnvCategoryMatches(
                    ItemPurposes.ForEquipment(def));
        }

        private bool CommodityMatchesEnvCategory(
            CommodityId commodity)
        {
            return EnvCategoryMatches(
                ItemPurposes.ForCommodity(commodity));
        }

        // Build #473: picking a purpose chip / category page
        // keeps the environment row in step, so the two
        // filters never fight (Space chip + Underwater row
        // would list nothing). All-purpose has no single
        // environment, so it leaves the row on ALL.
        private void SyncEnvCategoryToPurpose(
            ItemPurpose purpose)
        {
            SlotEnvironment required;
            if (ItemPurposes.RequiredEnvironment(purpose,
                    out required))
            {
                selectedSlotEnv = required;
                envCategoryAll = false;
            }
            else
            {
                envCategoryAll = true;
            }
        }
        // Build #455: set the last bought weapon auto-fitted
        // into (may differ from selectedSlotEnv when that set
        // was full), for the bought-and-fitted message.
        private SlotEnvironment lastBuyFittedEnv = SlotEnvironment.Ground;
        // Build #496 (Jesse): as buyTallyReplaced, for the
        // single weapon buy (equipment passes its replaced
        // item through BuyEquipmentCore's out parameter).
        private string lastBuyReplacedName;
        // Build #448 (Jesse): Ship Stats ALL category — Space,
        // Ground and Underwater (ocean) together. Build #473
        // (Jesse): the ALL / SPACE / GROUND / SKY / UNDERWATER
        // category row is now on every hangar category —
        // weapons, equipment and commodities alike — and it
        // FILTERS the item lists: an environment shows only
        // that environment's items (plus all-purpose items,
        // which fit every set), ALL shows every category.
        // A viewing category only: selectedSlotEnv stays the
        // set cargo FIT / buy auto-fit fits into. Every
        // garage visit and Ship Stats opening starts on ALL.
        private bool envCategoryAll = true;
        // Build #444 (Jesse): two-tap confirm for UNEQUIP ALL —
        // the scope key armed by the first tap ("all|<key>",
        // "Primary|<key>", ...); the second tap on the same
        // button executes. Any other scope re-arms instead.
        private string unequipAllConfirmScope;
        // Build #446 (Jesse): two-tap confirm for SELL ALL
        // COMMODITIES on the Cargo page (same pattern as
        // UNEQUIP ALL); commoditySelectionTouched stops the
        // Store > Commodities auto-select (first held
        // commodity) from ever overriding a tapped row.
        private bool sellAllCommoditiesArmed;
        // v587 (Jesse): spinning percentage wheel for the
        // Cargo AUTO EQUIP / FILL EMPTY / SELL ALL buttons
        // and EQUIP ALL - chunked coroutine work, overlay
        // blocks repeat taps until 100%.
        private bool progressBusy;
        private GameObject progressOverlay;
        private RectTransform progressWheel;
        private Text progressLabel;
        private Text progressPercent;
        private float progressFraction;
        private int progressFitted;
        private int progressSwapped;
        private bool commoditySelectionTouched;
        // Build #444 (Jesse): Equip Presets name field + the
        // two-tap confirm scope for overwrite / update /
        // delete ("save|<name>", "update|<name>",
        // "delete|<name>").
        private InputField presetNameInput;
        private string presetConfirmScope;
        // Jesse, 2026-12-26: preset import file list (internal
        // PresetExports folder or the external chosen folder),
        // rebuilt each time an IMPORT button is tapped.
        private class PresetImportFile
        {
            public string source;
            public string subFolder;
            public string name;
            public int count;
        }
        private List<PresetImportFile> presetImportFiles;
        private string presetImportSource;
        private bool weaponFittedOnly = false;
        private EquipmentCategory? selectedEquipmentCategory = null;
        private bool equipmentFittedOnly = false;
        // Build #416 (Jesse): purpose categories — Space /
        // Underwater / Ground / All-purpose chips, category-page
        // entries and section headers reflect the purpose labels.
        private ItemPurpose? selectedWeaponPurpose = null;
        private ItemPurpose? selectedEquipmentPurpose = null;
        private CommodityData.TradeCategory? selectedTradingCategory = null;
        // Build #417 (Jesse): Ship/Vehicle > Cargo subcategories
        // — the same trade categories as Commodities/storage.
        // Null = Cargo — All (grouped under subcategory headers).
        private CommodityData.TradeCategory? selectedCargoCategory = null;

        // Build #360 (Jesse): Owned / For Sale filter on the
        // Commodities, Equip and Weapons category pages, like the
        // Vehicles ownership row. Owned = held (commodities in
        // cargo; equipment/weapons fitted or in cargo — the
        // loadout stores' OwnedCount covers both). For Sale =
        // buyable here: every priced commodity and every
        // catalogue weapon/equipment item can be bought (more
        // copies included) at every station, so For Sale lists
        // the full category and Owned narrows it to what the
        // user already holds. One filter per tab, kept across
        // tab switches, reset by OpenGarage.
        private VehicleOrigin.OwnershipFilter commodityOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
        private VehicleOrigin.OwnershipFilter equipmentOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
        private VehicleOrigin.OwnershipFilter weaponOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
        // Build #360 (Jesse): wingmen Ship picker also carries
        // Owned / For Sale (Owned = ship in your fleet, For Sale
        // = every eligible ship wingmen can be hired in).
        // Build #361 (Jesse): NOT on Mod Browser, Lounge offers
        // or Services Upgrades.
        private VehicleOrigin.OwnershipFilter wingmanShipOwnershipFilter = VehicleOrigin.OwnershipFilter.All;

        // 2026-12-05 (Jesse, build #137): collapsible filter/category
        // rows. The three filter rows above the vehicle list ate so
        // much vertical space that only ONE vehicle row was visible
        // while scrolling (Rustport hangar screenshot 2026-12-05), so
        // every fixed filter/category row in the hangar now collapses
        // to a 28 px header showing the active selection, and the
        // content scroll grows to show several rows at once. One
        // CollapsibleFilterRow per row, in every tab that has a
        // category row: Vehicles (origin rows 1 + 2, ownership),
        // Weapons / Equip / Trading (origin row + subcategory strip).
        // Upgrades, Missions, Mods and Paint have no
        // fixed filter/category rows — their rows live inside the
        // scrolling content — so they get none. The tab row is the
        // section switcher and stays as-is; the trading bar is a
        // quantity/buy/sell action bar, not a filter row, and also
        // stays. State persists in PlayerPrefs (the
        // VehicleScale/VehicleHardpointStore pattern: SetInt + Save
        // on toggle); default is expanded, exactly as today.
        private const float FilterRowExpandedHeight = 60f;
        private const float FilterRowCollapsedHeight = 28f;
        private const float FilterToggleWidth = 44f;
        private const string FilterCollapsedVehicleOrigin0Key = "GarageFilterCollapsed_VehicleOrigin0";
        private const string FilterCollapsedVehicleOrigin1Key = "GarageFilterCollapsed_VehicleOrigin1";
        private const string FilterCollapsedVehicleOwnershipKey = "GarageFilterCollapsed_VehicleOwnership";
        private const string FilterCollapsedItemOriginKey = "GarageFilterCollapsed_ItemOrigin";
        private const string FilterCollapsedWeaponsSubcatKey = "GarageFilterCollapsed_WeaponsSubcat";
        private const string FilterCollapsedEquipmentSubcatKey = "GarageFilterCollapsed_EquipmentSubcat";
        private const string FilterCollapsedTradingSubcatKey = "GarageFilterCollapsed_TradingSubcat";
        private CollapsibleFilterRow vehicleOriginRow0;
        private CollapsibleFilterRow vehicleOriginRow1;
        private CollapsibleFilterRow vehicleOwnershipRow;
        private CollapsibleFilterRow itemOriginRow;
        private CollapsibleFilterRow weaponsSubcatRow;
        private CollapsibleFilterRow equipmentSubcatRow;
        private CollapsibleFilterRow tradingSubcatRow;

        // 2026-12-02 (Jesse, build #33): full-screen hangar view —
        // the panel expands and the ship preview shrinks to a small
        // live view (HangarView.SetCompactPreview). Reset to normal
        // on every garage close; never persisted.
        private RectTransform mainPanelRect;
        private Button fullScreenButton;
        private Text fullScreenButtonText;
        private bool isFullScreen;

        private TownId currentTown = TownId.Dusthaven;

        /// <summary>
        /// 2026-12-02 (build 30): the town this garage visit opened
        /// with. GameManager.CurrentTown never holds a station town
        /// (WorldData.NearestTown deliberately excludes stations),
        /// so MissionManager reads the garage's town from here to
        /// settle station deliveries on entry.
        /// </summary>
        public TownId CurrentGarageTown { get { return currentTown; } }

        /// <summary>Build #417: display name of the station /
        /// garage currently open, for the storage panel title.</summary>
        public string CurrentStationDisplayName()
        {
            return DisplayTownName(currentTown);
        }

        private GarageTab currentTab = GarageTab.Vehicles;
        private CommodityId selectedCommodity = CommodityId.Scrap;
        private int selectedQtyMode = 1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            hangarView = gameObject.AddComponent<HangarView>();
            if (garageCanvas != null)
            {
                garageCanvas.gameObject.SetActive(false);
            }
            GarageOpen = false;
        }

        // ------------------------------------------------------------------
        // DESIGN.md section 10 API
        // ------------------------------------------------------------------

        private string currentDockLabel;

        // 2026-12-25 (Jesse): docked at a capital ship the
        // hangar wears the ship's name; stock/storage/saves
        // still key on the station twin town.
        private string DockDisplayName(TownId town)
        {
            return !string.IsNullOrEmpty(currentDockLabel)
                ? currentDockLabel : DisplayTownName(town);
        }

        private string InferDockLabel(TownId town)
        {
            // A docked save restores by town only; if the ship
            // sits at a carrier centre, the hangar is the
            // carrier's, not the station's.
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerVehicle == null
                || !JumpGateSystem.IsInSpace)
            {
                return null;
            }
            WorldId world = WorldData.WorldOf(town);
            if (SpaceEnvironment.IsVosskBattleshipDock(world,
                    gm.PlayerVehicle.transform.position))
            {
                return "Vossk Battleship";
            }
            if (!SpaceEnvironment.IsTerranCarrierArea(world))
            {
                return null;
            }
            Vector3 playerPos =
                gm.PlayerVehicle.transform.position;
            float carrierDist = Vector3.Distance(playerPos,
                SpaceEnvironment.TerranCarrierCentreFor(world));
            float stationDist = Vector3.Distance(playerPos,
                StationMaterials.StationDockPositionFor(world));
            return carrierDist <= SpaceEnvironment.TerranCarrierDockRadius + 60f
                && carrierDist < stationDist
                ? "Terran Carrier" : null;
        }

        public void OpenGarage(TownId town,
            string dockLabel = null)
        {
            currentDockLabel = !string.IsNullOrEmpty(dockLabel)
                ? dockLabel : InferDockLabel(town);
            // 2026-12-04 (build #110 — Jesse): the CONTINUE load
            // path can open the garage twice for one visit — the
            // zone auto-dock and the #71 docked-save restore both
            // call OpenGarage, and they can land in the same frame.
            // Re-running the open (price re-roll, tab rebuild,
            // hangar re-show) on an already-open garage at the same
            // town is a duplicate that used to corrupt the hangar
            // view's saved state (see HangarView.Show) and rebuild
            // the content twice in one frame. Already open at this
            // town means already done: return. A different town
            // still proceeds (the open sequence re-runs for it).
            // Read currentTown before the assignment below.
            if (GarageOpen && currentTown == town)
            {
                return;
            }
            currentTown = town;
            GarageOpen = true;
            // Build #417 (Jesse): storage at any station/garage —
            // the storage lists follow the town being visited.
            KaamoClubStorage.SetCurrentTown(town);
            // Build #393 (Jesse): dock level with the station /
            // hangar whatever direction the ship approached
            // from. OpenGarage is the one funnel for every dock
            // (GarageZone INTERACT / auto-dock / DOCK button /
            // autopilot arrival, docked-save restore), so
            // levelling here covers every station and hangar.
            // Before HangarView.Show, so the hangar display and
            // the undock both start from the level attitude.
            if (GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null)
            {
                GameManager.Instance.PlayerVehicle.LevelForDocking();
                // 2026-12-19 (Jesse, build #417): stop AT the
                // dock position, never past it — hard-stop every
                // motion source and pin the ship there for the
                // whole visit (VehicleController dock pin),
                // before HangarView.Show places the hangar on it,
                // so every dock stops at the same pad framing.
                GameManager.Instance.PlayerVehicle.StopAtDockPosition();
                AutoRepairFullyOnDock(GameManager.Instance.PlayerVehicle);
            }
            // Build #356 (Jesse): no flight HUD behind the station
            // / hangar screens, ever — hide it here, before
            // HangarView.Show (which also hides it; its saved
            // state then reads hidden and its Hide restores
            // hidden, so CloseGarage's restore below is the one
            // that brings the HUD back). Before this, a failed
            // hangar load left the full flight HUD up behind the
            // station menu.
            if (currentDockLabel == "Vossk Battleship")
            {
                SpaceEnvironment.SetVosskBattleshipVisible(
                    GameManager.CurrentWorld, false);
            }
            HideFlightHudForGarage();
            // 2026-12-01 (Jesse): no outside vehicles visible inside
            // the hangar — the hangar sits in the live world, so the
            // NPC traffic is hidden (renderers only) until CloseGarage
            // restores it. The featured vehicle and the parked display
            // bays are not in any spawner list and are never hidden.
            SetOutsideVehiclesHidden(true);
            if (EconomyManager.Instance != null)
            {
                // Single call site for the per-visit price re-roll (DESIGN.md section 4).
                EconomyManager.Instance.RerollPrices(town);
            }
            if (garageCanvas != null)
            {
                garageCanvas.gameObject.SetActive(true);
            }
            // Hangar view (2026-11-29): the player's vehicle stands
            // inside the hangar behind this panel (left half of the
            // screen, camera framed on it). If it cannot be shown,
            // the dim stays up and the garage works exactly as
            // before — a missing hangar never breaks the garage.
            bool hangarShown = false;
            if (hangarView != null && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null)
            {
                hangarShown = hangarView.Show(GameManager.Instance.PlayerVehicle.transform);
            }
            // Build #356: hangar shown = full-screen 3D backdrop,
            // dim clear. Hangar failed = opaque navy backdrop, so
            // the game world never shows around the station menu.
            SetDimBackdrop(hangarShown);
            // 2026-12-01 (Jesse): the garage building sits inside
            // the hangar volume — hide its meshes while the hangar
            // is shown (door window / neon / body / sign), restored
            // by CloseGarage. Only when the hangar actually shows:
            // a failed hangar leaves the world untouched.
            if (hangarShown)
            {
                TownBuilder.SetGarageBuildingHidden(town, true);
            }
            // 2026-11-30 (Jesse): every garage visit starts at the
            // full list — a filter left over from the last visit
            // would hide most of the roster with no visible reason.
            selectedVehicleCategory = VehicleOrigin.OriginCategory.All;
            // 2026-12-03 (Jesse, build #78): same reset for the
            // ownership filter — every garage visit starts at All
            // vehicles, owned and for sale together.
            selectedOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
            vehicleSearchText = "";
            if (vehicleSearchInput != null) vehicleSearchInput.text = "";
            // 2026-11-30 (Jesse): same reset for the item filters —
            // every garage visit starts at the full lists.
            weaponsFilter = ItemOriginFilter.All;
            equipmentFilter = ItemOriginFilter.All;
            tradingFilter = ItemOriginFilter.All;
            // 2026-12-02 (Jesse, build #33): same reset for the
            // subcategory filters — every garage visit starts at All.
            selectedWeaponRole = null;
            weaponFittedOnly = false;
            selectedSlotEnv = SlotEnvironments.Current;
            envCategoryAll = true; // build #473: lists start on ALL
            selectedEquipmentCategory = null;
            equipmentFittedOnly = false;
            selectedWeaponPurpose = null;
            selectedEquipmentPurpose = null;
            selectedTradingCategory = null;
            selectedCargoCategory = null;
            // Build #446 (Jesse): a half-armed SELL ALL
            // COMMODITIES confirm and the commodity
            // auto-select latch never survive a garage visit.
            sellAllCommoditiesArmed = false;
            commoditySelectionTouched = false;
            // Build #360 (Jesse): same reset for the Owned / For
            // Sale filters — every garage visit starts at All.
            commodityOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
            equipmentOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
            weaponOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
            wingmanShipOwnershipFilter = VehicleOrigin.OwnershipFilter.All;
            // 2026-12-08 (build #262 — wingmen store): every
            // garage visit starts a fresh squad pick — a half-built
            // pick from the last visit never survives into the
            // next one.
            wingmanBuyQty = 3;
            wingmanSelectedRace = SpeciesId.Terrans;
            wingmanRaceAll = false;
            wingmanSelectedShip = VehicleId.Duster;
            // 2026-12-02 (Jesse, build #33): every garage visit
            // starts in the normal split view.
            SetFullScreen(false);
            // 2026-12-01 (Jesse): a ship-stats panel left open from
            // the last visit never survives into the next one.
            shipStatsOpen = false;
            categoryPageLevel = CategoryPageLevel.CategoryList;
            categoryPageIndex = 0;
            categoryPageEntries.Clear();
            stationMode = true;
            ShowTab(GarageTab.Ship, true);
            ShowStationScreen();
            UpdateBackdropDragRegion();
            RefreshHeader();
            ShowMessage("Welcome to the " + DockDisplayName(town) + " hangar."
                + autoRepairNote + OverfullCargoNote());
            autoRepairNote = "";
            // Build #436 (Jesse): repaired-and-refueled voice
            // 60 s after docking, if still docked (see
            // HangarRepairVoiceAfterDelay). A duplicate OpenGarage
            // at the same town returns early above and keeps the
            // original timer — it is the same dock.
            RestartHangarRepairVoiceTimer();
        }

        /// <summary>Build #369 (Jesse): closes the hangar as part
        /// of loading a save from the bottom-bar LOAD button.
        /// Same UI/HUD/hangar teardown as CloseGarage, but the
        /// ordinary leave side effects are skipped: the loaded
        /// save (docked or not) owns the state that follows, and
        /// a docked save re-opens its own hangar on restore.</summary>
        public void CloseGarageForLoad()
        {
            closingGarageForLoad = true;
            CloseGarage();
        }

        // Build #417 (Jesse): overfull cargo cannot leave the
        // hangar until below full — sell or store the excess
        // (or upgrade cargo / switch to a bigger vehicle).
        // Exactly full may leave. A save load is exempt: the
        // loaded save owns the state that follows.
        private string OverfullCargoNote()
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || economy.CargoOverfullBy <= 0)
            {
                return "";
            }
            return " Your cargo is overfull: " + economy.CargoUsed
                + " / " + economy.CargoCapacity + " t — sell or store "
                + economy.CargoOverfullBy
                + " t. You cannot leave the hangar until your cargo"
                + " is below full.";
        }

        public void CloseGarage()
        {
            if (GarageOpen && !closingGarageForLoad
                && EconomyManager.Instance != null
                && EconomyManager.Instance.CargoOverfullBy > 0)
            {
                ShowMessage("Your cargo is overfull: "
                    + EconomyManager.Instance.CargoUsed + " / "
                    + EconomyManager.Instance.CargoCapacity
                    + " t. Sell or store "
                    + EconomyManager.Instance.CargoOverfullBy
                    + " t — you cannot leave the hangar until your"
                    + " cargo is below full.");
                return;
            }
            bool wasOpen = GarageOpen;
            bool forLoad = closingGarageForLoad;
            closingGarageForLoad = false;
            GarageOpen = false;
            // Build #436 (Jesse): leaving before 60 s cancels the
            // repaired-and-refueled voice — it only plays while
            // still docked in the hangar. (The overfull-cargo
            // early return above keeps the garage open, so the
            // timer keeps running then, as it should.)
            StopHangarRepairVoiceTimer();
            // 2026-12-08 (build #261 — hangar lounges): closing the
            // garage stops the lounge ambience loop (it only plays
            // while the LOUNGE tab is open). Leaving the tab stops it
            // too (ShowTab).
            AudioManager.StopLoungeAmbience();
            // 2026-12-02 (Jesse, build #33): the full-screen view
            // never survives a garage close — the next visit starts
            // in the normal split view. (Also restores the camera
            // rect via HangarView, so a later HangarView.Show starts
            // from the normal framing.)
            SetFullScreen(false);
            // 2026-12-01 (Jesse): never strand the garage behind the
            // save picker — the shared picker (SaveSlotPicker) is
            // hidden here so a later garage open never finds it
            // still up.
            if (SaveSlotPicker.IsCreated)
            {
                SaveSlotPicker.Instance.Hide();
            }
            // 2026-12-01 (Jesse): the outside traffic comes back
            // exactly as it was — SetGarageHidden(false) only restores
            // the renderers this garage visit switched off.
            SetOutsideVehiclesHidden(false);
            if (wasOpen && currentDockLabel == "Vossk Battleship")
            {
                SpaceEnvironment.SetVosskBattleshipVisible(
                    GameManager.CurrentWorld, true);
            }
            // 2026-12-01 (Jesse): the garage building comes back
            // exactly as it was — SetGarageBuildingHidden(false)
            // only restores the meshes this garage visit switched
            // off.
            TownBuilder.SetGarageBuildingHidden(currentTown, false);
            if (hangarView != null)
            {
                hangarView.Hide();
                // 2026-12-04 (build #110 — Jesse): belt-and-braces
                // — the camera must be full-viewport when the garage
                // closes, even if Hide()'s saved viewport was
                // corrupted by a double-Show (see HangarView).
                hangarView.EnsureGameplayViewport();
            }
            SetDimAlpha(dimColor.a);
            // Build #356: the station Map lives on the garage
            // canvas while open (see WorldMapUI) — never leave it
            // up over gameplay, or stranded on the hidden canvas.
            if (WorldMapUI.IsCreated && WorldMapUI.Instance.IsOpen)
            {
                WorldMapUI.Instance.Close();
            }
            // Build #357: same for the station Galaxy Map.
            if (MobileControls.IsCreated && MobileControls.Instance.IsGalaxyMapOpen)
            {
                MobileControls.Instance.CloseGalaxyMapFromStation();
            }
            // Build #367: same for the bottom-bar DEST / KAHDOR
            // pickers — a garage closed by any path never strands
            // a picker over gameplay (the KAHDOR picker sits on
            // this canvas while open from the garage). The row-tap
            // paths close their picker before leaving, so this
            // only fires on a programmatic close = cancel.
            if (MobileControls.IsCreated && MobileControls.Instance.IsDestPickerOpen)
            {
                MobileControls.Instance.CloseDestPickerFromStation();
            }
            if (MobileControls.IsCreated && MobileControls.Instance.IsKahdorPickerOpen)
            {
                MobileControls.Instance.CloseKahdorPickerFromStation();
            }
            // Build #356: flight HUD back exactly as it was
            // before the visit (after HangarView.Hide above).
            RestoreFlightHudAfterGarage();
            if (garageCanvas != null)
            {
                garageCanvas.gameObject.SetActive(false);
            }
            // 2026-12-04 (build #110 — Jesse): the touch canvas
            // must be back at its normal order when the garage
            // closes. A picker opened over the garage raises it to
            // 120 (SetTouchCanvasAboveGarage — KAHDOR picker,
            // galaxy map, world map; the DEST picker has its own
            // canvas since build #205 and never raises it); only
            // the picker closes restored it, so a garage closed
            // by any other path left the HUD buttons rendering
            // over the panel — the overlap in Jesse's screenshot.
            // Restore it here, unconditionally, on every close.
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetTouchCanvasAboveGarage(false);
            }
            // 2026-12-01 (Jesse): AUTODOCK off-on-leave — leaving
            // a hangar turns the toggle off for 10 s so the garage
            // does not re-open at once while the vehicle still
            // stands in the zone, then back on. Guarded to wasOpen
            // so a second CloseGarage call can never restart the
            // window. Only restores if it was on before leaving;
            // an explicit off stays off (see OnLeftGarage).
            if (wasOpen && !forLoad)
            {
                MobileControls.OnLeftGarage();
            }
            // 2026-12-04 (build #110 — Jesse): the #71 docked-save
            // restore opens the garage without going through this
            // zone's auto-dock, so autoDockedThisEntry was never set
            // for that entry — without this, the zone would re-open
            // the garage the moment the player leaves (the auto-dock
            // branch fires on the same entry). Mark the entry docked
            // on close, so the zone only auto-docks on a fresh entry.
            // A manual INTERACT tap still re-opens (by design).
            if (wasOpen && !forLoad)
            {
                GarageZone.SuppressReDockForCurrentEntry();
            }
            // 2026-11-30 (Jesse): leaving the sky station — fly
            // mode on. Sky station only (TownId.SkyStation, disc
            // at (0, 200, 0)): the vehicle leaves the pad in the
            // air, so it must leave flying, not driving off a
            // 200 m disc. ToggleFly() is the public fly-activation
            // path (FLY button): it arms the takeoff assist, so
            // FollowAir lifts the vehicle to the 14 m hover over
            // the pad (214 m) like a normal takeoff — it never
            // drops: the fly floor over the pad is deck+2 m (202 m)
            // under the y-aware deck check, and the takeoff assist
            // holds it above that. Guarded to !IsFlying so a
            // vehicle that flew in and never landed stays flying
            // (no accidental toggle-off), to !IsDiving (never true
            // at the sky station), and to wasOpen so a second
            // CloseGarage call can never toggle fly back off.
            // Other garages untouched.
            // Build #392 (Jesse): after undocking the ship is at
            // 50% speed instead of zero — every garage, flying,
            // diving or space. Supersedes build #391's stopped
            // leave: the remembered fly/dive slider (100% in
            // Jesse's video) otherwise auto-forwards the ship out
            // of the station bounds at full speed the frame the
            // hangar closes. Park the ship and set both airborne
            // sliders to 50%, so it accelerates to half top speed
            // on LEAVE. Runs on grounded leaves too (the sky
            // station takes off below; a ground garage's next
            // takeoff/dive starts at 50%) — the ground slider cap
            // is untouched, and leave-first DEST/Khador/Galaxy
            // travel is untouched (the autopilot floors its cruise
            // fraction). CloseGarageForLoad skips it: the loaded
            // save's own restore sets the undock speed.
            // Build #515 (Jesse: docked at the Water Station,
            // leaving stuck him in the mine): LEAVE from any
            // garage that is not a mine station is not an
            // underground undock — clear a stuck IsUnderground
            // before the dock pin releases, so the vehicle
            // leaves through its own environment (dive/fly/
            // drive) instead of mine grounding and tunnel
            // clamps. Leaving a mine station keeps the flag:
            // that undock really is in the mine. A save load
            // (forLoad) is exempt — the loaded save owns the
            // state that follows.
            if (wasOpen && !forLoad
                && !MineGateway.IsMineStationTown(currentTown))
            {
                MineGateway.ClearUnderground();
            }
            if (wasOpen && !forLoad
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null)
            {
                // Build #417: LEAVE releases the dock pin first;
                // the parked + 50% undock rules below are
                // unchanged.
                GameManager.Instance.PlayerVehicle.ReleaseDockStop();
                GameManager.Instance.PlayerVehicle.StopForDockedRestore();
                if (MobileControls.IsCreated)
                {
                    MobileControls.Instance.SetUndockSpeedSliders();
                }
                // Build #392 (Jesse): undocking voice — random
                // male user line on LEAVE / leave-first travel.
                // wasOpen && !forLoad above, so a save load (or a
                // second CloseGarage) never plays it.
                AudioManager.PlayUndockingVoice();
            }
            // 2026-12-25 (Jesse): leaving ANY space station puts
            // the user in fly mode (extends the sky-station rule
            // above to every orbital station: IsInSpace while
            // docked, e.g. Kaamo Club / Thynome station twins).
            // Sky stations of every world count too. Ground,
            // water, deep and mine garages keep their mode.
            if (wasOpen && !forLoad
                && (JumpGateSystem.IsInSpace
                    || currentTown.ToString().EndsWith("SkyStation"))
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null)
            {
                VehicleController player = GameManager.Instance.PlayerVehicle;
                if (player.Health > 0f && !player.IsFlying)
                {
                    if (player.IsDiving)
                    {
                        player.ExitDiveToFly();
                    }
                    else
                    {
                        player.ToggleFly();
                    }
                }
            }
            // 2026-12-25 (Jesse): leaving any SPACE station
            // exits just outside the station, showing the
            // user's ship leaving it. Orbital stations only
            // (IsInSpace): a sky station's pad is already
            // outside, and ground/water/mine garages keep
            // their current leave. The exit point is the
            // station centre plus the hull-clearing distance
            // (StationExitDistanceFor) along the ship's
            // heading; BeginStationDeparture flies the ship
            // out there in fly mode while the camera frames
            // the departure, then control returns. Travel
            // chosen from the hangar cancels the sequence
            // (see AdvanceStationDeparture).
            if (wasOpen && !forLoad && JumpGateSystem.IsInSpace
                && GameManager.Instance != null
                && GameManager.Instance.PlayerVehicle != null
                && GameManager.Instance.PlayerVehicle.Health > 0f)
            {
                VehicleController player =
                    GameManager.Instance.PlayerVehicle;
                WorldId world = GameManager.CurrentWorld;
                Vector3 centre =
                    StationMaterials.StationDockPositionFor(world);
                float exitDistance =
                    StationMaterials.StationExitDistanceFor(world);
                if (currentDockLabel == "Vossk Battleship"
                    && SpaceEnvironment.IsVosskBattleshipArea(world))
                {
                    // 2026-12-25 (Jesse): leaving the Vossk Battleship
                    // -- depart from the battleship.
                    centre = SpaceEnvironment.VosskBattleshipCentreFor(world);
                    exitDistance = SpaceEnvironment.VosskBattleshipExitDistance;
                }
                else if (!string.IsNullOrEmpty(currentDockLabel)
                    && SpaceEnvironment.IsTerranCarrierArea(world))
                {
                    // 2026-12-25 (Jesse): leaving a carrier —
                    // depart from the carrier, not the station.
                    centre = SpaceEnvironment.TerranCarrierCentreFor(world);
                    // v683 (Jesse): docked at a roaming NPC
                    // carrier, depart from THAT carrier (the
                    // centre recorded at dock time), not the
                    // static carrier 650 m from the station.
                    // The proximity guard keeps a docked-save
                    // restore (no recorded centre) on the
                    // static centre as before.
                    if (GarageZone.LastDockLabel == "Terran Carrier"
                        && Vector3.Distance(player.transform.position,
                            GarageZone.LastDockCentre) < 400f)
                    {
                        centre = GarageZone.LastDockCentre;
                    }
                    exitDistance = SpaceEnvironment.TerranCarrierExitDistance;
                }
                Vector3 dir = player.transform.forward;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f)
                {
                    dir = Vector3.right;
                }
                dir.Normalize();
                Vector3 exitPoint = centre + dir * exitDistance;
                player.BeginStationDeparture(centre, exitPoint);
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): hides / restores the outside traffic
        /// while the garage is open (see NpcSpawner / RaiderSpawner /
        /// MoonNpcSpawner / SpaceTraffic / SpaceCreatures /
        /// CreatureSpawner SetGarageHiddenAll). Null-safe: a source
        /// that does not exist yet simply has nothing to hide.
        /// 2026-12-02 (galaxy map, build 18 — Vossk copy): every
        /// spawner hides ALL its instances (both worlds) — each
        /// instance tracks its own hidden renderers, so hiding
        /// both is safe and the Vossk population never shows
        /// through the hangar walls. RaiderSpawner stays Terran
        /// Instance (no raiders in Vossk — Jesse: only Vossk NPCs
        /// there).
        /// </summary>
        private void SetOutsideVehiclesHidden(bool hidden)
        {
            // Build #416 (Jesse): NPCs are NOT hidden while docked
            // any more — they are seen flying/driving OUTSIDE the
            // hangar, and HangarView.KeepOutsideHangar keeps them
            // out of the interior. NpcSpawner's call stays for the
            // wingman dock/launch only. Raiders, moon NPCs and
            // space traffic likewise stay visible outside.
            // Creatures are not NPCs and stay hidden as before.
            NpcSpawner.SetGarageHiddenAll(hidden);
            SpaceCreatures.SetGarageHiddenAll(hidden);
            CreatureSpawner.SetGarageHiddenAll(hidden);
        }

        private void SetDimAlpha(float alpha)
        {
            if (dimImage == null)
            {
                return;
            }
            Color color = dimImage.color;
            color.a = alpha;
            dimImage.color = color;
        }

        // Build #356: full-screen backdrop behind every station /
        // hangar screen. Hangar shown: clear, the full-screen 3D
        // hangar camera is the backdrop. Hangar unavailable:
        // opaque navy, so no game background shows around the UI.
        private void SetDimBackdrop(bool hangarShown)
        {
            if (dimImage == null)
            {
                return;
            }
            dimImage.color = hangarShown
                ? new Color(0f, 0f, 0f, 0f)
                : new Color(panelColor.r, panelColor.g, panelColor.b, 1f);
        }

        // Build #356: hide / restore the flight HUD + touch
        // controls for the garage visit (see OpenGarage).
        private void HideFlightHudForGarage()
        {
            if (garageHudHidden)
            {
                return;
            }
            garageHudHidden = true;
            savedHudVisible = HUD.IsCreated && HUD.Instance.IsHUDVisible;
            savedControlsVisible = MobileControls.IsCreated
                && MobileControls.Instance.IsVisible;
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(false);
            }
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(false);
            }
        }

        private void RestoreFlightHudAfterGarage()
        {
            if (!garageHudHidden)
            {
                return;
            }
            garageHudHidden = false;
            if (HUD.IsCreated)
            {
                HUD.Instance.SetHUDVisible(savedHudVisible);
            }
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.SetVisible(savedControlsVisible);
            }
        }

        /// <summary>Build #356: the garage canvas transform, so
        /// overlays opened from the station screen (WorldMapUI)
        /// can parent to a canvas that is actually visible while
        /// the touch canvas is hidden.</summary>
        public Transform GarageCanvasTransform
        {
            get { return garageCanvas != null ? garageCanvas.transform : null; }
        }

        // Build #356: which part of the screen is exposed hangar
        // backdrop (orbit/pan/spin drags may start there only).
        // Station screen: right of the menu, above the bottom
        // bar. Hangar panel full width: nowhere. SHIP VIEW: the
        // revealed left strip.
        private void UpdateBackdropDragRegion()
        {
            if (hangarView == null)
            {
                return;
            }
            if (stationMode)
            {
                hangarView.SetBackdropDragRegion(0.22f, 1f, 0.09f);
            }
            else if (isFullScreen)
            {
                hangarView.SetBackdropDragRegion(0f, 0.32f, 0.09f);
            }
            else
            {
                hangarView.SetBackdropDragRegion(0f, 0f, 0f);
            }
        }

        // ------------------------------------------------------------------
        // UI construction (all in code, legacy UnityEngine.UI only)
        // ------------------------------------------------------------------

        private void BuildUI()
        {
            defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasGO = new GameObject("GarageCanvas", typeof(RectTransform));
            canvasGO.transform.SetParent(transform, false);
            garageCanvas = canvasGO.AddComponent<Canvas>();
            garageCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the touch canvas and the HUD so the garage blocks their input.
            garageCanvas.sortingOrder = 100;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Full-screen dim that blocks touches from reaching anything below.
            // 2026-11-29 (hangar view): the dim's alpha is 0 while the
            // hangar is shown, so the vehicle is visible on the left
            // half of the screen; it still blocks touches (raycast
            // does not care about alpha). SetDimAlpha owns the value.
            GameObject dimGO = CreatePanel(canvasGO.transform, dimColor, "Dim");
            dimImage = dimGO.GetComponent<Image>();
            RectTransform dimRect = dimGO.GetComponent<RectTransform>();
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            // Main panel: build #356 — edge to edge above the
            // bottom bar (61/720), no margins for the backdrop or
            // stale frame to show through. SHIP VIEW
            // (SetFullScreen) narrows it to reveal the 3D strip.
            GameObject mainGO = CreatePanel(dimGO.transform, panelColor, "MainPanel");
            mainPanelGO = mainGO;
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0f, 61f / 720f);
            mainRect.anchorMax = new Vector2(1f, 1f);
            mainRect.offsetMin = Vector2.zero;
            mainRect.offsetMax = Vector2.zero;
            // 2026-12-02 (Jesse, build #33): kept so the full-screen
            // toggle can widen the panel (SetFullScreen).
            mainPanelRect = mainRect;
            VerticalLayoutGroup mainLayout = mainGO.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 6f;
            mainLayout.padding = new RectOffset(10, 10, 10, 10);
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            BuildHeader(mainGO.transform);
            BuildTabRow(mainGO.transform);
            BuildCategoryRow(mainGO.transform);
            BuildCategoryPageBar(mainGO.transform);
            BuildVehicleFilterBar(mainGO.transform);
            BuildVehicleSearchBar(mainGO.transform);
            BuildItemFilterBar(mainGO.transform);
            // 2026-12-02 (Jesse, build #33): subcategory chip rows
            // for the Weapons / Equip / Trading tabs.
            BuildSubcatBars(mainGO.transform);
            BuildContentScroll(mainGO.transform);
            BuildTradingBar(mainGO.transform);
            BuildMessageBar(mainGO.transform);
            BuildStationPanel(dimGO.transform);
            BuildGoF2BottomBar(dimGO.transform);
        }

        // Build #354: GoF2 station screen — title/system top-left,
        // blue menu down the left, 3D hangar fills the rest. The
        // panel itself is transparent; only its chrome draws.
        private void BuildStationPanel(Transform parent)
        {
            stationPanel = CreatePanel(parent, new Color(0f, 0f, 0f, 0f), "StationPanel");
            RectTransform rect = stationPanel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = stationPanel.GetComponent<Image>();
            if (image != null) image.raycastTarget = false;

            // Build #356: one navy block behind title + system —
            // the system line used to sit on the transparent panel
            // and washed out over the bright hangar doorway.
            GameObject titleBar = CreatePanel(stationPanel.transform,
                new Color(0.02f, 0.08f, 0.18f, 0.92f), "StationTitleBar");
            RectTransform titleBarRect = titleBar.GetComponent<RectTransform>();
            titleBarRect.anchorMin = new Vector2(0f, 1f);
            titleBarRect.anchorMax = new Vector2(0f, 1f);
            titleBarRect.pivot = new Vector2(0f, 1f);
            titleBarRect.anchoredPosition = new Vector2(36f, 0f);
            titleBarRect.sizeDelta = new Vector2(360f, 150f);
            stationTitleText = CreateText(titleBar.transform, "Station", 26,
                textColor, TextAnchor.MiddleLeft);
            RectTransform stationTitleRect = stationTitleText.GetComponent<RectTransform>();
            stationTitleRect.anchorMin = new Vector2(0f, 1f);
            stationTitleRect.anchorMax = new Vector2(1f, 1f);
            stationTitleRect.pivot = new Vector2(0.5f, 1f);
            stationTitleRect.anchoredPosition = Vector2.zero;
            stationTitleRect.sizeDelta = new Vector2(0f, 54f);
            stationTitleRect.offsetMin = new Vector2(16f, -54f);
            stationTitleRect.offsetMax = Vector2.zero;

            stationSystemText = CreateText(titleBar.transform, "", 22,
                textColor, TextAnchor.UpperLeft);
            RectTransform systemRect = stationSystemText.GetComponent<RectTransform>();
            systemRect.anchorMin = new Vector2(0f, 1f);
            systemRect.anchorMax = new Vector2(1f, 1f);
            systemRect.pivot = new Vector2(0.5f, 1f);
            systemRect.anchoredPosition = new Vector2(0f, -62f);
            systemRect.sizeDelta = new Vector2(0f, 82f);
            systemRect.offsetMin = new Vector2(36f, -144f);
            systemRect.offsetMax = new Vector2(0f, -62f);

            // Build #463 (Jesse): docked voice portrait on the
            // station screen, right of the title bar (which ends
            // at x 396); display-only, hidden until a line plays.
            GameObject stationPortraitObj = new GameObject("StationVoicePortrait");
            stationPortraitObj.transform.SetParent(stationPanel.transform, false);
            stationVoicePortrait = stationPortraitObj.AddComponent<RawImage>();
            stationVoicePortrait.raycastTarget = false;
            RectTransform stationPortraitRect =
                stationPortraitObj.GetComponent<RectTransform>();
            stationPortraitRect.anchorMin = new Vector2(0f, 1f);
            stationPortraitRect.anchorMax = new Vector2(0f, 1f);
            stationPortraitRect.pivot = new Vector2(0f, 1f);
            stationPortraitRect.anchoredPosition = new Vector2(408f, -12f);
            stationPortraitRect.sizeDelta = new Vector2(84f, 84f);
            stationPortraitObj.SetActive(false);

            string[] labels = new string[] { "Hangar", "Space Lounge", "Map", "Missions", "Status" };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                Button button = CreateButton(stationPanel.transform, labels[i], 24,
                    buttonNormal, delegate { OnStationMenu(index); });
                RectTransform buttonRect = button.GetComponent<RectTransform>();
                buttonRect.anchorMin = new Vector2(0f, 0f);
                buttonRect.anchorMax = new Vector2(0f, 0f);
                buttonRect.pivot = new Vector2(0f, 0f);
                // Bottom bar occupies y 0..61; menu sits above it,
                // Hangar highest (GoF2 order top-to-bottom).
                buttonRect.anchoredPosition = new Vector2(14f, 76f + (labels.Length - 1 - i) * 66f);
                buttonRect.sizeDelta = new Vector2(252f, 58f);
                Text label = button.GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.alignment = TextAnchor.MiddleLeft;
                    RectTransform labelRect = label.GetComponent<RectTransform>();
                    labelRect.offsetMin = new Vector2(22f, 0f);
                }
            }
        }

        private void OnStationMenu(int index)
        {
            if (index == 2)
            {
                // Build #357 (Jesse): station Map shows the
                // GALAXY MAP (same 15-system map as the HUD
                // button), full-screen over the hangar; closing
                // it returns to this station menu. The world map
                // stays on its HUD WORLD MAP button.
                if (!MobileControls.IsCreated
                    || !MobileControls.Instance.OpenGalaxyMapFromStation())
                {
                    ShowMessage("GALAXY MAP unavailable.");
                }
                return;
            }
            stationMode = false;
            GarageTab tab = index == 0 ? GarageTab.Ship
                : index == 1 ? GarageTab.Lounge
                : index == 3 ? GarageTab.Missions
                : GarageTab.Status;
            ShowTab(tab, true);
        }

        private void ShowStationScreen()
        {
            stationMode = true;
            if (stationPanel != null) stationPanel.SetActive(true);
            if (mainPanelGO != null) mainPanelGO.SetActive(false);
            if (backButton != null) backButton.gameObject.SetActive(false);
            if (fullScreenButton != null) fullScreenButton.gameObject.SetActive(false);
            UpdateBackdropDragRegion();
            RefreshHeader();
        }

        private void ShowHangarScreen()
        {
            stationMode = false;
            if (stationPanel != null) stationPanel.SetActive(false);
            if (mainPanelGO != null) mainPanelGO.SetActive(true);
            if (backButton != null) backButton.gameObject.SetActive(true);
            if (fullScreenButton != null) fullScreenButton.gameObject.SetActive(true);
            UpdateBackdropDragRegion();
        }

        // Build #354: GoF2 bottom bar, shared by station + hangar:
        // Back | SAVE | LOAD | DEST | KAHDOR | SHIP VIEW |
        // cargo centre | credits | green LEAVE. Every old bottom /
        // header action lives here (CLOSE also stays in header).
        // Build #367 (Jesse): KAHDOR beside DEST — both pickers
        // leave first, then travel. Build #369 (Jesse): LOAD
        // immediately right of SAVE. Widths trimmed so the bar
        // still fits the 1280 reference with cargo room to spare.
        private void BuildGoF2BottomBar(Transform parent)
        {
            gof2BottomBar = CreatePanel(parent,
                new Color(0.01f, 0.03f, 0.07f, 0.97f), "GoF2BottomBar");
            RectTransform barRect = gof2BottomBar.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(0f, 61f);
            HorizontalLayoutGroup layout = gof2BottomBar.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(160, 10, 5, 5); // left slot is HangarView SPIN
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            backButton = CreateButton(gof2BottomBar.transform, "Back", 22,
                buttonNormal, ShowStationScreen);
            AddFixedSize(backButton.gameObject, 110f, 51f);
            Button saveButton = CreateButton(gof2BottomBar.transform, "SAVE", 20,
                buttonNormal, OnSaveClicked);
            AddFixedSize(saveButton.gameObject, 85f, 51f);
            // Build #369 (Jesse): LOAD immediately right of SAVE,
            // same slot screen/flow as the main menu CONTINUE.
            Button loadButton = CreateButton(gof2BottomBar.transform, "LOAD", 20,
                buttonNormal, OnLoadClicked);
            AddFixedSize(loadButton.gameObject, 85f, 51f);
            Button destButton = CreateButton(gof2BottomBar.transform, "DEST", 20,
                buttonNormal, OnDestClicked);
            AddFixedSize(destButton.gameObject, 80f, 51f);
            Button kahdorButton = CreateButton(gof2BottomBar.transform, "KAHDOR", 20,
                buttonNormal, OnKahdorClicked);
            AddFixedSize(kahdorButton.gameObject, 105f, 51f);
            fullScreenButton = CreateButton(gof2BottomBar.transform, "SHIP VIEW", 18,
                buttonNormal, delegate { SetFullScreen(!isFullScreen); });
            AddFixedSize(fullScreenButton.gameObject, 115f, 51f);
            fullScreenButtonText = fullScreenButton.GetComponentInChildren<Text>();

            bottomCargoText = CreateText(gof2BottomBar.transform, "", 20,
                textColor, TextAnchor.MiddleCenter);
            LayoutElement cargoSize = bottomCargoText.gameObject.AddComponent<LayoutElement>();
            cargoSize.flexibleWidth = 1f;
            cargoSize.minHeight = 51f;
            bottomCreditsText = CreateText(gof2BottomBar.transform, "", 20,
                textColor, TextAnchor.MiddleRight);
            LayoutElement creditsSize = bottomCreditsText.gameObject.AddComponent<LayoutElement>();
            creditsSize.minWidth = 190f;
            creditsSize.minHeight = 51f;
            Button leaveButton = CreateButton(gof2BottomBar.transform, "LEAVE", 22,
                leaveColor, CloseGarage);
            AddFixedSize(leaveButton.gameObject, 130f, 51f);
        }

        // Build #354: contextual category row under the GoF2 top
        // tabs — Store: Vehicles/Weapons/Equipment/Commodities
        // (build #438, Jesse). Hidden on every
        // other tab (build #436: Services opens Upgrades directly,
        // so it has no category row).
        private void BuildCategoryRow(Transform parent)
        {
            categoryBar = new GameObject("CategoryRow", typeof(RectTransform));
            categoryBar.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = categoryBar.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            LayoutElement size = categoryBar.AddComponent<LayoutElement>();
            size.minHeight = 52f;
            size.flexibleHeight = 0f;
            categoryBar.SetActive(false);
        }

        private void RefreshCategoryRow()
        {
            if (categoryBar == null) return;
            string[] labels = null;
            GarageTab[] targets = null;
            if (currentTab == GarageTab.Vehicles || currentTab == GarageTab.Weapons
                || currentTab == GarageTab.Equipment
                || currentTab == GarageTab.Trading)
            {
                labels = new string[] { "Vehicles", "Weapons", "Equipment", "Commodities" };
                targets = new GarageTab[] { GarageTab.Vehicles, GarageTab.Weapons, GarageTab.Equipment, GarageTab.Trading };
            }
            categoryBar.SetActive(labels != null);
            ClearChildren(categoryBar.transform);
            if (labels == null) return;
            for (int i = 0; i < labels.Length; i++)
            {
                GarageTab target = targets[i];
                Button button = CreateButton(categoryBar.transform, labels[i], 20,
                    target == currentTab ? tabActiveColor : buttonNormal,
                    delegate { ShowTab(target, true); });
                LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
                size.minHeight = 48f;
                size.flexibleWidth = 1f;
            }
        }



        // Build #358: fixed Back | page title | Forward bar.
        // It replaces the stacked category/filter rows on every
        // paged hangar tab, so the content scroll below it gets
        // the bulk of the panel height.
        private void BuildCategoryPageBar(Transform parent)
        {
            categoryPageBar = new GameObject("CategoryPageBar", typeof(RectTransform));
            categoryPageBar.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = categoryPageBar.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            LayoutElement size = categoryPageBar.AddComponent<LayoutElement>();
            size.minHeight = 52f;
            size.flexibleHeight = 0f;
            Image image = categoryPageBar.AddComponent<Image>();
            image.color = new Color(0.02f, 0.08f, 0.18f, 1f);

            categoryPageBackButton = CreateButton(categoryPageBar.transform,
                "< Back", 20, buttonNormal, OnCategoryPageBack);
            AddFixedSize(categoryPageBackButton.gameObject, 170f, 48f);
            categoryPageTitle = CreateText(categoryPageBar.transform, "Categories",
                21, textColor, TextAnchor.MiddleCenter);
            LayoutElement titleSize = categoryPageTitle.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;
            titleSize.minHeight = 48f;
            categoryPageForwardButton = CreateButton(categoryPageBar.transform,
                "Forward >", 20, tabActiveColor, OnCategoryPageForward);
            AddFixedSize(categoryPageForwardButton.gameObject, 170f, 48f);
            categoryPageBar.SetActive(false);
        }

        private bool CategoryPagingActive(GarageTab tab)
        {
            return tab == GarageTab.Ship || tab == GarageTab.Vehicles
                || tab == GarageTab.Weapons || tab == GarageTab.Equipment
                || tab == GarageTab.Trading || tab == GarageTab.Mods
                || tab == GarageTab.Paint || tab == GarageTab.Wingmen;
        }

        private bool IsStoreTab(GarageTab tab)
        {
            // Build #438 (Jesse): Commodities lives under Store.
            return tab == GarageTab.Vehicles || tab == GarageTab.Weapons
                || tab == GarageTab.Equipment || tab == GarageTab.Trading;
        }

        private string CategoryPageTabName(GarageTab tab)
        {
            switch (tab)
            {
                case GarageTab.Ship: return "Ship/Vehicle";
                case GarageTab.Vehicles: return "Vehicles";
                case GarageTab.Weapons: return "Weapons";
                case GarageTab.Equipment: return "Equipment";
                case GarageTab.Trading: return "Commodities";
                case GarageTab.Mods: return "Mods";
                case GarageTab.Paint: return "Paint";
                case GarageTab.Wingmen: return "Wingmen";
                case GarageTab.Upgrades: return "Upgrades";
                case GarageTab.Cargo: return "Cargo";
                default: return tab.ToString();
            }
        }

        private CategoryPageEntry MakeCategoryEntry(string label, string detail,
            System.Action apply)
        {
            CategoryPageEntry entry = new CategoryPageEntry();
            entry.label = label;
            entry.detail = detail;
            entry.apply = apply;
            entry.targetTab = null;
            entry.nextLevel = CategoryPageLevel.Detail;
            return entry;
        }

        private CategoryPageEntry MakeGroupEntry(string label, string detail,
            GarageTab target, CategoryPageLevel nextLevel)
        {
            CategoryPageEntry entry = MakeCategoryEntry(label, detail, null);
            entry.targetTab = target;
            entry.nextLevel = nextLevel;
            return entry;
        }

        private Dictionary<VehicleOrigin.OriginCategory, int> VehicleCategoryCounts()
        {
            Dictionary<VehicleOrigin.OriginCategory, int> counts =
                new Dictionary<VehicleOrigin.OriginCategory, int>();
            VehicleOrigin.OriginCategory[] categories = VehicleOrigin.FilterCategories;
            for (int i = 0; i < categories.Length; i++) counts[categories[i]] = 0;
            HashSet<VehicleId> owned = new HashSet<VehicleId>();
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    if (gm.OwnedVehicles[i] != null) owned.Add(gm.OwnedVehicles[i].id);
                }
            }
            foreach (VehicleId id in Enum.GetValues(typeof(VehicleId)))
            {
                if (!PassesVehicleOwnership(id))
                {
                    continue;
                }
                if (!GarageStock.IsStocked(id, currentTown, owned.Contains(id)))
                {
                    continue;
                }
                for (int i = 0; i < categories.Length; i++)
                {
                    if (categories[i] == VehicleOrigin.OriginCategory.All
                        || VehicleOrigin.IsInCategory(id, categories[i]))
                    {
                        counts[categories[i]]++;
                    }
                }
            }
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                ModVehicleDef def = ModManager.Mods[i];
                if (def == null || !PassesModOwnership(def))
                {
                    continue;
                }
                if (!GarageStock.IsModStocked(def, currentTown,
                        ModManager.IsOwned(def.Id)))
                {
                    continue;
                }
                for (int c = 0; c < categories.Length; c++)
                {
                    if (categories[c] == VehicleOrigin.OriginCategory.All
                        || VehicleOrigin.IsInCategoryForMod(def, categories[c]))
                    {
                        counts[categories[c]]++;
                    }
                }
            }
            return counts;
        }

        // Rebuilds the entry list for the current level/tab and
        // syncs categoryPageIndex to the live selection, so a
        // filter change or buy/sell refresh never leaves Forward
        // pointing at a stale category.
        private void RefreshCategoryPageEntries()
        {
            categoryPageEntries.Clear();
            if (categoryPageLevel == CategoryPageLevel.GroupList && IsStoreTab(currentTab))
            {
                CountOwnership(out int owned, out int forSale, out int docked, out int all);
                categoryPageEntries.Add(MakeGroupEntry("Vehicles",
                    VehicleOrigin.FilterCategories.Length + " origin categories · "
                        + all + " vehicles",
                    GarageTab.Vehicles, CategoryPageLevel.CategoryList));
                categoryPageEntries.Add(MakeGroupEntry("Weapons",
                    "All · FITTED · PRIMARY · SECONDARY · TURRETS",
                    GarageTab.Weapons, CategoryPageLevel.CategoryList));
                categoryPageEntries.Add(MakeGroupEntry("Equipment",
                    "All · FITTED · equipment categories",
                    GarageTab.Equipment, CategoryPageLevel.CategoryList));
                // Build #438 (Jesse): Commodities under Store.
                categoryPageEntries.Add(MakeGroupEntry("Commodities",
                    "All · trade categories",
                    GarageTab.Trading, CategoryPageLevel.CategoryList));
                categoryPageIndex = currentTab == GarageTab.Weapons ? 1
                    : currentTab == GarageTab.Equipment ? 2
                    : currentTab == GarageTab.Trading ? 3 : 0;
                return;
            }
            switch (currentTab)
            {
                case GarageTab.Ship:
                {
                    GameManager gm = GameManager.Instance;
                    string vehicleName = gm != null
                        ? gm.EffectiveVehicleData().DisplayName : "Current vehicle";
                    string weaponKey = WeaponLoadoutStore.KeyForCurrentVehicle();
                    string equipKey = EquipmentLoadoutStore.KeyForCurrentVehicle();
                    int turrets = WeaponLoadoutStore.FittedTurretCount(weaponKey, selectedSlotEnv);
                    SlotProfile shipProfile = VehicleSlots.ForKey(weaponKey, selectedSlotEnv);
                    categoryPageEntries.Add(MakeCategoryEntry("Overview", vehicleName, null));
                    categoryPageEntries.Add(MakeCategoryEntry("Primary weapons",
                        EnvCountsText(weaponKey, 0), null));
                    categoryPageEntries.Add(MakeCategoryEntry("Secondary weapons",
                        EnvCountsText(weaponKey, 1), null));
                    categoryPageEntries.Add(MakeCategoryEntry("Turrets",
                        EnvCountsText(weaponKey, 2), null));
                    categoryPageEntries.Add(MakeCategoryEntry("Equipment",
                        EnvCountsText(equipKey, 3), null));
                    // Build #444 (Jesse): Equip Presets — save /
                    // load favorite configurations (weapons,
                    // equipment, cargo). Cargo pages shift one
                    // index later (see the clamp below).
                    categoryPageEntries.Add(MakeCategoryEntry(
                        "Equip Presets",
                        EquipPresetStore.Presets.Count
                            + " saved · weapons, equipment + cargo",
                        null));
                    // Build #410 / v402 (Jesse: "Cargo should be in
                    // this list"): hold contents alongside weapons
                    // and equipment in Ship/Vehicle categories.
                    // Build #417 (Jesse): cargo broken down into the
                    // same trade subcategories as Commodities/storage
                    // — Cargo — All first, then one entry per
                    // subcategory actually in the hold (empty ones
                    // skipped), each with item types and tons.
                    EconomyManager cargoEconomy = EconomyManager.Instance;
                    CommodityData.TradeCategory[] cargoCategories =
                        (CommodityData.TradeCategory[])Enum.GetValues(
                            typeof(CommodityData.TradeCategory));
                    int[] cargoTypeCounts = new int[cargoCategories.Length];
                    int[] cargoTonCounts = new int[cargoCategories.Length];
                    int cargoTypes = 0;
                    int cargoSubcategories = 0;
                    if (cargoEconomy != null)
                    {
                        for (int c = 0; c < CommodityData.CommodityCount; c++)
                        {
                            CommodityId commodity = (CommodityId)c;
                            int qty = cargoEconomy.GetCargo(commodity);
                            if (qty > 0)
                            {
                                cargoTypes++;
                                int ci = (int)CommodityData.CategoryOf(commodity);
                                cargoTypeCounts[ci]++;
                                cargoTonCounts[ci] += qty;
                            }
                        }
                        for (int i = 0; i < cargoCategories.Length; i++)
                        {
                            if (cargoTypeCounts[i] > 0) cargoSubcategories++;
                        }
                    }
                    categoryPageEntries.Add(MakeCategoryEntry("Cargo — All",
                        cargoEconomy != null
                            ? cargoEconomy.CargoUsed + " / "
                                + cargoEconomy.CargoCapacity + " t · "
                                + cargoTypes + (cargoTypes == 1
                                    ? " item type" : " item types")
                                + " · " + cargoSubcategories
                                + (cargoSubcategories == 1
                                    ? " subcategory" : " subcategories")
                            : "Hold contents",
                        delegate { selectedCargoCategory = null; }));
                    for (int i = 0; i < cargoCategories.Length; i++)
                    {
                        if (cargoTypeCounts[i] == 0) continue;
                        CommodityData.TradeCategory cargoCategory =
                            cargoCategories[i];
                        categoryPageEntries.Add(MakeCategoryEntry(
                            "Cargo — " + CommodityData.TradeCategoryLabel(
                                cargoCategory),
                            cargoTypeCounts[i] + (cargoTypeCounts[i] == 1
                                    ? " item type" : " item types")
                                + " · " + cargoTonCounts[i] + " t",
                            delegate
                            {
                                selectedCargoCategory = cargoCategory;
                            }));
                    }
                    // Keep Forward/title on the open cargo page across
                    // refreshes (storage take/store can empty the open
                    // subcategory — fall back to Cargo — All then).
                    if (categoryPageIndex >= 6)
                    {
                        categoryPageIndex = 6;
                        if (selectedCargoCategory.HasValue)
                        {
                            bool stillThere = false;
                            for (int i = 0; i < cargoCategories.Length; i++)
                            {
                                if (cargoCategories[i]
                                        != selectedCargoCategory.Value
                                    || cargoTypeCounts[i] == 0)
                                {
                                    continue;
                                }
                                int entryIndex = 7;
                                for (int j = 0; j < i; j++)
                                {
                                    if (cargoTypeCounts[j] > 0) entryIndex++;
                                }
                                categoryPageIndex = entryIndex;
                                stillThere = true;
                            }
                            if (!stillThere) selectedCargoCategory = null;
                        }
                    }
                    break;
                }
                case GarageTab.Vehicles:
                {
                    VehicleOrigin.OriginCategory[] categories = VehicleOrigin.FilterCategories;
                    Dictionary<VehicleOrigin.OriginCategory, int> vehicleCounts =
                        VehicleCategoryCounts();
                    for (int i = 0; i < categories.Length; i++)
                    {
                        VehicleOrigin.OriginCategory category = categories[i];
                        categoryPageEntries.Add(MakeCategoryEntry(
                            VehicleOrigin.Label(category),
                            vehicleCounts[category] + " vehicles",
                            delegate
                            {
                                selectedVehicleCategory = category;
                                ClearHangarPreview();
                            }));
                        if (category == selectedVehicleCategory)
                        {
                            categoryPageIndex = i;
                        }
                    }
                    break;
                }
                case GarageTab.Weapons:
                {
                    WeaponRole[] roles = new WeaponRole[]
                    {
                        WeaponRole.Primary, WeaponRole.Secondary, WeaponRole.Turret
                    };
                    string[] labels = new string[] { "PRIMARY", "SECONDARY", "TURRETS" };
                    int total = 0;
                    int[] counts = new int[roles.Length];
                    for (int r = 0; r < roles.Length; r++)
                    {
                        foreach (WeaponDef def in WeaponCatalogue.ByRole(roles[r]))
                        {
                            if (ItemOrigin.Passes(weaponsFilter, ItemOrigin.ForWeapon(def))
                                && GarageStock.IsWeaponStocked(def, currentTown, WeaponLoadoutStore.OwnedCount(def.Id) > 0)
                                && PassesBuyableOwnership(
                                    WeaponLoadoutStore.OwnedCount(def.Id) > 0,
                                    weaponOwnershipFilter))
                            {
                                counts[r]++;
                                total++;
                            }
                        }
                    }
                    string weaponKey = WeaponLoadoutStore.KeyForCurrentVehicle();
                    int fittedCount = WeaponLoadoutStore.FittedPrimaryCount(weaponKey, selectedSlotEnv)
                        + WeaponLoadoutStore.FittedSecondaryCount(weaponKey, selectedSlotEnv)
                        + WeaponLoadoutStore.FittedTurretCount(weaponKey, selectedSlotEnv);
                    categoryPageEntries.Add(MakeCategoryEntry("All",
                        total + " weapons", delegate
                        {
                            envCategoryAll = true;
                            selectedWeaponRole = null;
                            selectedWeaponPurpose = null;
                            weaponFittedOnly = false;
                        }));
                    categoryPageIndex = 0;
                    if (fittedCount > 0)
                    {
                        categoryPageEntries.Add(MakeCategoryEntry("FITTED — " + SlotEnvironments.Label(selectedSlotEnv),
                            fittedCount + " fitted slots", delegate
                            {
                                selectedWeaponRole = null;
                                selectedWeaponPurpose = null;
                                weaponFittedOnly = true;
                            }));
                        if (weaponFittedOnly)
                        {
                            categoryPageIndex = categoryPageEntries.Count - 1;
                        }
                    }
                    // Build #417 (Jesse): PRIMARY / SECONDARY / TURRETS first, right after
                    // All / FITTED, so they always show.
                    for (int r = 0; r < roles.Length; r++)
                    {
                        if (counts[r] == 0) continue;
                        WeaponRole role = roles[r];
                        categoryPageEntries.Add(MakeCategoryEntry(labels[r],
                            counts[r] + " weapons", delegate
                            {
                                selectedWeaponRole = role;
                                selectedWeaponPurpose = null;
                                weaponFittedOnly = false;
                            }));
                        if (!weaponFittedOnly && selectedWeaponRole.HasValue
                            && selectedWeaponRole.Value == role)
                        {
                            categoryPageIndex = categoryPageEntries.Count - 1;
                        }
                    }
                    // Build #416 purpose categories, after the roles
                    // (build #417, Jesse).
                    int[] purposeCounts = WeaponPurposeCounts(true);
                    for (int p = 0; p < ItemPurposes.All.Length; p++)
                    {
                        if (purposeCounts[p] == 0) continue;
                        ItemPurpose purpose = ItemPurposes.All[p];
                        categoryPageEntries.Add(MakeCategoryEntry(
                            ItemPurposes.Label(purpose).ToUpperInvariant(),
                            purposeCounts[p] + " weapons", delegate
                            {
                                SyncEnvCategoryToPurpose(purpose);
                                selectedWeaponPurpose = purpose;
                                selectedWeaponRole = null;
                                weaponFittedOnly = false;
                            }));
                        if (!weaponFittedOnly && selectedWeaponPurpose.HasValue
                            && selectedWeaponPurpose.Value == purpose)
                        {
                            categoryPageIndex = categoryPageEntries.Count - 1;
                        }
                    }
                    break;
                }
                case GarageTab.Equipment:
                {
                    Dictionary<EquipmentCategory, int> counts =
                        new Dictionary<EquipmentCategory, int>();
                    List<EquipmentCategory> order = new List<EquipmentCategory>();
                    int total = 0;
                    for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
                    {
                        EquipmentDef def = EquipmentCatalogue.All[i];
                        if (!ItemOrigin.Passes(equipmentFilter, ItemOrigin.ForEquipment(def))
                            || !GarageStock.IsEquipmentStocked(def, currentTown, EquipmentLoadoutStore.OwnedCount(def.Id) > 0)
                            || !PassesBuyableOwnership(
                                EquipmentLoadoutStore.OwnedCount(def.Id) > 0,
                                equipmentOwnershipFilter))
                        {
                            continue;
                        }
                        total++;
                        int n;
                        counts.TryGetValue(def.Category, out n);
                        if (n == 0) order.Add(def.Category);
                        counts[def.Category] = n + 1;
                    }
                    int fittedCount = EquipmentLoadoutStore.FittedIds(
                        EquipmentLoadoutStore.KeyForCurrentVehicle(),
                        selectedSlotEnv).Count;
                    categoryPageEntries.Add(MakeCategoryEntry("All",
                        total + " equipment items", delegate
                        {
                            envCategoryAll = true;
                            selectedEquipmentCategory = null;
                            selectedEquipmentPurpose = null;
                            equipmentFittedOnly = false;
                        }));
                    categoryPageIndex = 0;
                    if (fittedCount > 0)
                    {
                        categoryPageEntries.Add(MakeCategoryEntry("FITTED — " + SlotEnvironments.Label(selectedSlotEnv),
                            fittedCount + " / "
                                + VehicleSlots.ForKey(EquipmentLoadoutStore.KeyForCurrentVehicle(), selectedSlotEnv).Equipment
                                + " slots fitted", delegate
                            {
                                selectedEquipmentCategory = null;
                                selectedEquipmentPurpose = null;
                                equipmentFittedOnly = true;
                            }));
                        if (equipmentFittedOnly)
                        {
                            categoryPageIndex = categoryPageEntries.Count - 1;
                        }
                    }
                    // Build #451 (Jesse): GROUNDFIRE category —
                    // all the new equipment (ground/driving,
                    // sky, space, underwater) under GroundFire.
                    int groundFireCount = 0;
                    for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
                    {
                        EquipmentDef gfDef = EquipmentCatalogue.All[i];
                        if (EquipmentCatalogue
                                .IsNewGroundFireEquipment(gfDef)
                            && GarageStock.IsEquipmentStocked(gfDef,
                                currentTown,
                                EquipmentLoadoutStore.OwnedCount(gfDef.Id) > 0)
                            && PassesBuyableOwnership(
                                EquipmentLoadoutStore.OwnedCount(gfDef.Id) > 0,
                                equipmentOwnershipFilter))
                        {
                            groundFireCount++;
                        }
                    }
                    if (groundFireCount > 0)
                    {
                        categoryPageEntries.Add(MakeCategoryEntry(
                            "GROUNDFIRE",
                            groundFireCount + " items", delegate
                            {
                                equipmentFilter =
                                    ItemOriginFilter.GroundFire;
                                selectedEquipmentPurpose = null;
                                selectedEquipmentCategory = null;
                                equipmentFittedOnly = false;
                            }));
                        if (!equipmentFittedOnly
                            && equipmentFilter
                                == ItemOriginFilter.GroundFire
                            && !selectedEquipmentCategory.HasValue
                            && !selectedEquipmentPurpose.HasValue)
                        {
                            categoryPageIndex =
                                categoryPageEntries.Count - 1;
                        }
                    }
                    int[] purposeCounts = EquipmentPurposeCounts(true);
                    for (int p = 0; p < ItemPurposes.All.Length; p++)
                    {
                        if (purposeCounts[p] == 0) continue;
                        ItemPurpose purpose = ItemPurposes.All[p];
                        categoryPageEntries.Add(MakeCategoryEntry(
                            ItemPurposes.Label(purpose).ToUpperInvariant(),
                            purposeCounts[p] + " items", delegate
                            {
                                SyncEnvCategoryToPurpose(purpose);
                                selectedEquipmentPurpose = purpose;
                                selectedEquipmentCategory = null;
                                equipmentFittedOnly = false;
                            }));
                        if (!equipmentFittedOnly
                            && selectedEquipmentPurpose.HasValue
                            && selectedEquipmentPurpose.Value == purpose)
                        {
                            categoryPageIndex = categoryPageEntries.Count - 1;
                        }
                    }
                    for (int i = 0; i < order.Count; i++)
                    {
                        EquipmentCategory category = order[i];
                        categoryPageEntries.Add(MakeCategoryEntry(
                            EquipmentCategoryLabel(category),
                            counts[category] + " items", delegate
                            {
                                selectedEquipmentCategory = category;
                                selectedEquipmentPurpose = null;
                                equipmentFittedOnly = false;
                            }));
                        if (!equipmentFittedOnly && selectedEquipmentCategory.HasValue
                            && selectedEquipmentCategory.Value == category)
                        {
                            categoryPageIndex = categoryPageEntries.Count - 1;
                        }
                    }
                    break;
                }
                case GarageTab.Trading:
                {
                    CommodityData.TradeCategory[] categories =
                        (CommodityData.TradeCategory[])Enum.GetValues(
                            typeof(CommodityData.TradeCategory));
                    int[] counts = new int[categories.Length];
                    int total = 0;
                    for (int c = 0; c < CommodityData.CommodityCount; c++)
                    {
                        CommodityId commodity = (CommodityId)c;
                        if (CommodityData.BasePrice(commodity) <= 0
                            || !ItemOrigin.Passes(tradingFilter,
                                ItemOrigin.ForCommodity(commodity))
                            || !GarageStock.IsCommodityStocked(commodity,
                                currentTown, EconomyManager.Instance != null
                                    && EconomyManager.Instance.GetCargo(commodity) > 0)
                            || !PassesBuyableOwnership(
                                EconomyManager.Instance != null
                                    && EconomyManager.Instance.GetCargo(commodity) > 0,
                                commodityOwnershipFilter))
                        {
                            continue;
                        }
                        counts[(int)CommodityData.CategoryOf(commodity)]++;
                        total++;
                    }
                    categoryPageEntries.Add(MakeCategoryEntry("All",
                        total + " commodities", delegate
                        {
                            envCategoryAll = true;
                            selectedTradingCategory = null;
                        }));
                    categoryPageIndex = 0;
                    for (int i = 0; i < categories.Length; i++)
                    {
                        if (counts[i] == 0) continue;
                        CommodityData.TradeCategory category = categories[i];
                        categoryPageEntries.Add(MakeCategoryEntry(
                            CommodityData.TradeCategoryLabel(category),
                            counts[i] + " commodities", delegate
                            {
                                selectedTradingCategory = category;
                            }));
                        if (selectedTradingCategory.HasValue
                            && selectedTradingCategory.Value == category)
                        {
                            categoryPageIndex = categoryPageEntries.Count - 1;
                        }
                    }
                    break;
                }
                case GarageTab.Mods:
                    categoryPageEntries.Add(MakeCategoryEntry("Mod Vehicles",
                        ModManager.Mods.Count + " installed · browser / import", null));
                    categoryPageIndex = 0;
                    break;
                case GarageTab.Paint:
                {
                    GameManager gm = GameManager.Instance;
                    string vehicleName = gm != null
                        ? gm.EffectiveVehicleData().DisplayName : "Current vehicle";
                    categoryPageEntries.Add(MakeCategoryEntry("Paint",
                        vehicleName + " · regions / recolour / strength", null));
                    categoryPageEntries.Add(MakeCategoryEntry("Colours",
                        "Custom colour · palette · reset", null));
                    categoryPageEntries.Add(MakeCategoryEntry("Paint Slots",
                        VehiclePaintStore.SlotCount + " save slots · selected "
                            + (paintSelectedSaveSlot + 1), null));
                    // Build #396 (Jesse, v388): Christmas hangar
                    // modifier — fourth Paint page, ten stackable
                    // toggles for the featured vehicle. Build #397:
                    // Halloween modifier fifth page, twelve toggles.
                    // Both are TEXTURE-only (Jesse, 2026-12-17).
                    categoryPageEntries.Add(MakeCategoryEntry("Christmas",
                        "10 texture decorations \u00b7 stackable \u00b7 saved per vehicle", null));
                    categoryPageEntries.Add(MakeCategoryEntry("Halloween",
                        "12 texture decorations \u00b7 stackable \u00b7 saved per vehicle", null));
                    break;
                }
                case GarageTab.Wingmen:
                {
                    string race = wingmanRaceAll ? "All"
                        : FactionData.SpeciesName(wingmanSelectedRace);
                    categoryPageEntries.Add(MakeCategoryEntry("Race",
                        "Selected: " + race, null));
                    categoryPageEntries.Add(MakeCategoryEntry("Ship",
                        "Selected: " + VehicleData.Get(wingmanSelectedShip).DisplayName, null));
                    categoryPageEntries.Add(MakeCategoryEntry("Squad & Buy",
                        wingmanBuyQty + " wingmen · "
                            + WingmanStore.TotalPrice(wingmanBuyQty) + " cr", null));
                    categoryPageEntries.Add(MakeCategoryEntry("Your Wingmen",
                        WingmanStore.OwnedCount + " / 100 owned", null));
                    break;
                }
            }
            if (categoryPageEntries.Count == 0)
            {
                categoryPageEntries.Add(MakeCategoryEntry(
                    CategoryPageTabName(currentTab), "Open", null));
            }
            categoryPageIndex = Mathf.Clamp(categoryPageIndex, 0,
                categoryPageEntries.Count - 1);
        }

        private void RefreshCategoryPageBar()
        {
            if (categoryPageBar == null) return;
            bool active = CategoryPagingActive(currentTab) && !stationMode;
            categoryPageBar.SetActive(active);
            if (!active || categoryPageTitle == null) return;
            if (shipStatsOpen)
            {
                categoryPageTitle.text = "Ship Stats";
                return;
            }
            if (categoryPageLevel == CategoryPageLevel.GroupList)
            {
                categoryPageTitle.text = "Store — Categories";
            }
            else if (categoryPageLevel == CategoryPageLevel.CategoryList)
            {
                categoryPageTitle.text = CategoryPageTabName(currentTab) + " — Categories";
            }
            else
            {
                CategoryPageEntry entry = categoryPageEntries[
                    Mathf.Clamp(categoryPageIndex, 0, categoryPageEntries.Count - 1)];
                categoryPageTitle.text = CategoryPageTabName(currentTab) + " · "
                    + entry.label + " (" + (categoryPageIndex + 1) + "/"
                    + categoryPageEntries.Count + ")";
            }
        }

        private void OpenCategoryPageEntry(int index)
        {
            if (categoryPageEntries.Count == 0) return;
            index = Mathf.Clamp(index, 0, categoryPageEntries.Count - 1);
            CategoryPageEntry entry = categoryPageEntries[index];
            categoryPageIndex = index;
            if (entry.targetTab.HasValue)
            {
                currentTab = entry.targetTab.Value;
            }
            if (entry.apply != null)
            {
                entry.apply();
            }
            categoryPageLevel = entry.nextLevel;
            if (categoryPageLevel == CategoryPageLevel.CategoryList)
            {
                categoryPageIndex = 0;
            }
            shipStatsOpen = false;
            ShowTab(currentTab);
        }

        private void OnCategoryPageBack()
        {
            if (shipStatsOpen)
            {
                CloseShipStats();
                return;
            }
            if (categoryPageLevel == CategoryPageLevel.Detail)
            {
                categoryPageLevel = CategoryPageLevel.CategoryList;
                ShowTab(currentTab);
            }
            else if (categoryPageLevel == CategoryPageLevel.CategoryList
                && IsStoreTab(currentTab))
            {
                categoryPageLevel = CategoryPageLevel.GroupList;
                ShowTab(currentTab);
            }
            else
            {
                ShowStationScreen();
            }
        }

        private void OnCategoryPageForward()
        {
            RefreshCategoryPageEntries();
            if (categoryPageEntries.Count == 0) return;
            if (shipStatsOpen)
            {
                shipStatsOpen = false;
            }
            if (categoryPageLevel == CategoryPageLevel.Detail)
            {
                // Forward wraps: last category -> first category.
                OpenCategoryPageEntry((categoryPageIndex + 1)
                    % categoryPageEntries.Count);
            }
            else
            {
                OpenCategoryPageEntry(categoryPageIndex);
            }
        }

        private void ShowCategoryListPage()
        {
            ClearContent();
            for (int i = 0; i < categoryPageEntries.Count; i++)
            {
                CategoryPageEntry entry = categoryPageEntries[i];
                int index = i;
                GameObject rowGO = AddRow(64f);
                if (i == categoryPageIndex)
                {
                    Image rowImage = rowGO.GetComponent<Image>();
                    if (rowImage != null) rowImage.color = rowSelectedColor;
                }
                Button rowButton = rowGO.AddComponent<Button>();
                rowButton.colors = ButtonColorBlock(
                    i == categoryPageIndex ? rowSelectedColor : rowColor);
                rowButton.onClick.AddListener(AudioManager.PlayClick);
                rowButton.onClick.AddListener(delegate
                {
                    OpenCategoryPageEntry(index);
                });
                Text info = CreateText(rowGO.transform,
                    entry.label + "\n" + entry.detail, 20,
                    i == categoryPageIndex
                        ? selectedTextColor : textColor,
                    TextAnchor.MiddleLeft);
                LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
                Text open = CreateText(rowGO.transform, "OPEN >", 20,
                    i == categoryPageIndex
                        ? selectedTextColor : messageColor,
                    TextAnchor.MiddleRight);
                AddFixedSize(open.gameObject, 120f, 56f);
            }
        }

        // Compact non-category filter row at the top of a
        // category page. It scrolls with the list, so it never
        // permanently squeezes the inventory height.
        private void AddCompactFilterRow(string[] labels, int activeIndex,
            System.Action<int>[] actions)
        {
            GameObject rowGO = AddRow(64f);
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                Button button = CreateButton(rowGO.transform, labels[i], 17,
                    i == activeIndex ? tabActiveColor : buttonNormal,
                    delegate { actions[index](index); });
                LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
                size.minHeight = 56f;
                size.flexibleWidth = 1f;
            }
        }

        private void AddOwnershipCompactFilterRow()
        {
            CountOwnership(out int owned, out int forSale, out int docked, out int all);
            VehicleOrigin.OwnershipFilter[] filters = new VehicleOrigin.OwnershipFilter[]
            {
                VehicleOrigin.OwnershipFilter.All,
                VehicleOrigin.OwnershipFilter.Owned,
                VehicleOrigin.OwnershipFilter.ForSale,
                // Build #433 (Jesse): Docked Vehicles category.
                VehicleOrigin.OwnershipFilter.Docked
            };
            string[] labels = new string[filters.Length];
            System.Action<int>[] actions = new System.Action<int>[filters.Length];
            int active = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                VehicleOrigin.OwnershipFilter filter = filters[i];
                labels[i] = OwnershipChipLabel(filter, owned, forSale, docked, all);
                actions[i] = delegate { SetOwnershipFilter(filter); };
                if (filter == selectedOwnershipFilter) active = i;
            }
            AddCompactFilterRow(labels, active, actions);
        }

        // Build #360 (Jesse): Owned passes only when held; All
        // and For Sale pass everything buyable (see the filter
        // fields — copies stay buyable, so an owned item is
        // still for sale here).
        private static bool PassesBuyableOwnership(bool owned,
            VehicleOrigin.OwnershipFilter filter)
        {
            return filter != VehicleOrigin.OwnershipFilter.Owned || owned;
        }

        // Build #360 (Jesse): All / Owned / For Sale compact row
        // with counts scoped to the current category page and
        // origin filter, so the numbers match the list below.
        private void AddBuyableOwnershipCompactFilterRow(
            VehicleOrigin.OwnershipFilter active, int allCount,
            int ownedCount, int forSaleCount,
            System.Action<VehicleOrigin.OwnershipFilter> apply)
        {
            VehicleOrigin.OwnershipFilter[] filters = new VehicleOrigin.OwnershipFilter[]
            {
                VehicleOrigin.OwnershipFilter.All,
                VehicleOrigin.OwnershipFilter.Owned,
                VehicleOrigin.OwnershipFilter.ForSale
            };
            string[] labels = new string[]
            {
                "All (" + allCount + ")",
                "Owned (" + ownedCount + ")",
                "For Sale (" + forSaleCount + ")"
            };
            System.Action<int>[] actions = new System.Action<int>[filters.Length];
            int activeIndex = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                VehicleOrigin.OwnershipFilter filter = filters[i];
                actions[i] = delegate { apply(filter); };
                if (filter == active) activeIndex = i;
            }
            AddCompactFilterRow(labels, activeIndex, actions);
        }

        private void AddCommodityOwnershipCompactFilterRow()
        {
            EconomyManager economy = EconomyManager.Instance;
            int allCount = 0;
            int ownedCount = 0;
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                if (CommodityData.BasePrice(commodity) <= 0
                    || !ItemOrigin.Passes(tradingFilter,
                        ItemOrigin.ForCommodity(commodity))
                    || !GarageStock.IsCommodityStocked(commodity, currentTown,
                        economy != null && economy.GetCargo(commodity) > 0))
                {
                    continue;
                }
                if (selectedTradingCategory.HasValue
                    && CommodityData.CategoryOf(commodity) != selectedTradingCategory.Value)
                {
                    continue;
                }
                allCount++;
                if (economy != null && economy.GetCargo(commodity) > 0)
                {
                    ownedCount++;
                }
            }
            AddBuyableOwnershipCompactFilterRow(commodityOwnershipFilter,
                allCount, ownedCount, allCount, delegate (VehicleOrigin.OwnershipFilter filter)
                {
                    commodityOwnershipFilter = filter;
                    if (filter == VehicleOrigin.OwnershipFilter.Owned
                        && ownedCount == 0)
                    {
                        selectedTradingCategory = null;
                    }
                    RefreshTab();
                });
        }

        private void AddEquipmentOwnershipCompactFilterRow()
        {
            int allCount = 0;
            int ownedCount = 0;
            for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
            {
                EquipmentDef def = EquipmentCatalogue.All[i];
                if (!ItemOrigin.Passes(equipmentFilter, ItemOrigin.ForEquipment(def))
                    || !GarageStock.IsEquipmentStocked(def, currentTown, EquipmentLoadoutStore.OwnedCount(def.Id) > 0))
                {
                    continue;
                }
                if (selectedEquipmentCategory.HasValue
                    && def.Category != selectedEquipmentCategory.Value)
                {
                    continue;
                }
                if (selectedEquipmentPurpose.HasValue
                    && ItemPurposes.ForEquipment(def)
                        != selectedEquipmentPurpose.Value)
                {
                    continue;
                }
                // Build #473 (Jesse): ALL / environment
                // category row filters the catalogue.
                if (!EquipmentMatchesEnvCategory(def))
                {
                    continue;
                }
                allCount++;
                if (EquipmentLoadoutStore.OwnedCount(def.Id) > 0)
                {
                    ownedCount++;
                }
            }
            AddBuyableOwnershipCompactFilterRow(equipmentOwnershipFilter,
                allCount, ownedCount, allCount, delegate (VehicleOrigin.OwnershipFilter filter)
                {
                    equipmentOwnershipFilter = filter;
                    if (filter == VehicleOrigin.OwnershipFilter.Owned
                        && ownedCount == 0)
                    {
                        selectedEquipmentCategory = null;
                    }
                    RefreshTab();
                });
        }

        private void AddWeaponOwnershipCompactFilterRow()
        {
            int allCount = 0;
            int ownedCount = 0;
            foreach (WeaponDef def in WeaponCatalogue.All)
            {
                if (!ItemOrigin.Passes(weaponsFilter, ItemOrigin.ForWeapon(def))
                    || !GarageStock.IsWeaponStocked(def, currentTown, WeaponLoadoutStore.OwnedCount(def.Id) > 0))
                {
                    continue;
                }
                if (selectedWeaponRole.HasValue && def.Role != selectedWeaponRole.Value)
                {
                    continue;
                }
                if (selectedWeaponPurpose.HasValue
                    && ItemPurposes.ForWeapon(def)
                        != selectedWeaponPurpose.Value)
                {
                    continue;
                }
                allCount++;
                if (WeaponLoadoutStore.OwnedCount(def.Id) > 0)
                {
                    ownedCount++;
                }
            }
            AddBuyableOwnershipCompactFilterRow(weaponOwnershipFilter,
                allCount, ownedCount, allCount, delegate (VehicleOrigin.OwnershipFilter filter)
                {
                    weaponOwnershipFilter = filter;
                    if (filter == VehicleOrigin.OwnershipFilter.Owned
                        && ownedCount == 0)
                    {
                        selectedWeaponRole = null;
                    }
                    RefreshTab();
                });
        }

        private void AddItemOriginCompactFilterRow()
        {
            // Build #374 (Jesse): Commodities also offers Deep
            // (missing since the Deep shop import — Deep goods
            // only showed under All) and Space Cmdr (new wares).
            ItemOriginFilter[] options = currentTab == GarageTab.Trading
                ? new ItemOriginFilter[]
                {
                    ItemOriginFilter.All, ItemOriginFilter.BuiltInGame,
                    ItemOriginFilter.GoF2, ItemOriginFilter.GoF1,
                    ItemOriginFilter.Deep, ItemOriginFilter.SpaceCommander
                }
                : currentTab == GarageTab.Equipment
                ? new ItemOriginFilter[]
                {
                    ItemOriginFilter.All, ItemOriginFilter.GroundFire,
                    ItemOriginFilter.GoF2, ItemOriginFilter.GoF1,
                    ItemOriginFilter.Deep
                }
                : new ItemOriginFilter[]
                {
                    // Build #452 (Jesse): GroundFire scatter
                    // guns — GroundFire chip on Weapons too.
                    ItemOriginFilter.All, ItemOriginFilter.GroundFire,
                    ItemOriginFilter.GoF2, ItemOriginFilter.GoF1,
                    ItemOriginFilter.Deep
                };
            string[] labels = new string[options.Length];
            System.Action<int>[] actions = new System.Action<int>[options.Length];
            int active = 0;
            for (int i = 0; i < options.Length; i++)
            {
                ItemOriginFilter option = options[i];
                labels[i] = ItemOrigin.Label(option);
                actions[i] = delegate { SetItemFilter(option); };
                if (option == CurrentItemFilter()) active = i;
            }
            AddCompactFilterRow(labels, active, actions);
        }

        // Build #365 (Jesse, 2026-12-11): choose the quantity of
        // any hangar purchase except vehicles — "Allow the user
        // to choose quantity of any purchase from the hangar
        // except for vehicles". One shared mode (x1 / x5 / x10 /
        // MAX, the commodities selector extended with x10) drives
        // weapons, equipment, commodities and upgrade levels.
        // Wingmen already have their own quantity stepper;
        // vehicles and mod vehicles stay single purchases with
        // no quantity control. The row scrolls with the list
        // (compact filter-row pattern), so the list stays tall.
        private void AddPurchaseQuantityRow()
        {
            int[] modes = new int[] { 1, 5, 10, QtyMax };
            string[] labels = new string[]
            {
                "Qty x1", "x5", "x10", "MAX"
            };
            System.Action<int>[] actions = new System.Action<int>[modes.Length];
            int active = 0;
            for (int i = 0; i < modes.Length; i++)
            {
                int mode = modes[i];
                actions[i] = delegate { SetPurchaseQtyMode(mode); };
                if (mode == selectedQtyMode) active = i;
            }
            AddCompactFilterRow(labels, active, actions);
        }

        private void SetPurchaseQtyMode(int mode)
        {
            selectedQtyMode = mode;
            // Rebuild so every BUY label shows the chosen
            // quantity and its total price.
            RefreshTabPreservingScroll();
        }

        /// <summary>Build #365: copies of a weapon/equipment item
        /// one BUY tap purchases at the chosen quantity. MAX is
        /// the max affordable, capped at GearQtyMaxCap per tap
        /// (gear cargo has no tonnage cap). A fixed quantity the
        /// player cannot fully afford buys the affordable subset
        /// — credits are charged only per copy received.</summary>
        private int GearQtyForBuy(int price)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || price <= 0)
            {
                return price <= 0 ? 1 : 0;
            }
            long affordable = gameManager.Credits / price;
            if (selectedQtyMode == QtyMax)
            {
                return (int)Math.Min(affordable, GearQtyMaxCap);
            }
            return (int)Math.Min(selectedQtyMode, affordable);
        }

        /// <summary>Build #365: BUY button label with the chosen
        /// quantity and total price ("BUY x5 · 500 cr"). x1 keeps
        /// the plain label; MAX shows the copy count it resolves
        /// to right now.</summary>
        private string GearBuyLabel(int price)
        {
            if (selectedQtyMode == 1)
            {
                return "BUY " + price + " cr";
            }
            if (selectedQtyMode == QtyMax)
            {
                int qty = GearQtyForBuy(price);
                return qty > 0
                    ? "BUY MAX x" + qty + " · " + ((long)qty * price) + " cr"
                    : "BUY MAX · " + price + " cr ea";
            }
            return "BUY x" + selectedQtyMode + " · "
                + ((long)selectedQtyMode * price) + " cr";
        }

        // Build #354: old bottom row removed — DEST / SHIP VIEW /
        // LEAVE live in BuildGoF2BottomBar.

        // 2026-12-02 (Jesse): DEST from inside the hangar — opens
        // the HUD's destination picker (MobileControls). The click
        // SFX comes from CreateButton, like every garage button.
        private void OnDestClicked()
        {
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.OpenDestPickerFromGarage();
            }
        }

        // Build #367 (Jesse): KAHDOR from inside the hangar —
        // opens the HUD's Kahdor picker from the garage; a row
        // pick leaves first, then jumps (MobileControls).
        private void OnKahdorClicked()
        {
            if (MobileControls.IsCreated)
            {
                MobileControls.Instance.OpenKahdorPickerFromGarage();
            }
        }

        /// <summary>Build #463 (Jesse): show a docked voice's
        /// profile picture (station control / repair engineer)
        /// for `seconds` after `delaySeconds` — the docking-voice
        /// scheduler's line offset, so the picture matches the
        /// spoken line. Shows on whichever docked surface is up
        /// (hangar header or station screen); a new call replaces
        /// the current picture. Missing texture = no picture.</summary>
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
            Texture2D texture;
            if (!voicePortraitCache.TryGetValue(resource, out texture))
            {
                texture = Resources.Load<Texture2D>(resource);
                voicePortraitCache[resource] = texture;
            }
            if (texture == null)
            {
                voicePortraitRoutine = null;
                yield break;
            }
            if (headerVoicePortrait != null)
            {
                headerVoicePortrait.texture = texture;
                headerVoicePortrait.gameObject.SetActive(true);
            }
            if (stationVoicePortrait != null)
            {
                stationVoicePortrait.texture = texture;
                stationVoicePortrait.gameObject.SetActive(true);
            }
            yield return new WaitForSecondsRealtime(seconds);
            if (headerVoicePortrait != null)
            {
                headerVoicePortrait.gameObject.SetActive(false);
            }
            if (stationVoicePortrait != null)
            {
                stationVoicePortrait.gameObject.SetActive(false);
            }
            voicePortraitRoutine = null;
        }

        private void BuildHeader(Transform parent)
        {
            GameObject headerGO = new GameObject("Header", typeof(RectTransform));
            headerGO.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = headerGO.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            LayoutElement headerSize = headerGO.AddComponent<LayoutElement>();
            headerSize.minHeight = 60f;
            headerSize.flexibleHeight = 0f;

            // Build #463 (Jesse): docked voice portrait slot at
            // the header's left; hidden until a docked voice line
            // plays (ShowVoicePortrait).
            GameObject voicePortraitObj = new GameObject("VoicePortrait");
            voicePortraitObj.transform.SetParent(headerGO.transform, false);
            headerVoicePortrait = voicePortraitObj.AddComponent<RawImage>();
            headerVoicePortrait.raycastTarget = false;
            LayoutElement voicePortraitSize =
                voicePortraitObj.AddComponent<LayoutElement>();
            voicePortraitSize.minWidth = 56f;
            voicePortraitSize.preferredWidth = 56f;
            voicePortraitSize.minHeight = 56f;
            voicePortraitSize.preferredHeight = 56f;
            voicePortraitObj.SetActive(false);

            headerText = CreateText(headerGO.transform, "Hangar", 26, textColor, TextAnchor.MiddleLeft);
            LayoutElement titleSize = headerText.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;
            titleSize.minHeight = 56f;
            // Build #354: credits/cargo + SAVE moved to the GoF2
            // bottom bar; header keeps title + CLOSE.

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20, closeColor, CloseGarage);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 120f;
            closeSize.minHeight = 56f;
        }

        // 2026-12-01 (Jesse): save from inside the hangar — the pause
        // menu's SAVE button is unreachable here (the garage canvas
        // sits above the touch canvas and its dim panel blocks
        // touches), so the header carries its own SAVE. It opens the
        // shared slot picker (SaveSlotPicker) instead of saving
        // straight to the active slot — tapping a slot saves there
        // and makes it the active slot; CLOSE cancels with nothing
        // written. The confirmation goes to the garage message bar.
        private void OnSaveClicked()
        {
            SaveSlotPicker.Instance.Show(
                slot => ShowMessage("Game saved to slot " + slot + "."));
        }

        // Build #369 (Jesse): LOAD right of SAVE in the hangars.
        // Opens the existing SaveSlotUI load screen (the main
        // menu CONTINUE slots/flow, autosave row included) above
        // the garage canvas; cancelling returns here still
        // docked, and a successful load closes this hangar
        // cleanly before the loaded state applies (SaveSlotUI).
        private void OnLoadClicked()
        {
            SaveSlotUI.Instance.ShowForLoadFromGarage();
        }

        private void BuildTabRow(Transform parent)
        {
            GameObject tabGO = new GameObject("TabRow", typeof(RectTransform));
            tabGO.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = tabGO.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            LayoutElement tabSize = tabGO.AddComponent<LayoutElement>();
            tabSize.minHeight = 64f;
            tabSize.flexibleHeight = 0f;

            // Build #354 GoF2 top tabs. Build #355 (Jesse): the
            // Mods tab (mod browser/import) is labelled Mods,
            // content unchanged, and Ship is renamed Ship/Vehicle.
            // Store groups the old tabs behind RefreshCategoryRow;
            // Services opens Upgrades directly (build #436). Build #362: Storage shows at
            // the Kaamo Club hangar in BOTH states (owned and
            // pirates-present) — the dialog holds the owned /
            // pirates toggle and storage stays accessible after
            // the club has been owned once. Nowhere else.
            // Build #438 (Jesse): no top-level Commodities tab —
            // commodities are under Store (fourth Store group).
            // Build #472 (Jesse): top-level Cargo tab — view
            // the hold and sell from it without digging
            // through Ship/Vehicle categories.
            string[] labels = new string[] { "Ship/Vehicle", "Store", "Cargo", "Mods", "Paint", "Wingmen", "Services", "Storage" };
            GarageTab[] targets = new GarageTab[] {
                GarageTab.Ship, GarageTab.Vehicles, GarageTab.Cargo,
                GarageTab.Mods, GarageTab.Paint, GarageTab.Wingmen,
                GarageTab.Upgrades, GarageTab.Ship };
            for (int i = 0; i < labels.Length; i++)
            {
                GarageTab tab = targets[i];
                bool isStorage = labels[i] == "Storage";
                // Build #355: 18 px tab text (was 20) so the
                // longer Ship/Vehicle label fits even in the
                // narrowed SHIP VIEW panel; see flexibleWidth below.
                Button button = CreateButton(tabGO.transform, labels[i], 17, buttonNormal,
                    delegate
                    {
                        if (isStorage)
                        {
                            KaamoClubStorageUI.OpenStoragePanel();
                        }
                        else
                        {
                            ShowTab(tab, true);
                        }
                    });
                LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
                size.minHeight = 60f;
                // Build #355: Ship/Vehicle tab is wider than the
                // rest (1.45x) so its label fits at 18 px in both
                // panel widths (full ~202 px, SHIP VIEW ~135 px;
                // other tabs ~140 / ~93 px, widest label Wingmen).
                // (Build #438: the wider Commodities tab is gone
                // with the tab itself — commodities under Store.)
                // Build #472: eight tabs — Ship/Vehicle 1.35x,
                // 17 px text, so every label still fits both
                // panel widths with no overlap.
                size.flexibleWidth = i == 0 ? 1.35f : 1f;
                tabButtons.Add(button);
                primaryTabTargets.Add(tab);
                if (isStorage) storageTabButton = button;
            }
        }

        private void BuildContentScroll(Transform parent)
        {
            GameObject scrollGO = new GameObject("ContentScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(parent, false);
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            // 2026-12-04 (build 84): the content scroll is the
            // panel's flex row — it takes whatever height is left
            // after the fixed rows, and shrinks to 80 on the
            // crowded tabs. Its old 200 floor was a hard minimum
            // the layout could never go below, so on the Vehicles
            // tab (fixed rows 430 + gaps 30 + padding 20 = 480)
            // the stack totalled 680 against a 613 panel and the
            // bottom row (DEST / FULL SCREEN / LEAVE) hung 67
            // units below the screen, half cut off. At 80 the
            // stack fits every tab (Vehicles 560, Trading 570)
            // and the scroll still expands to fill the panel on
            // the roomy tabs (flexibleHeight is already 1).
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 80f;

            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            // 2026-11-29 fix3 ROOT CAUSE: this viewport used a
            // stencil-based Mask. On Jesse's phone (fix2) the ENTIRE
            // scroll content drew nothing on every tab — the content
            // area was pixel-flat empty (mean ~26, stdev 0.0–1.0 in
            // the screenshots) — while every unmasked sibling (header,
            // tab row, trading bar, message bar) rendered fine. The
            // rows ARE built (the fix2 diagnostic row is skipped only
            // when rowsBuilt > 0, and every path to it is guarded), and
            // the layout is proven correct in the headless repro, so the
            // failure is the Mask's stencil clipping path on this
            // device/build, not data, layout or row construction.
            // RectMask2D clips by rectangle in canvas space and needs
            // no stencil buffer, so it cannot fail that way. The
            // viewport Image stays (alpha 0) as the ScrollRect's drag /
            // raycast target. Same swap in MissionBoardUI (embedded in
            // the Missions tab); CreditsUI + ModBrowserUI share the
            // pattern and need the same swap in their own builds.
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup contentLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(4, 4, 4, 4);
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            contentRoot = contentGO.transform;
            // fix3: kept for FinalizeContent (layout rebuild, scroll
            // reset, layout-state log after every tab build).
            contentScroll = scroll;
            contentViewport = viewportRect;
            BuildContentScrollbar(scrollGO, scroll);
        }

        // Visible scrollbar for the content scroll (2026-12-02,
        // Jesse): the paint tab's CUSTOM COLOUR row sat below the
        // fold with nothing to say the list scrolled, so the wheel
        // looked missing in build #11. Same dark-track / orange-
        // handle language as the Model Settings list scrollbar.
        // The track overlays the right 14 px of the viewport (a
        // sibling of the viewport, so the RectMask2D never clips
        // it); rows keep their full width underneath. Permanent —
        // auto-hide would defeat the point. Applies to every tab,
        // not just Paint — the vehicle list is long too.
        private void BuildContentScrollbar(GameObject scrollGO, ScrollRect scroll)
        {
            GameObject barGO = new GameObject("ContentScrollbar", typeof(RectTransform));
            barGO.transform.SetParent(scrollGO.transform, false);
            Image trackImage = barGO.AddComponent<Image>();
            trackImage.color = rowColor;
            RectTransform barRect = barGO.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(1f, 0.5f);
            barRect.offsetMin = new Vector2(-14f, 0f);
            barRect.offsetMax = new Vector2(0f, 0f);
            Scrollbar scrollbar = barGO.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.transition = Selectable.Transition.None;

            GameObject slidingGO = new GameObject("Sliding Area", typeof(RectTransform));
            slidingGO.transform.SetParent(barGO.transform, false);
            RectTransform slidingRect = slidingGO.GetComponent<RectTransform>();
            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;
            slidingRect.offsetMin = Vector2.zero;
            slidingRect.offsetMax = Vector2.zero;

            GameObject handleGO = new GameObject("Handle", typeof(RectTransform));
            handleGO.transform.SetParent(slidingGO.transform, false);
            Image handleImage = handleGO.AddComponent<Image>();
            handleImage.color = sellColor;
            RectTransform handleRect = handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;

            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        private void BuildTradingBar(Transform parent)
        {
            tradingBar = new GameObject("TradingBar", typeof(RectTransform));
            tradingBar.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = tradingBar.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            LayoutElement barSize = tradingBar.AddComponent<LayoutElement>();
            barSize.minHeight = 76f;
            barSize.flexibleHeight = 0f;
            Image barImage = tradingBar.AddComponent<Image>();
            barImage.color = rowColor;

            tradingSelectionText = CreateText(tradingBar.transform, "", 22, textColor, TextAnchor.MiddleLeft);
            LayoutElement selectionSize = tradingSelectionText.gameObject.AddComponent<LayoutElement>();
            selectionSize.flexibleWidth = 1f;
            selectionSize.minHeight = 64f;

            qty1Button = CreateButton(tradingBar.transform, "x1", 22, buttonNormal, delegate { SetQtyMode(1); });
            AddFixedSize(qty1Button.gameObject, 64f, 64f);
            qty5Button = CreateButton(tradingBar.transform, "x5", 22, buttonNormal, delegate { SetQtyMode(5); });
            AddFixedSize(qty5Button.gameObject, 64f, 64f);
            qty10Button = CreateButton(tradingBar.transform, "x10", 22, buttonNormal, delegate { SetQtyMode(10); });
            AddFixedSize(qty10Button.gameObject, 64f, 64f);
            qtyMaxButton = CreateButton(tradingBar.transform, "MAX", 22, buttonNormal, delegate { SetQtyMode(QtyMax); });
            AddFixedSize(qtyMaxButton.gameObject, 80f, 64f);

            tradeBuyButton = CreateButton(tradingBar.transform, "BUY", 24, buyColor, null);
            AddFixedSize(tradeBuyButton.gameObject, 110f, 64f);
            // 2026-12-07 (Jesse, build #233): hold to buy — the
            // trigger owns the purchase (one on tap, repeated on
            // hold); the button's onClick keeps only the click SFX.
            // Each repeat buys the selected quantity (x1 / x5 / MAX);
            // repeats stop when TradeQtyForBuy() hits 0 (no credits
            // or no cargo room). Build #238: the repeat is the quiet
            // buy (no tab rebuild — the trading bar is persistent, so
            // RefreshTradingBar shows the Owned count live) and the
            // hold flushes once at the end.
            AttachHoldToBuy(tradeBuyButton, TradeBuy, TradeBuyRepeat, () => TradeQtyForBuy() > 0, FlushHoldBuys);
            tradeSellButton = CreateButton(tradingBar.transform, "SELL", 24, sellColor, TradeSell);
            AddFixedSize(tradeSellButton.gameObject, 110f, 64f);

            tradingBar.SetActive(false);
        }

        // ------------------------------------------------------------------
        // Collapsible filter/category rows (2026-12-05, build #137)
        // ------------------------------------------------------------------

        /// <summary>2026-12-05 (Jesse, build #137): one collapsible
        /// filter/category row. The toggle is a narrow "+"/"-" button at
        /// the row's left (ASCII on purpose — the built-in font's
        /// chevron glyphs are not guaranteed to render); the collapsed
        /// label shows the active selection and is only visible while
        /// collapsed. Collapsing is layout-only: it never calls
        /// RefreshTab / ShowTab / FinalizeContent and never touches the
        /// selection, so the scroll position is preserved and the
        /// filter is unchanged.</summary>
        private class CollapsibleFilterRow
        {
            public string prefKey;
            public GameObject rowGO;
            public LayoutElement rowSize;
            public Button toggle;
            public Text toggleText;
            public Text collapsedLabel;
            public readonly List<GameObject> chips = new List<GameObject>();
            public GameObject viewportGO; // subcategory strips only: the ScrollRect viewport (the chips live inside it)
            public Func<string> collapsedText;
            public bool collapsed;
        }

        private CollapsibleFilterRow BeginCollapsibleRow(GameObject rowGO, LayoutElement rowSize, string prefKey, Func<string> collapsedText)
        {
            CollapsibleFilterRow row = new CollapsibleFilterRow();
            row.prefKey = prefKey;
            row.rowGO = rowGO;
            row.rowSize = rowSize;
            row.collapsedText = collapsedText;
            row.collapsed = PlayerPrefs.GetInt(prefKey, 0) == 1;
            // Toggle first, so it sits at the row's left of the chips
            // in both states. 44 px wide, 28 px min height, stretches
            // to the row height while expanded.
            row.toggle = CreateButton(rowGO.transform, row.collapsed ? "+" : "-", 18, buttonNormal,
                delegate { ToggleFilterRow(row); });
            LayoutElement toggleSize = row.toggle.gameObject.AddComponent<LayoutElement>();
            toggleSize.minWidth = FilterToggleWidth;
            toggleSize.minHeight = FilterRowCollapsedHeight;
            toggleSize.flexibleWidth = 0f;
            toggleSize.flexibleHeight = 1f;
            row.toggleText = row.toggle.GetComponentInChildren<Text>();
            // Collapsed label — second child, fills the row while
            // collapsed, hidden while expanded (the chips show the
            // selection then).
            Text label = CreateText(rowGO.transform, "", 16, textColor, TextAnchor.MiddleLeft);
            LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.flexibleWidth = 1f;
            labelSize.minHeight = FilterRowCollapsedHeight;
            row.collapsedLabel = label;
            row.collapsedLabel.gameObject.SetActive(false);
            return row;
        }

        private CollapsibleFilterRow BeginCollapsibleStrip(GameObject stripGO, LayoutElement stripSize, GameObject viewportGO, string prefKey, Func<string> collapsedText)
        {
            CollapsibleFilterRow row = new CollapsibleFilterRow();
            row.prefKey = prefKey;
            row.rowGO = stripGO;
            row.rowSize = stripSize;
            row.viewportGO = viewportGO;
            row.collapsedText = collapsedText;
            row.collapsed = PlayerPrefs.GetInt(prefKey, 0) == 1;
            // The strip is a ScrollRect, not a layout group — the
            // toggle and label are anchored children: toggle 44 px at
            // the left, label filling the rest. The viewport starts
            // 44 px in so the chips never slide under the toggle.
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            if (viewportRect != null)
            {
                viewportRect.offsetMin = new Vector2(FilterToggleWidth, viewportRect.offsetMin.y);
            }
            row.toggle = CreateButton(stripGO.transform, row.collapsed ? "+" : "-", 18, buttonNormal,
                delegate { ToggleFilterRow(row); });
            RectTransform toggleRect = row.toggle.GetComponent<RectTransform>();
            toggleRect.anchorMin = new Vector2(0f, 0f);
            toggleRect.anchorMax = new Vector2(0f, 1f);
            toggleRect.offsetMin = Vector2.zero;
            toggleRect.offsetMax = new Vector2(FilterToggleWidth, 0f);
            row.toggleText = row.toggle.GetComponentInChildren<Text>();
            Text label = CreateText(stripGO.transform, "", 16, textColor, TextAnchor.MiddleLeft);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = new Vector2(FilterToggleWidth + 6f, 0f);
            labelRect.offsetMax = Vector2.zero;
            row.collapsedLabel = label;
            row.collapsedLabel.gameObject.SetActive(false);
            return row;
        }

        private void ApplyFilterRowCollapsed(CollapsibleFilterRow row)
        {
            if (row == null)
            {
                return;
            }
            if (row == itemOriginRow)
            {
                // The item row's chips are also gated by their tab
                // option — RefreshItemFilterBar owns chip visibility
                // there and re-applies option + collapsed together,
                // so an option-hidden chip (e.g. Deep on Trading)
                // never comes back when the row expands.
                RefreshItemFilterBar();
            }
            else
            {
                for (int i = 0; i < row.chips.Count; i++)
                {
                    if (row.chips[i] != null)
                    {
                        row.chips[i].SetActive(!row.collapsed);
                    }
                }
            }
            if (row.viewportGO != null)
            {
                row.viewportGO.SetActive(!row.collapsed);
            }
            if (row.collapsedLabel != null)
            {
                row.collapsedLabel.gameObject.SetActive(row.collapsed);
                if (row.collapsed && row.collapsedText != null)
                {
                    row.collapsedLabel.text = row.collapsedText();
                }
            }
            if (row.rowSize != null)
            {
                row.rowSize.minHeight = row.collapsed ? FilterRowCollapsedHeight : FilterRowExpandedHeight;
            }
            if (row.toggleText != null)
            {
                row.toggleText.text = row.collapsed ? "+" : "-";
            }
        }

        private void ToggleFilterRow(CollapsibleFilterRow row)
        {
            if (row == null)
            {
                return;
            }
            // Layout-only: no RefreshTab / ShowTab / FinalizeContent —
            // the content scroll keeps its position (the row-tap
            // scroll-jump fix pattern: only in-tab rebuilds preserve,
            // and this is not a rebuild at all). Collapsing never
            // changes the selection — the filter fields are untouched.
            row.collapsed = !row.collapsed;
            PlayerPrefs.SetInt(row.prefKey, row.collapsed ? 1 : 0);
            PlayerPrefs.Save();
            ApplyFilterRowCollapsed(row);
        }

        private void RefreshFilterRowLabels()
        {
            // Every collapsed row's header re-reads the live selection,
            // so a collapsed header is never stale after a filter reset
            // (OpenGarage resets all filters to All) or a pick on
            // another tab. Null-safe: rows are built in Awake, but the
            // refreshes also run from the builders themselves.
            ApplyFilterRowLabel(vehicleOriginRow0);
            ApplyFilterRowLabel(vehicleOriginRow1);
            ApplyFilterRowLabel(vehicleOwnershipRow);
            ApplyFilterRowLabel(itemOriginRow);
            ApplyFilterRowLabel(weaponsSubcatRow);
            ApplyFilterRowLabel(equipmentSubcatRow);
            ApplyFilterRowLabel(tradingSubcatRow);
        }

        private void ApplyFilterRowLabel(CollapsibleFilterRow row)
        {
            if (row == null || row.collapsedLabel == null || row.collapsedText == null)
            {
                return;
            }
            row.collapsedLabel.text = row.collapsedText();
        }

        private string OriginRowCollapsedText(int rowIndex)
        {
            // The active origin shows on its own row's header; the
            // other origin row's header reads just "Origin" (its chips
            // hold no selection). Row 0 holds FilterCategories[0..6),
            // row 1 the rest — same split as BuildVehicleFilterBar.
            int start = rowIndex == 0 ? 0 : 6;
            int end = rowIndex == 0 ? 6 : VehicleOrigin.FilterCategories.Length;
            for (int i = start; i < end; i++)
            {
                if (VehicleOrigin.FilterCategories[i] == selectedVehicleCategory)
                {
                    return "Origin: " + VehicleOrigin.Label(selectedVehicleCategory);
                }
            }
            return "Origin";
        }

        private string OwnershipRowCollapsedText()
        {
            CountOwnership(out int ownedCount, out int forSaleCount, out int dockedCount, out int allCount);
            return OwnershipChipLabel(selectedOwnershipFilter, ownedCount, forSaleCount, dockedCount, allCount);
        }

        private string ItemOriginRowCollapsedText()
        {
            return "Origin: " + ItemOrigin.Label(CurrentItemFilter());
        }

        private string WeaponsSubcatCollapsedText()
        {
            if (weaponFittedOnly)
            {
                return "Role: FITTED";
            }
            if (selectedWeaponPurpose.HasValue)
            {
                return "Purpose: "
                    + ItemPurposes.Label(selectedWeaponPurpose.Value);
            }
            if (!selectedWeaponRole.HasValue)
            {
                return "Role: All";
            }
            switch (selectedWeaponRole.Value)
            {
                case WeaponRole.Primary: return "Role: PRIMARY";
                case WeaponRole.Secondary: return "Role: SECONDARY";
                default: return "Role: TURRETS";
            }
        }

        private string EquipmentSubcatCollapsedText()
        {
            if (equipmentFittedOnly)
            {
                return "Category: FITTED";
            }
            if (selectedEquipmentPurpose.HasValue)
            {
                return "Purpose: "
                    + ItemPurposes.Label(selectedEquipmentPurpose.Value);
            }
            if (selectedEquipmentCategory.HasValue)
            {
                return "Category: " + EquipmentCategoryLabel(selectedEquipmentCategory.Value);
            }
            return "Category: All";
        }

        private string TradingSubcatCollapsedText()
        {
            if (selectedTradingCategory.HasValue)
            {
                return "Goods: " + CommodityData.TradeCategoryLabel(selectedTradingCategory.Value);
            }
            return "Goods: All";
        }


        // 2026-12-24 (Jesse): vehicle search bar — type a vehicle
        // name and the Vehicles list narrows to matches (composes
        // with the origin category + ownership filters). Fixed
        // sibling above the content scroll like the filter bars,
        // so ClearContent never destroys it and the field keeps
        // its text/focus across list rebuilds. Shown only on the
        // Vehicles detail list (ShowTab toggles it).
        private void BuildVehicleSearchBar(Transform parent)
        {
            vehicleSearchBar = new GameObject("VehicleSearchBar", typeof(RectTransform));
            vehicleSearchBar.transform.SetParent(parent, false);
            HorizontalLayoutGroup layout = vehicleSearchBar.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            LayoutElement barSize = vehicleSearchBar.AddComponent<LayoutElement>();
            barSize.minHeight = 60f;
            barSize.flexibleHeight = 0f;
            Image barImage = vehicleSearchBar.AddComponent<Image>();
            barImage.color = rowColor;

            Text label = CreateText(vehicleSearchBar.transform, "SEARCH", 18,
                textColor, TextAnchor.MiddleCenter);
            AddFixedSize(label.gameObject, 96f, 48f);

            GameObject fieldGO = new GameObject("VehicleSearch",
                typeof(RectTransform), typeof(Image), typeof(InputField));
            fieldGO.transform.SetParent(vehicleSearchBar.transform, false);
            fieldGO.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 1f);
            LayoutElement fieldSize = fieldGO.AddComponent<LayoutElement>();
            fieldSize.flexibleWidth = 1f;
            fieldSize.minHeight = 48f;
            Text fieldText = CreateText(fieldGO.transform, "", 22,
                textColor, TextAnchor.MiddleLeft);
            RectTransform fieldTextRect = fieldText.GetComponent<RectTransform>();
            fieldTextRect.anchorMin = Vector2.zero;
            fieldTextRect.anchorMax = Vector2.one;
            fieldTextRect.offsetMin = new Vector2(12f, 0f);
            fieldTextRect.offsetMax = new Vector2(-12f, 0f);
            Text placeholder = CreateText(fieldGO.transform,
                "Search vehicle name...", 22,
                new Color(0.55f, 0.6f, 0.7f, 1f), TextAnchor.MiddleLeft);
            RectTransform placeholderRect = placeholder.GetComponent<RectTransform>();
            placeholderRect.anchorMin = Vector2.zero;
            placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = new Vector2(12f, 0f);
            placeholderRect.offsetMax = new Vector2(-12f, 0f);
            vehicleSearchInput = fieldGO.GetComponent<InputField>();
            vehicleSearchInput.textComponent = fieldText;
            vehicleSearchInput.placeholder = placeholder;
            vehicleSearchInput.characterLimit = 40;
            vehicleSearchInput.onEndEdit.AddListener(delegate (string value)
            {
                ApplyVehicleSearch(value);
            });

            Button searchButton = CreateButton(vehicleSearchBar.transform,
                "SEARCH", 18, buyColor, delegate
                {
                    ApplyVehicleSearch(vehicleSearchInput != null
                        ? vehicleSearchInput.text : "");
                });
            AddFixedSize(searchButton.gameObject, 130f, 48f);
            Button clearButton = CreateButton(vehicleSearchBar.transform,
                "CLEAR", 18, buttonNormal, delegate
                {
                    if (vehicleSearchInput != null) vehicleSearchInput.text = "";
                    ApplyVehicleSearch("");
                });
            AddFixedSize(clearButton.gameObject, 110f, 48f);
            vehicleSearchBar.SetActive(false);
        }

        private void ApplyVehicleSearch(string value)
        {
            vehicleSearchText = (value ?? "").Trim();
            if (currentTab == GarageTab.Vehicles)
            {
                RefreshTab();
            }
        }

        private bool MatchesVehicleSearch(string displayName)
        {
            if (string.IsNullOrEmpty(vehicleSearchText)) return true;
            return displayName != null
                && displayName.IndexOf(vehicleSearchText,
                    System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool MatchesVehicleSearch(VehicleId id)
        {
            if (string.IsNullOrEmpty(vehicleSearchText)) return true;
            VehicleData data = VehicleData.Get(id);
            return data != null && MatchesVehicleSearch(data.DisplayName);
        }

        private void BuildVehicleFilterBar(Transform parent)
        {
            // 2026-11-30 (Jesse): origin filter chips on the Vehicles
            // tab — "All" plus one chip per origin (VehicleOrigin.cs).
            // Fixed bar above the scroll list, shown only for the
            // Vehicles tab (ShowTab toggles it, like the trading bar).
            // Two rows so every chip stays thumb-sized and readable:
            // row 1 the games, row 2 Downloaded / Made by Jesse /
            // Built in-game / Imported mods. The panel is ~600 px wide
            // and a single row of 11 chips would clip ("Space
            // Commander", "Made by Jesse") at any readable font.
            // 2026-12-03 (Jesse, build #78): a third row holds the
            // ownership filter (All vehicles / Owned / For Sale), so
            // the bar is 192 px tall (3 x 60 px rows + 2 x 6 px gaps).
            // 2026-12-04 (build 84): was 198 — 6 px of dead space
            // (the comment's own math is 192); trimmed so the
            // crowded tabs have more room for the content scroll.
            // 2026-12-05 (Jesse, build #137): each row collapses to
            // 28 px, so the floor is now 3 x 28 + 2 x 6 = 96
            // (minHeight); expanded the bar is still 192.
            vehicleFilterBar = new GameObject("VehicleFilterBar", typeof(RectTransform));
            vehicleFilterBar.transform.SetParent(parent, false);
            VerticalLayoutGroup barLayout = vehicleFilterBar.AddComponent<VerticalLayoutGroup>();
            barLayout.spacing = 6f;
            barLayout.childControlWidth = true;
            barLayout.childControlHeight = true;
            barLayout.childForceExpandWidth = true;
            barLayout.childForceExpandHeight = false;
            LayoutElement barSize = vehicleFilterBar.AddComponent<LayoutElement>();
            barSize.minHeight = 96f;
            barSize.flexibleHeight = 0f;
            Image barImage = vehicleFilterBar.AddComponent<Image>();
            barImage.color = rowColor;

            VehicleOrigin.OriginCategory[] categories = VehicleOrigin.FilterCategories;
            for (int row = 0; row < 2; row++)
            {
                GameObject rowGO = new GameObject("FilterRow" + row, typeof(RectTransform));
                rowGO.transform.SetParent(vehicleFilterBar.transform, false);
                HorizontalLayoutGroup rowLayout = rowGO.AddComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 6f;
                rowLayout.childControlWidth = true;
                rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = true;
                rowLayout.childForceExpandHeight = true;
                LayoutElement rowSize = rowGO.AddComponent<LayoutElement>();
                rowSize.minHeight = 60f;
                rowSize.flexibleHeight = 0f;
                // 2026-12-05 (Jesse, build #137): collapse toggle
                // first, so it sits at the row's left in both states.
                int rowCopy = row;
                CollapsibleFilterRow filterRow = BeginCollapsibleRow(rowGO, rowSize,
                    row == 0 ? FilterCollapsedVehicleOrigin0Key : FilterCollapsedVehicleOrigin1Key,
                    delegate { return OriginRowCollapsedText(rowCopy); });
                if (row == 0)
                {
                    vehicleOriginRow0 = filterRow;
                }
                else
                {
                    vehicleOriginRow1 = filterRow;
                }
                int start = row == 0 ? 0 : 6;
                int end = row == 0 ? 6 : categories.Length;
                for (int i = start; i < end; i++)
                {
                    VehicleOrigin.OriginCategory category = categories[i];
                    Button chip = CreateButton(rowGO.transform, VehicleOrigin.Label(category), 16, buttonNormal,
                        delegate { SetVehicleCategory(category); });
                    LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                    chipSize.minHeight = 60f;
                    chipSize.flexibleWidth = 1f;
                    vehicleFilterButtons.Add(chip);
                    vehicleFilterCategories.Add(category);
                    filterRow.chips.Add(chip.gameObject);
                }
                ApplyFilterRowCollapsed(filterRow);
            }
            // 2026-12-03 (Jesse, build #78): third row — the ownership
            // filter. Three chips, same 60 px height and 6 px spacing
            // as the origin rows, sharing the row equally. Labels
            // carry live counts (refreshed in
            // RefreshVehicleFilterChips); the reset chip reads "All
            // vehicles" so it cannot be confused with the origin
            // row's "All" directly above it.
            GameObject ownershipRowGO = new GameObject("OwnershipFilterRow", typeof(RectTransform));
            ownershipRowGO.transform.SetParent(vehicleFilterBar.transform, false);
            HorizontalLayoutGroup ownershipRowLayout = ownershipRowGO.AddComponent<HorizontalLayoutGroup>();
            ownershipRowLayout.spacing = 6f;
            ownershipRowLayout.childControlWidth = true;
            ownershipRowLayout.childControlHeight = true;
            ownershipRowLayout.childForceExpandWidth = true;
            ownershipRowLayout.childForceExpandHeight = true;
            LayoutElement ownershipRowSize = ownershipRowGO.AddComponent<LayoutElement>();
            ownershipRowSize.minHeight = 60f;
            ownershipRowSize.flexibleHeight = 0f;
            // 2026-12-05 (Jesse, build #137): collapse toggle first,
            // same pattern as the origin rows above.
            vehicleOwnershipRow = BeginCollapsibleRow(ownershipRowGO, ownershipRowSize,
                FilterCollapsedVehicleOwnershipKey, OwnershipRowCollapsedText);
            VehicleOrigin.OwnershipFilter[] ownershipFilters = new VehicleOrigin.OwnershipFilter[]
            {
                VehicleOrigin.OwnershipFilter.All,
                VehicleOrigin.OwnershipFilter.Owned,
                VehicleOrigin.OwnershipFilter.ForSale,
                // Build #433 (Jesse): Docked Vehicles category.
                VehicleOrigin.OwnershipFilter.Docked
            };
            for (int i = 0; i < ownershipFilters.Length; i++)
            {
                VehicleOrigin.OwnershipFilter filter = ownershipFilters[i];
                VehicleOrigin.OwnershipFilter filterCopy = filter;
                Button chip = CreateButton(ownershipRowGO.transform, VehicleOrigin.OwnershipLabel(filter), 16, buttonNormal,
                    delegate { SetOwnershipFilter(filterCopy); });
                LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                chipSize.minHeight = 60f;
                chipSize.flexibleWidth = 1f;
                ownershipFilterButtons.Add(chip);
                ownershipFilterValues.Add(filter);
                vehicleOwnershipRow.chips.Add(chip.gameObject);
            }
            ApplyFilterRowCollapsed(vehicleOwnershipRow);
            vehicleFilterBar.SetActive(false);
            RefreshVehicleFilterChips();
        }

        private void RefreshVehicleFilterChips()
        {
            for (int i = 0; i < vehicleFilterButtons.Count && i < vehicleFilterCategories.Count; i++)
            {
                SetButtonColor(vehicleFilterButtons[i],
                    vehicleFilterCategories[i] == selectedVehicleCategory ? tabActiveColor : buttonNormal);
            }
            // 2026-12-03 (Jesse, build #78): ownership row — highlight
            // the active filter and refresh the live counts. Buy/sell
            // rebuilds the tab, and ShowTab refreshes the chips first,
            // so the counts follow every transaction with no stored state.
            CountOwnership(out int ownedCount, out int forSaleCount, out int dockedCount, out int allCount);
            for (int i = 0; i < ownershipFilterButtons.Count && i < ownershipFilterValues.Count; i++)
            {
                SetButtonColor(ownershipFilterButtons[i],
                    ownershipFilterValues[i] == selectedOwnershipFilter ? tabActiveColor : buttonNormal);
                SetChipLabel(ownershipFilterButtons[i],
                    OwnershipChipLabel(ownershipFilterValues[i], ownedCount, forSaleCount, dockedCount, allCount));
            }
            // 2026-12-05 (Jesse, build #137): the collapsed headers
            // re-read the live selection here too, so a header never
            // shows a stale filter after a pick or an OpenGarage reset.
            RefreshFilterRowLabels();
        }

        // 2026-12-03 (Jesse, build #78): live owned / for-sale
        // totals. Build #417 (Jesse): For Sale is what this
        // hangar actually stocks — at most 15 vehicles, except
        // the Void Boss and Kaamo Club hangars (unlimited) —
        // not the whole roster (Rustport read For Sale (385)).
        // All vehicles = owned (always listed) + for sale here.
        // Build #433 (Jesse): dockedCount = Docked Vehicles —
        // owned vehicles left docked at THIS hangar (the
        // build #416 docked-location record), built-ins + mods.
        // The current vehicle never counts: switching to a
        // vehicle clears its docked record.
        private void CountOwnership(out int ownedCount, out int forSaleCount,
            out int dockedCount, out int allCount)
        {
            ownedCount = 0;
            forSaleCount = 0;
            dockedCount = 0;
            allCount = 0;
            // v645 (Jesse, 2026-12-30): at the unlimited hangars
            // (Kaamo Club / Void Boss) EVERY vehicle is for sale,
            // owned ones included — slot 15 owns 653, so For Sale
            // showed only the 9 unowned. allCount stays the
            // non-double-counted All list (owned-here + unowned
            // stocked), so the All chip does not inflate.
            bool unlimited = GarageStock.UnlimitedVehicleStock(currentTown);
            foreach (VehicleId id in Enum.GetValues(typeof(VehicleId)))
            {
                if ((int)id >= 392 && (int)id <= 398) continue;
                if (IsOwned(id))
                {
                    // v496: Owned here only — current, docked
                    // here or stored here. Owned elsewhere is
                    // not carried/listed at this hangar.
                    if (GarageStock.IsOwnedHere(id, currentTown))
                    {
                        ownedCount++;
                        allCount++;
                    }
                    if (unlimited
                        && GarageStock.IsStocked(id, currentTown, true))
                        forSaleCount++;
                    if (IsDockedHere(id)
                        || KaamoClubStorage.IsVehicleStoredAt(id, currentTown))
                    {
                        dockedCount++;
                    }
                }
                else if (GarageStock.IsStocked(id, currentTown, false))
                {
                    forSaleCount++;
                    allCount++;
                }
            }
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                ModVehicleDef def = ModManager.Mods[i];
                if (def == null)
                {
                    continue;
                }
                if (ModManager.IsOwned(def.Id))
                {
                    if (GarageStock.IsModOwnedHere(def.Id, currentTown))
                    {
                        ownedCount++;
                        allCount++;
                    }
                    if (unlimited)
                        forSaleCount++;
                    if (IsModDockedHere(def)
                        || KaamoClubStorage.IsModStoredAt(def.Id, currentTown))
                    {
                        dockedCount++;
                    }
                }
                else if (GarageStock.IsModStocked(def, currentTown, false))
                {
                    forSaleCount++;
                    allCount++;
                }
            }
        }

        private static string OwnershipChipLabel(VehicleOrigin.OwnershipFilter filter, int ownedCount, int forSaleCount, int dockedCount, int allCount)
        {
            switch (filter)
            {
                case VehicleOrigin.OwnershipFilter.Owned: return "Owned (" + ownedCount + ")";
                case VehicleOrigin.OwnershipFilter.ForSale: return "For Sale (" + forSaleCount + ")";
                case VehicleOrigin.OwnershipFilter.Docked: return "Docked Vehicles (" + dockedCount + ")";
                default: return "All vehicles (" + allCount + ")";
            }
        }

        // Build #433 (Jesse): Docked Vehicles category — true
        // when this vehicle was left docked at this hangar.
        private bool IsDockedHere(VehicleId id)
        {
            TownId? docked = DockedTownOf(id);
            return docked.HasValue && docked.Value == currentTown;
        }

        private bool IsModDockedHere(ModVehicleDef def)
        {
            TownId? docked = DockedTownOfMod(def);
            return docked.HasValue && docked.Value == currentTown;
        }

        // Build #433: the vehicles ownership check with the
        // Docked category narrowed to this hangar; every other
        // filter keeps the live-ownership rule.
        private bool PassesVehicleOwnership(VehicleId id)
        {
            if (selectedOwnershipFilter == VehicleOrigin.OwnershipFilter.Docked)
            {
                return IsDockedHere(id)
                    || KaamoClubStorage.IsVehicleStoredAt(id, currentTown);
            }
            // v645 (Jesse): For Sale at Kaamo Club / Void Boss
            // lists every vehicle, owned or docked elsewhere
            // included. All/Owned keep the v496 docked-here rule.
            if (selectedOwnershipFilter == VehicleOrigin.OwnershipFilter.ForSale
                && GarageStock.UnlimitedVehicleStock(currentTown))
            {
                return true;
            }
            if (IsOwned(id)
                && !GarageStock.IsOwnedHere(id, currentTown))
            {
                return false;
            }
            return VehicleOrigin.PassesOwnership(IsOwned(id),
                selectedOwnershipFilter);
        }

        private bool PassesModOwnership(ModVehicleDef def)
        {
            if (selectedOwnershipFilter == VehicleOrigin.OwnershipFilter.Docked)
            {
                return IsModDockedHere(def)
                    || KaamoClubStorage.IsModStoredAt(def.Id, currentTown);
            }
            if (selectedOwnershipFilter == VehicleOrigin.OwnershipFilter.ForSale
                && GarageStock.UnlimitedVehicleStock(currentTown))
            {
                return true;
            }
            if (ModManager.IsOwned(def.Id)
                && !GarageStock.IsModOwnedHere(def.Id, currentTown))
            {
                return false;
            }
            return VehicleOrigin.PassesOwnership(ModManager.IsOwned(def.Id),
                selectedOwnershipFilter);
        }

        private static void SetChipLabel(Button button, string label)
        {
            if (button == null)
            {
                return;
            }
            Text labelText = button.GetComponentInChildren<Text>();
            if (labelText != null)
            {
                labelText.text = label;
            }
        }

        // 2026-11-30 (Jesse): picking a filter category rebuilds
        // the Vehicles tab showing only that origin, from the top
        // (a new list, so the scroll position is not preserved —
        // unlike buy/switch/sell, which keep it). The filter also
        // clears any hangar preview: the previewed vehicle may not
        // be in the filtered list, and its row — the only way to buy
        // it — would be gone while the preview still floats in the
        // hangar. The featured vehicle and parked bays are untouched
        // by filtering; only the list changes.
        private void SetVehicleCategory(VehicleOrigin.OriginCategory category)
        {
            selectedVehicleCategory = category;
            RefreshVehicleFilterChips();
            ClearHangarPreview();
            RefreshTab();
        }

        // 2026-12-03 (Jesse, build #78): picking an ownership filter
        // rebuilds the Vehicles tab showing only that ownership, from
        // the top — same as the origin filter. It also clears any
        // hangar preview: the previewed vehicle may not be in the
        // filtered list, and its row — the only way to buy it — would
        // be gone while the preview still floats in the hangar.
        private void SetOwnershipFilter(VehicleOrigin.OwnershipFilter filter)
        {
            selectedOwnershipFilter = filter;
            RefreshVehicleFilterChips();
            ClearHangarPreview();
            RefreshTab();
        }

        // ------------------------------------------------------------------
        // Item origin filter bar (Weapons / Equip / Trading tabs)
        // ------------------------------------------------------------------

        private void BuildItemFilterBar(Transform parent)
        {
            // 2026-11-30 (Jesse): origin filter chips on the Weapons,
            // Equip and Trading tabs — "All" plus one chip per origin
            // the tab contains (ItemOrigin.cs). Same fixed-bar pattern
            // as the vehicle filter bar: a sibling of the content
            // scroll above the list, shown only for its three tabs
            // (ShowTab toggles it, like the trading bar), so
            // ClearContent never destroys it. One row — the longest
            // label is "Built in-game" and five chips at font 16 fit
            // the ~600 px panel. All five option buttons are created
            // once; RefreshItemFilterBar only toggles which ones show
            // for the current tab (Trading has no Deep items, Weapons /
            // Equip have no built-in items) and which one is active.
            itemFilterBar = new GameObject("ItemFilterBar", typeof(RectTransform));
            itemFilterBar.transform.SetParent(parent, false);
            HorizontalLayoutGroup barLayout = itemFilterBar.AddComponent<HorizontalLayoutGroup>();
            barLayout.spacing = 6f;
            barLayout.childControlWidth = true;
            barLayout.childControlHeight = true;
            barLayout.childForceExpandWidth = true;
            barLayout.childForceExpandHeight = true;
            LayoutElement barSize = itemFilterBar.AddComponent<LayoutElement>();
            // 2026-12-05 (Jesse, build #137): 28 is the collapsed
            // floor; the bar is 60 while expanded.
            barSize.minHeight = 28f;
            barSize.flexibleHeight = 0f;
            Image barImage = itemFilterBar.AddComponent<Image>();
            barImage.color = rowColor;

            // 2026-12-05 (Jesse, build #137): collapse toggle first,
            // same pattern as the vehicle rows.
            itemOriginRow = BeginCollapsibleRow(itemFilterBar, barSize,
                FilterCollapsedItemOriginKey, ItemOriginRowCollapsedText);

            ItemOriginFilter[] options = new ItemOriginFilter[]
            {
                ItemOriginFilter.All, ItemOriginFilter.GoF2, ItemOriginFilter.GoF1,
                ItemOriginFilter.Deep, ItemOriginFilter.BuiltInGame,
                ItemOriginFilter.SpaceCommander,
                // Build #451 (Jesse): GroundFire category —
                // all the new equipment.
                ItemOriginFilter.GroundFire
            };
            for (int i = 0; i < options.Length; i++)
            {
                ItemOriginFilter option = options[i];
                Button chip = CreateButton(itemFilterBar.transform, ItemOrigin.Label(option), 16, buttonNormal,
                    delegate { SetItemFilter(option); });
                LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                chipSize.minHeight = 56f;
                chipSize.flexibleWidth = 1f;
                itemFilterButtons.Add(chip);
                itemFilterValues.Add(option);
                itemOriginRow.chips.Add(chip.gameObject);
            }
            ApplyFilterRowCollapsed(itemOriginRow);
            itemFilterBar.SetActive(false);
            RefreshItemFilterBar();
        }

        private void RefreshItemFilterBar()
        {
            if (itemFilterBar == null)
            {
                return;
            }
            ItemOriginFilter current = CurrentItemFilter();
            for (int i = 0; i < itemFilterButtons.Count && i < itemFilterValues.Count; i++)
            {
                // 2026-12-05 (Jesse, build #137): a chip shows only
                // when its option belongs on this tab AND the row is
                // expanded — without the second half, a tab switch
                // would re-show the chips on a collapsed row.
                bool rowCollapsed = itemOriginRow != null && itemOriginRow.collapsed;
                itemFilterButtons[i].gameObject.SetActive(ItemFilterOptionShown(itemFilterValues[i]) && !rowCollapsed);
                SetButtonColor(itemFilterButtons[i],
                    itemFilterValues[i] == current ? tabActiveColor : buttonNormal);
            }
            // 2026-12-05 (Jesse, build #137): the collapsed header
            // re-reads the live selection here too.
            RefreshFilterRowLabels();
        }

        private ItemOriginFilter CurrentItemFilter()
        {
            switch (currentTab)
            {
                case GarageTab.Equipment:
                    return equipmentFilter;
                case GarageTab.Trading:
                    return tradingFilter;
                default:
                    return weaponsFilter;
            }
        }

        /// <summary>True when this origin is an option on the current
        /// tab: Weapons / Equip list GoF2 + GoF1 + Deep; Commodities
        /// lists the built-in legacy goods + GoF2 + GoF1 + Deep +
        /// Space Cmdr (Deep/Space Cmdr added build #374).</summary>
        private bool ItemFilterOptionShown(ItemOriginFilter option)
        {
            if (currentTab == GarageTab.Trading)
            {
                return option == ItemOriginFilter.All || option == ItemOriginFilter.BuiltInGame
                    || option == ItemOriginFilter.GoF2 || option == ItemOriginFilter.GoF1
                    || option == ItemOriginFilter.Deep
                    || option == ItemOriginFilter.SpaceCommander;
            }
            if ((currentTab == GarageTab.Equipment
                    || currentTab == GarageTab.Weapons)
                && option == ItemOriginFilter.GroundFire)
            {
                return true;
            }
            return option == ItemOriginFilter.All || option == ItemOriginFilter.GoF2
                || option == ItemOriginFilter.GoF1 || option == ItemOriginFilter.Deep;
        }

        // 2026-11-30 (Jesse): picking a filter origin rebuilds the
        // tab showing only that origin, from the top (a new list, so
        // the scroll position is not preserved — same as picking a
        // vehicle filter category). The filter lives in a per-tab
        // field, so switching tabs keeps each tab's filter; opening
        // the garage resets all three to All (OpenGarage).
        private void SetItemFilter(ItemOriginFilter filter)
        {
            switch (currentTab)
            {
                case GarageTab.Weapons:
                    weaponsFilter = filter;
                    break;
                case GarageTab.Equipment:
                    equipmentFilter = filter;
                    break;
                case GarageTab.Trading:
                    tradingFilter = filter;
                    break;
                default:
                    return;
            }
            RefreshItemFilterBar();
            RefreshTab();
        }

        // ------------------------------------------------------------------
        // Subcategory filter bars (Weapons / Equip / Trading tabs)
        // ------------------------------------------------------------------

        /// <summary>2026-12-02 (Jesse, build #33): tap detector for
        /// the subcategory chips. A plain Button click inside a
        /// ScrollRect is swallowed by scrolling (the DEST picker hit
        /// this on 2026-12-01, and the #30 mission rows worked around
        /// it the same way), so the chips carry no click listener —
        /// this fires on a tap (down/up within 24 px) and lets drags
        /// scroll the strip. The Button component stays for its
        /// visuals and click SFX; its onClick list is empty, so a
        /// tap can never double-fire the action.</summary>
        private class ChipTapHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action onTap;
            private Vector2 downPos;
            private const float TapMaxMovePx = 24f;
            public void OnPointerDown(PointerEventData eventData)
            {
                downPos = eventData.position;
            }
            public void OnPointerUp(PointerEventData eventData)
            {
                if (onTap != null && Vector2.Distance(eventData.position, downPos) <= TapMaxMovePx)
                {
                    onTap();
                }
            }
        }

        private void BuildSubcatBars(Transform parent)
        {
            GameObject weaponsViewport;
            weaponsSubcatContent = BuildChipStrip(parent, "WeaponsSubcatBar", out weaponsSubcatBar, out weaponsViewport);
            // 2026-12-05 (Jesse, build #137): collapse toggle + header
            // anchored into the strip (same pattern as the other rows).
            weaponsSubcatRow = BeginCollapsibleStrip(weaponsSubcatBar, weaponsSubcatBar.GetComponent<LayoutElement>(), weaponsViewport, FilterCollapsedWeaponsSubcatKey, WeaponsSubcatCollapsedText);
            ApplyFilterRowCollapsed(weaponsSubcatRow);
            GameObject equipmentViewport;
            equipmentSubcatContent = BuildChipStrip(parent, "EquipmentSubcatBar", out equipmentSubcatBar, out equipmentViewport);
            equipmentSubcatRow = BeginCollapsibleStrip(equipmentSubcatBar, equipmentSubcatBar.GetComponent<LayoutElement>(), equipmentViewport, FilterCollapsedEquipmentSubcatKey, EquipmentSubcatCollapsedText);
            ApplyFilterRowCollapsed(equipmentSubcatRow);
            GameObject tradingViewport;
            tradingSubcatContent = BuildChipStrip(parent, "TradingSubcatBar", out tradingSubcatBar, out tradingViewport);
            tradingSubcatRow = BeginCollapsibleStrip(tradingSubcatBar, tradingSubcatBar.GetComponent<LayoutElement>(), tradingViewport, FilterCollapsedTradingSubcatKey, TradingSubcatCollapsedText);
            ApplyFilterRowCollapsed(tradingSubcatRow);
        }

        /// <summary>2026-12-02 (Jesse, build #33): one horizontally
        /// scrolling chip row, 60 px tall like the origin bar — a
        /// single row, so the list loses no more vertical space than
        /// the origin chips do. The strip scrolls instead of wrapping
        /// (25 equipment chips would need 5 wrapped rows and eat the
        /// list). Returns the content transform chips are added to.
        /// </summary>
        private Transform BuildChipStrip(Transform parent, string name, out GameObject stripGO, out GameObject viewportGO)
        {
            stripGO = new GameObject(name, typeof(RectTransform));
            stripGO.transform.SetParent(parent, false);
            LayoutElement stripSize = stripGO.AddComponent<LayoutElement>();
            // 2026-12-05 (Jesse, build #137): 28 is the collapsed
            // floor; the strip is 60 while expanded.
            stripSize.minHeight = 28f;
            stripSize.flexibleHeight = 0f;
            Image stripImage = stripGO.AddComponent<Image>();
            stripImage.color = rowColor;
            ScrollRect scroll = stripGO.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;

            viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(stripGO.transform, false);
            RectTransform viewportRect = viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportGO.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            viewportGO.AddComponent<RectMask2D>();
            scroll.viewport = viewportRect;

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRect = contentGO.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(0f, 1f);
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            HorizontalLayoutGroup contentLayout = contentGO.AddComponent<HorizontalLayoutGroup>();
            contentLayout.spacing = 6f;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = false;
            contentLayout.childForceExpandHeight = true;
            contentLayout.padding = new RectOffset(6, 6, 2, 2);
            ContentSizeFitter fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            scroll.content = contentRect;
            stripGO.SetActive(false);
            return contentGO.transform;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            }
        }

        private Button AddSubcatChip(Transform content, string label, bool active, System.Action onTap)
        {
            Button chip = CreateButton(content, label, 16, active ? tabActiveColor : buttonNormal, null);
            ChipTapHandler tap = chip.gameObject.AddComponent<ChipTapHandler>();
            tap.onTap = onTap;
            LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
            chipSize.minHeight = 56f;
            // 16 pt Arial runs ~10 px per character (capitals wider);
            // 32 px of side padding keeps every label inside its chip.
            chipSize.preferredWidth = 32f + label.Length * 10f;
            return chip;
        }

        private void RefreshSubcatBars()
        {
            if (weaponsSubcatBar != null)
            {
                weaponsSubcatBar.SetActive(currentTab == GarageTab.Weapons);
            }
            if (equipmentSubcatBar != null)
            {
                equipmentSubcatBar.SetActive(currentTab == GarageTab.Equipment);
            }
            if (tradingSubcatBar != null)
            {
                tradingSubcatBar.SetActive(currentTab == GarageTab.Trading);
            }
            // Only the active tab's chips are rebuilt — the others
            // rebuild when their tab opens (ShowTab calls this every
            // time), so a chip never points at a category the current
            // origin filter emptied.
            if (currentTab == GarageTab.Weapons)
            {
                RefreshWeaponSubcats();
            }
            else if (currentTab == GarageTab.Equipment)
            {
                RefreshEquipmentSubcats();
            }
            else if (currentTab == GarageTab.Trading)
            {
                RefreshTradingSubcats();
            }
            // 2026-12-05 (Jesse, build #137): the collapsed headers
            // re-read the live selection here too — the subcat label
            // depends on the rebuilt chips' selection state.
            RefreshFilterRowLabels();
        }

        // Build #416 (Jesse): purpose counts for the category
        // entries and chips — same origin/stock gates as the
        // lists they filter, ownership included on request.
        private int[] WeaponPurposeCounts(bool withOwnership)
        {
            int[] counts = new int[ItemPurposes.All.Length];
            foreach (WeaponDef def in WeaponCatalogue.All)
            {
                if (!ItemOrigin.Passes(weaponsFilter, ItemOrigin.ForWeapon(def))
                    || !GarageStock.IsWeaponStocked(def, currentTown,
                        WeaponLoadoutStore.OwnedCount(def.Id) > 0)
                    || (withOwnership && !PassesBuyableOwnership(
                        WeaponLoadoutStore.OwnedCount(def.Id) > 0,
                        weaponOwnershipFilter)))
                {
                    continue;
                }
                counts[(int)ItemPurposes.ForWeapon(def)]++;
            }
            return counts;
        }

        private int[] EquipmentPurposeCounts(bool withOwnership)
        {
            int[] counts = new int[ItemPurposes.All.Length];
            for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
            {
                EquipmentDef def = EquipmentCatalogue.All[i];
                if (!ItemOrigin.Passes(equipmentFilter, ItemOrigin.ForEquipment(def))
                    || !GarageStock.IsEquipmentStocked(def, currentTown,
                        EquipmentLoadoutStore.OwnedCount(def.Id) > 0)
                    || (withOwnership && !PassesBuyableOwnership(
                        EquipmentLoadoutStore.OwnedCount(def.Id) > 0,
                        equipmentOwnershipFilter)))
                {
                    continue;
                }
                counts[(int)ItemPurposes.ForEquipment(def)]++;
            }
            return counts;
        }

        private void RefreshWeaponSubcats()
        {
            if (weaponsSubcatContent == null)
            {
                return;
            }
            ClearChildren(weaponsSubcatContent);
            WeaponRole[] roles = new WeaponRole[] { WeaponRole.Primary, WeaponRole.Secondary, WeaponRole.Turret };
            string[] labels = new string[] { "PRIMARY", "SECONDARY", "TURRETS" };
            int[] counts = new int[roles.Length];
            for (int r = 0; r < roles.Length; r++)
            {
                foreach (WeaponDef def in WeaponCatalogue.ByRole(roles[r]))
                {
                    if (ItemOrigin.Passes(weaponsFilter, ItemOrigin.ForWeapon(def))
                        && GarageStock.IsWeaponStocked(def, currentTown, WeaponLoadoutStore.OwnedCount(def.Id) > 0))
                    {
                        counts[r]++;
                    }
                }
            }
            // Build #271 (Jesse): the FITTED chip, mirroring the
            // Equipment tab — n is the occupied weapon slots on
            // the current vehicle (fitted primary slots +
            // fitted secondary slots + fitted turret slots), the
            // same count the ship-stats view builds from
            // FittedPrimaryCount / FittedSecondaryCount /
            // FittedTurret. One slot per weapon id (build #236
            // slot-quantity model), so a slot with quantity 3
            // counts as 1 fitted weapon.
            string weaponKey = WeaponLoadoutStore.KeyForCurrentVehicle();
            int fittedCount = WeaponLoadoutStore.FittedPrimaryCount(weaponKey, selectedSlotEnv)
                + WeaponLoadoutStore.FittedSecondaryCount(weaponKey, selectedSlotEnv)
                + WeaponLoadoutStore.FittedTurretCount(weaponKey, selectedSlotEnv);
            int[] purposeCounts = WeaponPurposeCounts(false);
            if (selectedWeaponPurpose.HasValue
                && purposeCounts[(int)selectedWeaponPurpose.Value] == 0)
            {
                selectedWeaponPurpose = null;
            }
            // A selection that no longer exists under this filter
            // (or an empty FITTED) resets to All.
            if (weaponFittedOnly && fittedCount == 0)
            {
                weaponFittedOnly = false;
            }
            if (selectedWeaponRole.HasValue)
            {
                int i = System.Array.IndexOf(roles, selectedWeaponRole.Value);
                if (i < 0 || counts[i] == 0)
                {
                    selectedWeaponRole = null;
                }
            }
            AddSubcatChip(weaponsSubcatContent, "All",
                !weaponFittedOnly && !selectedWeaponRole.HasValue
                    && !selectedWeaponPurpose.HasValue,
                delegate { SetWeaponSubcategory(null, false); });
            if (fittedCount > 0)
            {
                AddSubcatChip(weaponsSubcatContent, "FITTED " + SlotEnvironments.Label(selectedSlotEnv).ToUpperInvariant() + " (" + fittedCount + ")", weaponFittedOnly,
                    delegate { SetWeaponSubcategory(null, true); });
            }
            // Build #417 (Jesse): PRIMARY / SECONDARY / TURRETS first in the chip strip too
            // (purpose chips after them).
            for (int r = 0; r < roles.Length; r++)
            {
                if (counts[r] == 0)
                {
                    continue;
                }
                WeaponRole captured = roles[r];
                AddSubcatChip(weaponsSubcatContent, labels[r] + " (" + counts[r] + ")",
                    !weaponFittedOnly && selectedWeaponRole.HasValue && selectedWeaponRole.Value == roles[r],
                    delegate { SetWeaponSubcategory(captured, false); });
            }
            for (int p = 0; p < ItemPurposes.All.Length; p++)
            {
                if (purposeCounts[p] == 0) continue;
                ItemPurpose capturedPurpose = ItemPurposes.All[p];
                AddSubcatChip(weaponsSubcatContent,
                    ItemPurposes.Label(capturedPurpose).ToUpperInvariant()
                        + " (" + purposeCounts[p] + ")",
                    !weaponFittedOnly && selectedWeaponPurpose.HasValue
                        && selectedWeaponPurpose.Value == capturedPurpose,
                    delegate { SetWeaponPurpose(capturedPurpose); });
            }
        }

        private void SetWeaponSubcategory(WeaponRole? role, bool fittedOnly)
        {
            selectedWeaponRole = role;
            selectedWeaponPurpose = null;
            weaponFittedOnly = fittedOnly;
            RefreshSubcatBars();
            RefreshTab();
        }

        private void SetWeaponPurpose(ItemPurpose purpose)
        {
            SyncEnvCategoryToPurpose(purpose);
            selectedWeaponPurpose = purpose;
            selectedWeaponRole = null;
            weaponFittedOnly = false;
            RefreshSubcatBars();
            RefreshTab();
        }

        private void SetEquipmentPurpose(ItemPurpose purpose)
        {
            SyncEnvCategoryToPurpose(purpose);
            selectedEquipmentPurpose = purpose;
            selectedEquipmentCategory = null;
            equipmentFittedOnly = false;
            RefreshSubcatBars();
            RefreshTab();
        }

        private void RefreshEquipmentSubcats()
        {
            if (equipmentSubcatContent == null)
            {
                return;
            }
            ClearChildren(equipmentSubcatContent);
            // Counts per category under the origin filter, in
            // catalogue order (the same order the list shows them).
            Dictionary<EquipmentCategory, int> counts = new Dictionary<EquipmentCategory, int>();
            List<EquipmentCategory> order = new List<EquipmentCategory>();
            for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
            {
                EquipmentDef def = EquipmentCatalogue.All[i];
                if (!ItemOrigin.Passes(equipmentFilter, ItemOrigin.ForEquipment(def))
                    || !GarageStock.IsEquipmentStocked(def, currentTown, EquipmentLoadoutStore.OwnedCount(def.Id) > 0))
                {
                    continue;
                }
                int n;
                counts.TryGetValue(def.Category, out n);
                if (n == 0)
                {
                    order.Add(def.Category);
                }
                counts[def.Category] = n + 1;
            }
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            AddItemOriginCompactFilterRow();
            List<string> fitted = EquipmentLoadoutStore.FittedIds(key, selectedSlotEnv);
            // A selection that no longer exists under this filter
            // (or an empty FITTED) resets to All.
            if (equipmentFittedOnly && fitted.Count == 0)
            {
                equipmentFittedOnly = false;
            }
            if (selectedEquipmentCategory.HasValue && !counts.ContainsKey(selectedEquipmentCategory.Value))
            {
                selectedEquipmentCategory = null;
            }
            int[] purposeCounts = EquipmentPurposeCounts(false);
            if (selectedEquipmentPurpose.HasValue
                && purposeCounts[(int)selectedEquipmentPurpose.Value] == 0)
            {
                selectedEquipmentPurpose = null;
            }
            AddSubcatChip(equipmentSubcatContent, "All",
                !equipmentFittedOnly && !selectedEquipmentCategory.HasValue
                    && !selectedEquipmentPurpose.HasValue
                    && equipmentFilter == ItemOriginFilter.All,
                delegate
                {
                    equipmentFilter = ItemOriginFilter.All;
                    SetEquipmentSubcategory(null, false);
                });
            // Build #451 (Jesse): GROUNDFIRE chip — all new
            // equipment categorized under GroundFire.
            AddSubcatChip(equipmentSubcatContent, "GROUNDFIRE",
                !equipmentFittedOnly
                    && equipmentFilter == ItemOriginFilter.GroundFire
                    && !selectedEquipmentCategory.HasValue
                    && !selectedEquipmentPurpose.HasValue,
                delegate
                {
                    equipmentFilter = ItemOriginFilter.GroundFire;
                    SetEquipmentSubcategory(null, false);
                });
            if (fitted.Count > 0)
            {
                AddSubcatChip(equipmentSubcatContent, "FITTED " + SlotEnvironments.Label(selectedSlotEnv).ToUpperInvariant() + " (" + fitted.Count + ")", equipmentFittedOnly,
                    delegate { SetEquipmentSubcategory(null, true); });
            }
            for (int p = 0; p < ItemPurposes.All.Length; p++)
            {
                if (purposeCounts[p] == 0) continue;
                ItemPurpose capturedPurpose = ItemPurposes.All[p];
                AddSubcatChip(equipmentSubcatContent,
                    ItemPurposes.Label(capturedPurpose).ToUpperInvariant()
                        + " (" + purposeCounts[p] + ")",
                    !equipmentFittedOnly && selectedEquipmentPurpose.HasValue
                        && selectedEquipmentPurpose.Value == capturedPurpose,
                    delegate { SetEquipmentPurpose(capturedPurpose); });
            }
            for (int i = 0; i < order.Count; i++)
            {
                EquipmentCategory category = order[i];
                EquipmentCategory captured = category;
                AddSubcatChip(equipmentSubcatContent,
                    EquipmentCategoryLabel(category) + " (" + counts[category] + ")",
                    !equipmentFittedOnly && selectedEquipmentCategory.HasValue
                        && selectedEquipmentCategory.Value == category,
                    delegate { SetEquipmentSubcategory(captured, false); });
            }
        }

        private void SetEquipmentSubcategory(EquipmentCategory? category, bool fittedOnly)
        {
            selectedEquipmentCategory = category;
            selectedEquipmentPurpose = null;
            equipmentFittedOnly = fittedOnly;
            RefreshSubcatBars();
            RefreshTab();
        }

        private void RefreshTradingSubcats()
        {
            if (tradingSubcatContent == null)
            {
                return;
            }
            ClearChildren(tradingSubcatContent);
            CommodityData.TradeCategory[] categories =
                (CommodityData.TradeCategory[])System.Enum.GetValues(typeof(CommodityData.TradeCategory));
            int[] counts = new int[categories.Length];
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                if (CommodityData.BasePrice(commodity) <= 0)
                {
                    continue;
                }
                if (!ItemOrigin.Passes(tradingFilter, ItemOrigin.ForCommodity(commodity))
                    || !GarageStock.IsCommodityStocked(commodity, currentTown,
                        EconomyManager.Instance != null
                            && EconomyManager.Instance.GetCargo(commodity) > 0))
                {
                    continue;
                }
                counts[(int)CommodityData.CategoryOf(commodity)]++;
            }
            if (selectedTradingCategory.HasValue
                && counts[(int)selectedTradingCategory.Value] == 0)
            {
                selectedTradingCategory = null;
            }
            AddSubcatChip(tradingSubcatContent, "All", !selectedTradingCategory.HasValue,
                delegate { SetTradingSubcategory(null); });
            for (int i = 0; i < categories.Length; i++)
            {
                if (counts[i] == 0)
                {
                    continue;
                }
                CommodityData.TradeCategory captured = categories[i];
                AddSubcatChip(tradingSubcatContent,
                    CommodityData.TradeCategoryLabel(categories[i]) + " (" + counts[i] + ")",
                    selectedTradingCategory.HasValue && selectedTradingCategory.Value == categories[i],
                    delegate { SetTradingSubcategory(captured); });
            }
        }

        private void SetTradingSubcategory(CommodityData.TradeCategory? category)
        {
            selectedTradingCategory = category;
            RefreshSubcatBars();
            RefreshTab();
        }

        /// <summary>2026-12-02 (Jesse, build #33): full-screen hangar
        /// view — the panel widens from the right half (x 0.50–0.98)
        /// to x 0.32–0.98 and the ship preview shrinks to the 0.32
        /// strip (HangarView.SetCompactPreview: FOV 70, distance
        /// ×1.15 — the framing sim proves the Batmobile/Duster fit at
        /// every heading; the Mammoth is no worse than today's normal
        /// view). The button label toggles to NORMAL SCREEN. No-op
        /// when already in the requested mode; resets to normal on
        /// garage close (CloseGarage) and open (OpenGarage); never
        /// persisted.</summary>
        private void SetFullScreen(bool fullScreen)
        {
            if (fullScreen == isFullScreen)
            {
                return;
            }
            isFullScreen = fullScreen;
            if (mainPanelRect != null)
            {
                // Build #356: edge to edge (see BuildUI).
                mainPanelRect.anchorMin = new Vector2(
                    fullScreen ? 0.32f : 0f, 61f / 720f);
            }
            UpdateBackdropDragRegion();
            if (fullScreenButtonText != null)
            {
                fullScreenButtonText.text = fullScreen ? "FULL SCREEN" : "SHIP VIEW";
            }
            if (hangarView != null)
            {
                hangarView.SetCompactPreview(fullScreen);
            }
        }

        private void BuildMessageBar(Transform parent)
        {
            messageText = CreateText(parent, "", 20, messageColor, TextAnchor.MiddleLeft);
            LayoutElement messageSize = messageText.gameObject.AddComponent<LayoutElement>();
            messageSize.minHeight = 44f;
            messageSize.flexibleHeight = 0f;
        }

        // ------------------------------------------------------------------
        // Tabs
        // ------------------------------------------------------------------

        private void ShowTab(GarageTab tab, bool resetCategoryPage = false)
        {
            // Leaving the Missions tab destroys the embedded board with the
            // rest of the tab content (ClearContent in the next tab builder),
            // so there is no separate hide step.
            // 2026-12-08 (build #261 — hangar lounges): leaving the
            // LOUNGE tab stops the lounge ambience loop (it only plays
            // while the lounge is open). Closing the garage stops it
            // too (CloseGarage).
            GarageTab previousTab = currentTab;
            if (previousTab == GarageTab.Lounge && tab != GarageTab.Lounge)
            {
                AudioManager.StopLoungeAmbience();
            }
            currentTab = tab;
            if (resetCategoryPage)
            {
                categoryPageLevel = IsStoreTab(tab)
                    ? CategoryPageLevel.GroupList
                    : CategoryPageLevel.CategoryList;
                categoryPageIndex = 0;
                shipStatsOpen = false;
            }
            if (!stationMode)
            {
                ShowHangarScreen();
            }
            for (int i = 0; i < tabButtons.Count; i++)
            {
                GarageTab target = i < primaryTabTargets.Count ? primaryTabTargets[i] : tab;
                bool active = target == tab
                    || (target == GarageTab.Vehicles
                        && (tab == GarageTab.Weapons || tab == GarageTab.Equipment
                            || tab == GarageTab.Trading));
                // Storage is an action, never the active tab.
                if (tabButtons[i] == storageTabButton) active = false;
                SetButtonColor(tabButtons[i], active ? tabActiveColor : buttonNormal);
            }
            RefreshCategoryRow();
            bool paging = CategoryPagingActive(tab);
            if (paging)
            {
                // Build #358: old stacked rows are replaced by
                // category pages on every hangar tab.
                categoryBar.SetActive(false);
            }
            tradingBar.SetActive(tab == GarageTab.Trading
                && (!paging || categoryPageLevel == CategoryPageLevel.Detail));
            vehicleFilterBar.SetActive(!paging && tab == GarageTab.Vehicles);
            if (vehicleSearchBar != null)
            {
                vehicleSearchBar.SetActive(tab == GarageTab.Vehicles
                    && (!paging || categoryPageLevel == CategoryPageLevel.Detail)
                    && !shipStatsOpen);
            }
            RefreshVehicleFilterChips();
            // 2026-11-30 (Jesse): origin filter bar for the Weapons /
            // Equip / Trading tabs (BuildItemFilterBar).
            bool showItemFilter = !paging && (tab == GarageTab.Weapons
                || tab == GarageTab.Equipment || tab == GarageTab.Trading);
            if (itemFilterBar != null)
            {
                itemFilterBar.SetActive(showItemFilter);
                if (showItemFilter)
                {
                    RefreshItemFilterBar();
                }
            }
            // 2026-12-02 (Jesse, build #33): subcategory chip rows
            // ride with the origin bar — one per tab, only its own
            // tab's row shows. Refreshing here covers origin changes
            // (SetItemFilter → RefreshTab → ShowTab) and buy/fit
            // rebuilds, so a chip never points at a category the
            // current filter emptied.
            RefreshSubcatBars();
            if (paging)
            {
                if (weaponsSubcatBar != null) weaponsSubcatBar.SetActive(false);
                if (equipmentSubcatBar != null) equipmentSubcatBar.SetActive(false);
                if (tradingSubcatBar != null) tradingSubcatBar.SetActive(false);
                RefreshCategoryPageEntries();
            }
            RefreshCategoryPageBar();
            RefreshHeader();
            if (paging && categoryPageLevel != CategoryPageLevel.Detail
                && !shipStatsOpen)
            {
                ShowCategoryListPage();
                FinalizeContent();
                return;
            }
            switch (tab)
            {
                case GarageTab.Vehicles:
                    ShowVehiclesTab();
                    break;
                case GarageTab.Upgrades:
                    ShowUpgradesTab();
                    break;
                case GarageTab.Trading:
                    ShowTradingTab();
                    break;
                case GarageTab.Missions:
                    ShowMissionsTab();
                    break;
                case GarageTab.Mods:
                    ShowModsTab();
                    break;
                case GarageTab.Weapons:
                    ShowWeaponsTab();
                    break;
                case GarageTab.Equipment:
                    ShowEquipmentTab();
                    break;
                case GarageTab.Paint:
                    ShowPaintTab();
                    break;
                case GarageTab.Lounge:
                    ShowLoungeTab();
                    break;
                case GarageTab.Wingmen:
                    ShowWingmenTab();
                    break;
                case GarageTab.Ship:
                    ShowShipTab();
                    break;
                case GarageTab.Status:
                    ShowStatusTab();
                    break;
                case GarageTab.Cargo:
                    ShowCargoTab();
                    break;
            }
            // 2026-11-29 fix3: force the new content to lay out and
            // scroll to the top in this same frame (see FinalizeContent).
            FinalizeContent();
        }

        // 2026-12-08 (build #261): internal so LoungeUI can rebuild
        // the lounge panel after a purchase (same assembly).
        internal void RefreshTab()
        {
            ShowTab(currentTab);
        }

        // 2026-11-30: buying/switching/selling a vehicle rebuilds the
        // tab, and FinalizeContent scrolls the list back to the top, so
        // the user lost their place after every purchase. Capture the
        // ScrollRect position before the rebuild and restore it after
        // FinalizeContent has forced the new layout to settle (same
        // frame), clamped to 0..1. The row count never changes on
        // these actions (a bought row just swaps BUY for SWITCH/SELL),
        // so the restored position lands on the same row — except
        // with an ownership filter active (2026-12-03, build #78),
        // where a bought row leaves For Sale and a sold row leaves
        // Owned: the count CAN change, and the clamped restore lands
        // on a nearby row instead. Tab switches still reset to the
        // top — only in-tab refreshes preserve.
        /// <summary>Build #353: the Kaamo storage dialog calls
        /// this after every store/take so the hangar tabs behind
        /// it never show stale ownership/cargo (the recorded v307
        /// tab-refresh follow-up).</summary>
        public void RefreshAfterStorageChange()
        {
            if (!GarageOpen)
            {
                return;
            }
            RefreshHeader();
            RefreshTabPreservingScroll();
            RefreshTradingBar();
        }

        // Build #368 (Jesse): in-list actions (BUY at any
        // quantity, SELL/STORE, FIT/UNEQUIP, SWITCH, upgrades,
        // paint, lounge/storage refreshes) rebuild the tab, and
        // FinalizeContent pins the rebuilt list to the top — the
        // user lost the item they just acted on. Preserve the
        // content's pixel scroll offset (top-pivot content, so
        // anchoredPosition.y is the offset) across the rebuild and
        // restore it clamped to the new list's range, so the same
        // item stays in view even when a filter count changes.
        // Tab/category/filter changes keep the plain RefreshTab /
        // ShowTab reset-to-top.
        internal void RefreshTabPreservingScroll()
        {
            RectTransform contentRect = contentScroll != null ? contentScroll.content : null;
            float scrollOffset = contentRect != null ? contentRect.anchoredPosition.y : 0f;
            RefreshTab();
            if (contentScroll != null && contentRect != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
                float viewportHeight = contentViewport != null ? contentViewport.rect.height : 0f;
                float maxOffset = Mathf.Max(0f, contentRect.rect.height - viewportHeight);
                contentScroll.StopMovement();
                contentRect.anchoredPosition = new Vector2(
                    contentRect.anchoredPosition.x,
                    Mathf.Clamp(scrollOffset, 0f, maxOffset));
            }
        }

        private void RefreshHeader()
        {
            string town = DockDisplayName(currentTown);
            if (headerText != null)
            {
                headerText.text = "Hangar — " + town;
            }
            if (stationTitleText != null)
            {
                stationTitleText.text = town;
            }
            if (stationSystemText != null)
            {
                stationSystemText.text = GalaxyTravel.SystemFor(GameManager.CurrentWorld)
                    + "\n" + GalaxyTravel.DisplayName(GameManager.CurrentWorld);
            }
            if (storageTabButton != null)
            {
                // Build #417 (Jesse): Storage at every
                // station/garage, not just the Kaamo Club.
                storageTabButton.gameObject.SetActive(true);
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                int cargoUsed = EconomyManager.Instance != null ? EconomyManager.Instance.CargoUsed : 0;
                int cargoCap = EconomyManager.Instance != null ? EconomyManager.Instance.CargoCapacity : 0;
                if (bottomCargoText != null)
                {
                    bottomCargoText.text = cargoUsed + " / " + cargoCap + "t";
                    // Build #417: overfull cargo reads red.
                    bottomCargoText.color = cargoUsed > cargoCap
                        ? new Color(1f, 0.35f, 0.3f)
                        : Color.white;
                }
                if (bottomCreditsText != null)
                {
                    bottomCreditsText.text = gameManager.Credits.ToString("N0") + " cr";
                }
            }
        }

        // 2026-11-30: buying/switching/selling a vehicle rebuilds the
        // tab, and FinalizeContent scrolls the list back to the top, so
        // the user lost their place after every purchase. Capture the
        // ScrollRect position before the rebuild and restore it after
        // FinalizeContent has forced the new layout to settle (same
        // frame), clamped to 0..1. The row count never changes on
        // these actions (a bought row just swaps BUY for SWITCH/SELL),
        // so the restored position lands on the same row — except
        // with an ownership filter active (2026-12-03, build #78),
        // where a bought row leaves For Sale and a sold row leaves
        // Owned: the count CAN change, and the clamped restore lands
        // on a nearby row instead. Tab switches still reset to the
        // top — only in-tab refreshes preserve.
        // 2026-12-08 (build #261): internal so LoungeUI can report
        // purchase/accept results in the garage message bar.
        internal void ShowMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message;
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): the vehicle currently shown in the
        /// hangar — the FEATURED card and the SHIP STATS panel both
        /// follow this, never a fixed vehicle. While previewing, the
        /// previewed vehicle/mod; otherwise the current vehicle/mod.
        /// Exactly one of the two outs is set (id for a built-in,
        /// mod for an imported mod vehicle).
        /// </summary>
        private void SelectedVehicle(out VehicleId id, out ModVehicleDef mod)
        {
            id = VehicleId.Batmobile;
            mod = null;
            GameManager gameManager = GameManager.Instance;
            if (hangarView != null && hangarView.IsPreviewing)
            {
                if (hangarView.PreviewVehicleId.HasValue)
                {
                    id = hangarView.PreviewVehicleId.Value;
                    return;
                }
                if (!string.IsNullOrEmpty(hangarView.PreviewModId))
                {
                    mod = ModManager.FindDef(hangarView.PreviewModId);
                    if (mod != null)
                    {
                        return;
                    }
                }
            }
            if (ModManager.SelectedModId != null)
            {
                mod = ModManager.SelectedDef;
                if (mod != null)
                {
                    return;
                }
            }
            if (gameManager != null)
            {
                id = gameManager.CurrentVehicle;
            }
        }

        /// <summary>Opens the SHIP STATS panel for the featured
        /// vehicle (SelectedVehicle) — the button on the featured
        /// card calls this.</summary>
        private void OpenShipStats()
        {
            shipStatsOpen = true;
            // Build #448 (Jesse): Ship Stats opens on the ALL
            // category (Space + Ground + Underwater together).
            envCategoryAll = true;
            RefreshTab();
        }

        private void CloseShipStats()
        {
            shipStatsOpen = false;
            RefreshTab();
        }

        /// <summary>
        /// 2026-12-01 (Jesse): SHIP STATS panel — the selected
        /// vehicle's full stats and how it is equipped, with EQUIP
        /// from cargo and UNEQUIP back into cargo. It reads and
        /// writes the SAME fitted/cargo state as the Weapons and
        /// Equipment tabs (WeaponLoadoutStore /
        /// EquipmentLoadoutStore, same keys, same PersistWeapons /
        /// PersistEquipment path) — no second inventory. "Cargo"
        /// here is the owned-but-unfitted pool: unequipping keeps
        /// the item owned, so it shows up under IN CARGO and can be
        /// fitted again. Equip / unequip only work on a vehicle the
        /// player owns; a previewed unowned vehicle shows its stats
        /// read-only.
        /// </summary>
        private void ShowShipStatsPanel()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            VehicleId id;
            ModVehicleDef modDef;
            SelectedVehicle(out id, out modDef);
            bool isMod = modDef != null;
            bool owned = isMod ? ModManager.IsOwned(modDef.Id) : IsOwned(id);
            VehicleData baseData = isMod ? modDef.ToVehicleData() : VehicleData.Get(id);
            // Effective stats — the same chain as the row's Armor
            // figure and EffectiveVehicleData (upgrades + fitted
            // equipment, 5,000 hull floor, shield/armour pools).
            VehicleData eff = isMod
                ? modDef.ToVehicleData().WithEquipment(EquipmentLoadoutStore.KeyForMod(modDef.Id))
                : VehicleData.Get(id).WithUpgrades(OwnedEntry(id))
                    .WithEquipment(EquipmentLoadoutStore.KeyFor(id));
            string weaponKey = isMod ? WeaponLoadoutStore.KeyForMod(modDef.Id) : WeaponLoadoutStore.KeyFor(id);
            string equipKey = isMod ? EquipmentLoadoutStore.KeyForMod(modDef.Id) : EquipmentLoadoutStore.KeyFor(id);
            string origin = isMod ? VehicleOrigin.ForMod(modDef) : VehicleOrigin.ForVehicle(id);
            string faction = isMod ? VehicleOrigin.FactionForMod(modDef) : VehicleOrigin.FactionFor(id);
            bool isCurrentSelection = isMod
                ? ModManager.SelectedModId == modDef.Id
                : gameManager.CurrentVehicle == id && ModManager.SelectedModId == null;

            GameObject closeRow = AddRow(76f);
            Button closeButton = CreateButton(closeRow.transform, "CLOSE", 22, closeColor,
                delegate { CloseShipStats(); });
            AddFixedSize(closeButton.gameObject, 200f, 64f);

            string title = "SHIP STATS — " + baseData.DisplayName + "  ·  " + origin + "  ·  " + faction;
            title += owned ? (isCurrentSelection ? "\nCURRENT VEHICLE" : "\nOwned") : "\nPrice: " + baseData.Price + " cr — tap to preview";
            AddInfoRow(title);
            AddRowColourLegend();

            int fittedPrimaries = WeaponLoadoutStore.FittedPrimaryCount(weaponKey, selectedSlotEnv);
            int fittedSecondaries = WeaponLoadoutStore.FittedSecondaryCount(weaponKey, selectedSlotEnv);
            int fittedTurrets = WeaponLoadoutStore.FittedTurretCount(weaponKey, selectedSlotEnv);
            SlotProfile profile = VehicleSlots.ForKey(weaponKey, selectedSlotEnv);
            List<string> fittedEquipment = EquipmentLoadoutStore.FittedIds(equipKey, selectedSlotEnv);
            string stats = "Top speed " + eff.TopSpeed.ToString("F1") + " m/s (base " + baseData.TopSpeed.ToString("F1") + ")"
                + "   Accel " + baseData.Accel.ToString("F1")
                + "   Turn rate " + eff.TurnRate.ToString("F2") + " (base " + baseData.TurnRate.ToString("F2") + ")"
                + "\nArmor " + eff.MaxHealth + " HP (base " + baseData.MaxHealth + " HP)";
            if (eff.ShieldPoolMax > 0f)
            {
                stats += "   Shield pool " + eff.ShieldPoolMax;
            }
            if (eff.ArmourPoolMax > 0f)
            {
                stats += "   Armour pool " + eff.ArmourPoolMax;
            }
            // envslots fixups: eff stats follow the ACTIVE
            // set; per-set caps are in DescribeAll below.
            stats += "\nCargo hold (" + SlotEnvironments.Label(SlotEnvironments.Current)
                + ") " + eff.CargoCapacity + " t (base " + profile.Cargo + " t)";
            if (isCurrentSelection && EconomyManager.Instance != null)
            {
                stats += "   Cargo in hold: " + EconomyManager.Instance.CargoUsed + " / " + EconomyManager.Instance.CargoCapacity + " t";
            }
            stats += "\nStock weapon: " + baseData.WeaponName + "   Dmg " + baseData.WeaponDamage + "   Rate " + baseData.WeaponFireRate.ToString("F2") + "/s"
                + "\nSlots by environment:\n"
                + VehicleSlots.DescribeAll(equipKey);
            AddInfoRow(stats);

            AddSlotEnvironmentRows(equipKey);
            if (owned)
            {
                // Build #444 (Jesse): UNEQUIP ALL on Ship Stats
                // strips this vehicle (all sets).
                AddAutoEquipHighestTierRow(
                    "AUTO EQUIP HIGHEST TIER",
                    "Fit the highest-tier owned weapons and "
                    + "equipment in cargo onto "
                    + baseData.DisplayName + " — every "
                    + "Space/Ground/Sky/Underwater set. "
                    + "Lower-tier fitted items swap back "
                    + "to cargo.",
                    delegate
                    {
                        AutoEquipHighestTier(weaponKey,
                            true, true);
                    });
                int allCount = UnequipAllCount(weaponKey);
                AddUnequipAllRow("all|" + weaponKey,
                    "UNEQUIP ALL",
                    "Unequip everything fitted on "
                    + baseData.DisplayName + " — weapons, "
                    + "turrets, equipment and stock missiles, "
                    + "Space/Ground/Sky/Underwater sets ("
                    + allCount + " fitted).",
                    allCount,
                    delegate { UnequipEverything(weaponKey); });
            }
            // Build #444 (Jesse): All section — Space, Ground
            // and Underwater together, before the per-set
            // fitted lists below. Build #448 (Jesse): it is
            // the ALL category's summary; a single-set
            // category shows just that set's fitted lists.
            if (envCategoryAll)
            {
                AddShipStatsAllSection(weaponKey, equipKey,
                    isCurrentSelection);
            }
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                if (!envCategoryAll && env != selectedSlotEnv)
                {
                    continue;
                }
                SlotProfile envProfile = VehicleSlots.ForKey(equipKey, env);
                AddInfoRow("— FITTED WEAPONS — "
                    + SlotEnvironments.Label(env) + " —");
                // Build #458 (Jesse): weapons broken down into
                // Primary / Secondary / Turrets subcategories,
                // not one weapons run — a section row with the
                // fitted/cap count above each role's slot rows.
                int primaries = WeaponLoadoutStore
                    .FittedPrimaryCount(weaponKey, env);
                AddSectionRow("Primary (" + primaries + "/"
                    + envProfile.Primary + ")");
                if (System.Math.Max(envProfile.Primary,
                    primaries) == 0)
                {
                    AddInfoRow("No primary slots in this set.");
                }
                for (int slot = 0; slot < System.Math.Max(
                    envProfile.Primary, primaries); slot++)
                {
                    AddStatsFittedWeaponRow(weaponKey,
                        WeaponRole.Primary, slot, baseData, env);
                }
                int secondaries = WeaponLoadoutStore
                    .FittedSecondaryCount(weaponKey, env);
                AddSectionRow("Secondary (" + secondaries
                    + "/unlimited)");
                // Unlimited secondaries: fitted rows plus one
                // always-empty next slot.
                for (int slot = 0; slot < secondaries + 1; slot++)
                {
                    AddStatsFittedWeaponRow(weaponKey,
                        WeaponRole.Secondary, slot, baseData, env);
                }
                int turretCount = WeaponLoadoutStore
                    .FittedTurretCount(weaponKey, env);
                AddSectionRow("Turrets (" + turretCount + "/"
                    + envProfile.Turret + ")");
                if (System.Math.Max(envProfile.Turret,
                    turretCount) == 0)
                {
                    AddInfoRow("No turret slots in this set.");
                }
                for (int slot = 1; slot <= System.Math.Max(
                    envProfile.Turret, turretCount); slot++)
                {
                    AddStatsFittedWeaponRow(weaponKey,
                        WeaponRole.Turret, slot, baseData, env);
                }
                List<string> envFitted =
                    EquipmentLoadoutStore.FittedIds(equipKey, env);
                AddInfoRow("— FITTED EQUIPMENT — "
                    + SlotEnvironments.Label(env) + " ("
                    + envFitted.Count + "/" + envProfile.Equipment
                    + ") —");
                if (envFitted.Count == 0)
                {
                    AddInfoRow("Nothing fitted.");
                }
                for (int f = 0; f < envFitted.Count; f++)
                {
                    EquipmentDef def =
                        EquipmentCatalogue.Find(envFitted[f]);
                    if (def != null)
                    {
                        AddFittedEquipmentRow(equipKey, def, env);
                    }
                }
            }

            if (!owned)
            {
                AddInfoRow("Not owned — buy it from the Vehicles list to equip it.");
                return;
            }
            AddInfoRow("— IN CARGO: OWNED WEAPONS (NOT FITTED) —");
            // Build #458 (Jesse): cargo weapons under the same
            // Primary / Secondary / Turrets subcategories.
            WeaponRole[] cargoRoles = new WeaponRole[]
            {
                WeaponRole.Primary, WeaponRole.Secondary,
                WeaponRole.Turret
            };
            string[] cargoRoleLabels = new string[]
            {
                "Primary", "Secondary", "Turrets"
            };
            for (int r = 0; r < cargoRoles.Length; r++)
            {
                AddSectionRow(cargoRoleLabels[r]);
                bool anyRoleWeapon = false;
                foreach (WeaponDef def in WeaponCatalogue.All)
                {
                    if (def == null || def.Role != cargoRoles[r] || !WeaponLoadoutStore.IsOwned(def.Id) || IsCargoWeaponHidden(def, weaponKey)
                        || !WeaponMatchesEnvCategory(def))
                    {
                        continue;
                    }
                    anyRoleWeapon = true;
                    AddStatsCargoWeaponRow(def, weaponKey);
                }
                if (!anyRoleWeapon)
                {
                    AddInfoRow("None in cargo.");
                }
            }
            AddInfoRow("— IN CARGO: OWNED EQUIPMENT (NOT FITTED) —");
            bool anyCargoEquipment = false;
            for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
            {
                EquipmentDef def = EquipmentCatalogue.All[i];
                if (def == null
                    || !EquipmentMatchesEnvCategory(def))
                {
                    continue;
                }
                // Build #236: the cargo list is "owned, with a spare
                // copy to fit" — the same equipment may sit in more
                // than one slot, so a fitted item stays in cargo
                // while owned copies outnumber fitted ones and the
                // slot cap allows another copy.
                // Build #486 (Jesse): cargo means a genuinely
                // unequipped spare copy exists (owned minus
                // fitted on EVERY vehicle/set). Counting only
                // the selected set listed items fitted in
                // another set as "in cargo, unequipped x0"
                // with a live FIT that just re-fitted them.
                if (UnequippedEquipmentCount(def) <= 0)
                {
                    continue;
                }
                anyCargoEquipment = true;
                AddStatsCargoEquipmentRow(def, equipKey);
            }
            if (!anyCargoEquipment)
            {
                AddInfoRow("No owned equipment waiting in cargo.");
            }
        }

        /// <summary>One fitted-weapon slot row on the SHIP STATS
        /// panel — same shape as the Weapons tab's fitted row, but
        /// for the selected vehicle's key and stock weapon (not the
        /// current vehicle's). UNEQUIP goes through the shared
        /// UnequipWeapon handler, so it persists the same way.</summary>
        private void AddStatsFittedWeaponRow(string key, WeaponRole role, int slot, VehicleData selectedData)
        {
            AddStatsFittedWeaponRow(key, role, slot, selectedData,
                selectedSlotEnv);
        }

        private void AddStatsFittedWeaponRow(string key, WeaponRole role,
            int slot, VehicleData selectedData, SlotEnvironment env)
        {
            string slotLabel;
            WeaponDef fitted = null;
            switch (role)
            {
                case WeaponRole.Primary:
                    slotLabel = "Primary " + (slot + 1);
                    fitted = WeaponLoadoutStore.FittedPrimary(key, slot, env);
                    break;
                case WeaponRole.Secondary:
                    slotLabel = "Secondary " + (slot + 1);
                    fitted = WeaponLoadoutStore.FittedSecondary(key, slot, env);
                    break;
                default:
                    slotLabel = "Turret slot " + slot;
                    fitted = WeaponLoadoutStore.FittedTurret(key, slot, env);
                    break;
            }
            string stats;
            if (fitted != null)
            {
                // Build #236: the slot's quantity — ×N guns mounted
                // (primary) or ×N ammo (secondary); turrets carry
                // no quantity.
                string qtyText = "";
                if (role == WeaponRole.Primary)
                {
                    qtyText = " ×" + WeaponLoadoutStore.FittedPrimaryCopies(key, fitted.Id, env);
                }
                else if (role == WeaponRole.Secondary)
                {
                    qtyText = " ×" + WeaponLoadoutStore.FittedSecondaryCopies(key, fitted.Id, env);
                }
                stats = "[EQUIPPED] " + slotLabel + ": " + fitted.Name + qtyText + "  ·  " + ItemOrigin.ForWeapon(fitted) + "  ·  " + ItemPurposes.WeaponLabel(fitted)
                    + "\nDmg " + fitted.Damage + "   Rate " + fitted.FireRate.ToString("F2") + "/s"
                    + "\nEQUIPPED in the " + SlotEnvironments.Label(env) + " set · Owned ×" + WeaponLoadoutStore.OwnedCount(fitted.Id);
            }
            else if (role == WeaponRole.Primary && slot == 0)
            {
                stats = "[EQUIPPED] " + slotLabel + ": Stock " + selectedData.WeaponName + " (vehicle's own gun)";
            }
            else if (role == WeaponRole.Secondary && slot == 0)
            {
                // Build #443: stock missiles — unequippable.
                stats = StockMissilesRowText(key, env);
            }
            else
            {
                stats = slotLabel + ": empty";
            }

            GameObject rowGO = AddRow(fitted != null ? 120f : 96f);
            if (fitted != null)
            {
                ApplyRowColour(rowGO,
                    FittedWeaponRowColour(fitted, env));
                ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForWeapon(fitted));
            }
            else if (role == WeaponRole.Secondary && slot == 0)
            {
                ApplyRowColour(rowGO,
                    WeaponLoadoutStore.StockMissilesEquipped(key, env)
                        ? EquippedEnvColour(env) : rowColor);
                ItemIcons.AddIconChip(rowGO.transform,
                    ItemIcons.ForStockMissiles());
            }
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            if (fitted == null)
            {
                if (role == WeaponRole.Secondary && slot == 0)
                {
                    AddStockMissilesButton(rowGO, key, env);
                }
                return;
            }
            int rowSlot = slot;
            Button unequipButton = CreateButton(rowGO.transform, "UNEQUIP", 22, sellColor,
                delegate { UnequipWeapon(key, role, rowSlot, env); });
            AddFixedSize(unequipButton.gameObject, 170f, 64f);
        }

        /// <summary>One owned-but-unfitted weapon on the SHIP STATS
        /// panel — FIT onto the selected vehicle's key (not the
        /// current vehicle's). No BUY here: unowned weapons belong
        /// to the Weapons tab shop.</summary>
        private void AddStatsCargoWeaponRow(WeaponDef def, string key)
        {
            // Build #236: the cargo row shows how many copies are
            // owned (a turret in one slot still shows its owned
            // count — the same copy fits the other slot too).
            // Build #357: spare copies waiting in cargo (owned
            // beyond the fitted quantity); a turret with a free
            // slot and no spare still lists its owned copy.
            // Build #486 (Jesse): spare = genuinely unequipped
            // copies fleet-wide; never invent a cargo copy.
            int spareCopies = UnequippedWeaponCount(def);
            string equippedSets = WeaponEquippedSets(def, key);
            bool equippedHere = equippedSets.Length > 0;
            string stats = (spareCopies > 0 ? "[OWNED] " : "[EQUIPPED] ")
                + def.Name + "  ·  " + ItemOrigin.ForWeapon(def) + "  ·  " + ItemPurposes.WeaponLabel(def)
                + "\nDmg " + def.Damage + "   Rate " + def.FireRate.ToString("F2") + "/s"
                + (spareCopies > 0
                    ? "\nIn cargo ×" + spareCopies + " — not equipped"
                    : "\nEQUIPPED on this vehicle: " + equippedSets)
                + " · owned ×" + WeaponLoadoutStore.OwnedCount(def.Id)
                + (equippedHere && spareCopies > 0
                    ? " · also EQUIPPED: " + equippedSets : "");
            if (!string.IsNullOrEmpty(def.Notes))
            {
                stats += "   " + def.Notes;
            }

            // Build #438: taller row, as the cargo equipment
            // row — FIT (FIT 1 / FIT 2) + SELL narrow the
            // info column.
            GameObject rowGO = AddRow(132f);
            ApplyRowColour(rowGO, WeaponRowColour(def, key));
            ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForWeapon(def));
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            MakeRowSelectable(info, "weapon|" + def.Id);

            // Build #486: no silent greyed FIT — the button is
            // always tappable and the handler says why (slots
            // full / already equipped). No spare copy and not
            // a turret that can share into a free slot: the
            // honest action is UNEQUIP.
            bool turretShare = def.Role == WeaponRole.Turret
                && WeaponLoadoutStore.FittedTurretCopies(key, def.Id, selectedSlotEnv)
                    < VehicleSlots.ForKey(key, selectedSlotEnv).Turret;
            if (spareCopies <= 0 && !turretShare && equippedHere)
            {
                WeaponDef unDef = def;
                Button unequipButton = CreateButton(rowGO.transform,
                    "UNEQUIP", 22, sellColor,
                    delegate { UnequipWeaponEverywhere(unDef, key); });
                AddFixedSize(unequipButton.gameObject, 170f, 64f);
            }
            else if (def.Role == WeaponRole.Turret)
            {
                WeaponDef fitDef = def;
                int turretCap = VehicleSlots.ForKey(key, selectedSlotEnv).Turret;
                Button fit1Button = CreateButton(rowGO.transform,
                    turretCap == 2 ? "FIT 1" : "FIT", 22, buttonNormal,
                    delegate { FitWeaponForKey(fitDef, turretCap == 2 ? 1 : 0, key); });
                AddFixedSize(fit1Button.gameObject, 110f, 64f);
                Button fit2Button = CreateButton(rowGO.transform, "FIT 2", 22, buttonNormal,
                    delegate { FitWeaponForKey(fitDef, 2, key); });
                AddFixedSize(fit2Button.gameObject, 110f, 64f);
                fit2Button.gameObject.SetActive(turretCap == 2);
            }
            else
            {
                WeaponDef fitDef = def;
                Button fitButton = CreateButton(rowGO.transform, "FIT", 22, buttonNormal,
                    delegate { FitWeaponForKey(fitDef, 0, key); });
                AddFixedSize(fitButton.gameObject, 130f, 64f);
            }
            // Build #438 (Jesse): sell unequipped copies from
            // the cargo list — same quantity selector, refund
            // and Kaamo STORE rule as equipment (build #437).
            // Tap-only here (no hold): the row rebuilds after
            // each sale, like FIT beside it. Greyed while
            // every owned copy is fitted somewhere.
            WeaponDef sellDef = def;
            Button sellButton = CreateButton(rowGO.transform,
                WeaponSellLabel(def), 20, sellColor,
                delegate { SellWeaponQuantity(sellDef); });
            AddFixedSize(sellButton.gameObject, 210f, 64f);
            sellButton.interactable =
                WeaponLoadoutStore.OwnedCount(def.Id) > 0; // #459 fitted sells too
        }

        /// <summary>One owned-but-unfitted equipment item on the
        /// SHIP STATS panel — FIT onto the selected vehicle's key.
        /// No BUY here: unowned equipment belongs to the Equipment
        /// tab shop.</summary>
        private void AddStatsCargoEquipmentRow(EquipmentDef def, string key)
        {
            // Build #236: the cargo row shows the SPARE copies —
            // owned minus fitted (a fitted item stays in cargo while
            // a spare copy remains to fit).
            // Build #486 (Jesse): spare = genuinely unequipped
            // copies fleet-wide; never invent a cargo copy.
            int spareCount = UnequippedEquipmentCount(def);
            string equippedSets = EquipmentEquippedSets(def, key);
            bool equippedHere = equippedSets.Length > 0;
            string stats = (spareCount > 0 ? "[OWNED] " : "[EQUIPPED] ")
                + def.Name + "  ·  " + ItemOrigin.ForEquipment(def) + "  ·  " + ItemPurposes.EquipmentLabel(def)
                + ": " + EquipmentEffectSummary(def);
            if (!string.IsNullOrEmpty(def.Notes))
            {
                stats += "\n" + def.Notes;
            }
            stats += (spareCount > 0
                    ? "\nIn cargo ×" + spareCount + " — not equipped"
                    : "\nEQUIPPED on this vehicle: " + equippedSets)
                + " · owned ×" + EquipmentLoadoutStore.OwnedCount(def.Id)
                + (equippedHere && spareCount > 0
                    ? " · also EQUIPPED: " + equippedSets : "");

            // Build #437: taller row, as the catalogue row.
            GameObject rowGO = AddRow(132f);
            ApplyRowColour(rowGO, EquipmentRowColour(def, key));
            ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForEquipment(def.Id));
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            MakeRowSelectable(info, "equipment|" + def.Id);

            // Build #486: FIT always tappable (handler explains
            // full slots); no spare copy = UNEQUIP instead.
            EquipmentDef fitDef = def;
            if (spareCount <= 0 && equippedHere)
            {
                Button unequipButton = CreateButton(rowGO.transform,
                    "UNEQUIP", 22, sellColor,
                    delegate { UnequipEquipmentEverywhere(fitDef, key); });
                AddFixedSize(unequipButton.gameObject, 170f, 64f);
            }
            else
            {
                Button fitButton = CreateButton(rowGO.transform, "FIT", 22, buttonNormal,
                    delegate { FitEquipmentForKey(fitDef, key); });
                AddFixedSize(fitButton.gameObject, 130f, 64f);
            }
            // Build #437 (Jesse): sell unequipped copies from
            // the cargo list too — same quantity selector,
            // refund and Kaamo STORE rule as the Equipment
            // tab. Tap-only here (no hold): the row rebuilds
            // after each sale, like FIT beside it.
            EquipmentDef sellDef = def;
            Button sellButton = CreateButton(rowGO.transform,
                GearSellLabel(def), 20, sellColor,
                delegate { SellEquipmentQuantity(sellDef); });
            AddFixedSize(sellButton.gameObject, 210f, 64f);
            sellButton.interactable =
                EquipmentLoadoutStore.OwnedCount(def.Id) > 0; // #459 fitted sells too
        }

        // Build #354: GoF2 section header row (Ships / Primary
        // weapons style) — lighter navy bar, white label.
        private void AddSectionRow(string title)
        {
            GameObject rowGO = AddRow(44f);
            Image image = rowGO.GetComponent<Image>();
            if (image != null) image.color = new Color(0.07f, 0.16f, 0.30f, 1f);
            Text info = CreateText(rowGO.transform, title, 21, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
        }

        // Build #354: GoF2 Ship tab — current vehicle row, then
        // fitted primary/secondary/turret weapons and fitted
        // equipment, reusing the exact fitted-row builders (and
        // UNEQUIP handlers) from the Weapons/Equip tabs.
        /// <summary>Build #438 (Jesse): controls over the
        /// Ship/Vehicle unequipped list — the SPACE / GROUND /
        /// UNDERWATER set FIT re-equips into (the same
        /// selectedSlotEnv the Store and Ship Stats use), and
        /// the shared Qty x1/x5/x10/MAX selector SELL takes
        /// its quantity from.</summary>
        private void Update()
        {
            if (progressBusy && progressWheel != null)
                progressWheel.Rotate(0f, 0f, -360f * Time.unscaledDeltaTime);
        }
        private void SetProgress(float fraction)
        {
            progressFraction = Mathf.Clamp01(Mathf.Max(progressFraction, fraction));
            if (progressPercent != null)
                progressPercent.text = Mathf.RoundToInt(progressFraction * 100f) + "%";
        }
        private IEnumerator RunWithProgress(string label, IEnumerator work)
        {
            if (progressBusy) yield break;
            progressBusy = true; progressFraction = 0f;
            if (progressOverlay == null && garageCanvas != null)
            {
                progressOverlay = CreatePanel(garageCanvas.transform, new Color(0f,0f,0f,0.72f), "ProgressOverlay");
                RectTransform o = progressOverlay.GetComponent<RectTransform>();
                o.anchorMin = Vector2.zero; o.anchorMax = Vector2.one; o.offsetMin = Vector2.zero; o.offsetMax = Vector2.zero;
                GameObject panel = CreatePanel(progressOverlay.transform, panelColor, "ProgressPanel");
                RectTransform pr = panel.GetComponent<RectTransform>();
                pr.anchorMin = new Vector2(0.5f,0.5f); pr.anchorMax = new Vector2(0.5f,0.5f); pr.sizeDelta = new Vector2(420f,300f);
                progressLabel = CreateText(panel.transform, label, 26, textColor, TextAnchor.MiddleCenter);
                RectTransform lr = progressLabel.GetComponent<RectTransform>();
                lr.anchorMin = new Vector2(0f,0.78f); lr.anchorMax = Vector2.one; lr.offsetMin = Vector2.zero; lr.offsetMax = Vector2.zero;
                Text wheel = CreateText(panel.transform, "\u25D0", 110, messageColor, TextAnchor.MiddleCenter);
                progressWheel = wheel.GetComponent<RectTransform>();
                progressWheel.anchorMin = new Vector2(0.5f,0.5f); progressWheel.anchorMax = new Vector2(0.5f,0.5f);
                progressWheel.sizeDelta = new Vector2(150f,150f); progressWheel.anchoredPosition = new Vector2(0f,10f);
                progressPercent = CreateText(panel.transform, "0%", 40, textColor, TextAnchor.MiddleCenter);
                RectTransform pc = progressPercent.GetComponent<RectTransform>();
                pc.anchorMin = Vector2.zero; pc.anchorMax = new Vector2(1f,0.25f); pc.offsetMin = Vector2.zero; pc.offsetMax = Vector2.zero;
            }
            if (progressOverlay != null)
            {
                progressOverlay.transform.SetAsLastSibling();
                progressOverlay.SetActive(true);
                if (progressLabel != null) progressLabel.text = label;
                SetProgress(0f);
            }
            yield return null;
            yield return work;
            SetProgress(1f);
            yield return new WaitForSecondsRealtime(0.3f);
            if (progressOverlay != null) progressOverlay.SetActive(false);
            progressBusy = false;
        }

        /// <summary>Build #444 (Jesse): one UNEQUIP ALL row —
        /// info text naming the scope + count, and the button.
        /// Two-tap confirm: first tap arms (button reads
        /// CONFIRM UNEQUIP ALL), second tap on the same scope
        /// runs it. Greyed when nothing is fitted in scope.
        /// Items stay owned; nothing is sold.</summary>
        private void AddUnequipAllRow(string scope, string label,
            string info, int count, System.Action run)
        {
            GameObject rowGO = AddRow(84f);
            Text infoText = CreateText(rowGO.transform,
                info + "\nItems stay owned (cargo) — nothing "
                + "is sold.", 20, textColor,
                TextAnchor.MiddleLeft);
            LayoutElement infoSize =
                infoText.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            bool armed = unequipAllConfirmScope == scope;
            Button button = CreateButton(rowGO.transform,
                armed ? "CONFIRM UNEQUIP ALL" : label, 20,
                armed ? closeColor : sellColor,
                delegate
                {
                    if (unequipAllConfirmScope != scope)
                    {
                        unequipAllConfirmScope = scope;
                        RefreshTabPreservingScroll();
                        ShowMessage("Tap CONFIRM UNEQUIP ALL "
                            + "to unequip — items stay owned.");
                        return;
                    }
                    unequipAllConfirmScope = null;
                    run();
                });
            AddFixedSize(button.gameObject, 300f, 64f);
            button.interactable = count > 0;
        }


        /// <summary>Jesse (2026-12-25): AUTO EQUIP HIGHEST
        /// TIER row — one tap fits the highest-tier owned
        /// weapons / equipment waiting in cargo onto this
        /// vehicle, every Space/Ground/Sky/Underwater set.
        /// A higher-tier cargo item swaps out the lower-tier
        /// fitted item it replaces (that item stays owned,
        /// back in cargo); empty slots fill best-first.
        /// Only genuinely unequipped spare copies are taken
        /// from cargo — gear fitted on another vehicle is
        /// never pulled off it.</summary>
        private void AddAutoEquipHighestTierRow(string label,
            string info, System.Action run)
        {
            GameObject rowGO = AddRow(84f);
            Text infoText = CreateText(rowGO.transform, info,
                20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize =
                infoText.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            Button button = CreateButton(rowGO.transform,
                label, 20, buyColor, delegate { run(); });
            AddFixedSize(button.gameObject, 320f, 64f);
        }

        private void AutoEquipHighestTier(string key,
            bool weapons, bool equipment)
        {
            if (progressBusy) return;
            StartCoroutine(RunWithProgress(
                "EQUIPPING HIGHEST TIER",
                AutoEquipHighestTierRoutine(key, weapons, equipment)));
        }
        private IEnumerator AutoEquipHighestTierRoutine(
            string key, bool weapons, bool equipment)
        {
            progressFitted = 0; progressSwapped = 0;
            if (weapons)
                yield return AutoEquipHighestTierWeapons(key, equipment ? 0.5f : 1f);
            if (equipment)
                yield return AutoEquipHighestTierEquipment(key, weapons ? 0.5f : 0f, weapons ? 0.5f : 1f);
            int fitted = progressFitted;
            int swapped = progressSwapped;
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                if (weapons)
                {
                    gameManager.PersistWeapons();
                }
                if (equipment)
                {
                    gameManager.PersistEquipment();
                }
            }
            if (equipment)
            {
                ReapplyEquipmentToLiveVehicle();
            }
            RefreshTabPreservingScroll();
            if (fitted == 0)
            {
                ShowMessage("Already highest tier — no owned "
                    + "item in cargo beats what is fitted, "
                    + "and no empty slot can take one.");
            }
            else
            {
                ShowMessage("Auto-equipped " + fitted
                    + " highest-tier item"
                    + (fitted == 1 ? "" : "s")
                    + " from cargo"
                    + (swapped > 0
                        ? " (" + swapped
                            + " lower-tier swapped back "
                            + "to cargo)"
                        : "")
                    + ".");
            }
        }

        private IEnumerator AutoEquipHighestTierWeapons(
            string key, float share)
        {
            int fitted = 0;
            WeaponRole[] roles = new WeaponRole[]
            {
                WeaponRole.Primary, WeaponRole.Secondary,
                WeaponRole.Turret
            };
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                for (int r = 0; r < roles.Length; r++)
                {
                    WeaponRole role = roles[r];
                    List<WeaponDef> candidates =
                        new List<WeaponDef>();
                    List<string> owned =
                        WeaponLoadoutStore.OwnedIds;
                    for (int i = 0; i < owned.Count; i++)
                    {
                        WeaponDef def =
                            WeaponCatalogue.Find(owned[i]);
                        if (def == null || def.Role != role
                            || !ItemPurposes.WeaponFits(def, env)
                            || candidates.Contains(def))
                        {
                            continue;
                        }
                        candidates.Add(def);
                    }
                    candidates.Sort(delegate(WeaponDef a,
                        WeaponDef b)
                    {
                        if (WeaponLoadoutStore.IsHigherTier(a, b))
                        {
                            return -1;
                        }
                        if (WeaponLoadoutStore.IsHigherTier(b, a))
                        {
                            return 1;
                        }
                        return string.CompareOrdinal(a.Id, b.Id);
                    });
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        WeaponDef def = candidates[i];
                        bool alreadyFitted = role
                                == WeaponRole.Primary
                            ? WeaponLoadoutStore
                                .FittedPrimaryCopies(key,
                                    def.Id, env) > 0
                            : role == WeaponRole.Secondary
                            ? WeaponLoadoutStore
                                .FittedSecondaryCopies(key,
                                    def.Id, env) > 0
                            : WeaponLoadoutStore
                                .FittedTurretCopies(key,
                                    def.Id, env) > 0;
                        // v588 (Jesse): owned, not spare —
                        // a copy fitted on another vehicle
                        // still equips here, as manual FIT
                        // allows; only already-fitted here
                        // is skipped.
                        if (alreadyFitted)
                        {
                            continue;
                        }
                        WeaponDef displaced;
                        if (WeaponLoadoutStore
                            .FitOrHigherTierSwap(key, def.Id,
                                env, 0, out displaced))
                        {
                            fitted++;
                            if (displaced != null)
                            {
                                progressSwapped++;
                            }
                        }
                    }
                    if (role == WeaponRole.Turret)
                    {
                        // Fill any turret slot still empty
                        // with the highest-tier turret already
                        // fitted here (one owned copy may sit
                        // in every turret slot), best first.
                        int cap = VehicleSlots.ForKey(key, env)
                            .Turret;
                        for (int slot = 1; slot <= cap; slot++)
                        {
                            if (WeaponLoadoutStore.FittedTurret(
                                    key, slot, env) != null)
                            {
                                continue;
                            }
                            for (int i = 0;
                                i < candidates.Count; i++)
                            {
                                WeaponDef def = candidates[i];
                                // v588: owned turret fills
                                // even if fitted elsewhere.
                                if (WeaponLoadoutStore
                                        .OwnedCount(def.Id) <= 0)
                                {
                                    continue;
                                }
                                WeaponLoadoutStore.FitTurret(
                                    key, slot, def.Id, env);
                                WeaponDef now = WeaponLoadoutStore
                                    .FittedTurret(key, slot, env);
                                if (now != null
                                    && now.Id == def.Id)
                                {
                                    fitted++;
                                }
                                break;
                            }
                        }
                    }
                    progressFitted += fitted; fitted = 0;
                    SetProgress(share * (e * roles.Length + r + 1) / (SlotEnvironments.All.Length * roles.Length));
                    yield return null;
                }
            }
        }

        /// <summary>Jesse (2026-12-26): FILL EMPTY WEAPON
        /// SLOTS cargo button — equip ANY owned weapons
        /// into any EMPTY primary / secondary / turret
        /// slots on this vehicle, every
        /// Space/Ground/Sky/Underwater set. Unlike AUTO
        /// EQUIP HIGHEST TIER nothing fitted is ever
        /// swapped out or removed: only empty slots fill.
        /// Unequipped spare copies in cargo go first
        /// (best first); if empty slots still remain, any
        /// other owned weapon of the right role/purpose
        /// fills them too, even one already fitted in
        /// another set (turrets may repeat into a second
        /// empty turret slot, as manual FIT allows).</summary>
        private void EquipAnyWeaponsIntoEmptySlots(string key)
        {
            if (progressBusy) return;
            StartCoroutine(RunWithProgress("FILLING EMPTY SLOTS", EquipAnyWeaponsRoutine(key)));
        }
        private IEnumerator EquipAnyWeaponsRoutine(string key)
        {
            int fitted = 0;
            int emptySlots = 0;
            // v581 fix: spare counts snapshotted ONCE for
            // the whole press (bulk cache refill). Calling
            // UnequippedWeaponCount per candidate re-ran a
            // fleet scan after every fit bumped Version.
            Dictionary<string, int> spareSnapshot =
                new Dictionary<string, int>();
            {
                List<string> ownedNow =
                    WeaponLoadoutStore.OwnedIds;
                for (int i = 0; i < ownedNow.Count; i++)
                {
                    if (spareSnapshot.ContainsKey(ownedNow[i]))
                    {
                        continue;
                    }
                    WeaponDef def =
                        WeaponCatalogue.Find(ownedNow[i]);
                    spareSnapshot[ownedNow[i]] = def == null
                        ? 0 : UnequippedWeaponCount(def);
                }
            }
            int guard = 0;
            WeaponRole[] roles = new WeaponRole[]
            {
                WeaponRole.Primary, WeaponRole.Secondary,
                WeaponRole.Turret
            };
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                SlotProfile profile =
                    VehicleSlots.ForKey(key, env);
                for (int r = 0; r < roles.Length; r++)
                {
                    WeaponRole role = roles[r];
                    int cap = role == WeaponRole.Primary
                        ? profile.Primary
                        : role == WeaponRole.Secondary
                            ? int.MaxValue : profile.Turret;
                    int count = role == WeaponRole.Primary
                        ? WeaponLoadoutStore
                            .FittedPrimaryCount(key, env)
                        : role == WeaponRole.Secondary
                            ? WeaponLoadoutStore
                                .FittedSecondaryCount(key, env)
                            : WeaponLoadoutStore
                                .FittedTurretCount(key, env);
                    int empty = cap - count;
                    if (empty <= 0)
                    {
                        continue;
                    }
                    // Unlimited secondaries always have an
                    // empty slot; count it once, not MaxValue.
                    // v581 fix: empty is capped below at the
                    // number of owned candidates not already
                    // fitted here, so the loop bound is the
                    // catalogue, never int.MaxValue.
                    emptySlots += role == WeaponRole.Secondary
                        ? 1 : empty;
                    List<WeaponDef> candidates =
                        new List<WeaponDef>();
                    List<string> owned =
                        WeaponLoadoutStore.OwnedIds;
                    for (int i = 0; i < owned.Count; i++)
                    {
                        WeaponDef def =
                            WeaponCatalogue.Find(owned[i]);
                        if (def == null || def.Role != role
                            || !ItemPurposes.WeaponFits(def, env)
                            || candidates.Contains(def))
                        {
                            continue;
                        }
                        candidates.Add(def);
                    }
                    candidates.Sort(delegate(WeaponDef a,
                        WeaponDef b)
                    {
                        if (WeaponLoadoutStore.IsHigherTier(a, b))
                        {
                            return -1;
                        }
                        if (WeaponLoadoutStore.IsHigherTier(b, a))
                        {
                            return 1;
                        }
                        return string.CompareOrdinal(a.Id, b.Id);
                    });
                    if (role == WeaponRole.Secondary)
                    {
                        int unfitted = 0;
                        for (int i = 0;
                            i < candidates.Count; i++)
                        {
                            if (WeaponLoadoutStore
                                    .FittedSecondaryCopies(key,
                                        candidates[i].Id, env)
                                <= 0)
                            {
                                unfitted++;
                            }
                        }
                        if (unfitted < empty)
                        {
                            empty = unfitted;
                        }
                    }
                    // Pass 0: unequipped spares in cargo.
                    // Pass 1: any other owned weapon not
                    // already in this role/set. Pass 2
                    // (turrets only): repeat an owned turret
                    // into a still-empty turret slot.
                    for (int pass = 0; pass < 3 && empty > 0;
                        pass++)
                    {
                        if (pass == 2
                            && role != WeaponRole.Turret)
                        {
                            break;
                        }
                        for (int i = 0;
                            i < candidates.Count && empty > 0; i++)
                        {
                            WeaponDef def = candidates[i];
                            int fittedHere = role
                                    == WeaponRole.Primary
                                ? WeaponLoadoutStore
                                    .FittedPrimaryCopies(key,
                                        def.Id, env)
                                : role == WeaponRole.Secondary
                                ? WeaponLoadoutStore
                                    .FittedSecondaryCopies(key,
                                        def.Id, env)
                                : WeaponLoadoutStore
                                    .FittedTurretCopies(key,
                                        def.Id, env);
                            if (pass < 2 && fittedHere > 0)
                            {
                                continue;
                            }
                            if (++guard > 20000)
                            {
                                // Hard bound: a press can
                                // never loop forever, whatever
                                // the caps say.
                                break;
                            }
                            int spareHere;
                            if (pass == 0
                                && (!spareSnapshot.TryGetValue(
                                        def.Id, out spareHere)
                                    || spareHere <= 0))
                            {
                                continue;
                            }
                            bool landed = false;
                            if (role == WeaponRole.Primary)
                            {
                                landed = WeaponLoadoutStore
                                        .FitPrimary(key, def.Id,
                                            env)
                                    && WeaponLoadoutStore
                                        .FittedPrimaryCopies(key,
                                            def.Id, env) > 0;
                            }
                            else if (role
                                == WeaponRole.Secondary)
                            {
                                landed = WeaponLoadoutStore
                                        .FitSecondary(key, def.Id,
                                            env)
                                    && WeaponLoadoutStore
                                        .FittedSecondaryCopies(key,
                                            def.Id, env) > 0;
                            }
                            else
                            {
                                for (int slot = 1;
                                    slot <= cap; slot++)
                                {
                                    if (WeaponLoadoutStore
                                            .FittedTurret(key,
                                                slot, env)
                                        != null)
                                    {
                                        continue;
                                    }
                                    WeaponLoadoutStore.FitTurret(
                                        key, slot, def.Id, env);
                                    WeaponDef now =
                                        WeaponLoadoutStore
                                            .FittedTurret(key,
                                                slot, env);
                                    landed = now != null
                                        && now.Id == def.Id;
                                    break;
                                }
                            }
                            if (landed)
                            {
                                fitted++;
                                empty--;
                                if (pass == 2)
                                {
                                    // Same turret may fill
                                    // the next empty slot too.
                                    i--;
                                }
                            }
                        }
                    }
                    SetProgress((float)(e * roles.Length + r + 1) / (SlotEnvironments.All.Length * roles.Length));
                    yield return null;
                }
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null && fitted > 0)
            {
                gameManager.PersistWeapons();
            }
            RefreshTabPreservingScroll();
            if (fitted > 0)
            {
                ShowMessage("Equipped " + fitted
                    + " weapon" + (fitted == 1 ? "" : "s")
                    + " into empty slots — every set. "
                    + "Fitted weapons were not swapped "
                    + "or removed.");
            }
            else if (emptySlots == 0)
            {
                ShowMessage("No empty weapon slots on the "
                    + "current vehicle in any set.");
            }
            else
            {
                ShowMessage("No owned weapon fits the "
                    + "empty weapon slots — buy or "
                    + "recover one first.");
            }
        }

        private IEnumerator AutoEquipHighestTierEquipment(
            string key, float baseFraction, float share)
        {
            // v588 (Jesse, from his before/after saves):
            // eligibility is OWNED, not spare. One owned copy
            // fitted on another vehicle counted as zero spare,
            // so EQUIP ALL skipped his best gear (Ground
            // armour T4 -> T1 fitted instead, Sky boost
            // T4 -> T3, whole categories missing) even though
            // manual FIT happily fits one owned copy on
            // several vehicles. Pass 0 fits the single best
            // owned item of EVERY category first; pass 1 adds
            // stacking Compressor/Cabin duplicates only into
            // slots still free, so duplicates can no longer
            // eat the cap before unique categories fit.
            int fitted = 0;
            EquipmentCategory[] categories =
                (EquipmentCategory[])System.Enum.GetValues(
                    typeof(EquipmentCategory));
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                for (int pass = 0; pass < 2; pass++)
                {
                for (int c = 0; c < categories.Length; c++)
                {
                    EquipmentCategory category = categories[c];
                    bool stacking = category
                            == EquipmentCategory.Compressor
                        || category == EquipmentCategory.Cabin
                        || VehicleSlots.ForKey(key, env).EquipAll;
                    if (pass == 1 && !stacking)
                    {
                        continue;
                    }
                    List<EquipmentDef> candidates =
                        new List<EquipmentDef>();
                    List<string> owned =
                        EquipmentLoadoutStore.OwnedIds;
                    for (int i = 0; i < owned.Count; i++)
                    {
                        EquipmentDef def =
                            EquipmentCatalogue.Find(owned[i]);
                        if (def == null
                            || def.Category != category
                            || !ItemPurposes.EquipmentFits(
                                def, env)
                            || candidates.Contains(def))
                        {
                            continue;
                        }
                        candidates.Add(def);
                    }
                    candidates.Sort(delegate(EquipmentDef a,
                        EquipmentDef b)
                    {
                        if (EquipmentLoadoutStore
                            .IsHigherTier(a, b))
                        {
                            return -1;
                        }
                        if (EquipmentLoadoutStore
                            .IsHigherTier(b, a))
                        {
                            return 1;
                        }
                        return string.CompareOrdinal(a.Id, b.Id);
                    });
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        EquipmentDef def = candidates[i];
                        int fittedHere = 0;
                        List<string> fittedIds =
                            EquipmentLoadoutStore.FittedIds(
                                key, env);
                        for (int j = 0; j < fittedIds.Count; j++)
                        {
                            if (fittedIds[j] == def.Id)
                            {
                                fittedHere++;
                            }
                        }
                        int want = pass == 0
                            ? 1
                            : EquipmentLoadoutStore
                                .OwnedCount(def.Id);
                        while (fittedHere < want)
                        {
                            EquipmentDef displaced;
                            int displacedCount;
                            if (!EquipmentLoadoutStore
                                .FitOrHigherTierSwap(key, def.Id,
                                    env, out displaced,
                                    out displacedCount))
                            {
                                break;
                            }
                            fitted++;
                            fittedHere++;
                            progressSwapped += displacedCount;
                        }
                        if (pass == 0 && !stacking
                            && EquipmentLoadoutStore.IsFitted(
                                key, def.Id, env))
                        {
                            break;
                        }
                    }
                    progressFitted += fitted; fitted = 0;
                    SetProgress(baseFraction + share * (e * 2 + pass + (c + 1f) / categories.Length) / (SlotEnvironments.All.Length * 2));
                    yield return null;
                }
                }
            }
        }

                /// <summary>Build #444 (Jesse): fitted count for the
        /// full UNEQUIP ALL scope (weapons + stock missiles +
        /// equipment, all sets).</summary>
        private static int UnequipAllCount(string key)
        {
            return WeaponLoadoutStore.FittedWeaponCountAllSets(
                    key, null)
                + EquipmentLoadoutStore.FittedCountAllSets(key);
        }

        /// <summary>Build #444 (Jesse): strip everything fitted
        /// on one vehicle — all weapon roles, stock missiles
        /// and equipment, all Space/Ground/Underwater sets.
        /// Persists at once, same path as single unequip.</summary>
        private void UnequipEverything(string key)
        {
            int removed = WeaponLoadoutStore.UnequipAllWeapons(
                    key, null)
                + EquipmentLoadoutStore.UnequipAll(key);
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistWeapons();
                gameManager.PersistEquipment();
            }
            ReapplyEquipmentToLiveVehicle();
            RefreshTabPreservingScroll();
            ShowMessage("Unequipped all (" + removed
                + ") — items are in cargo, stock missiles "
                + "unequipped too.");
        }

        /// <summary>Build #444 (Jesse): strip one category
        /// (a weapon role, or equipment when role is null and
        /// equipment is true) across all sets.</summary>
        private void UnequipAllCategory(string key,
            WeaponRole? role, bool equipment, string label)
        {
            int removed = equipment
                ? EquipmentLoadoutStore.UnequipAll(key)
                : WeaponLoadoutStore.UnequipAllWeapons(key, role);
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                if (equipment)
                {
                    gameManager.PersistEquipment();
                }
                else
                {
                    gameManager.PersistWeapons();
                }
            }
            if (equipment)
            {
                ReapplyEquipmentToLiveVehicle();
            }
            RefreshTabPreservingScroll();
            ShowMessage("Unequipped all " + label + " ("
                + removed + ") — items are in cargo.");
        }

        /// <summary>Build #444 (Jesse): Equip Presets section
        /// (Ship/Vehicle > Equip Presets) — save the current
        /// vehicle's weapons + equipment (all Space/Ground/
        /// Underwater sets) and cargo manifest under a name,
        /// load / update / delete saved presets. Load fits
        /// owned items only (storage spares pulled first) and
        /// swaps cargo through this station's storage; the
        /// report names anything skipped or missing.</summary>
        private void ShowEquipPresetsSection(VehicleData data)
        {
            AddSectionRow("Equip Presets");
            AddInfoRow("Save this vehicle's configuration — "
                + "fitted weapons and equipment in the Space, "
                + "Ground and Underwater sets, stock missiles, "
                + "and the cargo in the hold — then load it "
                + "back here or on another vehicle. Loading "
                + "fits owned items only (spares in this "
                + "station's storage are pulled first) and "
                + "swaps cargo through storage: excess is "
                + "stored here, missing cargo is reported. "
                + "Nothing is created or deleted. Up to "
                + EquipPresetStore.MaxPresets + " presets ("
                + EquipPresetStore.Presets.Count + " saved).");
            GameObject nameRow = AddRow(84f);
            GameObject fieldGO = new GameObject("PresetName",
                typeof(RectTransform), typeof(Image),
                typeof(InputField));
            fieldGO.transform.SetParent(nameRow.transform, false);
            fieldGO.GetComponent<Image>().color =
                new Color(0.05f, 0.08f, 0.14f, 1f);
            LayoutElement fieldSize =
                fieldGO.AddComponent<LayoutElement>();
            fieldSize.flexibleWidth = 1f;
            fieldSize.minHeight = 64f;
            Text fieldText = CreateText(fieldGO.transform, "",
                22, textColor, TextAnchor.MiddleLeft);
            Text placeholder = CreateText(fieldGO.transform,
                "Preset name (blank = " + data.DisplayName
                    + " preset N)", 22,
                new Color(0.55f, 0.6f, 0.7f, 1f),
                TextAnchor.MiddleLeft);
            presetNameInput = fieldGO.GetComponent<InputField>();
            presetNameInput.textComponent = fieldText;
            presetNameInput.placeholder = placeholder;
            presetNameInput.characterLimit =
                EquipPresetStore.MaxNameLength;
            Button saveButton = CreateButton(nameRow.transform,
                "SAVE PRESET", 20, buyColor,
                delegate { SavePresetFromNameField(data); });
            AddFixedSize(saveButton.gameObject, 230f, 64f);
            AddPresetImportExportRows();
            if (EquipPresetStore.Presets.Count == 0)
            {
                AddInfoRow("No presets saved yet — fit the "
                    + "ship the way you like it, name it above, "
                    + "and tap SAVE PRESET.");
                return;
            }
            for (int i = 0;
                i < EquipPresetStore.Presets.Count; i++)
            {
                EquipPresetSave preset =
                    EquipPresetStore.Presets[i];
                string presetName = preset.name;
                GameObject rowGO = AddRow(112f);
                Text info = CreateText(rowGO.transform,
                    presetName + "\nSaved from "
                    + (string.IsNullOrEmpty(preset.vehicleName)
                        ? "another vehicle" : preset.vehicleName)
                    + " · " + EquipPresetStore
                        .WeaponSlotCount(preset)
                    + " weapon slots · " + EquipPresetStore
                        .EquipmentCount(preset)
                    + " equipment\nCargo: " + EquipPresetStore
                        .CargoTons(preset) + " t · "
                    + EquipPresetStore.CargoTypes(preset)
                    + " item types (Space/Ground/Sky/Underwater)",
                    20, textColor, TextAnchor.MiddleLeft);
                LayoutElement infoSize =
                    info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
                Button loadButton = CreateButton(
                    rowGO.transform, "LOAD", 20, buyColor,
                    delegate { LoadPreset(presetName); });
                AddFixedSize(loadButton.gameObject, 150f, 64f);
                bool updateArmed = presetConfirmScope
                    == "update|" + presetName;
                Button updateButton = CreateButton(
                    rowGO.transform,
                    updateArmed ? "CONFIRM UPDATE" : "UPDATE",
                    18, updateArmed ? closeColor : buttonNormal,
                    delegate
                    {
                        UpdatePreset(presetName, data);
                    });
                AddFixedSize(updateButton.gameObject, 190f, 64f);
                bool deleteArmed = presetConfirmScope
                    == "delete|" + presetName;
                Button deleteButton = CreateButton(
                    rowGO.transform,
                    deleteArmed ? "CONFIRM DELETE" : "DELETE",
                    18, deleteArmed ? closeColor : sellColor,
                    delegate { DeletePreset(presetName); });
                AddFixedSize(deleteButton.gameObject, 200f, 64f);
            }
        }


        /// <summary>Jesse, 2026-12-26: import / export equip
        /// presets internally (the game's PresetExports folder)
        /// and externally. v581 (Jesse): CHOOSE FOLDER picks
        /// the folder preset import/export use — exports go
        /// straight into that folder itself, imports list it
        /// plus the older Groundfire/Presets subfolder inside
        /// it. The choice is kept across restarts and is
        /// separate from the saves/mods external folder; until
        /// one is picked, that shared folder is used. One JSON
        /// file holds every preset; import lists the valid
        /// preset files found and merges the tapped one,
        /// confirming before same-name presets are
        /// replaced.</summary>
        private void AddPresetImportExportRows()
        {
            AddInfoRow("Import / export presets as one JSON "
                + "file. INTERNAL uses the game's "
                + EquipPresetStore.InternalFolderName
                + " folder. EXTERNAL uses the preset folder "
                + "below: exports go straight into that folder "
                + "itself; imports also check "
                + ExternalFolderIO.PresetsSubFolder
                + " inside it for older exports. Importing "
                + "only adds preset definitions — loading one "
                + "still fits owned items only.");
            AddInfoRow(ExternalFolderIO.PresetFolderReady
                ? "Preset folder: "
                    + ExternalFolderIO.PresetFolderDisplayName
                    + (ExternalFolderIO.HasPresetFolderChoice
                        ? " (kept across restarts; CHOOSE "
                            + "FOLDER changes it)"
                        : " (your external folder — CHOOSE "
                            + "FOLDER picks a preset-only one)")
                : ExternalFolderIO.HasPresetFolderChoice
                    || ExternalFolderIO.HasFolder
                    ? "Preset folder access lost — CHOOSE "
                        + "FOLDER again."
                    : "Preset folder: none chosen yet — "
                        + "CHOOSE FOLDER picks one.");
            GameObject folderRow = AddRow(76f);
            Button chooseFolder = CreateButton(folderRow.transform,
                "CHOOSE FOLDER", 16, buyColor, delegate
                {
                    ChoosePresetFolder();
                });
            AddFixedSize(chooseFolder.gameObject, 360f, 64f);
            GameObject row = AddRow(76f);
            Button exportInternal = CreateButton(row.transform,
                "EXPORT INTERNAL", 16, buyColor, delegate
                {
                    string message;
                    EquipPresetStore.ExportInternal(out message);
                    presetConfirmScope = null;
                    RefreshTabPreservingScroll();
                    ShowMessage(message);
                });
            AddFixedSize(exportInternal.gameObject, 250f, 64f);
            Button importInternal = CreateButton(row.transform,
                "IMPORT INTERNAL", 16, buyColor, delegate
                {
                    ListPresetImportFiles(false);
                });
            AddFixedSize(importInternal.gameObject, 250f, 64f);
            bool exportArmed = presetConfirmScope
                == "export-external-presets";
            Button exportExternal = CreateButton(row.transform,
                exportArmed ? "OVERWRITE? YES"
                    : "EXPORT EXTERNAL",
                16, exportArmed ? closeColor : buyColor, delegate
                {
                    ExportPresetsExternal();
                });
            AddFixedSize(exportExternal.gameObject, 270f, 64f);
            Button importExternal = CreateButton(row.transform,
                "IMPORT EXTERNAL", 16, buyColor, delegate
                {
                    ListPresetImportFiles(true);
                });
            AddFixedSize(importExternal.gameObject, 250f, 64f);
            if (presetImportFiles == null)
            {
                return;
            }
            AddInfoRow(presetImportFiles.Count == 0
                ? "No preset files found "
                    + (presetImportSource == "external"
                        ? "in "
                            + ExternalFolderIO
                                .PresetFolderDisplayName
                            + " or its "
                            + ExternalFolderIO.PresetsSubFolder
                            + " subfolder. Export first, or "
                            + "copy a preset JSON file into "
                            + "the preset folder."
                        : "in the internal "
                            + EquipPresetStore.InternalFolderName
                            + " folder. Export first, or copy a "
                            + "preset JSON file into it.")
                : presetImportFiles.Count + " preset file(s) "
                    + "found — tap IMPORT on one:");
            for (int i = 0; i < presetImportFiles.Count; i++)
            {
                PresetImportFile file = presetImportFiles[i];
                GameObject fileRow = AddRow(64f);
                Text info = CreateText(fileRow.transform,
                    file.name + "  ·  " + file.count
                        + " preset(s)"
                        + (file.source == "external"
                            ? string.IsNullOrEmpty(file.subFolder)
                                ? "  — in the preset folder itself"
                                : "  — in "
                                    + ExternalFolderIO
                                        .PresetsSubFolder
                            : ""),
                    18, textColor, TextAnchor.MiddleLeft);
                LayoutElement infoSize =
                    info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
                string confirmKey = "import-presets|"
                    + file.source + "|" + file.subFolder
                    + "|" + file.name;
                bool armed = presetConfirmScope == confirmKey;
                Button importButton = CreateButton(
                    fileRow.transform,
                    armed ? "CONFIRM IMPORT" : "IMPORT",
                    16, armed ? closeColor : buyColor, delegate
                    {
                        ImportPresetFile(file, confirmKey);
                    });
                AddFixedSize(importButton.gameObject, 220f, 52f);
            }
        }

        /// <summary>v581 (Jesse): explicit preset-folder
        /// picker. Cancelling keeps the previous folder —
        /// nothing is written until a folder is chosen.</summary>
        private void ChoosePresetFolder()
        {
            if (!ExternalFolderIO.IsSupported)
            {
                ShowMessage("Folder picking is Android-only.");
                return;
            }
            ShowMessage("Opening the folder picker…");
            ExternalFolderIO.PickPresetFolder(delegate (bool ok,
                string msg)
            {
                presetConfirmScope = null;
                presetImportFiles = null;
                RefreshTabPreservingScroll();
                ShowMessage(ok
                    ? "Preset folder set to " + msg
                        + ". Exports go straight into it; "
                        + "imports list it (plus "
                        + ExternalFolderIO.PresetsSubFolder
                        + " inside it for older exports)."
                    : msg
                        + (ExternalFolderIO.PresetFolderReady
                            ? " Preset folder is still "
                                + ExternalFolderIO
                                    .PresetFolderDisplayName
                                + "."
                            : ""));
            });
        }

        private void EnsureExternalFolderForPresets(
            System.Action action)
        {
            if (ExternalFolderIO.PresetFolderReady)
            {
                action();
                return;
            }
            ShowMessage("Opening the folder picker…");
            ExternalFolderIO.PickPresetFolder(delegate (bool ok,
                string msg)
            {
                if (ok)
                {
                    action();
                }
                else
                {
                    RefreshTabPreservingScroll();
                    ShowMessage(msg);
                }
            });
        }

        private void ExportPresetsExternal()
        {
            EnsureExternalFolderForPresets(delegate
            {
                bool overwrite = presetConfirmScope
                    == "export-external-presets";
                string message;
                bool ok = ExternalFolderIO.ExportPresets(
                    overwrite, out message);
                presetConfirmScope = !ok && !overwrite
                    && ExternalFolderIO.PresetExportExists()
                    ? "export-external-presets" : null;
                RefreshTabPreservingScroll();
                ShowMessage(presetConfirmScope != null
                    ? message + " Tap OVERWRITE? YES to "
                        + "replace it."
                    : message);
            });
        }

        private void ListPresetImportFiles(bool external)
        {
            if (!external)
            {
                presetImportSource = "internal";
                presetImportFiles = new List<PresetImportFile>();
                List<KeyValuePair<string, int>> files =
                    EquipPresetStore.ListInternalImportFiles();
                for (int i = 0; i < files.Count; i++)
                {
                    presetImportFiles.Add(new PresetImportFile
                    {
                        source = "internal",
                        subFolder = "",
                        name = files[i].Key,
                        count = files[i].Value
                    });
                }
                presetConfirmScope = null;
                RefreshTabPreservingScroll();
                return;
            }
            EnsureExternalFolderForPresets(delegate
            {
                presetImportSource = "external";
                presetImportFiles = new List<PresetImportFile>();
                List<ExternalFolderIO.Entry> entries =
                    ExternalFolderIO.ListImportablePresets();
                for (int i = 0; i < entries.Count; i++)
                {
                    presetImportFiles.Add(new PresetImportFile
                    {
                        source = "external",
                        subFolder = entries[i].SubFolder,
                        name = entries[i].Name,
                        count = (int)entries[i].Size
                    });
                }
                presetConfirmScope = null;
                RefreshTabPreservingScroll();
            });
        }

        private void ImportPresetFile(PresetImportFile file,
            string confirmKey)
        {
            List<EquipPresetSave> parsed;
            string error;
            bool read = file.source == "external"
                ? ExternalFolderIO.ReadPresetFile(
                    new ExternalFolderIO.Entry
                    {
                        Name = file.name,
                        SubFolder = file.subFolder
                    }, out parsed, out error)
                : EquipPresetStore.ReadInternalFile(file.name,
                    out parsed, out error);
            if (!read)
            {
                presetConfirmScope = null;
                RefreshTabPreservingScroll();
                ShowMessage(file.name + " was not imported — "
                    + error + ".");
                return;
            }
            bool overwrite = presetConfirmScope == confirmKey;
            bool needsConfirm;
            string report;
            bool ok = EquipPresetStore.ImportPresets(parsed,
                overwrite, out needsConfirm, out report);
            if (needsConfirm)
            {
                presetConfirmScope = confirmKey;
                RefreshTabPreservingScroll();
                ShowMessage(report);
                return;
            }
            presetConfirmScope = null;
            if (ok)
            {
                PersistPresets();
            }
            RefreshTabPreservingScroll();
            ShowMessage(report);
        }

        private void SavePresetFromNameField(VehicleData data)
        {
            string name = presetNameInput != null
                ? (presetNameInput.text ?? "").Trim() : "";
            if (name.Length == 0)
            {
                int n = EquipPresetStore.Presets.Count + 1;
                name = data.DisplayName + " preset " + n;
                while (EquipPresetStore.Find(name) != null)
                {
                    n++;
                    name = data.DisplayName + " preset " + n;
                }
            }
            if (EquipPresetStore.Find(name) != null
                && presetConfirmScope != "save|" + name)
            {
                presetConfirmScope = "save|" + name;
                RefreshTabPreservingScroll();
                ShowMessage("A preset named '" + name
                    + "' already exists — tap SAVE PRESET "
                    + "again to overwrite it.");
                return;
            }
            presetConfirmScope = null;
            bool replaced;
            string error;
            if (!EquipPresetStore.SaveCurrent(name,
                    data.DisplayName, out replaced, out error))
            {
                ShowMessage(error);
                return;
            }
            PersistPresets();
            RefreshTabPreservingScroll();
            ShowMessage((replaced ? "Updated preset '"
                : "Saved preset '") + name
                + "' — weapons, equipment and cargo.");
        }

        private void UpdatePreset(string presetName,
            VehicleData data)
        {
            if (presetConfirmScope != "update|" + presetName)
            {
                presetConfirmScope = "update|" + presetName;
                RefreshTabPreservingScroll();
                ShowMessage("Tap CONFIRM UPDATE to overwrite '"
                    + presetName + "' with this vehicle's "
                    + "current configuration.");
                return;
            }
            presetConfirmScope = null;
            bool replaced;
            string error;
            if (!EquipPresetStore.SaveCurrent(presetName,
                    data.DisplayName, out replaced, out error))
            {
                ShowMessage(error);
                return;
            }
            PersistPresets();
            RefreshTabPreservingScroll();
            ShowMessage("Updated preset '" + presetName
                + "' — weapons, equipment and cargo.");
        }

        private void DeletePreset(string presetName)
        {
            if (presetConfirmScope != "delete|" + presetName)
            {
                presetConfirmScope = "delete|" + presetName;
                RefreshTabPreservingScroll();
                ShowMessage("Tap CONFIRM DELETE to delete "
                    + "preset '" + presetName + "'.");
                return;
            }
            presetConfirmScope = null;
            EquipPresetStore.Delete(presetName);
            PersistPresets();
            RefreshTabPreservingScroll();
            ShowMessage("Deleted preset '" + presetName + "'.");
        }

        private void LoadPreset(string presetName)
        {
            EquipPresetSave preset =
                EquipPresetStore.Find(presetName);
            if (preset == null)
            {
                ShowMessage("Preset '" + presetName
                    + "' no longer exists.");
                return;
            }
            presetConfirmScope = null;
            string report;
            EquipPresetStore.Apply(preset, out report);
            PersistPresets();
            ReapplyEquipmentToLiveVehicle();
            RefreshTabPreservingScroll();
            ShowMessage(report);
        }

        private void PersistPresets()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistEquipPresets();
            }
        }

        /// <summary>Build #444 (Jesse): Ship Stats All section
        /// — Space, Ground and Underwater together: totals,
        /// then one row per set naming everything fitted
        /// there, plus the hold and preset count for the
        /// current vehicle.</summary>
        private void AddShipStatsAllSection(string weaponKey,
            string equipKey, bool isCurrentSelection)
        {
            AddSectionRow("All — Space / Ground / Sky / Underwater");
            int weaponSlots = 0;
            int equipment = 0;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                weaponSlots += WeaponLoadoutStore
                        .FittedPrimaryCount(weaponKey, env)
                    + WeaponLoadoutStore
                        .FittedSecondaryCount(weaponKey, env)
                    + WeaponLoadoutStore
                        .FittedTurretCount(weaponKey, env);
                equipment += EquipmentLoadoutStore
                    .FittedIds(equipKey, env).Count;
            }
            string totals = "All sets: " + weaponSlots
                + " weapon slots · " + equipment + " equipment";
            if (isCurrentSelection
                && EconomyManager.Instance != null)
            {
                totals += " · cargo "
                    + EconomyManager.Instance.CargoUsed + " / "
                    + EconomyManager.Instance.CargoCapacity
                    + " t";
            }
            totals += " · " + EquipPresetStore.Presets.Count
                + " equip presets saved";
            AddInfoRow(totals);
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                string line = SlotEnvironments.Label(env)
                    .ToUpperInvariant() + ": "
                    + AllSetWeaponsText(weaponKey, env)
                    + " | Equipment: "
                    + AllSetEquipmentText(equipKey, env)
                    + " | Stock missiles "
                    + (WeaponLoadoutStore.StockMissilesEquipped(
                            weaponKey, env)
                        ? "equipped" : "unequipped");
                int lines = 1 + line.Length / 92;
                GameObject rowGO = AddRow(24f * lines + 20f);
                Text info = CreateText(rowGO.transform, line,
                    20, mutedColor, TextAnchor.MiddleLeft);
                LayoutElement infoSize =
                    info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
            }
        }

        private static string AllSetWeaponsText(string key,
            SlotEnvironment env)
        {
            // Build #458 (Jesse): named per subcategory —
            // Primary / Secondary / Turrets, not one list.
            List<string> primaries = new List<string>();
            List<WeaponSlot> primarySlots = WeaponLoadoutStore
                .FittedPrimarySlots(key, env);
            for (int i = 0; i < primarySlots.Count; i++)
            {
                WeaponDef def =
                    WeaponCatalogue.Find(primarySlots[i].id);
                primaries.Add((def != null ? def.Name
                        : primarySlots[i].id)
                    + (primarySlots[i].qty > 1
                        ? " ×" + primarySlots[i].qty : ""));
            }
            List<string> secondaries = new List<string>();
            List<WeaponSlot> secondarySlots = WeaponLoadoutStore
                .FittedSecondarySlots(key, env);
            for (int i = 0; i < secondarySlots.Count; i++)
            {
                WeaponDef def =
                    WeaponCatalogue.Find(secondarySlots[i].id);
                secondaries.Add((def != null ? def.Name
                        : secondarySlots[i].id)
                    + (secondarySlots[i].qty > 1
                        ? " ×" + secondarySlots[i].qty : ""));
            }
            List<string> turrets = new List<string>();
            int turretCap = VehicleSlots.ForKey(key, env).Turret;
            for (int slot = 1; slot <= turretCap; slot++)
            {
                WeaponDef def = WeaponLoadoutStore
                    .FittedTurret(key, slot, env);
                if (def != null)
                {
                    turrets.Add(def.Name);
                }
            }
            return "Primary: "
                + (primaries.Count == 0 ? "none"
                    : JoinCapped(primaries))
                + " | Secondary: "
                + (secondaries.Count == 0 ? "none"
                    : JoinCapped(secondaries))
                + " | Turrets: "
                + (turrets.Count == 0 ? "none"
                    : JoinCapped(turrets));
        }

        private static string AllSetEquipmentText(string key,
            SlotEnvironment env)
        {
            List<string> fitted =
                EquipmentLoadoutStore.FittedIds(key, env);
            List<string> names = new List<string>();
            for (int i = 0; i < fitted.Count; i++)
            {
                EquipmentDef def =
                    EquipmentCatalogue.Find(fitted[i]);
                names.Add(def != null ? def.Name : fitted[i]);
            }
            return names.Count == 0 ? "nothing fitted"
                : JoinCapped(names);
        }

        private static string JoinCapped(List<string> names)
        {
            int show = names.Count < 12 ? names.Count : 12;
            string text = "";
            for (int i = 0; i < show; i++)
            {
                text += (i > 0 ? ", " : "") + names[i];
            }
            if (names.Count > show)
            {
                text += ", +" + (names.Count - show) + " more";
            }
            return text;
        }

        private void AddShipUnequippedControls()
        {
            AddInfoRow(EnvCategoryInfoText()
                + " FIT re-equips into the "
                + SlotEnvironments.Label(selectedSlotEnv)
                + " set. SELL sells unequipped copies only "
                + "(full buy price) — fitted copies must be "
                + "unequipped first.");
            AddEnvCategoryRow();
            AddPurchaseQuantityRow();
        }

        private void ShowShipTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            if (shipStatsOpen)
            {
                ShowShipStatsPanel();
                return;
            }
            VehicleData data = gameManager.EffectiveVehicleData();
            ModVehicleDef modDef = ModManager.SelectedDef;
            if (categoryPageIndex == 0)
            {
            AddSectionRow("Ship");
            GameObject rowGO = AddRow(96f);
            if (modDef != null)
            {
                VehicleIcons.AddIconChip(rowGO.transform, VehicleIcons.ForMod(modDef));
            }
            else
            {
                VehicleIcons.AddIconChip(rowGO.transform, VehicleIcons.ForVehicle(gameManager.CurrentVehicle));
            }
            int price = modDef != null ? modDef.Price : VehicleData.Get(gameManager.CurrentVehicle).Price;
            Text info = CreateText(rowGO.transform,
                data.DisplayName + "\n" + price.ToString("N0") + " cr   Top speed "
                + data.TopSpeed + " m/s   Armor " + data.MaxHealth + " HP   Cargo "
                + data.CargoCapacity,
                20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            Button statsButton = CreateButton(rowGO.transform, "SHIP STATS", 20,
                buttonNormal, delegate { OpenShipStats(); });
            AddFixedSize(statsButton.gameObject, 190f, 64f);
            // Build #444 (Jesse): UNEQUIP ALL strips the current
            // vehicle — every role, equipment and stock
            // missiles, all three sets.
            string allKey =
                WeaponLoadoutStore.KeyForCurrentVehicle();
            // v587 (Jesse): EQUIP ALL above UNEQUIP ALL -
            // highest-tier owned weapons + equipment, every
            // set, spinning percentage wheel.
            AddAutoEquipHighestTierRow(
                "EQUIP ALL",
                "Fit the highest-tier owned weapons and "
                + "equipment onto this vehicle - every "
                + "Space/Ground/Sky/Underwater set. "
                + "Lower-tier fitted items swap back to cargo.",
                delegate { AutoEquipHighestTier(allKey, true, true); });
            int allCount = UnequipAllCount(allKey);
            AddUnequipAllRow("all|" + allKey, "UNEQUIP ALL",
                "Unequip everything fitted on this vehicle — "
                + "primary, secondary, turrets, equipment and "
                + "stock missiles, Space/Ground/Sky/Underwater "
                + "sets (" + allCount + " fitted).",
                allCount,
                delegate { UnequipEverything(allKey); });
            }

            string weaponKey = WeaponLoadoutStore.KeyForCurrentVehicle();
            SlotProfile shipProfile = VehicleSlots.ForKey(weaponKey, selectedSlotEnv);
            if (categoryPageIndex >= 1 && categoryPageIndex <= 4)
            {
            string[] sectionNames = new string[]
            {
                "", "Primary weapons", "Secondary weapons",
                "Turrets", "Equipment"
            };
            AddSectionRow(sectionNames[categoryPageIndex]);
            string detailKey = categoryPageIndex == 4
                ? EquipmentLoadoutStore.KeyForCurrentVehicle()
                : WeaponLoadoutStore.KeyForCurrentVehicle();
            // Build #444 (Jesse): UNEQUIP ALL for just this
            // category, across all three sets (secondary also
            // unequips the stock missiles).
            if (categoryPageIndex == 4)
            {
                int equipCount = EquipmentLoadoutStore
                    .FittedCountAllSets(detailKey);
                AddUnequipAllRow("equipment|" + detailKey,
                    "UNEQUIP ALL EQUIPMENT",
                    "Unequip all equipment in the Space, "
                    + "Ground and Underwater sets ("
                    + equipCount + " fitted).",
                    equipCount,
                    delegate
                    {
                        UnequipAllCategory(detailKey, null,
                            true, "equipment");
                    });
            }
            else
            {
                WeaponRole allRole = categoryPageIndex == 1
                    ? WeaponRole.Primary
                    : categoryPageIndex == 2
                        ? WeaponRole.Secondary : WeaponRole.Turret;
                int roleCount = WeaponLoadoutStore
                    .FittedWeaponCountAllSets(detailKey, allRole);
                AddUnequipAllRow(allRole + "|" + detailKey,
                    "UNEQUIP ALL "
                    + (allRole == WeaponRole.Primary ? "PRIMARY"
                        : allRole == WeaponRole.Secondary
                            ? "SECONDARY" : "TURRETS"),
                    "Unequip all "
                    + sectionNames[categoryPageIndex]
                        .ToLowerInvariant()
                    + " in the Space, Ground, Sky and Underwater "
                    + "sets (" + roleCount + " fitted"
                    + (allRole == WeaponRole.Secondary
                        ? ", stock missiles included" : "")
                    + ").",
                    roleCount,
                    delegate
                    {
                        UnequipAllCategory(detailKey, allRole,
                            false,
                            sectionNames[categoryPageIndex]
                                .ToLowerInvariant());
                    });
            }
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                // Build #473 (Jesse): an environment category
                // shows only that set's fitted section; ALL
                // shows every set.
                if (!envCategoryAll && env != selectedSlotEnv)
                {
                    continue;
                }
                SlotProfile envProfile = VehicleSlots.ForKey(detailKey, env);
                int cap = categoryPageIndex == 1 ? envProfile.Primary
                    : categoryPageIndex == 2 ? envProfile.Secondary
                    : categoryPageIndex == 3 ? envProfile.Turret
                    : envProfile.Equipment;
                int fittedCount = categoryPageIndex == 1
                    ? WeaponLoadoutStore.FittedPrimaryCount(detailKey, env)
                    : categoryPageIndex == 2
                        ? WeaponLoadoutStore.FittedSecondaryCount(detailKey, env)
                        : categoryPageIndex == 3
                            ? WeaponLoadoutStore.FittedTurretCount(detailKey, env)
                            : EquipmentLoadoutStore.FittedIds(detailKey, env).Count;
                AddInfoRow("— " + SlotEnvironments.Label(env)
                    + " slots: " + fittedCount + " / "
                    + (categoryPageIndex == 2
                        ? "unlimited" : cap.ToString())
                    + " fitted —");
                if (categoryPageIndex == 4)
                {
                    List<string> fitted =
                        EquipmentLoadoutStore.FittedIds(detailKey, env);
                    if (fitted.Count == 0) AddInfoRow("Nothing fitted.");
                    for (int f = 0; f < fitted.Count; f++)
                    {
                        EquipmentDef def =
                            EquipmentCatalogue.Find(fitted[f]);
                        if (def != null)
                        {
                            AddFittedEquipmentRow(detailKey, def, env);
                        }
                    }
                }
                else
                {
                    WeaponRole role = categoryPageIndex == 1
                        ? WeaponRole.Primary
                        : categoryPageIndex == 2
                            ? WeaponRole.Secondary : WeaponRole.Turret;
                    int rows = categoryPageIndex == 2
                        ? fittedCount + 1
                        : System.Math.Max(cap, fittedCount);
                    int firstSlot = role == WeaponRole.Turret ? 1 : 0;
                    for (int slot = firstSlot;
                        slot < firstSlot + rows; slot++)
                    {
                        AddFittedWeaponRow(detailKey, role, slot,
                            gameManager, env);
                    }
                    if (rows == 0) AddInfoRow("No slots in this set.");
                }
            }
            // Build #438 (Jesse): unequipped items on the
            // Ship/Vehicle page itself — sell them here, or
            // FIT to re-equip. Only items with an unequipped
            // copy list (owned minus fitted on every owned
            // vehicle, the build #437 spare rule), so a sale
            // can never strip a fitted copy; unequip a fitted
            // item above and it appears here, ready to
            // re-equip or sell without leaving the page.
            AddInfoRow("— UNEQUIPPED "
                + sectionNames[categoryPageIndex].ToUpperInvariant()
                + " (IN CARGO) —");
            if (categoryPageIndex == 4)
            {
                List<EquipmentDef> unequippedGear =
                    new List<EquipmentDef>();
                for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
                {
                    EquipmentDef def = EquipmentCatalogue.All[i];
                    if (def != null
                        && EquipmentMatchesEnvCategory(def)
                        && UnequippedEquipmentCount(def) > 0)
                    {
                        unequippedGear.Add(def);
                    }
                }
                if (unequippedGear.Count == 0)
                {
                    AddInfoRow("No unequipped equipment to sell. "
                        + "Unequip a fitted item above and it "
                        + "will list here.");
                }
                else
                {
                    AddShipUnequippedControls();
                    for (int i = 0; i < unequippedGear.Count; i++)
                    {
                        AddStatsCargoEquipmentRow(
                            unequippedGear[i], detailKey);
                    }
                }
            }
            else
            {
                WeaponRole unequippedRole = categoryPageIndex == 1
                    ? WeaponRole.Primary
                    : categoryPageIndex == 2
                        ? WeaponRole.Secondary : WeaponRole.Turret;
                List<WeaponDef> unequippedWeapons =
                    new List<WeaponDef>();
                foreach (WeaponDef def in
                    WeaponCatalogue.ByRole(unequippedRole))
                {
                    if (def != null
                        && WeaponMatchesEnvCategory(def)
                        && UnequippedWeaponCount(def) > 0)
                    {
                        unequippedWeapons.Add(def);
                    }
                }
                if (unequippedWeapons.Count == 0)
                {
                    AddInfoRow("No unequipped "
                        + sectionNames[categoryPageIndex]
                            .ToLowerInvariant()
                        + " to sell. Unequip a fitted weapon "
                        + "above and it will list here.");
                }
                else
                {
                    AddShipUnequippedControls();
                    for (int i = 0; i < unequippedWeapons.Count; i++)
                    {
                        AddStatsCargoWeaponRow(
                            unequippedWeapons[i], detailKey);
                    }
                }
            }
            }
            if (categoryPageIndex == 5)
            {
                // Build #444 (Jesse): Equip Presets section.
                ShowEquipPresetsSection(data);
            }
            if (categoryPageIndex >= 6)
            {
            // Build #410 / v402 (Jesse): Cargo detail — everything
            // in the hold, mission-only goods included (they are
            // cargo even though they never appear in Commodities).
            // Build #417 (Jesse): broken down into trade
            // subcategories — All groups rows under subcategory
            // headers; a subcategory page shows only its own rows.
            AddSectionRow(selectedCargoCategory.HasValue
                ? "Cargo — " + CommodityData.TradeCategoryLabel(
                    selectedCargoCategory.Value)
                : "Cargo — All");
            AddEnvCategoryRow();
            AddInfoRow(EnvCategoryInfoText());
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                AddInfoRow("Economy data is not available yet.");
            }
            else
            {
                AddInfoRow("Hold: " + economy.CargoUsed + " / "
                    + economy.CargoCapacity + " t · "
                    + Mathf.Max(0, economy.CargoCapacity - economy.CargoUsed)
                    + " t free");
                // Build #446 (Jesse): sell every commodity in
                // the hold from the Cargo page itself.
                AddAutoEquipHighestTierRow(
                    "AUTO EQUIP HIGHEST TIER",
                    "Fit the highest-tier owned weapons and "
                    + "equipment in cargo onto the current "
                    + "vehicle — every set. Lower-tier "
                    + "fitted items swap back to cargo.",
                    delegate
                    {
                        AutoEquipHighestTier(
                            WeaponLoadoutStore
                                .KeyForCurrentVehicle(),
                            true, true);
                    });
                // Jesse (2026-12-26): equip ANY owned
                // weapons into any EMPTY weapon slots.
                AddAutoEquipHighestTierRow(
                    "FILL EMPTY WEAPON SLOTS",
                    "Equip any owned weapons from cargo "
                    + "into every empty primary, secondary "
                    + "and turret slot on the current "
                    + "vehicle — every set. Fitted "
                    + "weapons are never swapped or "
                    + "removed.",
                    delegate
                    {
                        EquipAnyWeaponsIntoEmptySlots(
                            WeaponLoadoutStore
                                .KeyForCurrentVehicle());
                    });
                AddSellAllCommoditiesRow(economy);
                CommodityData.TradeCategory[] cargoCategories =
                    (CommodityData.TradeCategory[])System.Enum.GetValues(
                        typeof(CommodityData.TradeCategory));
                int cargoRows = 0;
                for (int i = 0; i < cargoCategories.Length; i++)
                {
                    CommodityData.TradeCategory cargoCategory =
                        cargoCategories[i];
                    if (selectedCargoCategory.HasValue
                        && selectedCargoCategory.Value != cargoCategory)
                    {
                        continue;
                    }
                    int subTypes = 0;
                    int subTons = 0;
                    for (int c = 0; c < CommodityData.CommodityCount; c++)
                    {
                        CommodityId commodity = (CommodityId)c;
                        if (CommodityData.CategoryOf(commodity)
                            != cargoCategory)
                        {
                            continue;
                        }
                        int qty = economy.GetCargo(commodity);
                        if (qty > 0
                            && CommodityMatchesEnvCategory(
                                commodity))
                        {
                            subTypes++;
                            subTons += qty * EconomyManager.CargoTonsPerItem;
                        }
                    }
                    if (subTypes == 0) continue;
                    AddSectionRow(CommodityData.TradeCategoryLabel(
                            cargoCategory)
                        + " — " + subTypes
                        + (subTypes == 1 ? " item type" : " item types")
                        + " · " + subTons + " t");
                    for (int c = 0; c < CommodityData.CommodityCount; c++)
                    {
                        CommodityId commodity = (CommodityId)c;
                        if (CommodityData.CategoryOf(commodity)
                            != cargoCategory)
                        {
                            continue;
                        }
                        int qty = economy.GetCargo(commodity);
                        if (qty <= 0
                            || !CommodityMatchesEnvCategory(
                                commodity))
                        {
                            continue;
                        }
                        cargoRows++;
                        GameObject rowGO = AddRow(80f);
                        ItemIcons.AddIconChip(rowGO.transform,
                            ItemIcons.ForCommodity(commodity));
                        int priceHere = economy.GetPrice(
                            commodity, currentTown);
                        Text info = CreateText(rowGO.transform,
                            CommodityData.DisplayName(commodity)
                            + "\n" + qty + " t · "
                            + CommodityData.TradeCategoryLabel(
                                CommodityData.CategoryOf(commodity))
                            + " · " + priceHere + " cr each here",
                            20, textColor, TextAnchor.MiddleLeft);
                        LayoutElement infoSize =
                            info.gameObject.AddComponent<LayoutElement>();
                        infoSize.flexibleWidth = 1f;
                        // Build #446 (Jesse): every commodity
                        // in the hold can be sold right here —
                        // no stock/filter/selection gate. At
                        // the owned Kaamo Club it stores free
                        // instead (existing rule).
                        CommodityId rowCommodity = commodity;
                        Button sellButton = CreateButton(
                            rowGO.transform,
                            AtKaamoStorageAccess
                                ? "STORE ALL x" + qty
                                : "SELL ALL x" + qty + "\n+"
                                    + ((long)priceHere * qty)
                                        .ToString("N0") + " cr",
                            20, sellColor,
                            delegate
                            {
                                SellCargoCommodity(rowCommodity);
                            });
                        AddFixedSize(sellButton.gameObject,
                            260f, 64f);
                    }
                }
                if (cargoRows == 0) AddInfoRow("Cargo hold is empty.");
            }
            }
        }

        /// <summary>Build #472 (Jesse): top-level Cargo tab —
        /// everything in the hold in one place, sellable
        /// here: commodities (quantity selector x1/x5/x10/
        /// MAX, sell-all row) and tractor-recovered weapon /
        /// equipment copies at 1 t each (v581; build
        /// #471 ledger), capped at the looted copies so a
        /// sale here never touches bought/fitted gear beyond
        /// the hold. Same prices, full buy-price gear refund and Kaamo
        /// STORE rule as every other sell path; selling or
        /// storing looted gear frees its tonnage (the ledger
        /// release in the loadout/storage stores).</summary>
        private void ShowCargoTab()
        {
            ClearContent();
            AddRowColourLegend();
            AddSectionRow("Cargo");
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                AddInfoRow("Economy data is not available yet.");
                return;
            }
            int used = economy.CargoUsed;
            int cap = economy.CargoCapacity;
            int commodityTons = economy.CommodityCargoTons;
            int lootedTons = economy.LootedCargoTons;
            List<LootedCargoEntry> looted =
                economy.LootedCargoSnapshot();
            AddInfoRow("Hold: " + used + " / " + cap + " t · "
                + Mathf.Max(0, cap - used) + " t free"
                + (used > cap
                    ? " · OVERFULL by " + (used - cap) + " t"
                    : "")
                + "\nCommodities: " + commodityTons + " t"
                + " · Recovered gear: " + lootedTons + " t ("
                + looted.Count
                + (looted.Count == 1 ? " copy" : " copies") + ")"
                + (AtKaamoStorageAccess
                    ? "\nAt " + (AtThynomeStation
                            ? "the Thynome station"
                            : "your Kaamo Club")
                        + ", STORE ALL CARGO moves the whole "
                        + "hold into storage — no credits."
                    : ""));
            AddEnvCategoryRow();
            AddInfoRow(EnvCategoryInfoText());
            AddPurchaseQuantityRow();
            AddAutoEquipHighestTierRow(
                "AUTO EQUIP HIGHEST TIER",
                "Fit the highest-tier owned weapons and "
                + "equipment in cargo onto the current "
                + "vehicle — every Space/Ground/Sky/"
                + "Underwater set. Lower-tier fitted items "
                + "swap back to cargo.",
                delegate
                {
                    AutoEquipHighestTier(
                        WeaponLoadoutStore
                            .KeyForCurrentVehicle(),
                        true, true);
                });
            // Jesse (2026-12-26): another cargo button —
            // equip ANY owned weapons into any EMPTY
            // weapon slots (no swapping fitted weapons).
            AddAutoEquipHighestTierRow(
                "FILL EMPTY WEAPON SLOTS",
                "Equip any owned weapons from cargo into "
                + "every empty primary, secondary and "
                + "turret slot on the current vehicle "
                + "— every Space/Ground/Sky/Underwater "
                + "set. Fitted weapons are never swapped "
                + "or removed.",
                delegate
                {
                    EquipAnyWeaponsIntoEmptySlots(
                        WeaponLoadoutStore
                            .KeyForCurrentVehicle());
                });
            AddSellAllCommoditiesRow(economy);

            // Commodities, grouped by trade category.
            AddSectionRow("Commodities — " + commodityTons + " t");
            CommodityData.TradeCategory[] categories =
                (CommodityData.TradeCategory[])Enum.GetValues(
                    typeof(CommodityData.TradeCategory));
            int commodityRows = 0;
            for (int i = 0; i < categories.Length; i++)
            {
                CommodityData.TradeCategory category = categories[i];
                int subTypes = 0;
                int subTons = 0;
                for (int c = 0; c < CommodityData.CommodityCount; c++)
                {
                    CommodityId commodity = (CommodityId)c;
                    if (CommodityData.CategoryOf(commodity) != category)
                    {
                        continue;
                    }
                    int qty = economy.GetCargo(commodity);
                    if (qty > 0
                        && CommodityMatchesEnvCategory(commodity))
                    {
                        subTypes++;
                        subTons += qty * EconomyManager.CargoTonsPerItem;
                    }
                }
                if (subTypes == 0) continue;
                AddInfoRow("— " + CommodityData.TradeCategoryLabel(
                        category)
                    + " · " + subTypes
                    + (subTypes == 1 ? " type" : " types")
                    + " · " + subTons + " t —");
                for (int c = 0; c < CommodityData.CommodityCount; c++)
                {
                    CommodityId commodity = (CommodityId)c;
                    if (CommodityData.CategoryOf(commodity) != category)
                    {
                        continue;
                    }
                    int qty = economy.GetCargo(commodity);
                    if (qty <= 0
                        || !CommodityMatchesEnvCategory(commodity))
                    {
                        continue;
                    }
                    commodityRows++;
                    GameObject rowGO = AddRow(80f);
                    ApplyRowColour(rowGO,
                        commodity == selectedCommodity
                            ? rowSelectedColor : ownedRowColor);
                    ItemIcons.AddIconChip(rowGO.transform,
                        ItemIcons.ForCommodity(commodity));
                    int priceHere = economy.GetPrice(
                        commodity, currentTown);
                    Text info = CreateText(rowGO.transform,
                        CommodityData.DisplayName(commodity)
                        + "\n" + qty + " t · " + priceHere
                        + " cr each here · worth +"
                        + ((long)priceHere * qty).ToString("N0")
                        + " cr",
                        20, textColor, TextAnchor.MiddleLeft);
                    LayoutElement infoSize =
                        info.gameObject.AddComponent<LayoutElement>();
                    infoSize.flexibleWidth = 1f;
                    if (commodity == selectedCommodity)
                    {
                        info.color = selectedTextColor;
                    }
                    CommodityId rowCommodity = commodity;
                    Button cargoTap = info.gameObject
                        .AddComponent<Button>();
                    cargoTap.transition =
                        Selectable.Transition.None;
                    cargoTap.onClick.AddListener(
                        AudioManager.PlayClick);
                    cargoTap.onClick.AddListener(delegate
                    {
                        SelectCommodity(rowCommodity);
                    });
                    Button sellButton = CreateButton(rowGO.transform,
                        CommoditySellLabel(commodity), 20, sellColor,
                        delegate
                        {
                            SellCommodityQuantity(rowCommodity);
                        });
                    AddFixedSize(sellButton.gameObject, 280f, 64f);
                }
            }
            if (commodityRows == 0)
            {
                AddInfoRow(envCategoryAll
                    ? "No commodities in the hold."
                    : "No " + SlotEnvironments.Label(selectedSlotEnv)
                        + " commodities in the hold — tap ALL "
                        + "for every category.");
            }

            // Tractor-recovered gear occupying cargo (build
            // #471), aggregated per item.
            AddSectionRow("Recovered gear in cargo — "
                + lootedTons + " t");
            if (looted.Count == 0)
            {
                AddInfoRow("No recovered weapons or equipment in "
                    + "the hold. Gear your tractor beam pulls in "
                    + "lists here at 1 t per copy; bought and "
                    + "fitted gear takes no cargo space.");
                return;
            }
            List<string> order = new List<string>();
            Dictionary<string, List<LootedCargoEntry>> byItem =
                new Dictionary<string, List<LootedCargoEntry>>();
            for (int i = 0; i < looted.Count; i++)
            {
                string key = (looted[i].isWeapon ? "W|" : "E|")
                    + looted[i].id;
                List<LootedCargoEntry> list;
                if (!byItem.TryGetValue(key, out list))
                {
                    list = new List<LootedCargoEntry>();
                    byItem[key] = list;
                    order.Add(key);
                }
                list.Add(looted[i]);
            }
            int shownGear = 0;
            for (int i = 0; i < order.Count; i++)
            {
                List<LootedCargoEntry> copies = byItem[order[i]];
                bool isWeapon = copies[0].isWeapon;
                string id = copies[0].id;
                // Build #473 (Jesse): environment category
                // filters recovered gear too.
                bool gearMatches = isWeapon
                    ? WeaponMatchesEnvCategory(
                        WeaponCatalogue.Find(id))
                    : EquipmentMatchesEnvCategory(
                        EquipmentCatalogue.Find(id));
                if (!gearMatches)
                {
                    continue;
                }
                shownGear++;
                int tons = 0;
                string perCopy = "";
                for (int c = 0; c < copies.Count; c++)
                {
                    tons += copies[c].tons;
                    perCopy += (c == 0 ? "" : " + ")
                        + copies[c].tons + " t";
                }
                GameObject rowGO = AddRow(96f);
                ApplyRowColour(rowGO, IsStoreRowSelected(
                        (isWeapon ? "weapon|" : "equipment|") + id)
                    ? rowSelectedColor : ownedRowColor);
                string name;
                string detail;
                Button sellButton = null;
                if (isWeapon)
                {
                    WeaponDef def = WeaponCatalogue.Find(id);
                    name = def != null ? def.Name : id;
                    detail = "Weapon · in cargo x" + copies.Count
                        + " · " + tons + " t (" + perCopy + ")"
                        + "\nOwned x"
                        + WeaponLoadoutStore.OwnedCount(id)
                        + " · selling frees 1 t per copy";
                    if (def != null)
                    {
                        ItemIcons.AddIconChip(rowGO.transform,
                            ItemIcons.ForWeapon(def));
                        WeaponDef sellDef = def;
                        int sellCap = copies.Count;
                        sellButton = CreateButton(rowGO.transform,
                            WeaponSellLabel(def, sellCap), 20,
                            sellColor,
                            delegate
                            {
                                SellWeaponQuantity(sellDef, sellCap);
                            });
                    }
                }
                else
                {
                    EquipmentDef def = EquipmentCatalogue.Find(id);
                    name = def != null ? def.Name : id;
                    detail = "Equipment · in cargo x" + copies.Count
                        + " · " + tons + " t (" + perCopy + ")"
                        + "\nOwned x"
                        + EquipmentLoadoutStore.OwnedCount(id)
                        + " · selling frees 1 t per copy";
                    if (def != null)
                    {
                        ItemIcons.AddIconChip(rowGO.transform,
                            ItemIcons.ForEquipment(def.Id));
                        EquipmentDef sellDef = def;
                        int sellCap = copies.Count;
                        sellButton = CreateButton(rowGO.transform,
                            GearSellLabel(def, sellCap), 20,
                            sellColor,
                            delegate
                            {
                                SellEquipmentQuantity(sellDef, sellCap);
                            });
                    }
                }
                Text info = CreateText(rowGO.transform,
                    name + "\n" + detail, 20, textColor,
                    TextAnchor.MiddleLeft);
                LayoutElement infoSize =
                    info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
                MakeRowSelectable(info,
                    (isWeapon ? "weapon|" : "equipment|") + id);
                if (sellButton != null)
                {
                    AddFixedSize(sellButton.gameObject, 280f, 64f);
                    // Keep the info column left of the button.
                    info.transform.SetSiblingIndex(1);
                }
            }
            if (shownGear == 0 && !envCategoryAll)
            {
                AddInfoRow("No " + SlotEnvironments.Label(selectedSlotEnv)
                    + " recovered gear in the hold — tap ALL "
                    + "for every category.");
            }
        }

        // Build #354: GoF2 Status menu target — existing player
        // state only (credits/reputation/cargo/vehicle/fleet).
        private void ShowStatusTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            AddSectionRow("Status");
            AddInfoRow("Station: " + DisplayTownName(currentTown)
                + "\n" + GalaxyTravel.SystemFor(GameManager.CurrentWorld)
                + " — " + GalaxyTravel.DisplayName(GameManager.CurrentWorld));
            AddInfoRow("Current vehicle: " + gameManager.EffectiveVehicleData().DisplayName);
            AddInfoRow("Credits: " + gameManager.Credits.ToString("N0") + " cr"
                + "\nReputation: " + gameManager.Reputation);
            if (EconomyManager.Instance != null)
            {
                AddInfoRow("Cargo: " + EconomyManager.Instance.CargoUsed
                    + " / " + EconomyManager.Instance.CargoCapacity + "t");
            }
            AddInfoRow("Owned vehicles: " + TotalOwnedVehicles()
                + "\nWingmen: " + ReadWingmanRoster().Count);
            // Build #415 (Jesse 2026-12-19): ally/enemy faction
            // status, GoF2-style — every faction, its band and
            // standing bar. Allied/Friendly defend you; Hostile
            // attacks on sight; a fitted Signature stops that
            // faction attacking.
            AddSectionRow("Faction Status");
            AddInfoRow("Destroying a faction's vehicles moves it"
                + " 10% toward 0% and its rival 10% toward 100% per"
                + " kill (Terran/Vossk, Nivelian/Midorian, ...)."
                + " Allied and Friendly"
                + " factions defend you; Hostile factions attack"
                + " on sight. A fitted Signature stops that faction"
                + " attacking you. To restore a faction's status,"
                + " destroy its enemies (+4 per kill while it is"
                + " below neutral), or occasionally a diplomat"
                + " agent in a hangar lounge will take a bribe to"
                + " make it neutral again. Neutral is the middle"
                + " of the bar, at 50%.");
            for (int fi = 0; fi < FactionData.FactionCount; fi++)
            {
                FactionId faction = (FactionId)fi;
                int standing = FactionStanding.Get(faction);
                // Build #417 (Jesse): neutral sits in the
                // middle of the bar at 50% — percent label
                // (-100 = 0%, 0 = 50%, +100 = 100%) and a
                // centre marker after the 10th of 20 cells,
                // so a neutral faction reads exactly half.
                int percent = Mathf.RoundToInt(
                    (standing + 100) / 2f);
                int filled = Mathf.Clamp(
                    Mathf.RoundToInt((standing + 100) / 10f), 0, 20);
                string cells = new string('\u2588', filled)
                    + new string('\u2591', 20 - filled);
                string bar = cells.Substring(0, 10) + "|"
                    + cells.Substring(10);
                AddInfoRow(FactionData.FactionName(faction)
                    + " — " + FactionData.StatusName(
                        FactionData.StatusOf(standing))
                    + " (" + percent + "%)\n" + bar
                    + "\nRival: " + FactionData.FactionShortName(
                        FactionData.RivalOf(faction)));
            }
            if (KaamoPirateOutposts.IsOwned)
            {
                AddInfoRow("Kaamo Club: yours — storage available at the club.");
            }
            else if (KaamoPirateOutposts.StorageAccessGranted)
            {
                AddInfoRow("Kaamo Club: pirates present — your stored items are still at the club.");
            }
        }

        private void ShowVehiclesTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            // 2026-12-01 (Jesse): the SHIP STATS panel replaces the
            // list while it is open (opened from the featured card).
            if (shipStatsOpen)
            {
                ShowShipStatsPanel();
                return;
            }
            // 2026-12-01 (Jesse): the featured card follows the
            // vehicle currently shown in the hangar (SelectedVehicle)
            // and lists first, above the rest of the roster. It is
            // NOT fixed on the Batmobile anymore — tapping a row to
            // preview or switch a vehicle moves the featured card to
            // that vehicle. The card only pins when it passes the
            // current origin filter, so a filtered list still reports
            // "no vehicles" exactly as before.
            // 2026-12-03 (Jesse, build #78): same for the ownership
            // filter — the card only pins when the featured vehicle
            // passes it too (an owned featured card never pins under
            // For Sale, and vice versa).
            AddOwnershipCompactFilterRow();
            if (!string.IsNullOrEmpty(vehicleSearchText))
            {
                AddInfoRow("Search: \"" + vehicleSearchText
                    + "\" — showing matching vehicles in the current "
                    + "category/ownership filters. CLEAR in the search "
                    + "bar shows the full list.");
            }
            // Build #412 (Jesse): faction stock at this garage.
            AddInfoRow(GarageStock.Describe(currentTown));
            // Build #433 (Jesse): Docked Vehicles category —
            // say what the list is while it is selected.
            if (selectedOwnershipFilter == VehicleOrigin.OwnershipFilter.Docked)
            {
                AddInfoRow("Docked Vehicles: your vehicles left docked at this hangar. Switch to one here to fly it again — the vehicle you leave will stay docked here instead.");
            }
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            // Build #417 (Jesse): the featured card also only
            // pins when stocked here — owned, or one of the 15
            // for sale — never as a 16th for-sale row.
            bool featuredPinned = featuredMod != null
                ? (selectedVehicleCategory == VehicleOrigin.OriginCategory.All
                    || VehicleOrigin.IsInCategoryForMod(featuredMod, selectedVehicleCategory))
                    && PassesModOwnership(featuredMod)
                    && GarageStock.IsModStocked(featuredMod, currentTown,
                        ModManager.IsOwned(featuredMod.Id))
                : (selectedVehicleCategory == VehicleOrigin.OriginCategory.All
                    || VehicleOrigin.IsInCategory(featuredId, selectedVehicleCategory))
                    && PassesVehicleOwnership(featuredId)
                    && GarageStock.IsStocked(featuredId, currentTown,
                        IsOwned(featuredId));
            if (featuredPinned && !(featuredMod != null
                    ? MatchesVehicleSearch(featuredMod.DisplayName)
                    : MatchesVehicleSearch(featuredId)))
            {
                featuredPinned = false;
            }
            // Display order is explicit (not enum order).
            VehicleId[] order = new VehicleId[]
            {
                // 2026-11-29 garagevehicles: 17 converted GLB vehicles,
                // price-ascending after the existing five. One uniform
                // roster in every garage (Jesse: any vehicle he adds
                // goes into EVERY garage).
                // 2026-11-29 gof1ships: 17 GoF1 ships stable-inserted by
                // price into the gof2ships order (existing 81 entries keep
                // their relative order). One uniform roster in every garage
                // (Jesse: any vehicle he adds goes into EVERY garage).
                // Cronus stays LAST (GoF2 price 0, quest/gift ship).
                VehicleId.Batmobile, VehicleId.DeLorean, VehicleId.Duster,
                VehicleId.Bulwark, VehicleId.Mammoth, VehicleId.Icarus,
                VehicleId.MercHovercar, VehicleId.Hawk, VehicleId.Hiro,
                VehicleId.CyberpunkHovercar, VehicleId.MagicSchoolBus,
                VehicleId.MagicSchoolBusNormal, VehicleId.FlyingCar,
                VehicleId.Fury, VehicleId.SciFiCar, VehicleId.Hera,
                VehicleId.CyberpunkCar2, VehicleId.Centaur, VehicleId.Whaler,
                VehicleId.HSoc, VehicleId.PoliceCar, VehicleId.TronCitizenCar,
                VehicleId.Gof2Betty, VehicleId.FutureCar, VehicleId.RetroCar,
                VehicleId.Groza, VehicleId.Razor6, VehicleId.TerzoMillennio,
                VehicleId.MuscleCar, VehicleId.CyberpunkCar, VehicleId.Gof2Wasp,
                VehicleId.Nemesis, VehicleId.Rhino, VehicleId.Corvette,
                // 2026-11-30 moon-rovers: price-inserted (Hauler 22,000
                // between Corvette 21,000 and Phantom 22,700; Rover
                // 26,000 between Gryphon 24,100 and Night Owl 26,500).
                // One uniform roster in every garage (Jesse: any vehicle
                // he adds goes into EVERY garage) — the moon dock uses
                // this same GarageUI, so rovers are buyable there too.
                VehicleId.MoonHauler,
                VehicleId.Phantom, VehicleId.Ward, VehicleId.Wraith,
                // 2026-12-02 build #51: Dark Knight Tumbler, 25,000 cr —
                // price-inserted between Gryphon (24,100) and MoonRover
                // (26,000).
                // 2026-12-02 build #54: second Tumbler ("Dark Knight
                // Tumbler II"), also 25,000 cr — same price, so it
                // sits directly after the first Tumbler.
                // 2026-12-03 build #56: Tumbler + Canon, 25,500 cr —
                // price-inserted between the second Tumbler (25,000)
                // and MoonRover (26,000).
                // 2026-12-03 build #55: Tumbler + Tank Tracks, 25,750
                // cr — price-inserted between the Canon (25,500) and
                // MoonRover (26,000).
                VehicleId.Gryphon, VehicleId.Tumbler, VehicleId.TumblerRigged, VehicleId.TumblerCanon, VehicleId.TumblerTracks,
                // 2026-12-10 build #323/#327: RoboCop Car, 22,000 cr — Jesse's
                // RoboCop (1987) police cruiser; sits with the premium
                // ground cars (Tumbler family). Was missing from the
                // roster in #323, so it never showed in the hangar.
                VehicleId.RoboCopCar,
                // 2026-12-11 build #364: Iron Man, 32,000 cr —
                // Jesse's red-arm repaint suit; sits with his
                // other hero vehicles (RoboCop Car).
                VehicleId.IronMan,
                // 2026-12-13 build #382 (v374): Atreides
                // Ornithopter, 38,000 cr — sits with Jesse's
                // hero vehicles (Iron Man). One uniform roster
                // in every garage.
                VehicleId.Ornithopter,
                // 2026-12-13 build #383 (v375): Ghostbusters
                // Ecto-1, 26,000 cr — sits with Jesse's hero
                // vehicles (Iron Man, Ornithopter). One uniform
                // roster in every garage.
                VehicleId.Ecto1,
                // 2026-12-14 build #384 (v376): Cybertruck,
                // 24,000 cr — sits with Jesse's hero vehicles
                // (Iron Man, Ornithopter, Ecto-1). One uniform
                // roster in every garage.
                VehicleId.Cybertruck,
                VehicleId.MysteryMachine,
                VehicleId.JurassicJeep,
                VehicleId.JurassicExplorer,
                VehicleId.HummerH2Limo,
                VehicleId.HummerH2,
                VehicleId.CybertruckVariant,
                VehicleId.GadgetMobile1,
                VehicleId.GadgetMobile2,
                VehicleId.AlienFighterID4,
                VehicleId.CityDestroyerID4,
                // 2026-12-14 build #389 (v381): Dune Harvester,
                // 175,000 cr proposed — sits with the Jesse-supplied
                // hero vehicles. One uniform roster in every garage.
                VehicleId.DuneHarvester,
                VehicleId.N8FlyingCar,
                VehicleId.MenInBlackFlyingCar,
                // 2026-12-15 build #394 (v386): Armageddon Shuttle, 120,000 cr proposed — one uniform roster in every garage.
                VehicleId.ArmageddonShuttle,
                // 2026-12-17 build #395 (v387): Starship Enterprise NCC-1701, 450,000 cr proposed — one uniform roster in every garage.
                VehicleId.EnterpriseNCC1701,
                // 2026-12-17 build #400 (v392): TMNT Turtle Van, 32,000 cr proposed — one uniform roster in every garage.
                VehicleId.TmntTurtleVan,
                // 2026-12-17 build #400 (v392): Optimus Prime G1 Truck and Trailer, 48,000 cr proposed — one uniform roster in every garage.
                VehicleId.OptimusPrimeG1,
                // 2026-12-17 build #400 (v392): Optimus Prime Movie Truck and Trailer, 55,000 cr proposed — one uniform roster in every garage.
                VehicleId.OptimusPrimeMovie,
                // 2026-12-17 build #400 (v392): Classic Bumblebee Camaro, 36,000 cr proposed — one uniform roster in every garage.
                VehicleId.BumblebeeClassicCamaro,
                // 2026-12-17 build #400 (v392): Modern Bumblebee Camaro, 42,000 cr proposed — one uniform roster in every garage.
                VehicleId.BumblebeeModernCamaro,
                // 2026-12-17 build #401 (v393): Knight Rider KITT, 40,000 cr proposed — one uniform roster in every garage.
                VehicleId.KnightRiderKitt,
                // 2026-12-17 build #401 (v393): Green Hornet Car, 45,000 cr proposed — one uniform roster in every garage.
                VehicleId.GreenHornetCar,
                // 2026-12-17 build #401 (v393): Mad Max Interceptor, 38,000 cr proposed — one uniform roster in every garage.
                VehicleId.MadMaxInterceptor,
                // 2026-12-17 build #401 (v393): General Lee, 36,000 cr proposed — one uniform roster in every garage.
                VehicleId.GeneralLee,
                // 2026-12-17 build #401 (v393): Mutt Cutts Van, 28,000 cr proposed — one uniform roster in every garage.
                VehicleId.MuttCuttsVan,
                // 2026-12-17 build #401 (v393): Lightning McQueen, 65,000 cr proposed — one uniform roster in every garage.
                VehicleId.LightningMcQueen,
                // 2026-12-18 build #412: Cloud Cutter, 45,000 cr proposed — one uniform roster in every garage; also the new-game starter.
                VehicleId.CloudCutter,
                // 2026-12-19 build #415: Oscar Mayer Wienermobile, 25,000 cr proposed — regular/faction garages only (GarageStock gate).
                VehicleId.OscarMayerWienermobile,
                // 2026-12-20 build #445 (v437): X-Wing T-65B, 85,000 cr proposed — Star Wars hangar section (also Downloaded), regular/faction garages only (GarageStock gate).
                VehicleId.XWingT65B,
                // 2026-12-20 build #445 (v437): TIE Fighter, 65,000 cr proposed — Star Wars hangar section (also Downloaded), regular/faction garages only (GarageStock gate).
                VehicleId.TieFighter,
                // 2026-12-23 build #497 (v489): James Bond Lotus Esprit, 65,000 cr proposed — regular/faction garages only (GarageStock gate).
                VehicleId.JamesBondLotusEsprit,
                // 2026-12-23 build #498 (v490): Jesse's original James Bond Lotus Esprit credited to Jesse, original mesh/texture plus propellers/wheel-well covers — regular/faction garages only (GarageStock gate).
                VehicleId.JamesBondLotusEspritOriginal,
                // v581 (Jesse, 2026-12-27): Green / Red Ranger Cars, 55,000 cr proposed — regular/faction garages only (GarageStock gate).
                VehicleId.GreenRangerCar,
                VehicleId.RedRangerCar,
                // v600 (Jesse, 2026-12-28): Jim Hopper Police Blazer, 45,000 cr proposed — purchase only on the Stranger Things planet (GarageStock gate). Idea by Sarah.
                VehicleId.JimHopperPoliceBlazer,
                // v601 (Jesse, 2026-12-28): Surfer Boy Pizza Van, 40,000 cr proposed — purchase only on the Stranger Things planet (GarageStock gate). Idea by Sarah.
                VehicleId.SurferBoyPizzaVan,
                // v602 (Jesse, 2026-12-28): Murray's Truck, 42,000 cr proposed — purchase only on the Stranger Things planet (GarageStock gate). Idea by Sarah.
                VehicleId.MurraysTruck,
                // v603 (Jesse, 2026-12-28): Billy's Blue Camaro, 48,000 cr proposed — purchase only on the Stranger Things planet (GarageStock gate). Idea by Sarah.
                VehicleId.BillysBlueCamaro,
                VehicleId.VoidDragonBossShip,
                VehicleId.MoonRover, VehicleId.Gof2NightOwl, VehicleId.Nasrrk,
                // 2026-12-02 build #53: Batpod, 28,000 cr —
                // price-inserted between Nasrrk (26,900) and Draaken
                // (28,900).
                VehicleId.Batpod,
                VehicleId.Draaken, VehicleId.Skanarr, VehicleId.Gof2Inflict,
                VehicleId.Gof2Hiro, VehicleId.Gof2Hector, VehicleId.Gof2Badger,
                VehicleId.Gof2Cicero, VehicleId.Gof2Azov, VehicleId.Gof2Type43,
                VehicleId.Gof2Furious, VehicleId.Gof2BergerCrossXT,
                VehicleId.Gof2Salvhn, VehicleId.Gof2Taipan, VehicleId.Gof2VolNoor,
                VehicleId.Gof2Hera, VehicleId.Gof2Teneta, VehicleId.Gof2HSoc,
                VehicleId.Gof2Cormorant, VehicleId.Gof2Hatsuyuki,
                VehicleId.Gof2Anaan, VehicleId.Gof2Dace, VehicleId.VolNoor, VehicleId.Gof2NTirrk,
                VehicleId.Gof2Groza, VehicleId.Zephyr, VehicleId.Gof2Razor6, VehicleId.Gof2Tyrion,
                VehicleId.Gof2Hernstein, VehicleId.Gof2Velasco,
                VehicleId.Gof2Rhino, VehicleId.Gof2NuyangII,
                VehicleId.Gof2Phantom, VehicleId.Gof2Ward, VehicleId.Gof2Wraith,
                VehicleId.Gof2KSuukk, VehicleId.Gof2Gryphon, VehicleId.Gof2Kinzer,
                VehicleId.Gof2Veteran, VehicleId.Gof2Typhon, VehicleId.Gof2Aegir,
                VehicleId.Gof2Mantis, VehicleId.Gof2BlueFyre,
                VehicleId.Gof2GatorCustom, VehicleId.Gof2Nasrrk,
                VehicleId.Gof2Scimitar, VehicleId.Gof2Ghost,
                VehicleId.Gof2Nemesis, VehicleId.Gof2Amboss,
                VehicleId.Gof2GrozaMkII, VehicleId.Gof2Darkzov,
                VehicleId.Gof2DarkAngel, VehicleId.Gof2BergerCrossSpecial,
                VehicleId.Gof2PhantomXT, VehicleId.Gof2TenetaRED,
                VehicleId.Gof2VoidX, VehicleId.Gof2KinzerRS,
                VehicleId.Gof2Bloodstar, VehicleId.Gof2SKanarr,
                // 2026-11-29 spacecommander: 26 converted ships,
                // price-ascending, appended after the full existing order.
                // One uniform roster in every garage (Jesse: any vehicle
                // he adds goes into EVERY garage).
                VehicleId.Gof2Specter, VehicleId.Gof2Cronus, VehicleId.VoidCarrierV2,
                // 2026-12-01 spacecommander variants (222..244): each
                // variant lists right after its base hull (same price,
                // so the price-ascending order is preserved).
                VehicleId.SCVulture, VehicleId.SCVultureEmber, VehicleId.SCVultureJade,
                VehicleId.SCVultureShadow, VehicleId.SCVultureGhost,
                VehicleId.SCHawk, VehicleId.SCCobra, VehicleId.SCHornet,
                VehicleId.SCManta, VehicleId.SCViper, VehicleId.SCEagle, VehicleId.SCBlackSwan,
                VehicleId.SCMamba, VehicleId.SCGorilla, VehicleId.SCGorillaCrimson,
                VehicleId.SCGorillaJade, VehicleId.SCRhino, VehicleId.SCRhinoCrimson,
                VehicleId.SCRhinoJade, VehicleId.SCCaesar,
                VehicleId.SCHippo, VehicleId.SCBrutus, VehicleId.SCDoomRider,
                VehicleId.SCDoomRiderEmber, VehicleId.SCDoomRiderCrimson,
                VehicleId.SCPretorian, VehicleId.SCGodzilla, VehicleId.SCGodzillaSolar,
                VehicleId.SCGodzillaVerdant, VehicleId.SCMule, VehicleId.SCMuleSlate,
                VehicleId.SCExecutor, VehicleId.SCExecutorSlate, VehicleId.SCExecutorEmber,
                VehicleId.SCRodan, VehicleId.SCRodanSolar, VehicleId.SCRodanCopper,
                VehicleId.SCBronto, VehicleId.SCBrontoGold, VehicleId.SCQuad,
                VehicleId.SCQuadAzure, VehicleId.SCQuadCrimson, VehicleId.SCQuadGold,
                VehicleId.SCQuadJade,
                // 2026-11-29 driveships (GoF3): 79 GoF3 ships,
                // price-ascending, appended after the full existing order.
                // One uniform roster in every garage (Jesse: any vehicle
                // he adds goes into EVERY garage).
                VehicleId.SCGidorah, VehicleId.SCRex, VehicleId.SCTriad, VehicleId.SCTriadGold,
                VehicleId.SCApocalypse, VehicleId.SCMech,
                // 2026-12-01 Jesse ships: the 12 website/pCloud mod
                // vehicles + the 3 Discord ships as built-ins
                // (enums 246..260), appended after the full existing
                // order — one uniform roster in every garage.
                VehicleId.BatwingFlash, VehicleId.BatwingArkhamAsylum, VehicleId.BatwingBatplane1985, VehicleId.BatwingShadowbot, VehicleId.BatwingTAS, VehicleId.BatwingForever, VehicleId.BatwingJLCrisis, VehicleId.BatwingTDKR, VehicleId.BatwingArkhamKnight, VehicleId.Batwing1989, VehicleId.InnerspaceXForm, VehicleId.StarFury, VehicleId.ShadowShip, VehicleId.VoidNecro, VehicleId.VoidCommandShip,
                // 2026-12-08 build #267: the 33 missing Babylon 5
                // ships (catalog #1..#35 minus #13 StarFury and #17
                // ShadowShip, already in the roster above) — enums
                // 301..333, in catalog order.
                VehicleId.BlueStarScout, VehicleId.NarnFrazi, VehicleId.MinbariNial, VehicleId.ShadowVessel, VehicleId.MinbariSharlin, VehicleId.VorlonTransport, VehicleId.VorlonDreadnaught, VehicleId.VorlonPlanetKiller, VehicleId.NarnBinTak, VehicleId.Zephyr109, VehicleId.Liandra,
                VehicleId.VorlonLightning, VehicleId.Whitestar, VehicleId.CentauriSentri, VehicleId.Excalibur, VehicleId.SoulHunter, VehicleId.AuroraStarfury, VehicleId.BadgerStarfury, VehicleId.ThunderboltStarfury, VehicleId.DraziSunHawk, VehicleId.VreeXorr, VehicleId.AuroraStarfuryV2,
                VehicleId.TestStarFury, VehicleId.DilgarCruiser, VehicleId.StribeCruiser, VehicleId.TechnomageShip, VehicleId.Lintira, VehicleId.MinbariGlider, VehicleId.GQuan, VehicleId.TLoth, VehicleId.Spitfire, VehicleId.ShadowScout, VehicleId.Tinashi,
                VehicleId.Gof3Inouac600, VehicleId.Gof3Inouac601, VehicleId.Gof3Nivelian208Sutoeshii, VehicleId.Gof3Nivelian222KhadorE2017s03,
                VehicleId.Gof3Nivelian206, VehicleId.Gof3Nivelian208Gold, VehicleId.Gof3Vossk100, VehicleId.Gof3Terran000,
                VehicleId.Gof3Terran000Red, VehicleId.Gof3Terran004Acheron2, VehicleId.Gof3Terran005, VehicleId.Gof3Vossk108,
                VehicleId.Gof3Vossk108Mardk2, VehicleId.Gof3Vossk110, VehicleId.Gof3Nivelian201Blackred, VehicleId.Gof3Nivelian201Grgath,
                VehicleId.Gof3Nivelian206Moornta2, VehicleId.Gof3Nivelian208, VehicleId.Gof3Nivelian208Mkktbkkt, VehicleId.Gof3Nivelian210,
                VehicleId.Gof3Nivelian209, VehicleId.Gof3Nivelian222, VehicleId.Gof3Retro002, VehicleId.Gof3Terran003,
                VehicleId.Gof3Terran003Atlas2, VehicleId.Gof3Terran009, VehicleId.Gof3Terran031, VehicleId.Gof3Terran000Gold,
                VehicleId.Gof3Vossk110Gold, VehicleId.Gof3Nivelian209Gold, VehicleId.Gof3Nivelian222Gold, VehicleId.Gof3Terran009Gold,
                VehicleId.Gof3Nivelian221, VehicleId.Gof3Vossk121, VehicleId.Gof3Vossk120, VehicleId.Gof3Vossk101,
                VehicleId.Gof3Terran020, VehicleId.Gof3Terran020Dragon, VehicleId.Gof3Terran021, VehicleId.Gof3Nivelian205,
                VehicleId.Gof3Terran001Grgath, VehicleId.Gof3Terran001, VehicleId.Gof3Nivelian201Gold, VehicleId.Gof3Nivelian206Gold,
                VehicleId.Gof3Vossk107, VehicleId.Gof3Nivelian210Gold, VehicleId.Gof3Nivelian201, VehicleId.Gof3Vossk102,
                VehicleId.Gof3Nivelian220, VehicleId.Gof3Vossk101Gold, VehicleId.Gof3Vossk103, VehicleId.Gof3Terran031Gold,
                VehicleId.Gof3Retro000, VehicleId.Gof3Terran000Grgath, VehicleId.Gof3Terran001Gold, VehicleId.Gof3Terran004,
                VehicleId.Gof3Terran006, VehicleId.Gof3Nivelian205Gold, VehicleId.Gof3Vossk102Greyshadow, VehicleId.Gof3Terran003Gold,
                VehicleId.Gof3Terran008, VehicleId.Gof3Vossk103Greyshadow, VehicleId.Gof3Vossk100Gold, VehicleId.Gof3Vossk109,
                VehicleId.Gof3Vossk107Gold, VehicleId.Gof3Terran022Gold, VehicleId.Gof3Vossk122, VehicleId.Gof3Vossk122Shamash2,
                VehicleId.Gof3Terran008Goldgorgon, VehicleId.Gof3Terran004Gold, VehicleId.Gof3Vossk108Gold, VehicleId.Gof3Vossk122Gold,
                VehicleId.Gof3Vossk103Gold, VehicleId.Gof3Terran005Gold, VehicleId.Gof3Vossk109Gold, VehicleId.Gof3Terran006Gold,
                VehicleId.Gof3Nivelian207Gold, VehicleId.Gof3Terran022, VehicleId.Gof3Nivelian207,
                // 2026-12-02 crashdrive2: 35 Crash Drive 2 vehicles,
                // price-ascending, appended after the full existing
                // order. One uniform roster in every garage (Jesse:
                // any vehicle he adds goes into EVERY garage).
                VehicleId.CD2RustyTruck, VehicleId.CD2Taxi, VehicleId.CD2CargoTruck, VehicleId.CD2EnergyCar,
                VehicleId.CD2MuscleHazard, VehicleId.CD2RallyCar, VehicleId.CD2GreenBuggy, VehicleId.CD2EuroTruck,
                VehicleId.CD2Tank, VehicleId.CD2TankHeavy, VehicleId.CD2Bus, VehicleId.CD2MonsterTruck,
                VehicleId.CD2NewsVan, VehicleId.CD2VintageCar, VehicleId.CD2BlueIndustrialTruck, VehicleId.CD2WhiteLimousine,
                VehicleId.CD2IcecreamVan, VehicleId.CD2PoliceCar, VehicleId.CD2Jeep, VehicleId.CD2TankFastfire,
                VehicleId.CD2TankRegular, VehicleId.CD2Ambulance, VehicleId.CD2Schoolbus, VehicleId.CD2Pimpmobile,
                VehicleId.CD2DiabloTruck, VehicleId.CD2RedIndustrialTruck, VehicleId.CD2BlackLimousine, VehicleId.CD2RedBuggy,
                VehicleId.CD2FireTruck, VehicleId.CD2SWATVan, VehicleId.CD2Snowplow, VehicleId.CD2TankLight,
                VehicleId.CD2Hotrod, VehicleId.CD2Coolbus, VehicleId.CD2TankSmasher
            };
            // 2026-11-29 submarine: append the Deep submarines to the
            // display order. 2026-12-01 (Jesse): the subs now stock at
            // EVERY garage (VehicleData.IsStockedAt returns true for
            // all ids), so they appear in the town / rig / sky / space
            // garages too. Appended here rather than in the literal
            // above so this patch does not have to reproduce the
            // cumulative order array.
            {
                VehicleId[] withSubs = new VehicleId[order.Length + SubmarineSpecs.SubmarineIds.Length];
                order.CopyTo(withSubs, 0);
                for (int s = 0; s < SubmarineSpecs.SubmarineIds.Length; s++)
                    withSubs[order.Length + s] = SubmarineSpecs.SubmarineIds[s];
                order = withSubs;
            }
            // v529 (Jesse): the 251 Hot Wheels die-cast cars
            // (ids 399-649, incl. Blue Shark) were missing from
            // this hardcoded display order, so they never listed
            // in any hangar -- Kaamo Club included -- even though
            // stock/category counts saw them. Append them all.
            {
                VehicleId[] withDieCast = new VehicleId[order.Length + DieCastCatalog.Count];
                order.CopyTo(withDieCast, 0);
                for (int s = 0; s < DieCastCatalog.Count; s++)
                    withDieCast[order.Length + s] =
                        (VehicleId)(DieCastCatalog.FirstId + s);
                order = withDieCast;
            }
            // v645 (Jesse, 2026-12-30): the hardcoded display
            // order was missing the newest vehicles (the six
            // Batmobiles / wing coupes), so they counted in
            // the chips but never rendered a row at Kaamo or
            // anywhere. Append every non-capital VehicleId not
            // already in the order — future vehicles list too.
            {
                HashSet<VehicleId> seen = new HashSet<VehicleId>(order);
                List<VehicleId> full = new List<VehicleId>(order);
                foreach (VehicleId id in Enum.GetValues(typeof(VehicleId)))
                {
                    if ((int)id >= 392 && (int)id <= 398) continue;
                    if (seen.Add(id)) full.Add(id);
                }
                order = full.ToArray();
            }
            int rowsBuilt = 0;
            // 2026-12-01 (Jesse): the featured card lists first —
            // the vehicle currently shown in the hangar (see above).
            if (featuredPinned)
            {
                if (featuredMod != null)
                {
                    AddModRow(featuredMod, gameManager, true);
                }
                else
                {
                    AddVehicleRow(featuredId, gameManager, true);
                }
                rowsBuilt++;
            }
            for (int i = 0; i < order.Length; i++)
            {
                // 2026-11-29 fix1: a null entry in OwnedVehicles used to
                // NRE inside IsOwned on the very first row and blank the
                // whole tab (no rows, no info row). Each row builds in
                // its own try/catch now, so one bad vehicle is skipped
                // (and logged) instead of taking the tab down.
                try
                {
                    // 2026-11-29 submarine: per-garage stock filter —
                    // 2026-12-01 the subs stock everywhere, so this
                    // returns true for all ids (kept: the uniform
                    // roster gate lives here if a future vehicle is
                    // ever restricted again).
                    // Build #412 (Jesse): faction stock -- owned,
                    // current and Cloud Cutter always listed.
                    if (!GarageStock.IsStocked(order[i], currentTown,
                            IsOwned(order[i]) || order[i] == featuredId))
                        continue;
                    // 2026-11-30 (Jesse): origin filter — only the
                    // selected origin lists (All shows everything).
                    // The category comes from the row's own origin
                    // tag (VehicleOrigin.CategoryFor), so the filter
                    // and the tag can never disagree — except the
                    // two dual-category Void ships (build #64):
                    // VehicleOrigin.IsInCategory also admits a
                    // vehicle under its second chip, while its row
                    // tag still shows its primary origin only.
                    if (selectedVehicleCategory != VehicleOrigin.OriginCategory.All
                        && !VehicleOrigin.IsInCategory(order[i], selectedVehicleCategory))
                        continue;
                    // 2026-12-03 (Jesse, build #78): ownership filter
                    // — only the selected ownership lists. It composes
                    // with the origin filter above: Owned + GoF2 shows
                    // owned GoF2 ships only. Ownership is read live
                    // (IsOwned), so a sold vehicle leaves Owned and a
                    // bought one joins it with no stored state.
                    if (!PassesVehicleOwnership(order[i]))
                        continue;
                    if (!MatchesVehicleSearch(order[i]))
                        continue;
                    // 2026-12-01 (Jesse): the featured card already
                    // lists first — never duplicate it in the roster.
                    if (featuredPinned && featuredMod == null && order[i] == featuredId)
                    {
                        continue;
                    }
                    AddVehicleRow(order[i], gameManager);
                    rowsBuilt++;
                }
                catch (Exception e)
                {
                    Debug.LogError("[GarageUI] Skipping vehicle row for " + order[i]
                        + ": " + e.GetType().Name + ": " + e.Message);
                }
            }
            // Mod vehicles (if any installed) list after the built-ins,
            // with the same BUY / SWITCH / SELL actions.
            try
            {
                ModManager.Scan();
            }
            catch (Exception e)
            {
                Debug.LogError("[GarageUI] Mod scan failed, showing built-ins only: "
                    + e.GetType().Name + ": " + e.Message);
            }
            for (int i = 0; i < ModManager.Mods.Count; i++)
            {
                ModVehicleDef def = ModManager.Mods[i];
                if (def == null)
                {
                    Debug.LogWarning("[GarageUI] Skipping null mod entry at index " + i + ".");
                    continue;
                }
                // Build #412 (Jesse): faction stock for mods.
                if (!GarageStock.IsModStocked(def, currentTown,
                        ModManager.IsOwned(def.Id)
                        || (featuredMod != null && def.Id == featuredMod.Id)))
                    continue;
                // 2026-11-30 (Jesse): origin filter — mods are their
                // own category (VehicleOrigin.IsInCategoryForMod), so
                // they only list under All, Imported mods, or — for a
                // Batman mod — Batman vehicles (2026-12-04 build #94).
                if (selectedVehicleCategory != VehicleOrigin.OriginCategory.All
                    && !VehicleOrigin.IsInCategoryForMod(def, selectedVehicleCategory))
                    continue;
                // 2026-12-03 (Jesse, build #78): ownership filter —
                // same as the built-ins above (ModManager.IsOwned is
                // the live mod ownership).
                if (!PassesModOwnership(def))
                    continue;
                if (!MatchesVehicleSearch(def.DisplayName))
                    continue;
                // 2026-12-01 (Jesse): the featured card already
                // lists first — never duplicate it in the roster.
                if (featuredPinned && featuredMod != null && def.Id == featuredMod.Id)
                {
                    continue;
                }
                try
                {
                    AddModRow(def, gameManager);
                    rowsBuilt++;
                }
                catch (Exception e)
                {
                    Debug.LogError("[GarageUI] Skipping mod row for " + def.Id
                        + ": " + e.GetType().Name + ": " + e.Message);
                }
            }
            // 2026-11-29 fix2 diagnostic: Jesse's save is structurally
            // clean (one owned vehicle, the Batmobile, no nulls) and the
            // fix1 code is proven in the APK, yet the tab renders empty
            // on his phone — and the final info row below also never
            // appears, which means the rows ARE built but do not render
            // (or are cleared after the build). If this build ever adds
            // zero rows, say so on screen instead of a blank panel: a
            // visible diagnostic row means "the loop failed"; a blank
            // tab WITH NO diagnostic row means "rows were built but are
            // invisible / cleared after the build". That distinction is
            // what the next phone screenshot has to settle.
            int contentChildren = contentRoot != null ? contentRoot.childCount : -1;
            if (rowsBuilt == 0)
            {
                // 2026-11-30 (Jesse): an active filter with no match
                // at this garage (e.g. Deep at a land garage — the
                // subs are stocked underwater only) is not the fix2
                // blank-tab failure; say which category came up empty.
                // 2026-12-03 (Jesse, build #78): name the ownership
                // filter too when it is active, so an empty Owned /
                // For Sale list says so.
                if (selectedVehicleCategory != VehicleOrigin.OriginCategory.All
                    || selectedOwnershipFilter != VehicleOrigin.OwnershipFilter.All
                    || !string.IsNullOrEmpty(vehicleSearchText))
                {
                    Debug.Log("[GarageUI] ShowVehiclesTab built 0 rows for filter "
                        + EmptyFilterMessage()
                        + " (contentRoot children: " + contentChildren + ").");
                    AddInfoRow(string.IsNullOrEmpty(vehicleSearchText)
                        ? EmptyFilterMessage()
                        : "No vehicles match \"" + vehicleSearchText
                            + "\" at this hangar in the current "
                            + "category/ownership filters. Tap CLEAR "
                            + "in the search bar for the full list.");
                }
                else
                {
                    Debug.LogError("[GarageUI] ShowVehiclesTab built 0 rows (contentRoot children: " + contentChildren + ").");
                    AddInfoRow("No vehicles listed — 0 rows built.");
                }
            }
            else
            {
                Debug.Log("[GarageUI] ShowVehiclesTab built " + rowsBuilt + " rows (contentRoot children: " + contentChildren + ").");
            }
            AddInfoRow("Buying switches to that vehicle. Cargo moves with you if it fits, otherwise the sale is blocked. Tap a vehicle's name to see it in the hangar — looking is free. Use Back to choose another origin category, or Forward for the next category.");
        }

        // 2026-12-03 (Jesse, build #78): the empty-list message for
        // an active filter, naming both dimensions that are set —
        // "No owned GoF2 vehicles at this hangar.",
        // "No vehicles for sale at this hangar.".
        private string EmptyFilterMessage()
        {
            // 2026-12-04 (Jesse, build #94): the Batman category's
            // label already ends in "vehicles", so the word must
            // come from the origin part, not from the message
            // template — otherwise it reads "No Batman vehicles
            // vehicles at this hangar.". All keeps "vehicles" from
            // here too, so its message is unchanged.
            string label = VehicleOrigin.Label(selectedVehicleCategory);
            string origin = selectedVehicleCategory == VehicleOrigin.OriginCategory.All
                ? "vehicles "
                : (label.EndsWith("vehicles") ? label + " " : label + " vehicles ");
            switch (selectedOwnershipFilter)
            {
                case VehicleOrigin.OwnershipFilter.Owned:
                    return "No owned " + origin + "at this hangar.";
                case VehicleOrigin.OwnershipFilter.ForSale:
                    return "No " + origin + "for sale at this hangar.";
                case VehicleOrigin.OwnershipFilter.Docked:
                    return "No docked " + origin + "at this hangar.";
                default:
                    return "No " + origin + "at this hangar.";
            }
        }

        // Build #445 (Jesse): "[EQUIPPED] " / "[OWNED] " badge
        // leading a Store row's name line.
        private static string StoreStatusBadge(bool equipped, bool owned)
        {
            return equipped ? "[EQUIPPED] " : owned ? "[OWNED] " : "";
        }

        // Build #486 (Jesse): row tint by state — equipped
        // colour by fitted set (purple Space / sky blue Sky /
        // tan Ground / teal Underwater / orange dune / brown
        // mine), blue owned-not-equipped, plain unowned, and
        // light gray selected overriding all of it. Live hold
        // refresh calls these too, so buying flips the tint
        // at once.
        private static void ApplyRowColour(GameObject rowGO,
            Color colour)
        {
            if (rowGO == null)
            {
                return;
            }
            Image rowImage = rowGO.GetComponent<Image>();
            if (rowImage != null)
            {
                rowImage.color = colour;
            }
        }

        private static Color EquippedEnvColour(SlotEnvironment env)
        {
            switch (env)
            {
                case SlotEnvironment.Sky:
                    return skyEquippedRowColor;
                case SlotEnvironment.Ground:
                    return groundEquippedRowColor;
                case SlotEnvironment.Underwater:
                    return underwaterEquippedRowColor;
                default:
                    return spaceEquippedRowColor;
            }
        }

        // Dune / mine gear fits the Ground set but keeps its
        // own colour: spice rig + Dune signature = dune
        // orange; the eight Terran-mine categories = mine
        // brown. Asteroid mining lasers are Space gear and
        // stay purple. Returns false for ordinary gear.
        private static bool SpecialEquippedColour(
            EquipmentDef def, out Color colour)
        {
            colour = rowColor;
            if (def == null)
            {
                return false;
            }
            if (def.Category == EquipmentCategory.GroundHarvestSpice
                || def.Id == "gf_signature_dune")
            {
                colour = duneEquippedRowColor;
                return true;
            }
            switch (def.Category)
            {
                case EquipmentCategory.GroundMineOre:
                case EquipmentCategory.GroundMineGem:
                case EquipmentCategory.GroundMinePrecious:
                case EquipmentCategory.GroundMineDeep:
                case EquipmentCategory.GroundMineGem2:
                case EquipmentCategory.GroundMineStone:
                case EquipmentCategory.GroundMineOre2:
                case EquipmentCategory.GroundMineFossil:
                    colour = mineEquippedRowColor;
                    return true;
                default:
                    return false;
            }
        }

        // The set whose colour an equipped row wears when it
        // is fitted in several: the set on screen if fitted
        // there, else its purpose set if fitted there, else
        // the first fitted set (Space, Ground, Sky,
        // Underwater). Fitted only on another vehicle: its
        // purpose set (Space for all-purpose).
        private SlotEnvironment EquippedColourEnv(
            List<SlotEnvironment> fittedEnvs, ItemPurpose purpose)
        {
            if (fittedEnvs.Contains(selectedSlotEnv))
            {
                return selectedSlotEnv;
            }
            SlotEnvironment required;
            bool hasRequired = ItemPurposes.RequiredEnvironment(
                purpose, out required);
            if (hasRequired && fittedEnvs.Contains(required))
            {
                return required;
            }
            if (fittedEnvs.Count > 0)
            {
                return fittedEnvs[0];
            }
            return hasRequired ? required : SlotEnvironment.Space;
        }

        private List<SlotEnvironment> WeaponFittedEnvs(
            WeaponDef def, string key)
        {
            List<SlotEnvironment> envs = new List<SlotEnvironment>();
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                int copies = def.Role == WeaponRole.Primary
                    ? WeaponLoadoutStore.FittedPrimaryCopies(key, def.Id, env)
                    : def.Role == WeaponRole.Secondary
                        ? WeaponLoadoutStore.FittedSecondaryCopies(key, def.Id, env)
                        : WeaponLoadoutStore.FittedTurretCopies(key, def.Id, env);
                if (copies > 0)
                {
                    envs.Add(env);
                }
            }
            return envs;
        }

        private List<SlotEnvironment> EquipmentFittedEnvs(
            EquipmentDef def, string key)
        {
            List<SlotEnvironment> envs = new List<SlotEnvironment>();
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                if (EquipmentLoadoutStore.FittedIds(key, env)
                    .Contains(def.Id))
                {
                    envs.Add(env);
                }
            }
            return envs;
        }

        private bool IsStoreRowSelected(string rowKey)
        {
            return rowKey != null
                && selectedStoreRowKey == rowKey;
        }

        private Color WeaponRowColour(WeaponDef def, string key)
        {
            if (IsStoreRowSelected("weapon|" + def.Id))
            {
                return rowSelectedColor;
            }
            if (WeaponStoreEquipped(def, key))
            {
                return EquippedEnvColour(EquippedColourEnv(
                    WeaponFittedEnvs(def, key),
                    ItemPurposes.ForWeapon(def)));
            }
            return WeaponLoadoutStore.OwnedCount(def.Id) > 0
                ? ownedRowColor : rowColor;
        }

        private Color EquipmentRowColour(
            EquipmentDef def, string key)
        {
            if (IsStoreRowSelected("equipment|" + def.Id))
            {
                return rowSelectedColor;
            }
            if (EquipmentStoreEquipped(def, key))
            {
                Color special;
                if (SpecialEquippedColour(def, out special))
                {
                    return special;
                }
                return EquippedEnvColour(EquippedColourEnv(
                    EquipmentFittedEnvs(def, key),
                    ItemPurposes.ForEquipment(def)));
            }
            return EquipmentLoadoutStore.OwnedCount(def.Id) > 0
                ? ownedRowColor : rowColor;
        }

        // Fitted-slot row: the set is known exactly.
        private Color FittedWeaponRowColour(
            WeaponDef def, SlotEnvironment env)
        {
            return IsStoreRowSelected("weapon|" + def.Id)
                ? rowSelectedColor : EquippedEnvColour(env);
        }

        private Color FittedEquipmentRowColour(
            EquipmentDef def, SlotEnvironment env)
        {
            if (IsStoreRowSelected("equipment|" + def.Id))
            {
                return rowSelectedColor;
            }
            Color special;
            return SpecialEquippedColour(def, out special)
                ? special : EquippedEnvColour(env);
        }

        // Tap the row's text to select it (light gray). The
        // BUY / SELL / FIT buttons are siblings, so tapping
        // them never selects. Text goes dark on light gray.
        private void MakeRowSelectable(Text info, string rowKey)
        {
            if (info == null)
            {
                return;
            }
            if (IsStoreRowSelected(rowKey))
            {
                info.color = selectedTextColor;
            }
            Button tapButton = info.gameObject.AddComponent<Button>();
            tapButton.transition = Selectable.Transition.None;
            tapButton.onClick.AddListener(AudioManager.PlayClick);
            string capturedKey = rowKey;
            tapButton.onClick.AddListener(delegate
            {
                selectedStoreRowKey =
                    selectedStoreRowKey == capturedKey
                        ? null : capturedKey;
                RefreshTabPreservingScroll();
            });
        }

        // Build #445 (Jesse): the set(s) of THIS vehicle a
        // weapon is equipped in — "Space x2, Ground x1" — all
        // three sets, not just the selected one, so an item
        // fitted in another set never reads as merely owned.
        private static string WeaponEquippedSets(WeaponDef def, string key)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                int copies = def.Role == WeaponRole.Primary
                    ? WeaponLoadoutStore.FittedPrimaryCopies(key, def.Id, env)
                    : def.Role == WeaponRole.Secondary
                        ? WeaponLoadoutStore.FittedSecondaryCopies(key, def.Id, env)
                        : WeaponLoadoutStore.FittedTurretCopies(key, def.Id, env);
                if (copies > 0)
                {
                    parts.Add(SlotEnvironments.Label(env) + " ×" + copies);
                }
            }
            return string.Join(", ", parts.ToArray());
        }

        // Build #445 (Jesse): equipped on this vehicle (any
        // set) or on another owned vehicle — owned copies
        // beyond the unequipped spares are fitted somewhere
        // (the cached spare rule, UnequippedWeaponCount).
        private static bool WeaponStoreEquipped(WeaponDef def, string key)
        {
            return WeaponEquippedSets(def, key).Length > 0
                || UnequippedWeaponCount(def)
                    < WeaponLoadoutStore.OwnedCount(def.Id);
        }

        // Build #445 (Jesse): equipment twin of
        // WeaponEquippedSets.
        private static string EquipmentEquippedSets(EquipmentDef def, string key)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                List<string> fittedIds =
                    EquipmentLoadoutStore.FittedIds(key, env);
                int copies = 0;
                for (int j = 0; j < fittedIds.Count; j++)
                {
                    if (fittedIds[j] == def.Id)
                    {
                        copies++;
                    }
                }
                if (copies > 0)
                {
                    parts.Add(SlotEnvironments.Label(env) + " ×" + copies);
                }
            }
            return string.Join(", ", parts.ToArray());
        }

        private static bool EquipmentStoreEquipped(EquipmentDef def, string key)
        {
            return EquipmentEquippedSets(def, key).Length > 0
                || UnequippedEquipmentCount(def)
                    < EquipmentLoadoutStore.OwnedCount(def.Id);
        }

        private void AddVehicleRow(VehicleId vehicleId, GameManager gameManager, bool featuredRow = false)
        {
            VehicleData data = VehicleData.Get(vehicleId);
            bool owned = IsOwned(vehicleId);
            bool isCurrent = gameManager.CurrentVehicle == vehicleId
                && ModManager.SelectedModId == null;
            // 2026-12-01 (Jesse): the featured card is the vehicle
            // currently shown in the hangar (SelectedVehicle), NOT a
            // fixed Batmobile — the caller passes featuredRow for the
            // card pinned at the top of the list.
            bool featured = featuredRow;
            // 2026-11-30 (Jesse): origin tag on the name line — the
            // game it came from, the site it was downloaded from,
            // Jesse, or built in-game (VehicleOrigin.cs).
            // 2026-11-30 (cluster C, item 4): the Armor figure is the
            // player's effective max hull — the full chain, so the
            // 5,000 hull floor (VehicleData.WithEquipment) shows here
            // instead of the raw base stat. Other figures stay base
            // stats, as before.
            float armor = VehicleData.Get(vehicleId).WithUpgrades(OwnedEntry(vehicleId))
                .WithEquipment(EquipmentLoadoutStore.KeyFor(vehicleId)).MaxHealth;
            string stats = (isCurrent ? "[CURRENT] " : owned ? "[OWNED] " : "")
                + (featured ? "★ FEATURED — " : "") + data.DisplayName
                + "  ·  " + VehicleOrigin.ForVehicle(vehicleId)
                + "  ·  " + VehicleOrigin.FactionFor(vehicleId)
                + "\nTop speed " + data.TopSpeed + " m/s   Armor " + armor
                + " HP   Cargo " + data.CargoCapacity + "   Weapon: " + data.WeaponName;
            if (owned)
            {
                stats += isCurrent ? "\nCURRENT VEHICLE" : "\nOwned";
                TownId? dockedTown = DockedTownOf(vehicleId);
                if (!isCurrent && dockedTown.HasValue)
                {
                    stats += " — docked at " + DisplayTownName(dockedTown.Value);
                }
            }
            else
            {
                int shownPrice = GarageStock.EffectivePrice(vehicleId, currentTown);
                stats += shownPrice <= 0
                    ? "\nPrice: FREE at Dusthaven — tap to preview"
                    : "\nPrice: " + shownPrice + " cr — tap to preview";
            }
            // 2026-11-30 (Jesse): try-before-you-buy — the row of
            // the vehicle currently previewed in the hangar.
            bool isPreviewed = hangarView != null && hangarView.PreviewVehicleId == vehicleId;
            if (isPreviewed)
            {
                stats += "\nPREVIEW — not owned";
            }

            GameObject rowGO = AddRow(110f);
            // 2026-11-29 chip icons: 88x88 vehicle chip, leftmost in
            // the row (VehicleIcons.cs — shipped Resources icon per
            // VehicleId, generic fallback so a row is never chipless).
            VehicleIcons.AddIconChip(rowGO.transform, VehicleIcons.ForVehicle(vehicleId));
            if (isPreviewed)
            {
                Image rowImage = rowGO.GetComponent<Image>();
                if (rowImage != null)
                {
                    rowImage.color = rowSelectedColor;
                }
            }
            else if (isCurrent)
            {
                ApplyRowColour(rowGO, rowSelectedColor);
            }
            else if (featured)
            {
                Image rowImage = rowGO.GetComponent<Image>();
                if (rowImage != null)
                {
                    rowImage.color = featuredRowColor;
                }
            }
            else if (owned)
            {
                // Build #445/#486 (Jesse): owned vehicle =
                // blue row, current vehicle = selected
                // light gray, at a glance in Store.
                ApplyRowColour(rowGO, isCurrent
                    ? rowSelectedColor : ownedRowColor);
            }
            Text info = CreateText(rowGO.transform, stats, 20,
                isPreviewed || isCurrent
                    ? selectedTextColor : textColor,
                TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            // 2026-11-30 (Jesse): tap the vehicle's name to select
            // it — an unowned vehicle is previewed in the hangar (no
            // purchase), an owned one switches for real, the current
            // one puts your own car back after a preview. The text is
            // a sibling of the BUY / SWITCH / SELL buttons, so
            // tapping a button never also previews.
            Button tapButton = info.gameObject.AddComponent<Button>();
            tapButton.transition = Selectable.Transition.None;
            tapButton.onClick.AddListener(AudioManager.PlayClick);
            VehicleId tapId = vehicleId;
            tapButton.onClick.AddListener(delegate { OnVehicleRowTapped(tapId); });

            if (!owned)
            {
                VehicleId buyId = vehicleId;
                int buyPrice = GarageStock.EffectivePrice(buyId, currentTown);
                Button buyButton = CreateButton(rowGO.transform, buyPrice <= 0 ? "GET (FREE)" : "BUY " + buyPrice + " cr", 22, buyColor,
                    delegate { BuyVehicle(buyId); });
                AddFixedSize(buyButton.gameObject, 200f, 64f);
                buyButton.interactable = gameManager.Credits >= buyPrice;
            }
            else
            {
                if (!isCurrent)
                {
                    VehicleId switchId = vehicleId;
                    Button switchButton = CreateButton(rowGO.transform, "SWITCH", 22, buttonNormal,
                        delegate { SwitchVehicle(switchId); });
                    AddFixedSize(switchButton.gameObject, 150f, 64f);
                }
                VehicleId sellId = vehicleId;
                // Build #353 (Jesse): at the owned Kaamo Club the
                // action stores the vehicle free — label it STORE.
                Button sellButton = CreateButton(rowGO.transform,
                    AtKaamoStorageAccess ? "STORE" : "SELL", 22, sellColor,
                    delegate { SellVehicle(sellId); });
                AddFixedSize(sellButton.gameObject, 130f, 64f);
                // Original rule kept: a built-in can only be sold
                // while another built-in is owned (the mod-selected
                // case must never leave OwnedVehicles empty).
                // fix1: count usable entries only, not raw list size.
                sellButton.interactable = OwnedBuiltInCount() > 1;
            }
            // 2026-12-01 (Jesse): SHIP STATS lives on the featured
            // card — stats + fitted loadout for the vehicle shown in
            // the hangar, with equip / unequip from and into cargo.
            if (featured)
            {
                Button statsButton = CreateButton(rowGO.transform, "SHIP STATS", 22, buttonNormal,
                    delegate { OpenShipStats(); });
                AddFixedSize(statsButton.gameObject, 190f, 64f);
            }
        }

        private void AddModRow(ModVehicleDef def, GameManager gameManager, bool featuredRow = false)
        {
            bool owned = ModManager.IsOwned(def.Id);
            bool isCurrent = ModManager.SelectedModId == def.Id;
            // 2026-11-30 (Jesse): origin tag — mod.json carries no
            // author/source, so .aem mods read as GoF2 imports and
            // everything else as an imported mod (VehicleOrigin.cs).
            // 2026-11-30 (cluster C, item 4): the Armor figure is the
            // player's effective max hull — the WithEquipment chain,
            // so the 5,000 hull floor shows here for mod vehicles too.
            float armor = def.ToVehicleData()
                .WithEquipment(EquipmentLoadoutStore.KeyForMod(def.Id)).MaxHealth;
            string stats = (isCurrent ? "[CURRENT] " : owned ? "[OWNED] " : "")
                + "[MOD] " + def.DisplayName
                + "  ·  " + VehicleOrigin.ForMod(def)
                + "  ·  " + VehicleOrigin.FactionForMod(def)
                + "\nTop speed " + def.TopSpeed + " m/s   Armor " + armor
                + " HP   Cargo " + VehicleSlots.ForMod(def).Cargo + "   Weapon: " + def.WeaponName;
            if (owned)
            {
                stats += isCurrent ? "\nCURRENT VEHICLE" : "\nOwned";
                TownId? dockedTown = DockedTownOfMod(def);
                if (!isCurrent && dockedTown.HasValue)
                {
                    stats += " — docked at " + DisplayTownName(dockedTown.Value);
                }
            }
            else
            {
                stats += def.Price > 0 ? "\nPrice: " + def.Price + " cr — tap to preview" : "\nFree — tap to preview";
            }
            // 2026-11-30 (Jesse): try-before-you-buy — the row of
            // the mod vehicle currently previewed in the hangar.
            bool isPreviewed = hangarView != null && hangarView.PreviewModId == def.Id;
            if (isPreviewed)
            {
                stats += "\nPREVIEW — not owned";
            }

            GameObject rowGO = AddRow(110f);
            if (isPreviewed)
            {
                Image rowImage = rowGO.GetComponent<Image>();
                if (rowImage != null)
                {
                    rowImage.color = rowSelectedColor;
                }
            }
            else if (owned)
            {
                ApplyRowColour(rowGO, isCurrent
                    ? rowSelectedColor : ownedRowColor);
            }
            // 2026-11-29 chip icons: mod vehicles get their icon from
            // inside the mod folder first (icons/*.png, icon.png), then
            // a shipped Resources icon by mod id, then the generic chip.
            VehicleIcons.AddIconChip(rowGO.transform, VehicleIcons.ForMod(def));
            Text info = CreateText(rowGO.transform, stats, 20,
                isPreviewed || isCurrent
                    ? selectedTextColor : textColor,
                TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            // 2026-11-30 (Jesse): tap the mod's name to select it —
            // same rules as a built-in row (preview if unowned,
            // switch if owned, back to your own vehicle if current).
            Button tapButton = info.gameObject.AddComponent<Button>();
            tapButton.transition = Selectable.Transition.None;
            tapButton.onClick.AddListener(AudioManager.PlayClick);
            ModVehicleDef tapDef = def;
            tapButton.onClick.AddListener(delegate { OnModRowTapped(tapDef); });

            ModVehicleDef rowDef = def;
            if (!owned)
            {
                Button buyButton = CreateButton(rowGO.transform,
                    def.Price > 0 ? "BUY " + def.Price + " cr" : "GET (FREE)", 22, buyColor,
                    delegate { BuyModVehicle(rowDef); });
                AddFixedSize(buyButton.gameObject, 200f, 64f);
                buyButton.interactable = gameManager.Credits >= def.Price;
            }
            else
            {
                if (!isCurrent)
                {
                    Button switchButton = CreateButton(rowGO.transform, "SWITCH", 22, buttonNormal,
                        delegate { SwitchModVehicle(rowDef); });
                    AddFixedSize(switchButton.gameObject, 150f, 64f);
                }
                Button sellButton = CreateButton(rowGO.transform,
                    AtKaamoStorageAccess ? "STORE" : "SELL", 22, sellColor,
                    delegate { SellModVehicle(rowDef); });
                AddFixedSize(sellButton.gameObject, 130f, 64f);
                sellButton.interactable = TotalOwnedVehicles() > 1;
            }
            // 2026-12-01 (Jesse): SHIP STATS lives on the featured
            // card — same panel as for built-ins (see AddVehicleRow).
            if (featuredRow)
            {
                Button statsButton = CreateButton(rowGO.transform, "SHIP STATS", 22, buttonNormal,
                    delegate { OpenShipStats(); });
                AddFixedSize(statsButton.gameObject, 190f, 64f);
            }
        }

        /// <summary>Built-in owned vehicles + owned mod vehicles.</summary>
        private int TotalOwnedVehicles()
        {
            // fix1: count usable built-ins only — a null entry must not
            // inflate the "only vehicle" guard.
            return OwnedBuiltInCount() + ModManager.OwnedModIds.Count;
        }

        private string modsStatus;
        private string modsDeleteConfirmId;
        // Build #480 (Jesse): external-folder export/import.
        // modsExternalConfirm holds the pending overwrite key
        // ("all-mods", "all-saves", "mod:<id>", "import:<name>")
        // while its OVERWRITE? YES/NO row is showing.
        private string modsExternalConfirm;
        private List<ExternalFolderIO.Entry> modsExternalImportList;
        // Build #411 export-any-vehicle picker state.
        private string exportSearch = "";
        private VehicleOrigin.OriginCategory exportCategory =
            VehicleOrigin.OriginCategory.All;
        private bool exportSavedVariant = true;
        // Virtualized export rows (Jesse: All view shows EVERY
        // vehicle, no 80 cap): a fixed pool rebound on scroll,
        // like the Khador picker; content height carries all.
        private const int ExportRowPoolSize = 14;
        private const float ExportRowStride = 72f;
        private List<string> exportRowNames;
        private List<VehicleId> exportRowIds;
        private List<ModVehicleDef> exportRowMods;
        private RectTransform exportListContent;
        private int exportFirstRow = -1;
        private readonly List<GameObject> exportRowPool =
            new List<GameObject>();
        private readonly List<Text> exportRowPoolText =
            new List<Text>();
        private readonly List<Button> exportRowPoolGf =
            new List<Button>();
        private readonly List<Button> exportRowPoolGof2 =
            new List<Button>();
        private readonly List<Button> exportRowPoolRemake =
            new List<Button>();

        private void ShowModsTab()
        {
            ClearContent();
            AddInfoRow("IMPORT — install mod vehicles. Drop a mod folder or zip (Groundfire, GoF2 or GoF2 Remake pack) into the Groundfire/Mods folder, then IMPORT to rescan, buy and equip.");
            GameObject importRow = AddRow(76f);
            Button importButton = CreateButton(importRow.transform, "IMPORT", 22, buyColor,
                delegate { ModBrowserUI.Instance.Show(); });
            AddFixedSize(importButton.gameObject, 340f, 64f);

            AddExternalFolderSection();

            GameManager gm = GameManager.Instance;
            string currentName = gm != null ? gm.EffectiveVehicleData().DisplayName : "current vehicle";
            AddInfoRow("EXPORT — export the current vehicle (" + currentName + ", paint/seasonal, size, hardpoints) as a shareable zip in Mods + Downloads/Groundfire. Choose a format:");
            GameObject exportRow = AddRow(76f);
            Button gf = CreateButton(exportRow.transform, "EXPORT GROUNDFIRE", 16, buyColor,
                delegate { ExportCurrent(ModelExportFormat.Groundfire); });
            AddFixedSize(gf.gameObject, 220f, 64f);
            Button gof2 = CreateButton(exportRow.transform, "EXPORT GoF2", 16, buyColor,
                delegate { ExportCurrent(ModelExportFormat.GalaxyOnFire2); });
            AddFixedSize(gof2.gameObject, 180f, 64f);
            Button remake = CreateButton(exportRow.transform, "EXPORT GoF2 REMAKE", 16, buyColor,
                delegate { ExportCurrent(ModelExportFormat.GalaxyOnFire2Remake); });
            AddFixedSize(remake.gameObject, 240f, 64f);
            if (!string.IsNullOrEmpty(modsStatus)) AddInfoRow(modsStatus);

            AddExportAnyVehiclePicker();

            AddInfoRow("MOD MANAGER — installed mods (" + ModManager.AllMods.Count + "). Enable/disable, details, delete.");
            if (ModManager.AllMods.Count == 0)
                AddInfoRow("No mods installed yet. Use IMPORT above.");
            for (int i = 0; i < ModManager.AllMods.Count; i++)
            {
                ModVehicleDef def = ModManager.AllMods[i];
                bool enabled = ModManager.IsEnabled(def.Id);
                string details = def.DisplayName
                    + (string.IsNullOrEmpty(def.Author) ? "" : " by " + def.Author)
                    + " · " + (string.IsNullOrEmpty(def.Format) ? "Groundfire mod" : def.Format)
                    + " · " + def.MeshKind + " · " + (enabled ? "ENABLED" : "DISABLED")
                    + (ModManager.IsOwned(def.Id) ? " · owned" : "");
                AddInfoRow(details);
                GameObject row = AddRow(64f);
                string id = def.Id;
                Button toggle = CreateButton(row.transform, enabled ? "DISABLE" : "ENABLE", 16, buyColor,
                    delegate { ModManager.SetEnabled(id, !ModManager.IsEnabled(id)); ShowModsTab(); });
                AddFixedSize(toggle.gameObject, 160f, 52f);
                ModVehicleDef exportDef = def;
                Button exportFolder = CreateButton(row.transform,
                    modsExternalConfirm == "mod:" + id
                        ? "OVERWRITE? YES" : "EXPORT TO FOLDER", 16, buyColor,
                    delegate { ExportModToFolder(exportDef); });
                AddFixedSize(exportFolder.gameObject, 240f, 52f);
                if (modsDeleteConfirmId == id)
                {
                    Button yes = CreateButton(row.transform, "DELETE? YES", 16, buyColor,
                        delegate { string msg; ModManager.DeleteMod(id, out msg); modsStatus = msg; modsDeleteConfirmId = null; ShowModsTab(); });
                    AddFixedSize(yes.gameObject, 180f, 52f);
                    Button no = CreateButton(row.transform, "NO", 16, buyColor,
                        delegate { modsDeleteConfirmId = null; ShowModsTab(); });
                    AddFixedSize(no.gameObject, 100f, 52f);
                }
                else
                {
                    Button del = CreateButton(row.transform, "DELETE", 16, buyColor,
                        delegate { modsDeleteConfirmId = id; ShowModsTab(); });
                    AddFixedSize(del.gameObject, 160f, 52f);
                }
            }
        }

        private void ExportCurrent(ModelExportFormat format)
        {
            string message;
            ModelExporter.ExportCurrentVehicle(format, out message);
            modsStatus = message;
            ShowModsTab();
        }

        // Build #480 (Jesse): EXTERNAL FOLDER — export mods and
        // saves to a folder of the player's choice (Android
        // Storage Access Framework, persistable grant) and import
        // mods back from it. Saves also export/import from the
        // LOAD screen; both use ExternalFolderIO. Overwriting a
        // file in the folder always takes a second tap on the
        // OVERWRITE? YES button.
        private void AddExternalFolderSection()
        {
            string folderLine = ExternalFolderIO.FolderReady
                ? "EXTERNAL FOLDER — " + ExternalFolderIO.FolderDisplayName
                    + " (Groundfire/Mods + Groundfire/Saves inside it)."
                : ExternalFolderIO.HasFolder
                    ? "EXTERNAL FOLDER — access to "
                        + ExternalFolderIO.FolderDisplayName
                        + " was lost. Choose the folder again."
                    : "EXTERNAL FOLDER — none chosen yet. Pick any folder "
                        + "(Downloads, SD card, Drive…) to export mods and "
                        + "saves to, and import them back.";
            AddInfoRow(folderLine);
            GameObject row = AddRow(76f);
            Button choose = CreateButton(row.transform, "CHOOSE FOLDER", 16,
                buyColor, delegate
                {
                    modsStatus = "Opening the folder picker…";
                    ShowModsTab();
                    ExternalFolderIO.PickFolder(delegate (bool ok, string msg)
                    {
                        modsStatus = ok
                            ? "External folder set to " + msg + "."
                            : msg;
                        modsExternalImportList = null;
                        ShowModsTab();
                    });
                });
            AddFixedSize(choose.gameObject, 220f, 64f);
            Button exportAllMods = CreateButton(row.transform,
                modsExternalConfirm == "all-mods"
                    ? "OVERWRITE? YES" : "EXPORT ALL MODS", 16, buyColor,
                delegate { ExportAllModsToFolder(); });
            AddFixedSize(exportAllMods.gameObject, 240f, 64f);
            Button exportAllSaves = CreateButton(row.transform,
                modsExternalConfirm == "all-saves"
                    ? "OVERWRITE? YES" : "EXPORT ALL SAVES", 16, buyColor,
                delegate { ExportAllSavesToFolder(); });
            AddFixedSize(exportAllSaves.gameObject, 240f, 64f);
            Button scanImport = CreateButton(row.transform,
                "IMPORT FROM FOLDER", 16, buyColor, delegate
                {
                    if (!ExternalFolderIO.FolderReady)
                    {
                        modsStatus = "Choose an external folder first.";
                    }
                    else
                    {
                        modsExternalImportList =
                            ExternalFolderIO.ListImportableMods();
                        modsStatus = modsExternalImportList.Count == 0
                            ? "No mod zips found in "
                                + ExternalFolderIO.FolderDisplayName
                                + "/Groundfire/Mods."
                            : modsExternalImportList.Count
                                + " mod zip(s) found — tap IMPORT on one.";
                    }
                    ShowModsTab();
                });
            AddFixedSize(scanImport.gameObject, 260f, 64f);
            if (modsExternalImportList != null)
            {
                for (int i = 0; i < modsExternalImportList.Count; i++)
                {
                    ExternalFolderIO.Entry entry = modsExternalImportList[i];
                    AddInfoRow(entry.Name + "  (" + (entry.Size / 1024) + " KB)"
                        + (string.IsNullOrEmpty(entry.SubFolder)
                            ? "  — in the chosen folder itself"
                            : "  — Groundfire/Mods"));
                    GameObject importRow = AddRow(64f);
                    string confirmKey = "import:" + entry.SubFolder
                        + "/" + entry.Name;
                    Button importOne = CreateButton(importRow.transform,
                        modsExternalConfirm == confirmKey
                            ? "OVERWRITE INSTALLED? YES" : "IMPORT THIS MOD",
                        16, buyColor,
                        delegate { ImportModFromFolder(entry, confirmKey); });
                    AddFixedSize(importOne.gameObject, 320f, 52f);
                }
            }
        }

        private void ExportModToFolder(ModVehicleDef def)
        {
            string key = "mod:" + def.Id;
            bool overwrite = modsExternalConfirm == key;
            string message;
            bool ok = ExternalFolderIO.ExportMod(def, overwrite, out message);
            modsExternalConfirm = (!ok && !overwrite
                && ExternalFolderIO.FolderReady
                && ExternalFolderIO.Exists(ExternalFolderIO.ModsSubFolder,
                    ExternalFolderIO.ModZipName(def)))
                ? key : null;
            modsStatus = modsExternalConfirm == key
                ? message + " Tap OVERWRITE? YES to replace it."
                : message;
            ShowModsTab();
        }

        private void ExportAllModsToFolder()
        {
            if (!ExternalFolderIO.FolderReady)
            {
                modsStatus = "Choose an external folder first.";
                ShowModsTab();
                return;
            }
            bool overwrite = modsExternalConfirm == "all-mods";
            int written = 0;
            int conflicts = 0;
            for (int i = 0; i < ModManager.AllMods.Count; i++)
            {
                string message;
                if (ExternalFolderIO.ExportMod(
                    ModManager.AllMods[i], overwrite, out message))
                {
                    written++;
                }
                else if (!overwrite && ExternalFolderIO.Exists(
                    ExternalFolderIO.ModsSubFolder,
                    ExternalFolderIO.ModZipName(ModManager.AllMods[i])))
                {
                    conflicts++;
                }
            }
            modsExternalConfirm = conflicts > 0 ? "all-mods" : null;
            modsStatus = "Exported " + written + " mod(s) to "
                + ExternalFolderIO.FolderDisplayName + "/Groundfire/Mods."
                + (conflicts > 0
                    ? " " + conflicts + " already there — tap OVERWRITE? "
                        + "YES to replace them."
                    : "");
            ShowModsTab();
        }

        private void ExportAllSavesToFolder()
        {
            bool overwrite = modsExternalConfirm == "all-saves";
            List<string> conflicts;
            string message;
            ExternalFolderIO.ExportAllSaves(overwrite, out conflicts,
                out message);
            modsExternalConfirm = conflicts.Count > 0 ? "all-saves" : null;
            modsStatus = conflicts.Count > 0
                ? message + " " + conflicts.Count
                    + " already there — tap OVERWRITE? YES to replace them."
                : message;
            ShowModsTab();
        }

        private void ImportModFromFolder(ExternalFolderIO.Entry entry,
            string confirmKey)
        {
            bool overwrite = modsExternalConfirm == confirmKey;
            string message;
            bool ok = ExternalFolderIO.ImportMod(entry, overwrite, out message);
            modsExternalConfirm = (!ok && !overwrite
                && message != null
                && message.IndexOf("already installed",
                    System.StringComparison.Ordinal) >= 0)
                ? confirmKey : null;
            modsStatus = modsExternalConfirm == confirmKey
                ? message + " Tap OVERWRITE INSTALLED? YES to replace it."
                : message;
            if (ok)
            {
                modsExternalImportList =
                    ExternalFolderIO.ListImportableMods();
            }
            ShowModsTab();
        }

        // Build #411 (Jesse): EXPORT ANY VEHICLE — every built-in
        // and every installed mod vehicle (owned or not, enabled
        // or not) can be grabbed and exported from the Mod
        // Manager. Search box + origin-category chips + scroll
        // list (the Mods tab content scrolls); SAVED/DEFAULT
        // toggle picks saved paint/seasonal/size/hardpoints or
        // the factory default variant. EVERY matching vehicle
        // is in the list (Jesse: All view shows every vehicle,
        // no cap) — rows are virtualized (fixed pool rebound
        // on scroll) so 383+ built-ins plus mods stay smooth.
        private void AddExportAnyVehiclePicker()
        {
            AddInfoRow("EXPORT ANY VEHICLE — grab any vehicle in the game (built-in or mod, owned or not) and export it. Search, pick a category, tap a format.");
            GameObject searchRow = AddRow(76f);
            GameObject fieldGO = new GameObject("ExportSearch",
                typeof(RectTransform), typeof(Image), typeof(InputField));
            fieldGO.transform.SetParent(searchRow.transform, false);
            fieldGO.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 1f);
            AddFixedSize(fieldGO, 520f, 64f);
            Text fieldText = CreateText(fieldGO.transform, exportSearch, 22,
                textColor, TextAnchor.MiddleLeft);
            Text placeholder = CreateText(fieldGO.transform, "Search vehicles...", 22,
                new Color(0.55f, 0.6f, 0.7f, 1f), TextAnchor.MiddleLeft);
            InputField field = fieldGO.GetComponent<InputField>();
            field.textComponent = fieldText;
            field.placeholder = placeholder;
            field.text = exportSearch;
            field.onEndEdit.AddListener(delegate (string value)
            {
                exportSearch = value ?? "";
                ShowModsTab();
            });
            Button clear = CreateButton(searchRow.transform, "CLEAR", 18, buttonNormal,
                delegate { exportSearch = ""; ShowModsTab(); });
            AddFixedSize(clear.gameObject, 130f, 64f);
            Button variant = CreateButton(searchRow.transform,
                exportSavedVariant ? "VARIANT: SAVED PAINT" : "VARIANT: DEFAULT", 18, buyColor,
                delegate { exportSavedVariant = !exportSavedVariant; ShowModsTab(); });
            AddFixedSize(variant.gameObject, 300f, 64f);

            // Same vehicle categories as the regular Ship/Vehicle
            // browser (Jesse): same FilterCategories list, order
            // and labels, same two-row chip layout (6 + rest),
            // same active-chip colour.
            VehicleOrigin.OriginCategory[] categories = VehicleOrigin.FilterCategories;
            for (int row = 0; row < 2; row++)
            {
                GameObject chipRow = AddRow(64f);
                int start = row == 0 ? 0 : 6;
                int end = row == 0 ? 6 : categories.Length;
                for (int i = start; i < end; i++)
                {
                    VehicleOrigin.OriginCategory category = categories[i];
                    Button chip = CreateButton(chipRow.transform,
                        VehicleOrigin.Label(category), 16,
                        category == exportCategory ? tabActiveColor : buttonNormal,
                        delegate { exportCategory = category; ShowModsTab(); });
                    LayoutElement chipSize = chip.gameObject.AddComponent<LayoutElement>();
                    chipSize.minHeight = 52f;
                    chipSize.flexibleWidth = 1f;
                }
            }

            string needle = exportSearch.Trim().ToLowerInvariant();
            var names = new List<string>();
            var ids = new List<VehicleId>();
            var mods = new List<ModVehicleDef>();
            foreach (VehicleId id in System.Enum.GetValues(typeof(VehicleId)))
            {
                VehicleData data = VehicleData.Get(id);
                if (data == null) continue;
                if (exportCategory != VehicleOrigin.OriginCategory.All
                    && !VehicleOrigin.IsInCategory(id, exportCategory)) continue;
                if (needle.Length > 0
                    && data.DisplayName.ToLowerInvariant().IndexOf(needle) < 0) continue;
                names.Add(data.DisplayName); ids.Add(id); mods.Add(null);
            }
            for (int i = 0; i < ModManager.AllMods.Count; i++)
            {
                ModVehicleDef def = ModManager.AllMods[i];
                if (exportCategory != VehicleOrigin.OriginCategory.All
                    && !VehicleOrigin.IsInCategoryForMod(def, exportCategory)) continue;
                if (needle.Length > 0
                    && def.DisplayName.ToLowerInvariant().IndexOf(needle) < 0) continue;
                names.Add(def.DisplayName + " [MOD]"); ids.Add(default(VehicleId)); mods.Add(def);
            }
            var order = new List<int>();
            for (int i = 0; i < names.Count; i++) order.Add(i);
            order.Sort(delegate (int a, int b) {
                return string.Compare(names[a], names[b], System.StringComparison.OrdinalIgnoreCase); });
            exportRowNames = new List<string>();
            exportRowIds = new List<VehicleId>();
            exportRowMods = new List<ModVehicleDef>();
            for (int n = 0; n < order.Count; n++)
            {
                exportRowNames.Add(names[order[n]]);
                exportRowIds.Add(ids[order[n]]);
                exportRowMods.Add(mods[order[n]]);
            }
            AddInfoRow(names.Count + " vehicle(s) match — scroll the list, every one is here. Exporting the "
                + (exportSavedVariant
                    ? "SAVED variant (paint/seasonal, size, hardpoints)."
                    : "DEFAULT variant (factory paint, scale 1, default hardpoints)."));
            if (exportRowNames.Count > 0) BuildExportVirtualList();
        }

        // Nested virtualized list: fixed-height viewport inside
        // the Mods tab, content height = every matching vehicle,
        // ExportRowPoolSize pooled rows rebound to the visible
        // slice on scroll (Khador picker pattern, build #404).
        private void BuildExportVirtualList()
        {
            GameObject host = new GameObject("ExportVehicleList",
                typeof(RectTransform));
            host.transform.SetParent(contentRoot, false);
            Image hostImage = host.AddComponent<Image>();
            hostImage.color = rowColor;
            LayoutElement hostSize = host.AddComponent<LayoutElement>();
            hostSize.minHeight = 392f;
            hostSize.flexibleWidth = 1f;

            GameObject scrollGO = new GameObject("ExportScroll",
                typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(host.transform, false);
            RectTransform scrollRect = scrollGO.GetComponent<RectTransform>();
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = Vector2.zero;
            scrollRect.offsetMax = Vector2.zero;
            ScrollRect scroll = scrollGO.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            GameObject viewportGO = new GameObject("Viewport",
                typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform viewportRect =
                viewportGO.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = new Vector2(-16f, 0f);
            Image viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content",
                typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            exportListContent = contentGO.GetComponent<RectTransform>();
            exportListContent.anchorMin = new Vector2(0f, 1f);
            exportListContent.anchorMax = new Vector2(1f, 1f);
            exportListContent.pivot = new Vector2(0.5f, 1f);
            exportListContent.anchoredPosition = Vector2.zero;
            exportListContent.sizeDelta = new Vector2(0f,
                exportRowNames.Count * ExportRowStride + 8f);
            scroll.viewport = viewportRect;
            scroll.content = exportListContent;

            // Visible scrollbar on the right edge.
            GameObject barGO = new GameObject("ExportScrollbar",
                typeof(RectTransform));
            barGO.transform.SetParent(scrollGO.transform, false);
            RectTransform barRect = barGO.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.offsetMin = new Vector2(-14f, 0f);
            barRect.offsetMax = Vector2.zero;
            Image track = barGO.AddComponent<Image>();
            track.color = new Color(0.08f, 0.1f, 0.16f, 1f);
            GameObject handleGO = new GameObject("Handle",
                typeof(RectTransform));
            handleGO.transform.SetParent(barGO.transform, false);
            RectTransform handleRect =
                handleGO.GetComponent<RectTransform>();
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            Image handle = handleGO.AddComponent<Image>();
            handle.color = tabActiveColor;
            Scrollbar bar = barGO.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handleRect;
            bar.targetGraphic = handle;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.Permanent;

            exportRowPool.Clear();
            exportRowPoolText.Clear();
            exportRowPoolGf.Clear();
            exportRowPoolGof2.Clear();
            exportRowPoolRemake.Clear();
            int pool = System.Math.Min(ExportRowPoolSize,
                exportRowNames.Count);
            for (int i = 0; i < pool; i++)
            {
                GameObject row = new GameObject("ExportRow",
                    typeof(RectTransform));
                row.transform.SetParent(exportListContent, false);
                Image rowImage = row.AddComponent<Image>();
                rowImage.color = new Color(0.04f, 0.06f, 0.1f, 1f);
                HorizontalLayoutGroup layout =
                    row.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 10f;
                layout.padding = new RectOffset(10, 6, 10, 6);
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = true;
                Text label = CreateText(row.transform, "", 20,
                    textColor, TextAnchor.MiddleLeft);
                LayoutElement labelSize =
                    label.gameObject.AddComponent<LayoutElement>();
                labelSize.flexibleWidth = 1f;
                Button gf = CreateButton(row.transform, "GROUNDFIRE",
                    16, buyColor, null);
                AddFixedSize(gf.gameObject, 180f, 52f);
                Button gof2 = CreateButton(row.transform, "GoF2",
                    16, buyColor, null);
                AddFixedSize(gof2.gameObject, 110f, 52f);
                Button remake = CreateButton(row.transform,
                    "GoF2 REMAKE", 16, buyColor, null);
                AddFixedSize(remake.gameObject, 190f, 52f);
                exportRowPool.Add(row);
                exportRowPoolText.Add(label);
                exportRowPoolGf.Add(gf);
                exportRowPoolGof2.Add(gof2);
                exportRowPoolRemake.Add(remake);
            }
            scroll.onValueChanged.AddListener(
                delegate { RebindExportRows(false); });
            exportFirstRow = -1;
            RebindExportRows(true);
        }

        private void RebindExportRows(bool force)
        {
            if (exportListContent == null || exportRowNames == null)
                return;
            int count = exportRowNames.Count;
            int first = (int)System.Math.Floor(
                exportListContent.anchoredPosition.y / ExportRowStride) - 2;
            if (first < 0) first = 0;
            if (first > count - 1) first = System.Math.Max(0, count - 1);
            if (!force && first == exportFirstRow) return;
            exportFirstRow = first;
            for (int slot = 0; slot < exportRowPool.Count; slot++)
            {
                int idx = first + slot;
                GameObject row = exportRowPool[slot];
                if (idx >= count)
                {
                    row.SetActive(false);
                    continue;
                }
                row.SetActive(true);
                RectTransform rect = row.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.offsetMin = new Vector2(4f,
                    -(idx * ExportRowStride + 68f));
                rect.offsetMax = new Vector2(-4f,
                    -(idx * ExportRowStride + 4f));
                exportRowPoolText[slot].text = exportRowNames[idx];
                VehicleId rowId = exportRowIds[idx];
                ModVehicleDef rowMod = exportRowMods[idx];
                Button gf = exportRowPoolGf[slot];
                gf.onClick.RemoveAllListeners();
                gf.onClick.AddListener(AudioManager.PlayClick);
                gf.onClick.AddListener(delegate {
                    ExportPicked(rowId, rowMod,
                        ModelExportFormat.Groundfire); });
                Button gof2 = exportRowPoolGof2[slot];
                gof2.onClick.RemoveAllListeners();
                gof2.onClick.AddListener(AudioManager.PlayClick);
                gof2.onClick.AddListener(delegate {
                    ExportPicked(rowId, rowMod,
                        ModelExportFormat.GalaxyOnFire2); });
                Button remake = exportRowPoolRemake[slot];
                remake.onClick.RemoveAllListeners();
                remake.onClick.AddListener(AudioManager.PlayClick);
                remake.onClick.AddListener(delegate {
                    ExportPicked(rowId, rowMod,
                        ModelExportFormat.GalaxyOnFire2Remake); });
            }
        }

        private void ExportPicked(VehicleId id, ModVehicleDef mod, ModelExportFormat format)
        {
            string message;
            ModelExporter.ExportVehicle(id, mod, format, exportSavedVariant, out message);
            modsStatus = message;
            ShowModsTab();
        }

        // ------------------------------------------------------------------
        // Weapons tab (2026-11-29): the garage Weapons shop. Catalogue
        // is ALL of Galaxy on Fire 2's weapons plus ALL of Galaxy on Fire
        // 1's plus ALL of Deep Odyssey's (WeaponCatalogue — 80 GoF2 entries
        // from items_42 + 18 GoF1 entries from items.txt + 16 Deep entries
        // from equipment.txt, 114 total, no curated subset). Fitted rows first
        // (10 primary rows / 4 secondary rows / 2 turret rows for the
        // CURRENT vehicle, 2026-11-30 caps), then the catalogue grouped
        // by role. Buying fits the weapon at once (into the first free
        // slot of its role; a turret takes the first free slot, else
        // slot 1); owned weapons get FIT / FIT 1 / FIT 2 buttons.
        // A full role blocks FIT with a message (no silent replace).
        // Every change persists to the active save slot immediately
        // (GameManager.PersistWeapons, the PersistModSelection
        // pattern) and the live vehicle updates at once — the gun
        // resolves per shot, the missiles per launch, the turrets
        // watch the store's Version counter.
        // ------------------------------------------------------------------

        /// <summary>Build #417 (Jesse): Space / Ground /
        /// Underwater slot-set selector + swap row, shown on
        /// the Weapons and Equipment tabs (and ship stats).
        /// Everything fitted/bought/unequipped on those tabs
        /// acts on the selected set; the set that applies in
        /// play follows the environment the ship is in.
        /// Build #448 (Jesse): Ship Stats ALL chip. Build
        /// #473 (Jesse): ALL leads the row on every hangar
        /// category and the row filters the item lists.</summary>
        // Build #473 (Jesse): the ALL / SPACE / GROUND / SKY
        // / UNDERWATER category row — ALL in front, on every
        // hangar category (weapons, equipment, commodities).
        // Tapping an environment filters the item lists to
        // that environment (all-purpose items included);
        // ALL shows every category. The row also picks the
        // slot set being edited / fitted into. Purpose chip
        // selections clear here so the filters never fight.
        // Build #486 (Jesse): legend for the row colours at
        // the top of every Store list.
        private void AddRowColourLegend()
        {
            AddInfoRow("Row colours — equipped: "
                + "<color=#a366e6>■ purple Space</color>"
                + "   <color=#4db8ff>■ sky blue Sky</color>"
                + "   <color=#d9b380>■ tan Ground</color>"
                + "   <color=#2ee6d6>■ teal Underwater</color>"
                + "   <color=#ff8c1a>■ orange Dune</color>"
                + "   <color=#b3804d>■ brown Mine</color>");
            AddInfoRow("<color=#4da3ff>■ Blue row = OWNED, not equipped</color>"
                + "   ■ Dark row = not owned"
                + "   <color=#d9dde0>■ Light gray row = selected (tap a row)</color>");
        }

        private void AddEnvCategoryRow()
        {
            string[] labels = new string[]
            {
                "ALL", "SPACE", "GROUND", "SKY", "UNDERWATER"
            };
            System.Action<int>[] actions =
                new System.Action<int>[labels.Length];
            actions[0] = delegate
            {
                envCategoryAll = true;
                selectedWeaponPurpose = null;
                selectedEquipmentPurpose = null;
                RefreshSubcatBars();
                RefreshTabPreservingScroll();
            };
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                actions[1 + i] = delegate
                {
                    selectedSlotEnv = env;
                    envCategoryAll = false;
                    selectedWeaponPurpose = null;
                    selectedEquipmentPurpose = null;
                    RefreshSubcatBars();
                    RefreshTabPreservingScroll();
                };
            }
            int active = envCategoryAll
                ? 0 : 1 + (int)selectedSlotEnv;
            AddCompactFilterRow(labels, active, actions);
        }

        private string EnvCategoryInfoText()
        {
            return envCategoryAll
                ? "ALL category — Space, Ground, Sky and "
                    + "Underwater items together. Tap SPACE, "
                    + "GROUND, SKY or UNDERWATER to show only "
                    + "that category."
                : "Showing only "
                    + SlotEnvironments.Label(selectedSlotEnv)
                    + " items (all-purpose items included). "
                    + "Tap ALL for every category.";
        }

        private void AddSlotEnvironmentRows(string key)
        {
            AddEnvCategoryRow();
            if (envCategoryAll)
            {
                AddInfoRow(EnvCategoryInfoText()
                    + " Slot sets together (active now: "
                    + SlotEnvironments.Label(
                        SlotEnvironments.Current)
                    + "). FIT from cargo below fits into the "
                    + SlotEnvironments.Label(selectedSlotEnv)
                    + " set.\n"
                    + VehicleSlots.DescribeAll(key));
            }
            else
            {
                AddInfoRow(EnvCategoryInfoText()
                    + " Editing the "
                    + SlotEnvironments.Label(selectedSlotEnv)
                    + " slot set (active now: "
                    + SlotEnvironments.Label(
                        SlotEnvironments.Current)
                    + ").\n" + VehicleSlots.DescribeAll(key));
            }
            string[] swapLabels = new string[]
            {
                "Space<->Ground", "Space<->Sky",
                "Space<->Underwater", "Ground<->Sky",
                "Ground<->Underwater", "Sky<->Underwater"
            };
            System.Action<int>[] swapActions =
                new System.Action<int>[swapLabels.Length];
            swapActions[0] = delegate
            {
                SwapSlotEnvironments(SlotEnvironment.Space,
                    SlotEnvironment.Ground);
            };
            swapActions[1] = delegate
            {
                SwapSlotEnvironments(SlotEnvironment.Space,
                    SlotEnvironment.Sky);
            };
            swapActions[2] = delegate
            {
                SwapSlotEnvironments(SlotEnvironment.Space,
                    SlotEnvironment.Underwater);
            };
            swapActions[3] = delegate
            {
                SwapSlotEnvironments(SlotEnvironment.Ground,
                    SlotEnvironment.Sky);
            };
            swapActions[4] = delegate
            {
                SwapSlotEnvironments(SlotEnvironment.Ground,
                    SlotEnvironment.Underwater);
            };
            swapActions[5] = delegate
            {
                SwapSlotEnvironments(SlotEnvironment.Sky,
                    SlotEnvironment.Underwater);
            };
            AddInfoRow("Swap whole slot loadouts between "
                + "environments (primary / secondary / turret / "
                + "equipment):");
            AddCompactFilterRow(swapLabels, -1, swapActions);
        }

        /// <summary>Build #417 (Jesse): swap two environment
        /// loadouts all ways. Refuses with a clear message
        /// (nothing moves) when a set exceeds the destination
        /// cap. Cargo is not swapped: the hold is one shared
        /// hold, only its capacity varies per environment.</summary>
        private void SwapSlotEnvironments(SlotEnvironment a,
            SlotEnvironment b)
        {
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            string error;
            if (!WeaponLoadoutStore.CanSwapEnvironments(key, a, b,
                    out error)
                || !EquipmentLoadoutStore.CanSwapEnvironments(key, a, b,
                    out error))
            {
                ShowMessage("Cannot swap "
                    + SlotEnvironments.Label(a) + " and "
                    + SlotEnvironments.Label(b) + ": " + error);
                return;
            }
            string ignored;
            WeaponLoadoutStore.SwapEnvironments(key, a, b, out ignored);
            EquipmentLoadoutStore.SwapEnvironments(key, a, b, out ignored);
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistWeapons();
                gameManager.PersistEquipment();
            }
            ReapplyEquipmentToLiveVehicle();
            RefreshTabPreservingScroll();
            ShowMessage("Swapped " + SlotEnvironments.Label(a)
                + " and " + SlotEnvironments.Label(b)
                + " slot loadouts (primary / secondary / turret / "
                + "equipment). Cargo hold is shared — only its "
                + "capacity differs per environment.");
        }

        private string EnvCountsText(string key, int kind)
        {
            // kind: 0 primary, 1 secondary, 2 turret, 3 equipment
            string text = "";
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                SlotProfile p = VehicleSlots.ForKey(key, env);
                int fitted = kind == 0
                    ? WeaponLoadoutStore.FittedPrimaryCount(key, env)
                    : kind == 1
                        ? WeaponLoadoutStore.FittedSecondaryCount(key, env)
                        : kind == 2
                            ? WeaponLoadoutStore.FittedTurretCount(key, env)
                            : EquipmentLoadoutStore.FittedIds(key, env).Count;
                int cap = kind == 0 ? p.Primary
                    : kind == 1 ? p.Secondary
                    : kind == 2 ? p.Turret : p.Equipment;
                if (i > 0) text += " · ";
                text += SlotEnvironments.Label(env) + " "
                    + fitted + "/"
                    + (kind == 1 ? "unlimited" : cap.ToString());
            }
            return text;
        }

        private void ShowWeaponsTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            AddRowColourLegend();
            AddSlotEnvironmentRows(key);
            AddWeaponOwnershipCompactFilterRow();
            AddItemOriginCompactFilterRow();
            AddPurchaseQuantityRow();
            AddInfoRow(GarageStock.DescribeItems(currentTown));
            SlotProfile profile = VehicleSlots.ForKey(key, selectedSlotEnv);
            AddInfoRow("Weapons for " + gameManager.EffectiveVehicleData().DisplayName
                + " · " + SlotEnvironments.Label(selectedSlotEnv)
                + " slots: " + profile.Primary + " primary, "
                + "unlimited secondary, " + profile.Turret
                + " turret. Buy copies to fit or grow a fitted slot; overflow goes to cargo. "
                + "Copies can be sold for the full buy price.");
            // Build #444 (Jesse): UNEQUIP ALL WEAPONS — every
            // role + stock missiles, all sets (equipment stays).
            int weaponsCount = WeaponLoadoutStore
                .FittedWeaponCountAllSets(key, null);
            AddUnequipAllRow("weapons|" + key,
                "UNEQUIP ALL WEAPONS",
                "Unequip all primary, secondary and turret "
                + "weapons plus stock missiles, Space/Ground/"
                + "Underwater sets (" + weaponsCount
                + " fitted). Equipment stays fitted.",
                weaponsCount,
                delegate
                {
                    UnequipAllCategory(key, null, false,
                        "weapons");
                });
            AddAutoEquipHighestTierRow(
                "AUTO EQUIP HIGHEST TIER",
                "Fit the highest-tier owned primary, "
                + "secondary and turret weapons in cargo — "
                + "every Space/Ground/Sky/Underwater set. "
                + "Lower-tier fitted weapons swap back "
                + "to cargo.",
                delegate
                {
                    AutoEquipHighestTier(key, true, false);
                });

            // 2026-12-02 (Jesse, build #33): a role subcategory
            // shows only that role's fitted slots. Build #271:
            // FITTED shows only the fitted weapons — empty slots
            // (and the stock-gun fallback) are skipped, across
            // all three roles.
            // Build #416: rows follow this vehicle's caps
            // (grandfathered fitted items past the cap still show).
            int primaryRows = System.Math.Max(profile.Primary,
                WeaponLoadoutStore.FittedPrimaryCount(key, selectedSlotEnv));
            int secondaryRows =
                WeaponLoadoutStore.FittedSecondaryCount(key, selectedSlotEnv)
                + 1; // unlimited: one always-empty next slot
            int turretRows = System.Math.Max(profile.Turret,
                WeaponLoadoutStore.FittedTurretCount(key, selectedSlotEnv));
            if (!selectedWeaponRole.HasValue || selectedWeaponRole.Value == WeaponRole.Primary)
            {
                for (int slot = 0; slot < primaryRows; slot++)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedPrimary(key, slot, selectedSlotEnv);
                    if ((weaponFittedOnly || selectedWeaponPurpose.HasValue)
                        && (fitted == null || (selectedWeaponPurpose.HasValue
                            && ItemPurposes.ForWeapon(fitted)
                                != selectedWeaponPurpose.Value)))
                    {
                        continue;
                    }
                    AddFittedWeaponRow(key, WeaponRole.Primary, slot, gameManager);
                }
            }
            if (!selectedWeaponRole.HasValue || selectedWeaponRole.Value == WeaponRole.Secondary)
            {
                for (int slot = 0; slot < secondaryRows; slot++)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedSecondary(key, slot, selectedSlotEnv);
                    if ((weaponFittedOnly || selectedWeaponPurpose.HasValue)
                        && (fitted == null || (selectedWeaponPurpose.HasValue
                            && ItemPurposes.ForWeapon(fitted)
                                != selectedWeaponPurpose.Value)))
                    {
                        continue;
                    }
                    AddFittedWeaponRow(key, WeaponRole.Secondary, slot, gameManager);
                }
            }
            if (!selectedWeaponRole.HasValue || selectedWeaponRole.Value == WeaponRole.Turret)
            {
                for (int slot = 1; slot <= turretRows; slot++)
                {
                    WeaponDef fitted = WeaponLoadoutStore.FittedTurret(key, slot, selectedSlotEnv);
                    if ((weaponFittedOnly || selectedWeaponPurpose.HasValue)
                        && (fitted == null || (selectedWeaponPurpose.HasValue
                            && ItemPurposes.ForWeapon(fitted)
                                != selectedWeaponPurpose.Value)))
                    {
                        continue;
                    }
                    AddFittedWeaponRow(key, WeaponRole.Turret, slot, gameManager);
                }
            }

            // 2026-12-05 (Jesse, build #127): the three catalogue
            // sections are built independently — one bad row used to
            // be able to blank the whole tab, and a blank tab with
            // no message left nothing to diagnose. Each section is
            // now guarded (a failure logs the role and the other two
            // still build), and the build logs its counts so a
            // phone logcat settles any "weapons missing" report.
            int catalogueRows = 0;
            // Build #271: FITTED shows only the fitted rows —
            // the catalogue sections stay hidden, like the
            // Equipment tab's early return after its fitted block.
            if (!weaponFittedOnly)
            {
                // Build #416: sections grouped by purpose, then role.
                for (int p = 0; p < ItemPurposes.All.Length; p++)
                {
                    ItemPurpose purpose = ItemPurposes.All[p];
                    if (selectedWeaponPurpose.HasValue
                        && selectedWeaponPurpose.Value != purpose)
                    {
                        continue;
                    }
                    string tag = ItemPurposes.Label(purpose).ToUpperInvariant();
                    catalogueRows += AddWeaponRoleSectionSafe(WeaponRole.Primary,
                        "— " + tag + " · PRIMARY GUNS —", key, gameManager, purpose);
                    catalogueRows += AddWeaponRoleSectionSafe(WeaponRole.Secondary,
                        "— " + tag + " · SECONDARIES —", key, gameManager, purpose);
                    catalogueRows += AddWeaponRoleSectionSafe(WeaponRole.Turret,
                        "— " + tag + " · TURRETS —", key, gameManager, purpose);
                }
            }
            Debug.Log("[GarageUI] Weapons tab built: " + catalogueRows
                + " catalogue rows (origin filter " + weaponsFilter
                + ", role " + (selectedWeaponRole.HasValue ? selectedWeaponRole.Value.ToString() : "All")
                + ", fittedOnly " + weaponFittedOnly
                + ", catalogue " + WeaponCatalogue.All.Length + " weapons)");
            if (!weaponFittedOnly && catalogueRows == 0)
            {
                AddInfoRow("No weapons match the current filter (ownership "
                    + weaponOwnershipFilter + ", origin "
                    + weaponsFilter + ", role "
                    + (selectedWeaponRole.HasValue ? selectedWeaponRole.Value.ToString() : "All")
                    + "). Reset the filters to see all " + WeaponCatalogue.All.Length + " weapons.");
            }
        }

        /// <summary>One catalogue role section, guarded (build #127):
        /// a single bad row must never blank the other two sections.
        /// Returns the rows the section added (header + weapon rows).</summary>
        private int AddWeaponRoleSectionSafe(WeaponRole role, string header, string key, GameManager gameManager, ItemPurpose? purpose = null)
        {
            int before = contentRoot != null ? contentRoot.childCount : 0;
            try
            {
                AddWeaponRoleSection(role, header, key, gameManager, purpose);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[GarageUI] Weapons tab: " + role
                    + " section failed: " + ex.GetType().Name + ": " + ex.Message);
            }
            int after = contentRoot != null ? contentRoot.childCount : 0;
            return Mathf.Max(0, after - before);
        }

        /// <summary>One catalogue role section (primary / secondary /
        /// turret). The header only appears when at least one weapon of
        /// the role passes the current origin filter — under the Deep
        /// filter the turret section is empty (Deep has no turrets) and
        /// is hidden instead of showing a bare header.</summary>
        private void AddWeaponRoleSection(WeaponRole role, string header, string key, GameManager gameManager, ItemPurpose? purpose = null)
        {
            // 2026-12-02 (Jesse, build #33): role subcategory filter.
            if (selectedWeaponRole.HasValue && role != selectedWeaponRole.Value)
            {
                return;
            }
            List<WeaponDef> shown = new List<WeaponDef>();
            foreach (WeaponDef def in WeaponCatalogue.ByRole(role))
            {
                if (ItemOrigin.Passes(weaponsFilter, ItemOrigin.ForWeapon(def))
                    && GarageStock.IsWeaponStocked(def, currentTown, WeaponLoadoutStore.OwnedCount(def.Id) > 0)
                    && WeaponMatchesEnvCategory(def)
                    && (!purpose.HasValue
                        || ItemPurposes.ForWeapon(def) == purpose.Value)
                    && PassesBuyableOwnership(
                        WeaponLoadoutStore.OwnedCount(def.Id) > 0,
                        weaponOwnershipFilter))
                {
                    shown.Add(def);
                }
            }
            if (shown.Count == 0)
            {
                return;
            }
            AddInfoRow(header);
            foreach (WeaponDef def in shown)
            {
                AddWeaponCatalogueRow(def, key, gameManager);
            }
        }

        /// <summary>One fitted-weapon row. slot is the primary index
        /// (0-9) / secondary index (0-3) / turret slot (1-2). Empty
        /// slot 0 shows the stock fallback; other empty slots show
        /// "empty".</summary>
        private void AddFittedWeaponRow(string key, WeaponRole role, int slot, GameManager gameManager)
        {
            AddFittedWeaponRow(key, role, slot, gameManager,
                selectedSlotEnv);
        }

        private void AddFittedWeaponRow(string key, WeaponRole role,
            int slot, GameManager gameManager, SlotEnvironment env)
        {
            string slotLabel;
            WeaponDef fitted = null;
            bool hasFitted = false;
            switch (role)
            {
                case WeaponRole.Primary:
                    slotLabel = "Primary " + (slot + 1);
                    fitted = WeaponLoadoutStore.FittedPrimary(key, slot, env);
                    break;
                case WeaponRole.Secondary:
                    slotLabel = "Secondary " + (slot + 1);
                    fitted = WeaponLoadoutStore.FittedSecondary(key, slot, env);
                    break;
                default:
                    slotLabel = "Turret slot " + slot;
                    fitted = WeaponLoadoutStore.FittedTurret(key, slot, env);
                    break;
            }
            hasFitted = fitted != null;
            // Build #360 (Jesse): under Owned, only fitted slots
            // list — empty slots and the stock fallback are not
            // owned catalogue weapons.
            if (currentTab == GarageTab.Weapons
                && weaponOwnershipFilter == VehicleOrigin.OwnershipFilter.Owned
                && !hasFitted)
            {
                return;
            }
            string stats;
            if (hasFitted)
            {
                // 2026-11-30 (Jesse): origin tag on the fitted row too
                // (ItemOrigin.cs — same tag as the catalogue row).
                // Build #236: the slot's quantity — ×N guns mounted
                // (primary) or ×N ammo (secondary); turrets carry
                // no quantity.
                string qtyText = "";
                if (role == WeaponRole.Primary)
                {
                    qtyText = " ×" + WeaponLoadoutStore.FittedPrimaryCopies(key, fitted.Id, env);
                }
                else if (role == WeaponRole.Secondary)
                {
                    qtyText = " ×" + WeaponLoadoutStore.FittedSecondaryCopies(key, fitted.Id, env);
                }
                stats = "[EQUIPPED] " + slotLabel + ": " + fitted.Name + qtyText + "  ·  " + ItemOrigin.ForWeapon(fitted) + "  ·  " + ItemPurposes.WeaponLabel(fitted)
                    + "\nDmg " + fitted.Damage + "   Rate " + fitted.FireRate.ToString("F2") + "/s"
                    + "\nEQUIPPED in the " + SlotEnvironments.Label(env) + " set · Owned ×" + WeaponLoadoutStore.OwnedCount(fitted.Id);
            }
            else if (role == WeaponRole.Primary && slot == 0)
            {
                stats = "[EQUIPPED] " + slotLabel + ": Stock " + gameManager.EffectiveVehicleData().WeaponName
                    + " (vehicle's own gun)";
            }
            else if (role == WeaponRole.Secondary && slot == 0)
            {
                // Build #443: stock missiles — unequippable.
                stats = StockMissilesRowText(key, env);
            }
            else
            {
                stats = slotLabel + ": empty";
            }

            GameObject rowGO = AddRow(hasFitted ? 120f : 96f);
            if (hasFitted)
            {
                ApplyRowColour(rowGO,
                    FittedWeaponRowColour(fitted, env));
                ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForWeapon(fitted));
            }
            else if (role == WeaponRole.Secondary && slot == 0)
            {
                ApplyRowColour(rowGO,
                    WeaponLoadoutStore.StockMissilesEquipped(key, env)
                        ? EquippedEnvColour(env) : rowColor);
                ItemIcons.AddIconChip(rowGO.transform,
                    ItemIcons.ForStockMissiles());
            }
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            if (!hasFitted)
            {
                if (role == WeaponRole.Secondary && slot == 0)
                {
                    AddStockMissilesButton(rowGO, key, env);
                }
                return;
            }
            int rowSlot = slot;
            Button unequipButton = CreateButton(rowGO.transform, "UNEQUIP", 22, sellColor,
                delegate { UnequipWeapon(key, role, rowSlot, env); });
            AddFixedSize(unequipButton.gameObject, 170f, 64f);
        }

        /// <summary>2026-12-07 (Jesse, build #238): the catalogue
        /// row's stats text for a weapon — name, origin, damage /
        /// rate, notes, and Owned / FITTED counts or the price.
        /// Factored out of AddWeaponCatalogueRow so the hold repeat
        /// can refresh the row live (UpdateWeaponRowLive) with the
        /// exact same text the rebuild would produce. Behaviour
        /// identical to the inline version it replaces.</summary>
        private string WeaponRowStats(WeaponDef def, string key)
        {
            // Build #236: ownership is a COUNT — the row shows
            // "Owned ×N" and BUY stays live while the player can
            // afford another copy (hold keeps buying). fittedCopies
            // is the SLOT's quantity for primaries/secondaries
            // (one slot per id); turrets stay 0/1 — one turret per
            // slot, and the same id may sit in both slots.
            int ownedCount = WeaponLoadoutStore.OwnedCount(def.Id);
            bool owned = ownedCount > 0;
            // Build #445 (Jesse): equipped in ANY set of this
            // vehicle, or on another owned vehicle — the row
            // must say so, not just "Owned".
            int unequipped = owned ? UnequippedWeaponCount(def) : 0;
            string equippedSets = WeaponEquippedSets(def, key);
            bool equipped = equippedSets.Length > 0
                || unequipped < ownedCount;
            // 2026-11-30 (Jesse): origin tag on the name line — the
            // game the weapon data came from (ItemOrigin.cs: gof2_ /
            // gof1_ / deep_ id prefix). Turrets are WeaponDefs too, so
            // they are tagged by the same weapon origin.
            string stats = StoreStatusBadge(equipped, owned) + def.Name + "  ·  " + ItemOrigin.ForWeapon(def) + "  ·  " + ItemPurposes.WeaponLabel(def)
                + "\nDmg " + def.Damage + "   Rate " + def.FireRate.ToString("F2") + "/s";
            if (!string.IsNullOrEmpty(def.Notes))
            {
                stats += "   " + def.Notes;
            }
            if (owned)
            {
                stats += equipped
                    ? (equippedSets.Length > 0
                        ? "\nEQUIPPED on this vehicle: " + equippedSets
                        : "\nEQUIPPED on another vehicle ×" + (ownedCount - unequipped))
                    : "\nOWNED — not equipped";
                stats += " · Owned ×" + ownedCount
                    + " · unequipped ×" + unequipped
                    + " · Price: " + def.Price + " cr";
            }
            else
            {
                stats += "\nPrice: " + def.Price + " cr";
            }
            return stats;
        }

        /// <summary>2026-12-07 (Jesse, build #238): the FIT gate
        /// for a primary / secondary — live only while the weapon is
        /// owned, NOT fitted, and the role still has a free slot. A
        /// fitted weapon's quantity grows by buying more, not by
        /// fitting again (one slot per id, GoF2). The owned gate
        /// matters: the button is drawn on unowned rows too, and
        /// fitting must never hand out a weapon that was never
        /// bought. Factored out of AddWeaponCatalogueRow so the hold
        /// repeat can refresh it live with the exact same gate.</summary>
        private bool WeaponFitLiveIn(WeaponDef def, string key,
            SlotEnvironment env)
        {
            if (def == null || def.Role == WeaponRole.Turret)
            {
                return false;
            }
            if (WeaponLoadoutStore.OwnedCount(def.Id) <= 0)
            {
                return false;
            }
            // Build #459 (Jesse): FIT live only in the
            // weapon's purpose set — the #443 fallback then
            // lands there and switches the selector to it.
            if (!ItemPurposes.WeaponFits(def, env))
            {
                return false;
            }
            // Build #496 (Jesse): a full role still fits when
            // the weapon is strictly higher tier than the
            // lowest-tier fitted weapon of the role — it
            // swaps that one out to cargo. Equal/lower: no.
            bool canFit = WeaponLoadoutStore
                .CanFitOrHigherTierSwap(key, def.Id, env, 0,
                    out _);
            if (def.Role == WeaponRole.Primary)
            {
                return WeaponLoadoutStore.FittedPrimaryCopies(key, def.Id, env) <= 0
                    && canFit;
            }
            return WeaponLoadoutStore.FittedSecondaryCopies(key, def.Id, env) <= 0
                && canFit;
        }

        /// <summary>Build #443 (Jesse): FIT stays live when the
        /// selected set cannot take the weapon (full, or no
        /// slots of that role at all — Cloud Cutter Ground
        /// turrets) but another set can. FitWeaponForKey fits
        /// into that set and switches the selector to it, so
        /// an unequipped item can always be re-equipped from
        /// wherever the player is standing in the hangar.</summary>
        private bool WeaponFitLive(WeaponDef def, string key)
        {
            if (WeaponFitLiveIn(def, key, selectedSlotEnv))
            {
                return true;
            }
            // Already fitted in the selected set: no fallback
            // (that would copy it into a second set unasked).
            if (def != null
                && (def.Role == WeaponRole.Primary
                    ? WeaponLoadoutStore.FittedPrimaryCopies(key, def.Id, selectedSlotEnv) > 0
                    : def.Role == WeaponRole.Secondary
                        && WeaponLoadoutStore.FittedSecondaryCopies(key, def.Id, selectedSlotEnv) > 0))
            {
                return false;
            }
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                if (env != selectedSlotEnv
                    && WeaponFitLiveIn(def, key, env))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>2026-12-07 (Jesse, build #238): the FIT 1 /
        /// FIT 2 gate for a turret — live while owned and the slot
        /// is EMPTY, or (build #496) the turret is strictly
        /// higher tier than the slot's occupant and swaps it
        /// out to cargo. Factored out of
        /// AddWeaponCatalogueRow so the hold repeat can refresh it
        /// live with the exact same gate.</summary>
        private bool TurretFitLiveIn(WeaponDef def, string key,
            int slot, SlotEnvironment env)
        {
            if (def == null || WeaponLoadoutStore.OwnedCount(def.Id) <= 0)
            {
                return false;
            }
            // Build #459 (Jesse): purpose set only.
            if (!ItemPurposes.WeaponFits(def, env))
            {
                return false;
            }
            // Build #496 (Jesse): empty slot, or a strictly
            // higher-tier turret swapping the occupant (that
            // slot's, or the lowest-tier for next-slot FIT)
            // out to cargo. Equal/lower: unequip first.
            return WeaponLoadoutStore.CanFitOrHigherTierSwap(
                key, def.Id, env, slot, out _);
        }

        private bool TurretFitLive(WeaponDef def, string key, int slot)
        {
            if (TurretFitLiveIn(def, key, slot, selectedSlotEnv))
            {
                return true;
            }
            if (def != null
                && WeaponLoadoutStore.FittedTurretCopies(key, def.Id, selectedSlotEnv) > 0)
            {
                return false;
            }
            // Build #443 (Jesse): selected set has no free
            // turret slot (or none at all) — FIT falls back
            // to a set that does; see WeaponFitLive.
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                if (env != selectedSlotEnv
                    && TurretFitLiveIn(def, key, 0, env))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>2026-12-07 (Jesse, build #238): refresh the
        /// bought weapon's catalogue row live during a hold — the
        /// Owned / FITTED counts and the BUY / FIT states, with the
        /// exact text and gates the rebuild would produce. Called by
        /// the hold repeat after the quiet buy. Cheap: it only
        /// rewrites this row's text and button states (no layout
        /// pass, no rebuild — the text length does not change, so
        /// the row's height is unchanged). The fitted section at the
        /// top of the tab and every other row refresh at the hold
        /// end (FlushHoldBuys). A Unity-null control (row destroyed
        /// by a rebuild) ends the update silently — the rebuild
        /// already shows the fresh state.</summary>
        private void UpdateWeaponRowLive(WeaponDef def, string key, Text info, Button buyButton, Button fitButton, Button fit1Button, Button fit2Button, GameObject rowGO = null, Button sellButton = null)
        {
            if (def == null || info == null)
            {
                return;
            }
            info.text = WeaponRowStats(def, key);
            // Build #445 (Jesse): badge tint flips live on buy.
            ApplyRowColour(rowGO, WeaponRowColour(def, key));
            if (buyButton != null)
            {
                GameManager gameManager = GameManager.Instance;
                buyButton.interactable = gameManager != null && gameManager.Credits >= def.Price;
            }
            // #486: always tappable, handler explains.
            if (fitButton != null) fitButton.interactable = true;
            if (fit1Button != null) fit1Button.interactable = true;
            if (fit2Button != null) fit2Button.interactable = true;
            // Build #457 (Jesse): SELL label/gate refresh live
            // during hold-buy / hold-sell, as equipment rows.
            if (sellButton != null)
            {
                Text sellLabel = sellButton.GetComponentInChildren<Text>();
                if (sellLabel != null)
                {
                    sellLabel.text = WeaponSellLabel(def);
                }
                sellButton.interactable =
                    WeaponLoadoutStore.OwnedCount(def.Id) > 0; // #459 fitted sells too
            }
        }

        private void AddWeaponCatalogueRow(WeaponDef def, string key, GameManager gameManager)
        {
            // 2026-11-30 (Deep): NotBuyable entries never reach the shop —
            // Deep's Eclipse is a quest reward (Price 0); without this it
            // would show as "BUY 0 cr" and be handed out free. Fitted /
            // owned display goes through WeaponLoadout.Find and is unaffected.
            if (def.NotBuyable)
            {
                return;
            }
            string stats = WeaponRowStats(def, key);

            // Build #445: taller row for the equipped/owned
            // detail line (as equipment catalogue rows).
            GameObject rowGO = AddRow(132f);
            ApplyRowColour(rowGO, WeaponRowColour(def, key));
            ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForWeapon(def));
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            MakeRowSelectable(info, "weapon|" + def.Id);

            // Build #236: BUY is always shown — a second copy costs
            // the full price again. The hold repeats while the
            // player can afford it, and stops at the credits, not
            // at "already owned".
            WeaponDef buyDef = def;
            Button buyButton = CreateButton(rowGO.transform, GearBuyLabel(def.Price), 20, buyColor, null);
            AddFixedSize(buyButton.gameObject, 250f, 64f);
            buyButton.interactable = gameManager.Credits >= def.Price;
            // Build #457 (Jesse): sell unequipped weapons from
            // the Store row, the same way as equipment (build
            // #437) — SELL sits between BUY and FIT, live only
            // while an unequipped copy exists (fitted copies
            // must be unequipped first), full buy price, STORE at
            // the owned Kaamo Club.
            WeaponDef sellDef = def;
            Button sellButton = CreateButton(rowGO.transform,
                WeaponSellLabel(def), 20, sellColor, null);
            AddFixedSize(sellButton.gameObject, 210f, 64f);
            sellButton.interactable =
                WeaponLoadoutStore.OwnedCount(def.Id) > 0; // #459 fitted sells too
            Button fitButton = null;
            Button fit1Button = null;
            Button fit2Button = null;
            if (def.Role == WeaponRole.Turret)
            {
                WeaponDef fitDef = def;
                int turretCap = VehicleSlots.ForKey(key, selectedSlotEnv).Turret;
                fit1Button = CreateButton(rowGO.transform,
                    turretCap == 2 ? "FIT 1" : "FIT", 22, buttonNormal,
                    delegate { FitWeapon(fitDef, turretCap == 2 ? 1 : 0); });
                AddFixedSize(fit1Button.gameObject, 110f, 64f);
                fit2Button = CreateButton(rowGO.transform, "FIT 2", 22, buttonNormal,
                    delegate { FitWeapon(fitDef, 2); });
                AddFixedSize(fit2Button.gameObject, 110f, 64f);
                fit2Button.gameObject.SetActive(turretCap == 2);
            }
            else
            {
                WeaponDef fitDef = def;
                // Build #486: UNEQUIP/EQUIPPED when no spare
                // copy, FIT otherwise, always tappable.
                bool noSpareW = WeaponLoadoutStore.OwnedCount(def.Id) > 0
                    && UnequippedWeaponCount(def) <= 0;
                bool equippedHereW = WeaponEquippedSets(def, key).Length > 0;
                fitButton = CreateButton(rowGO.transform,
                    noSpareW && equippedHereW ? "UNEQUIP"
                        : noSpareW ? "EQUIPPED" : "FIT",
                    22, noSpareW && equippedHereW ? sellColor : buttonNormal,
                    delegate
                    {
                        if (UnequippedWeaponCount(fitDef) <= 0
                            && WeaponLoadoutStore.OwnedCount(fitDef.Id) > 0
                            && WeaponEquippedSets(fitDef, key).Length > 0)
                        {
                            UnequipWeaponEverywhere(fitDef, key);
                        }
                        else if (WeaponLoadoutStore.OwnedCount(fitDef.Id) <= 0)
                        {
                            ShowMessage("Buy " + fitDef.Name + " first, then FIT it.");
                        }
                        else
                        {
                            FitWeapon(fitDef, 0);
                        }
                    });
                AddFixedSize(fitButton.gameObject, 170f, 64f);
            }
            // Build #238: the hold repeat is the quiet buy + a live
            // row refresh (no save, no tab rebuild — that is what
            // keeps the repeat at the designed 0.12 s rate instead
            // of ~1 per 3–5 s). The closure captures this row's own
            // controls (info / buttons) — they stay alive for the
            // whole hold because the quiet buy never rebuilds the
            // tab. A tap still runs the full buy; the hold flushes
            // once at the end (FlushHoldBuys).
            AttachHoldToBuy(buyButton,
                () => BuyWeaponQuantity(buyDef),
                () => { BuyWeaponQuantityQuiet(buyDef); UpdateWeaponRowLive(buyDef, key, info, buyButton, fitButton, fit1Button, fit2Button, rowGO, sellButton); },
                () => GameManager.Instance != null
                    && GameManager.Instance.Credits >= buyDef.Price,
                FlushHoldBuys);
            // Build #457: hold-to-sell mirrors equipment —
            // tap is the full sell, the repeat is quiet with
            // a live row refresh, FlushHoldBuys saves +
            // rebuilds once at hold end.
            AttachHoldToBuy(sellButton,
                () => SellWeaponQuantity(sellDef),
                () => { SellWeaponQuantityQuiet(sellDef); UpdateWeaponRowLive(sellDef, key, info, buyButton, fitButton, fit1Button, fit2Button, rowGO, sellButton); },
                () => UnequippedWeaponCount(sellDef) > 0,
                FlushHoldBuys);
        }

        /// <summary>Build #232: whether an owned weapon hides from
        /// the SHIP STATS cargo list. A fitted primary / secondary
        /// stays listed while its role still has a free slot — that
        /// is how a second copy gets fitted from this panel. A
        /// fitted turret hides (one turret cannot sit in both
        /// slots — FIT 1 / FIT 2 rearranges it instead).</summary>
        private bool IsCargoWeaponHidden(WeaponDef def, string key)
        {
            if (def == null)
            {
                return true;
            }
            // Build #236 (GoF2 slot-quantity model): the cargo list
            // is "owned, not fitted" — a fitted primary/secondary
            // lives in its one slot already (its quantity grows by
            // buying, not by fitting again), so it hides once
            // fitted; a turret hides only once it sits in BOTH
            // slots, since the same id may be fitted in the other
            // one. An unfitted weapon hides only when its role has
            // no free slot left to fit it into.
            // Build #357 (Jesse): overflow copies in cargo must
            // SHOW in cargo even when the role's slots are full
            // (previously hidden exactly then, so a bought
            // remainder looked lost). Hide only when no spare
            // copy is waiting: owned copies beyond the fitted
            // quantity are cargo. A turret also shows while a
            // slot is free for it (one copy may sit in both).
            // Build #486 (Jesse): hide when no genuinely
            // unequipped copy exists fleet-wide (fitted in
            // another set/vehicle is not cargo). A turret
            // still shows while a slot in the viewed set is
            // free for the same copy to share into.
            if (UnequippedWeaponCount(def) > 0)
            {
                return false;
            }
            if (def.Role == WeaponRole.Turret)
            {
                int fittedTurrets = WeaponLoadoutStore.FittedTurretCopies(key, def.Id, selectedSlotEnv);
                return fittedTurrets >= VehicleSlots.ForKey(key, selectedSlotEnv).Turret
                    || fittedTurrets <= 0;
            }
            return true;
        }

        private bool IsWeaponFitted(WeaponDef def, string key)
        {
            if (def.Role == WeaponRole.Primary)
            {
                return WeaponLoadoutStore.FittedPrimaries(key, selectedSlotEnv).Contains(def.Id);
            }
            if (def.Role == WeaponRole.Secondary)
            {
                return WeaponLoadoutStore.FittedSecondaries(key, selectedSlotEnv).Contains(def.Id);
            }
            return WeaponLoadoutStore.FittedTurretCopies(key, def.Id, selectedSlotEnv) > 0;
        }

        /// <summary>2026-12-07 (Jesse, build #238): the weapon buy
        /// itself — spend + store, nothing else. Shared by the tap
        /// (full buy) and the hold repeat (quiet buy) so the two
        /// paths can never drift apart. Returns false when the
        /// purchase cannot happen (no credits / nulls); the message
        /// is shown inside. Does NOT persist, refresh, or show the
        /// outcome message — the caller does that.</summary>
        private bool BuyWeaponCore(WeaponDef def, out bool fittedNow)
        {
            fittedNow = true;
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null)
            {
                return false;
            }
            // Build #236: ownership is a COUNT — buying the same id
            // again buys another copy at the full price (no
            // already-owned refusal any more).
            if (!gameManager.SpendCredits(def.Price))
            {
                ShowMessage("Not enough credits for " + def.Name + ".");
                return false;
            }
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            WeaponLoadoutStore.Own(def.Id);
            // Buying a fitted weapon grows its slot's quantity
            // (GoF2: one slot per id — primaries mount another gun,
            // secondaries refill the ammo); buying an unfitted one
            // fits it at once into the first free slot of its role
            // (a full role leaves the weapon owned but unfitted —
            // the player frees a slot and FITs it after, which
            // mounts all owned copies); a turret takes the first
            // free slot (slot 1 if both are free, slot 2 if 1 is
            // taken; both taken = the copy goes to cargo, build
            // #357 — FIT 1 / FIT 2 fits it after unequipping).
            // Build #496 (Jesse, latest word): buy auto-fit
            // fills an EMPTY slot first (any set); with no
            // empty slot it swaps out the lowest-tier fitted
            // weapon of the same role only when the bought
            // weapon is strictly higher tier (displaced goes
            // to cargo). Equal/lower = cargo, unequip first.
            // Build #455 (Jesse): buying immediately equips
            // into an empty appropriate slot -- the selected
            // set first, then the other Space/Ground/Underwater
            // sets -- and only goes to cargo when every set's
            // slots for its role are full.
            SlotEnvironment[] envOrder =
            {
                selectedSlotEnv, SlotEnvironment.Space,
                SlotEnvironment.Ground, SlotEnvironment.Sky,
                SlotEnvironment.Underwater
            };
            fittedNow = false;
            lastBuyFittedEnv = selectedSlotEnv;
            for (int e = 0; e < envOrder.Length && !fittedNow; e++)
            {
                SlotEnvironment env = envOrder[e];
                if (e > 0 && env == selectedSlotEnv)
                {
                    continue;
                }
                if (def.Role == WeaponRole.Primary)
                {
                    fittedNow = WeaponLoadoutStore.AddPrimaryCopy(
                            key, def.Id, env)
                        || WeaponLoadoutStore.FitPrimary(
                            key, def.Id, env);
                }
                else if (def.Role == WeaponRole.Secondary)
                {
                    fittedNow = WeaponLoadoutStore.AddSecondaryCopy(
                            key, def.Id, env)
                        || WeaponLoadoutStore.FitSecondary(
                            key, def.Id, env);
                }
                else
                {
                    int turretCap =
                        VehicleSlots.ForKey(key, env).Turret;
                    for (int slot = 1; slot <= turretCap; slot++)
                    {
                        if (WeaponLoadoutStore.FittedTurret(
                                key, slot, env) == null)
                        {
                            WeaponLoadoutStore.FitTurret(
                                key, slot, def.Id, env);
                            // Build #459: FitTurret refuses
                            // a wrong purpose set — only
                            // count it fitted if it landed.
                            fittedNow = WeaponLoadoutStore
                                    .FittedTurret(key, slot, env)
                                != null
                                && WeaponLoadoutStore
                                    .FittedTurret(key, slot, env).Id
                                    == def.Id;
                            if (fittedNow)
                            {
                                break;
                            }
                        }
                    }
                }
                if (fittedNow)
                {
                    lastBuyFittedEnv = env;
                }
            }
            // Build #496 (Jesse): no empty slot in any set —
            // auto-fit may swap out the LOWEST-tier fitted
            // weapon of the same role (selected set first,
            // then the rest) only when the bought weapon is
            // strictly higher tier. The displaced weapon
            // stays owned (cargo) and the message names it.
            lastBuyReplacedName = null;
            if (!fittedNow)
            {
                for (int e = 0; e < envOrder.Length && !fittedNow; e++)
                {
                    SlotEnvironment env = envOrder[e];
                    if (e > 0 && env == selectedSlotEnv)
                    {
                        continue;
                    }
                    WeaponDef displaced;
                    if (WeaponLoadoutStore.FitOrHigherTierSwap(
                            key, def.Id, env, 0, out displaced)
                        && displaced != null)
                    {
                        fittedNow = true;
                        lastBuyFittedEnv = env;
                        lastBuyReplacedName = displaced.Name;
                    }
                }
            }
            return true;
        }

        // Build #357 (Jesse): buy tally — tap + hold repeats of
        // one item report together. Overflow copies are cargo
        // (owned, unfitted; the gear cargo pool has no tonnage
        // cap, unlike commodity cargo, so a remainder is never
        // refused and credits are charged only per copy
        // actually received — SpendCredits gates each copy).
        private void NoteBuyTally(string name, bool fittedNow,
            string replacedName)
        {
            if (buyTallyName != name)
            {
                buyTallyName = name;
                buyTallyFitted = 0;
                buyTallyCargo = 0;
                buyTallyReplaced = null;
            }
            if (fittedNow) buyTallyFitted++; else buyTallyCargo++;
            if (replacedName != null) buyTallyReplaced = replacedName;
        }

        private void ResetBuyTally()
        {
            buyTallyName = null;
            buyTallyFitted = 0;
            buyTallyCargo = 0;
            buyTallyReplaced = null;
        }

        private string BuyTallyAggregate(string name)
        {
            int total = buyTallyFitted + buyTallyCargo;
            string message = "Bought " + name + " ×" + total + " — ";
            if (buyTallyCargo == 0)
            {
                message += "all fitted.";
            }
            else if (buyTallyFitted == 0)
            {
                message += "all to cargo (no open slot).";
            }
            else
            {
                message += "fitted " + buyTallyFitted + ", "
                    + buyTallyCargo + " to cargo.";
            }
            if (buyTallyReplaced != null)
            {
                message += " Replaced " + buyTallyReplaced
                    + " (it goes to cargo).";
            }
            return message;
        }

        // Build #467 (Jesse): a bought weapon that did not
        // auto-equip says WHY, against its PURPOSE set (not
        // whichever set is on screen): no slots of that role
        // at all vs slots full. All-purpose weapons check
        // every set. Cargo either way.
        private string BuyWeaponCargoMessage(WeaponDef def)
        {
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            string role = def.Role == WeaponRole.Primary
                ? "primary"
                : def.Role == WeaponRole.Secondary
                    ? "secondary" : "turret";
            SlotEnvironment reqEnv;
            if (ItemPurposes.RequiredEnvironment(
                    ItemPurposes.ForWeapon(def), out reqEnv))
            {
                SlotProfile profile =
                    VehicleSlots.ForKey(key, reqEnv);
                int cap = def.Role == WeaponRole.Primary
                    ? profile.Primary
                    : def.Role == WeaponRole.Secondary
                        ? int.MaxValue : profile.Turret;
                if (cap <= 0)
                {
                    return "Bought " + def.Name + " — this vehicle "
                        + "has no " + role + " slots in the "
                        + SlotEnvironments.Label(reqEnv)
                        + " set. It's in your cargo — a " + role
                        + " slot upgrade (Services) adds one.";
                }
                return "Bought " + def.Name + " — "
                    + SlotEnvironments.Label(reqEnv) + " " + role
                    + " slots are full (" + cap + "/" + cap
                    + "). It's in your cargo — unequip one there "
                    + "to fit it (only a higher-tier " + role
                    + " swaps in automatically).";
            }
            bool anySlots = false;
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotProfile profile = VehicleSlots.ForKey(
                    key, SlotEnvironments.All[i]);
                int cap = def.Role == WeaponRole.Primary
                    ? profile.Primary
                    : def.Role == WeaponRole.Secondary
                        ? int.MaxValue : profile.Turret;
                if (cap > 0) anySlots = true;
            }
            return anySlots
                ? "Bought " + def.Name + " — " + role
                    + " slots are full in every set. It's in "
                    + "your cargo — unequip one to fit it "
                    + "(only a higher-tier " + role
                    + " swaps in automatically)."
                : "Bought " + def.Name + " — this vehicle has "
                    + "no " + role + " slots. It's in your "
                    + "cargo — a " + role + " slot upgrade "
                    + "(Services) adds one.";
        }

        private void ShowBuyWeaponMessage(WeaponDef def, bool fittedNow)
        {
            NoteBuyTally(def.Name, fittedNow, lastBuyReplacedName);
            if (buyTallyFitted + buyTallyCargo > 1)
            {
                ShowMessage(BuyTallyAggregate(def.Name));
            }
            else if (fittedNow)
            {
                ShowMessage("Bought and fitted " + def.Name + " in the " + SlotEnvironments.Label(lastBuyFittedEnv) + " set" + (lastBuyReplacedName != null ? " — replaced " + lastBuyReplacedName + " (it goes to cargo)." : "."));
            }
            else
            {
                ShowMessage(BuyWeaponCargoMessage(def));
            }
        }

        // 2026-12-08 (build #261): internal so a lounge weapon
        // offer buys through the garage's own path (buy + fit).
        internal void BuyWeapon(WeaponDef def)
        {
            if (def == null)
            {
                return;
            }
            ResetBuyTally();
            if (!BuyWeaponCore(def, out bool fittedNow))
            {
                return;
            }
            GameManager.Instance.PersistWeapons();
            RefreshHeader();
            RefreshTabPreservingScroll();
            ShowBuyWeaponMessage(def, fittedNow);
        }

        /// <summary>2026-12-07 (Jesse, build #238): the hold-repeat
        /// weapon buy. No save, no tab rebuild — that is the whole
        /// fix: the full buy's PersistWeapons (whole-save read +
        /// pretty-JSON serialize + file write + PlayerPrefs save)
        /// and RefreshTab (~130 rows destroyed and recreated, then
        /// two forced layout passes) take seconds on device, so a
        /// hold repeating the full path bought ~1 per 3–5 s. The
        /// row and the credits update live (the repeat closure calls
        /// UpdateWeaponRowLive; RefreshHeader updates the credits
        /// display); the flush at hold end saves and rebuilds once.
        /// The fitted section at the top of the tab and every other
        /// row refresh at the flush, not during the hold.</summary>
        private void BuyWeaponQuiet(WeaponDef def)
        {
            if (def == null)
            {
                return;
            }
            if (!BuyWeaponCore(def, out bool fittedNow))
            {
                return;
            }
            holdDirtyWeapons = true;
            RefreshHeader();
            ShowBuyWeaponMessage(def, fittedNow);
        }

        /// <summary>Build #365 (Jesse): buy the chosen quantity
        /// of a weapon in one tap. Each copy runs the same core
        /// (fit what fits, remainder to cargo, credits per copy
        /// received); the tally reports fitted vs cargo. A fixed
        /// quantity beyond the credits buys the affordable
        /// subset and says so. BuyWeapon (single) stays the
        /// lounge-offer path — quantity applies to the catalogue
        /// rows only.</summary>
        private int BuyWeaponQuantityCore(WeaponDef def, out int requested)
        {
            requested = selectedQtyMode == QtyMax
                ? GearQtyForBuy(def.Price) : selectedQtyMode;
            int qty = GearQtyForBuy(def.Price);
            int bought = 0;
            for (int i = 0; i < qty; i++)
            {
                if (!BuyWeaponCore(def, out bool fittedNow))
                {
                    break;
                }
                NoteBuyTally(def.Name, fittedNow,
                    lastBuyReplacedName);
                bought++;
            }
            return bought;
        }

        private void ShowBuyWeaponQuantityMessage(WeaponDef def, int bought, int requested)
        {
            if (bought <= 0)
            {
                ShowMessage("Not enough credits for " + def.Name + ".");
                return;
            }
            if (bought == 1 && requested == 1)
            {
                // Single-copy wording, tally already noted.
                if (buyTallyFitted > 0)
                {
                    ShowMessage("Bought and fitted " + def.Name + " in the " + SlotEnvironments.Label(lastBuyFittedEnv) + " set" + (buyTallyReplaced != null ? " — replaced " + buyTallyReplaced + " (it goes to cargo)." : "."));
                }
                else
                {
                    ShowMessage(BuyWeaponCargoMessage(def));
                }
                return;
            }
            string message = BuyTallyAggregate(def.Name);
            if (bought < requested)
            {
                message += " Only " + bought + " affordable.";
            }
            ShowMessage(message);
        }

        private void BuyWeaponQuantity(WeaponDef def)
        {
            if (def == null)
            {
                return;
            }
            ResetBuyTally();
            int bought = BuyWeaponQuantityCore(def, out int requested);
            if (bought <= 0)
            {
                ShowBuyWeaponQuantityMessage(def, bought, requested);
                return;
            }
            GameManager.Instance.PersistWeapons();
            RefreshHeader();
            RefreshTabPreservingScroll();
            ShowBuyWeaponQuantityMessage(def, bought, requested);
        }

        /// <summary>Build #365: hold repeat buys the chosen
        /// quantity per repeat, quietly (flush saves/rebuilds
        /// once, tally keeps counting across repeats).</summary>
        private void BuyWeaponQuantityQuiet(WeaponDef def)
        {
            if (def == null)
            {
                return;
            }
            int bought = BuyWeaponQuantityCore(def, out int requested);
            if (bought <= 0)
            {
                ShowBuyWeaponQuantityMessage(def, bought, requested);
                return;
            }
            holdDirtyWeapons = true;
            RefreshHeader();
            ShowBuyWeaponQuantityMessage(def, bought, requested);
        }

        private void FitWeapon(WeaponDef def, int turretSlot)
        {
            FitWeaponForKey(def, turretSlot, WeaponLoadoutStore.KeyForCurrentVehicle());
        }

        /// <summary>
        /// 2026-12-01 (Jesse): keyed FIT — the SHIP STATS panel fits
        /// weapons onto the selected vehicle, which is not always the
        /// current one (previewed / another owned vehicle). The
        /// Weapons tab keeps calling FitWeapon (current vehicle).
        /// </summary>
        private void FitWeaponForKey(WeaponDef def, int turretSlot, string key)
        {
            if (def == null)
            {
                return;
            }
            // Build #486: no unequipped copy (turrets may share
            // one copy into a free slot) = already equipped;
            // say so instead of a silent / misleading re-fit.
            if (def.Role != WeaponRole.Turret
                && UnequippedWeaponCount(def) <= 0)
            {
                string sets = WeaponEquippedSets(def, key);
                ShowMessage(sets.Length > 0
                    ? def.Name + " is already EQUIPPED on this vehicle: "
                        + sets + ". Unequip it first to move it."
                    : def.Name + " is EQUIPPED on another vehicle — "
                        + "unequip it there first, or buy another copy.");
                return;
            }
            if (def.Role == WeaponRole.Turret && turretSlot > 0)
            {
                WeaponDef inSlot = WeaponLoadoutStore.FittedTurret(
                    key, turretSlot, selectedSlotEnv);
                if (inSlot != null && inSlot.Id == def.Id)
                {
                    ShowMessage(def.Name + " is already EQUIPPED in turret slot "
                        + turretSlot + " (" + SlotEnvironments.Label(selectedSlotEnv)
                        + " set).");
                    return;
                }
                // Build #496 (Jesse): an occupied turret slot
                // refuses a different turret unless the new
                // one is strictly higher tier — then FIT swaps
                // the occupant out to cargo. Equal/lower:
                // unequip first, as build #487.
                if (inSlot != null
                    && ItemPurposes.WeaponFits(def, selectedSlotEnv)
                    && !WeaponLoadoutStore.IsHigherTier(def, inSlot))
                {
                    ShowMessage(inSlot.Name + " is fitted in turret slot "
                        + turretSlot + " (" + SlotEnvironments.Label(selectedSlotEnv)
                        + " set) — unequip it first to fit "
                        + def.Name + " there (only a higher-tier "
                        + "turret swaps in automatically).");
                    return;
                }
            }
            bool fittedNow = true;
            // Build #443 (Jesse): the selected set first; when
            // it cannot take the weapon (full / no slots of
            // that role), fall back to the first set that can
            // and switch the selector there, so re-equipping
            // never dead-ends on a greyed FIT.
            SlotEnvironment fromEnv = selectedSlotEnv;
            SlotEnvironment targetEnv = fromEnv;
            if (def.Role == WeaponRole.Turret)
            {
                if (!TurretFitLiveIn(def, key, turretSlot, targetEnv)
                    && WeaponLoadoutStore.FittedTurretCopies(key, def.Id, fromEnv) <= 0)
                {
                    for (int i = 0; i < SlotEnvironments.All.Length; i++)
                    {
                        SlotEnvironment env = SlotEnvironments.All[i];
                        if (env != fromEnv
                            && TurretFitLiveIn(def, key, 0, env))
                        {
                            targetEnv = env;
                            turretSlot = 0;
                            break;
                        }
                    }
                }
            }
            else if (!WeaponFitLiveIn(def, key, targetEnv)
                && (def.Role == WeaponRole.Primary
                    ? WeaponLoadoutStore.FittedPrimaryCopies(key, def.Id, fromEnv) <= 0
                    : WeaponLoadoutStore.FittedSecondaryCopies(key, def.Id, fromEnv) <= 0))
            {
                for (int i = 0; i < SlotEnvironments.All.Length; i++)
                {
                    SlotEnvironment env = SlotEnvironments.All[i];
                    if (env != fromEnv
                        && WeaponFitLiveIn(def, key, env))
                    {
                        targetEnv = env;
                        break;
                    }
                }
            }
            // Build #496 (Jesse): manual FIT into the target
            // set — empty slot, or a strictly higher-tier
            // swap displacing the lowest-tier fitted weapon
            // of the role (that slot's occupant for FIT 1 /
            // FIT 2) to cargo. The gates above already picked
            // the selected set when it can take the weapon
            // either way, else the first set that can.
            WeaponDef displacedWeapon;
            fittedNow = WeaponLoadoutStore.FitOrHigherTierSwap(
                key, def.Id, targetEnv, turretSlot,
                out displacedWeapon);
            string replacedWeaponName = fittedNow
                && displacedWeapon != null
                ? displacedWeapon.Name : null;
            if (fittedNow)
            {
                selectedSlotEnv = targetEnv;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistWeapons();
            }
            RefreshTabPreservingScroll();
            if (fittedNow && targetEnv != fromEnv)
            {
                int fromCap = def.Role == WeaponRole.Primary
                    ? VehicleSlots.ForKey(key, fromEnv).Primary
                    : def.Role == WeaponRole.Secondary
                        ? int.MaxValue
                        : VehicleSlots.ForKey(key, fromEnv).Turret;
                string roleName = def.Role == WeaponRole.Primary
                    ? "primary" : def.Role == WeaponRole.Secondary
                        ? "secondary" : "turret";
                // Build #459 (Jesse): when the set he was
                // viewing is the wrong purpose set, say so
                // instead of blaming full slots.
                ShowMessage((!ItemPurposes.WeaponFits(def, fromEnv)
                    || def.Role == WeaponRole.Secondary
                    ? "Fitted " + def.Name + " in the "
                        + SlotEnvironments.Label(targetEnv)
                        + " set — " + ItemPurposes.Label(
                            ItemPurposes.ForWeapon(def))
                        + " weapons fit there only."
                    : "Fitted " + def.Name + " in the "
                        + SlotEnvironments.Label(targetEnv)
                        + " set — "
                        + SlotEnvironments.Label(fromEnv)
                        + (fromCap <= 0
                            ? " has no " + roleName + " slots."
                            : " " + roleName
                                + " slots are full."))
                    + (replacedWeaponName != null
                        ? " Replaced " + replacedWeaponName
                            + " (it goes to cargo)."
                        : ""));
            }
            else if (fittedNow)
            {
                ShowMessage(replacedWeaponName != null
                    ? "Fitted " + def.Name + " — replaced "
                        + replacedWeaponName
                        + " (it goes to cargo)."
                    : "Fitted " + def.Name + ".");
            }
            else if (def.Role == WeaponRole.Primary)
            {
                ShowMessage("Primary slots are full (" + VehicleSlots.ForKey(key, selectedSlotEnv).Primary + "/" + VehicleSlots.ForKey(key, selectedSlotEnv).Primary + ") — unequip one first (only a higher-tier primary swaps in automatically).");
            }
            else if (def.Role == WeaponRole.Secondary)
            {
                ShowMessage("Secondary slots are unlimited — " + def.Name + " fits in its purpose set only.");
            }
            else
            {
                ShowMessage("Turret slots are full (" + VehicleSlots.ForKey(key, selectedSlotEnv).Turret + "/" + VehicleSlots.ForKey(key, selectedSlotEnv).Turret + ") — unequip one first (only a higher-tier turret swaps in automatically).");
            }
        }

        /// <summary>Build #443 (Jesse): the Secondary 1 row
        /// when no fitted secondary sits there — the stock
        /// missiles, with their creative icon and an UNEQUIP
        /// button; unequipped, the row says so and offers
        /// EQUIP to bring them back. Shared by the
        /// Ship/Vehicle page and the Ship Stats panel.
        /// Returns the row text; the caller adds the row, then
        /// calls AddStockMissilesButton for the button.</summary>
        private string StockMissilesRowText(string key,
            SlotEnvironment env)
        {
            // Build #451 (Jesse): default missiles equip in
            // the Ground section only.
            if (env != SlotEnvironment.Ground)
            {
                return "[NOT EQUIPPED] Secondary 1: empty "
                    + "(stock missiles equip in the Ground "
                    + "set only)";
            }
            return WeaponLoadoutStore.StockMissilesEquipped(key, env)
                ? "[EQUIPPED] Secondary 1: Stock missiles (4x gun damage)"
                : "[NOT EQUIPPED] Secondary 1: empty (stock missiles unequipped)";
        }

        // Build #451 (Jesse): new GroundFire equipment fits
        // only in its own set — message helpers.
        private bool NewGearWrongSet(EquipmentDef def)
        {
            SlotEnvironment req;
            return EquipmentCatalogue.RequiredSlotEnvironment(
                    def, out req)
                && selectedSlotEnv != req;
        }

        private string NewGearSetLabel(EquipmentDef def)
        {
            SlotEnvironment req;
            EquipmentCatalogue.RequiredSlotEnvironment(
                def, out req);
            return SlotEnvironments.Label(req);
        }

        private void AddStockMissilesButton(GameObject rowGO,
            string key, SlotEnvironment env)
        {
            // Build #451 (Jesse): outside the Ground set the
            // button is greyed GROUND ONLY — no equip there.
            if (env != SlotEnvironment.Ground)
            {
                Button groundOnly = CreateButton(rowGO.transform,
                    "GROUND ONLY", 20, buttonNormal, delegate { });
                AddFixedSize(groundOnly.gameObject, 170f, 64f);
                groundOnly.interactable = false;
                return;
            }
            bool equipped =
                WeaponLoadoutStore.StockMissilesEquipped(key, env);
            Button toggleButton = CreateButton(rowGO.transform,
                equipped ? "UNEQUIP" : "EQUIP", 22,
                equipped ? sellColor : buttonNormal,
                delegate
                {
                    WeaponLoadoutStore.SetStockMissilesEquipped(
                        key, env, !equipped);
                    GameManager gameManager = GameManager.Instance;
                    if (gameManager != null)
                    {
                        gameManager.PersistWeapons();
                    }
                    RefreshTabPreservingScroll();
                    ShowMessage(equipped
                        ? "Stock missiles unequipped."
                        : "Stock missiles equipped.");
                });
            AddFixedSize(toggleButton.gameObject, 170f, 64f);
        }

        private void UnequipWeapon(string key, WeaponRole role, int slot)
        {
            UnequipWeapon(key, role, slot, selectedSlotEnv);
        }

        private void UnequipWeapon(string key, WeaponRole role,
            int slot, SlotEnvironment env)
        {
            if (role == WeaponRole.Primary)
            {
                // Unequip one primary slot; the remaining fitted
                // primaries keep firing (build #232 — every fitted
                // slot fires, not just slot 0). No primaries left
                // = back to the stock gun.
                WeaponLoadoutStore.UnequipPrimary(key, slot, env);
            }
            else if (role == WeaponRole.Secondary)
            {
                // Unequip one secondary slot; the remaining fitted
                // secondaries keep launching. No secondaries left
                // = back to the stock missiles, unless those are
                // unequipped too (build #443).
                WeaponLoadoutStore.UnequipSecondary(key, slot, env);
            }
            else
            {
                WeaponLoadoutStore.UnequipTurret(key, slot, env);
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistWeapons();
            }
            RefreshTabPreservingScroll();
            ShowMessage("Unequipped.");
        }

        // ------------------------------------------------------------------
        // Equipment tab (2026-11-30): the garage Equipment shop. Catalogue
        // is ALL of Galaxy on Fire 2's equipment (EquipmentCatalogue — 66
        // entries from items_42) plus the 3 Galaxy on Fire 1 shields plus
        // the 25 Deep Odyssey items (94 total, no curated subset). Fitted rows first (one per fitted
        // item on the CURRENT vehicle, 20 slots max — see the store),
        // then the catalogue grouped by category. Buying fits at once
        // into an empty category spot, or (build #496) a strictly
        // higher-tier item swaps the fitted same-category item out
        // to cargo (compressors and cabins stack, never swap);
        // equal/lower goes to cargo. Effects land on the live vehicle at once via
        // ReapplyEquipmentToLiveVehicle.
        // ------------------------------------------------------------------

        // 2026-12-01 (Jesse): ship repaint — the Paint tab. Two
        // controls, one per vehicle kind, and only the controls that
        // actually work for that ship (no invented mask regions):
        //
        //  SC mask ships: three region slots (Hull / Accent / Panels,
        //  the same three swatches Space Commander shows) + a palette.
        //  Tap a region, then tap a colour — the ship re-bakes from
        //  the mask live, on the featured vehicle in the hangar.
        //
        //  Every other vehicle: a colour + strength control. Tap a
        //  colour for a full-strength hue repaint, then dial the
        //  strength back (25/50/75/100%) if you want a subtler shift.
        //
        // Free; applies to the player's owned copy only (NPCs keep
        // the default paint); persists per vehicle in the save.
        private void ShowPaintTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            if (gameManager.PlayerVehicle == null)
            {
                AddInfoRow("No vehicle to paint yet.");
                return;
            }
            // The featured vehicle in the hangar IS the player's own
            // vehicle, so a repaint shows on it live. Clear any
            // unowned-vehicle preview first — a preview is a separate
            // build and must not be the thing the player sees repaint.
            // Build #396: the Christmas page (index 3) is the one
            // exception — it decorates the FEATURED vehicle, preview
            // included, so any vehicle in the hangar can be dressed
            // and previewed before buying/switching. Build #397:
            // the Halloween page (index 4) works the same way.
            if (categoryPageIndex != 3 && categoryPageIndex != 4)
            {
                ClearHangarPreview();
            }
            string vehicleName = gameManager.EffectiveVehicleData().DisplayName;
            bool isSc = VehiclePaint.IsSpaceCommanderCurrent();
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            PaintSave saved = VehiclePaintStore.Get(key);

            if (categoryPageIndex == 0)
            {
            AddInfoRow("Paint — " + vehicleName);
            if (isSc)
            {
                AddInfoRow("Three paint regions, like Space Commander: Hull is the main body, Accent the stripes, Panels the secondary plates. Tap a region, then Forward to Colours and tap a colour.");
            }
            else
            {
                AddInfoRow("Recolour — Forward to Colours and tap a colour to repaint the ship. The new colour moves the paint toward it while the shading and panel detail stay. Tap 25% / 50% / 75% for a subtler shift.");
            }
            AddInfoRow("Free — repaint as often as you like. Applies to your " + vehicleName + " only — other ships of the same type keep their paint.");

            if (isSc)
            {
                Color hull;
                Color accent;
                Color panels;
                if (saved != null && saved.mode == 0)
                {
                    hull = new Color(saved.r0, saved.g0, saved.b0);
                    accent = new Color(saved.r1, saved.g1, saved.b1);
                    panels = new Color(saved.r2, saved.g2, saved.b2);
                }
                else if (!VehiclePaint.TryGetCurrentScColors(gameManager.PlayerVehicle.gameObject, out hull, out accent, out panels))
                {
                    hull = VehiclePaint.DefaultHull;
                    accent = VehiclePaint.DefaultAccent;
                    panels = VehiclePaint.DefaultPanels;
                }
                AddPaintSlotRow("HULL", 0, hull);
                AddPaintSlotRow("ACCENT", 1, accent);
                AddPaintSlotRow("PANELS", 2, panels);
            }
            else
            {
                // A mode-0 (region) paint saved before the per-ship
                // paints landed (build #7) still applies as a
                // full-strength hue shift in the hull-slot colour
                // (VehiclePaint.ApplyPaint fallback) — show that
                // colour and strength, not a blank "no paint".
                Color target = Color.white;
                float strength = 0f;
                if (saved != null && saved.mode == 1)
                {
                    target = new Color(saved.hueR, saved.hueG, saved.hueB);
                    strength = saved.strength;
                }
                else if (saved != null && saved.mode == 0)
                {
                    target = new Color(saved.r0, saved.g0, saved.b0);
                    strength = 1f;
                }
                GameObject currentRow = AddRow(64f);
                Text currentLabel = CreateText(currentRow.transform, "COLOUR", 20, textColor, TextAnchor.MiddleLeft);
                LayoutElement currentLabelSize = currentLabel.GetComponent<LayoutElement>();
                if (currentLabelSize == null)
                {
                    currentLabelSize = currentLabel.gameObject.AddComponent<LayoutElement>();
                }
                currentLabelSize.flexibleWidth = 1f;
                Button currentSwatch = CreateButton(currentRow.transform, "", 20, target, delegate
                {
                    ShowMessage("Tap Forward for the Colours page.");
                });
                AddFixedSize(currentSwatch.gameObject, 120f, 56f);
                Text strengthText = CreateText(currentRow.transform,
                    strength <= 0f ? "STRENGTH —" : "STRENGTH " + Mathf.RoundToInt(strength * 100f) + "%",
                    20, textColor, TextAnchor.MiddleRight);
                LayoutElement strengthSize = strengthText.GetComponent<LayoutElement>();
                if (strengthSize == null)
                {
                    strengthSize = strengthText.gameObject.AddComponent<LayoutElement>();
                }
                strengthSize.flexibleWidth = 1f;

                GameObject strengthRow = AddRow(64f);
                float[] steps = new float[] { 0.25f, 0.5f, 0.75f, 1f };
                for (int i = 0; i < steps.Length; i++)
                {
                    float step = steps[i];
                    // A stale mode-0 paint applies at full strength
                    // (see the tab display above), so the 100% step
                    // reads as active for it.
                    bool active = saved != null
                        && ((saved.mode == 1 && Mathf.Approximately(saved.strength, step))
                            || (saved.mode == 0 && Mathf.Approximately(step, 1f)));
                    Button stepButton = CreateButton(strengthRow.transform,
                        Mathf.RoundToInt(step * 100f) + "%", 20,
                        active ? tabActiveColor : buttonNormal,
                        delegate { OnPaintStrength(step); });
                    AddFixedSize(stepButton.gameObject, 0f, 56f);
                    LayoutElement stepSize = stepButton.GetComponent<LayoutElement>();
                    if (stepSize != null)
                    {
                        stepSize.flexibleWidth = 1f;
                    }
                }
            }

            }
            if (categoryPageIndex == 2)
            {
            // 2026-12-01 (Jesse): 10 paint save slots per ship.
            // Filled slots show a dot; the selected slot is
            // highlighted. Tap a filled slot to load it as the active
            // paint; SAVE TO SLOT stores the current paint into the
            // selected slot (overwriting a filled slot is allowed).
            AddInfoRow("Paint slots — tap a filled slot to load it:");
            GameObject slotRow = AddRow(64f);
            for (int s = 0; s < VehiclePaintStore.SlotCount; s++)
            {
                int slotCopy = s;
                bool filled = VehiclePaintStore.IsSlotFilled(key, s);
                bool selected = s == paintSelectedSaveSlot;
                Button slotButton = CreateButton(slotRow.transform,
                    (s + 1).ToString() + (filled ? " \u25CF" : ""), 20,
                    selected ? tabActiveColor : buttonNormal,
                    delegate { OnPaintSlotTapped(slotCopy); });
                AddFixedSize(slotButton.gameObject, 0f, 56f);
                LayoutElement slotSize = slotButton.GetComponent<LayoutElement>();
                if (slotSize != null)
                {
                    slotSize.flexibleWidth = 1f;
                }
            }

            GameObject saveSlotRow = AddRow(64f);
            Button saveSlotButton = CreateButton(saveSlotRow.transform,
                "SAVE TO SLOT " + (paintSelectedSaveSlot + 1), 20, buyColor, OnPaintSaveToSlot);
            AddFixedSize(saveSlotButton.gameObject, 0f, 56f);
            LayoutElement saveSlotSize = saveSlotButton.GetComponent<LayoutElement>();
            if (saveSlotSize != null)
            {
                saveSlotSize.flexibleWidth = 1f;
            }

            }
            if (categoryPageIndex == 1)
            {
            AddInfoRow("Colour — tap to paint" + (isSc ? " the selected region:" : ":"));
            // 2026-12-02 (Jesse): the wheel was missing in build #11
            // — the CUSTOM COLOUR row sat after the 4 palette rows,
            // ~900 px down a list whose viewport shows ~480 px, with
            // no scrollbar to say there was more below. It now sits
            // first, before the palette, and the content scroll has
            // a visible scrollbar (see BuildContentScrollbar).
            // Opens the shared ColorWheelPicker; APPLY paints exactly
            // like a palette tap on the currently selected region
            // (SC) or the recolour target, keeping the current
            // strength.
            GameObject customRow = AddRow(64f);
            Button customButton = CreateButton(customRow.transform, "CUSTOM COLOUR", 20, buttonNormal, OpenColorWheel);
            AddFixedSize(customButton.gameObject, 0f, 56f);
            LayoutElement customSize = customButton.GetComponent<LayoutElement>();
            if (customSize != null)
            {
                customSize.flexibleWidth = 1f;
            }

            for (int rowStart = 0; rowStart < VehiclePaint.Palette.Length; rowStart += 4)
            {
                GameObject paletteRow = AddRow(64f);
                for (int i = rowStart; i < rowStart + 4 && i < VehiclePaint.Palette.Length; i++)
                {
                    Color paletteColor = VehiclePaint.Palette[i];
                    string paletteName = VehiclePaint.PaletteNames[i];
                    Button colorButton = CreateButton(paletteRow.transform, "", 16, paletteColor,
                        delegate { OnPaintPaletteColor(paletteColor, paletteName); });
                    AddFixedSize(colorButton.gameObject, 0f, 56f);
                    LayoutElement colorSize = colorButton.GetComponent<LayoutElement>();
                    if (colorSize != null)
                    {
                        colorSize.flexibleWidth = 1f;
                    }
                }
            }

            GameObject resetRow = AddRow(64f);
            Button resetButton = CreateButton(resetRow.transform, "RESET TO DEFAULT", 20, sellColor, OnPaintReset);
            AddFixedSize(resetButton.gameObject, 0f, 56f);
            LayoutElement resetSize = resetButton.GetComponent<LayoutElement>();
            if (resetSize != null)
            {
                resetSize.flexibleWidth = 1f;
            }
            }
            if (categoryPageIndex == 3)
            {
                ShowChristmasPage();
            }
            if (categoryPageIndex == 4)
            {
                ShowHalloweenPage();
            }
        }

        // Build #396/#397 (Jesse): Christmas + Halloween hangar
        // modifier pages (Paint tab, pages 4 and 5). Stackable
        // toggles for the FEATURED vehicle — the previewed vehicle
        // while previewing (owned or not, built-in or mod), else
        // the equipped one. Each tap saves per vehicle
        // (ChristmasStore/HalloweenStore, PlayerPrefs) and
        // re-composites the TEXTURE on the hangar vehicle at once
        // (texture-only since build #397 — no decoration meshes),
        // so the preview updates immediately and SPIN shows every
        // side. Free, like paint. Rows are ordinary content-scroll
        // rows (label + ON/OFF button, 64 px), so no button covers
        // another and the tab row is untouched.
        private void ShowChristmasPage()
        {
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            string key = featuredMod != null
                ? ChristmasStore.KeyForMod(featuredMod.Id)
                : ChristmasStore.KeyFor(featuredId);
            ChristmasDecoration current = ChristmasStore.Get(key);
            string[] names = new string[ChristmasStore.All.Length];
            string[] descriptions = new string[ChristmasStore.All.Length];
            bool[] ons = new bool[ChristmasStore.All.Length];
            for (int i = 0; i < ChristmasStore.All.Length; i++)
            {
                names[i] = ChristmasStore.Name(ChristmasStore.All[i]);
                descriptions[i] =
                    ChristmasStore.Description(ChristmasStore.All[i]);
                ons[i] = (current & ChristmasStore.All[i]) != 0;
            }
            ShowSeasonalPage("Christmas", featuredId, featuredMod,
                names, descriptions, ons,
                delegate(int index) { OnChristmasToggle(ChristmasStore.All[index]); },
                delegate(bool allOn) { OnChristmasSetAll(allOn); });
        }

        private void ShowHalloweenPage()
        {
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            string key = featuredMod != null
                ? HalloweenStore.KeyForMod(featuredMod.Id)
                : HalloweenStore.KeyFor(featuredId);
            HalloweenDecoration current = HalloweenStore.Get(key);
            string[] names = new string[HalloweenStore.All.Length];
            string[] descriptions = new string[HalloweenStore.All.Length];
            bool[] ons = new bool[HalloweenStore.All.Length];
            for (int i = 0; i < HalloweenStore.All.Length; i++)
            {
                names[i] = HalloweenStore.Name(HalloweenStore.All[i]);
                descriptions[i] =
                    HalloweenStore.Description(HalloweenStore.All[i]);
                ons[i] = (current & HalloweenStore.All[i]) != 0;
            }
            ShowSeasonalPage("Halloween", featuredId, featuredMod,
                names, descriptions, ons,
                delegate(int index) { OnHalloweenToggle(HalloweenStore.All[index]); },
                delegate(bool allOn) { OnHalloweenSetAll(allOn); });
        }

        private void ShowSeasonalPage(string title, VehicleId featuredId,
            ModVehicleDef featuredMod, string[] names,
            string[] descriptions, bool[] ons,
            System.Action<int> onToggle, System.Action<bool> onSetAll)
        {
            string featuredName = featuredMod != null
                ? featuredMod.Name : VehicleData.Get(featuredId).DisplayName;
            int onCount = 0;
            for (int i = 0; i < ons.Length; i++)
            {
                if (ons[i])
                {
                    onCount++;
                }
            }
            bool previewing = hangarView != null && hangarView.IsPreviewing;
            AddInfoRow(title + " \u2014 " + featuredName + " (" + onCount
                + " of " + ons.Length + " on). Tap to toggle; texture "
                + "decorations stack, are free, and are saved for this "
                + "vehicle only."
                + (previewing
                    ? " You are previewing this vehicle \u2014 buy/switch to "
                        + "drive it decorated."
                    : " They stay on while you fly and drive."));
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                GameObject rowGO = AddRow(64f);
                Text label = CreateText(rowGO.transform,
                    names[i] + "\n" + descriptions[i],
                    18, textColor, TextAnchor.MiddleLeft);
                LayoutElement labelSize = label.GetComponent<LayoutElement>();
                if (labelSize == null)
                {
                    labelSize = label.gameObject.AddComponent<LayoutElement>();
                }
                labelSize.flexibleWidth = 1f;
                Button toggle = CreateButton(rowGO.transform,
                    ons[i] ? "ON" : "OFF", 20,
                    ons[i] ? tabActiveColor : buttonNormal,
                    delegate { onToggle(index); });
                AddFixedSize(toggle.gameObject, 110f, 56f);
            }
            GameObject allRow = AddRow(64f);
            Button allButton = CreateButton(allRow.transform, "ALL ON", 20,
                buyColor, delegate { onSetAll(true); });
            AddFixedSize(allButton.gameObject, 0f, 56f);
            LayoutElement allSize = allButton.GetComponent<LayoutElement>();
            if (allSize != null)
            {
                allSize.flexibleWidth = 1f;
            }
            Button noneButton = CreateButton(allRow.transform, "ALL OFF", 20,
                sellColor, delegate { onSetAll(false); });
            AddFixedSize(noneButton.gameObject, 0f, 56f);
            LayoutElement noneSize = noneButton.GetComponent<LayoutElement>();
            if (noneSize != null)
            {
                noneSize.flexibleWidth = 1f;
            }
        }

        private void OnChristmasToggle(ChristmasDecoration decoration)
        {
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            string key = featuredMod != null
                ? ChristmasStore.KeyForMod(featuredMod.Id)
                : ChristmasStore.KeyFor(featuredId);
            ChristmasDecoration next = ChristmasStore.Toggle(key, decoration);
            ApplySeasonalToFeatured();
            ShowMessage(ChristmasStore.Name(decoration)
                + ((next & decoration) != 0 ? " on." : " off."));
            RefreshTabPreservingScroll();
        }

        private void OnChristmasSetAll(bool allOn)
        {
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            string key = featuredMod != null
                ? ChristmasStore.KeyForMod(featuredMod.Id)
                : ChristmasStore.KeyFor(featuredId);
            ChristmasStore.Set(key, allOn
                ? ChristmasDecoration.All : ChristmasDecoration.None);
            ApplySeasonalToFeatured();
            ShowMessage(allOn
                ? "All Christmas decorations on."
                : "All Christmas decorations off.");
            RefreshTabPreservingScroll();
        }

        private void OnHalloweenToggle(HalloweenDecoration decoration)
        {
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            string key = featuredMod != null
                ? HalloweenStore.KeyForMod(featuredMod.Id)
                : HalloweenStore.KeyFor(featuredId);
            HalloweenDecoration next = HalloweenStore.Toggle(key, decoration);
            ApplySeasonalToFeatured();
            ShowMessage(HalloweenStore.Name(decoration)
                + ((next & decoration) != 0 ? " on." : " off."));
            RefreshTabPreservingScroll();
        }

        private void OnHalloweenSetAll(bool allOn)
        {
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            string key = featuredMod != null
                ? HalloweenStore.KeyForMod(featuredMod.Id)
                : HalloweenStore.KeyFor(featuredId);
            HalloweenStore.Set(key, allOn
                ? HalloweenDecoration.All : HalloweenDecoration.None);
            ApplySeasonalToFeatured();
            ShowMessage(allOn
                ? "All Halloween decorations on."
                : "All Halloween decorations off.");
            RefreshTabPreservingScroll();
        }

        // Re-composites both seasons' saved sets as texture on
        // whatever the hangar is featuring right now: the preview
        // build while previewing, else the live equipped vehicle
        // (which keeps them into the world; SpawnPlayerVehicle
        // re-applies on every spawn). Texture-only: the silhouette
        // never changes, so no re-framing is needed.
        private void ApplySeasonalToFeatured()
        {
            VehicleId featuredId;
            ModVehicleDef featuredMod;
            SelectedVehicle(out featuredId, out featuredMod);
            string suffix = featuredMod != null
                ? SeasonalKeys.SuffixForMod(featuredMod.Id)
                : SeasonalKeys.SuffixFor(featuredId);
            GameObject target = null;
            if (hangarView != null && hangarView.IsPreviewing)
            {
                target = hangarView.PreviewRoot;
            }
            GameManager gameManager = GameManager.Instance;
            if (target == null && gameManager != null
                && gameManager.PlayerVehicle != null)
            {
                target = gameManager.PlayerVehicle.gameObject;
            }
            if (target != null)
            {
                SeasonalDecorations.ApplySaved(target, suffix);
            }
        }

        // 2026-12-08 (build #261 — hangar lounges, Jesse): the
        // LOUNGE tab. The panel itself is built by LoungeUI (the
        // agent row, agent detail, offer list, voice triggers);
        // this method only clears the content, hands the panel
        // over, and starts the lounge ambience loop. Leaving the
        // tab stops the ambience (ShowTab) and closing the garage
        // stops it too (CloseGarage).
        private void ShowLoungeTab()
        {
            ClearContent();
            AudioManager.PlayLoungeAmbience();
            LoungeUI.BuildPanel(contentRoot, currentTown, this);
        }

        // 2026-12-08 (build #262 — wingmen store, Jesse):
        // WINGMEN tab. Hire a squad of 3–100 wingmen (squad-uniform:
        // one race + one ship per purchase), see the owned roster,
        // dismiss wingmen, and respawn dead ones for the settled
        // 2,500 cr fee (paid immediately, the wingman rejoins the
        // formation right away — WingmanManager.RespawnWingman).
        // Prices, eligibility and the roster live in WingmanStore
        // (Worker A); the live squad lives in WingmanManager
        // (Worker C). This tab only presents them and calls them —
        // it never deducts credits itself (WingmanStore.BuyWingmen
        // owns the credits check + the save, like every other
        // garage buy path). Present in every hangar (the tab row
        // is built once for the garage, and every town opens the
        // same garage — the every-world rule).
        private void ShowWingmenTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }

            int owned = WingmanStore.OwnedCount;
            int headroom = WingmanStore.Headroom;
            int fee = WingmanStore.HireFeePerWingman;
            int maxQty = Mathf.Max(0, headroom);
            wingmanBuyQty = Mathf.Clamp(wingmanBuyQty, 3, Mathf.Max(3, maxQty));

            if (categoryPageIndex == 0 || categoryPageIndex == 2)
            {
            AddInfoRow("Wingmen for hire — " + fee + " cr each. You own " + owned
                + " / 100. A purchase hires one squad of 3–100 wingmen; every wingman in the squad flies the ship picked on the Ship page.");
            if (headroom < 3)
            {
                AddInfoRow("Only " + headroom + " roster slot" + (headroom == 1 ? "" : "s")
                    + " left — a squad needs at least 3 free slots. Dismiss a wingman on Your Wingmen to hire more.");
            }

            }
            if (categoryPageIndex == 0)
            {
            // Race picker — "All" first, then all 12 species
            // (WingmanStore.WingmanRaces). One tap row per race,
            // trading-tab pattern: the whole row is the button, the
            // picked race is highlighted. "All" (build #289, Jesse)
            // offers every flyable ship in the game instead of one
            // race's eligible ships.
            AddInfoRow("RACE — tap to pick (All + all 12 species):");
            GameObject allRowGO = AddRow(56f);
            Button allRowButton = allRowGO.AddComponent<Button>();
            allRowButton.colors = ButtonColorBlock(rowColor);
            allRowButton.onClick.AddListener(delegate { OnWingmanRaceAllPicked(); });
            Image allRowImage = allRowGO.GetComponent<Image>();
            if (allRowImage != null && wingmanRaceAll)
            {
                allRowImage.color = rowSelectedColor;
            }
            Text allInfo = CreateText(allRowGO.transform, "All", 20,
                wingmanRaceAll ? selectedTextColor : textColor,
                TextAnchor.MiddleLeft);
            LayoutElement allInfoSize = allInfo.gameObject.AddComponent<LayoutElement>();
            allInfoSize.flexibleWidth = 1f;
            List<SpeciesId> races = WingmanStore.WingmanRaces;
            if (races != null)
            {
                foreach (SpeciesId race in races)
                {
                    SpeciesId rowRace = race;
                    GameObject rowGO = AddRow(56f);
                    Button rowButton = rowGO.AddComponent<Button>();
                    rowButton.colors = ButtonColorBlock(rowColor);
                    rowButton.onClick.AddListener(delegate { OnWingmanRacePicked(rowRace); });
                    Image rowImage = rowGO.GetComponent<Image>();
                    if (rowImage != null && !wingmanRaceAll && rowRace == wingmanSelectedRace)
                    {
                        rowImage.color = rowSelectedColor;
                    }
                    Text info = CreateText(rowGO.transform, FactionData.SpeciesName(rowRace), 20,
                        !wingmanRaceAll && rowRace == wingmanSelectedRace
                            ? selectedTextColor : textColor,
                        TextAnchor.MiddleLeft);
                    LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
                    infoSize.flexibleWidth = 1f;
                }
            }

            }
            // Ship picker — the selected race's eligible ships
            // (WingmanStore.EligibleShipsForRace), or every flyable
            // ship in the game when "All" is picked
            // (WingmanStore.AllShips). The picked ship is
            // re-validated here: a race change (or a stale pick) falls
            // back to the list's first ship.
            List<VehicleId> ships = wingmanRaceAll
                ? WingmanStore.AllShips
                : WingmanStore.EligibleShipsForRace(wingmanSelectedRace);
            if (ships == null)
            {
                ships = new List<VehicleId>();
            }
            if (ships.Count > 0 && !ships.Contains(wingmanSelectedShip))
            {
                wingmanSelectedShip = ships[0];
            }
            if (categoryPageIndex == 1)
            {
            // Build #360 (Jesse): Owned / For Sale on the ship
            // picker — Owned narrows to ships in your fleet;
            // For Sale is every eligible ship (wingmen are hired
            // per head, the ship itself is not bought here).
            int ownedShips = 0;
            foreach (VehicleId ship in ships)
            {
                if (IsOwned(ship)) ownedShips++;
            }
            AddBuyableOwnershipCompactFilterRow(wingmanShipOwnershipFilter,
                ships.Count, ownedShips, ships.Count,
                delegate (VehicleOrigin.OwnershipFilter filter)
                {
                    wingmanShipOwnershipFilter = filter;
                    RefreshTab();
                });
            AddInfoRow(wingmanRaceAll
                ? "SHIP — tap to pick (any ship in the game):"
                : "SHIP — tap to pick (the race's eligible ships):");
            int shownShips = 0;
            foreach (VehicleId ship in ships)
            {
                if (!PassesBuyableOwnership(IsOwned(ship),
                        wingmanShipOwnershipFilter))
                {
                    continue;
                }
                shownShips++;
                VehicleId rowShip = ship;
                GameObject rowGO = AddRow(56f);
                Button rowButton = rowGO.AddComponent<Button>();
                rowButton.colors = ButtonColorBlock(rowColor);
                rowButton.onClick.AddListener(delegate
                {
                    wingmanSelectedShip = rowShip;
                    RefreshTabPreservingScroll();
                });
                Image rowImage = rowGO.GetComponent<Image>();
                if (rowImage != null && rowShip == wingmanSelectedShip)
                {
                    rowImage.color = rowSelectedColor;
                }
                Text info = CreateText(rowGO.transform, VehicleData.Get(rowShip).DisplayName, 20,
                    rowShip == wingmanSelectedShip
                        ? selectedTextColor : textColor,
                    TextAnchor.MiddleLeft);
                LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
            }
            if (ships.Count == 0)
            {
                AddInfoRow("No eligible ship for this race — pick another race.");
            }
            else if (shownShips == 0)
            {
                AddInfoRow("No owned ship is eligible for this race — tap All or For Sale to see every eligible ship.");
            }

            // Ship eligibility, in the player's words (GoF2 rules,
            // relaxed where a ban would empty a race — design §3.2):
            // Grey wingmen fly the Vol Noor (Gof2VolNoor), the Grey
            // race's only ship; Leonid wingmen fly the Draaken;
            // Vossk wingmen fly Vossk ships; the shipless races fly
            // Pirate ships, the GoF2 fallback for races with no ship
            // of their own.
            AddInfoRow("Grey wingmen fly the Vol Noor (Gof2VolNoor); Leonid wingmen fly the Draaken; Vossk wingmen fly Vossk ships.");
            AddInfoRow("Octopod, Bobolian, Ceti, Occular, Old Ones and Cyborgs wingmen fly Pirate ships (GoF2 fallback).");
            }
            if (categoryPageIndex == 2)
            {
            AddInfoRow("Selected race: " + (wingmanRaceAll ? "All" : FactionData.SpeciesName(wingmanSelectedRace))
                + " · Ship: " + VehicleData.Get(wingmanSelectedShip).DisplayName);
            // Quantity stepper 3–100, clamped to the remaining
            // headroom (100 − owned). Same − / + pattern as the
            // filter-row toggles; 10 px gaps from the row layout.
            GameObject qtyRowGO = AddRow(76f);
            Text qtyLabel = CreateText(qtyRowGO.transform, "Squad size:", 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement qtyLabelSize = qtyLabel.gameObject.AddComponent<LayoutElement>();
            qtyLabelSize.flexibleWidth = 1f;
            Button minusButton = CreateButton(qtyRowGO.transform, "-", 24, buttonNormal, delegate
            {
                wingmanBuyQty = Mathf.Max(3, wingmanBuyQty - 1);
                RefreshTabPreservingScroll();
            });
            AddFixedSize(minusButton.gameObject, 64f, 64f);
            minusButton.interactable = wingmanBuyQty > 3;
            Text qtyText = CreateText(qtyRowGO.transform, wingmanBuyQty.ToString(), 24, textColor, TextAnchor.MiddleCenter);
            AddFixedSize(qtyText.gameObject, 80f, 64f);
            Button plusButton = CreateButton(qtyRowGO.transform, "+", 24, buttonNormal, delegate
            {
                wingmanBuyQty = Mathf.Min(Mathf.Max(3, maxQty), wingmanBuyQty + 1);
                RefreshTabPreservingScroll();
            });
            AddFixedSize(plusButton.gameObject, 64f, 64f);
            plusButton.interactable = maxQty >= 3 && wingmanBuyQty < maxQty;

            // Total price + BUY. The price comes from the store
            // (WingmanStore.TotalPrice); the buy goes through the
            // store too (WingmanStore.BuyWingmen) — the credits
            // check here only gates the button, like every other
            // garage buy row.
            long total = WingmanStore.TotalPrice(wingmanBuyQty);
            GameObject buyRowGO = AddRow(76f);
            Text totalText = CreateText(buyRowGO.transform, "Total: " + total + " cr (" + wingmanBuyQty + " × " + fee + " cr)", 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement totalSize = totalText.gameObject.AddComponent<LayoutElement>();
            totalSize.flexibleWidth = 1f;
            Button buyButton = CreateButton(buyRowGO.transform, "BUY", 22, buyColor, OnWingmanBuyClicked);
            AddFixedSize(buyButton.gameObject, 200f, 64f);
            buyButton.interactable = headroom >= 3 && wingmanBuyQty >= 3 && wingmanBuyQty <= headroom
                && ships.Count > 0 && WingmanStore.CanBuy(wingmanBuyQty)
                && gameManager.Credits >= total;
            }
            if (categoryPageIndex == 3)
            {
            // Owned roster — one row per wingman: race, ship, name,
            // alive/dead state, plus DISMISS (free, no refund) and,
            // for dead wingmen only, RESPAWN for the 2,500 cr fee.
            List<WingmanSaveData> roster = ReadWingmanRoster();
            AddInfoRow("YOUR WINGMEN — " + roster.Count + " / 100");
            if (roster.Count == 0)
            {
                AddInfoRow("No wingmen hired yet. Pick a race and a ship, set the squad size, and tap BUY.");
            }
            for (int i = 0; i < roster.Count; i++)
            {
                WingmanSaveData wingman = roster[i];
                int index = i;
                string name = string.IsNullOrEmpty(wingman.name) ? "Wingman " + (i + 1) : wingman.name;
                string state = wingman.alive ? "ALIVE" : "DEAD";
                string label = name + " — " + FactionData.SpeciesName(wingman.race)
                    + " — " + VehicleData.Get(wingman.shipId).DisplayName + " — " + state;
                GameObject rowGO = AddRow(76f);
                Text info = CreateText(rowGO.transform, label, 18, wingman.alive ? textColor : mutedColor, TextAnchor.MiddleLeft);
                LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
                if (!wingman.alive)
                {
                    // Respawn — 2,500 cr, paid immediately on payment,
                    // the wingman rejoins the formation right away
                    // (the settled rule, design §4.6).
                    Button respawnButton = CreateButton(rowGO.transform, "RESPAWN — " + WingmanStore.RespawnFee + " cr", 18, buyColor, delegate { OnWingmanRespawnClicked(index); });
                    AddFixedSize(respawnButton.gameObject, 230f, 56f);
                    respawnButton.interactable = gameManager.Credits >= WingmanStore.RespawnFee;
                }
                Button dismissButton = CreateButton(rowGO.transform, "DISMISS", 18, buttonNormal, delegate { OnWingmanDismissClicked(index); });
                AddFixedSize(dismissButton.gameObject, 130f, 56f);
            }
            }
        }

        // 2026-12-08 (build #262): the owned-wingman roster for
        // this tab. The live roster is the save list
        // (SaveData.ownedWingmen) — GameManager.BuildSaveData
        // assembles it from WingmanStore on every call (the same
        // path a save writes), so reading it here always shows the
        // current roster, including purchases made this visit.
        // Worker A wires ownedWingmen into BuildSaveData; until
        // then this reads an empty list, never a stale one.
        private List<WingmanSaveData> ReadWingmanRoster()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return new List<WingmanSaveData>();
            }
            SaveData data = gameManager.BuildSaveData();
            if (data == null || data.ownedWingmen == null)
            {
                return new List<WingmanSaveData>();
            }
            return data.ownedWingmen;
        }

        private void OnWingmanRacePicked(SpeciesId race)
        {
            wingmanRaceAll = false;
            wingmanSelectedRace = race;
            // A new race means a new ship list — the old pick may
            // not be eligible here, so fall back to the race's
            // first eligible ship (ShowWingmenTab re-validates too).
            List<VehicleId> ships = WingmanStore.EligibleShipsForRace(race);
            if (ships != null && ships.Count > 0 && !ships.Contains(wingmanSelectedShip))
            {
                wingmanSelectedShip = ships[0];
            }
            RefreshTabPreservingScroll();
        }

        // 2026-12-08 (build #289, Jesse — "All" race for wingmen):
        // the ship list becomes every flyable ship in the game. The
        // picked ship is always in the All list (it contains every
        // roster ship), so no fallback is needed; ShowWingmenTab
        // re-validates too.
        private void OnWingmanRaceAllPicked()
        {
            wingmanRaceAll = true;
            RefreshTabPreservingScroll();
        }

        // 2026-12-08 (build #262): squad-uniform purchase — every
        // wingman in this purchase gets the same race + ship (the
        // design's per-wingman pick, §3.3, is not built: up to 100
        // race+ship pickers do not fit this tab's row patterns).
        // The picks list is built by repeating the one pick.
        private void OnWingmanBuyClicked()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            int qty = wingmanBuyQty;
            int ownedBefore = WingmanStore.OwnedCount;
            // 2026-12-08 (build #289 — "All" race): an "All" pick
            // stores the ship's own race (WingmanStore.RaceForShip)
            // — the stored race is display + naming only, and it
            // must stay a valid SpeciesId. Per-race picks store the
            // picked race, exactly as before.
            SpeciesId buyRace = wingmanRaceAll
                ? WingmanStore.RaceForShip(wingmanSelectedShip)
                : wingmanSelectedRace;
            List<(SpeciesId race, VehicleId ship)> picks = new List<(SpeciesId race, VehicleId ship)>();
            for (int i = 0; i < qty; i++)
            {
                picks.Add((buyRace, wingmanSelectedShip));
            }
            WingmanStore.BuyWingmen(qty, picks);
            int hired = WingmanStore.OwnedCount - ownedBefore;
            if (hired > 0)
            {
                ShowMessage("Hired " + hired + " " + FactionData.SpeciesName(buyRace)
                    + " wingmen flying the " + VehicleData.Get(wingmanSelectedShip).DisplayName + ".");
            }
            else
            {
                ShowMessage("Could not hire wingmen — check credits and free roster slots.");
            }
            RefreshTabPreservingScroll();
        }

        // 2026-12-08 (build #262): dismiss a wingman — free, no
        // refund (the design's proposal, §2.2). Frees a roster slot.
        private void OnWingmanDismissClicked(int rosterIndex)
        {
            WingmanStore.DismissWingman(rosterIndex);
            ShowMessage("Wingman dismissed (no refund).");
            RefreshTabPreservingScroll();
        }

        // 2026-12-08 (build #262): respawn a dead wingman for the
        // settled 2,500 cr fee — paid immediately on payment, the
        // wingman rejoins the formation right away (design §4.6).
        // WingmanManager.RespawnWingman charges + respawns; a false
        // return means it could not (credits or a stale index).
        private void OnWingmanRespawnClicked(int rosterIndex)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            if (WingmanManager.RespawnWingman(rosterIndex))
            {
                ShowMessage("Wingman respawned for " + WingmanStore.RespawnFee + " cr — back in formation.");
            }
            else
            {
                ShowMessage("Could not respawn that wingman — check credits.");
            }
            RefreshTabPreservingScroll();
        }

        private void AddPaintSlotRow(string label, int slot, Color color)
        {
            GameObject row = AddRow(64f);
            string rowLabel = slot == paintSelectedSlot ? "\u25B6 " + label : label;
            Text slotText = CreateText(row.transform, rowLabel, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement slotSize = slotText.GetComponent<LayoutElement>();
            if (slotSize == null)
            {
                slotSize = slotText.gameObject.AddComponent<LayoutElement>();
            }
            slotSize.flexibleWidth = 1f;
            int slotCopy = slot;
            Button swatch = CreateButton(row.transform, "", 20, color, delegate
            {
                paintSelectedSlot = slotCopy;
                RefreshTabPreservingScroll();
            });
            AddFixedSize(swatch.gameObject, 120f, 56f);
        }

        // Colour the wheel starts on: the selected SC region's
        // current colour, else the recolour target (white when
        // unpainted) — so opening the wheel never jumps the paint.
        private Color CurrentPaintColor()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return Color.white;
            }
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            PaintSave saved = VehiclePaintStore.Get(key);
            if (VehiclePaint.IsSpaceCommanderCurrent())
            {
                if (saved != null && saved.mode == 0)
                {
                    return paintSelectedSlot == 0 ? new Color(saved.r0, saved.g0, saved.b0)
                        : paintSelectedSlot == 1 ? new Color(saved.r1, saved.g1, saved.b1)
                        : new Color(saved.r2, saved.g2, saved.b2);
                }
                Color hull;
                Color accent;
                Color panels;
                if (VehiclePaint.TryGetCurrentScColors(gameManager.PlayerVehicle.gameObject, out hull, out accent, out panels))
                {
                    return paintSelectedSlot == 0 ? hull : paintSelectedSlot == 1 ? accent : panels;
                }
                return paintSelectedSlot == 0 ? VehiclePaint.DefaultHull
                    : paintSelectedSlot == 1 ? VehiclePaint.DefaultAccent
                    : VehiclePaint.DefaultPanels;
            }
            if (saved != null && saved.mode == 1)
            {
                return new Color(saved.hueR, saved.hueG, saved.hueB);
            }
            if (saved != null && saved.mode == 0)
            {
                return new Color(saved.r0, saved.g0, saved.b0);
            }
            return Color.white;
        }

        private void OpenColorWheel()
        {
            if (GameManager.Instance == null || GameManager.Instance.PlayerVehicle == null || garageCanvas == null)
            {
                return;
            }
            ColorWheelPicker.Show(garageCanvas.transform, CurrentPaintColor(), delegate (Color picked)
            {
                OnPaintPaletteColor(picked, "custom colour", true);
            });
        }

        private void OnPaintPaletteColor(Color color, string colorName, bool preserveStrength = false)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return;
            }
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            PaintSave paint = VehiclePaintStore.Get(key);
            if (VehiclePaint.IsSpaceCommanderCurrent())
            {
                if (paint == null || paint.mode != 0)
                {
                    Color hull;
                    Color accent;
                    Color panels;
                    // Build #397: sample the undecorated texture —
                    // seasonal motifs must not become the paint.
                    SeasonalDecorations.BeforeExternalRepaint(
                        gameManager.PlayerVehicle.gameObject);
                    bool sampled = VehiclePaint.TryGetCurrentScColors(
                        gameManager.PlayerVehicle.gameObject,
                        out hull, out accent, out panels);
                    SeasonalDecorations.AfterExternalRepaint(
                        gameManager.PlayerVehicle.gameObject);
                    if (!sampled)
                    {
                        hull = VehiclePaint.DefaultHull;
                        accent = VehiclePaint.DefaultAccent;
                        panels = VehiclePaint.DefaultPanels;
                    }
                    paint = new PaintSave();
                    paint.mode = 0;
                    paint.r0 = hull.r;
                    paint.g0 = hull.g;
                    paint.b0 = hull.b;
                    paint.r1 = accent.r;
                    paint.g1 = accent.g;
                    paint.b1 = accent.b;
                    paint.r2 = panels.r;
                    paint.g2 = panels.g;
                    paint.b2 = panels.b;
                }
                if (paintSelectedSlot == 0)
                {
                    paint.r0 = color.r;
                    paint.g0 = color.g;
                    paint.b0 = color.b;
                }
                else if (paintSelectedSlot == 1)
                {
                    paint.r1 = color.r;
                    paint.g1 = color.g;
                    paint.b1 = color.b;
                }
                else
                {
                    paint.r2 = color.r;
                    paint.g2 = color.g;
                    paint.b2 = color.b;
                }
                VehiclePaintStore.Set(key, paint);
                VehiclePaint.ApplyPaint(gameManager.PlayerVehicle.gameObject, paint);
                ShowMessage("Painted the " + (paintSelectedSlot == 0 ? "hull" : paintSelectedSlot == 1 ? "accent" : "panels") + " " + colorName.ToLowerInvariant() + ".");
            }
            else
            {
                // A palette tap is a full-strength repaint; the
                // strength buttons dial it back afterwards. A wheel
                // APPLY keeps the strength already set — the wheel
                // is a colour picker, not a strength reset.
                float keepStrength = (preserveStrength && paint != null && paint.mode == 1)
                    ? paint.strength : 1f;
                if (paint == null || paint.mode != 1)
                {
                    paint = new PaintSave();
                    paint.mode = 1;
                }
                paint.hueR = color.r;
                paint.hueG = color.g;
                paint.hueB = color.b;
                paint.strength = keepStrength;
                VehiclePaintStore.Set(key, paint);
                VehiclePaint.ApplyPaint(gameManager.PlayerVehicle.gameObject, paint);
                ShowMessage("Repainted " + colorName.ToLowerInvariant() + ".");
            }
            RefreshTabPreservingScroll();
        }

        private void OnPaintStrength(float strength)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return;
            }
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            PaintSave paint = VehiclePaintStore.Get(key);
            if (paint == null || paint.mode != 1)
            {
                ShowMessage("Tap a colour first, then set the strength.");
                return;
            }
            paint.strength = Mathf.Clamp01(strength);
            VehiclePaintStore.Set(key, paint);
            VehiclePaint.ApplyPaint(gameManager.PlayerVehicle.gameObject, paint);
            ShowMessage("Paint strength " + Mathf.RoundToInt(paint.strength * 100f) + "%.");
            RefreshTabPreservingScroll();
        }

        /// <summary>Tap a paint save slot (2026-12-01, Jesse: 10
        /// slots per ship). Tapping a filled slot loads it as the
        /// active paint immediately; tapping an empty slot just
        /// selects it (SAVE TO SLOT fills it).</summary>
        private void OnPaintSlotTapped(int slot)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return;
            }
            paintSelectedSaveSlot = Mathf.Clamp(slot, 0, VehiclePaintStore.SlotCount - 1);
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            PaintSave slotPaint = VehiclePaintStore.GetSlot(key, paintSelectedSaveSlot);
            if (slotPaint == null)
            {
                ShowMessage("Slot " + (paintSelectedSaveSlot + 1) + " is empty — paint the ship, then tap SAVE TO SLOT " + (paintSelectedSaveSlot + 1) + ".");
                RefreshTabPreservingScroll();
                return;
            }
            // Loading a slot makes it the active paint: store a copy,
            // so later tweaks never mutate the saved slot.
            PaintSave active = slotPaint.Clone();
            VehiclePaintStore.Set(key, active);
            VehiclePaint.ApplyPaint(gameManager.PlayerVehicle.gameObject, active);
            ShowMessage("Loaded paint from slot " + (paintSelectedSaveSlot + 1) + ".");
            RefreshTabPreservingScroll();
        }

        /// <summary>SAVE TO SLOT (2026-12-01, Jesse): stores the
        /// current paint into the selected slot. Overwriting a filled
        /// slot is the user's explicit save. Stores a copy, so later
        /// tweaks never mutate the saved slot.</summary>
        private void OnPaintSaveToSlot()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return;
            }
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            PaintSave active = VehiclePaintStore.Get(key);
            if (active == null)
            {
                ShowMessage("Paint the ship first, then save the paint into a slot.");
                return;
            }
            bool wasFilled = VehiclePaintStore.IsSlotFilled(key, paintSelectedSaveSlot);
            VehiclePaintStore.SetSlot(key, paintSelectedSaveSlot, active);
            ShowMessage(wasFilled
                ? "Saved over slot " + (paintSelectedSaveSlot + 1) + "."
                : "Saved paint to slot " + (paintSelectedSaveSlot + 1) + ".");
            RefreshTabPreservingScroll();
        }

        private void OnPaintReset()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            string key = VehiclePaintStore.KeyForCurrentVehicle();
            if (!VehiclePaintStore.Clear(key))
            {
                ShowMessage("Already the default paint.");
                return;
            }
            // Respawning rebuilds the vehicle with the staged default
            // materials — the runtime paint clones and textures go
            // with the old build. The saved slots are NOT touched, so
            // a saved paint can be reloaded afterwards. A mod vehicle
            // respawns as the mod (2026-12-01 verification: the old
            // SetCurrentVehicle call cleared the mod selection and
            // respawned the built-in fallback instead).
            if (!string.IsNullOrEmpty(ModManager.SelectedModId))
            {
                gameManager.SetCurrentModVehicle(ModManager.SelectedModId);
            }
            else
            {
                gameManager.SetCurrentVehicle(gameManager.CurrentVehicle);
            }
            ShowMessage("Paint reset to default.");
            RefreshTabPreservingScroll();
        }

        private void ShowEquipmentTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            AddRowColourLegend();
            AddSlotEnvironmentRows(key);
            AddEquipmentOwnershipCompactFilterRow();
            AddItemOriginCompactFilterRow();
            AddPurchaseQuantityRow();
            List<string> fitted = EquipmentLoadoutStore.FittedIds(key, selectedSlotEnv);
            // 2026-12-02 (Jesse, build #33): a subcategory filter
            // shows only its own rows — the info rows and the fitted
            // block belong to the All view. FITTED shows only the
            // fitted rows; a category shows only that category (its
            // single header still fires from the loop below).
            if (!selectedEquipmentCategory.HasValue)
            {
                AddInfoRow(GarageStock.DescribeItems(currentTown));
                AddInfoRow("Equipment for " + gameManager.EffectiveVehicleData().DisplayName
                    + " · " + SlotEnvironments.Label(selectedSlotEnv)
                    + " fitted " + fitted.Count + " / "
                    + VehicleSlots.ForKey(key, selectedSlotEnv).Equipment
                    + " slots. Buying fits at once; overflow goes to cargo. "
                    + "Copies can be sold for the full buy price.");
                // Build #444 (Jesse): UNEQUIP ALL EQUIPMENT,
                // all sets (weapons stay fitted).
                int equipAllCount = EquipmentLoadoutStore
                    .FittedCountAllSets(key);
                AddUnequipAllRow("equipment|" + key,
                    "UNEQUIP ALL EQUIPMENT",
                    "Unequip all equipment in the Space, "
                    + "Ground and Underwater sets ("
                    + equipAllCount + " fitted). Weapons "
                    + "stay fitted.",
                    equipAllCount,
                    delegate
                    {
                        UnequipAllCategory(key, null, true,
                            "equipment");
                    });
                AddAutoEquipHighestTierRow(
                    "AUTO EQUIP HIGHEST TIER",
                    "Fit the highest-tier owned equipment "
                    + "in cargo, one best item per category "
                    + "— every Space/Ground/Sky/Underwater "
                    + "set. Lower-tier fitted items swap "
                    + "back to cargo.",
                    delegate
                    {
                        AutoEquipHighestTier(key,
                            false, true);
                    });
                if (fitted.Count == 0)
                {
                    AddInfoRow("Nothing fitted.");
                }
                for (int i = 0; i < fitted.Count; i++)
                {
                    EquipmentDef def = EquipmentCatalogue.Find(fitted[i]);
                    if (def != null && (!selectedEquipmentPurpose.HasValue
                        || ItemPurposes.ForEquipment(def)
                            == selectedEquipmentPurpose.Value))
                    {
                        AddFittedEquipmentRow(key, def);
                    }
                }
                if (equipmentFittedOnly)
                {
                    return;
                }
            }

            // Build #416: catalogue grouped by purpose, then
            // category (headers read "SPACE · Shield" etc.).
            List<EquipmentDef> shownEquipment = new List<EquipmentDef>();
            int catalogueRows = 0;
            for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
            {
                EquipmentDef def = EquipmentCatalogue.All[i];
                // 2026-11-30 (Jesse): origin filter — a filtered-out
                // item leaves no row and no category header (the header
                // below only fires for the first SHOWN item of a
                // category, so a category with no shown items vanishes).
                if (!ItemOrigin.Passes(equipmentFilter, ItemOrigin.ForEquipment(def))
                    || !GarageStock.IsEquipmentStocked(def, currentTown, EquipmentLoadoutStore.OwnedCount(def.Id) > 0))
                {
                    continue;
                }
                // 2026-12-02 (Jesse, build #33): subcategory filter.
                if (selectedEquipmentCategory.HasValue && def.Category != selectedEquipmentCategory.Value)
                {
                    continue;
                }
                if (selectedEquipmentPurpose.HasValue
                    && ItemPurposes.ForEquipment(def)
                        != selectedEquipmentPurpose.Value)
                {
                    continue;
                }
                // Build #360 (Jesse): Owned / For Sale filter —
                // Owned is fitted + in cargo (OwnedCount).
                if (!PassesBuyableOwnership(
                        EquipmentLoadoutStore.OwnedCount(def.Id) > 0,
                        equipmentOwnershipFilter))
                {
                    continue;
                }
                shownEquipment.Add(def);
            }
            shownEquipment.Sort(delegate (EquipmentDef a, EquipmentDef b)
            {
                int byPurpose = ((int)ItemPurposes.ForEquipment(a))
                    .CompareTo((int)ItemPurposes.ForEquipment(b));
                if (byPurpose != 0) return byPurpose;
                int byCategory = ((int)a.Category).CompareTo((int)b.Category);
                if (byCategory != 0) return byCategory;
                return string.CompareOrdinal(a.Id, b.Id);
            });
            string lastHeader = null;
            for (int i = 0; i < shownEquipment.Count; i++)
            {
                EquipmentDef def = shownEquipment[i];
                string header = "— "
                    + ItemPurposes.Label(ItemPurposes.ForEquipment(def))
                        .ToUpperInvariant()
                    + " · " + EquipmentCategoryLabel(def.Category) + " —";
                if (header != lastHeader)
                {
                    lastHeader = header;
                    AddInfoRow(header);
                }
                AddEquipmentCatalogueRow(def, key, gameManager);
                catalogueRows++;
            }
            if (catalogueRows == 0)
            {
                AddInfoRow(equipmentOwnershipFilter == VehicleOrigin.OwnershipFilter.Owned
                    ? "No owned equipment in this category yet — buy a copy under All or For Sale."
                    : "No equipment matches the current filter.");
            }
        }

        private void AddFittedEquipmentRow(string key, EquipmentDef def)
        {
            AddFittedEquipmentRow(key, def, selectedSlotEnv);
        }

        private void AddFittedEquipmentRow(string key,
            EquipmentDef def, SlotEnvironment env)
        {
            // 2026-11-30 (Jesse): origin tag on the fitted row too
            // (ItemOrigin.cs — same tag as the catalogue row).
            string stats = "[EQUIPPED] " + def.Name + "  ·  " + ItemOrigin.ForEquipment(def) + "  ·  " + ItemPurposes.EquipmentLabel(def)
                + ": " + EquipmentEffectSummary(def)
                + "\n" + def.Notes
                + "\nEQUIPPED in the " + SlotEnvironments.Label(env) + " set · Owned ×" + EquipmentLoadoutStore.OwnedCount(def.Id);
            GameObject rowGO = AddRow(120f);
            ApplyRowColour(rowGO,
                FittedEquipmentRowColour(def, env));
            ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForEquipment(def.Id));
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            MakeRowSelectable(info, "equipment|" + def.Id);
            EquipmentDef unequipDef = def;
            Button unequipButton = CreateButton(rowGO.transform, "UNEQUIP", 22, sellColor,
                delegate { UnequipEquipment(key, unequipDef.Id, env); });
            AddFixedSize(unequipButton.gameObject, 170f, 64f);
        }

        /// <summary>2026-12-07 (Jesse, build #238): the catalogue
        /// row's stats text for an equipment item — name, origin,
        /// effect, notes, and Owned / FITTED counts or the price.
        /// Factored out of AddEquipmentCatalogueRow so the hold
        /// repeat can refresh the row live (UpdateEquipmentRowLive)
        /// with the exact same text the rebuild would produce.
        /// Behaviour identical to the inline version it replaces.</summary>
        private string EquipmentRowStats(EquipmentDef def, string key)
        {
            // Build #236: ownership is a COUNT — the row shows
            // "Owned ×N" and BUY stays live while the player can
            // afford another copy (hold keeps buying). fittedCount
            // is how many copies of this id are fitted on this
            // vehicle (the same equipment may sit in more than
            // one slot).
            int ownedCount = EquipmentLoadoutStore.OwnedCount(def.Id);
            bool owned = ownedCount > 0;
            // Build #445 (Jesse): equipped in ANY set of this
            // vehicle, or on another owned vehicle.
            int unequipped = owned ? UnequippedEquipmentCount(def) : 0;
            string equippedSets = EquipmentEquippedSets(def, key);
            bool equipped = equippedSets.Length > 0
                || unequipped < ownedCount;
            // 2026-11-30 (Jesse): origin tag on the name line — the
            // game the equipment data came from (ItemOrigin.cs: gof2_ /
            // gof1_ / deep_ id prefix).
            string stats = StoreStatusBadge(equipped, owned) + def.Name + "  ·  " + ItemOrigin.ForEquipment(def) + "  ·  " + ItemPurposes.EquipmentLabel(def)
                + ": " + EquipmentEffectSummary(def);
            if (!string.IsNullOrEmpty(def.Notes))
            {
                stats += "\n" + def.Notes;
            }
            if (owned)
            {
                // Build #437 (Jesse): the unequipped count is
                // what SELL can take — owned minus fitted on
                // every owned vehicle (the storage spare rule).
                stats += equipped
                    ? (equippedSets.Length > 0
                        ? "\nEQUIPPED on this vehicle: " + equippedSets
                        : "\nEQUIPPED on another vehicle ×" + (ownedCount - unequipped))
                    : "\nOWNED — not equipped";
                stats += " · Owned ×" + ownedCount
                    + " · unequipped ×" + unequipped
                    + " · Price: " + def.Price + " cr";
            }
            else
            {
                stats += "\nPrice: " + def.Price + " cr";
            }
            return stats;
        }

        /// <summary>2026-12-07 (Jesse, build #238): the FIT gate
        /// for equipment — live while the item is owned AND the
        /// 20-slot cap allows another copy (a same-category
        /// replacement is always allowed — see
        /// EquipmentLoadoutStore.CanFit; the same id may be fitted
        /// again into another slot). The owned gate matters: the
        /// button is drawn on unowned rows too, and fitting must
        /// never hand out an item that was never bought. Factored
        /// out of AddEquipmentCatalogueRow so the hold repeat can
        /// refresh it live with the exact same gate.</summary>
        // Build #467 (Jesse): equipment buy/FIT try sets in
        // the same order weapons do — selected set first,
        // then the item's purpose set, then the rest — so a
        // bought Sky/Ground/Space/Underwater item auto-equips
        // into its own set (every set now has >= 1 equipment
        // slot) instead of landing in cargo for being bought
        // while another set was on screen. Guard: a fallback
        // set is skipped when fitting there would silently
        // move a unique category out of another set, unless
        // that set IS the item's purpose set (its home) or
        // the category stacks (Compressor/Cabin).
        private SlotEnvironment[] EquipmentEnvOrder(EquipmentDef def)
        {
            List<SlotEnvironment> order = new List<SlotEnvironment>();
            order.Add(selectedSlotEnv);
            SlotEnvironment required;
            if (EquipmentCatalogue.RequiredSlotEnvironment(
                    def, out required)
                && !order.Contains(required))
            {
                order.Add(required);
            }
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                if (!order.Contains(SlotEnvironments.All[i]))
                {
                    order.Add(SlotEnvironments.All[i]);
                }
            }
            return order.ToArray();
        }

        // Build #487 (Jesse): the fitted item holding this
        // equipment's category spot on the vehicle (any set),
        // or null when the spot is empty / stacking. Used to
        // name what must be unequipped first when the new
        // item is not higher tier (build #496: a strictly
        // higher-tier item swaps it out to cargo instead).
        private EquipmentDef CategoryOccupant(EquipmentDef def, string key)
        {
            if (def == null
                || def.Category == EquipmentCategory.Compressor
                || def.Category == EquipmentCategory.Cabin
                || VehicleSlots.ForKey(key, selectedSlotEnv).EquipAll)
            {
                return null;
            }
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                System.Collections.Generic.List<EquipmentDef> same =
                    EquipmentLoadoutStore.FittedOfCategory(
                        key, def.Category, SlotEnvironments.All[e]);
                if (same.Count > 0)
                {
                    return same[0];
                }
            }
            return null;
        }

        private bool EquipmentCanFitIn(EquipmentDef def, string key,
            SlotEnvironment env)
        {
            return EquipmentCanFitIn(def, key, env, true);
        }

        // Build #496 (Jesse): allowSwap adds the strictly
        // higher-tier category swap to the plain empty-spot
        // fit. Buy auto-fit runs an empty-spot pass first
        // (allowSwap false), then a swap pass; manual FIT
        // allows the swap in the first set that can take it.
        private bool EquipmentCanFitIn(EquipmentDef def, string key,
            SlotEnvironment env, bool allowSwap)
        {
            bool canFit = allowSwap
                ? EquipmentLoadoutStore.CanFitOrHigherTierSwap(
                    key, def.Id, env, out _)
                : EquipmentLoadoutStore.CanFit(key, def.Id, env);
            if (!canFit)
            {
                return false;
            }
            if (env == selectedSlotEnv
                || !EquipmentLoadoutStore
                    .CategoryUniqueAcrossEnvironments(def.Category))
            {
                return true;
            }
            SlotEnvironment required;
            if (EquipmentCatalogue.RequiredSlotEnvironment(
                    def, out required)
                && env == required)
            {
                return true;
            }
            SlotEnvironment otherEnv;
            EquipmentDef otherDef;
            return !EquipmentLoadoutStore
                .CategoryFittedInOtherEnvironment(key, def.Category,
                    env, out otherEnv, out otherDef);
        }

        private bool EquipmentFitLive(EquipmentDef def, string key)
        {
            if (def == null
                || EquipmentLoadoutStore.OwnedCount(def.Id) <= 0)
            {
                return false;
            }
            SlotEnvironment[] order = EquipmentEnvOrder(def);
            for (int i = 0; i < order.Length; i++)
            {
                if (EquipmentCanFitIn(def, key, order[i]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>2026-12-07 (Jesse, build #238): refresh the
        /// bought equipment item's catalogue row live during a hold
        /// — the Owned / FITTED counts and the BUY / FIT states,
        /// with the exact text and gate the rebuild would produce.
        /// Called by the hold repeat after the quiet buy. Cheap: it
        /// only rewrites this row's text and button states (no
        /// layout pass, no rebuild). The fitted section at the top
        /// of the tab and every other row refresh at the hold end
        /// (FlushHoldBuys). A Unity-null control (row destroyed by
        /// a rebuild) ends the update silently.</summary>
        private void UpdateEquipmentRowLive(EquipmentDef def, string key, Text info, Button buyButton, Button fitButton, Button sellButton = null, GameObject rowGO = null)
        {
            if (def == null || info == null)
            {
                return;
            }
            info.text = EquipmentRowStats(def, key);
            ApplyRowColour(rowGO, EquipmentRowColour(def, key));
            if (buyButton != null)
            {
                GameManager gameManager = GameManager.Instance;
                buyButton.interactable = gameManager != null && gameManager.Credits >= def.Price;
            }
            if (fitButton != null)
            {
                fitButton.interactable = true; // #486 no silent taps
            }
            if (sellButton != null)
            {
                Text sellLabel = sellButton.GetComponentInChildren<Text>();
                if (sellLabel != null)
                {
                    sellLabel.text = GearSellLabel(def);
                }
                sellButton.interactable =
                    EquipmentLoadoutStore.OwnedCount(def.Id) > 0; // #459 fitted sells too
            }
        }

        private void AddEquipmentCatalogueRow(EquipmentDef def, string key, GameManager gameManager)
        {
            string stats = EquipmentRowStats(def, key);

            // Build #437: taller row — BUY / SELL / FIT narrow
            // the info column and the notes wrap to more lines.
            GameObject rowGO = AddRow(132f);
            ApplyRowColour(rowGO, EquipmentRowColour(def, key));
            ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForEquipment(def.Id));
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            MakeRowSelectable(info, "equipment|" + def.Id);

            // Build #236: BUY is always shown — a second copy costs
            // the full price again. The hold repeats while the
            // player can afford it, and stops at the credits, not
            // at "already owned".
            EquipmentDef buyDef = def;
            Button buyButton = CreateButton(rowGO.transform, GearBuyLabel(def.Price), 20, buyColor, null);
            AddFixedSize(buyButton.gameObject, 250f, 64f);
            buyButton.interactable = gameManager.Credits >= def.Price;
            // Build #437 (Jesse): sell any unequipped equipment
            // — SELL sits between BUY and FIT, live only while
            // an unequipped copy exists (fitted copies must be
            // unequipped first). At the owned Kaamo Club it
            // reads STORE, like vehicle / commodity SELL there.
            EquipmentDef sellDef = def;
            Button sellButton = CreateButton(rowGO.transform,
                GearSellLabel(def), 20, sellColor, null);
            AddFixedSize(sellButton.gameObject, 210f, 64f);
            sellButton.interactable =
                EquipmentLoadoutStore.OwnedCount(def.Id) > 0; // #459 fitted sells too
            // Build #486 (Jesse): fitted with no spare copy reads
            // UNEQUIP (this vehicle) / EQUIPPED (another vehicle,
            // tap explains); otherwise FIT, always tappable so
            // a full slot explains itself instead of silence.
            EquipmentDef fitDef = def;
            bool noSpare = EquipmentLoadoutStore.OwnedCount(def.Id) > 0
                && UnequippedEquipmentCount(def) <= 0;
            bool equippedHere = EquipmentEquippedSets(def, key).Length > 0;
            Button fitButton = CreateButton(rowGO.transform,
                noSpare && equippedHere ? "UNEQUIP"
                    : noSpare ? "EQUIPPED" : "FIT",
                22, noSpare && equippedHere ? sellColor : buttonNormal,
                delegate
                {
                    if (UnequippedEquipmentCount(fitDef) <= 0
                        && EquipmentLoadoutStore.OwnedCount(fitDef.Id) > 0
                        && EquipmentEquippedSets(fitDef, key).Length > 0)
                    {
                        UnequipEquipmentEverywhere(fitDef, key);
                    }
                    else if (EquipmentLoadoutStore.OwnedCount(fitDef.Id) <= 0)
                    {
                        ShowMessage("Buy " + fitDef.Name + " first, then FIT it.");
                    }
                    else
                    {
                        FitEquipment(fitDef);
                    }
                });
            AddFixedSize(fitButton.gameObject, 170f, 64f);
            // Build #238: the hold repeat is the quiet buy + a live
            // row refresh (no save, no tab rebuild — that is what
            // keeps the repeat at the designed 0.12 s rate instead
            // of ~1 per 3–5 s). The closure captures this row's own
            // controls (info / buttons) — they stay alive for the
            // whole hold because the quiet buy never rebuilds the
            // tab. A tap still runs the full buy; the hold flushes
            // once at the end (FlushHoldBuys).
            AttachHoldToBuy(buyButton,
                () => BuyEquipmentQuantity(buyDef),
                () => { BuyEquipmentQuantityQuiet(buyDef); UpdateEquipmentRowLive(buyDef, key, info, buyButton, fitButton, sellButton, rowGO); },
                () => GameManager.Instance != null
                    && GameManager.Instance.Credits >= buyDef.Price,
                FlushHoldBuys);
            // Build #437: hold-to-sell mirrors hold-to-buy —
            // tap is the full sell, the repeat is quiet with a
            // live row refresh, FlushHoldBuys saves + rebuilds
            // once at hold end.
            AttachHoldToBuy(sellButton,
                () => SellEquipmentQuantity(sellDef),
                () => { SellEquipmentQuantityQuiet(sellDef); UpdateEquipmentRowLive(sellDef, key, info, buyButton, fitButton, sellButton, rowGO); },
                () => UnequippedEquipmentCount(sellDef) > 0,
                FlushHoldBuys);
        }

        /// <summary>One-line Groundfire effect for an equipment row.
        /// Shield / Armour EffectValue is the GoF2 capacity / rating;
        /// the x10 into max hull is applied in VehicleData.WithEquipment.
        /// Scanner EffectValue is already the lock-range bonus in metres.
        /// WeaponMod values are signed (Overdrive -10 damage / +20 rate).
        /// Harpoon EffectValue/EffectValue2 are Tolerance (m) /
        /// Paralysis (%), checked by category since harpoons are Kind
        /// None. HullRepair EffectValue is hull HP/s (Deep ReBuddy).
        /// KhadorDrive is checked by category too (Kind None — its
        /// effect is travel, not a stat).</summary>
        internal static string EquipmentEffectSummary(EquipmentDef def)
        {
            if (def.Category == EquipmentCategory.Harpoon)
            {
                return "Tolerance " + def.EffectValue + " m, Paralysis +"
                    + def.EffectValue2 + "%";
            }
            if (def.Category == EquipmentCategory.KhadorDrive)
            {
                return "Powers KAHDOR jumps — Energy Cells by distance (1 per 312,500 m, min 1, max 8; sold at every hangar)";
            }
            // Build #415 (Jesse): GoF2 equipment now functional.
            switch (def.Category)
            {
                case EquipmentCategory.RepairBot:
                    return "+" + def.EffectValue
                        + " hull/armour HP/s";
                case EquipmentCategory.Cabin:
                    return "+" + def.EffectValue
                        + " passenger capacity";
                case EquipmentCategory.TimeExtender:
                    return "VORTEX: 50% speed for 60 s";
                case EquipmentCategory.EmergencySystem:
                    return "60 s bubble (single use)";
                case EquipmentCategory.Signature:
                    return def.Name.Substring(11)
                        + " NPCs will not attack you";
                case EquipmentCategory.RepairBeam:
                    return "Repairs wingmen (" + def.EffectValue
                        + " m, " + def.EffectValue2 + "%)";
                case EquipmentCategory.TransfusionBeam:
                    return "Drains enemies, repairs hull ("
                        + def.EffectValue + " m, "
                        + def.EffectValue2 + "%)";
                case EquipmentCategory.ShieldInjector:
                    return "Slowly recharges shield";
                case EquipmentCategory.SpectralFilter:
                    return def.EffectValue >= 3f
                        ? "Plasma clouds + hull info + radar"
                        : def.EffectValue >= 2f
                            ? "Reveals plasma clouds + hull info"
                            : "Reveals plasma clouds";
                case EquipmentCategory.GammaShield:
                    return "Blocks " + def.EffectValue
                        + "% gamma radiation";
                // Build #451: new ground gear with Kind None.
                case EquipmentCategory.GroundWinch:
                    return "Winches in loot, "
                        + def.EffectValue + " at a time";
                case EquipmentCategory.GroundCamo:
                    return "STEALTH " + def.EffectValue
                        + " s, " + def.EffectValue2
                        + " s recharge";
                // Build #451 follow-up: driving ground gear.
                case EquipmentCategory.GroundLaunchGear:
                    return "+" + def.EffectValue + "% acceleration";
                case EquipmentCategory.GroundBrakes:
                    return "+" + def.EffectValue + "% braking";
                case EquipmentCategory.GroundLowRange:
                    return "Off-road top speed 95%";
                case EquipmentCategory.GroundReverseGear:
                    return "+" + def.EffectValue + "% reverse speed";
                case EquipmentCategory.GroundDriftKit:
                    return "Drift " + def.EffectValue
                        + " deg from " + def.EffectValue2 + "% speed";
                case EquipmentCategory.GroundJumpShocks:
                    return "+" + def.EffectValue + "% hill-jump launch";
                case EquipmentCategory.GroundRamPlate:
                    return "+" + def.EffectValue
                        + "% collision damage dealt";
                case EquipmentCategory.GroundBoostReservoir:
                    return "BOOST burns +" + def.EffectValue + " s";
                case EquipmentCategory.GroundBoostCooler:
                    return "BOOST lockout -" + def.EffectValue + " s";
                case EquipmentCategory.GroundPowerSteering:
                    return "Low-speed steering " + def.EffectValue + "%+";
                case EquipmentCategory.GroundDownforce:
                    return "+" + def.EffectValue
                        + "% steering over half speed";
                case EquipmentCategory.GroundAwd:
                    return "+" + def.EffectValue
                        + "% off-road acceleration";
                // Build #451 follow-up: sky/space/underwater
                // gear with Kind None.
                case EquipmentCategory.SkyWing:
                    return "+18% sky top speed";
                case EquipmentCategory.SkyVanes:
                    return "+30% sky turn rate";
                case EquipmentCategory.SkyPitchServo:
                    return "+40% sky pitch rate";
                case EquipmentCategory.SkyTurbines:
                    return "+35% sky acceleration";
                case EquipmentCategory.SkyBrakeFlaps:
                    return "+60% sky braking";
                case EquipmentCategory.SkyBoost:
                    return "BOOST +" + def.EffectValue + "% sky speed";
                case EquipmentCategory.SkyBankWings:
                    return "+40% sky bank angle";
                case EquipmentCategory.SkyCamo:
                    return "STEALTH " + def.EffectValue + " s, " + def.EffectValue2 + " s recharge";
                case EquipmentCategory.SpaceDrive:
                    return "+20% space top speed";
                case EquipmentCategory.SpaceRcs:
                    return "+35% space turn/pitch";
                case EquipmentCategory.SpaceAccel:
                    return "+40% space acceleration";
                case EquipmentCategory.SpaceBrakes:
                    return "+60% space braking";
                case EquipmentCategory.SpaceBoost:
                    return "BOOST +" + def.EffectValue + "% space speed";
                case EquipmentCategory.SpaceTractor:
                    return "Tractor-salvages loot, 3 at a time";
                case EquipmentCategory.SpaceCamo:
                    return "STEALTH " + def.EffectValue + " s, " + def.EffectValue2 + " s recharge";
                case EquipmentCategory.UnderJet:
                    return "+22% underwater top speed";
                case EquipmentCategory.UnderRudder:
                    return "+35% underwater turn/pitch";
                case EquipmentCategory.UnderBallast:
                    return "+50% dive/ascend speed";
                case EquipmentCategory.UnderBrakes:
                    return "+60% underwater braking";
                case EquipmentCategory.UnderBoost:
                    return "BOOST +" + def.EffectValue + "% underwater speed";
                case EquipmentCategory.UnderTractor:
                    return "Winches loot, 2 at a time";
                case EquipmentCategory.UnderCamo:
                    return "STEALTH " + def.EffectValue + " s, " + def.EffectValue2 + " s recharge";
                // Build #495 (Jesse): Dune/Mine boost + cloak.
                case EquipmentCategory.DuneBoost:
                    return "BOOST +" + def.EffectValue + "% dune speed";
                case EquipmentCategory.MineBoost:
                    return "BOOST +" + def.EffectValue + "% mine speed";
                case EquipmentCategory.DuneCamo:
                case EquipmentCategory.MineCamo:
                    return "STEALTH " + def.EffectValue + " s, " + def.EffectValue2 + " s recharge";
            }
            if (def.Kind == EquipmentEffectKind.HullRepair)
            {
                return "+" + def.EffectValue + " hull HP/s";
            }
            switch (def.Kind)
            {
                case EquipmentEffectKind.Shield:
                    return "+" + (def.EffectValue * 10) + " max hull";
                case EquipmentEffectKind.Armour:
                    return "+" + (def.EffectValue * 10) + " max hull";
                case EquipmentEffectKind.Compressor:
                    return "+" + def.EffectValue + "% cargo";
                case EquipmentEffectKind.Booster:
                    return "+" + def.EffectValue + "% boost speed";
                case EquipmentEffectKind.Thruster:
                    return "+" + def.EffectValue + "% turn rate";
                case EquipmentEffectKind.Scanner:
                    return "+" + def.EffectValue + " m lock range";
                case EquipmentEffectKind.WeaponMod:
                    string dmg = def.EffectValue >= 0 ? "+" + def.EffectValue : def.EffectValue.ToString();
                    string rate = def.EffectValue2 >= 0 ? "+" + def.EffectValue2 : def.EffectValue2.ToString();
                    return dmg + "% gun damage, " + rate + "% fire rate";
                case EquipmentEffectKind.Engine:
                    return "+" + def.EffectValue + "% top speed";
                case EquipmentEffectKind.AntiCollision:
                    return "Blocks " + def.EffectValue + "% collision damage";
                case EquipmentEffectKind.LavaShield:
                    return "Impervious to Void lava";
                default:
                    return "No stat effect in Groundfire";
            }
        }

        internal static string EquipmentCategoryLabel(EquipmentCategory category)
        {
            switch (category)
            {
                case EquipmentCategory.Shield: return "SHIELDS";
                case EquipmentCategory.Armour: return "ARMOUR";
                case EquipmentCategory.Compressor: return "COMPRESSORS";
                case EquipmentCategory.TractorBeam: return "TRACTOR BEAMS";
                case EquipmentCategory.Booster: return "BOOSTERS";
                case EquipmentCategory.RepairBot: return "REPAIR BOTS";
                case EquipmentCategory.Thruster: return "THRUSTERS";
                case EquipmentCategory.Scanner: return "SCANNERS";
                case EquipmentCategory.KhadorDrive: return "JUMP DRIVES";
                case EquipmentCategory.MiningLaser: return "MINING LASERS";
                case EquipmentCategory.Cabin: return "CABINS";
                case EquipmentCategory.Cloak: return "CLOAKS";
                case EquipmentCategory.TimeExtender: return "TIME EXTENDERS";
                case EquipmentCategory.EmergencySystem: return "EMERGENCY SYSTEMS";
                case EquipmentCategory.WeaponMod: return "WEAPON MODS";
                case EquipmentCategory.Signature: return "SIGNATURES";
                case EquipmentCategory.SpectralFilter: return "SPECTRAL FILTERS";
                case EquipmentCategory.GammaShield: return "GAMMA SHIELDS";
                case EquipmentCategory.RepairBeam: return "REPAIR BEAMS";
                case EquipmentCategory.TransfusionBeam: return "TRANSFUSION BEAMS";
                case EquipmentCategory.ShieldInjector: return "SHIELD INJECTORS";
                case EquipmentCategory.Engine: return "ENGINES";
                case EquipmentCategory.AntiCollision: return "ANTI-COLLISION SHIELDS";
                case EquipmentCategory.LavaShield: return "LAVA SHIELDS";
                case EquipmentCategory.GroundTraction: return "TRAIL TREADS";
                case EquipmentCategory.GroundSuspension: return "GROUND SUSPENSION";
                case EquipmentCategory.GroundBullBar: return "BULL BARS";
                case EquipmentCategory.GroundPlating: return "SAND PLATING";
                case EquipmentCategory.GroundShield: return "TRAIL SHIELDS";
                case EquipmentCategory.GroundCargoRack: return "CARGO RACKS";
                case EquipmentCategory.GroundNitro: return "NITRO TANKS";
                case EquipmentCategory.GroundScanner: return "GROUND SCANNERS";
                case EquipmentCategory.GroundRepairRig: return "REPAIR RIGS";
                case EquipmentCategory.GroundWeaponMount: return "WEAPON MOUNTS";
                case EquipmentCategory.GroundWinch: return "WINCHES";
                case EquipmentCategory.GroundCamo: return "CAMO NETTING";
                case EquipmentCategory.GroundLaunchGear: return "LAUNCH GEARBOXES";
                case EquipmentCategory.GroundBrakes: return "TRAIL BRAKES";
                case EquipmentCategory.GroundLowRange: return "TRANSFER CASES";
                case EquipmentCategory.GroundReverseGear: return "REVERSE GEARS";
                case EquipmentCategory.GroundDriftKit: return "DRIFT KITS";
                case EquipmentCategory.GroundJumpShocks: return "JUMP SHOCKS";
                case EquipmentCategory.GroundRamPlate: return "RAM PLATES";
                case EquipmentCategory.GroundBoostReservoir: return "BOOST RESERVOIRS";
                case EquipmentCategory.GroundBoostCooler: return "BOOST COOLERS";
                case EquipmentCategory.GroundPowerSteering: return "POWER STEERING";
                case EquipmentCategory.GroundDownforce: return "DOWNFORCE SPOILERS";
                case EquipmentCategory.GroundAwd: return "ALL-WHEEL DRIVE";
                case EquipmentCategory.SkyWing: return "STRATOS WINGS";
                case EquipmentCategory.SkyVanes: return "THRUSTER VANES";
                case EquipmentCategory.SkyPitchServo: return "PITCH SERVOS";
                case EquipmentCategory.SkyTurbines: return "SKY TURBINES";
                case EquipmentCategory.SkyBrakeFlaps: return "AIR BRAKE FLAPS";
                case EquipmentCategory.SkyBoost: return "AERO BOOST";
                case EquipmentCategory.SkyBankWings: return "BANK WINGS";
                case EquipmentCategory.SkyShield: return "STORM SHIELDS";
                case EquipmentCategory.SkyPlating: return "STRATOS PLATING";
                case EquipmentCategory.SkyScanner: return "SKYLINE SCANNERS";
                case EquipmentCategory.SkyRepair: return "REPAIR DRONES";
                case EquipmentCategory.SkyWeaponMount: return "AERIAL MOUNTS";
                case EquipmentCategory.SkyCamo: return "CLOUD CAMO";
                case EquipmentCategory.SpaceDrive: return "ION DRIVES";
                case EquipmentCategory.SpaceRcs: return "RCS GRIDS";
                case EquipmentCategory.SpaceAccel: return "ACCEL COILS";
                case EquipmentCategory.SpaceBrakes: return "RETRO BRAKES";
                case EquipmentCategory.SpaceBoost: return "WARP BOOST";
                case EquipmentCategory.SpacePlating: return "VOID PLATING";
                case EquipmentCategory.SpaceShield: return "STARSHIELDS";
                case EquipmentCategory.SpaceScanner: return "DEEP SPACE SCANNERS";
                case EquipmentCategory.SpaceRepair: return "NANO SWARMS";
                case EquipmentCategory.SpaceWeaponMount: return "ORBITAL MOUNTS";
                case EquipmentCategory.SpaceTractor: return "SALVAGE ARRAYS";
                case EquipmentCategory.SpaceCamo: return "PHASE CLOAKS";
                case EquipmentCategory.UnderJet: return "HYDRO JETS";
                case EquipmentCategory.UnderRudder: return "RUDDER FINS";
                case EquipmentCategory.UnderBallast: return "BALLAST PUMPS";
                case EquipmentCategory.UnderBrakes: return "REVERSE THRUSTERS";
                case EquipmentCategory.UnderBoost: return "AQUA BOOST";
                case EquipmentCategory.UnderPlating: return "PRESSURE PLATING";
                case EquipmentCategory.UnderShield: return "BUBBLE SHIELDS";
                case EquipmentCategory.UnderSonar: return "SONAR ARRAYS";
                case EquipmentCategory.UnderRepair: return "SEALANT RIGS";
                case EquipmentCategory.UnderWeaponMount: return "DEEP MOUNTS";
                case EquipmentCategory.UnderTractor: return "SALVAGE WINCHES";
                case EquipmentCategory.UnderCamo: return "KELP CAMO";
                case EquipmentCategory.DuneShield: return "DUNE SHIELDS";
                case EquipmentCategory.DunePlating: return "DUNE ARMOUR";
                case EquipmentCategory.DuneBoost: return "DUNE BOOST";
                case EquipmentCategory.DuneCamo: return "DUNE CLOAKS";
                case EquipmentCategory.MineShield: return "MINE SHIELDS";
                case EquipmentCategory.MinePlating: return "MINE ARMOUR";
                case EquipmentCategory.MineBoost: return "MINE BOOST";
                case EquipmentCategory.MineCamo: return "MINE CLOAKS";
                default: return category.ToString().ToUpper();
            }
        }

        /// <summary>2026-12-07 (Jesse, build #238): the equipment
        /// buy itself — spend + store, nothing else. Shared by the
        /// tap (full buy) and the hold repeat (quiet buy) so the
        /// two paths can never drift apart. Returns false when the
        /// purchase cannot happen (no credits / nulls); the message
        /// is shown inside. Does NOT persist, re-apply, refresh, or
        /// show the outcome message — the caller does that.</summary>
        private bool BuyEquipmentCore(EquipmentDef def,
            out bool fittedNow, out EquipmentDef replaced)
        {
            fittedNow = false;
            replaced = null;
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null)
            {
                return false;
            }
            // Build #236: ownership is a COUNT — buying the same id
            // again buys another copy at the full price (no
            // already-owned refusal any more).
            if (!gameManager.SpendCredits(def.Price))
            {
                ShowMessage("Not enough credits for " + def.Name + ".");
                return false;
            }
            string key = EquipmentLoadoutStore.KeyForCurrentVehicle();
            // Build #496 (Jesse, latest word): buy auto-fit
            // fills an EMPTY category spot first (selected,
            // then purpose, then the rest —
            // EquipmentEnvOrder); with no empty spot, a
            // strictly higher-tier item swaps out the fitted
            // same-category item (it stays owned — cargo) and
            // the message names it. Equal/lower tier, or
            // slots full with nothing of the category to
            // swap, = cargo; unequip first, then FIT.
            // Stacking Compressor / Cabin and EquipAll never
            // swap. The store enforces the same rule
            // (CanFitOrHigherTierSwap), so an equal/lower
            // buy can never displace.
            SlotEnvironment[] order = EquipmentEnvOrder(def);
            SlotEnvironment targetEnv = selectedSlotEnv;
            bool canFit = false;
            for (int pass = 0; pass < 2 && !canFit; pass++)
            {
                for (int e = 0; e < order.Length; e++)
                {
                    if (EquipmentCanFitIn(def, key, order[e],
                            pass == 1))
                    {
                        targetEnv = order[e];
                        canFit = true;
                        break;
                    }
                }
            }
            EquipmentLoadoutStore.Own(def.Id);
            lastBuyFittedEnv = targetEnv;
            fittedNow = canFit
                && EquipmentLoadoutStore.FitOrHigherTierSwap(
                    key, def.Id, targetEnv, out replaced,
                    out _);
            if (!fittedNow)
            {
                replaced = null;
            }
            return true;
        }

        private void ShowBuyEquipmentMessage(EquipmentDef def,
            bool fittedNow, EquipmentDef replaced)
        {
            NoteBuyTally(def.Name, fittedNow,
                replaced != null ? replaced.Name : null);
            if (buyTallyFitted + buyTallyCargo > 1)
            {
                ShowMessage(BuyTallyAggregate(def.Name));
            }
            else if (fittedNow)
            {
                ShowMessage(replaced != null
                    ? "Bought and fitted " + def.Name + " in the "
                        + SlotEnvironments.Label(lastBuyFittedEnv)
                        + " set — replaced " + replaced.Name
                        + " (it goes to cargo)."
                    : "Bought and fitted " + def.Name + " in the "
                        + SlotEnvironments.Label(lastBuyFittedEnv)
                        + " set.");
            }
            else
            {
                // Build #496: name the fitted item holding the
                // category spot when that is why it went to
                // cargo — not higher tier, so unequip first.
                EquipmentDef occupant = CategoryOccupant(def,
                    EquipmentLoadoutStore.KeyForCurrentVehicle());
                if (occupant != null && occupant.Id != def.Id)
                {
                    ShowMessage("Bought " + def.Name + " — it's in your "
                        + "cargo. " + occupant.Name + " is fitted in "
                        + "that spot; unequip it first to fit "
                        + def.Name + " (only a higher-tier item "
                        + "swaps in automatically).");
                }
                else if (NewGearWrongSet(def))
                {
                    ShowMessage("Bought " + def.Name + " — "
                        + NewGearSetLabel(def)
                        + " equipment slots are full. It's in your "
                        + "cargo — unequip one in the "
                        + NewGearSetLabel(def) + " set to fit it.");
                }
                else
                {
                    ShowMessage("Bought " + def.Name + " — " + SlotEnvironments.Label(selectedSlotEnv) + " equipment slots are full (" + VehicleSlots.ForKey(EquipmentLoadoutStore.KeyForCurrentVehicle(), selectedSlotEnv).Equipment + "/" + VehicleSlots.ForKey(EquipmentLoadoutStore.KeyForCurrentVehicle(), selectedSlotEnv).Equipment + "). It's in your cargo — fit it from the Equipment tab after unequipping something.");
                }
            }
        }

        // 2026-12-08 (build #261): internal so a lounge equipment
        // offer buys through the garage's own path (buy + fit).
        internal void BuyEquipment(EquipmentDef def)
        {
            if (def == null)
            {
                return;
            }
            ResetBuyTally();
            if (!BuyEquipmentCore(def, out bool fittedNow,
                    out EquipmentDef replaced))
            {
                return;
            }
            GameManager.Instance.PersistEquipment();
            ReapplyEquipmentToLiveVehicle();
            RefreshHeader();
            RefreshTabPreservingScroll();
            ShowBuyEquipmentMessage(def, fittedNow, replaced);
        }

        /// <summary>2026-12-07 (Jesse, build #238): the hold-repeat
        /// equipment buy. No save, no live-vehicle re-apply, no tab
        /// rebuild — that is the whole fix (the full buy's
        /// PersistEquipment and RefreshTab take seconds on device,
        /// so a hold repeating the full path bought ~1 per 3–5 s).
        /// The row and the credits update live (the repeat closure
        /// calls UpdateEquipmentRowLive; RefreshHeader updates the
        /// credits display); the flush at hold end saves, re-applies
        /// to the live vehicle, and rebuilds once.</summary>
        private void BuyEquipmentQuiet(EquipmentDef def)
        {
            if (def == null)
            {
                return;
            }
            if (!BuyEquipmentCore(def, out bool fittedNow,
                    out EquipmentDef replaced))
            {
                return;
            }
            holdDirtyEquipment = true;
            RefreshHeader();
            ShowBuyEquipmentMessage(def, fittedNow, replaced);
        }

        /// <summary>Build #365 (Jesse): buy the chosen quantity
        /// of an equipment item in one tap — same rules as
        /// weapons (fit what fits, remainder to cargo, credits
        /// per copy received, affordable subset when short).
        /// BuyEquipment (single) stays the lounge-offer path.</summary>
        private int BuyEquipmentQuantityCore(EquipmentDef def, out int requested)
        {
            requested = selectedQtyMode == QtyMax
                ? GearQtyForBuy(def.Price) : selectedQtyMode;
            int qty = GearQtyForBuy(def.Price);
            int bought = 0;
            for (int i = 0; i < qty; i++)
            {
                if (!BuyEquipmentCore(def, out bool fittedNow,
                        out EquipmentDef replaced))
                {
                    break;
                }
                NoteBuyTally(def.Name, fittedNow,
                    replaced != null ? replaced.Name : null);
                bought++;
            }
            return bought;
        }

        private void ShowBuyEquipmentQuantityMessage(EquipmentDef def, int bought, int requested)
        {
            if (bought <= 0)
            {
                ShowMessage("Not enough credits for " + def.Name + ".");
                return;
            }
            if (bought == 1 && requested == 1)
            {
                if (buyTallyFitted > 0)
                {
                    ShowMessage(buyTallyReplaced != null
                        ? "Bought and fitted " + def.Name + " in the "
                            + SlotEnvironments.Label(lastBuyFittedEnv)
                            + " set — replaced " + buyTallyReplaced
                            + " (it goes to cargo)."
                        : "Bought and fitted " + def.Name + " in the "
                            + SlotEnvironments.Label(lastBuyFittedEnv)
                            + " set.");
                }
                else if (CategoryOccupant(def,
                        EquipmentLoadoutStore.KeyForCurrentVehicle()) != null
                    && CategoryOccupant(def,
                        EquipmentLoadoutStore.KeyForCurrentVehicle()).Id != def.Id)
                {
                    ShowMessage("Bought " + def.Name + " — it's in your "
                        + "cargo. " + CategoryOccupant(def,
                            EquipmentLoadoutStore.KeyForCurrentVehicle()).Name
                        + " is fitted in that spot; unequip it first "
                        + "to fit " + def.Name + " (only a "
                        + "higher-tier item swaps in "
                        + "automatically).");
                }
                else if (NewGearWrongSet(def))
                {
                    ShowMessage("Bought " + def.Name + " — "
                        + NewGearSetLabel(def)
                        + " equipment slots are full. It's in your "
                        + "cargo — unequip one in the "
                        + NewGearSetLabel(def) + " set to fit it.");
                }
                else
                {
                    ShowMessage("Bought " + def.Name + " — " + SlotEnvironments.Label(selectedSlotEnv) + " equipment slots are full (" + VehicleSlots.ForKey(EquipmentLoadoutStore.KeyForCurrentVehicle(), selectedSlotEnv).Equipment + "/" + VehicleSlots.ForKey(EquipmentLoadoutStore.KeyForCurrentVehicle(), selectedSlotEnv).Equipment + "). It's in your cargo — fit it from the Equipment tab after unequipping something.");
                }
                return;
            }
            string message = BuyTallyAggregate(def.Name);
            if (bought < requested)
            {
                message += " Only " + bought + " affordable.";
            }
            ShowMessage(message);
        }

        private void BuyEquipmentQuantity(EquipmentDef def)
        {
            if (def == null)
            {
                return;
            }
            ResetBuyTally();
            int bought = BuyEquipmentQuantityCore(def, out int requested);
            if (bought <= 0)
            {
                ShowBuyEquipmentQuantityMessage(def, bought, requested);
                return;
            }
            GameManager.Instance.PersistEquipment();
            ReapplyEquipmentToLiveVehicle();
            RefreshHeader();
            RefreshTabPreservingScroll();
            ShowBuyEquipmentQuantityMessage(def, bought, requested);
        }

        private void BuyEquipmentQuantityQuiet(EquipmentDef def)
        {
            if (def == null)
            {
                return;
            }
            int bought = BuyEquipmentQuantityCore(def, out int requested);
            if (bought <= 0)
            {
                ShowBuyEquipmentQuantityMessage(def, bought, requested);
                return;
            }
            holdDirtyEquipment = true;
            RefreshHeader();
            ShowBuyEquipmentQuantityMessage(def, bought, requested);
        }

        /// <summary>Build #437 (Jesse): unequipped copies of
        /// one equipment item — owned minus fitted on every
        /// owned vehicle, the storage spare-copy rule
        /// (KaamoClubStorage.SpareEquipmentCount). This is
        /// what SELL may take; fitted copies are never sold
        /// from under a ship, unequip first.</summary>
        // Build #437: the catalogue asks this three times per
        // row (stats, label, gate) and the spare rule scans
        // every owned vehicle's fitted sets — cache per
        // equipment-store version + fleet size, so a tab
        // rebuild scans each item once. Buying/selling a
        // vehicle changes the fleet size and clears it.
        private static readonly Dictionary<string, int>
            unequippedCache = new Dictionary<string, int>();
        private static int unequippedCacheVersion = -1;
        private static int unequippedCacheFleet = -1;

        private static int UnequippedEquipmentCount(EquipmentDef def)
        {
            if (def == null)
            {
                return 0;
            }
            GameManager gm = GameManager.Instance;
            int fleet = (gm != null && gm.OwnedVehicles != null
                    ? gm.OwnedVehicles.Count : 0)
                + ModManager.OwnedModIds.Count;
            if (unequippedCacheVersion
                    != EquipmentLoadoutStore.Version
                || unequippedCacheFleet != fleet)
            {
                unequippedCache.Clear();
                unequippedCacheVersion =
                    EquipmentLoadoutStore.Version;
                unequippedCacheFleet = fleet;
            }
            int cached;
            if (unequippedCache.TryGetValue(def.Id, out cached))
            {
                return cached;
            }
            int spare = KaamoClubStorage.SpareEquipmentCount(def.Id);
            int result = spare > 0 ? spare : 0;
            unequippedCache[def.Id] = result;
            return result;
        }

        /// <summary>Build #437: copies one SELL tap takes at
        /// the chosen quantity — MAX is every unequipped copy,
        /// a fixed quantity caps at what is unequipped.</summary>
        private int EquipmentSellQty(EquipmentDef def, int cap = -1)
        {
            // Build #459 (Jesse): SELL takes fitted copies
            // too — they are unequipped first (anywhere:
            // current vehicle, then any owned vehicle/mod,
            // any set), then sold individually. MAX is
            // every owned copy.
            int owned = def == null ? 0
                : EquipmentLoadoutStore.OwnedCount(def.Id);
            // Build #472: the Cargo tab caps a looted row at
            // its looted copies, so MAX never sells bought /
            // fitted copies beyond what is in the hold.
            if (cap >= 0) owned = Math.Min(owned, cap);
            return selectedQtyMode == QtyMax
                ? owned
                : Math.Min(selectedQtyMode, owned);
        }

        /// <summary>Build #459 (Jesse): every fleet key,
        /// current vehicle first — the unequip-then-sell
        /// search order.</summary>
        private static List<string> FleetKeysForSell()
        {
            List<string> keys = new List<string>();
            string current =
                EquipmentLoadoutStore.KeyForCurrentVehicle();
            keys.Add(current);
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.OwnedVehicles != null)
            {
                for (int i = 0; i < gm.OwnedVehicles.Count; i++)
                {
                    if (gm.OwnedVehicles[i] == null) continue;
                    string k = EquipmentLoadoutStore.KeyFor(
                        gm.OwnedVehicles[i].id);
                    if (!keys.Contains(k)) keys.Add(k);
                }
            }
            List<string> modIds = ModManager.OwnedModIds;
            if (modIds != null)
            {
                for (int i = 0; i < modIds.Count; i++)
                {
                    string k = EquipmentLoadoutStore.KeyForMod(
                        modIds[i]);
                    if (!keys.Contains(k)) keys.Add(k);
                }
            }
            return keys;
        }

        /// <summary>Build #459: unequip one fitted equipment
        /// copy wherever it sits (one vehicle, every set it
        /// is fitted in there — the spare rule counts it
        /// once per vehicle). True when one was unequipped.</summary>
        private static bool UnequipEquipmentCopyAnywhere(
            string equipmentId)
        {
            List<string> keys = FleetKeysForSell();
            for (int k = 0; k < keys.Count; k++)
            {
                bool found = false;
                for (int e = 0;
                    e < SlotEnvironments.All.Length; e++)
                {
                    SlotEnvironment env = SlotEnvironments.All[e];
                    if (EquipmentLoadoutStore.IsFitted(
                            keys[k], equipmentId, env))
                    {
                        EquipmentLoadoutStore.Unequip(
                            keys[k], equipmentId, env);
                        found = true;
                    }
                }
                if (found)
                {
                    unequippedCache.Clear();
                    unequippedCacheVersion = -1;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Build #459: unequip one fitted weapon
        /// copy wherever it sits, as equipment above.</summary>
        private static bool UnequipWeaponCopyAnywhere(
            string weaponId)
        {
            List<string> keys = FleetKeysForSell();
            for (int k = 0; k < keys.Count; k++)
            {
                bool found = false;
                for (int e = 0;
                    e < SlotEnvironments.All.Length; e++)
                {
                    if (WeaponLoadoutStore.UnequipOneCopy(
                            keys[k], weaponId,
                            SlotEnvironments.All[e]))
                    {
                        found = true;
                    }
                }
                if (found)
                {
                    unequippedWeaponCache.Clear();
                    unequippedWeaponCacheVersion = -1;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Build #437: SELL button label with the
        /// chosen quantity and total refund ("SELL x5 · 300
        /// cr"), mirroring GearBuyLabel. At the owned Kaamo
        /// Club it reads STORE (own station, no credits — the
        /// vehicle / commodity rule there).</summary>
        private string GearSellLabel(EquipmentDef def, int cap = -1)
        {
            int perCopy = def.Price; // full buy price
            if (AtKaamoStorageAccess)
            {
                int storeQty = EquipmentSellQty(def, cap);
                return selectedQtyMode == 1
                    ? "STORE"
                    : selectedQtyMode == QtyMax
                        ? "STORE MAX x" + storeQty
                        : "STORE x" + selectedQtyMode;
            }
            if (selectedQtyMode == 1)
            {
                return "SELL " + perCopy + " cr";
            }
            if (selectedQtyMode == QtyMax)
            {
                int qty = EquipmentSellQty(def, cap);
                return qty > 0
                    ? "SELL MAX x" + qty + " · "
                        + ((long)qty * perCopy) + " cr"
                    : "SELL MAX · " + perCopy + " cr ea";
            }
            return "SELL x" + selectedQtyMode + " · "
                + ((long)selectedQtyMode * perCopy) + " cr";
        }

        /// <summary>Build #437 (Jesse): the equipment sell
        /// itself — remove the copies, pay the full buy-price
        /// refund (or move them to storage at the owned Kaamo
        /// Club). Shared by the tap (full sell) and the hold
        /// repeat (quiet sell). Does NOT persist or refresh —
        /// the caller does that. False when nothing is
        /// unequipped (the message is shown inside).</summary>
        private bool SellEquipmentCore(EquipmentDef def,
            out int sold, out long refund, out bool toStorage,
            int cap = -1)
        {
            return SellEquipmentCore(def, out sold, out refund,
                out toStorage, out int unequippedFirst, cap);
        }

        private bool SellEquipmentCore(EquipmentDef def,
            out int sold, out long refund, out bool toStorage,
            out int unequippedFirst, int cap = -1)
        {
            sold = 0;
            refund = 0;
            unequippedFirst = 0;
            toStorage = AtKaamoStorageAccess;
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null)
            {
                return false;
            }
            int qty = EquipmentSellQty(def, cap);
            if (qty <= 0)
            {
                ShowMessage("No " + def.Name + " owned to sell.");
                return false;
            }
            // Build #459 (Jesse): unequipped copies sell
            // first; beyond those, fitted copies are
            // unequipped (anywhere) then sold individually.
            while (UnequippedEquipmentCount(def) < qty
                && UnequipEquipmentCopyAnywhere(def.Id))
            {
                unequippedFirst++;
            }
            qty = Math.Min(qty, UnequippedEquipmentCount(def));
            if (qty <= 0)
            {
                ShowMessage("No " + def.Name + " to sell.");
                return false;
            }
            if (toStorage)
            {
                sold = KaamoClubStorage.StoreEquipmentQuantity(
                    def.Id, qty);
            }
            else
            {
                sold = EquipmentLoadoutStore.RemoveOwnedCopies(
                    def.Id, qty);
                refund = (long)sold * def.Price; // full buy price
                if (refund > 0)
                {
                    gameManager.AddCredits(
                        (int)Math.Min(refund, int.MaxValue));
                }
            }
            if (sold > 0)
            {
                // Build #438: Kaamo storage moves copies
                // without bumping the store version — drop
                // cached counts so the rebuilt tab recounts.
                unequippedCache.Clear();
                unequippedCacheVersion = -1;
            }
            return sold > 0;
        }

        private void ShowSellEquipmentMessage(EquipmentDef def,
            int sold, long refund, bool toStorage)
        {
            if (sold <= 0)
            {
                return;
            }
            ShowMessage(toStorage
                ? "Moved " + sold + " " + def.Name
                    + " to your Kaamo Club storage. No credits"
                    + " — it's your station."
                : "Sold " + sold + " " + def.Name
                    + " for " + refund + " cr.");
        }

        /// <summary>Build #437: full sell (tap) — persist,
        /// header, tab rebuild, message, exactly like the
        /// full buy.</summary>
        private void SellEquipmentQuantity(EquipmentDef def, int cap = -1)
        {
            if (def == null)
            {
                return;
            }
            if (!SellEquipmentCore(def, out int sold,
                    out long refund, out bool toStorage, cap))
            {
                return;
            }
            GameManager.Instance.PersistEquipment();
            RefreshHeader();
            RefreshTabPreservingScroll();
            ShowSellEquipmentMessage(def, sold, refund, toStorage);
        }

        /// <summary>Build #437: hold-repeat sell — quiet, like
        /// the quiet buy; FlushHoldBuys persists + rebuilds
        /// once at hold end.</summary>
        private void SellEquipmentQuantityQuiet(EquipmentDef def)
        {
            if (def == null)
            {
                return;
            }
            if (!SellEquipmentCore(def, out int sold,
                    out long refund, out bool toStorage))
            {
                return;
            }
            holdDirtyEquipment = true;
            RefreshHeader();
            ShowSellEquipmentMessage(def, sold, refund, toStorage);
        }

        /// <summary>Build #438 (Jesse): unequipped copies of
        /// one weapon — owned minus fitted on every owned
        /// vehicle, the storage spare-copy rule
        /// (KaamoClubStorage.SpareWeaponCount), exactly as
        /// equipment in build #437. This is what SELL may
        /// take; fitted copies are never sold from under a
        /// ship, unequip first.</summary>
        private static readonly Dictionary<string, int>
            unequippedWeaponCache = new Dictionary<string, int>();
        private static int unequippedWeaponCacheVersion = -1;
        private static int unequippedWeaponCacheFleet = -1;

        private static int UnequippedWeaponCount(WeaponDef def)
        {
            if (def == null)
            {
                return 0;
            }
            GameManager gm = GameManager.Instance;
            int fleet = (gm != null && gm.OwnedVehicles != null
                    ? gm.OwnedVehicles.Count : 0)
                + ModManager.OwnedModIds.Count;
            if (unequippedWeaponCacheVersion
                    != WeaponLoadoutStore.Version
                || unequippedWeaponCacheFleet != fleet)
            {
                // v581 fix (Jesse: FILL EMPTY froze/crashed):
                // refill the whole cache in ONE pass over
                // existing loadouts. The old per-weapon
                // fleet scan (600+ vehicles x 4 sets, creating
                // a loadout entry for each) ran again after
                // every fit bumped Version, so one press
                // meant millions of operations plus a bloated
                // persist — freeze, then crash.
                unequippedWeaponCache.Clear();
                HashSet<string> fleetKeys =
                    new HashSet<string>();
                if (gm != null && gm.OwnedVehicles != null)
                {
                    for (int i = 0;
                        i < gm.OwnedVehicles.Count; i++)
                    {
                        if (gm.OwnedVehicles[i] == null)
                        {
                            continue;
                        }
                        fleetKeys.Add(WeaponLoadoutStore.KeyFor(
                            gm.OwnedVehicles[i].id));
                    }
                }
                List<string> modIds = ModManager.OwnedModIds;
                if (modIds != null)
                {
                    for (int i = 0; i < modIds.Count; i++)
                    {
                        fleetKeys.Add(
                            WeaponLoadoutStore.KeyForMod(
                                modIds[i]));
                    }
                }
                Dictionary<string, int> spares =
                    WeaponLoadoutStore
                        .SpareWeaponCountsSnapshot(fleetKeys);
                foreach (KeyValuePair<string, int> entry
                    in spares)
                {
                    unequippedWeaponCache[entry.Key] =
                        entry.Value;
                }
                unequippedWeaponCacheVersion =
                    WeaponLoadoutStore.Version;
                unequippedWeaponCacheFleet = fleet;
            }
            int cached;
            if (unequippedWeaponCache.TryGetValue(def.Id, out cached))
            {
                return cached;
            }
            return 0;
        }

        /// <summary>Build #438: copies one weapon SELL tap
        /// takes at the chosen quantity — MAX is every
        /// unequipped copy, a fixed quantity caps at what is
        /// unequipped (as EquipmentSellQty).</summary>
        private int WeaponSellQty(WeaponDef def, int cap = -1)
        {
            // Build #459 (Jesse): fitted copies sell too,
            // unequipped first — as EquipmentSellQty.
            int owned = def == null ? 0
                : WeaponLoadoutStore.OwnedCount(def.Id);
            // Build #472: Cargo-tab looted cap, as equipment.
            if (cap >= 0) owned = Math.Min(owned, cap);
            return selectedQtyMode == QtyMax
                ? owned
                : Math.Min(selectedQtyMode, owned);
        }

        /// <summary>Build #438: weapon SELL button label with
        /// the chosen quantity and total refund, mirroring
        /// GearSellLabel. At the owned Kaamo Club it reads
        /// STORE (own station, no credits).</summary>
        private string WeaponSellLabel(WeaponDef def, int cap = -1)
        {
            int perCopy = def.Price; // full buy price
            if (AtKaamoStorageAccess)
            {
                int storeQty = WeaponSellQty(def, cap);
                return selectedQtyMode == 1
                    ? "STORE"
                    : selectedQtyMode == QtyMax
                        ? "STORE MAX x" + storeQty
                        : "STORE x" + selectedQtyMode;
            }
            if (selectedQtyMode == 1)
            {
                return "SELL " + perCopy + " cr";
            }
            if (selectedQtyMode == QtyMax)
            {
                int qty = WeaponSellQty(def, cap);
                return qty > 0
                    ? "SELL MAX x" + qty + " · "
                        + ((long)qty * perCopy) + " cr"
                    : "SELL MAX · " + perCopy + " cr ea";
            }
            return "SELL x" + selectedQtyMode + " · "
                + ((long)selectedQtyMode * perCopy) + " cr";
        }

        /// <summary>Build #438 (Jesse): the weapon sell
        /// itself — remove the unequipped copies, pay the
        /// full buy-price refund (or move them to storage at the owned
        /// Kaamo Club). Does NOT persist or refresh — the
        /// caller does that. False when nothing is
        /// unequipped (the message is shown inside).</summary>
        private bool SellWeaponCore(WeaponDef def,
            out int sold, out long refund, out bool toStorage,
            int cap = -1)
        {
            return SellWeaponCore(def, out sold, out refund,
                out toStorage, out int unequippedFirst, cap);
        }

        private bool SellWeaponCore(WeaponDef def,
            out int sold, out long refund, out bool toStorage,
            out int unequippedFirst, int cap = -1)
        {
            sold = 0;
            refund = 0;
            unequippedFirst = 0;
            toStorage = AtKaamoStorageAccess;
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null)
            {
                return false;
            }
            int qty = WeaponSellQty(def, cap);
            if (qty <= 0)
            {
                ShowMessage("No " + def.Name + " owned to sell.");
                return false;
            }
            // Build #459 (Jesse): unequip fitted copies
            // (anywhere) beyond the unequipped ones, then
            // sell individually.
            while (UnequippedWeaponCount(def) < qty
                && UnequipWeaponCopyAnywhere(def.Id))
            {
                unequippedFirst++;
            }
            qty = Math.Min(qty, UnequippedWeaponCount(def));
            if (qty <= 0)
            {
                ShowMessage("No " + def.Name + " to sell.");
                return false;
            }
            if (toStorage)
            {
                sold = KaamoClubStorage.StoreWeaponQuantity(
                    def.Id, qty);
            }
            else
            {
                sold = WeaponLoadoutStore.RemoveOwnedCopies(
                    def.Id, qty);
                refund = (long)sold * def.Price; // full buy price
                if (refund > 0)
                {
                    gameManager.AddCredits(
                        (int)Math.Min(refund, int.MaxValue));
                }
            }
            if (sold > 0)
            {
                // Kaamo storage moves copies without bumping
                // the store version — drop cached counts so
                // the rebuilt tab recounts.
                unequippedWeaponCache.Clear();
                unequippedWeaponCacheVersion = -1;
            }
            return sold > 0;
        }

        private void ShowSellWeaponMessage(WeaponDef def,
            int sold, long refund, bool toStorage)
        {
            if (sold <= 0)
            {
                return;
            }
            ShowMessage(toStorage
                ? "Moved " + sold + " " + def.Name
                    + " to your Kaamo Club storage. No credits"
                    + " — it's your station."
                : "Sold " + sold + " " + def.Name
                    + " for " + refund + " cr.");
        }

        /// <summary>Build #438: full weapon sell (tap) —
        /// persist, header, tab rebuild, message, exactly
        /// like SellEquipmentQuantity.</summary>
        private void SellWeaponQuantity(WeaponDef def, int cap = -1)
        {
            if (def == null)
            {
                return;
            }
            if (!SellWeaponCore(def, out int sold,
                    out long refund, out bool toStorage, cap))
            {
                return;
            }
            GameManager.Instance.PersistWeapons();
            RefreshHeader();
            RefreshTabPreservingScroll();
            ShowSellWeaponMessage(def, sold, refund, toStorage);
        }

        /// <summary>Build #457 (Jesse): hold-repeat weapon
        /// sell — quiet, like SellEquipmentQuantityQuiet;
        /// FlushHoldBuys persists + rebuilds once at hold
        /// end.</summary>
        private void SellWeaponQuantityQuiet(WeaponDef def)
        {
            if (def == null)
            {
                return;
            }
            if (!SellWeaponCore(def, out int sold,
                    out long refund, out bool toStorage))
            {
                return;
            }
            holdDirtyWeapons = true;
            RefreshHeader();
            ShowSellWeaponMessage(def, sold, refund, toStorage);
        }

        private void FitEquipment(EquipmentDef def)
        {
            FitEquipmentForKey(def, EquipmentLoadoutStore.KeyForCurrentVehicle());
        }

        /// <summary>
        /// 2026-12-01 (Jesse): keyed FIT — the SHIP STATS panel fits
        /// equipment onto the selected vehicle, which is not always
        /// the current one. The Equipment tab keeps calling
        /// FitEquipment (current vehicle).
        /// </summary>
        // Build #486 (Jesse): unequip every copy of an item
        // from this vehicle (all sets) — the cargo/catalogue
        // UNEQUIP action when no spare copy exists.
        private void UnequipEquipmentEverywhere(EquipmentDef def, string key)
        {
            if (def == null) return;
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                EquipmentLoadoutStore.Unequip(key, def.Id,
                    SlotEnvironments.All[i]);
            }
            GameManager gm = GameManager.Instance;
            if (gm != null) gm.PersistEquipment();
            ReapplyEquipmentToLiveVehicle();
            RefreshTabPreservingScroll();
            ShowMessage("Unequipped " + def.Name
                + " — it is in cargo now.");
        }

        private void UnequipWeaponEverywhere(WeaponDef def, string key)
        {
            if (def == null) return;
            for (int i = 0; i < SlotEnvironments.All.Length; i++)
            {
                SlotEnvironment env = SlotEnvironments.All[i];
                if (def.Role == WeaponRole.Primary)
                {
                    for (int slot = 0; slot < 64; slot++)
                    {
                        WeaponDef f = WeaponLoadoutStore.FittedPrimary(key, slot, env);
                        if (f != null && f.Id == def.Id)
                            WeaponLoadoutStore.UnequipPrimary(key, slot, env);
                    }
                }
                else if (def.Role == WeaponRole.Secondary)
                {
                    for (int slot = 0; slot < 64; slot++)
                    {
                        WeaponDef f = WeaponLoadoutStore.FittedSecondary(key, slot, env);
                        if (f != null && f.Id == def.Id)
                            WeaponLoadoutStore.UnequipSecondary(key, slot, env);
                    }
                }
                else
                {
                    for (int slot = 1; slot <= 64; slot++)
                    {
                        WeaponDef f = WeaponLoadoutStore.FittedTurret(key, slot, env);
                        if (f != null && f.Id == def.Id)
                            WeaponLoadoutStore.UnequipTurret(key, slot, env);
                    }
                }
            }
            GameManager gm = GameManager.Instance;
            if (gm != null) gm.PersistWeapons();
            RefreshTabPreservingScroll();
            ShowMessage("Unequipped " + def.Name
                + " — it is in cargo now.");
        }

        private void FitEquipmentForKey(EquipmentDef def, string key)
        {
            if (def == null)
            {
                return;
            }
            // Build #486: no unequipped copy = already fitted
            // somewhere; say so instead of silently re-fitting
            // / swapping it between sets.
            if (UnequippedEquipmentCount(def) <= 0)
            {
                string sets = EquipmentEquippedSets(def, key);
                ShowMessage(sets.Length > 0
                    ? def.Name + " is already EQUIPPED on this vehicle: "
                        + sets + ". Unequip it first to move it."
                    : def.Name + " is EQUIPPED on another vehicle — "
                        + "unequip it there first, or buy another copy.");
                return;
            }
            // Build #467 (Jesse): FIT falls back like weapons
            // do — selected set first, then the purpose set,
            // then the rest — and switches the selector to
            // the set it landed in, instead of dead-ending
            // with "switch sets to fit it". Build #496: the
            // selected set also takes a strictly higher-tier
            // swap (displaced category item to cargo);
            // equal/lower still needs unequip first.
            SlotEnvironment fromEnv = selectedSlotEnv;
            SlotEnvironment targetEnv = fromEnv;
            SlotEnvironment[] order = EquipmentEnvOrder(def);
            for (int e = 0; e < order.Length; e++)
            {
                if (EquipmentCanFitIn(def, key, order[e]))
                {
                    targetEnv = order[e];
                    break;
                }
            }
            EquipmentDef displacedEquipment;
            bool fittedNow = EquipmentLoadoutStore
                .FitOrHigherTierSwap(key, def.Id, targetEnv,
                    out displacedEquipment, out _);
            string replacedEquipmentName = fittedNow
                && displacedEquipment != null
                ? displacedEquipment.Name : null;
            if (fittedNow)
            {
                selectedSlotEnv = targetEnv;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistEquipment();
            }
            ReapplyEquipmentToLiveVehicle();
            RefreshTabPreservingScroll();
            if (fittedNow && targetEnv != fromEnv)
            {
                ShowMessage("Fitted " + def.Name + " in the "
                    + SlotEnvironments.Label(targetEnv) + " set."
                    + (replacedEquipmentName != null
                        ? " Replaced " + replacedEquipmentName
                            + " (it goes to cargo)."
                        : ""));
            }
            else if (fittedNow)
            {
                ShowMessage(replacedEquipmentName != null
                    ? "Fitted " + def.Name + " — replaced "
                        + replacedEquipmentName
                        + " (it goes to cargo)."
                    : "Fitted " + def.Name + ".");
            }
            else if (CategoryOccupant(def, key) != null
                && CategoryOccupant(def, key).Id != def.Id)
            {
                // Build #496 (Jesse): category spot occupied
                // by an equal/higher-tier item — name it;
                // unequip first (only a higher-tier item
                // swaps in automatically).
                ShowMessage(CategoryOccupant(def, key).Name
                    + " is fitted in that spot — unequip it first "
                    + "to fit " + def.Name + " (only a "
                    + "higher-tier item swaps in "
                    + "automatically).");
            }
            else if (NewGearWrongSet(def))
            {
                ShowMessage(def.Name + " fits in the "
                    + NewGearSetLabel(def)
                    + " set only, and its equipment slots are "
                    + "full — unequip one there first.");
            }
            else
            {
                ShowMessage("Equipment slots are full in the " + SlotEnvironments.Label(selectedSlotEnv) + " set (" + VehicleSlots.ForKey(key, selectedSlotEnv).Equipment + "/" + VehicleSlots.ForKey(key, selectedSlotEnv).Equipment + ") — unequip one first.");
            }
        }

        private void UnequipEquipment(string key, string equipmentId)
        {
            UnequipEquipment(key, equipmentId, selectedSlotEnv);
        }

        private void UnequipEquipment(string key,
            string equipmentId, SlotEnvironment env)
        {
            EquipmentLoadoutStore.Unequip(key, equipmentId, env);
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistEquipment();
            }
            ReapplyEquipmentToLiveVehicle();
            RefreshTabPreservingScroll();
            ShowMessage("Unequipped.");
        }

        /// <summary>Rebuilds the live player vehicle from its upgraded +
        /// equipped stats, so a buy / fit / unequip takes effect at once
        /// instead of waiting for the next respawn. EffectiveVehicleData
        /// covers both built-ins (upgrades + equipment) and mod vehicles
        /// (equipment only); SetData keeps HP at the same fraction of the
        /// new max, so fitting armour or a shield neither heals nor wounds.</summary>
        private void ReapplyEquipmentToLiveVehicle()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            VehicleController liveVehicle = gameManager.PlayerVehicle;
            if (liveVehicle != null)
            {
                liveVehicle.SetData(gameManager.EffectiveVehicleData());
            }
        }

        /// <summary>Build #436 (Jesse, 2026-12-20): docking fully
        /// auto-repairs the user vehicle free — hull plus shield
        /// and armour pools back to full (VehicleHealth.RestoreFull,
        /// the old paid Repair tab's heal path). No credits, and no
        /// Repair section in the hangar. Destroyed ships untouched
        /// (the death/respawn path owns those; a destroyed ship
        /// cannot dock). The welcome message notes the repair only
        /// when the vehicle actually arrived damaged.</summary>
        private void AutoRepairFullyOnDock(VehicleController vehicle)
        {
            autoRepairNote = "";
            if (vehicle == null)
            {
                return;
            }
            VehicleHealth health = vehicle.GetComponent<VehicleHealth>();
            if (health == null || health.Destroyed || health.MaxHealth <= 0f)
            {
                return;
            }
            bool damaged = health.Health < health.MaxHealth
                || health.ShieldPool < health.ShieldPoolMax
                || health.ArmourPool < health.ArmourPoolMax;
            if (!damaged)
            {
                return;
            }
            health.RestoreFull();
            autoRepairNote = " Fully auto-repaired free ("
                + Mathf.RoundToInt(health.Health) + " / "
                + Mathf.RoundToInt(health.MaxHealth) + " HP).";
        }

        /// <summary>Build #436 (Jesse, 2026-12-20): 60 seconds
        /// after docking, a male American AI voice says "Your
        /// craft has been repaired and refueled, be safe out
        /// there." Once per dock, every hangar, only if still
        /// docked — CloseGarage cancels the timer, and the
        /// GarageOpen re-check at fire time covers every other
        /// close path. Realtime, so a slowed timescale (Rhoda
        /// Vortex) cannot stretch the 60 seconds.</summary>
        private void RestartHangarRepairVoiceTimer()
        {
            StopHangarRepairVoiceTimer();
            hangarRepairVoiceTimer =
                StartCoroutine(HangarRepairVoiceAfterDelay());
        }

        private void StopHangarRepairVoiceTimer()
        {
            if (hangarRepairVoiceTimer != null)
            {
                StopCoroutine(hangarRepairVoiceTimer);
                hangarRepairVoiceTimer = null;
            }
        }

        private IEnumerator HangarRepairVoiceAfterDelay()
        {
            yield return new WaitForSecondsRealtime(
                HangarRepairVoiceDelaySeconds);
            hangarRepairVoiceTimer = null;
            if (GarageOpen)
            {
                AudioManager.PlayHangarRepairedRefueledVoice();
            }
        }

        private void ShowUpgradesTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            // Build #417 (Jesse): upgrades follow the SELECTED
            // vehicle (the one shown in the hangar), any owned
            // vehicle built-in or mod — not only the current one.
            VehicleId id;
            ModVehicleDef mod;
            SelectedVehicle(out id, out mod);
            bool owned = mod != null ? ModManager.IsOwned(mod.Id) : IsOwned(id);
            string vehicleName = mod != null
                ? mod.DisplayName : VehicleData.Get(id).DisplayName;
            AddInfoRow("Upgrades for the selected vehicle: " + vehicleName
                + ". They stay with the vehicle. Every upgrade can be "
                + "downgraded for a full refund.");
            if (!owned)
            {
                AddInfoRow("Buy this vehicle first — upgrades are "
                    + "installed on a vehicle you own.");
                return;
            }
            AddPurchaseQuantityRow();
            AddUpgradeRow(UpgradeKind.Engine, "Speed (Engine)",
                "+12% top speed per level, max level 10", id, mod);
            AddUpgradeRow(UpgradeKind.Armor, "Hull (Armor)",
                "+25% max HP per level, max level 10", id, mod);
            AddUpgradeRow(UpgradeKind.Acceleration, "Acceleration",
                "+12% acceleration per level, max level 10", id, mod);
            AddUpgradeRow(UpgradeKind.Turn, "Turn Rate",
                "+10% turn rate per level, max level 10", id, mod);
            AddUpgradeRow(UpgradeKind.Damage, "Weapon Damage",
                "+15% stock weapon damage per level, max level 10", id, mod);
            AddUpgradeRow(UpgradeKind.FireRate, "Fire Rate",
                "+10% stock fire rate per level, max level 10", id, mod);
            AddUpgradeRow(UpgradeKind.Cargo, "Cargo",
                "+1,000 t cargo per level in Space, Ground, Sky and Underwater, max 100,000 t each", id, mod);
            AddUpgradeRow(UpgradeKind.PrimarySlots, "Primary Weapon Slots",
                "+1 primary slot per level in Space, Ground, Sky and Underwater, max "
                + WeaponCatalogue.ByRole(WeaponRole.Primary).Count
                + " each (every primary)", id, mod);
            AddUpgradeRow(UpgradeKind.SecondarySlots, "Secondary Weapon Slots",
                "UNLIMITED secondary weapons in Space, Ground, Sky and Underwater — "
                + "no slot cap on any vehicle (downgrade refunds past slot purchases)",
                id, mod);
            AddUpgradeRow(UpgradeKind.TurretSlots, "Turret Slots",
                "+1 turret slot per level in Space, Ground, Sky and Underwater, max "
                + WeaponCatalogue.ByRole(WeaponRole.Turret).Count
                + " each (every turret)", id, mod);
            AddUpgradeRow(UpgradeKind.EquipmentSlots, "Equipment Slots",
                "+1 equipment slot per level in Space, Ground, Sky and Underwater, max "
                + EquipmentCatalogue.All.Length
                + " each (every equipment item)", id, mod);
        }

        private int UpgradeMaxLevelFor(UpgradeKind kind, VehicleId id,
            ModVehicleDef mod)
        {
            // Build #417 (Jesse): one shared paid level per
            // slot type raises Space, Ground and Underwater
            // alike; the max level is set by the SMALLEST base
            // set, so every set can reach the catalogue ceiling
            // (primary 67, secondary 37, turret 10, equipment
            // 122, cargo 100,000 t). Downgrade refunds in full.
            int level = GetUpgradeLevel(kind, id, mod);
            int minPrimary = int.MaxValue, minSecondary = int.MaxValue;
            int minTurret = int.MaxValue, minEquipment = int.MaxValue;
            int minCargo = int.MaxValue;
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                SlotProfile baseProfile = mod != null
                    ? VehicleSlots.BaseForMod(mod, env)
                    : VehicleSlots.BaseFor(id, env);
                minPrimary = System.Math.Min(minPrimary, baseProfile.Primary);
                minSecondary = System.Math.Min(minSecondary, baseProfile.Secondary);
                minTurret = System.Math.Min(minTurret, baseProfile.Turret);
                minEquipment = System.Math.Min(minEquipment, baseProfile.Equipment);
                minCargo = System.Math.Min(minCargo, baseProfile.Cargo);
            }
            switch (kind)
            {
                case UpgradeKind.PrimarySlots:
                    return System.Math.Max(level,
                        WeaponCatalogue.ByRole(WeaponRole.Primary).Count
                        - minPrimary);
                case UpgradeKind.SecondarySlots:
                    // Unlimited secondaries: nothing left to buy.
                    return level;
                case UpgradeKind.TurretSlots:
                    return System.Math.Max(level,
                        WeaponCatalogue.ByRole(WeaponRole.Turret).Count
                        - minTurret);
                case UpgradeKind.EquipmentSlots:
                    return System.Math.Max(level,
                        EquipmentCatalogue.All.Length - minEquipment);
                case UpgradeKind.Cargo:
                    return System.Math.Max(level, System.Math.Min(100,
                        Mathf.CeilToInt((100000 - minCargo) / 1000f)));
                default:
                    return 10;
            }
        }

        /// <summary>Current caps in Space / Ground /
        /// Underwater for a slot/cargo upgrade row.</summary>
        private string UpgradeEnvCapsText(UpgradeKind kind,
            VehicleId id, ModVehicleDef mod)
        {
            int level = GetUpgradeLevel(kind, id, mod);
            string text = "";
            for (int e = 0; e < SlotEnvironments.All.Length; e++)
            {
                SlotEnvironment env = SlotEnvironments.All[e];
                SlotProfile p = mod != null
                    ? VehicleSlots.ForMod(mod, env)
                    : VehicleSlots.For(id, env);
                int value = kind == UpgradeKind.PrimarySlots ? p.Primary
                    : kind == UpgradeKind.SecondarySlots ? p.Secondary
                    : kind == UpgradeKind.TurretSlots ? p.Turret
                    : kind == UpgradeKind.EquipmentSlots ? p.Equipment
                    : System.Math.Min(100000, p.Cargo + 1000 * level);
                if (e > 0) text += " · ";
                text += SlotEnvironments.Label(env) + " "
                    + (kind == UpgradeKind.SecondarySlots
                        ? "unlimited" : value.ToString())
                    + (kind == UpgradeKind.Cargo ? " t" : "");
            }
            return text;
        }

        private int UpgradeCostFor(UpgradeKind kind, int level)
        {
            // Price of buying from `level` to level+1; downgrading
            // from level+1 refunds exactly this (Jewel's calls).
            switch (kind)
            {
                case UpgradeKind.PrimarySlots:
                case UpgradeKind.SecondarySlots:
                    return 10000;
                case UpgradeKind.TurretSlots:
                    return 25000;
                case UpgradeKind.EquipmentSlots:
                    return 5000;
                case UpgradeKind.Cargo:
                    return 2500;
                default:
                    int[] costs = new int[]
                    {
                        800, 1600, 3000, 4500, 6500,
                        9000, 12000, 16000, 21000, 27000
                    };
                    return costs[Mathf.Clamp(level, 0, costs.Length - 1)];
            }
        }

        private int GetUpgradeLevel(UpgradeKind kind, VehicleId id,
            ModVehicleDef mod)
        {
            if (mod != null)
            {
                ModUpgradeSave save = VehicleUpgradeLevels.ForMod(mod.Id);
                if (save == null) return 0;
                switch (kind)
                {
                    case UpgradeKind.Engine: return save.engineLv;
                    case UpgradeKind.Armor: return save.armorLv;
                    case UpgradeKind.Cargo: return save.cargoLv;
                    case UpgradeKind.Acceleration: return save.accelLv;
                    case UpgradeKind.Turn: return save.turnLv;
                    case UpgradeKind.Damage: return save.damageLv;
                    case UpgradeKind.FireRate: return save.fireRateLv;
                    case UpgradeKind.PrimarySlots: return save.primarySlotLv;
                    case UpgradeKind.SecondarySlots: return save.secondarySlotLv;
                    case UpgradeKind.TurretSlots: return save.turretSlotLv;
                    case UpgradeKind.EquipmentSlots: return save.equipmentSlotLv;
                    default: return 0;
                }
            }
            VehicleSaveData entry = OwnedEntry(id);
            return entry != null ? UpgradeLevelFromEntry(entry, kind) : 0;
        }

        private void SetUpgradeLevel(UpgradeKind kind, VehicleId id,
            ModVehicleDef mod, int level)
        {
            if (mod != null)
            {
                ModUpgradeSave save =
                    VehicleUpgradeLevels.ForModOrCreate(mod.Id);
                switch (kind)
                {
                    case UpgradeKind.Engine: save.engineLv = level; break;
                    case UpgradeKind.Armor: save.armorLv = level; break;
                    case UpgradeKind.Cargo: save.cargoLv = level; break;
                    case UpgradeKind.Acceleration: save.accelLv = level; break;
                    case UpgradeKind.Turn: save.turnLv = level; break;
                    case UpgradeKind.Damage: save.damageLv = level; break;
                    case UpgradeKind.FireRate: save.fireRateLv = level; break;
                    case UpgradeKind.PrimarySlots: save.primarySlotLv = level; break;
                    case UpgradeKind.SecondarySlots: save.secondarySlotLv = level; break;
                    case UpgradeKind.TurretSlots: save.turretSlotLv = level; break;
                    case UpgradeKind.EquipmentSlots: save.equipmentSlotLv = level; break;
                }
                return;
            }
            VehicleSaveData entry = OwnedEntry(id);
            if (entry == null) return;
            switch (kind)
            {
                case UpgradeKind.Engine: entry.engineLv = level; break;
                case UpgradeKind.Armor: entry.armorLv = level; break;
                case UpgradeKind.Cargo: entry.cargoLv = level; break;
                case UpgradeKind.Acceleration: entry.accelLv = level; break;
                case UpgradeKind.Turn: entry.turnLv = level; break;
                case UpgradeKind.Damage: entry.damageLv = level; break;
                case UpgradeKind.FireRate: entry.fireRateLv = level; break;
                case UpgradeKind.PrimarySlots: entry.primarySlotLv = level; break;
                case UpgradeKind.SecondarySlots: entry.secondarySlotLv = level; break;
                case UpgradeKind.TurretSlots: entry.turretSlotLv = level; break;
                case UpgradeKind.EquipmentSlots: entry.equipmentSlotLv = level; break;
            }
        }

        private void AddUpgradeRow(UpgradeKind kind, string title,
            string effect, VehicleId id, ModVehicleDef mod)
        {
            GameManager gameManager = GameManager.Instance;
            int level = GetUpgradeLevel(kind, id, mod);
            int maxLevel = UpgradeMaxLevelFor(kind, id, mod);
            string label = title + " — Level " + level + " / " + maxLevel
                + "\n" + effect;
            if (kind == UpgradeKind.PrimarySlots
                || kind == UpgradeKind.SecondarySlots
                || kind == UpgradeKind.TurretSlots
                || kind == UpgradeKind.EquipmentSlots
                || kind == UpgradeKind.Cargo)
            {
                label += "\n" + UpgradeEnvCapsText(kind, id, mod);
            }
            if (level < maxLevel)
            {
                label += "\nNext level: " + UpgradeCostFor(kind, level) + " cr";
            }
            else
            {
                label += "\nMAX LEVEL";
            }

            GameObject rowGO = AddRow(110f);
            Text info = CreateText(rowGO.transform, label, 20, textColor,
                TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;

            int levelsToBuy = UpgradeLevelsForBuy(level, maxLevel);
            long levelsCost = 0;
            for (int i = 0; i < levelsToBuy; i++)
            {
                levelsCost += UpgradeCostFor(kind, level + i);
            }
            string upgradeLabel = level >= maxLevel ? "MAXED"
                : levelsToBuy > 1
                    ? "UPGRADE x" + levelsToBuy + " — " + levelsCost + " cr"
                    : "UPGRADE — " + UpgradeCostFor(kind, level) + " cr";
            Button buyButton = CreateButton(rowGO.transform,
                upgradeLabel, 20, buyColor,
                delegate { BuyUpgrade(kind, id, mod); });
            AddFixedSize(buyButton.gameObject, 270f, 64f);
            buyButton.interactable = level < maxLevel && gameManager != null
                && gameManager.Credits >= UpgradeCostFor(kind, level);

            int levelsToSell = UpgradeLevelsForDowngrade(level);
            long refund = 0;
            for (int i = 0; i < levelsToSell; i++)
            {
                refund += UpgradeCostFor(kind, level - 1 - i);
            }
            string downgradeLabel = level <= 0 ? "DOWNGRADE"
                : levelsToSell > 1
                    ? "DOWNGRADE x" + levelsToSell + " +" + refund + " cr"
                    : "DOWNGRADE +" + refund + " cr";
            Button sellButton = CreateButton(rowGO.transform,
                downgradeLabel, 20, sellColor,
                delegate { DowngradeUpgrade(kind, id, mod); });
            AddFixedSize(sellButton.gameObject, 300f, 64f);
            sellButton.interactable = level > 0;
        }

        private void ShowTradingTab()
        {
            ClearContent();
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                AddInfoRow("Economy data is not available yet.");
                return;
            }
            // Build #446 (Jesse): SELL acts on the selected
            // commodity, which defaults to Scrap — with only
            // Clothes held it answered "Nothing to sell."
            // Until the player taps a row this visit, select
            // the first commodity actually in the hold so
            // SELL works at once. A tapped selection is
            // never overridden.
            if (!commoditySelectionTouched
                && economy.GetCargo(selectedCommodity) <= 0)
            {
                for (int c = 0;
                    c < CommodityData.CommodityCount; c++)
                {
                    if (economy.GetCargo((CommodityId)c) > 0)
                    {
                        selectedCommodity = (CommodityId)c;
                        break;
                    }
                }
            }
            AddRowColourLegend();
            AddEnvCategoryRow();
            AddCommodityOwnershipCompactFilterRow();
            AddItemOriginCompactFilterRow();
            AddInfoRow(EnvCategoryInfoText());
            AddInfoRow(GarageStock.DescribeItems(currentTown));
            AddInfoRow("Prices here in " + DisplayTownName(currentTown) + ". Tap a commodity, pick a quantity below, then BUY or SELL — or SELL right on its row.");
            int commodityRows = 0;
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                // Secure Container / Secure Cabin are $0 mission-only
                // goods (GoF2) — never sold, so they get no row.
                if (CommodityData.BasePrice(commodity) <= 0)
                {
                    continue;
                }
                // 2026-11-30 (Jesse): origin filter — a filtered-out
                // commodity gets no row.
                if (!ItemOrigin.Passes(tradingFilter, ItemOrigin.ForCommodity(commodity))
                    || !GarageStock.IsCommodityStocked(commodity, currentTown,
                        economy.GetCargo(commodity) > 0))
                {
                    continue;
                }
                // 2026-12-02 (Jesse, build #33): subcategory filter.
                if (selectedTradingCategory.HasValue
                    && CommodityData.CategoryOf(commodity) != selectedTradingCategory.Value)
                {
                    continue;
                }
                // Build #473 (Jesse): ALL / environment
                // category row filters commodities too.
                if (!CommodityMatchesEnvCategory(commodity))
                {
                    continue;
                }
                // Build #360 (Jesse): Owned / For Sale filter —
                // Owned is held in cargo (qty > 0).
                if (!PassesBuyableOwnership(economy.GetCargo(commodity) > 0,
                        commodityOwnershipFilter))
                {
                    continue;
                }
                commodityRows++;
                int priceHere = economy.GetPrice(commodity, currentTown);
                TownId bestBuy = economy.BestBuyTown(commodity);
                TownId bestSell = economy.BestSellTown(commodity);
                int heldQty = economy.GetCargo(commodity);
                string label = (heldQty > 0 ? "[OWNED ×" + heldQty + "] " : "")
                    + CommodityData.DisplayName(commodity)
                    + "  ·  " + ItemOrigin.ForCommodity(commodity)
                    + " — " + priceHere + " cr here   Owned in cargo: " + heldQty
                    + "\nBest buy: " + TownName(bestBuy) + " (" + economy.GetPrice(commodity, bestBuy) + " cr)"
                    + "   Best sell: " + TownName(bestSell) + " (" + economy.GetPrice(commodity, bestSell) + " cr)";

                CommodityId rowCommodity = commodity;
                GameObject rowGO = AddRow(96f);
                ItemIcons.AddIconChip(rowGO.transform, ItemIcons.ForCommodity(commodity));
                Button rowButton = rowGO.AddComponent<Button>();
                rowButton.colors = ButtonColorBlock(rowColor);
                rowButton.onClick.AddListener(delegate { SelectCommodity(rowCommodity); });
                Image rowImage = rowGO.GetComponent<Image>();
                if (rowImage != null && commodity == selectedCommodity)
                {
                    rowImage.color = rowSelectedColor;
                }
                else if (heldQty > 0)
                {
                    ApplyRowColour(rowGO, ownedRowColor);
                }
                Text info = CreateText(rowGO.transform, label, 20,
                    commodity == selectedCommodity
                        ? selectedTextColor : textColor,
                    TextAnchor.MiddleLeft);
                LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
                // Build #457 (Jesse): sell commodities right on
                // the Store row, the same way as equipment —
                // shared Qty x1/x5/x10/MAX selector, this
                // town's price, live only while held, STORE at
                // the owned Kaamo Club. The bottom trading bar
                // BUY/SELL stays as it was.
                Button sellButton = CreateButton(rowGO.transform,
                    CommoditySellLabel(rowCommodity), 20,
                    sellColor, null);
                AddFixedSize(sellButton.gameObject, 230f, 64f);
                sellButton.interactable = heldQty > 0;
                AttachHoldToBuy(sellButton,
                    () => SellCommodityQuantity(rowCommodity),
                    () => { SellCommodityQuantityQuiet(rowCommodity); UpdateCommoditySellButton(rowCommodity, sellButton); },
                    () => EconomyManager.Instance != null
                        && EconomyManager.Instance.GetCargo(rowCommodity) > 0,
                    FlushHoldBuys);
            }
            if (commodityRows == 0)
            {
                AddInfoRow(!envCategoryAll
                    ? "No " + SlotEnvironments.Label(selectedSlotEnv)
                        + " commodities here — tap ALL for every "
                        + "category. (Deep goods are Underwater; "
                        + "the rest are Space.)"
                    : commodityOwnershipFilter == VehicleOrigin.OwnershipFilter.Owned
                    ? "No owned commodities in this category yet — buy some under All or For Sale."
                    : "No commodities match the current filter.");
            }
            RefreshTradingBar();
        }

        private void ShowMissionsTab()
        {
            ClearContent();
            AddInfoRow("Mission board — " + DisplayTownName(currentTown) + ".");
            AddInfoRow("Accept up to 3 missions at once. Rewards are paid in credits and reputation.");
            if (MissionBoardUI.Instance != null)
            {
                // MissionBoardUI (W4) owns the board content; it embeds
                // itself into the host container below (BuildInto). The
                // host gives the board a fixed height inside this tab's
                // scrolling content; leaving the tab destroys the host
                // (ClearContent) and the board with it.
                GameObject hostGO = new GameObject("MissionBoardHost", typeof(RectTransform));
                hostGO.transform.SetParent(contentRoot, false);
                LayoutElement hostSize = hostGO.AddComponent<LayoutElement>();
                hostSize.minHeight = 480f;
                hostSize.flexibleWidth = 1f;
                MissionBoardUI.Instance.BuildInto(hostGO.transform, currentTown);
            }
            else
            {
                AddInfoRow("Mission board is not available yet.");
            }
        }

        // ------------------------------------------------------------------
        // Trading actions
        // ------------------------------------------------------------------

        private void SelectCommodity(CommodityId commodity)
        {
            // Build #446 (Jesse): a tapped row is the player's
            // choice — the held-commodity auto-select in
            // ShowTradingTab must not override it.
            commoditySelectionTouched = true;
            selectedCommodity = commodity;
            RefreshTabPreservingScroll();
        }

        private void SetQtyMode(int mode)
        {
            selectedQtyMode = mode;
            RefreshTradingBar();
        }

        private void RefreshTradingBar()
        {
            if (tradingBar == null || !tradingBar.activeSelf)
            {
                return;
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return;
            }
            string qtyLabel = selectedQtyMode == QtyMax ? "MAX" : "x" + selectedQtyMode;
            tradingSelectionText.text = CommodityData.DisplayName(selectedCommodity)
                + " — " + economy.GetPrice(selectedCommodity, currentTown) + " cr  (" + qtyLabel + ")"
                + "   Owned: " + economy.GetCargo(selectedCommodity);
            // Build #353 (Jesse): at the owned Kaamo Club, SELL
            // stores the selected quantity free — label it STORE
            // (x1 / x5 / MAX quantities unchanged).
            if (tradeSellButton != null)
            {
                Text sellLabel = tradeSellButton.GetComponentInChildren<Text>();
                if (sellLabel != null)
                {
                    sellLabel.text = AtKaamoStorageAccess ? "STORE" : "SELL";
                }
            }
            SetButtonColor(qty1Button, selectedQtyMode == 1 ? tabActiveColor : buttonNormal);
            SetButtonColor(qty5Button, selectedQtyMode == 5 ? tabActiveColor : buttonNormal);
            SetButtonColor(qty10Button, selectedQtyMode == 10 ? tabActiveColor : buttonNormal);
            SetButtonColor(qtyMaxButton, selectedQtyMode == QtyMax ? tabActiveColor : buttonNormal);
        }

        /// <summary>2026-12-07 (Jesse, build #238): the commodity
        /// buy itself — spend + cargo, nothing else. Shared by the
        /// tap (full buy) and the hold repeat (quiet buy) so the
        /// two paths can never drift apart. Returns true when a
        /// purchase happened. Does NOT refresh anything — the caller
        /// does that. TradeBuy has no save call (commodity cargo
        /// persists via dock / autosave / manual save), so the quiet
        /// buy only skips the tab rebuild.</summary>
        private bool TradeBuyCore()
        {
            EconomyManager economy = EconomyManager.Instance;
            GameManager gameManager = GameManager.Instance;
            if (economy == null || gameManager == null)
            {
                return false;
            }
            int qty = TradeQtyForBuy();
            if (qty <= 0)
            {
                // Build #417 (Jesse): name the cargo-full case
                // plainly instead of folding it into credits.
                if (economy.CargoUsed >= economy.CargoCapacity)
                {
                    ShowMessage("Cargo full — your hold is full ("
                        + economy.CargoUsed + " / " + economy.CargoCapacity
                        + " t). Sell or store cargo first.");
                }
                else
                {
                    ShowMessage("Cannot buy: not enough credits or no cargo room.");
                }
                return false;
            }
            if (economy.Buy(selectedCommodity, currentTown, qty))
            {
                ShowMessage("Bought " + qty + "x " + CommodityData.DisplayName(selectedCommodity) + ".");
                return true;
            }
            ShowMessage("Could not buy " + CommodityData.DisplayName(selectedCommodity) + " — check credits and cargo room.");
            return false;
        }

        private void TradeBuy()
        {
            TradeBuyCore();
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        /// <summary>2026-12-07 (Jesse, build #238): the hold-repeat
        /// commodity buy. No tab rebuild — the trading bar is a
        /// persistent fixed sibling (never rebuilt by RefreshTab),
        /// so RefreshTradingBar shows the selected commodity's Owned
        /// count live while the hold runs. The commodity rows in the
        /// scrolling list go stale during the hold and are rebuilt
        /// by the flush at hold end.</summary>
        private void TradeBuyRepeat()
        {
            if (TradeBuyCore())
            {
                holdDirtyTrading = true;
            }
            RefreshTradingBar();
            RefreshHeader();
        }

        /// <summary>Build #362 (Jesse): true while the garage is
        /// open at the Kaamo Club station hangar (Jackpot, Kaamo
        /// world) in either state — the Storage tab (with the
        /// owned / pirates-present toggle) shows only here.</summary>
        private bool AtKaamoClub
        {
            get
            {
                return currentTown == TownId.KaamoJackpot
                    && GameManager.CurrentWorld == WorldId.Kaamo;
            }
        }

        /// <summary>2026-12-11 (build #349, Jesse): selling at the
        /// player's own Kaamo Club moves the item into Kaamo
        /// storage with no credits either way (sell pays nothing,
        /// take-back is free). Build #362: that access is kept in
        /// pirates-present state once the club has been owned
        /// (StorageAccessGranted); before the club has ever been
        /// owned, selling here is a normal sale. Everywhere else
        /// selling is unchanged.</summary>
        // Build #499 (Jesse): the Thynome SPACE station gets
        // the same free storage setup as the Kaamo Club —
        // STORE moves items in with no credits, taking back
        // is free. Station only: the ground Thynome Port
        // town twins the station's TownId, so IsInSpace
        // tells them apart (the Kaamo station/ground twin
        // rule in GarageZone). No ownership gate — Thynome
        // station storage is always available.
        private bool AtThynomeStation
        {
            get
            {
                return currentTown == TownId.ThynomePort
                    && GameManager.CurrentWorld == WorldId.Thynome
                    && JumpGateSystem.IsInSpace;
            }
        }

        private bool AtKaamoStorageAccess
        {
            get
            {
                return (AtKaamoClub
                    && KaamoPirateOutposts.StorageAccessGranted)
                    || AtThynomeStation;
            }
        }

        /// <summary>Build #457 (Jesse): tons one row-SELL tap
        /// takes at the chosen quantity — MAX is everything
        /// held, a fixed quantity caps at the hold (as
        /// TradeQtyForSell, for any commodity, not just the
        /// selected one).</summary>
        private int CommoditySellQty(CommodityId commodity)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return 0;
            }
            int held = economy.GetCargo(commodity);
            return selectedQtyMode == QtyMax
                ? held
                : Math.Min(selectedQtyMode, held);
        }

        /// <summary>Build #457: commodity row SELL label with
        /// the chosen quantity and total at this town's
        /// price, mirroring GearSellLabel. At the owned
        /// Kaamo Club it reads STORE (own station, no
        /// credits).</summary>
        private string CommoditySellLabel(CommodityId commodity)
        {
            EconomyManager economy = EconomyManager.Instance;
            int priceHere = economy != null
                ? economy.GetPrice(commodity, currentTown) : 0;
            if (AtKaamoStorageAccess)
            {
                int storeQty = CommoditySellQty(commodity);
                return selectedQtyMode == 1
                    ? "STORE"
                    : selectedQtyMode == QtyMax
                        ? "STORE MAX x" + storeQty
                        : "STORE x" + selectedQtyMode;
            }
            if (selectedQtyMode == 1)
            {
                return "SELL " + priceHere + " cr";
            }
            if (selectedQtyMode == QtyMax)
            {
                int qty = CommoditySellQty(commodity);
                return qty > 0
                    ? "SELL MAX x" + qty + " \u00b7 "
                        + ((long)qty * priceHere) + " cr"
                    : "SELL MAX \u00b7 " + priceHere + " cr ea";
            }
            return "SELL x" + selectedQtyMode + " \u00b7 "
                + ((long)selectedQtyMode * priceHere) + " cr";
        }

        private void UpdateCommoditySellButton(
            CommodityId commodity, Button sellButton)
        {
            if (sellButton == null)
            {
                return;
            }
            Text sellLabel =
                sellButton.GetComponentInChildren<Text>();
            if (sellLabel != null)
            {
                sellLabel.text = CommoditySellLabel(commodity);
            }
            EconomyManager economy = EconomyManager.Instance;
            sellButton.interactable = economy != null
                && economy.GetCargo(commodity) > 0;
        }

        /// <summary>Build #457 (Jesse): the commodity row
        /// sell itself — sell the chosen quantity at this
        /// town's price (or move it to storage at the owned
        /// Kaamo Club), exactly the TradeSell rules for any
        /// row. Does NOT refresh — the caller does that.
        /// False when nothing is held.</summary>
        private bool SellCommodityCore(CommodityId commodity,
            out int qty)
        {
            qty = CommoditySellQty(commodity);
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null || qty <= 0)
            {
                ShowMessage("Nothing to sell — no "
                    + CommodityData.DisplayName(commodity)
                    + " in your hold.");
                return false;
            }
            if (AtKaamoStorageAccess)
            {
                if (KaamoClubStorage.StoreSoldCommodity(
                        commodity, qty))
                {
                    ShowMessage("Moved " + qty + "x "
                        + CommodityData.DisplayName(commodity)
                        + " to your Kaamo Club storage. No "
                        + "credits — it's your station.");
                    return true;
                }
                ShowMessage("Could not move "
                    + CommodityData.DisplayName(commodity)
                    + " to storage.");
                return false;
            }
            if (economy.Sell(commodity, currentTown, qty))
            {
                ShowMessage("Sold " + qty + "x "
                    + CommodityData.DisplayName(commodity)
                    + " for " + ((long)qty
                        * economy.GetPrice(commodity,
                            currentTown)) + " cr.");
                return true;
            }
            ShowMessage("Could not sell "
                + CommodityData.DisplayName(commodity) + ".");
            return false;
        }

        /// <summary>Build #457: full row sell (tap) —
        /// header + tab rebuild, like TradeSell. When the
        /// sale empties the selected commodity, selection
        /// advances to the next held one (build #446).</summary>
        private void SellCommodityQuantity(
            CommodityId commodity)
        {
            if (!SellCommodityCore(commodity, out int qty))
            {
                return;
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null
                && economy.GetCargo(selectedCommodity) <= 0)
            {
                for (int c = 0;
                    c < CommodityData.CommodityCount; c++)
                {
                    if (economy.GetCargo((CommodityId)c) > 0)
                    {
                        selectedCommodity = (CommodityId)c;
                        break;
                    }
                }
            }
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        /// <summary>Build #457: hold-repeat row sell —
        /// quiet, like TradeBuyRepeat; FlushHoldBuys
        /// rebuilds once at hold end.</summary>
        private void SellCommodityQuantityQuiet(
            CommodityId commodity)
        {
            if (SellCommodityCore(commodity, out int qty))
            {
                holdDirtyTrading = true;
            }
            RefreshTradingBar();
            RefreshHeader();
        }

        private void TradeSell()
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return;
            }
            int qty = TradeQtyForSell();
            if (qty <= 0)
            {
                // Build #446 (Jesse): name the unheld selection
                // instead of a bare "Nothing to sell." while
                // the hold has other goods.
                ShowMessage(economy.CargoUsed > 0
                    ? "Nothing to sell — "
                        + CommodityData.DisplayName(selectedCommodity)
                        + " is not in your hold. Tap a commodity "
                        + "you own, or sell from the Cargo tab."
                    : "Nothing to sell — your cargo hold is empty.");
                return;
            }
            if (AtKaamoStorageAccess)
            {
                if (KaamoClubStorage.StoreSoldCommodity(selectedCommodity, qty))
                {
                    ShowMessage("Moved " + qty + "x " + CommodityData.DisplayName(selectedCommodity)
                        + " to your Kaamo Club storage. No credits — it's your station.");
                }
                else
                {
                    ShowMessage("Could not move " + CommodityData.DisplayName(selectedCommodity) + " to storage.");
                }
            }
            else if (economy.Sell(selectedCommodity, currentTown, qty))
            {
                ShowMessage("Sold " + qty + "x " + CommodityData.DisplayName(selectedCommodity) + ".");
            }
            else
            {
                ShowMessage("Could not sell " + CommodityData.DisplayName(selectedCommodity) + ".");
            }
            // Build #446 (Jesse): when that sale emptied the
            // selected commodity, advance to the next held
            // one so SELL keeps working through the hold.
            if (economy.GetCargo(selectedCommodity) <= 0)
            {
                for (int c = 0;
                    c < CommodityData.CommodityCount; c++)
                {
                    if (economy.GetCargo((CommodityId)c) > 0)
                    {
                        selectedCommodity = (CommodityId)c;
                        break;
                    }
                }
            }
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        /// <summary>v611 (Jesse): gear copies SELL/STORE
        /// ALL CARGO moves, keyed "W|id" / "E|id" — per item
        /// max(unequipped spare copies fleet-wide,
        /// tractor-recovered copies in the hold). Looted
        /// hold tonnage is reported separately; spares
        /// themselves weigh nothing in the hold.</summary>
        private Dictionary<string, int> SellAllGearTargets(
            EconomyManager economy, out int lootedTons)
        {
            lootedTons = 0;
            Dictionary<string, int> targets =
                new Dictionary<string, int>();
            foreach (WeaponDef def in WeaponCatalogue.All)
            {
                if (def == null) continue;
                int spare = UnequippedWeaponCount(def);
                if (spare > 0) targets["W|" + def.Id] = spare;
            }
            for (int i = 0; i < EquipmentCatalogue.All.Length; i++)
            {
                EquipmentDef def = EquipmentCatalogue.All[i];
                if (def == null) continue;
                int spare = UnequippedEquipmentCount(def);
                if (spare > 0) targets["E|" + def.Id] = spare;
            }
            Dictionary<string, int> lootedCounts =
                new Dictionary<string, int>();
            List<LootedCargoEntry> looted =
                economy.LootedCargoSnapshot();
            for (int i = 0; i < looted.Count; i++)
            {
                lootedTons += looted[i].tons;
                string key = (looted[i].isWeapon ? "W|" : "E|")
                    + looted[i].id;
                int n;
                lootedCounts.TryGetValue(key, out n);
                lootedCounts[key] = n + 1;
            }
            foreach (KeyValuePair<string, int> entry
                in lootedCounts)
            {
                int existing;
                targets.TryGetValue(entry.Key, out existing);
                targets[entry.Key] =
                    Math.Max(existing, entry.Value);
            }
            return targets;
        }

        /// <summary>v565 (Jesse): total value of ALL cargo in
        /// the hold at this town's prices — every commodity
        /// plus every tractor-recovered weapon/equipment copy
        /// at its full buy-price refund — with the counts for
        /// the STORE ALL CARGO / SELL ALL CARGO row.</summary>
        private long CargoAllValue(EconomyManager economy,
            out int types, out int tons,
            out int gearCopies, out int gearTons)
        {
            types = 0;
            tons = 0;
            gearCopies = 0;
            gearTons = 0;
            long total = 0;
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                int qty = economy.GetCargo(commodity);
                if (qty <= 0) continue;
                types++;
                tons += qty;
                total += (long)economy.GetPrice(commodity,
                    currentTown) * qty;
            }
            // v611 (Jesse, 2026-12-29): SELL ALL CARGO also
            // takes every unequipped owned weapon/equipment
            // spare — the "IN CARGO (NOT FITTED)" list. Those
            // spares carry no hold tonnage, so cargo read
            // 0 t while they still listed as cargo and
            // sell-all left them behind. Per item the target
            // is max(spare copies, recovered copies): copies
            // are fungible, so that clears both the spare
            // list and the recovered-gear ledger without
            // double-counting, and fitted bought gear stays
            // fitted (only recovered copies beyond the
            // spares are unequipped first, as before).
            Dictionary<string, int> targets =
                SellAllGearTargets(economy, out gearTons);
            foreach (KeyValuePair<string, int> entry in targets)
            {
                gearCopies += entry.Value;
                string id = entry.Key.Substring(2);
                if (entry.Key.StartsWith("W|"))
                {
                    WeaponDef def = WeaponCatalogue.Find(id);
                    if (def != null)
                        total += (long)def.Price * entry.Value;
                }
                else
                {
                    EquipmentDef def =
                        EquipmentCatalogue.Find(id);
                    if (def != null)
                        total += (long)def.Price * entry.Value;
                }
            }
            return total;
        }

        /// <summary>v565 (Jesse): STORE ALL CARGO at the
        /// Kaamo Club space station / Thynome station, and
        /// SELL ALL CARGO everywhere else — one button at the
        /// top of the Cargo page moving the WHOLE hold at
        /// once (commodities + recovered gear), with a
        /// two-tap confirmation (tap once to arm, tap
        /// CONFIRM to go) so one accidental tap cannot empty
        /// the hold. Storing is free, no credits either way,
        /// exactly like every other store at those stations;
        /// selling pays this town's commodity prices plus the
        /// full buy-price refund for recovered gear.</summary>
        private void AddSellAllCommoditiesRow(
            EconomyManager economy)
        {
            int types;
            int tons;
            int gearCopies;
            int gearTons;
            long total = CargoAllValue(economy,
                out types, out tons,
                out gearCopies, out gearTons);
            bool storeHere = AtKaamoStorageAccess;
            string stationName = AtThynomeStation
                ? "the Thynome station" : "your Kaamo Club";
            bool hasCargo = types > 0 || gearCopies > 0;
            string breakdown = types
                + (types == 1 ? " commodity type" : " commodity types")
                + " · " + tons + " t"
                + (gearCopies > 0
                    ? " · " + gearCopies
                        + " unequipped/recovered gear "
                        + (gearCopies == 1 ? "copy" : "copies")
                        + (gearTons > 0
                            ? " · " + gearTons + " t in hold"
                            : " · spares, no hold tonnage")
                    : "");
            GameObject rowGO = AddRow(84f);
            Text info = CreateText(rowGO.transform,
                !hasCargo
                    ? "No cargo in the hold to "
                        + (storeHere ? "store." : "sell.")
                    : (storeHere
                        ? "Store ALL cargo in the hold at "
                            + stationName + " at once (no credits)."
                        : "Sell ALL cargo in the hold at "
                            + DisplayTownName(currentTown)
                            + " prices.")
                        + "\n" + breakdown
                        + (storeHere ? ""
                            : " · +" + total.ToString("N0")
                                + " cr")
                        + (gearCopies > 0
                            ? "\nIncludes every unequipped owned "
                                + "weapon/equipment spare; "
                                + "fitted gear stays fitted."
                            : ""),
                20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize =
                info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            bool armed = sellAllCommoditiesArmed && hasCargo;
            Button button = CreateButton(rowGO.transform,
                armed
                    ? (storeHere ? "CONFIRM STORE ALL CARGO"
                        : "CONFIRM SELL ALL CARGO")
                    : (storeHere ? "STORE ALL CARGO"
                        : "SELL ALL CARGO"),
                20, armed ? closeColor : sellColor,
                delegate
                {
                    if (!sellAllCommoditiesArmed)
                    {
                        sellAllCommoditiesArmed = true;
                        RefreshTabPreservingScroll();
                        ShowMessage(storeHere
                            ? "Tap CONFIRM STORE ALL CARGO to "
                                + "move all cargo (" + breakdown
                                + ") into storage at "
                                + stationName + "."
                            : "Tap CONFIRM SELL ALL CARGO to "
                                + "sell all cargo (" + breakdown
                                + ") for +" + total.ToString("N0")
                                + " cr.");
                        return;
                    }
                    sellAllCommoditiesArmed = false;
                    SellAllCargoCommodities();
                });
            AddFixedSize(button.gameObject, 360f, 64f);
            button.interactable = hasCargo;
        }

        /// <summary>Build #446 (Jesse): sell (or at the owned
        /// Kaamo Club, store) every ton of one commodity in
        /// the hold, from its Cargo row. Any commodity —
        /// stock, origin and filters never gate selling what
        /// you already hold.</summary>
        private void SellCargoCommodity(CommodityId commodity)
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null) return;
            sellAllCommoditiesArmed = false;
            int qty = economy.GetCargo(commodity);
            if (qty <= 0)
            {
                ShowMessage("Nothing to sell — no "
                    + CommodityData.DisplayName(commodity)
                    + " in your hold.");
                RefreshTabPreservingScroll();
                return;
            }
            if (AtKaamoStorageAccess)
            {
                if (KaamoClubStorage.StoreSoldCommodity(
                    commodity, qty))
                {
                    ShowMessage("Moved " + qty + "x "
                        + CommodityData.DisplayName(commodity)
                        + " to your Kaamo Club storage. "
                        + "No credits — it's your station.");
                }
                else
                {
                    ShowMessage("Could not move "
                        + CommodityData.DisplayName(commodity)
                        + " to storage.");
                }
            }
            else
            {
                long gain = (long)economy.GetPrice(commodity,
                    currentTown) * qty;
                if (economy.Sell(commodity, currentTown, qty))
                {
                    ShowMessage("Sold " + qty + "x "
                        + CommodityData.DisplayName(commodity)
                        + " for +" + gain.ToString("N0")
                        + " cr.");
                }
                else
                {
                    ShowMessage("Could not sell "
                        + CommodityData.DisplayName(commodity)
                        + ".");
                }
            }
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        /// <summary>v565 (Jesse): store (at the Kaamo Club
        /// space station / Thynome station) or sell
        /// (everywhere else) ALL cargo at once — every
        /// commodity ton plus every tractor-recovered
        /// weapon/equipment copy in the hold. Recovered gear
        /// moves up to its looted copies in the hold, fitted
        /// copies unequipped first exactly as the per-row
        /// SELL does (build #459); storing releases
        /// the copies' cargo tonnage (the storage store) and
        /// selling does too (RemoveOwnedCopies).</summary>
        private void SellAllCargoCommodities()
        {
            if (progressBusy) return;
            StartCoroutine(RunWithProgress(
                AtKaamoStorageAccess ? "STORING ALL CARGO" : "SELLING ALL CARGO",
                SellAllCargoRoutine()));
        }
        private IEnumerator SellAllCargoRoutine()
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null) yield break;
            bool storeHere = AtKaamoStorageAccess;
            string stationName = AtThynomeStation
                ? "the Thynome station" : "your Kaamo Club";
            int types = 0;
            int tons = 0;
            int gearMoved = 0;
            int gearTons = 0;
            int gearLeft = 0;
            long gain = 0;
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                int qty = economy.GetCargo(commodity);
                if (qty <= 0) continue;
                if (storeHere)
                {
                    if (!KaamoClubStorage.StoreSoldCommodity(
                        commodity, qty))
                    {
                        continue;
                    }
                }
                else
                {
                    long line = (long)economy.GetPrice(
                        commodity, currentTown) * qty;
                    if (!economy.Sell(commodity, currentTown,
                        qty))
                    {
                        continue;
                    }
                    gain += line;
                }
                types++;
                tons += qty;
                SetProgress(0.4f * (c + 1) / CommodityData.CommodityCount);
                yield return null;
            }
            // v611 (Jesse): unequipped spares + recovered
            // gear, grouped by item. Target per item is
            // max(spare copies, recovered copies) — see
            // SellAllGearTargets — so the "IN CARGO (NOT
            // FITTED)" spares sell/store too, not only the
            // tractor-recovered copies in the hold.
            int lootedTonsTotal;
            Dictionary<string, int> gearTargets =
                SellAllGearTargets(economy,
                    out lootedTonsTotal);
            List<LootedCargoEntry> looted =
                economy.LootedCargoSnapshot();
            List<string> order = new List<string>();
            Dictionary<string, List<LootedCargoEntry>> byItem =
                new Dictionary<string, List<LootedCargoEntry>>();
            for (int i = 0; i < looted.Count; i++)
            {
                string key = (looted[i].isWeapon ? "W|" : "E|")
                    + looted[i].id;
                List<LootedCargoEntry> list;
                if (!byItem.TryGetValue(key, out list))
                {
                    list = new List<LootedCargoEntry>();
                    byItem[key] = list;
                    order.Add(key);
                }
                list.Add(looted[i]);
            }
            foreach (string key in gearTargets.Keys)
            {
                if (!byItem.ContainsKey(key))
                {
                    byItem[key] =
                        new List<LootedCargoEntry>();
                    order.Add(key);
                }
            }
            bool weaponsMoved = false;
            bool equipmentMoved = false;
            for (int i = 0; i < order.Count; i++)
            {
                List<LootedCargoEntry> copies = byItem[order[i]];
                bool isWeapon = order[i].StartsWith("W|");
                string id = order[i].Substring(2);
                int price = 0;
                int cap = gearTargets[order[i]];
                // v568 (Jesse, sell-all left recovered gear
                // behind): the spare rule counts fitted copies
                // across the WHOLE fleet, which can meet or
                // exceed the owned copies, so capping at
                // unequipped copies alone stranded every
                // recovered copy in the hold. Mirror the
                // per-row SELL rule (build #459): cap at the
                // looted copies in the hold and at the owned
                // copies, unequip fitted copies anywhere
                // until that many are spare, then move them.
                if (isWeapon)
                {
                    WeaponDef def = WeaponCatalogue.Find(id);
                    if (def == null) { gearLeft += cap; continue; }
                    price = def.Price;
                    cap = Math.Min(cap,
                        WeaponLoadoutStore.OwnedCount(id));
                    while (UnequippedWeaponCount(def) < cap
                        && UnequipWeaponCopyAnywhere(id))
                    {
                    }
                    cap = Math.Min(cap,
                        UnequippedWeaponCount(def));
                }
                else
                {
                    EquipmentDef def = EquipmentCatalogue.Find(id);
                    if (def == null) { gearLeft += cap; continue; }
                    price = def.Price;
                    cap = Math.Min(cap,
                        EquipmentLoadoutStore.OwnedCount(id));
                    while (UnequippedEquipmentCount(def) < cap
                        && UnequipEquipmentCopyAnywhere(id))
                    {
                    }
                    cap = Math.Min(cap,
                        UnequippedEquipmentCount(def));
                }
                if (cap <= 0) { gearLeft += gearTargets[order[i]]; continue; }
                int moved = storeHere
                    ? (isWeapon
                        ? KaamoClubStorage.StoreWeaponQuantity(id, cap)
                        : KaamoClubStorage.StoreEquipmentQuantity(id, cap))
                    : (isWeapon
                        ? WeaponLoadoutStore.RemoveOwnedCopies(id, cap)
                        : EquipmentLoadoutStore.RemoveOwnedCopies(id, cap));
                if (moved <= 0) { gearLeft += gearTargets[order[i]]; continue; }
                if (!storeHere)
                {
                    long refund = (long)moved * price;
                    gain += refund;
                    GameManager gm = GameManager.Instance;
                    if (gm != null && refund > 0)
                    {
                        gm.AddCredits((int)Math.Min(refund,
                            int.MaxValue));
                    }
                }
                // Tonnage freed: 1 t per moved copy (v581;
                // snapshot entries are normalised to 1).
                List<int> copyTons = new List<int>();
                for (int j = 0; j < copies.Count; j++)
                    copyTons.Add(copies[j].tons);
                copyTons.Sort();
                copyTons.Reverse();
                for (int j = 0; j < moved && j < copyTons.Count; j++)
                    gearTons += copyTons[j];
                gearMoved += moved;
                gearLeft += gearTargets[order[i]] - moved;
                if (isWeapon) weaponsMoved = true;
                else equipmentMoved = true;
                SetProgress(0.4f + 0.6f * (i + 1) / Mathf.Max(1, order.Count));
                yield return null;
            }
            if (weaponsMoved || equipmentMoved)
            {
                // Storage moves do not bump the store versions —
                // drop cached spare counts, then persist gear.
                unequippedCache.Clear();
                unequippedCacheVersion = -1;
                unequippedWeaponCache.Clear();
                unequippedWeaponCacheVersion = -1;
                if (GameManager.Instance != null)
                {
                    if (weaponsMoved)
                        GameManager.Instance.PersistWeapons();
                    if (equipmentMoved)
                        GameManager.Instance.PersistEquipment();
                }
            }
            RefreshHeader();
            RefreshTabPreservingScroll();
            string summary = types
                + (types == 1 ? " commodity type" : " commodity types")
                + ", " + tons + " t"
                + (gearMoved > 0
                    ? " + " + gearMoved
                        + " unequipped/recovered gear "
                        + (gearMoved == 1 ? "copy" : "copies")
                        + (gearTons > 0
                            ? ", " + gearTons + " t freed"
                            : "")
                    : "")
                + (gearLeft > 0
                    ? " (" + gearLeft + " gear "
                        + (gearLeft == 1 ? "copy" : "copies")
                        + " could not move)"
                    : "");
            ShowMessage(types == 0 && gearMoved == 0
                ? (gearLeft > 0
                    ? "Could not " + (storeHere ? "store" : "sell")
                        + " — " + gearLeft + " gear "
                        + (gearLeft == 1 ? "copy is" : "copies are")
                        + " still in the hold."
                    : "Nothing to " + (storeHere ? "store" : "sell")
                        + " — your cargo hold is empty.")
                : storeHere
                    ? "Stored all cargo (" + summary
                        + ") at " + stationName
                        + ". No credits."
                    : "Sold all cargo (" + summary
                        + ") for +" + gain.ToString("N0")
                        + " cr.");
        }

        private int TradeQtyForBuy()
        {
            EconomyManager economy = EconomyManager.Instance;
            GameManager gameManager = GameManager.Instance;
            if (economy == null || gameManager == null)
            {
                return 0;
            }
            int price = economy.GetPrice(selectedCommodity, currentTown);
            if (price <= 0)
            {
                return 0;
            }
            // 2026-11-29: Credits is long now; clamp the quotient to
            // int range (cargo capacity caps it anyway a line below).
            int affordable = (int)Math.Min(gameManager.Credits / price, int.MaxValue);
            int freeSpace = economy.CargoCapacity - economy.CargoUsed;
            int maxBuyable = Mathf.Max(0, Math.Min(affordable, freeSpace));
            // Build #365: a fixed quantity (x5 / x10) the player
            // cannot fully afford or stow buys the buyable subset
            // instead of failing outright; MAX buys all buyable.
            return selectedQtyMode == QtyMax
                ? maxBuyable
                : Math.Min(selectedQtyMode, maxBuyable);
        }

        private int TradeQtyForSell()
        {
            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                return 0;
            }
            if (selectedQtyMode == QtyMax)
            {
                return economy.GetCargo(selectedCommodity);
            }
            return Mathf.Min(selectedQtyMode, economy.GetCargo(selectedCommodity));
        }

        // ------------------------------------------------------------------
        // Garage actions
        // ------------------------------------------------------------------

        // ------------------------------------------------------------------
        // Hangar preview (2026-11-30, Jesse — try before you buy)
        // ------------------------------------------------------------------

        /// <summary>
        /// Clears any hangar preview. Called after every action that
        /// respawns the player vehicle (buy / switch / sell) — the
        /// preview is parented to the old vehicle, so it must go
        /// before the new one is featured — and by CloseGarage via
        /// HangarView.Hide.
        /// </summary>
        private void ClearHangarPreview()
        {
            if (hangarView != null)
            {
                hangarView.ClearPreview();
            }
        }

        /// <summary>
        /// Tap on a built-in vehicle's name in the Vehicles tab.
        /// Unowned: preview it in the hangar (tap again to close the
        /// preview). Owned, not current: switch to it for real, the
        /// same as the SWITCH button. Current: put your own vehicle
        /// back centre stage after a preview. Nothing here spends
        /// credits or changes the save.
        /// 2026-12-01 (Jesse): the list rebuilds here preserve the
        /// scroll position, so the tapped row stays visible — plain
        /// RefreshTab() jumped the list back to the top.
        /// </summary>
        private void OnVehicleRowTapped(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            if (IsOwned(id))
            {
                if (id == gameManager.CurrentVehicle && ModManager.SelectedModId == null)
                {
                    if (hangarView != null && hangarView.IsPreviewing)
                    {
                        hangarView.ClearPreview();
                        ShowMessage("Showing your " + VehicleData.Get(id).DisplayName + ".");
                        RefreshTabPreservingScroll();
                    }
                    return;
                }
                SwitchVehicle(id);
                return;
            }
            if (hangarView == null || !hangarView.IsShown)
            {
                ShowMessage("The hangar view is not available, so this vehicle cannot be previewed.");
                return;
            }
            if (hangarView.PreviewVehicleId == id)
            {
                hangarView.ClearPreview();
                ShowMessage("Preview closed.");
                RefreshTabPreservingScroll();
                return;
            }
            if (hangarView.ShowPreview(id))
            {
                ShowMessage("Previewing the " + VehicleData.Get(id).DisplayName + " — tap BUY to own it.");
            }
            else
            {
                ShowMessage("Could not preview the " + VehicleData.Get(id).DisplayName + ".");
            }
            RefreshTabPreservingScroll();
        }

        /// <summary>
        /// Tap on a mod vehicle's name: same rules as
        /// OnVehicleRowTapped — unowned mods preview, owned mods
        /// switch, the selected mod puts your own vehicle back.
        /// </summary>
        private void OnModRowTapped(ModVehicleDef def)
        {
            if (def == null)
            {
                return;
            }
            if (ModManager.IsOwned(def.Id))
            {
                if (ModManager.SelectedModId == def.Id)
                {
                    if (hangarView != null && hangarView.IsPreviewing)
                    {
                        hangarView.ClearPreview();
                        ShowMessage("Showing your " + def.DisplayName + ".");
                        RefreshTabPreservingScroll();
                    }
                    return;
                }
                SwitchModVehicle(def);
                return;
            }
            if (hangarView == null || !hangarView.IsShown)
            {
                ShowMessage("The hangar view is not available, so this vehicle cannot be previewed.");
                return;
            }
            if (hangarView.PreviewModId == def.Id)
            {
                hangarView.ClearPreview();
                ShowMessage("Preview closed.");
                RefreshTabPreservingScroll();
                return;
            }
            if (hangarView.ShowPreviewMod(def))
            {
                ShowMessage("Previewing the " + def.DisplayName + " — tap "
                    + (def.Price > 0 ? "BUY" : "GET") + " to own it.");
            }
            else
            {
                ShowMessage("Could not preview the " + def.DisplayName + ".");
            }
            RefreshTabPreservingScroll();
        }

        // Build #416 (Jesse): docking fee + docked location.
        // Leaving your vehicle docked at a station/garage you do
        // not own, to fly a different one, costs a docking fee —
        // every switch, including switching back (the vehicle you
        // leave that time is docked there instead). Your own
        // Kaamo Club is free. The left vehicle REMAINS docked
        // there: its location is saved, shown on its hangar row,
        // and it can only be switched to / sold at that
        // station/garage — it never disappears or teleports.
        // Fee amount is Jewel's call: 100 cr (the respawn fee);
        // short credits pay what is available, never blocking
        // the switch.
        // 2026-12-25 (Jesse): no fee for storing or taking
        // the Cloud Cutter from a hangar — switching away
        // from it (leaving/storing it docked, including when
        // buying another vehicle) and switching/buying to
        // it (taking it, docking the vehicle left behind)
        // are both free at every hangar. Storage-tab
        // STORE/TAKE was already free. Every other vehicle
        // keeps the docking fee above.
        // 2026-12-25 (Jesse): same for the 1989 Batmobile —
        // storing/taking it at a hangar is free too.
        private const int DockingFee = 100;

        private TownId? DockedTownOf(VehicleId id)
        {
            VehicleSaveData entry = OwnedEntry(id);
            return entry != null && entry.dockedTownPlusOne > 0
                ? (TownId)(entry.dockedTownPlusOne - 1) : (TownId?)null;
        }

        private TownId? DockedTownOfMod(ModVehicleDef def)
        {
            int value = ModManager.DockedTownPlusOne(def.Id);
            return value > 0 ? (TownId)(value - 1) : (TownId?)null;
        }

        private bool RefuseIfDockedElsewhere(string name, TownId? docked)
        {
            if (docked.HasValue && docked.Value != currentTown)
            {
                ShowMessage("Your " + name + " is docked at "
                    + DisplayTownName(docked.Value)
                    + " — it stays there. Travel there to switch to it.");
                return true;
            }
            return false;
        }

        /// <summary>Docks the vehicle being left at this
        /// station/garage and charges the fee when it is not
        /// owned. Returns the message suffix.</summary>
        private string DockCurrentVehicleHere(
            VehicleId? targetVehicle = null)
        {
            return DockCurrentVehicle(false, targetVehicle);
        }

        /// <summary>Build #506 (Jesse): buying a new vehicle
        /// sends the old/current vehicle straight to the
        /// Kaamo Club station when the player owns the club;
        /// if they do not own it, the old vehicle remains
        /// docked at the station where the new one was
        /// bought. Switching (not buying) is unchanged.</summary>
        private string DockCurrentVehicleOnPurchase(
            VehicleId? targetVehicle = null)
        {
            return DockCurrentVehicle(true, targetVehicle);
        }

        private string DockCurrentVehicle(bool purchase,
            VehicleId? targetVehicle = null)
        {
            GameManager gameManager = GameManager.Instance;
            bool sendToKaamo = purchase && KaamoPirateOutposts.IsOwned;
            TownId dockTown = sendToKaamo
                ? TownId.KaamoJackpot : currentTown;
            string leftName;
            if (!string.IsNullOrEmpty(ModManager.SelectedModId))
            {
                ModVehicleDef def = ModManager.FindDef(ModManager.SelectedModId);
                leftName = def != null ? def.DisplayName : "vehicle";
                ModManager.SetDockedTownPlusOne(
                    ModManager.SelectedModId, (int)dockTown + 1);
            }
            else
            {
                leftName = VehicleData.Get(gameManager.CurrentVehicle).DisplayName;
                VehicleSaveData entry = OwnedEntry(gameManager.CurrentVehicle);
                if (entry != null)
                {
                    entry.dockedTownPlusOne = (int)dockTown + 1;
                }
            }
            if (sendToKaamo)
            {
                return " Your " + leftName + " is now docked at your "
                    + "Kaamo Club station — no docking fee, it's your station.";
            }
            if (AtKaamoStorageAccess)
            {
                return " Your " + leftName + " stays docked at "
                    + (AtThynomeStation
                        ? "the Thynome station"
                        : "your Kaamo Club")
                    + " — no docking fee.";
            }
            bool leavingFreeVehicle =
                string.IsNullOrEmpty(ModManager.SelectedModId)
                && (gameManager.CurrentVehicle == VehicleId.CloudCutter
                    || gameManager.CurrentVehicle == VehicleId.Batmobile);
            bool takingFreeVehicle = targetVehicle.HasValue
                && (targetVehicle.Value == VehicleId.CloudCutter
                    || targetVehicle.Value == VehicleId.Batmobile);
            if (leavingFreeVehicle || takingFreeVehicle)
            {
                string freeName = (takingFreeVehicle
                    && targetVehicle.Value == VehicleId.Batmobile)
                    || (leavingFreeVehicle
                    && gameManager.CurrentVehicle == VehicleId.Batmobile)
                    ? "the 1989 Batmobile" : "the Cloud Cutter";
                return " Your " + leftName + " stays docked at "
                    + DisplayTownName(currentTown)
                    + " — no docking fee for storing/taking "
                    + freeName + ".";
            }
            int fee = (int)System.Math.Min(DockingFee, gameManager.Credits);
            if (fee > 0)
            {
                gameManager.SpendCredits(fee);
            }
            return " Docking fee " + fee + " cr — your " + leftName
                + " stays docked at " + DisplayTownName(currentTown) + ".";
        }

        // 2026-12-08 (build #261): internal so the lounge's
        // special-ship offer buys through the garage's own path.
        internal void BuyVehicle(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            if (IsOwned(id))
            {
                ShowMessage("You already own that vehicle.");
                return;
            }
            VehicleData data = VehicleData.Get(id);
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null && economy.CargoUsed > data.CargoCapacity)
            {
                ShowMessage("Your cargo (" + economy.CargoUsed + ") will not fit in the "
                    + data.DisplayName + " (" + data.CargoCapacity + "). Sell cargo first.");
                return;
            }
            int price = GarageStock.EffectivePrice(id, currentTown);
            if (!gameManager.SpendCredits(price))
            {
                ShowMessage("Not enough credits for the " + data.DisplayName + ".");
                return;
            }
            string dockNote = DockCurrentVehicleOnPurchase(id);
            // A fresh vehicle starts with no upgrades.
            gameManager.OwnedVehicles.Add(new VehicleSaveData { id = id, engineLv = 0, armorLv = 0, cargoLv = 0 });
            gameManager.SetCurrentVehicle(id);
            gameManager.AutosaveGame();
            ClearHangarPreview();
            ShowMessage(price <= 0
                ? "Got the " + data.DisplayName + " free at Dusthaven." + dockNote
                : "Bought the " + data.DisplayName + "." + dockNote);
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        private void SwitchVehicle(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !IsOwned(id))
            {
                return;
            }
            if (!GarageStock.IsOwnedHere(id, currentTown))
            {
                ShowMessage("Your " + VehicleData.Get(id).DisplayName
                    + " is not docked here — owned vehicles stay at "
                    + "the station where they are docked/stored.");
                return;
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null)
            {
                // Check against the TARGET vehicle's own capacity (its base
                // cargo plus its Cargo upgrades and fitted compressor),
                // not the current vehicle's.
                int targetCapacity = VehicleData.Get(id).WithUpgrades(OwnedEntry(id))
                    .WithEquipment(EquipmentLoadoutStore.KeyFor(id)).CargoCapacity;
                if (economy.CargoUsed > targetCapacity)
                {
                    ShowMessage("Your cargo (" + economy.CargoUsed + ") will not fit in the "
                        + VehicleData.Get(id).DisplayName + " (" + targetCapacity + "). Sell cargo first.");
                    return;
                }
            }
            string dockNote = DockCurrentVehicleHere(id);
            VehicleSaveData targetEntry = OwnedEntry(id);
            if (targetEntry != null)
            {
                targetEntry.dockedTownPlusOne = 0;
            }
            gameManager.SetCurrentVehicle(id);
            gameManager.AutosaveGame();
            ClearHangarPreview();
            ShowMessage("Switched to the " + VehicleData.Get(id).DisplayName + "." + dockNote);
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        private void SellVehicle(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return;
            }
            if (!IsOwned(id))
            {
                return;
            }
            if (OwnedBuiltInCount() <= 1)
            {
                ShowMessage("Cannot sell your only vehicle.");
                return;
            }
            if (RefuseIfDockedElsewhere(
                VehicleData.Get(id).DisplayName, DockedTownOf(id)))
            {
                return;
            }
            bool toStorage = AtKaamoStorageAccess;
            int refund = 0;
            if (toStorage)
            {
                // Own station: ship moves to storage, no credits.
                if (!KaamoClubStorage.StoreSoldVehicle(id))
                {
                    ShowMessage("Could not move the " + VehicleData.Get(id).DisplayName + " to storage.");
                    return;
                }
            }
            else
            {
                // The free Dusthaven starter (1989 Batmobile) has no
                // resale value — otherwise free-then-sell at
                // Dusthaven would print credits.
                refund = id == VehicleId.Batmobile ? 0
                    : Mathf.RoundToInt(VehicleData.Get(id).Price * VehicleSellRefundFraction);
                gameManager.AddCredits(refund);
                for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
                {
                    // fix1: skip null entries (bad save) instead of NREing.
                    if (gameManager.OwnedVehicles[i] != null && gameManager.OwnedVehicles[i].id == id)
                    {
                        gameManager.OwnedVehicles.RemoveAt(i);
                        break;
                    }
                }
            }
            if (gameManager.CurrentVehicle == id)
            {
                // fix1: first usable entry, never a blind [0].
                VehicleSaveData firstOwned = FirstOwnedEntry();
                if (firstOwned != null)
                {
                    gameManager.SetCurrentVehicle(firstOwned.id);
                }
            }
            ClearHangarPreview();
            ShowMessage(toStorage
                ? "Moved the " + VehicleData.Get(id).DisplayName + " to your Kaamo Club storage. No credits — it's your station."
                : "Sold the " + VehicleData.Get(id).DisplayName + " for " + refund + " cr.");
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        private void BuyModVehicle(ModVehicleDef def)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null)
            {
                return;
            }
            if (ModManager.IsOwned(def.Id))
            {
                ShowMessage("You already own that vehicle.");
                return;
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null && economy.CargoUsed > VehicleSlots.ForMod(def).Cargo)
            {
                ShowMessage("Your cargo (" + economy.CargoUsed + ") will not fit in the "
                    + def.DisplayName + " (" + VehicleSlots.ForMod(def).Cargo + "). Sell cargo first."); // envslots fixups2
                return;
            }
            if (!gameManager.SpendCredits(def.Price))
            {
                ShowMessage("Not enough credits for the " + def.DisplayName + ".");
                return;
            }
            string dockNote = DockCurrentVehicleOnPurchase();
            ModManager.MarkOwned(def.Id);
            ModManager.SetDockedTownPlusOne(def.Id, 0);
            gameManager.SetCurrentModVehicle(def.Id);
            gameManager.AutosaveGame();
            ClearHangarPreview();
            ShowMessage("Bought the " + def.DisplayName + "." + dockNote);
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        private void SwitchModVehicle(ModVehicleDef def)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null || !ModManager.IsOwned(def.Id))
            {
                return;
            }
            if (RefuseIfDockedElsewhere(def.DisplayName, DockedTownOfMod(def)))
            {
                return;
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null && economy.CargoUsed > VehicleSlots.ForMod(def).Cargo)
            {
                ShowMessage("Your cargo (" + economy.CargoUsed + ") will not fit in the "
                    + def.DisplayName + " (" + VehicleSlots.ForMod(def).Cargo + "). Sell cargo first."); // envslots fixups2
                return;
            }
            string dockNote = DockCurrentVehicleHere();
            ModManager.SetDockedTownPlusOne(def.Id, 0);
            gameManager.SetCurrentModVehicle(def.Id);
            gameManager.AutosaveGame();
            ClearHangarPreview();
            ShowMessage("Switched to the " + def.DisplayName + "." + dockNote);
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        private void SellModVehicle(ModVehicleDef def)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null || !ModManager.IsOwned(def.Id))
            {
                return;
            }
            if (TotalOwnedVehicles() <= 1)
            {
                ShowMessage("Cannot sell your only vehicle.");
                return;
            }
            if (RefuseIfDockedElsewhere(def.DisplayName, DockedTownOfMod(def)))
            {
                return;
            }
            bool toStorage = AtKaamoStorageAccess;
            int refund = 0;
            bool wasSelected = ModManager.SelectedModId == def.Id;
            if (toStorage)
            {
                if (!KaamoClubStorage.StoreSoldModVehicle(def.Id))
                {
                    ShowMessage("Could not move the " + def.DisplayName + " to storage.");
                    return;
                }
            }
            else
            {
                refund = Mathf.RoundToInt(def.Price * VehicleSellRefundFraction);
                gameManager.AddCredits(refund);
                ModManager.MarkNotOwned(def.Id);
            }
            if (wasSelected)
            {
                // Fall back to the first owned built-in (at least one
                // exists: the total-owned check above guarantees it).
                // fix1: first usable entry, never a blind [0].
                VehicleSaveData firstOwned = FirstOwnedEntry();
                if (firstOwned != null)
                {
                    gameManager.SetCurrentVehicle(firstOwned.id);
                }
            }
            ClearHangarPreview();
            ShowMessage(toStorage
                ? "Moved the " + def.DisplayName + " to your Kaamo Club storage. No credits — it's your station."
                : "Sold the " + def.DisplayName + " for " + refund + " cr.");
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        /// <summary>Build #365: upgrade levels one UPGRADE tap
        /// buys at the chosen quantity — capped at the levels
        /// remaining (MAX buys every remaining level).</summary>
        private int UpgradeLevelsForBuy(int level, int maxLevel)
        {
            int remaining = maxLevel - level;
            if (remaining <= 0)
            {
                return 0;
            }
            return selectedQtyMode == QtyMax
                ? remaining
                : Math.Min(selectedQtyMode, remaining);
        }

        private int UpgradeLevelsForDowngrade(int level)
        {
            if (level <= 0)
            {
                return 0;
            }
            return selectedQtyMode == QtyMax
                ? level
                : Math.Min(selectedQtyMode, level);
        }

        private void ApplyUpgradesLive(VehicleId id, ModVehicleDef mod)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.PlayerVehicle == null)
            {
                return;
            }
            bool isCurrent = mod != null
                ? ModManager.SelectedModId == mod.Id
                : ModManager.SelectedModId == null
                    && gameManager.CurrentVehicle == id;
            if (!isCurrent)
            {
                return;
            }
            gameManager.PlayerVehicle.SetData(mod != null
                ? mod.ToVehicleData().WithModUpgrades(mod.Id)
                    .WithEquipment(EquipmentLoadoutStore.KeyForCurrentVehicle())
                : VehicleData.Get(id).WithUpgrades(OwnedEntry(id))
                    .WithEquipment(EquipmentLoadoutStore.KeyForCurrentVehicle()));
        }

        private void BuyUpgrade(UpgradeKind kind, VehicleId id,
            ModVehicleDef mod)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            int level = GetUpgradeLevel(kind, id, mod);
            int maxLevel = UpgradeMaxLevelFor(kind, id, mod);
            if (level >= maxLevel)
            {
                ShowMessage("Already at max level.");
                return;
            }
            int levelsWanted = UpgradeLevelsForBuy(level, maxLevel);
            int levelsBought = 0;
            long spent = 0;
            while (levelsBought < levelsWanted)
            {
                int cost = UpgradeCostFor(kind, level + levelsBought);
                if (!gameManager.SpendCredits(cost))
                {
                    break;
                }
                spent += cost;
                levelsBought++;
            }
            if (levelsBought <= 0)
            {
                ShowMessage("Not enough credits for that upgrade ("
                    + UpgradeCostFor(kind, level) + " cr).");
                return;
            }
            int newLevel = level + levelsBought;
            SetUpgradeLevel(kind, id, mod, newLevel);
            ApplyUpgradesLive(id, mod);
            gameManager.AutosaveGame();
            ShowMessage(levelsBought > 1
                ? "Upgrades installed — " + kind + " level " + newLevel
                    + " (+" + levelsBought + " levels, " + spent + " cr)."
                : "Upgrade installed — " + kind + " level " + newLevel + ".");
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        /// <summary>Build #417 (Jesse): downgrade an upgrade and
        /// get the money back — full refund of every level
        /// removed. Fitted items past a lowered slot cap stay
        /// fitted until unequipped (grandfathered, build #416
        /// rule). Cargo downgrade refuses while the hold would
        /// overflow, with the cargo-full message.</summary>
        private void DowngradeUpgrade(UpgradeKind kind, VehicleId id,
            ModVehicleDef mod)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            int level = GetUpgradeLevel(kind, id, mod);
            if (level <= 0)
            {
                ShowMessage("Nothing to downgrade.");
                return;
            }
            int levels = UpgradeLevelsForDowngrade(level);
            if (kind == UpgradeKind.Cargo)
            {
                bool isCurrent = mod != null
                    ? ModManager.SelectedModId == mod.Id
                    : ModManager.SelectedModId == null
                        && gameManager.CurrentVehicle == id;
                EconomyManager economy = EconomyManager.Instance;
                if (isCurrent && economy != null
                    && economy.CargoUsed > economy.CargoCapacity - 1000 * levels)
                {
                    ShowMessage("Cargo full — downgrading cargo by "
                        + levels + " level(s) would overflow your hold ("
                        + economy.CargoUsed + " / " + economy.CargoCapacity
                        + " t). Sell or store cargo first.");
                    return;
                }
            }
            long refund = 0;
            for (int i = 0; i < levels; i++)
            {
                refund += UpgradeCostFor(kind, level - 1 - i);
            }
            int newLevel = level - levels;
            SetUpgradeLevel(kind, id, mod, newLevel);
            gameManager.AddCredits((int)Math.Min(refund, int.MaxValue));
            ApplyUpgradesLive(id, mod);
            gameManager.AutosaveGame();
            ShowMessage("Downgraded — " + kind + " level " + newLevel
                + ". Refunded " + refund + " cr.");
            RefreshHeader();
            RefreshTabPreservingScroll();
        }

        // ------------------------------------------------------------------
        // Lookups
        // ------------------------------------------------------------------

        private VehicleSaveData OwnedEntry(VehicleId id)
        {
            int index = OwnedIndex(id);
            if (index < 0)
            {
                return null;
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return null;
            }
            // fix1: the entry itself can be null (bad save) — callers
            // treat null as "not owned".
            return gameManager.OwnedVehicles[index];
        }

        /// <summary>Owned built-ins, ignoring any null entries (fix1).</summary>
        private int OwnedBuiltInCount()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return 0;
            }
            int count = 0;
            for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
            {
                if (gameManager.OwnedVehicles[i] != null)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>First usable owned built-in, or null. Never indexes
        /// [0] blindly: a null entry at [0] used to NRE the sell
        /// fallbacks (fix1).</summary>
        private VehicleSaveData FirstOwnedEntry()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return null;
            }
            // Build #416: prefer a vehicle that is here (not left
            // docked at another station/garage).
            for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
            {
                VehicleSaveData entry = gameManager.OwnedVehicles[i];
                if (entry != null && (entry.dockedTownPlusOne <= 0
                    || entry.dockedTownPlusOne - 1 == (int)currentTown))
                {
                    return entry;
                }
            }
            for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
            {
                if (gameManager.OwnedVehicles[i] != null)
                {
                    return gameManager.OwnedVehicles[i];
                }
            }
            return null;
        }

        private bool IsOwned(VehicleId id)
        {
            return OwnedIndex(id) >= 0;
        }

        private int OwnedIndex(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return -1;
            }
            for (int i = 0; i < gameManager.OwnedVehicles.Count; i++)
            {
                // fix1: skip null entries — a null used to NRE here and
                // blank the whole Vehicles tab (see ShowVehiclesTab).
                if (gameManager.OwnedVehicles[i] != null && gameManager.OwnedVehicles[i].id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        private int UpgradeLevel(VehicleId vehicle, UpgradeKind kind)
        {
            VehicleSaveData entry = OwnedEntry(vehicle);
            return entry != null ? UpgradeLevelFromEntry(entry, kind) : 0;
        }

        private int UpgradeLevelFromEntry(VehicleSaveData entry, UpgradeKind kind)
        {
            if (entry == null) return 0;
            switch (kind)
            {
                case UpgradeKind.Engine: return entry.engineLv;
                case UpgradeKind.Armor: return entry.armorLv;
                case UpgradeKind.Cargo: return entry.cargoLv;
                case UpgradeKind.Acceleration: return entry.accelLv;
                case UpgradeKind.Turn: return entry.turnLv;
                case UpgradeKind.Damage: return entry.damageLv;
                case UpgradeKind.FireRate: return entry.fireRateLv;
                case UpgradeKind.PrimarySlots: return entry.primarySlotLv;
                case UpgradeKind.SecondarySlots: return entry.secondarySlotLv;
                case UpgradeKind.TurretSlots: return entry.turretSlotLv;
                case UpgradeKind.EquipmentSlots: return entry.equipmentSlotLv;
                default: return 0;
            }
        }

        private string TownName(TownId town)
        {
            // build #390 (Dune system): Dune town names from
            // DuneData — the switch default read "Dusthaven"
            // for every Dune town.
            if (WorldData.IsGenericTown(town))
            {
                return DuneData.TownName(town);
            }
            switch (town)
            {
                case TownId.IronFlats:
                    return "Iron Flats";
                case TownId.Rustport:
                    return "Rustport";
                case TownId.OilRig:
                    return "Oil Rig";
                case TownId.SkyStation:
                    return "Sky Station";
                case TownId.WaterStation:
                    return "Water Station";
                case TownId.WaterStationNorth:
                    return "North Water Station";
                case TownId.WaterStationEast:
                    return "East Water Station";
                case TownId.WaterStationWest:
                    return "West Water Station";
                case TownId.DeepStationNorth:
                    return "North Deep Station";
                case TownId.DeepStationEast:
                    return "East Deep Station";
                case TownId.DeepStationWest:
                    return "West Deep Station";
                case TownId.DeepStationSouth:
                    return "Faithful Rebels";
                case TownId.DeepStationAbyss:
                    return "Abyss Deep Station";
                // 2026-12-07 (build #253 — Jesse: more stations
                // under the water): the six new Terran underwater
                // stations (TownIds 88-93).
                case TownId.WaterStationFarNorth:
                    return "Far North Water Station";
                case TownId.DeepStationNorthEast:
                    return "North-East Deep Station";
                case TownId.DeepStationNorthWest:
                    return "North-West Deep Station";
                case TownId.DeepStationSouthEast:
                    return "South-East Deep Station";
                case TownId.DeepStationSouthWest:
                    return "South-West Deep Station";
                case TownId.DeepStationFarSouth:
                    return "Far South Deep Station";
                case TownId.Timberfall:
                    return "Timberfall";
                case TownId.Goldfield:
                    return "Goldfield";
                case TownId.Canopy:
                    return "Canopy";
                case TownId.Frostholm:
                    return "Frostholm";
                case TownId.Stonepeak:
                    return "Stonepeak";
                case TownId.MineCentral:
                    return "Mine Central";
                case TownId.MineWestDrift:
                    return "West Drift";
                case TownId.MineEastDrift:
                    return "East Drift";
                // 2026-12-06 (build #174 — Vossk station names):
                // the Vossk mirror towns show real GoF2 Vossk
                // station names, so the two worlds are never
                // confused in the garage header or the best-buy /
                // best-sell rows (plan disambiguation rule).
                case TownId.VosskDusthaven:
                    return "B'akrram";
                case TownId.VosskIronFlats:
                    return "E'kkide";
                case TownId.VosskRustport:
                    return "Makke S'ik";
                case TownId.VosskOilRig:
                    return "A'rk Oomk";
                case TownId.VosskSkyStation:
                    return "Bak W'ok";
                case TownId.VosskWaterStation:
                    return "Vu's";
                case TownId.VosskWaterStationNorth:
                    return "Bor M'okk";
                case TownId.VosskWaterStationEast:
                    return "Bak S'ondorr";
                case TownId.VosskWaterStationWest:
                    return "Kan'Tarr";
                case TownId.VosskDeepStationNorth:
                    return "S'porrk";
                case TownId.VosskDeepStationEast:
                    return "Ukka N'ima";
                case TownId.VosskDeepStationWest:
                    return "Ekrr U'rra";
                case TownId.VosskDeepStationSouth:
                    return "K'ane";
                case TownId.VosskDeepStationAbyss:
                    return "Narsaxa";
                // 2026-12-07 (build #253): the six new Vossk
                // underwater stations (TownIds 94-99) — real GoF2
                // Vossk station names, continuing the #174 list
                // in wiki system/table order: Me'tokka, P'errka,
                // Ma'rrkka, M'Ankk, Va'lerrm, O'muarkk are the
                // next six unused names after N'arrki (the Vossk
                // space station, 23rd in order).
                case TownId.VosskWaterStationFarNorth:
                    return "Me'tokka";
                case TownId.VosskDeepStationNorthEast:
                    return "P'errka";
                case TownId.VosskDeepStationNorthWest:
                    return "Ma'rrkka";
                case TownId.VosskDeepStationSouthEast:
                    return "M'Ankk";
                case TownId.VosskDeepStationSouthWest:
                    return "Va'lerrm";
                case TownId.VosskDeepStationFarSouth:
                    return "O'muarkk";
                case TownId.VosskTimberfall:
                    return "Kkit S'ukk";
                case TownId.VosskGoldfield:
                    return "L'ikirr";
                case TownId.VosskCanopy:
                    return "S'inokk";
                case TownId.VosskFrostholm:
                    return "F'err";
                case TownId.VosskStonepeak:
                    return "B'akka";
                case TownId.VosskMineCentral:
                    return "B'errokk";
                case TownId.VosskMineWestDrift:
                    return "Ga'kkrr";
                case TownId.VosskMineEastDrift:
                    return "T'rry T'rry";
                // 2026-12-06 (build #174 — invented Void names):
                // the Void mirror towns show all-new invented
                // alien names, so the three worlds are never
                // confused in the garage header (the Vossk rule
                // above, build 17). DisplayTownName special-cases
                // the Dusthaven placeholders per world — a Void
                // space dock header reads "Zhar'vox", a Vossk one
                // "N'arrki" (the old "Dusthaven — Void" quirk is
                // gone with this build).
                case TownId.VoidDusthaven:
                    return "Xy'thar";
                case TownId.VoidIronFlats:
                    return "Nulvok";
                case TownId.VoidRustport:
                    return "Kressh'val";
                case TownId.VoidOilRig:
                    return "Thoom'ra";
                case TownId.VoidSkyStation:
                    return "Zeph'nyx";
                case TownId.VoidWaterStation:
                    return "V'lorr";
                case TownId.VoidWaterStationNorth:
                    return "Qil'thar";
                case TownId.VoidWaterStationEast:
                    return "Morr'ak";
                case TownId.VoidWaterStationWest:
                    return "Syv'nox";
                case TownId.VoidDeepStationNorth:
                    return "Drek'vul";
                case TownId.VoidDeepStationEast:
                    return "Ull'zar";
                case TownId.VoidDeepStationWest:
                    return "Nyx'tor";
                case TownId.VoidDeepStationSouth:
                    return "Vel'karr";
                case TownId.VoidDeepStationAbyss:
                    return "Vex'null";
                case TownId.VoidTimberfall:
                    return "Pyl'vok";
                case TownId.VoidGoldfield:
                    return "Grax'tul";
                case TownId.VoidCanopy:
                    return "Esh'niir";
                case TownId.VoidFrostholm:
                    return "Krov'ash";
                case TownId.VoidStonepeak:
                    return "Tal'vorn";
                case TownId.VoidMineCentral:
                    return "Oxx'vane";
                case TownId.VoidMineWestDrift:
                    return "Dusk'ral";
                case TownId.VoidMineEastDrift:
                    return "Mirr'shak";
                // 2026-12-07 (build #210 — Jesse: all-new Martian
                // names): the Mars mirror towns carry invented
                // Martian names (real Mars features / mythology).
                // Without these the default below read "Dusthaven"
                // for EVERY Mars town in the garage header and the
                // best-buy / best-sell rows.
                case TownId.MarsDusthaven:
                    return "Ares";
                case TownId.MarsIronFlats:
                    return "Tharsis";
                case TownId.MarsRustport:
                    return "Syrtis";
                case TownId.MarsOilRig:
                    return "Utopia";
                case TownId.MarsSkyStation:
                    return "Phobos";
                case TownId.MarsWaterStation:
                    return "Acidalia";
                case TownId.MarsWaterStationNorth:
                    return "Chryse";
                case TownId.MarsWaterStationEast:
                    return "Xanthe";
                case TownId.MarsWaterStationWest:
                    return "Arabia";
                case TownId.MarsDeepStationNorth:
                    return "Erebus";
                case TownId.MarsDeepStationEast:
                    return "Jezero";
                case TownId.MarsDeepStationWest:
                    return "Gale";
                case TownId.MarsDeepStationSouth:
                    return "Gusev";
                case TownId.MarsDeepStationAbyss:
                    return "Valles";
                case TownId.MarsTimberfall:
                    return "Elysium";
                case TownId.MarsGoldfield:
                    return "Hellas";
                case TownId.MarsCanopy:
                    return "Argyre";
                case TownId.MarsFrostholm:
                    return "Meridiani";
                case TownId.MarsStonepeak:
                    return "Olympus";
                case TownId.MarsMineCentral:
                    return "Schiaparelli";
                case TownId.MarsMineWestDrift:
                    return "Noctis";
                case TownId.MarsMineEastDrift:
                    return "Tartarus";
                // 2026-12-08 (build #257 — three new worlds):
                // the 22 Nivelian towns (proposed creative names
                // Nehébru, Katashán, Vélar…; sky station "Azzura"
                // is a proposal), matching MissionText.TownName
                // and the DEST list. Same shape as the Mars block
                // above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.NivelianNehebru:
                    return "Nehébru";
                case TownId.NivelianKatashan:
                    return "Katashán";
                case TownId.NivelianVelar:
                    return "Vélar";
                case TownId.NivelianOilRig:
                    return "Nivelian Oil Rig";
                case TownId.NivelianSkyStation:
                    return "Azzura";
                case TownId.NivelianWaterStation:
                    return "Nivelian Water Station";
                case TownId.NivelianWaterStationNorth:
                    return "Nivelian North Water Station";
                case TownId.NivelianWaterStationEast:
                    return "Nivelian East Water Station";
                case TownId.NivelianWaterStationWest:
                    return "Nivelian West Water Station";
                case TownId.NivelianDeepStationNorth:
                    return "Nivelian North Deep Station";
                case TownId.NivelianDeepStationEast:
                    return "Nivelian East Deep Station";
                case TownId.NivelianDeepStationWest:
                    return "Nivelian West Deep Station";
                case TownId.NivelianDeepStationSouth:
                    return "Nivelian South Deep Station";
                case TownId.NivelianDeepStationAbyss:
                    return "Nivelian Abyss Deep Station";
                case TownId.NivelianWaterStationFarNorth:
                    return "Nivelian Far North Water Station";
                case TownId.NivelianDeepStationNorthEast:
                    return "Nivelian North-East Deep Station";
                case TownId.NivelianDeepStationNorthWest:
                    return "Nivelian North-West Deep Station";
                case TownId.NivelianDeepStationSouthEast:
                    return "Nivelian South-East Deep Station";
                case TownId.NivelianDeepStationSouthWest:
                    return "Nivelian South-West Deep Station";
                case TownId.NivelianDeepStationFarSouth:
                    return "Nivelian Far South Deep Station";
                case TownId.NivelianSylvara:
                    return "Sylvara";
                case TownId.NivelianAzzurra:
                    return "Azzurra";
                case TownId.NivelianCaelum:
                    return "Caelum";
                case TownId.NivelianNivara:
                    return "Nivara";
                case TownId.NivelianThalassa:
                    return "Thalassa";
                case TownId.NivelianMineCentral:
                    return "Nivelian Mine Central";
                case TownId.NivelianMineWestDrift:
                    return "Nivelian West Drift";
                case TownId.NivelianMineEastDrift:
                    return "Nivelian East Drift";
                // 2026-12-08 (build #257): the 22 Midorian towns —
                // same shape (proposed creative names Var Hastra,
                // Sao Noma, Aurum…; sky station "Aurea").
                case TownId.MidorianVarHastra:
                    return "Var Hastra";
                case TownId.MidorianSaoNoma:
                    return "Sao Noma";
                case TownId.MidorianAurum:
                    return "Aurum";
                case TownId.MidorianOilRig:
                    return "Midorian Oil Rig";
                case TownId.MidorianSkyStation:
                    return "Aurea";
                case TownId.MidorianWaterStation:
                    return "Midorian Water Station";
                case TownId.MidorianWaterStationNorth:
                    return "Midorian North Water Station";
                case TownId.MidorianWaterStationEast:
                    return "Midorian East Water Station";
                case TownId.MidorianWaterStationWest:
                    return "Midorian West Water Station";
                case TownId.MidorianDeepStationNorth:
                    return "Midorian North Deep Station";
                case TownId.MidorianDeepStationEast:
                    return "Midorian East Deep Station";
                case TownId.MidorianDeepStationWest:
                    return "Midorian West Deep Station";
                case TownId.MidorianDeepStationSouth:
                    return "Midorian South Deep Station";
                case TownId.MidorianDeepStationAbyss:
                    return "Midorian Abyss Deep Station";
                case TownId.MidorianWaterStationFarNorth:
                    return "Midorian Far North Water Station";
                case TownId.MidorianDeepStationNorthEast:
                    return "Midorian North-East Deep Station";
                case TownId.MidorianDeepStationNorthWest:
                    return "Midorian North-West Deep Station";
                case TownId.MidorianDeepStationSouthEast:
                    return "Midorian South-East Deep Station";
                case TownId.MidorianDeepStationSouthWest:
                    return "Midorian South-West Deep Station";
                case TownId.MidorianDeepStationFarSouth:
                    return "Midorian Far South Deep Station";
                case TownId.MidorianSolara:
                    return "Solara";
                case TownId.MidorianHelios:
                    return "Helios";
                case TownId.MidorianCitrine:
                    return "Citrine";
                case TownId.MidorianTopaz:
                    return "Topaz";
                case TownId.MidorianSaffron:
                    return "Saffron";
                case TownId.MidorianMineCentral:
                    return "Midorian Mine Central";
                case TownId.MidorianMineWestDrift:
                    return "Midorian West Drift";
                case TownId.MidorianMineEastDrift:
                    return "Midorian East Drift";
                // 2026-12-08 (build #257 — Jesse, settled
                // 2026-12-08 00:58 / 01:00 / 01:02 EST): the 30
                // Pirate towns are named after real historical
                // pirates AND mythical/fictional pirates — all
                // sixteen town names are Jesse's words; the sky
                // station "The Crow's Nest" is a proposal.
                case TownId.PirateJackSparrow:
                    return "Jack Sparrow";
                case TownId.PirateDaveyJones:
                    return "Davey Jones";
                case TownId.PirateOneEyedWillie:
                    return "One Eyed Willie";
                case TownId.PirateCaptainHook:
                    return "Captain Hook";
                case TownId.PirateBlackbeard:
                    return "Blackbeard";
                case TownId.PirateCaptainKidd:
                    return "Captain Kidd";
                case TownId.PirateAnneBonny:
                    return "Anne Bonny";
                case TownId.PirateHenryMorgan:
                    return "Henry Morgan";
                case TownId.PirateLongJohnSilver:
                    return "Long John Silver";
                case TownId.PirateCaptainFlint:
                    return "Captain Flint";
                case TownId.PirateHectorBarbossa:
                    return "Hector Barbossa";
                case TownId.PirateDreadPirateRoberts:
                    return "Dread Pirate Roberts";
                case TownId.PirateCalicoJack:
                    return "Calico Jack";
                case TownId.PirateBartholomewRoberts:
                    return "Bartholomew Roberts";
                case TownId.PirateMaryRead:
                    return "Mary Read";
                case TownId.PirateEdwardLow:
                    return "Edward Low";
                case TownId.PirateOilRig:
                    return "Pirate Oil Rig";
                case TownId.PirateSkyStation:
                    return "The Crow's Nest";
                case TownId.PirateWaterStation:
                    return "Pirate Water Station";
                case TownId.PirateWaterStationNorth:
                    return "Pirate North Water Station";
                case TownId.PirateWaterStationEast:
                    return "Pirate East Water Station";
                case TownId.PirateWaterStationWest:
                    return "Pirate West Water Station";
                case TownId.PirateDeepStationNorth:
                    return "Pirate North Deep Station";
                case TownId.PirateDeepStationEast:
                    return "Pirate East Deep Station";
                case TownId.PirateDeepStationWest:
                    return "Pirate West Deep Station";
                case TownId.PirateDeepStationSouth:
                    return "Pirate South Deep Station";
                case TownId.PirateDeepStationAbyss:
                    return "Pirate Abyss Deep Station";
                case TownId.PirateWaterStationFarNorth:
                    return "Pirate Far North Water Station";
                case TownId.PirateDeepStationNorthEast:
                    return "Pirate North-East Deep Station";
                case TownId.PirateDeepStationNorthWest:
                    return "Pirate North-West Deep Station";
                case TownId.PirateDeepStationSouthEast:
                    return "Pirate South-East Deep Station";
                case TownId.PirateDeepStationSouthWest:
                    return "Pirate South-West Deep Station";
                case TownId.PirateDeepStationFarSouth:
                    return "Pirate Far South Deep Station";
                case TownId.PirateMineCentral:
                    return "Pirate Mine Central";
                case TownId.PirateMineWestDrift:
                    return "Pirate West Drift";
                case TownId.PirateMineEastDrift:
                    return "Pirate East Drift";
                // 2026-12-08 (build #260): the 22 Octopod towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Jinetali, Octavia, Inkara, Tentara, Cephala, Krakara, Nautila, Abyssa; sky station "Apocce" is a proposal), matching
                // MissionText.TownName and the DEST list. Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.OctopodJinetali:
                    return "Jinetali";
                case TownId.OctopodOctavia:
                    return "Octavia";
                case TownId.OctopodInkara:
                    return "Inkara";
                case TownId.OctopodOilRig:
                    return "Octopod Oil Rig";
                case TownId.OctopodSkyStation:
                    return "Apocce";
                case TownId.OctopodWaterStation:
                    return "Octopod Water Station";
                case TownId.OctopodWaterStationNorth:
                    return "Octopod North Water Station";
                case TownId.OctopodWaterStationEast:
                    return "Octopod East Water Station";
                case TownId.OctopodWaterStationWest:
                    return "Octopod West Water Station";
                case TownId.OctopodDeepStationNorth:
                    return "Octopod North Deep Station";
                case TownId.OctopodDeepStationEast:
                    return "Octopod East Deep Station";
                case TownId.OctopodDeepStationWest:
                    return "Octopod West Deep Station";
                case TownId.OctopodDeepStationSouth:
                    return "Octopod South Deep Station";
                case TownId.OctopodDeepStationAbyss:
                    return "Octopod Abyss Deep Station";
                case TownId.OctopodWaterStationFarNorth:
                    return "Octopod Far North Water Station";
                case TownId.OctopodDeepStationNorthEast:
                    return "Octopod North-East Deep Station";
                case TownId.OctopodDeepStationNorthWest:
                    return "Octopod North-West Deep Station";
                case TownId.OctopodDeepStationSouthEast:
                    return "Octopod South-East Deep Station";
                case TownId.OctopodDeepStationSouthWest:
                    return "Octopod South-West Deep Station";
                case TownId.OctopodDeepStationFarSouth:
                    return "Octopod Far South Deep Station";
                case TownId.OctopodTentara:
                    return "Tentara";
                case TownId.OctopodCephala:
                    return "Cephala";
                case TownId.OctopodKrakara:
                    return "Krakara";
                case TownId.OctopodNautila:
                    return "Nautila";
                case TownId.OctopodAbyssa:
                    return "Abyssa";
                case TownId.OctopodMineCentral:
                    return "Octopod Mine Central";
                case TownId.OctopodMineWestDrift:
                    return "Octopod West Drift";
                case TownId.OctopodMineEastDrift:
                    return "Octopod East Drift";
                // 2026-12-08 (build #260): the 22 Grey towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Torus, Khador, Feknor, Netor, Zeta, Roswell, Greya, Saucer; sky station "Torus Orbital" is a proposal), matching
                // MissionText.TownName and the DEST list. Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.GreyTorus:
                    return "Torus";
                case TownId.GreyKhador:
                    return "Khador";
                case TownId.GreyFeknor:
                    return "Feknor";
                case TownId.GreyOilRig:
                    return "Grey Oil Rig";
                case TownId.GreySkyStation:
                    return "Torus Orbital";
                case TownId.GreyWaterStation:
                    return "Grey Water Station";
                case TownId.GreyWaterStationNorth:
                    return "Grey North Water Station";
                case TownId.GreyWaterStationEast:
                    return "Grey East Water Station";
                case TownId.GreyWaterStationWest:
                    return "Grey West Water Station";
                case TownId.GreyDeepStationNorth:
                    return "Grey North Deep Station";
                case TownId.GreyDeepStationEast:
                    return "Grey East Deep Station";
                case TownId.GreyDeepStationWest:
                    return "Grey West Deep Station";
                case TownId.GreyDeepStationSouth:
                    return "Grey South Deep Station";
                case TownId.GreyDeepStationAbyss:
                    return "Grey Abyss Deep Station";
                case TownId.GreyWaterStationFarNorth:
                    return "Grey Far North Water Station";
                case TownId.GreyDeepStationNorthEast:
                    return "Grey North-East Deep Station";
                case TownId.GreyDeepStationNorthWest:
                    return "Grey North-West Deep Station";
                case TownId.GreyDeepStationSouthEast:
                    return "Grey South-East Deep Station";
                case TownId.GreyDeepStationSouthWest:
                    return "Grey South-West Deep Station";
                case TownId.GreyDeepStationFarSouth:
                    return "Grey Far South Deep Station";
                case TownId.GreyNetor:
                    return "Netor";
                case TownId.GreyZeta:
                    return "Zeta";
                case TownId.GreyRoswell:
                    return "Roswell";
                case TownId.GreyGreya:
                    return "Greya";
                case TownId.GreySaucer:
                    return "Saucer";
                case TownId.GreyMineCentral:
                    return "Grey Mine Central";
                case TownId.GreyMineWestDrift:
                    return "Grey West Drift";
                case TownId.GreyMineEastDrift:
                    return "Grey East Drift";
                // 2026-12-08 (build #260): the 22 Bobolian towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Zoboon, Jakk, Umnar, Bobolia, Trada, Bazaar, Grumpa, Mercha; sky station "Zoboon Orbital" is a proposal), matching
                // MissionText.TownName and the DEST list. Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.BobolianZoboon:
                    return "Zoboon";
                case TownId.BobolianJakk:
                    return "Jakk";
                case TownId.BobolianUmnar:
                    return "Umnar";
                case TownId.BobolianOilRig:
                    return "Bobolian Oil Rig";
                case TownId.BobolianSkyStation:
                    return "Zoboon Orbital";
                case TownId.BobolianWaterStation:
                    return "Bobolian Water Station";
                case TownId.BobolianWaterStationNorth:
                    return "Bobolian North Water Station";
                case TownId.BobolianWaterStationEast:
                    return "Bobolian East Water Station";
                case TownId.BobolianWaterStationWest:
                    return "Bobolian West Water Station";
                case TownId.BobolianDeepStationNorth:
                    return "Bobolian North Deep Station";
                case TownId.BobolianDeepStationEast:
                    return "Bobolian East Deep Station";
                case TownId.BobolianDeepStationWest:
                    return "Bobolian West Deep Station";
                case TownId.BobolianDeepStationSouth:
                    return "Bobolian South Deep Station";
                case TownId.BobolianDeepStationAbyss:
                    return "Bobolian Abyss Deep Station";
                case TownId.BobolianWaterStationFarNorth:
                    return "Bobolian Far North Water Station";
                case TownId.BobolianDeepStationNorthEast:
                    return "Bobolian North-East Deep Station";
                case TownId.BobolianDeepStationNorthWest:
                    return "Bobolian North-West Deep Station";
                case TownId.BobolianDeepStationSouthEast:
                    return "Bobolian South-East Deep Station";
                case TownId.BobolianDeepStationSouthWest:
                    return "Bobolian South-West Deep Station";
                case TownId.BobolianDeepStationFarSouth:
                    return "Bobolian Far South Deep Station";
                case TownId.BobolianBobolia:
                    return "Bobolia";
                case TownId.BobolianTrada:
                    return "Trada";
                case TownId.BobolianBazaar:
                    return "Bazaar";
                case TownId.BobolianGrumpa:
                    return "Grumpa";
                case TownId.BobolianMercha:
                    return "Mercha";
                case TownId.BobolianMineCentral:
                    return "Bobolian Mine Central";
                case TownId.BobolianMineWestDrift:
                    return "Bobolian West Drift";
                case TownId.BobolianMineEastDrift:
                    return "Bobolian East Drift";
                // 2026-12-08 (build #260): the 22 Ceti towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Koiss, Hydra, Whala, Cetia, Coral, Pearl, Tidea, Marina; sky station "Koiss Orbital" is a proposal), matching
                // MissionText.TownName and the DEST list. Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.CetiKoiss:
                    return "Koiss";
                case TownId.CetiHydra:
                    return "Hydra";
                case TownId.CetiWhala:
                    return "Whala";
                case TownId.CetiOilRig:
                    return "Ceti Oil Rig";
                case TownId.CetiSkyStation:
                    return "Koiss Orbital";
                case TownId.CetiWaterStation:
                    return "Ceti Water Station";
                case TownId.CetiWaterStationNorth:
                    return "Ceti North Water Station";
                case TownId.CetiWaterStationEast:
                    return "Ceti East Water Station";
                case TownId.CetiWaterStationWest:
                    return "Ceti West Water Station";
                case TownId.CetiDeepStationNorth:
                    return "Ceti North Deep Station";
                case TownId.CetiDeepStationEast:
                    return "Ceti East Deep Station";
                case TownId.CetiDeepStationWest:
                    return "Ceti West Deep Station";
                case TownId.CetiDeepStationSouth:
                    return "Ceti South Deep Station";
                case TownId.CetiDeepStationAbyss:
                    return "Ceti Abyss Deep Station";
                case TownId.CetiWaterStationFarNorth:
                    return "Ceti Far North Water Station";
                case TownId.CetiDeepStationNorthEast:
                    return "Ceti North-East Deep Station";
                case TownId.CetiDeepStationNorthWest:
                    return "Ceti North-West Deep Station";
                case TownId.CetiDeepStationSouthEast:
                    return "Ceti South-East Deep Station";
                case TownId.CetiDeepStationSouthWest:
                    return "Ceti South-West Deep Station";
                case TownId.CetiDeepStationFarSouth:
                    return "Ceti Far South Deep Station";
                case TownId.CetiCetia:
                    return "Cetia";
                case TownId.CetiCoral:
                    return "Coral";
                case TownId.CetiPearl:
                    return "Pearl";
                case TownId.CetiTidea:
                    return "Tidea";
                case TownId.CetiMarina:
                    return "Marina";
                case TownId.CetiMineCentral:
                    return "Ceti Mine Central";
                case TownId.CetiMineWestDrift:
                    return "Ceti West Drift";
                case TownId.CetiMineEastDrift:
                    return "Ceti East Drift";
                // 2026-12-08 (build #260): the 22 Leonid towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Lion, Tiger, Leopard, Jaguar, Cheetah, Panther, Lynx, Puma; sky station "Edzoe VIII" is a proposal), matching
                // MissionText.TownName and the DEST list. Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.LeonidLion:
                    return "Lion";
                case TownId.LeonidTiger:
                    return "Tiger";
                case TownId.LeonidLeopard:
                    return "Leopard";
                case TownId.LeonidOilRig:
                    return "Leonid Oil Rig";
                case TownId.LeonidSkyStation:
                    return "Edzoe VIII";
                case TownId.LeonidWaterStation:
                    return "Leonid Water Station";
                case TownId.LeonidWaterStationNorth:
                    return "Leonid North Water Station";
                case TownId.LeonidWaterStationEast:
                    return "Leonid East Water Station";
                case TownId.LeonidWaterStationWest:
                    return "Leonid West Water Station";
                case TownId.LeonidDeepStationNorth:
                    return "Leonid North Deep Station";
                case TownId.LeonidDeepStationEast:
                    return "Leonid East Deep Station";
                case TownId.LeonidDeepStationWest:
                    return "Leonid West Deep Station";
                case TownId.LeonidDeepStationSouth:
                    return "Leonid South Deep Station";
                case TownId.LeonidDeepStationAbyss:
                    return "Leonid Abyss Deep Station";
                case TownId.LeonidWaterStationFarNorth:
                    return "Leonid Far North Water Station";
                case TownId.LeonidDeepStationNorthEast:
                    return "Leonid North-East Deep Station";
                case TownId.LeonidDeepStationNorthWest:
                    return "Leonid North-West Deep Station";
                case TownId.LeonidDeepStationSouthEast:
                    return "Leonid South-East Deep Station";
                case TownId.LeonidDeepStationSouthWest:
                    return "Leonid South-West Deep Station";
                case TownId.LeonidDeepStationFarSouth:
                    return "Leonid Far South Deep Station";
                case TownId.LeonidJaguar:
                    return "Jaguar";
                case TownId.LeonidCheetah:
                    return "Cheetah";
                case TownId.LeonidPanther:
                    return "Panther";
                case TownId.LeonidLynx:
                    return "Lynx";
                case TownId.LeonidPuma:
                    return "Puma";
                case TownId.LeonidMineCentral:
                    return "Leonid Mine Central";
                case TownId.LeonidMineWestDrift:
                    return "Leonid West Drift";
                case TownId.LeonidMineEastDrift:
                    return "Leonid East Drift";
                // 2026-12-08 (build #260): the 22 Occular towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Ocula, Iris, Pupil, Retina, Optica, Lens, Vista, Gaze; sky station "Ocula Orbital" is a proposal), matching
                // MissionText.TownName and the DEST list. Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.OccularOcula:
                    return "Ocula";
                case TownId.OccularIris:
                    return "Iris";
                case TownId.OccularPupil:
                    return "Pupil";
                case TownId.OccularOilRig:
                    return "Occular Oil Rig";
                case TownId.OccularSkyStation:
                    return "Ocula Orbital";
                case TownId.OccularWaterStation:
                    return "Occular Water Station";
                case TownId.OccularWaterStationNorth:
                    return "Occular North Water Station";
                case TownId.OccularWaterStationEast:
                    return "Occular East Water Station";
                case TownId.OccularWaterStationWest:
                    return "Occular West Water Station";
                case TownId.OccularDeepStationNorth:
                    return "Occular North Deep Station";
                case TownId.OccularDeepStationEast:
                    return "Occular East Deep Station";
                case TownId.OccularDeepStationWest:
                    return "Occular West Deep Station";
                case TownId.OccularDeepStationSouth:
                    return "Occular South Deep Station";
                case TownId.OccularDeepStationAbyss:
                    return "Occular Abyss Deep Station";
                case TownId.OccularWaterStationFarNorth:
                    return "Occular Far North Water Station";
                case TownId.OccularDeepStationNorthEast:
                    return "Occular North-East Deep Station";
                case TownId.OccularDeepStationNorthWest:
                    return "Occular North-West Deep Station";
                case TownId.OccularDeepStationSouthEast:
                    return "Occular South-East Deep Station";
                case TownId.OccularDeepStationSouthWest:
                    return "Occular South-West Deep Station";
                case TownId.OccularDeepStationFarSouth:
                    return "Occular Far South Deep Station";
                case TownId.OccularRetina:
                    return "Retina";
                case TownId.OccularOptica:
                    return "Optica";
                case TownId.OccularLens:
                    return "Lens";
                case TownId.OccularVista:
                    return "Vista";
                case TownId.OccularGaze:
                    return "Gaze";
                case TownId.OccularMineCentral:
                    return "Occular Mine Central";
                case TownId.OccularMineWestDrift:
                    return "Occular West Drift";
                case TownId.OccularMineEastDrift:
                    return "Occular East Drift";
                // 2026-12-08 (build #260): the 22 OldOnes towns —
                // same shape as Nivelian/Midorian (proposed creative names
                // Citadel, Relic, Elder, Monolith, Cache, Precursor, Ruin, Ancient; sky station "Old Ones Station" is a proposal), matching
                // MissionText.TownName and the DEST list. Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.OldOnesCitadel:
                    return "Citadel";
                case TownId.OldOnesRelic:
                    return "Relic";
                case TownId.OldOnesElder:
                    return "Elder";
                case TownId.OldOnesOilRig:
                    return "OldOnes Oil Rig";
                case TownId.OldOnesSkyStation:
                    return "Old Ones Station";
                case TownId.OldOnesWaterStation:
                    return "OldOnes Water Station";
                case TownId.OldOnesWaterStationNorth:
                    return "OldOnes North Water Station";
                case TownId.OldOnesWaterStationEast:
                    return "OldOnes East Water Station";
                case TownId.OldOnesWaterStationWest:
                    return "OldOnes West Water Station";
                case TownId.OldOnesDeepStationNorth:
                    return "OldOnes North Deep Station";
                case TownId.OldOnesDeepStationEast:
                    return "OldOnes East Deep Station";
                case TownId.OldOnesDeepStationWest:
                    return "OldOnes West Deep Station";
                case TownId.OldOnesDeepStationSouth:
                    return "OldOnes South Deep Station";
                case TownId.OldOnesDeepStationAbyss:
                    return "OldOnes Abyss Deep Station";
                case TownId.OldOnesWaterStationFarNorth:
                    return "OldOnes Far North Water Station";
                case TownId.OldOnesDeepStationNorthEast:
                    return "OldOnes North-East Deep Station";
                case TownId.OldOnesDeepStationNorthWest:
                    return "OldOnes North-West Deep Station";
                case TownId.OldOnesDeepStationSouthEast:
                    return "OldOnes South-East Deep Station";
                case TownId.OldOnesDeepStationSouthWest:
                    return "OldOnes South-West Deep Station";
                case TownId.OldOnesDeepStationFarSouth:
                    return "OldOnes Far South Deep Station";
                case TownId.OldOnesMonolith:
                    return "Monolith";
                case TownId.OldOnesCache:
                    return "Cache";
                case TownId.OldOnesPrecursor:
                    return "Precursor";
                case TownId.OldOnesRuin:
                    return "Ruin";
                case TownId.OldOnesAncient:
                    return "Ancient";
                case TownId.OldOnesMineCentral:
                    return "OldOnes Mine Central";
                case TownId.OldOnesMineWestDrift:
                    return "OldOnes West Drift";
                case TownId.OldOnesMineEastDrift:
                    return "OldOnes East Drift";
                // 2026-12-08 (build #264): the 22 Kaamo towns —
                // same shape as Nivelian/Midorian (casino-themed
                // ground towns Jackpot, Roulette, Blackjack, High
                // Roller, Monte Carlo, Neon Row, Double Down,
                // Snake Eyes; sky station "The House", matching
                // MissionText.TownName and the DEST list). Same shape as the
                // Mars block above — the water / deep / mine / oil-rig cases
                // are named too so the tables stay consistent.
                case TownId.KaamoJackpot:
                    return "Jackpot";
                case TownId.KaamoRoulette:
                    return "Roulette";
                case TownId.KaamoBlackjack:
                    return "Blackjack";
                case TownId.KaamoOilRig:
                    return "Kaamo Oil Rig";
                case TownId.KaamoSkyStation:
                    return "The House";
                case TownId.KaamoWaterStation:
                    return "Kaamo Water Station";
                case TownId.KaamoWaterStationNorth:
                    return "Kaamo North Water Station";
                case TownId.KaamoWaterStationEast:
                    return "Kaamo East Water Station";
                case TownId.KaamoWaterStationWest:
                    return "Kaamo West Water Station";
                case TownId.KaamoDeepStationNorth:
                    return "Kaamo North Deep Station";
                case TownId.KaamoDeepStationEast:
                    return "Kaamo East Deep Station";
                case TownId.KaamoDeepStationWest:
                    return "Kaamo West Deep Station";
                case TownId.KaamoDeepStationSouth:
                    return "Kaamo South Deep Station";
                case TownId.KaamoDeepStationAbyss:
                    return "Kaamo Abyss Deep Station";
                case TownId.KaamoWaterStationFarNorth:
                    return "Kaamo Far North Water Station";
                case TownId.KaamoDeepStationNorthEast:
                    return "Kaamo North-East Deep Station";
                case TownId.KaamoDeepStationNorthWest:
                    return "Kaamo North-West Deep Station";
                case TownId.KaamoDeepStationSouthEast:
                    return "Kaamo South-East Deep Station";
                case TownId.KaamoDeepStationSouthWest:
                    return "Kaamo South-West Deep Station";
                case TownId.KaamoDeepStationFarSouth:
                    return "Kaamo Far South Deep Station";
                case TownId.KaamoHighRoller:
                    return "High Roller";
                case TownId.KaamoMonteCarlo:
                    return "Monte Carlo";
                case TownId.KaamoNeonRow:
                    return "Neon Row";
                case TownId.KaamoDoubleDown:
                    return "Double Down";
                case TownId.KaamoSnakeEyes:
                    return "Snake Eyes";
                case TownId.KaamoMineCentral:
                    return "Kaamo Mine Central";
                case TownId.KaamoMineWestDrift:
                    return "Kaamo West Drift";
                case TownId.KaamoMineEastDrift:
                    return "Kaamo East Drift";
                // 2026-12-08 (build #266): the 22 Water towns —
                // same shape as Kaamo (creative water-themed
                // station names, matching MissionText.TownName
                // and the DEST list). All 19 stations are built —
                // the 3 mine slots are dormant but named too so
                // the tables stay consistent.
                case TownId.WaterAbyss:
                    return "Abyss";
                case TownId.WaterCoral:
                    return "Coral";
                case TownId.WaterReef:
                    return "Reef";
                case TownId.WaterKelp:
                    return "Kelp";
                case TownId.WaterMarina:
                    return "Marina";
                case TownId.WaterLagoon:
                    return "Lagoon";
                case TownId.WaterAtoll:
                    return "Atoll";
                case TownId.WaterNautilus:
                    return "Nautilus";
                case TownId.WaterBenthic:
                    return "Benthic";
                case TownId.WaterShoal:
                    return "Shoal";
                case TownId.WaterTrench:
                    return "Trench";
                case TownId.WaterMariana:
                    return "Mariana";
                case TownId.WaterHydro:
                    return "Hydro";
                case TownId.WaterPelagic:
                    return "Pelagic";
                case TownId.WaterHadal:
                    return "Hadal";
                case TownId.WaterBrine:
                    return "Brine";
                case TownId.WaterVent:
                    return "Vent";
                case TownId.WaterChasm:
                    return "Chasm";
                case TownId.WaterNadir:
                    return "Nadir";
                case TownId.WaterMineCentral:
                    return "Water Mine Central";
                case TownId.WaterMineWestDrift:
                    return "Water West Drift";
                case TownId.WaterMineEastDrift:
                    return "Water East Drift";
                // 2026-12-09 (build #307 — five Water oil rigs,
                // Jesse 01:11 EST): surface rigs across the ocean
                // top. Names follow the other worlds' rigs
                // ("<World> Oil Rig" / "<World> <Dir> Oil Rig" —
                // cf. "Nivelian North Water Station").
                case TownId.WaterOilRig:
                    return "Water Oil Rig";
                case TownId.WaterOilRigNorth:
                    return "Water North Oil Rig";
                case TownId.WaterOilRigEast:
                    return "Water East Oil Rig";
                case TownId.WaterOilRigWest:
                    return "Water West Oil Rig";
                case TownId.WaterOilRigFarNorth:
                    return "Water Far North Oil Rig";
                // 2026-12-09 (build #307): the 28 Vossk2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Vossk2Dusthaven:
                    return "B'akrram";
                case TownId.Vossk2IronFlats:
                    return "E'kkide";
                case TownId.Vossk2Rustport:
                    return "Makke S'ik";
                case TownId.Vossk2OilRig:
                    return "A'rk Oomk";
                case TownId.Vossk2SkyStation:
                    return "Bak W'ok";
                case TownId.Vossk2WaterStation:
                    return "Vu's";
                case TownId.Vossk2WaterStationNorth:
                    return "Bor M'okk";
                case TownId.Vossk2WaterStationEast:
                    return "Bak S'ondorr";
                case TownId.Vossk2WaterStationWest:
                    return "Kan'Tarr";
                case TownId.Vossk2DeepStationNorth:
                    return "S'porrk";
                case TownId.Vossk2DeepStationEast:
                    return "Ukka N'ima";
                case TownId.Vossk2DeepStationWest:
                    return "Ekrr U'rra";
                case TownId.Vossk2DeepStationSouth:
                    return "K'ane";
                case TownId.Vossk2DeepStationAbyss:
                    return "Narsaxa";
                case TownId.Vossk2Timberfall:
                    return "Kkit S'ukk";
                case TownId.Vossk2Goldfield:
                    return "L'ikirr";
                case TownId.Vossk2Canopy:
                    return "S'inokk";
                case TownId.Vossk2Frostholm:
                    return "F'err";
                case TownId.Vossk2Stonepeak:
                    return "B'akka";
                case TownId.Vossk2MineCentral:
                    return "B'errokk";
                case TownId.Vossk2MineWestDrift:
                    return "Ga'kkrr";
                case TownId.Vossk2MineEastDrift:
                    return "T'rry T'rry";
                case TownId.Vossk2WaterStationFarNorth:
                    return "Me'tokka";
                case TownId.Vossk2DeepStationNorthEast:
                    return "P'errka";
                case TownId.Vossk2DeepStationNorthWest:
                    return "Ma'rrkka";
                case TownId.Vossk2DeepStationSouthEast:
                    return "M'Ankk";
                case TownId.Vossk2DeepStationSouthWest:
                    return "Va'lerrm";
                case TownId.Vossk2DeepStationFarSouth:
                    return "O'muarkk";
                // 2026-12-09 (build #307): the 28 Nivelian2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Nivelian2Nehebru:
                    return "Nehébru";
                case TownId.Nivelian2Katashan:
                    return "Katashán";
                case TownId.Nivelian2Velar:
                    return "Vélar";
                case TownId.Nivelian2OilRig:
                    return "Nivelian Oil Rig";
                case TownId.Nivelian2SkyStation:
                    return "Azzura";
                case TownId.Nivelian2WaterStation:
                    return "Nivelian Water Station";
                case TownId.Nivelian2WaterStationNorth:
                    return "Nivelian North Water Station";
                case TownId.Nivelian2WaterStationEast:
                    return "Nivelian East Water Station";
                case TownId.Nivelian2WaterStationWest:
                    return "Nivelian West Water Station";
                case TownId.Nivelian2DeepStationNorth:
                    return "Nivelian North Deep Station";
                case TownId.Nivelian2DeepStationEast:
                    return "Nivelian East Deep Station";
                case TownId.Nivelian2DeepStationWest:
                    return "Nivelian West Deep Station";
                case TownId.Nivelian2DeepStationSouth:
                    return "Nivelian South Deep Station";
                case TownId.Nivelian2DeepStationAbyss:
                    return "Nivelian Abyss Deep Station";
                case TownId.Nivelian2Sylvara:
                    return "Sylvara";
                case TownId.Nivelian2Azzurra:
                    return "Azzurra";
                case TownId.Nivelian2Caelum:
                    return "Caelum";
                case TownId.Nivelian2Nivara:
                    return "Nivara";
                case TownId.Nivelian2Thalassa:
                    return "Thalassa";
                case TownId.Nivelian2MineCentral:
                    return "Nivelian Mine Central";
                case TownId.Nivelian2MineWestDrift:
                    return "Nivelian West Drift";
                case TownId.Nivelian2MineEastDrift:
                    return "Nivelian East Drift";
                case TownId.Nivelian2WaterStationFarNorth:
                    return "Nivelian Far North Water Station";
                case TownId.Nivelian2DeepStationNorthEast:
                    return "Nivelian North-East Deep Station";
                case TownId.Nivelian2DeepStationNorthWest:
                    return "Nivelian North-West Deep Station";
                case TownId.Nivelian2DeepStationSouthEast:
                    return "Nivelian South-East Deep Station";
                case TownId.Nivelian2DeepStationSouthWest:
                    return "Nivelian South-West Deep Station";
                case TownId.Nivelian2DeepStationFarSouth:
                    return "Nivelian Far South Deep Station";
                // 2026-12-09 (build #307): the 28 Midorian2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Midorian2VarHastra:
                    return "Var Hastra";
                case TownId.Midorian2SaoNoma:
                    return "Sao Noma";
                case TownId.Midorian2Aurum:
                    return "Aurum";
                case TownId.Midorian2OilRig:
                    return "Midorian Oil Rig";
                case TownId.Midorian2SkyStation:
                    return "Aurea";
                case TownId.Midorian2WaterStation:
                    return "Midorian Water Station";
                case TownId.Midorian2WaterStationNorth:
                    return "Midorian North Water Station";
                case TownId.Midorian2WaterStationEast:
                    return "Midorian East Water Station";
                case TownId.Midorian2WaterStationWest:
                    return "Midorian West Water Station";
                case TownId.Midorian2DeepStationNorth:
                    return "Midorian North Deep Station";
                case TownId.Midorian2DeepStationEast:
                    return "Midorian East Deep Station";
                case TownId.Midorian2DeepStationWest:
                    return "Midorian West Deep Station";
                case TownId.Midorian2DeepStationSouth:
                    return "Midorian South Deep Station";
                case TownId.Midorian2DeepStationAbyss:
                    return "Midorian Abyss Deep Station";
                case TownId.Midorian2Solara:
                    return "Solara";
                case TownId.Midorian2Helios:
                    return "Helios";
                case TownId.Midorian2Citrine:
                    return "Citrine";
                case TownId.Midorian2Topaz:
                    return "Topaz";
                case TownId.Midorian2Saffron:
                    return "Saffron";
                case TownId.Midorian2MineCentral:
                    return "Midorian Mine Central";
                case TownId.Midorian2MineWestDrift:
                    return "Midorian West Drift";
                case TownId.Midorian2MineEastDrift:
                    return "Midorian East Drift";
                case TownId.Midorian2WaterStationFarNorth:
                    return "Midorian Far North Water Station";
                case TownId.Midorian2DeepStationNorthEast:
                    return "Midorian North-East Deep Station";
                case TownId.Midorian2DeepStationNorthWest:
                    return "Midorian North-West Deep Station";
                case TownId.Midorian2DeepStationSouthEast:
                    return "Midorian South-East Deep Station";
                case TownId.Midorian2DeepStationSouthWest:
                    return "Midorian South-West Deep Station";
                case TownId.Midorian2DeepStationFarSouth:
                    return "Midorian Far South Deep Station";
                // 2026-12-09 (build #307): the 36 Pirate2 towns — the source twin's display strings verbatim (copies reuse the source names; the world in the list row tells the two apart).
                case TownId.Pirate2JackSparrow:
                    return "Jack Sparrow";
                case TownId.Pirate2DaveyJones:
                    return "Davey Jones";
                case TownId.Pirate2OneEyedWillie:
                    return "One Eyed Willie";
                case TownId.Pirate2CaptainHook:
                    return "Captain Hook";
                case TownId.Pirate2Blackbeard:
                    return "Blackbeard";
                case TownId.Pirate2CaptainKidd:
                    return "Captain Kidd";
                case TownId.Pirate2AnneBonny:
                    return "Anne Bonny";
                case TownId.Pirate2HenryMorgan:
                    return "Henry Morgan";
                case TownId.Pirate2LongJohnSilver:
                    return "Long John Silver";
                case TownId.Pirate2CaptainFlint:
                    return "Captain Flint";
                case TownId.Pirate2HectorBarbossa:
                    return "Hector Barbossa";
                case TownId.Pirate2DreadPirateRoberts:
                    return "Dread Pirate Roberts";
                case TownId.Pirate2CalicoJack:
                    return "Calico Jack";
                case TownId.Pirate2BartholomewRoberts:
                    return "Bartholomew Roberts";
                case TownId.Pirate2MaryRead:
                    return "Mary Read";
                case TownId.Pirate2EdwardLow:
                    return "Edward Low";
                case TownId.Pirate2OilRig:
                    return "Pirate Oil Rig";
                case TownId.Pirate2SkyStation:
                    return "The Crow's Nest";
                case TownId.Pirate2WaterStation:
                    return "Pirate Water Station";
                case TownId.Pirate2WaterStationNorth:
                    return "Pirate North Water Station";
                case TownId.Pirate2WaterStationEast:
                    return "Pirate East Water Station";
                case TownId.Pirate2WaterStationWest:
                    return "Pirate West Water Station";
                case TownId.Pirate2DeepStationNorth:
                    return "Pirate North Deep Station";
                case TownId.Pirate2DeepStationEast:
                    return "Pirate East Deep Station";
                case TownId.Pirate2DeepStationWest:
                    return "Pirate West Deep Station";
                case TownId.Pirate2DeepStationSouth:
                    return "Pirate South Deep Station";
                case TownId.Pirate2DeepStationAbyss:
                    return "Pirate Abyss Deep Station";
                case TownId.Pirate2MineCentral:
                    return "Pirate Mine Central";
                case TownId.Pirate2MineWestDrift:
                    return "Pirate West Drift";
                case TownId.Pirate2MineEastDrift:
                    return "Pirate East Drift";
                case TownId.Pirate2WaterStationFarNorth:
                    return "Pirate Far North Water Station";
                case TownId.Pirate2DeepStationNorthEast:
                    return "Pirate North-East Deep Station";
                case TownId.Pirate2DeepStationNorthWest:
                    return "Pirate North-West Deep Station";
                case TownId.Pirate2DeepStationSouthEast:
                    return "Pirate South-East Deep Station";
                case TownId.Pirate2DeepStationSouthWest:
                    return "Pirate South-West Deep Station";
                case TownId.Pirate2DeepStationFarSouth:
                    return "Pirate Far South Deep Station";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Mercury towns —
                // ground towns Caloris, Hermes, Cinder, Scorch, Twilight, Umbra, Perihelion, Swift; sky station "Hermes Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching MissionText.TownName.
                case TownId.MercuryCaloris:
                    return "Caloris";
                case TownId.MercuryHermes:
                    return "Hermes";
                case TownId.MercuryCinder:
                    return "Cinder";
                case TownId.MercuryOilRig:
                    return "Mercury Oil Rig";
                case TownId.MercurySkyStation:
                    return "Hermes Ring";
                case TownId.MercuryWaterStation:
                    return "Mercury Water Station";
                case TownId.MercuryWaterStationNorth:
                    return "Mercury North Water Station";
                case TownId.MercuryWaterStationEast:
                    return "Mercury East Water Station";
                case TownId.MercuryWaterStationWest:
                    return "Mercury West Water Station";
                case TownId.MercuryDeepStationNorth:
                    return "Mercury North Deep Station";
                case TownId.MercuryDeepStationEast:
                    return "Mercury East Deep Station";
                case TownId.MercuryDeepStationWest:
                    return "Mercury West Deep Station";
                case TownId.MercuryDeepStationSouth:
                    return "Mercury South Deep Station";
                case TownId.MercuryDeepStationAbyss:
                    return "Mercury Abyss Deep Station";
                case TownId.MercuryWaterStationFarNorth:
                    return "Mercury Far North Water Station";
                case TownId.MercuryDeepStationNorthEast:
                    return "Mercury North-East Deep Station";
                case TownId.MercuryDeepStationNorthWest:
                    return "Mercury North-West Deep Station";
                case TownId.MercuryDeepStationSouthEast:
                    return "Mercury South-East Deep Station";
                case TownId.MercuryDeepStationSouthWest:
                    return "Mercury South-West Deep Station";
                case TownId.MercuryDeepStationFarSouth:
                    return "Mercury Far South Deep Station";
                case TownId.MercuryScorch:
                    return "Scorch";
                case TownId.MercuryTwilight:
                    return "Twilight";
                case TownId.MercuryUmbra:
                    return "Umbra";
                case TownId.MercuryPerihelion:
                    return "Perihelion";
                case TownId.MercurySwift:
                    return "Swift";
                case TownId.MercuryMineCentral:
                    return "Mercury Mine Central";
                case TownId.MercuryMineWestDrift:
                    return "Mercury West Drift";
                case TownId.MercuryMineEastDrift:
                    return "Mercury East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Venus towns —
                // ground towns Aphrodite, Ishtar, Veil, Acidia, Hesperus, Phosphor, Sulphur, Cythera; sky station "Hesperus Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching MissionText.TownName.
                case TownId.VenusAphrodite:
                    return "Aphrodite";
                case TownId.VenusIshtar:
                    return "Ishtar";
                case TownId.VenusVeil:
                    return "Veil";
                case TownId.VenusOilRig:
                    return "Venus Oil Rig";
                case TownId.VenusSkyStation:
                    return "Hesperus Ring";
                case TownId.VenusWaterStation:
                    return "Venus Water Station";
                case TownId.VenusWaterStationNorth:
                    return "Venus North Water Station";
                case TownId.VenusWaterStationEast:
                    return "Venus East Water Station";
                case TownId.VenusWaterStationWest:
                    return "Venus West Water Station";
                case TownId.VenusDeepStationNorth:
                    return "Venus North Deep Station";
                case TownId.VenusDeepStationEast:
                    return "Venus East Deep Station";
                case TownId.VenusDeepStationWest:
                    return "Venus West Deep Station";
                case TownId.VenusDeepStationSouth:
                    return "Venus South Deep Station";
                case TownId.VenusDeepStationAbyss:
                    return "Venus Abyss Deep Station";
                case TownId.VenusWaterStationFarNorth:
                    return "Venus Far North Water Station";
                case TownId.VenusDeepStationNorthEast:
                    return "Venus North-East Deep Station";
                case TownId.VenusDeepStationNorthWest:
                    return "Venus North-West Deep Station";
                case TownId.VenusDeepStationSouthEast:
                    return "Venus South-East Deep Station";
                case TownId.VenusDeepStationSouthWest:
                    return "Venus South-West Deep Station";
                case TownId.VenusDeepStationFarSouth:
                    return "Venus Far South Deep Station";
                case TownId.VenusAcidia:
                    return "Acidia";
                case TownId.VenusHesperus:
                    return "Hesperus";
                case TownId.VenusPhosphor:
                    return "Phosphor";
                case TownId.VenusSulphur:
                    return "Sulphur";
                case TownId.VenusCythera:
                    return "Cythera";
                case TownId.VenusMineCentral:
                    return "Venus Mine Central";
                case TownId.VenusMineWestDrift:
                    return "Venus West Drift";
                case TownId.VenusMineEastDrift:
                    return "Venus East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Jupiter towns —
                // ground towns Io, Europa, Ganymede, Callisto, Amalthea, Himalia, Elara, Pasiphae; sky station "Red Spot Station"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching MissionText.TownName.
                case TownId.JupiterIo:
                    return "Io";
                case TownId.JupiterEuropa:
                    return "Europa";
                case TownId.JupiterGanymede:
                    return "Ganymede";
                case TownId.JupiterOilRig:
                    return "Jupiter Oil Rig";
                case TownId.JupiterSkyStation:
                    return "Red Spot Station";
                case TownId.JupiterWaterStation:
                    return "Jupiter Water Station";
                case TownId.JupiterWaterStationNorth:
                    return "Jupiter North Water Station";
                case TownId.JupiterWaterStationEast:
                    return "Jupiter East Water Station";
                case TownId.JupiterWaterStationWest:
                    return "Jupiter West Water Station";
                case TownId.JupiterDeepStationNorth:
                    return "Jupiter North Deep Station";
                case TownId.JupiterDeepStationEast:
                    return "Jupiter East Deep Station";
                case TownId.JupiterDeepStationWest:
                    return "Jupiter West Deep Station";
                case TownId.JupiterDeepStationSouth:
                    return "Jupiter South Deep Station";
                case TownId.JupiterDeepStationAbyss:
                    return "Jupiter Abyss Deep Station";
                case TownId.JupiterWaterStationFarNorth:
                    return "Jupiter Far North Water Station";
                case TownId.JupiterDeepStationNorthEast:
                    return "Jupiter North-East Deep Station";
                case TownId.JupiterDeepStationNorthWest:
                    return "Jupiter North-West Deep Station";
                case TownId.JupiterDeepStationSouthEast:
                    return "Jupiter South-East Deep Station";
                case TownId.JupiterDeepStationSouthWest:
                    return "Jupiter South-West Deep Station";
                case TownId.JupiterDeepStationFarSouth:
                    return "Jupiter Far South Deep Station";
                case TownId.JupiterCallisto:
                    return "Callisto";
                case TownId.JupiterAmalthea:
                    return "Amalthea";
                case TownId.JupiterHimalia:
                    return "Himalia";
                case TownId.JupiterElara:
                    return "Elara";
                case TownId.JupiterPasiphae:
                    return "Pasiphae";
                case TownId.JupiterMineCentral:
                    return "Jupiter Mine Central";
                case TownId.JupiterMineWestDrift:
                    return "Jupiter West Drift";
                case TownId.JupiterMineEastDrift:
                    return "Jupiter East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Saturn towns —
                // ground towns Titan, Enceladus, Rhea, Iapetus, Dione, Tethys, Mimas, Phoebe; sky station "Ring Station"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching MissionText.TownName.
                case TownId.SaturnTitan:
                    return "Titan";
                case TownId.SaturnEnceladus:
                    return "Enceladus";
                case TownId.SaturnRhea:
                    return "Rhea";
                case TownId.SaturnOilRig:
                    return "Saturn Oil Rig";
                case TownId.SaturnSkyStation:
                    return "Ring Station";
                case TownId.SaturnWaterStation:
                    return "Saturn Water Station";
                case TownId.SaturnWaterStationNorth:
                    return "Saturn North Water Station";
                case TownId.SaturnWaterStationEast:
                    return "Saturn East Water Station";
                case TownId.SaturnWaterStationWest:
                    return "Saturn West Water Station";
                case TownId.SaturnDeepStationNorth:
                    return "Saturn North Deep Station";
                case TownId.SaturnDeepStationEast:
                    return "Saturn East Deep Station";
                case TownId.SaturnDeepStationWest:
                    return "Saturn West Deep Station";
                case TownId.SaturnDeepStationSouth:
                    return "Saturn South Deep Station";
                case TownId.SaturnDeepStationAbyss:
                    return "Saturn Abyss Deep Station";
                case TownId.SaturnWaterStationFarNorth:
                    return "Saturn Far North Water Station";
                case TownId.SaturnDeepStationNorthEast:
                    return "Saturn North-East Deep Station";
                case TownId.SaturnDeepStationNorthWest:
                    return "Saturn North-West Deep Station";
                case TownId.SaturnDeepStationSouthEast:
                    return "Saturn South-East Deep Station";
                case TownId.SaturnDeepStationSouthWest:
                    return "Saturn South-West Deep Station";
                case TownId.SaturnDeepStationFarSouth:
                    return "Saturn Far South Deep Station";
                case TownId.SaturnIapetus:
                    return "Iapetus";
                case TownId.SaturnDione:
                    return "Dione";
                case TownId.SaturnTethys:
                    return "Tethys";
                case TownId.SaturnMimas:
                    return "Mimas";
                case TownId.SaturnPhoebe:
                    return "Phoebe";
                case TownId.SaturnMineCentral:
                    return "Saturn Mine Central";
                case TownId.SaturnMineWestDrift:
                    return "Saturn West Drift";
                case TownId.SaturnMineEastDrift:
                    return "Saturn East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Uranus towns —
                // ground towns Titania, Oberon, Umbriel, Ariel, Miranda, Puck, Portia, Rosalind; sky station "Miranda Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching MissionText.TownName.
                case TownId.UranusTitania:
                    return "Titania";
                case TownId.UranusOberon:
                    return "Oberon";
                case TownId.UranusUmbriel:
                    return "Umbriel";
                case TownId.UranusOilRig:
                    return "Uranus Oil Rig";
                case TownId.UranusSkyStation:
                    return "Miranda Ring";
                case TownId.UranusWaterStation:
                    return "Uranus Water Station";
                case TownId.UranusWaterStationNorth:
                    return "Uranus North Water Station";
                case TownId.UranusWaterStationEast:
                    return "Uranus East Water Station";
                case TownId.UranusWaterStationWest:
                    return "Uranus West Water Station";
                case TownId.UranusDeepStationNorth:
                    return "Uranus North Deep Station";
                case TownId.UranusDeepStationEast:
                    return "Uranus East Deep Station";
                case TownId.UranusDeepStationWest:
                    return "Uranus West Deep Station";
                case TownId.UranusDeepStationSouth:
                    return "Uranus South Deep Station";
                case TownId.UranusDeepStationAbyss:
                    return "Uranus Abyss Deep Station";
                case TownId.UranusWaterStationFarNorth:
                    return "Uranus Far North Water Station";
                case TownId.UranusDeepStationNorthEast:
                    return "Uranus North-East Deep Station";
                case TownId.UranusDeepStationNorthWest:
                    return "Uranus North-West Deep Station";
                case TownId.UranusDeepStationSouthEast:
                    return "Uranus South-East Deep Station";
                case TownId.UranusDeepStationSouthWest:
                    return "Uranus South-West Deep Station";
                case TownId.UranusDeepStationFarSouth:
                    return "Uranus Far South Deep Station";
                case TownId.UranusAriel:
                    return "Ariel";
                case TownId.UranusMiranda:
                    return "Miranda";
                case TownId.UranusPuck:
                    return "Puck";
                case TownId.UranusPortia:
                    return "Portia";
                case TownId.UranusRosalind:
                    return "Rosalind";
                case TownId.UranusMineCentral:
                    return "Uranus Mine Central";
                case TownId.UranusMineWestDrift:
                    return "Uranus West Drift";
                case TownId.UranusMineEastDrift:
                    return "Uranus East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Neptune towns —
                // ground towns Triton, Proteus, Nereid, Larissa, Despina, Galatea, Naiad, Sao; sky station "Triton Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching MissionText.TownName.
                case TownId.NeptuneTriton:
                    return "Triton";
                case TownId.NeptuneProteus:
                    return "Proteus";
                case TownId.NeptuneNereid:
                    return "Nereid";
                case TownId.NeptuneOilRig:
                    return "Neptune Oil Rig";
                case TownId.NeptuneSkyStation:
                    return "Triton Ring";
                case TownId.NeptuneWaterStation:
                    return "Neptune Water Station";
                case TownId.NeptuneWaterStationNorth:
                    return "Neptune North Water Station";
                case TownId.NeptuneWaterStationEast:
                    return "Neptune East Water Station";
                case TownId.NeptuneWaterStationWest:
                    return "Neptune West Water Station";
                case TownId.NeptuneDeepStationNorth:
                    return "Neptune North Deep Station";
                case TownId.NeptuneDeepStationEast:
                    return "Neptune East Deep Station";
                case TownId.NeptuneDeepStationWest:
                    return "Neptune West Deep Station";
                case TownId.NeptuneDeepStationSouth:
                    return "Neptune South Deep Station";
                case TownId.NeptuneDeepStationAbyss:
                    return "Neptune Abyss Deep Station";
                case TownId.NeptuneWaterStationFarNorth:
                    return "Neptune Far North Water Station";
                case TownId.NeptuneDeepStationNorthEast:
                    return "Neptune North-East Deep Station";
                case TownId.NeptuneDeepStationNorthWest:
                    return "Neptune North-West Deep Station";
                case TownId.NeptuneDeepStationSouthEast:
                    return "Neptune South-East Deep Station";
                case TownId.NeptuneDeepStationSouthWest:
                    return "Neptune South-West Deep Station";
                case TownId.NeptuneDeepStationFarSouth:
                    return "Neptune Far South Deep Station";
                case TownId.NeptuneLarissa:
                    return "Larissa";
                case TownId.NeptuneDespina:
                    return "Despina";
                case TownId.NeptuneGalatea:
                    return "Galatea";
                case TownId.NeptuneNaiad:
                    return "Naiad";
                case TownId.NeptuneSao:
                    return "Sao";
                case TownId.NeptuneMineCentral:
                    return "Neptune Mine Central";
                case TownId.NeptuneMineWestDrift:
                    return "Neptune West Drift";
                case TownId.NeptuneMineEastDrift:
                    return "Neptune East Drift";
                // 2026-12-12 (build #377 — Sol planet worlds): the 28 Pluto towns —
                // ground towns Charon, Styx, Nix, Kerberos, Hydra, Tombaugh, Heart, Kuiper; sky station "Charon Ring"
                // (the Kaamo "The House" proper-name shape); oil rig / water /
                // deep / mine names follow the Kaamo "<World> ..." style,
                // matching MissionText.TownName.
                case TownId.PlutoCharon:
                    return "Charon";
                case TownId.PlutoStyx:
                    return "Styx";
                case TownId.PlutoNix:
                    return "Nix";
                case TownId.PlutoOilRig:
                    return "Pluto Oil Rig";
                case TownId.PlutoSkyStation:
                    return "Charon Ring";
                case TownId.PlutoWaterStation:
                    return "Pluto Water Station";
                case TownId.PlutoWaterStationNorth:
                    return "Pluto North Water Station";
                case TownId.PlutoWaterStationEast:
                    return "Pluto East Water Station";
                case TownId.PlutoWaterStationWest:
                    return "Pluto West Water Station";
                case TownId.PlutoDeepStationNorth:
                    return "Pluto North Deep Station";
                case TownId.PlutoDeepStationEast:
                    return "Pluto East Deep Station";
                case TownId.PlutoDeepStationWest:
                    return "Pluto West Deep Station";
                case TownId.PlutoDeepStationSouth:
                    return "Pluto South Deep Station";
                case TownId.PlutoDeepStationAbyss:
                    return "Pluto Abyss Deep Station";
                case TownId.PlutoWaterStationFarNorth:
                    return "Pluto Far North Water Station";
                case TownId.PlutoDeepStationNorthEast:
                    return "Pluto North-East Deep Station";
                case TownId.PlutoDeepStationNorthWest:
                    return "Pluto North-West Deep Station";
                case TownId.PlutoDeepStationSouthEast:
                    return "Pluto South-East Deep Station";
                case TownId.PlutoDeepStationSouthWest:
                    return "Pluto South-West Deep Station";
                case TownId.PlutoDeepStationFarSouth:
                    return "Pluto Far South Deep Station";
                case TownId.PlutoKerberos:
                    return "Kerberos";
                case TownId.PlutoHydra:
                    return "Hydra";
                case TownId.PlutoTombaugh:
                    return "Tombaugh";
                case TownId.PlutoHeart:
                    return "Heart";
                case TownId.PlutoKuiper:
                    return "Kuiper";
                case TownId.PlutoMineCentral:
                    return "Pluto Mine Central";
                case TownId.PlutoMineWestDrift:
                    return "Pluto West Drift";
                case TownId.PlutoMineEastDrift:
                    return "Pluto East Drift";
                // 2026-12-13 (build #383): the 28 Earth towns — Terran-twin
                // ground names, Earth-prefixed station names,
                // matching MissionText.TownName.
                case TownId.EarthDusthaven:
                    return "Dusthaven";
                case TownId.EarthIronFlats:
                    return "Iron Flats";
                case TownId.EarthRustport:
                    return "Rustport";
                case TownId.EarthOilRig:
                    return "Earth Oil Rig";
                case TownId.EarthSkyStation:
                    return "Earth Sky Station";
                case TownId.EarthWaterStation:
                    return "Water Station";
                case TownId.EarthWaterStationNorth:
                    return "North Water Station";
                case TownId.EarthWaterStationEast:
                    return "East Water Station";
                case TownId.EarthWaterStationWest:
                    return "West Water Station";
                case TownId.EarthDeepStationNorth:
                    return "North Deep Station";
                case TownId.EarthDeepStationEast:
                    return "East Deep Station";
                case TownId.EarthDeepStationWest:
                    return "West Deep Station";
                case TownId.EarthDeepStationSouth:
                    return "Faithful Rebels";
                case TownId.EarthDeepStationAbyss:
                    return "Abyss Deep Station";
                case TownId.EarthWaterStationFarNorth:
                    return "Far North Water Station";
                case TownId.EarthDeepStationNorthEast:
                    return "North-East Deep Station";
                case TownId.EarthDeepStationNorthWest:
                    return "North-West Deep Station";
                case TownId.EarthDeepStationSouthEast:
                    return "South-East Deep Station";
                case TownId.EarthDeepStationSouthWest:
                    return "South-West Deep Station";
                case TownId.EarthDeepStationFarSouth:
                    return "Far South Deep Station";
                case TownId.EarthTimberfall:
                    return "Timberfall";
                case TownId.EarthGoldfield:
                    return "Goldfield";
                case TownId.EarthCanopy:
                    return "Canopy";
                case TownId.EarthFrostholm:
                    return "Frostholm";
                case TownId.EarthStonepeak:
                    return "Stonepeak";
                case TownId.EarthMineCentral:
                    return "Earth Mine Central";
                case TownId.EarthMineWestDrift:
                    return "Earth West Drift";
                case TownId.EarthMineEastDrift:
                    return "Earth East Drift";
                default:
                    return "Dusthaven";
            }
        }

        /// <summary>
        /// 2026-12-01 (Jesse): the garage header must show the real
        /// station name — the space dock's zone and the moon pad's
        /// zone both carry Town = Dusthaven (placeholder), so plain
        /// TownName() reads "Dusthaven" at both. Classified by
        /// POSITION exactly like TargetLockSystem.BuildStationList:
        /// within 500 m of the moon pad is the Moon Station, within
        /// 500 m of the station is the Space Station, otherwise the
        /// real Dusthaven. The player is inside the zone while the
        /// garage is open, so the player position IS the station
        /// position. Only the DISPLAY name changes: the saved
        /// currentTown and the economy price column stay Dusthaven,
        /// and the best-buy / best-sell rows keep plain TownName()
        /// (they name real towns).
        /// 2026-12-06 (build #174): the same classification runs
        /// for the Vossk/Void Dusthaven placeholders — Vossk moon
        /// pad → "Moon Station — Vossk", within 500 m of the Vossk
        /// station → N'arrki, within 500 m of the Void station →
        /// Zhar'vox, otherwise the town name (B'akrram / Xy'thar).
        /// 2026-12-07 (build #251): the old tests were pos.x >
        /// 4000 / 24000 / 44000 / 64000 — after the move the
        /// stations sit inside the ground x-ranges, so the tests
        /// are proximity to the station (500 m), the same pattern
        /// as the moon-pad test.
        /// </summary>
        private string DisplayTownName(TownId town)
        {
            // 2026-12-06 (build #174): the Vossk/Void space docks
            // and the Vossk moon pad carry Town = Dusthaven too, so
            // they get the same position classification as the
            // Terran dock — the Vossk space dock reads the GoF2
            // station name N'arrki, the Void dock Zhar'vox, and the
            // Vossk moon pad "Moon Station — Vossk" (the moon is
            // not a town, so it keeps its world suffix — the bare
            // name would collide with the Terran moon station in
            // cross-world lists). The town case falls through to
            // TownName() (B'akrram / Xy'thar).
            // build #390 (Dune system): a Dune planet's space
            // dock zone carries Town = its slot-0 ground town —
            // proximity to the station (500 m) reads "<Planet>
            // Station", otherwise the real town. No Dune moons.
            if (WorldData.IsGenericTown(town) && WorldData.GenericTownSlot(town) == 0)
            {
                WorldId duneWorld = WorldData.GenericWorldOfTown(town);
                if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
                {
                    Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                    if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(duneWorld)) <= 500f)
                    {
                        return DuneData.NameFor(duneWorld) + " Station";
                    }
                }
                return TownName(town);
            }
            if (town == TownId.VosskDusthaven)
            {
                if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
                {
                    Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                    if (Vector3.Distance(pos, MoonStation.PadPositionFor(WorldId.Vossk)) <= 500f)
                    {
                        return "Moon Station — Vossk";
                    }
                    // 2026-12-07 (build #251): proximity to the
                    // station (500 m), not pos.x > 24000 — after
                    // the move the station sits at x 18450, inside
                    // the ground x-range.
                    if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Vossk)) <= 500f)
                    {
                        return "N'arrki";
                    }
                }
                return TownName(town);
            }
            if (town == TownId.VoidDusthaven)
            {
                if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
                {
                    Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                    // 2026-12-07 (build #251): proximity to the
                    // station (500 m), not pos.x > 44000 — after
                    // the move the station sits at x 38450, inside
                    // the ground x-range.
                    if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Void)) <= 500f)
                    {
                        return "Zhar'vox";
                    }
                }
                return TownName(town);
            }
            // 2026-12-06 (build #186 — Martian Prime): the Mars
            // space dock's zone carries Town = MarsDusthaven too —
            // proximity to the station (500 m) reads "Lowell" (build
            // #210 — the Mars space station's name; the mesh is
            // Binon, but Binon is the Terran station's name),
            // otherwise the real town (Ares). No moon on Mars, so
            // no moon-pad branch.
            // 2026-12-07 (build #251): the old test was
            // pos.x > 64000 — after the move the station sits at
            // x 58450, inside the ground x-range.
            if (town == TownId.MarsDusthaven)
            {
                if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
                {
                    Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                    if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Mars)) <= 500f)
                    {
                        return "Lowell";
                    }
                }
                return TownName(town);
            }
            // 2026-12-08 (build #257 — three new worlds): the
            // Nivelian / Midorian / Pirate space docks' zones
            // carry Town = the first ground town too — proximity
            // to the station (500 m) reads the space station's
            // name, otherwise the real town (Nehébru / Var
            // Hastra / Jack Sparrow). No moons in the new worlds,
            // so no moon-pad branch. The station names are
            // PROPOSALS — the station picks are Jesse's call
            // (design §12.1); "Pirate Outpost" follows Jesse's
            // "Use the Pirate outpost mesh from gof2".
            if (town == TownId.NivelianNehebru)
            {
                if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
                {
                    Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                    if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Nivelian)) <= 500f)
                    {
                        return "Nivelian Station";
                    }
                }
                return TownName(town);
            }
            if (town == TownId.MidorianVarHastra)
            {
                if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
                {
                    Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                    if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Midorian)) <= 500f)
                    {
                        return "Midorian Station";
                    }
                }
                return TownName(town);
            }
            if (town == TownId.PirateJackSparrow)
            {
                if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
                {
                    Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                    if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Pirate)) <= 500f)
                    {
                        return "Pirate Outpost";
                    }
                }
                return TownName(town);
            }
            // Build #391 (Jesse — load saved game): every world's
            // space-dock zone twins its slot-0 ground town, but only
            // the worlds named above had the proximity rename — an
            // Earth station dock read "Dusthaven" in the hangar
            // header, so a correct space-station restore looked like
            // a ground load that dumped him in space. Generic rule
            // for the rest (Earth, the Sol planets, the copies,
            // Kaamo, Water, Octopod/Grey/...): parked within 500 m
            // of that world's station dock = the station, named as
            // the DEST list names it; otherwise the real town. The
            // settled special names above win first.
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                WorldId townWorld = WorldData.WorldOf(town);
                Vector3 playerPos = GameManager.Instance.PlayerVehicle.transform.position;
                if (Vector3.Distance(playerPos,
                        StationMaterials.StationDockPositionFor(townWorld)) <= 500f)
                {
                    switch (townWorld)
                    {
                        case WorldId.Terran: return "Space Station";
                        case WorldId.Vossk: return "N'arrki";
                        case WorldId.Void: return "Zhar'vox";
                        case WorldId.Mars: return "Lowell";
                        case WorldId.Kaamo: return "Kaamo Club";
                        case WorldId.Water: return "Aqua";
                        case WorldId.Pirate:
                        case WorldId.Pirate2: return "Pirate Outpost";
                        default:
                            return GalaxyTravel.DisplayName(townWorld) + " Station";
                    }
                }
            }
            if (town != TownId.Dusthaven)
            {
                return TownName(town);
            }
            if (GameManager.Instance != null && GameManager.Instance.PlayerVehicle != null)
            {
                Vector3 pos = GameManager.Instance.PlayerVehicle.transform.position;
                if (Vector3.Distance(pos, MoonStation.PadPosition) <= 500f)
                {
                    return "Moon Station";
                }
                // 2026-12-07 (build #251): proximity to the
                // station (500 m), not pos.x > 4000 — after the
                // move the station sits at x -1550, inside the
                // ground x-range.
                if (Vector3.Distance(pos, StationMaterials.StationDockPositionFor(WorldId.Terran)) <= 500f)
                {
                    return "Space Station";
                }
            }
            return "Dusthaven";
        }

        // ------------------------------------------------------------------
        // UI helpers
        // ------------------------------------------------------------------

        // 2026-11-29 fix3: run after every tab build (ShowTab).
        // The fix2 garage was blank on the phone even though the rows
        // were built, so a tab build now ends by (a) forcing the
        // canvas + content layout to settle in this frame instead of
        // leaving it to a deferred rebuild, (b) scrolling back to the
        // top so the first row is in view whatever position the
        // ScrollRect held from the previous tab, and (c) logging the
        // layout state, so the phone's Development Console shows
        // whether the content exists and is sized (children > 0 and a
        // real content height) if anything still looks blank.
        // The ContentSizeFitter normally sizes the content; if it ever
        // leaves the content at zero height despite having children,
        // the fallback sizes it explicitly from the rows' minHeights
        // and disables the fitter so it cannot overwrite the height
        // back to zero on the next rebuild.
        private void FinalizeContent()
        {
            if (contentRoot == null)
            {
                return;
            }
            RectTransform contentRect = contentRoot as RectTransform;
            if (contentRect == null)
            {
                return;
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            if (contentRect.childCount > 0 && contentRect.rect.height <= 0.01f)
            {
                ContentSizeFitter fitter = contentRect.GetComponent<ContentSizeFitter>();
                if (fitter != null)
                {
                    fitter.enabled = false;
                }
                // Content padding top + bottom (4 + 4).
                float total = 8f;
                for (int i = 0; i < contentRect.childCount; i++)
                {
                    RectTransform child = contentRect.GetChild(i) as RectTransform;
                    LayoutElement element = child != null ? child.GetComponent<LayoutElement>() : null;
                    float rowHeight = element != null && element.minHeight > 0f
                        ? element.minHeight
                        : (child != null ? child.rect.height : 0f);
                    total += rowHeight;
                    // Content spacing between rows.
                    if (i > 0)
                    {
                        total += 8f;
                    }
                }
                contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, total);
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
                Debug.LogWarning("[GarageUI] ContentSizeFitter left zero-height content with "
                    + contentRect.childCount + " children; sized explicitly to " + total.ToString("F0") + ".");
            }
            if (contentScroll != null)
            {
                contentScroll.verticalNormalizedPosition = 1f;
            }
            Debug.Log("[GarageUI] Content finalized: tab=" + currentTab
                + " children=" + contentRect.childCount
                + " contentH=" + contentRect.rect.height.ToString("F0")
                + " viewportH=" + (contentViewport != null ? contentViewport.rect.height.ToString("F0") : "?")
                + " scrollPos=" + (contentScroll != null ? contentScroll.verticalNormalizedPosition.ToString("F2") : "?"));
        }

        private void ClearContent()
        {
            if (contentRoot == null)
            {
                return;
            }
            // 2026-12-04 (build #110 — Jesse): DestroyImmediate,
            // not Destroy. A tab rebuild runs synchronously and
            // FinalizeContent forces a layout in the same frame; a
            // deferred Destroy left the old rows present (pending
            // end-of-frame destroy) while the new rows were built,
            // so a double rebuild in one frame — the CONTINUE
            // double-open (zone auto-dock + #71 restore) — laid the
            // content out over a mixed old+new set and the rows
            // piled into the garbled chain in Jesse's screenshot.
            // Immediate destroy is safe here: this runs on the main
            // thread from UI code, and the rows are plain UI objects
            // with no cross-references to preserve.
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(contentRoot.GetChild(i).gameObject);
            }
        }

        // 2026-12-08 (build #261): internal so LoungeUI can build
        // lounge rows with the garage's own row/panel/text/button
        // helpers (same look, same click SFX). No behaviour change.
        internal GameObject AddRow(float minHeight)
        {
            GameObject rowGO = new GameObject("Row", typeof(RectTransform));
            rowGO.transform.SetParent(contentRoot, false);
            Image image = rowGO.AddComponent<Image>();
            image.color = rowColor;
            HorizontalLayoutGroup layout = rowGO.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(10, 6, 10, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            LayoutElement size = rowGO.AddComponent<LayoutElement>();
            size.minHeight = minHeight;
            size.flexibleWidth = 1f;
            return rowGO;
        }

        internal void AddInfoRow(string text)
        {
            GameObject rowGO = AddRow(56f);
            Text info = CreateText(rowGO.transform, text, 20, mutedColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
        }

        internal GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject panelGO = new GameObject(name, typeof(RectTransform));
            panelGO.transform.SetParent(parent, false);
            Image image = panelGO.AddComponent<Image>();
            image.color = color;
            return panelGO;
        }

        internal Text CreateText(Transform parent, string text, int fontSize, Color color, TextAnchor anchor)
        {
            GameObject textGO = new GameObject("Text", typeof(RectTransform));
            textGO.transform.SetParent(parent, false);
            Text uiText = textGO.AddComponent<Text>();
            uiText.font = defaultFont;
            uiText.fontSize = fontSize;
            uiText.color = color;
            uiText.alignment = anchor;
            uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
            uiText.verticalOverflow = VerticalWrapMode.Truncate;
            uiText.text = text;
            uiText.resizeTextForBestFit = false;
            return uiText;
        }

        internal Button CreateButton(Transform parent, string label, int fontSize, Color normalColor, UnityAction onClick)
        {
            GameObject buttonGO = new GameObject("Button", typeof(RectTransform));
            buttonGO.transform.SetParent(parent, false);
            Image image = buttonGO.AddComponent<Image>();
            image.color = normalColor;
            Button button = buttonGO.AddComponent<Button>();
            button.colors = ButtonColorBlock(normalColor);
            // Build #354: GoF2-style top highlight (flat-colour
            // gradient illusion) on every garage button.
            GameObject sheenGO = new GameObject("Sheen", typeof(RectTransform));
            sheenGO.transform.SetParent(buttonGO.transform, false);
            Image sheen = sheenGO.AddComponent<Image>();
            sheen.color = new Color(1f, 1f, 1f, 0.13f);
            sheen.raycastTarget = false;
            RectTransform sheenRect = sheenGO.GetComponent<RectTransform>();
            sheenRect.anchorMin = new Vector2(0f, 0.55f);
            sheenRect.anchorMax = Vector2.one;
            sheenRect.offsetMin = Vector2.zero;
            sheenRect.offsetMax = Vector2.zero;
            // v6: button click SFX (covers every garage button: tabs,
            // close, trading qty/buy/sell, vehicle buy/switch/sell,
            // upgrades, commodity rows).
            button.onClick.AddListener(AudioManager.PlayClick);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            Text labelText = CreateText(buttonGO.transform, label, fontSize, textColor, TextAnchor.MiddleCenter);
            RectTransform labelRect = labelText.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>2026-12-07 (Jesse, build #233): press-and-hold
        /// to buy — attaches the hold trigger to a purchase button
        /// (see HoldToBuy.cs). The button's onClick keeps only the
        /// click SFX; the trigger owns the purchase (one on tap,
        /// repeated on hold), so a tap can never double-buy. The
        /// controller lives on this GameObject (DontDestroyOnLoad),
        /// so the hold state outlives the button each purchase
        /// destroys (the controller, not the trigger, owns the timing
        /// and the release detection). Build #238: the tap and the
        /// repeat are DIFFERENT actions — tapBuy is the FULL buy
        /// (save + refresh, exactly as before), repeatBuy is the
        /// QUIET buy (store update + live row refresh only, no save,
        /// no tab rebuild — that is what keeps the repeat at the
        /// designed 0.12 s rate instead of ~1 per 3–5 s), and
        /// onFlush is called once when a hold that repeated ends
        /// (saves + rebuilds the tab once). Vehicle / mod-vehicle /
        /// upgrade buy buttons are NOT wired (tap-only, no hold).</summary>
        private void AttachHoldToBuy(Button button, System.Action tapBuy, System.Action repeatBuy, System.Func<bool> canBuy, System.Action onFlush)
        {
            if (button == null || tapBuy == null || repeatBuy == null)
            {
                return;
            }
            HoldToBuyController controller = GetComponent<HoldToBuyController>();
            if (controller == null)
            {
                controller = gameObject.AddComponent<HoldToBuyController>();
            }
            HoldToBuyButton hold = button.gameObject.GetComponent<HoldToBuyButton>();
            if (hold == null)
            {
                hold = button.gameObject.AddComponent<HoldToBuyButton>();
            }
            hold.Setup(controller, tapBuy, repeatBuy, canBuy, onFlush);
        }

        /// <summary>2026-12-07 (Jesse, build #238): hold-end flush.
        /// Called ONCE by the hold controller when a hold that
        /// repeated ends (any path — release, drag, broke, garage
        /// close). The quiet buys skipped the save and the tab
        /// rebuild on purpose (that is what makes the hold fast),
        /// so this does both once: saves every store the hold
        /// touched, re-applies equipment to the live vehicle when
        /// equipment changed (the tap path does that per buy), and
        /// rebuilds the tab once when a repeat actually bought
        /// something — scroll-preserving, so the row the player held
        /// stays in view instead of jumping to the top the way a
        /// plain RefreshTab would. The tap path never calls this
        /// (its full buy already saved and refreshed).
        /// The contentRoot guard covers the garage-closed end path:
        /// the persist still runs (the file write is safe on a
        /// closed garage), the rebuild is skipped when there is no
        /// content to rebuild.</summary>
        private void FlushHoldBuys()
        {
            GameManager gameManager = GameManager.Instance;
            if (holdDirtyWeapons && gameManager != null)
            {
                gameManager.PersistWeapons();
            }
            if (holdDirtyEquipment && gameManager != null)
            {
                gameManager.PersistEquipment();
                ReapplyEquipmentToLiveVehicle();
            }
            // The rebuild runs only when a repeat actually bought
            // something (a flag set) — a hold whose repeats all
            // failed (broke mid-hold, cargo full) changed nothing,
            // so there is nothing to rebuild.
            bool changed = holdDirtyWeapons || holdDirtyEquipment || holdDirtyTrading;
            ResetBuyTally();
            holdDirtyWeapons = false;
            holdDirtyEquipment = false;
            holdDirtyTrading = false;
            if (changed && contentRoot != null)
            {
                RefreshTabPreservingScroll();
            }
        }

        private ColorBlock ButtonColorBlock(Color normal)
        {
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = normal;
            colors.highlightedColor = buttonHighlighted;
            colors.pressedColor = buttonPressed;
            colors.disabledColor = buttonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            return colors;
        }

        private void SetButtonColor(Button button, Color normal)
        {
            if (button == null)
            {
                return;
            }
            button.colors = ButtonColorBlock(normal);
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = normal;
            }
        }

        internal void AddFixedSize(GameObject go, float width, float height)
        {
            LayoutElement size = go.AddComponent<LayoutElement>();
            size.minWidth = width;
            size.minHeight = height;
            size.flexibleWidth = 0f;
            size.flexibleHeight = 0f;
        }
    }
}
