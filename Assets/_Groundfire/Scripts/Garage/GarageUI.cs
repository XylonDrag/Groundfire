using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Groundfire
{
    /// <summary>
    /// Garage UI (DESIGN.md section 3). Builds its whole Canvas in code at
    /// Awake (legacy UnityEngine.UI only, no TextMeshPro, no prefabs).
    /// Tabs: Vehicles, Repair, Upgrades, Refuel, Trading, Missions, Mods.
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

        private enum GarageTab { Vehicles, Repair, Upgrades, Refuel, Trading, Missions, Mods, Weapons }

        private enum UpgradeKind { Engine, Armor, Cargo }

        // Quantities for the trading action bar: 1, 5, or Max (-1).
        private const int QtyMax = -1;

        private const int RepairCostPerHp = 2;      // DESIGN.md section 3: 2 cr per HP missing.
        private const int RefuelCostPerUnit = 1;    // DESIGN.md section 3: 1 cr per fuel unit.
        private const float SellRefundFraction = 0.6f; // DESIGN.md section 3: 60% sell refund.
        private const int UpgradeMaxLevel = 3;
        private static readonly int[] UpgradeCosts = new int[] { 800, 1600, 3000 };

        // Vehicle stats come from VehicleData.Get(id) (W2) — the single
        // source of truth for the DESIGN.md section 2 table, including
        // WithUpgrades(save) for the upgrade-adjusted values.

        // UI colours (flat, high contrast for a phone screen).
        private static readonly Color panelColor = new Color(0.10f, 0.10f, 0.12f, 0.97f);
        private static readonly Color rowColor = new Color(0.16f, 0.16f, 0.19f, 1.0f);
        private static readonly Color rowSelectedColor = new Color(0.25f, 0.35f, 0.45f, 1.0f);
        private static readonly Color dimColor = new Color(0.0f, 0.0f, 0.0f, 0.55f);
        private static readonly Color textColor = new Color(0.92f, 0.92f, 0.90f, 1.0f);
        private static readonly Color mutedColor = new Color(0.65f, 0.65f, 0.62f, 1.0f);
        private static readonly Color messageColor = new Color(1.0f, 0.85f, 0.30f, 1.0f);
        private static readonly Color buttonNormal = new Color(0.22f, 0.24f, 0.28f, 1.0f);
        private static readonly Color buttonHighlighted = new Color(0.32f, 0.35f, 0.42f, 1.0f);
        private static readonly Color buttonPressed = new Color(0.15f, 0.17f, 0.21f, 1.0f);
        private static readonly Color buttonDisabled = new Color(0.13f, 0.13f, 0.14f, 1.0f);
        private static readonly Color buyColor = new Color(0.15f, 0.45f, 0.25f, 1.0f);
        private static readonly Color sellColor = new Color(0.55f, 0.35f, 0.12f, 1.0f);
        private static readonly Color closeColor = new Color(0.50f, 0.18f, 0.16f, 1.0f);
        // 2026-11-29: LEAVE button (exits the hangar, same as CLOSE).
        private static readonly Color leaveColor = new Color(0.15f, 0.45f, 0.25f, 1.0f);
        private static readonly Color tabActiveColor = new Color(0.30f, 0.42f, 0.55f, 1.0f);
        // 2026-11-28: featured-vehicle row background (DeLorean, first
        // row of the Vehicles tab) — distinct gold, vs rowColor grey.
        private static readonly Color featuredRowColor = new Color(0.45f, 0.35f, 0.10f, 1.0f);

        private Canvas garageCanvas;
        private Image dimImage;
        private HangarView hangarView;
        private Font defaultFont;
        private Text headerText;
        private Text creditsText;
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
        private Button qtyMaxButton;
        private Button tradeBuyButton;
        private Button tradeSellButton;
        private readonly List<Button> tabButtons = new List<Button>();

        private TownId currentTown = TownId.Dusthaven;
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

        public void OpenGarage(TownId town)
        {
            currentTown = town;
            GarageOpen = true;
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
            SetDimAlpha(hangarShown ? 0f : dimColor.a);
            ShowTab(GarageTab.Vehicles);
            RefreshHeader();
            ShowMessage("Welcome to the " + TownName(town) + " garage.");
        }

        public void CloseGarage()
        {
            GarageOpen = false;
            if (hangarView != null)
            {
                hangarView.Hide();
            }
            SetDimAlpha(dimColor.a);
            if (garageCanvas != null)
            {
                garageCanvas.gameObject.SetActive(false);
            }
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

            // Main panel: the RIGHT half of the screen (2026-11-29
            // hangar view — the left half shows the vehicle inside
            // the hangar, camera viewport rect 0–0.5). Landscape
            // phone friendly; header/tabs/fonts sized for ~600 px.
            GameObject mainGO = CreatePanel(dimGO.transform, panelColor, "MainPanel");
            RectTransform mainRect = mainGO.GetComponent<RectTransform>();
            mainRect.anchorMin = new Vector2(0.50f, 0.03f);
            mainRect.anchorMax = new Vector2(0.98f, 0.97f);
            mainRect.offsetMin = Vector2.zero;
            mainRect.offsetMax = Vector2.zero;
            VerticalLayoutGroup mainLayout = mainGO.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 6f;
            mainLayout.padding = new RectOffset(10, 10, 10, 10);
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            BuildHeader(mainGO.transform);
            BuildTabRow(mainGO.transform);
            BuildContentScroll(mainGO.transform);
            BuildTradingBar(mainGO.transform);
            BuildMessageBar(mainGO.transform);
            BuildLeaveButton(mainGO.transform);
        }

        private void BuildLeaveButton(Transform parent)
        {
            // 2026-11-29: LEAVE exits the hangar (same as CLOSE) —
            // full-width at the bottom of the panel, always visible
            // whatever tab is open.
            Button leaveButton = CreateButton(parent, "LEAVE", 24, leaveColor, CloseGarage);
            LayoutElement leaveSize = leaveButton.gameObject.AddComponent<LayoutElement>();
            leaveSize.minHeight = 64f;
            leaveSize.flexibleHeight = 0f;
            leaveSize.flexibleWidth = 1f;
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

            headerText = CreateText(headerGO.transform, "Garage", 22, textColor, TextAnchor.MiddleLeft);
            LayoutElement titleSize = headerText.gameObject.AddComponent<LayoutElement>();
            titleSize.flexibleWidth = 1f;
            titleSize.minHeight = 56f;

            creditsText = CreateText(headerGO.transform, "", 18, textColor, TextAnchor.MiddleRight);
            LayoutElement creditsSize = creditsText.gameObject.AddComponent<LayoutElement>();
            creditsSize.minWidth = 230f;
            creditsSize.minHeight = 56f;

            Button closeButton = CreateButton(headerGO.transform, "CLOSE", 20, closeColor, CloseGarage);
            LayoutElement closeSize = closeButton.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = 120f;
            closeSize.minHeight = 56f;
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

            string[] labels = new string[] { "Vehicles", "Repair", "Upgrades", "Refuel", "Trading", "Missions", "Mods", "Weapons" };
            for (int i = 0; i < labels.Length; i++)
            {
                GarageTab tab = (GarageTab)i;
                // 2026-11-29: font 18 — the panel is the right half of
                // the screen now (~600 px), eight tabs must fit it.
                Button button = CreateButton(tabGO.transform, labels[i], 18, buttonNormal, delegate { ShowTab(tab); });
                LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
                size.minHeight = 60f;
                size.flexibleWidth = 1f;
                tabButtons.Add(button);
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
            LayoutElement scrollSize = scrollGO.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;
            scrollSize.flexibleWidth = 1f;
            scrollSize.minHeight = 200f;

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
            qtyMaxButton = CreateButton(tradingBar.transform, "MAX", 22, buttonNormal, delegate { SetQtyMode(QtyMax); });
            AddFixedSize(qtyMaxButton.gameObject, 80f, 64f);

            tradeBuyButton = CreateButton(tradingBar.transform, "BUY", 24, buyColor, TradeBuy);
            AddFixedSize(tradeBuyButton.gameObject, 110f, 64f);
            tradeSellButton = CreateButton(tradingBar.transform, "SELL", 24, sellColor, TradeSell);
            AddFixedSize(tradeSellButton.gameObject, 110f, 64f);

            tradingBar.SetActive(false);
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

        private void ShowTab(GarageTab tab)
        {
            // Leaving the Missions tab destroys the embedded board with the
            // rest of the tab content (ClearContent in the next tab builder),
            // so there is no separate hide step.
            currentTab = tab;
            for (int i = 0; i < tabButtons.Count; i++)
            {
                SetButtonColor(tabButtons[i], (GarageTab)i == tab ? tabActiveColor : buttonNormal);
            }
            tradingBar.SetActive(tab == GarageTab.Trading);
            RefreshHeader();
            switch (tab)
            {
                case GarageTab.Vehicles:
                    ShowVehiclesTab();
                    break;
                case GarageTab.Repair:
                    ShowRepairTab();
                    break;
                case GarageTab.Upgrades:
                    ShowUpgradesTab();
                    break;
                case GarageTab.Refuel:
                    ShowRefuelTab();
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
            }
            // 2026-11-29 fix3: force the new content to lay out and
            // scroll to the top in this same frame (see FinalizeContent).
            FinalizeContent();
        }

        private void RefreshTab()
        {
            ShowTab(currentTab);
        }

        private void RefreshHeader()
        {
            if (headerText != null)
            {
                headerText.text = "Garage — " + TownName(currentTown);
            }
            GameManager gameManager = GameManager.Instance;
            if (creditsText != null && gameManager != null)
            {
                string cargoText = "";
                if (EconomyManager.Instance != null)
                {
                    cargoText = "   Cargo: " + EconomyManager.Instance.CargoUsed + "/" + EconomyManager.Instance.CargoCapacity;
                }
                creditsText.text = "Credits: " + gameManager.Credits + " cr" + cargoText;
            }
        }

        private void ShowMessage(string message)
        {
            if (messageText != null)
            {
                messageText.text = message;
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
            // Display order is explicit (not enum order): the Batmobile
            // is the featured vehicle and always lists first.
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
                VehicleId.Phantom, VehicleId.Ward, VehicleId.Wraith,
                VehicleId.Gryphon, VehicleId.Gof2NightOwl, VehicleId.Nasrrk,
                VehicleId.Draaken, VehicleId.Skanarr, VehicleId.Gof2Inflict,
                VehicleId.Gof2Hiro, VehicleId.Gof2Hector, VehicleId.Gof2Badger,
                VehicleId.Gof2Cicero, VehicleId.Gof2Azov, VehicleId.Gof2Type43,
                VehicleId.Gof2Furious, VehicleId.Gof2BergerCrossXT,
                VehicleId.Gof2Salvhn, VehicleId.Gof2Taipan, VehicleId.Gof2VolNoor,
                VehicleId.Gof2Hera, VehicleId.Gof2Teneta, VehicleId.Gof2HSoc,
                VehicleId.Gof2Cormorant, VehicleId.Gof2Hatsuyuki,
                VehicleId.Gof2Anaan, VehicleId.Gof2Dace, VehicleId.Gof2NTirrk,
                VehicleId.Gof2Groza, VehicleId.Gof2Razor6, VehicleId.Gof2Tyrion,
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
                VehicleId.SCVulture, VehicleId.SCHawk, VehicleId.SCCobra, VehicleId.SCHornet,
                VehicleId.SCManta, VehicleId.SCViper, VehicleId.SCEagle, VehicleId.SCBlackSwan,
                VehicleId.SCMamba, VehicleId.SCGorilla, VehicleId.SCRhino, VehicleId.SCCaesar,
                VehicleId.SCHippo, VehicleId.SCBrutus, VehicleId.SCDoomRider,
                VehicleId.SCPretorian, VehicleId.SCGodzilla, VehicleId.SCMule,
                VehicleId.SCExecutor, VehicleId.SCRodan, VehicleId.SCBronto, VehicleId.SCQuad,
                // 2026-11-29 driveships (GoF3): 79 GoF3 ships,
                // price-ascending, appended after the full existing order.
                // One uniform roster in every garage (Jesse: any vehicle
                // he adds goes into EVERY garage).
                VehicleId.SCGidorah, VehicleId.SCRex, VehicleId.SCTriad, VehicleId.SCApocalypse,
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
                VehicleId.Gof3Nivelian207Gold, VehicleId.Gof3Terran022, VehicleId.Gof3Nivelian207
            };
            // 2026-11-29 submarine: append the Deep submarines to the
            // display order. They are stocked ONLY at the underwater
            // station (VehicleData.IsStockedAt filters them out of every
            // other garage in the loop below), so they never appear in
            // the town / rig / sky / space garages. Appended here rather
            // than in the literal above so this patch does not have to
            // reproduce the cumulative order array.
            {
                VehicleId[] withSubs = new VehicleId[order.Length + SubmarineSpecs.SubmarineIds.Length];
                order.CopyTo(withSubs, 0);
                for (int s = 0; s < SubmarineSpecs.SubmarineIds.Length; s++)
                    withSubs[order.Length + s] = SubmarineSpecs.SubmarineIds[s];
                order = withSubs;
            }
            int rowsBuilt = 0;
            for (int i = 0; i < order.Length; i++)
            {
                // 2026-11-29 fix1: a null entry in OwnedVehicles used to
                // NRE inside IsOwned on the very first row and blank the
                // whole tab (no rows, no info row). Each row builds in
                // its own try/catch now, so one bad vehicle is skipped
                // (and logged) instead of taking the tab down.
                try
                {
                    // 2026-11-29 submarine: underwater-only vehicles are
                    // stocked only at the WaterStation garage — skip them
                    // everywhere else (no row, no error, no log spam).
                    if (!VehicleData.IsStockedAt(order[i], currentTown))
                        continue;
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
                Debug.LogError("[GarageUI] ShowVehiclesTab built 0 rows (contentRoot children: " + contentChildren + ").");
                AddInfoRow("No vehicles listed — 0 rows built.");
            }
            else
            {
                Debug.Log("[GarageUI] ShowVehiclesTab built " + rowsBuilt + " rows (contentRoot children: " + contentChildren + ").");
            }
            AddInfoRow("Buying switches to that vehicle. Cargo moves with you if it fits, otherwise the sale is blocked.");
        }

        private void AddVehicleRow(VehicleId vehicleId, GameManager gameManager)
        {
            VehicleData data = VehicleData.Get(vehicleId);
            bool owned = IsOwned(vehicleId);
            bool isCurrent = gameManager.CurrentVehicle == vehicleId
                && ModManager.SelectedModId == null;
            bool featured = vehicleId == VehicleId.Batmobile;
            string stats = (featured ? "★ FEATURED — " : "") + data.DisplayName
                + "\nTop speed " + data.TopSpeed + " m/s   Armor " + data.MaxHealth
                + " HP   Cargo " + data.CargoCapacity + "   Weapon: " + data.WeaponName;
            if (owned)
            {
                stats += isCurrent ? "\nCURRENT VEHICLE" : "\nOwned";
            }
            else
            {
                stats += "\nPrice: " + data.Price + " cr";
            }

            GameObject rowGO = AddRow(110f);
            // 2026-11-29 chip icons: 88x88 vehicle chip, leftmost in
            // the row (VehicleIcons.cs — shipped Resources icon per
            // VehicleId, generic fallback so a row is never chipless).
            VehicleIcons.AddIconChip(rowGO.transform, VehicleIcons.ForVehicle(vehicleId));
            if (featured)
            {
                Image rowImage = rowGO.GetComponent<Image>();
                if (rowImage != null)
                {
                    rowImage.color = featuredRowColor;
                }
            }
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;

            if (!owned)
            {
                VehicleId buyId = vehicleId;
                Button buyButton = CreateButton(rowGO.transform, "BUY " + data.Price + " cr", 22, buyColor,
                    delegate { BuyVehicle(buyId); });
                AddFixedSize(buyButton.gameObject, 200f, 64f);
                buyButton.interactable = gameManager.Credits >= data.Price;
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
                Button sellButton = CreateButton(rowGO.transform, "SELL", 22, sellColor,
                    delegate { SellVehicle(sellId); });
                AddFixedSize(sellButton.gameObject, 130f, 64f);
                // Original rule kept: a built-in can only be sold
                // while another built-in is owned (the mod-selected
                // case must never leave OwnedVehicles empty).
                // fix1: count usable entries only, not raw list size.
                sellButton.interactable = OwnedBuiltInCount() > 1;
            }
        }

        private void AddModRow(ModVehicleDef def, GameManager gameManager)
        {
            bool owned = ModManager.IsOwned(def.Id);
            bool isCurrent = ModManager.SelectedModId == def.Id;
            string stats = "[MOD] " + def.DisplayName
                + "\nTop speed " + def.TopSpeed + " m/s   Armor " + def.MaxHealth
                + " HP   Cargo " + def.CargoCapacity + "   Weapon: " + def.WeaponName;
            if (owned)
            {
                stats += isCurrent ? "\nCURRENT VEHICLE" : "\nOwned";
            }
            else
            {
                stats += def.Price > 0 ? "\nPrice: " + def.Price + " cr" : "\nFree";
            }

            GameObject rowGO = AddRow(110f);
            // 2026-11-29 chip icons: mod vehicles get their icon from
            // inside the mod folder first (icons/*.png, icon.png), then
            // a shipped Resources icon by mod id, then the generic chip.
            VehicleIcons.AddIconChip(rowGO.transform, VehicleIcons.ForMod(def));
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;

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
                Button sellButton = CreateButton(rowGO.transform, "SELL", 22, sellColor,
                    delegate { SellModVehicle(rowDef); });
                AddFixedSize(sellButton.gameObject, 130f, 64f);
                sellButton.interactable = TotalOwnedVehicles() > 1;
            }
        }

        /// <summary>Built-in owned vehicles + owned mod vehicles.</summary>
        private int TotalOwnedVehicles()
        {
            // fix1: count usable built-ins only — a null entry must not
            // inflate the "only vehicle" guard.
            return OwnedBuiltInCount() + ModManager.OwnedModIds.Count;
        }

        private void ShowModsTab()
        {
            ClearContent();
            AddInfoRow("Mod vehicles — install your own meshes and textures.");
            AddInfoRow("Drop a mod folder (mesh .obj/.aem + textures + optional mod.json) into the Groundfire/Mods folder on the device, then open the browser to rescan, buy and equip.");
            GameObject rowGO = AddRow(76f);
            Button openButton = CreateButton(rowGO.transform, "OPEN MOD BROWSER", 22, buyColor,
                delegate { ModBrowserUI.Instance.Show(); });
            AddFixedSize(openButton.gameObject, 340f, 64f);
        }

        // ------------------------------------------------------------------
        // Weapons tab (2026-11-29): the garage Weapons shop. Catalogue
        // is ALL of Galaxy on Fire 2's weapons (WeaponCatalogue — 80
        // entries from items_42, no curated subset). Fitted rows first
        // (primary / secondary / turret slot 1 / turret slot 2 for the
        // CURRENT vehicle), then the catalogue grouped by role. Buying
        // fits the weapon at once (turrets take the first free slot,
        // else slot 1); owned weapons get FIT / FIT 1 / FIT 2 buttons.
        // Every change persists to the active save slot immediately
        // (GameManager.PersistWeapons, the PersistModSelection
        // pattern) and the live vehicle updates at once — the gun
        // resolves per shot, the missiles per launch, the turrets
        // watch the store's Version counter.
        // ------------------------------------------------------------------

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
            AddInfoRow("Weapons for the current vehicle: " + gameManager.EffectiveVehicleData().DisplayName);
            AddInfoRow("Galaxy on Fire 2 weapons — buy once, fit to this vehicle. Guns and missiles fire on your command; turrets fire on their own at hostile NPCs.");

            AddFittedWeaponRow(key, WeaponRole.Primary, 0, gameManager);
            AddFittedWeaponRow(key, WeaponRole.Secondary, 0, gameManager);
            AddFittedWeaponRow(key, WeaponRole.Turret, 1, gameManager);
            AddFittedWeaponRow(key, WeaponRole.Turret, 2, gameManager);

            AddInfoRow("— PRIMARY GUNS (fire from the primary hardpoints) —");
            foreach (WeaponDef def in WeaponCatalogue.ByRole(WeaponRole.Primary))
            {
                AddWeaponCatalogueRow(def, key, gameManager);
            }
            AddInfoRow("— SECONDARY MISSILES (launch from the secondary mounts; damage is the weapon's own, not 4x) —");
            foreach (WeaponDef def in WeaponCatalogue.ByRole(WeaponRole.Secondary))
            {
                AddWeaponCatalogueRow(def, key, gameManager);
            }
            AddInfoRow("— TURRETS (auto-fire at hostile NPCs within 3000 m; two slots per vehicle) —");
            foreach (WeaponDef def in WeaponCatalogue.ByRole(WeaponRole.Turret))
            {
                AddWeaponCatalogueRow(def, key, gameManager);
            }
        }

        private void AddFittedWeaponRow(string key, WeaponRole role, int turretSlot, GameManager gameManager)
        {
            string slotLabel;
            WeaponDef fitted = null;
            bool hasFitted = false;
            switch (role)
            {
                case WeaponRole.Primary:
                    slotLabel = "Primary gun";
                    fitted = WeaponLoadoutStore.FittedPrimary(key);
                    break;
                case WeaponRole.Secondary:
                    slotLabel = "Secondary missiles";
                    fitted = WeaponLoadoutStore.FittedSecondary(key);
                    break;
                default:
                    slotLabel = "Turret slot " + turretSlot;
                    fitted = WeaponLoadoutStore.FittedTurret(key, turretSlot);
                    break;
            }
            hasFitted = fitted != null;
            string stats;
            if (hasFitted)
            {
                stats = slotLabel + ": " + fitted.Name
                    + "\nDmg " + fitted.Damage + "   Rate " + fitted.FireRate.ToString("F2") + "/s";
            }
            else if (role == WeaponRole.Primary)
            {
                stats = slotLabel + ": Stock " + gameManager.EffectiveVehicleData().WeaponName
                    + " (vehicle's own gun)";
            }
            else if (role == WeaponRole.Secondary)
            {
                stats = slotLabel + ": Stock missiles (4x gun damage)";
            }
            else
            {
                stats = slotLabel + ": empty";
            }

            GameObject rowGO = AddRow(96f);
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
            if (!hasFitted)
            {
                return;
            }
            int slot = turretSlot;
            Button unequipButton = CreateButton(rowGO.transform, "UNEQUIP", 22, sellColor,
                delegate { UnequipWeapon(key, role, slot); });
            AddFixedSize(unequipButton.gameObject, 170f, 64f);
        }

        private void AddWeaponCatalogueRow(WeaponDef def, string key, GameManager gameManager)
        {
            bool owned = WeaponLoadoutStore.IsOwned(def.Id);
            bool fitted = IsWeaponFitted(def, key);
            string stats = def.Name
                + "\nDmg " + def.Damage + "   Rate " + def.FireRate.ToString("F2") + "/s";
            if (!string.IsNullOrEmpty(def.Notes))
            {
                stats += "   " + def.Notes;
            }
            if (!owned)
            {
                stats += "\nPrice: " + def.Price + " cr";
            }
            else
            {
                stats += fitted ? "\nFITTED on this vehicle" : "\nOwned";
            }

            GameObject rowGO = AddRow(96f);
            Text info = CreateText(rowGO.transform, stats, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;

            if (!owned)
            {
                WeaponDef buyDef = def;
                Button buyButton = CreateButton(rowGO.transform, "BUY " + def.Price + " cr", 22, buyColor,
                    delegate { BuyWeapon(buyDef); });
                AddFixedSize(buyButton.gameObject, 200f, 64f);
                buyButton.interactable = gameManager.Credits >= def.Price;
                return;
            }
            if (def.Role == WeaponRole.Turret)
            {
                WeaponDef fitDef = def;
                Button fit1Button = CreateButton(rowGO.transform, "FIT 1", 22, buttonNormal,
                    delegate { FitWeapon(fitDef, 1); });
                AddFixedSize(fit1Button.gameObject, 110f, 64f);
                fit1Button.interactable = WeaponLoadoutStore.FittedTurret(key, 1) == null
                    || WeaponLoadoutStore.FittedTurret(key, 1).Id != fitDef.Id;
                Button fit2Button = CreateButton(rowGO.transform, "FIT 2", 22, buttonNormal,
                    delegate { FitWeapon(fitDef, 2); });
                AddFixedSize(fit2Button.gameObject, 110f, 64f);
                fit2Button.interactable = WeaponLoadoutStore.FittedTurret(key, 2) == null
                    || WeaponLoadoutStore.FittedTurret(key, 2).Id != fitDef.Id;
            }
            else
            {
                WeaponDef fitDef = def;
                Button fitButton = CreateButton(rowGO.transform, "FIT", 22, buttonNormal,
                    delegate { FitWeapon(fitDef, 0); });
                AddFixedSize(fitButton.gameObject, 130f, 64f);
                fitButton.interactable = !fitted;
            }
        }

        private bool IsWeaponFitted(WeaponDef def, string key)
        {
            if (def.Role == WeaponRole.Primary)
            {
                WeaponDef fitted = WeaponLoadoutStore.FittedPrimary(key);
                return fitted != null && fitted.Id == def.Id;
            }
            if (def.Role == WeaponRole.Secondary)
            {
                WeaponDef fitted = WeaponLoadoutStore.FittedSecondary(key);
                return fitted != null && fitted.Id == def.Id;
            }
            WeaponDef slot1 = WeaponLoadoutStore.FittedTurret(key, 1);
            WeaponDef slot2 = WeaponLoadoutStore.FittedTurret(key, 2);
            return (slot1 != null && slot1.Id == def.Id)
                || (slot2 != null && slot2.Id == def.Id);
        }

        private void BuyWeapon(WeaponDef def)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null)
            {
                return;
            }
            if (WeaponLoadoutStore.IsOwned(def.Id))
            {
                ShowMessage(def.Name + " is already owned — use FIT.");
                return;
            }
            if (!gameManager.SpendCredits(def.Price))
            {
                ShowMessage("Not enough credits for " + def.Name + ".");
                return;
            }
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            WeaponLoadoutStore.Own(def.Id);
            // Buying fits at once: primary / secondary straight in;
            // a turret takes the first free slot (slot 1 if both
            // are free, slot 2 if 1 is taken, slot 1 again — replacing
            // — if both are taken; FIT 1 / FIT 2 rearranges after).
            if (def.Role == WeaponRole.Primary)
            {
                WeaponLoadoutStore.FitPrimary(key, def.Id);
            }
            else if (def.Role == WeaponRole.Secondary)
            {
                WeaponLoadoutStore.FitSecondary(key, def.Id);
            }
            else if (WeaponLoadoutStore.FittedTurret(key, 1) == null)
            {
                WeaponLoadoutStore.FitTurret(key, 1, def.Id);
            }
            else if (WeaponLoadoutStore.FittedTurret(key, 2) == null)
            {
                WeaponLoadoutStore.FitTurret(key, 2, def.Id);
            }
            else
            {
                WeaponLoadoutStore.FitTurret(key, 1, def.Id);
            }
            gameManager.PersistWeapons();
            RefreshHeader();
            RefreshTab();
            ShowMessage("Bought and fitted " + def.Name + ".");
        }

        private void FitWeapon(WeaponDef def, int turretSlot)
        {
            if (def == null)
            {
                return;
            }
            string key = WeaponLoadoutStore.KeyForCurrentVehicle();
            if (def.Role == WeaponRole.Primary)
            {
                WeaponLoadoutStore.FitPrimary(key, def.Id);
            }
            else if (def.Role == WeaponRole.Secondary)
            {
                WeaponLoadoutStore.FitSecondary(key, def.Id);
            }
            else
            {
                WeaponLoadoutStore.FitTurret(key, turretSlot, def.Id);
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistWeapons();
            }
            RefreshTab();
            ShowMessage("Fitted " + def.Name + ".");
        }

        private void UnequipWeapon(string key, WeaponRole role, int turretSlot)
        {
            if (role == WeaponRole.Primary)
            {
                // null = back to the stock gun.
                WeaponLoadoutStore.FitPrimary(key, null);
            }
            else if (role == WeaponRole.Secondary)
            {
                // null = back to the stock missiles.
                WeaponLoadoutStore.FitSecondary(key, null);
            }
            else
            {
                WeaponLoadoutStore.UnequipTurret(key, turretSlot);
            }
            GameManager gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.PersistWeapons();
            }
            RefreshTab();
            ShowMessage("Unequipped.");
        }

        private void ShowRepairTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            float maxHp = MaxHpForCurrentVehicle();
            VehicleController vehicle = gameManager.PlayerVehicle;
            float hp = vehicle != null ? vehicle.Health : maxHp;
            int missing = Mathf.Max(0, Mathf.RoundToInt(maxHp - hp));
            int cost = missing * RepairCostPerHp;

            AddInfoRow("Current vehicle: " + gameManager.EffectiveVehicleData().DisplayName);
            AddInfoRow("Hull: " + Mathf.RoundToInt(hp) + " / " + Mathf.RoundToInt(maxHp) + " HP");
            if (missing <= 0)
            {
                AddInfoRow("Hull is at full strength. No repair needed.");
            }
            else
            {
                AddInfoRow("Missing " + missing + " HP — repair cost: " + cost + " cr (2 cr per HP).");
            }

            GameObject rowGO = AddRow(76f);
            Button repairButton = CreateButton(rowGO.transform, "REPAIR TO FULL — " + cost + " cr", 22, buyColor, RepairVehicle);
            AddFixedSize(repairButton.gameObject, 420f, 64f);
            repairButton.interactable = missing > 0 && gameManager.Credits >= cost;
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
            AddInfoRow("Upgrades for the current vehicle: " + gameManager.EffectiveVehicleData().DisplayName
                + ". They stay with the vehicle when you switch away and back.");
            if (ModManager.SelectedModId != null)
            {
                // Mod vehicles have no upgrade entries: their stats come
                // from mod.json, not from VehicleSaveData levels.
                AddInfoRow("Mod vehicles cannot be upgraded in the garage — edit the mod's mod.json stats instead.");
                return;
            }
            AddUpgradeRow(UpgradeKind.Engine, "Engine", "+12% top speed per level");
            AddUpgradeRow(UpgradeKind.Armor, "Armor", "+25% max HP per level");
            AddUpgradeRow(UpgradeKind.Cargo, "Cargo", "+4 cargo capacity per level");
        }

        private void AddUpgradeRow(UpgradeKind kind, string title, string effect)
        {
            GameManager gameManager = GameManager.Instance;
            int level = UpgradeLevel(gameManager.CurrentVehicle, kind);
            string label = title + " — Level " + level + " / " + UpgradeMaxLevel + "\n" + effect;
            if (level < UpgradeMaxLevel)
            {
                label += "\nNext level: " + UpgradeCosts[level] + " cr";
            }
            else
            {
                label += "\nMAX LEVEL";
            }

            GameObject rowGO = AddRow(110f);
            Text info = CreateText(rowGO.transform, label, 20, textColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;

            Button buyButton = CreateButton(rowGO.transform,
                level < UpgradeMaxLevel ? "UPGRADE — " + UpgradeCosts[level] + " cr" : "MAXED", 22, buyColor,
                delegate { BuyUpgrade(kind); });
            AddFixedSize(buyButton.gameObject, 260f, 64f);
            buyButton.interactable = level < UpgradeMaxLevel && gameManager != null
                && gameManager.Credits >= UpgradeCosts[level];
        }

        private void ShowRefuelTab()
        {
            ClearContent();
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                AddInfoRow("Game data is not available yet.");
                return;
            }
            VehicleController vehicle = gameManager.PlayerVehicle;
            float fuel = vehicle != null ? vehicle.Fuel : VehicleController.FuelCapacity;
            float missing = Mathf.Max(0f, VehicleController.FuelCapacity - fuel);
            int cost = Mathf.CeilToInt(missing) * RefuelCostPerUnit;

            AddInfoRow("Fuel: " + Mathf.RoundToInt(fuel) + " / " + Mathf.RoundToInt(VehicleController.FuelCapacity));
            if (missing <= 0.01f)
            {
                AddInfoRow("Tank is full. No fuel needed.");
            }
            else
            {
                AddInfoRow("Fill the tank — cost: " + cost + " cr (1 cr per unit).");
            }

            GameObject rowGO = AddRow(76f);
            Button refuelButton = CreateButton(rowGO.transform, "REFUEL — " + cost + " cr", 22, buyColor, RefuelVehicle);
            AddFixedSize(refuelButton.gameObject, 360f, 64f);
            refuelButton.interactable = missing > 0.01f && gameManager.Credits >= cost;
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
            AddInfoRow("Prices here in " + TownName(currentTown) + ". Tap a commodity, pick a quantity below, then BUY or SELL.");
            for (int c = 0; c < CommodityData.CommodityCount; c++)
            {
                CommodityId commodity = (CommodityId)c;
                int priceHere = economy.GetPrice(commodity, currentTown);
                TownId bestBuy = economy.BestBuyTown(commodity);
                TownId bestSell = economy.BestSellTown(commodity);
                string label = CommodityData.DisplayName(commodity)
                    + " — " + priceHere + " cr here   Owned: " + economy.GetCargo(commodity)
                    + "\nBest buy: " + TownName(bestBuy) + " (" + economy.GetPrice(commodity, bestBuy) + " cr)"
                    + "   Best sell: " + TownName(bestSell) + " (" + economy.GetPrice(commodity, bestSell) + " cr)";

                CommodityId rowCommodity = commodity;
                GameObject rowGO = AddRow(96f);
                Button rowButton = rowGO.AddComponent<Button>();
                rowButton.colors = ButtonColorBlock(rowColor);
                rowButton.onClick.AddListener(delegate { SelectCommodity(rowCommodity); });
                Image rowImage = rowGO.GetComponent<Image>();
                if (rowImage != null && commodity == selectedCommodity)
                {
                    rowImage.color = rowSelectedColor;
                }
                Text info = CreateText(rowGO.transform, label, 20, textColor, TextAnchor.MiddleLeft);
                LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
                infoSize.flexibleWidth = 1f;
            }
            RefreshTradingBar();
        }

        private void ShowMissionsTab()
        {
            ClearContent();
            AddInfoRow("Mission board — " + TownName(currentTown) + ".");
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
            selectedCommodity = commodity;
            RefreshTab();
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
            SetButtonColor(qty1Button, selectedQtyMode == 1 ? tabActiveColor : buttonNormal);
            SetButtonColor(qty5Button, selectedQtyMode == 5 ? tabActiveColor : buttonNormal);
            SetButtonColor(qtyMaxButton, selectedQtyMode == QtyMax ? tabActiveColor : buttonNormal);
        }

        private void TradeBuy()
        {
            EconomyManager economy = EconomyManager.Instance;
            GameManager gameManager = GameManager.Instance;
            if (economy == null || gameManager == null)
            {
                return;
            }
            int qty = TradeQtyForBuy();
            if (qty <= 0)
            {
                ShowMessage("Cannot buy: not enough credits or no cargo room.");
                return;
            }
            if (economy.Buy(selectedCommodity, currentTown, qty))
            {
                ShowMessage("Bought " + qty + "x " + CommodityData.DisplayName(selectedCommodity) + ".");
            }
            else
            {
                ShowMessage("Could not buy " + CommodityData.DisplayName(selectedCommodity) + " — check credits and cargo room.");
            }
            RefreshHeader();
            RefreshTab();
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
                ShowMessage("Nothing to sell.");
                return;
            }
            if (economy.Sell(selectedCommodity, currentTown, qty))
            {
                ShowMessage("Sold " + qty + "x " + CommodityData.DisplayName(selectedCommodity) + ".");
            }
            else
            {
                ShowMessage("Could not sell " + CommodityData.DisplayName(selectedCommodity) + ".");
            }
            RefreshHeader();
            RefreshTab();
        }

        private int TradeQtyForBuy()
        {
            EconomyManager economy = EconomyManager.Instance;
            GameManager gameManager = GameManager.Instance;
            if (economy == null || gameManager == null)
            {
                return 0;
            }
            if (selectedQtyMode == QtyMax)
            {
                int price = economy.GetPrice(selectedCommodity, currentTown);
                if (price <= 0)
                {
                    return 0;
                }
                // 2026-11-29: Credits is long now; clamp the quotient to
                // int range (cargo capacity caps it anyway a line below).
                int affordable = (int)Math.Min(gameManager.Credits / price, int.MaxValue);
                int freeSpace = economy.CargoCapacity - economy.CargoUsed;
                return Mathf.Max(0, Mathf.Min(affordable, freeSpace));
            }
            return selectedQtyMode;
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

        private void BuyVehicle(VehicleId id)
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
            if (!gameManager.SpendCredits(data.Price))
            {
                ShowMessage("Not enough credits for the " + data.DisplayName + ".");
                return;
            }
            // A fresh vehicle starts with no upgrades.
            gameManager.OwnedVehicles.Add(new VehicleSaveData { id = id, engineLv = 0, armorLv = 0, cargoLv = 0 });
            gameManager.SetCurrentVehicle(id);
            ShowMessage("Bought the " + data.DisplayName + ".");
            RefreshHeader();
            RefreshTab();
        }

        private void SwitchVehicle(VehicleId id)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !IsOwned(id))
            {
                return;
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null)
            {
                // Check against the TARGET vehicle's own capacity (its base
                // cargo plus its Cargo upgrades), not the current vehicle's.
                int targetCapacity = VehicleData.Get(id).WithUpgrades(OwnedEntry(id)).CargoCapacity;
                if (economy.CargoUsed > targetCapacity)
                {
                    ShowMessage("Your cargo (" + economy.CargoUsed + ") will not fit in the "
                        + VehicleData.Get(id).DisplayName + " (" + targetCapacity + "). Sell cargo first.");
                    return;
                }
            }
            gameManager.SetCurrentVehicle(id);
            ShowMessage("Switched to the " + VehicleData.Get(id).DisplayName + ".");
            RefreshHeader();
            RefreshTab();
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
            int refund = Mathf.RoundToInt(VehicleData.Get(id).Price * SellRefundFraction);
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
            if (gameManager.CurrentVehicle == id)
            {
                // fix1: first usable entry, never a blind [0].
                VehicleSaveData firstOwned = FirstOwnedEntry();
                if (firstOwned != null)
                {
                    gameManager.SetCurrentVehicle(firstOwned.id);
                }
            }
            ShowMessage("Sold the " + VehicleData.Get(id).DisplayName + " for " + refund + " cr.");
            RefreshHeader();
            RefreshTab();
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
            if (economy != null && economy.CargoUsed > def.CargoCapacity)
            {
                ShowMessage("Your cargo (" + economy.CargoUsed + ") will not fit in the "
                    + def.DisplayName + " (" + def.CargoCapacity + "). Sell cargo first.");
                return;
            }
            if (!gameManager.SpendCredits(def.Price))
            {
                ShowMessage("Not enough credits for the " + def.DisplayName + ".");
                return;
            }
            ModManager.MarkOwned(def.Id);
            gameManager.SetCurrentModVehicle(def.Id);
            ShowMessage("Bought the " + def.DisplayName + ".");
            RefreshHeader();
            RefreshTab();
        }

        private void SwitchModVehicle(ModVehicleDef def)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || def == null || !ModManager.IsOwned(def.Id))
            {
                return;
            }
            EconomyManager economy = EconomyManager.Instance;
            if (economy != null && economy.CargoUsed > def.CargoCapacity)
            {
                ShowMessage("Your cargo (" + economy.CargoUsed + ") will not fit in the "
                    + def.DisplayName + " (" + def.CargoCapacity + "). Sell cargo first.");
                return;
            }
            gameManager.SetCurrentModVehicle(def.Id);
            ShowMessage("Switched to the " + def.DisplayName + ".");
            RefreshHeader();
            RefreshTab();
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
            int refund = Mathf.RoundToInt(def.Price * SellRefundFraction);
            gameManager.AddCredits(refund);
            bool wasSelected = ModManager.SelectedModId == def.Id;
            ModManager.MarkNotOwned(def.Id);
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
            ShowMessage("Sold the " + def.DisplayName + " for " + refund + " cr.");
            RefreshHeader();
            RefreshTab();
        }

        private void RepairVehicle()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            float maxHp = MaxHpForCurrentVehicle();
            VehicleController vehicle = gameManager.PlayerVehicle;
            float hp = vehicle != null ? vehicle.Health : maxHp;
            int missing = Mathf.Max(0, Mathf.RoundToInt(maxHp - hp));
            if (missing <= 0)
            {
                ShowMessage("Hull is already at full strength.");
                return;
            }
            int cost = missing * RepairCostPerHp;
            if (!gameManager.SpendCredits(cost))
            {
                ShowMessage("Not enough credits to repair (" + cost + " cr).");
                return;
            }
            if (vehicle != null)
            {
                // VehicleHealth.RestoreFull is the real heal path (W2):
                // ApplyDamage ignores non-positive amounts, so a negative
                // damage "heal" would silently do nothing.
                VehicleHealth vehicleHealth = vehicle.GetComponent<VehicleHealth>();
                if (vehicleHealth != null)
                {
                    vehicleHealth.RestoreFull();
                }
            }
            ShowMessage("Repaired to full (" + cost + " cr).");
            RefreshHeader();
            RefreshTab();
        }

        private void BuyUpgrade(UpgradeKind kind)
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            int index = OwnedIndex(gameManager.CurrentVehicle);
            if (index < 0)
            {
                // The current vehicle should always be owned; create the entry
                // defensively rather than failing the purchase.
                gameManager.OwnedVehicles.Add(new VehicleSaveData
                {
                    id = gameManager.CurrentVehicle,
                    engineLv = 0,
                    armorLv = 0,
                    cargoLv = 0,
                });
                index = gameManager.OwnedVehicles.Count - 1;
            }
            // Write back by index: correct whether VehicleSaveData is a
            // class or a struct.
            VehicleSaveData entry = gameManager.OwnedVehicles[index];
            int level = UpgradeLevelFromEntry(entry, kind);
            if (level >= UpgradeMaxLevel)
            {
                ShowMessage("Already at max level.");
                return;
            }
            int cost = UpgradeCosts[level];
            if (!gameManager.SpendCredits(cost))
            {
                ShowMessage("Not enough credits for that upgrade (" + cost + " cr).");
                return;
            }
            switch (kind)
            {
                case UpgradeKind.Engine:
                    entry.engineLv = level + 1;
                    break;
                case UpgradeKind.Armor:
                    entry.armorLv = level + 1;
                    break;
                case UpgradeKind.Cargo:
                    entry.cargoLv = level + 1;
                    break;
            }
            gameManager.OwnedVehicles[index] = entry;
            // W6 integration fix: apply the new level to the LIVE vehicle
            // now (top speed / max HP / cargo capacity), not just to the
            // save — otherwise a bought upgrade does nothing until the
            // vehicle is next respawned/rebuilt. SetData keeps HP at the
            // same fraction of the new max, so an Armor upgrade neither
            // heals nor wounds.
            VehicleController liveVehicle = gameManager.PlayerVehicle;
            if (liveVehicle != null)
            {
                liveVehicle.SetData(VehicleData.Get(gameManager.CurrentVehicle).WithUpgrades(entry));
            }
            ShowMessage("Upgrade installed — " + kind + " level " + (level + 1) + ".");
            RefreshHeader();
            RefreshTab();
        }

        private void RefuelVehicle()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return;
            }
            VehicleController vehicle = gameManager.PlayerVehicle;
            float fuel = vehicle != null ? vehicle.Fuel : VehicleController.FuelCapacity;
            float missing = Mathf.Max(0f, VehicleController.FuelCapacity - fuel);
            if (missing <= 0.01f)
            {
                ShowMessage("Tank is already full.");
                return;
            }
            int cost = Mathf.CeilToInt(missing) * RefuelCostPerUnit;
            if (!gameManager.SpendCredits(cost))
            {
                ShowMessage("Not enough credits to refuel (" + cost + " cr).");
                return;
            }
            if (vehicle != null)
            {
                // Fuel is get-only on VehicleController (W2); SetFuel is
                // the write path.
                vehicle.SetFuel(VehicleController.FuelCapacity);
            }
            ShowMessage("Tank refuelled (" + cost + " cr).");
            RefreshHeader();
            RefreshTab();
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
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || gameManager.OwnedVehicles == null)
            {
                return 0;
            }
            int index = OwnedIndex(vehicle);
            if (index < 0)
            {
                return 0;
            }
            return UpgradeLevelFromEntry(gameManager.OwnedVehicles[index], kind);
        }

        private int UpgradeLevelFromEntry(VehicleSaveData entry, UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Engine:
                    return entry.engineLv;
                case UpgradeKind.Armor:
                    return entry.armorLv;
                case UpgradeKind.Cargo:
                    return entry.cargoLv;
                default:
                    return 0;
            }
        }

        private float MaxHpForCurrentVehicle()
        {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null)
            {
                return VehicleData.Get(VehicleId.Duster).MaxHealth;
            }
            // Live truth first: VehicleHealth.MaxHealth already has the
            // Armor upgrades baked in (VehicleData.WithUpgrades + SetData).
            VehicleController vehicle = gameManager.PlayerVehicle;
            if (vehicle != null)
            {
                VehicleHealth vehicleHealth = vehicle.GetComponent<VehicleHealth>();
                if (vehicleHealth != null)
                {
                    return vehicleHealth.MaxHealth;
                }
            }
            return gameManager.EffectiveVehicleData().MaxHealth;
        }

        private string TownName(TownId town)
        {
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
                default:
                    return "Dusthaven";
            }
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
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(contentRoot.GetChild(i).gameObject);
            }
        }

        private GameObject AddRow(float minHeight)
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

        private void AddInfoRow(string text)
        {
            GameObject rowGO = AddRow(56f);
            Text info = CreateText(rowGO.transform, text, 20, mutedColor, TextAnchor.MiddleLeft);
            LayoutElement infoSize = info.gameObject.AddComponent<LayoutElement>();
            infoSize.flexibleWidth = 1f;
        }

        private GameObject CreatePanel(Transform parent, Color color, string name)
        {
            GameObject panelGO = new GameObject(name, typeof(RectTransform));
            panelGO.transform.SetParent(parent, false);
            Image image = panelGO.AddComponent<Image>();
            image.color = color;
            return panelGO;
        }

        private Text CreateText(Transform parent, string text, int fontSize, Color color, TextAnchor anchor)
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

        private Button CreateButton(Transform parent, string label, int fontSize, Color normalColor, UnityAction onClick)
        {
            GameObject buttonGO = new GameObject("Button", typeof(RectTransform));
            buttonGO.transform.SetParent(parent, false);
            Image image = buttonGO.AddComponent<Image>();
            image.color = normalColor;
            Button button = buttonGO.AddComponent<Button>();
            button.colors = ButtonColorBlock(normalColor);
            // v6: button click SFX (covers every garage button: tabs,
            // close, trading qty/buy/sell, vehicle buy/switch/sell,
            // repair, upgrades, refuel, commodity rows).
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

        private void AddFixedSize(GameObject go, float width, float height)
        {
            LayoutElement size = go.AddComponent<LayoutElement>();
            size.minWidth = width;
            size.minHeight = height;
            size.flexibleWidth = 0f;
            size.flexibleHeight = 0f;
        }
    }
}
